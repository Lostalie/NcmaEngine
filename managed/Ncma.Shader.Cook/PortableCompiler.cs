using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Ncma.Rendering;
using Ncma.Runtime;

internal sealed partial class PortableCook
{
    private readonly SortedDictionary<string,string> _toolIds=new(StringComparer.Ordinal);
    private string _tools="",_cache="",_work="";
    private void InitializeTools()
    {
        _tools=Path.GetFullPath(tools);_cache=Path.GetFullPath(cache);
        _work=Path.Combine(_cache,"work-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_work);
        string[] names=["dxc.exe","dxcompiler.dll","spirv-cross.exe","spirv-val.exe","SPIRV-Tools-shared.dll"];
        if(backend==GraphicsBackend.OpenGL)names=[..names,"glslang.exe","glslang.dll","SPIRV.dll","glslang-default-resource-limits.dll"];
        foreach(string tool in names) {
            using var input=File.OpenRead(Path.Combine(_tools,tool));
            _toolIds.Add(tool,Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(input)));
        }
    }
    private string Tool(string name,params string[] args)
    {
        var start=new ProcessStartInfo(Path.Combine(_tools,name+".exe")){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=_work,
            RedirectStandardOutput=true,RedirectStandardError=true
        };
        foreach(string arg in args)start.ArgumentList.Add(arg);
        using var process=Process.Start(start) ?? throw new InvalidOperationException($"Cannot start {name}.");
        var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();
        if(!process.WaitForExit(60000)){process.Kill(true);throw new TimeoutException(name);}
        string result=stdout.GetAwaiter().GetResult(),errors=stderr.GetAwaiter().GetResult();
        if(process.ExitCode!=0 || !string.IsNullOrWhiteSpace(errors))
            throw new InvalidDataException($"{name} {string.Join(' ',args)} failed ({process.ExitCode}) {errors} {result}");
        return result;
    }
    private static string Adapt(ShaderDefinition d)
    {
        if(d.Dependencies.Length!=0 || d.Source.Contains("#include",StringComparison.Ordinal))
            throw new InvalidDataException($"Closed source required for {d.Name}.");
        string source=d.Source;
        if(d.Stage==ShaderStage.Compute)
        {
            // Two packed float4s preserve the 80-byte engine stride under std430 without
            // requiring a Vulkan scalar block layout extension or a padded GPU copy.
            source=source.Replace("StructuredBuffer<Input> Source",
                "struct PackedInput {float4 a,b,t;uint4 joints;float4 weights;};\nStructuredBuffer<PackedInput> Source",StringComparison.Ordinal)
                .Replace("Input v=Source[id.x];",
                "PackedInput src=Source[id.x];Input v;v.p=src.a.xyz;v.n=float3(src.a.w,src.b.xy);v.uv=src.b.zw;v.t=src.t;v.joints=src.joints;v.weights=src.weights;",StringComparison.Ordinal);
        }
        // FXC's SM5 UI fwidth uses coarse derivatives. Unqualified SPIR-V
        // derivatives may instead use per-fragment neighbors at a rounded edge.
        if(d.Stage==ShaderStage.Pixel && d.EntryPoint=="PSMain")
            source=source.Replace("fwidth(d)","(abs(ddx_coarse(d))+abs(ddy_coarse(d)))",StringComparison.Ordinal);
        if(d.EntryPoint=="VSShadowAlpha")
        {
            // Preserve input locations 0 and 2 and only export the UV consumed by PSShadow.
            source+="""

                struct ShadowOut {float4 p:SV_POSITION;[[vk::location(3)]] float2 uv:TEXCOORD3;};
                ShadowOut VSDepth(Input i){ShadowOut r;Output o=VSShadowAlpha(i);r.p=o.p;r.uv=o.uv;return r;}
                """;
        }
        return source;
    }
    private byte[] Compile(ShaderDefinition d)
    {
        bool gl=backend==GraphicsBackend.OpenGL;
        string stage=d.Stage switch { ShaderStage.Vertex=>"vert",ShaderStage.Pixel=>"frag",_=>"comp" };
        string profile=d.Stage switch { ShaderStage.Vertex=>"vs_6_0",ShaderStage.Pixel=>"ps_6_0",_=>"cs_6_0" };
        string entry=d.EntryPoint=="VSShadowAlpha"?"VSDepth":d.EntryPoint;
        string source=Adapt(d);
        string[] dxc=["-spirv","-fspv-target-env=vulkan1.2","-fspv-entrypoint-name=main","-E",entry,"-T",profile,"-WX","-O3",
            "-fvk-t-shift","1","0","-fvk-s-shift","11","0","-fvk-u-shift","3","0","-Fo","vk.spv","stage.hlsl"];
        if(stage=="vert")dxc=[..dxc,"-fvk-invert-y"];
        string[] cross=["vk.spv","--version","460","--no-es","--combined-samplers-inherit-bindings","--output","stage.glsl"];
        string[] glslang=["--quiet","-G","-S",stage,"-o","gl.spv","stage.glsl"];
        string environment=gl?"opengl4.5":"vulkan1.2", output=gl?"gl.spv":"vk.spv";
        string key=Hash(JsonSerializer.SerializeToUtf8Bytes(new {
            format=2,pairedBrdf=gl,environment,backend,stage,d.SourceHash,adapted=Hash(Encoding.UTF8.GetBytes(source)),
            d.Inputs,d.Resources,d.Constants,d.Dependencies,dxc,cross,glslang,tools=_toolIds
        }));
        if(_compiled.TryGetValue(key,out byte[]? known))return known;
        string cachePath=Path.Combine(_cache,key+".spv"),path=Path.Combine(_work,output);
        bool hit=File.Exists(cachePath)&&File.Exists(cachePath+".sha256")&&
            new FileInfo(cachePath).Length is >0 and <=1048576 && File.ReadAllText(cachePath+".sha256")==Hash(File.ReadAllBytes(cachePath));
        if(hit){File.Copy(cachePath,path,true);_hits++;}
        else
        {
            File.WriteAllText(Path.Combine(_work,"stage.hlsl"),source,new UTF8Encoding(false));
            Tool("dxc",dxc);
            if(gl)
            {
                VerifyModule("vk.spv","vulkan1.2",stage,d,false);
                Tool("spirv-cross",cross);
                // SPIRV-Cross uses an extra sampler for OpImageQuerySize. It must be the
                // very same BRDF image/unit as the linear sampled read.
                if(d.Resources.Any(r=>r.Semantic=="BrdfTex"))
                {
                    string glslPath=Path.Combine(_work,"stage.glsl");
                    const string dummy="SPIRV_Cross_CombinedBrdfTexSPIRV_Cross_DummySampler";
                    string paired=File.ReadAllText(glslPath).Replace($"layout(binding = 10) uniform sampler2D {dummy};","",StringComparison.Ordinal)
                        .Replace(dummy,"SPIRV_Cross_CombinedBrdfTexEnvironmentSampler",StringComparison.Ordinal);
                    File.WriteAllText(glslPath,paired,new UTF8Encoding(false));
                }
                Tool("glslang",glslang);
            }
        }
        VerifyModule(output,environment,stage,d,gl);
        byte[] bytes=File.ReadAllBytes(path);string digest=Hash(bytes);
        if(!hit)
        {
            // Replace only a validated cache entry. Cache is build-host-local and never distributed.
            File.WriteAllBytes(cachePath,bytes);File.WriteAllText(cachePath+".sha256",digest);
        }
        _compiled.Add(key,bytes);
        _report.Add(new { d.Name,entry,stage,environment,key,digest,bytes=bytes.Length,hit });
        return bytes;
    }

    private void VerifyModule(string path,string environment,string stage,ShaderDefinition d,bool gl)
    {
        Tool("spirv-val","--target-env",environment,path);
        using var reflection=JsonDocument.Parse(Tool("spirv-cross",path,"--reflect"));
        var root=reflection.RootElement;
        JsonElement[] Rows(string key)=>root.TryGetProperty(key,out var a)?a.EnumerateArray().ToArray():[];
        void Need(bool ok,string reason)
        {
            if(!ok)throw new InvalidDataException($"Reflection mismatch for {environment}/{d.Name}/{d.EntryPoint} at {reason}.");
        }
        static int Num(JsonElement item,string name)=>item.GetProperty(name).GetInt32();
        var e=Rows("entryPoints").Single();
        Need(e.GetProperty("name").GetString()=="main" && e.GetProperty("mode").GetString()==stage,"entry");
        if(stage=="comp")
            Need(e.GetProperty("workgroup_size").EnumerateArray().Select(x=>x.GetInt32()).SequenceEqual([64,1,1]),"local size");
        if(stage=="vert")
        {
            var found=Rows("inputs").OrderBy(x=>Num(x,"location")).ToArray();
            var expected=d.Inputs.Where(i=>i.ByteOffset>=0).OrderBy(i=>i.ByteOffset).Select((v,i)=>(v,i))
                .Where(x=>d.EntryPoint!="VSShadowAlpha" || x.i is 0 or 2).ToArray();
            Need(found.Length==expected.Length,"input count");
            for(int i=0;i<found.Length;i++)
            {
                var (v,loc)=expected[i];
                Need(Num(found[i],"location")==loc && found[i].GetProperty("type").GetString()==(v.Components==1?"float":$"vec{v.Components}"),"vertex input "+loc);
            }
        }
        var blocks=Rows("ubos");Need(blocks.Length==d.Constants.Length,"constant blocks");
        foreach(var block in blocks)
        {
            var spec=d.Constants.Single(b=>b.Slot==Num(block,"binding"));
            Need(Num(block,"block_size")==spec.ByteSize,"constant size");
            var members=root.GetProperty("types").GetProperty(block.GetProperty("type").GetString()!).GetProperty("members");
            Need(members.GetArrayLength()==spec.Members.Length,"constant members");
            foreach(var member in spec.Members)
            {
                var item=members.EnumerateArray().Single(x=>x.GetProperty("name").GetString()==member.Name);
                Need(Num(item,"offset")==member.ByteOffset,"constant offset "+member.Name);
                if(member.Rows==4)Need(Num(item,"matrix_stride")==16 && item.GetProperty("row_major").GetBoolean(),"matrix orientation");
            }
        }
        int[] Bindings(string category)=>Rows(category).Select(item=>{
            Need(!item.TryGetProperty("set",out var set)||set.GetInt32()==0,"descriptor set");
            return Num(item,"binding");
        }).Order().ToArray();
        var textures=d.Resources.Where(r=>r.Kind is ShaderResourceKind.Texture2D or ShaderResourceKind.TextureCube).ToArray();
        string group=gl?"textures":"separate_images";
        Need(Bindings(group).SequenceEqual(textures.Select(r=>1+r.Slot).Order()),"texture units");
        foreach(var unit in Rows(group))
        {
            var input=textures.Single(t=>t.Slot==Num(unit,"binding")-1);
            Need(unit.GetProperty("type").GetString()==(gl?"sampler":"texture")+(input.Kind==ShaderResourceKind.TextureCube?"Cube":"2D"),"image dimension");
        }
        Need(Bindings("separate_samplers").SequenceEqual(d.Resources.Where(r=>!gl && r.Kind==ShaderResourceKind.Sampler).Select(r=>11+r.Slot).Order()),"samplers");
        Need(Bindings("ssbos").SequenceEqual(stage=="comp"?new[]{1,2,3}:Array.Empty<int>()),"storage bindings");
        foreach(var buffer in Rows("ssbos"))
        {
            int slot=Num(buffer,"binding");
            var row=root.GetProperty("types").GetProperty(buffer.GetProperty("type").GetString()!).GetProperty("members")[0];
            Need(Num(row,"array_stride")== (slot==1?80:slot==2?128:4),"storage stride "+slot);
        }
    }
}
