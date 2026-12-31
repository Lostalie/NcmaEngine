using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ncma.Rendering;
using Ncma.Runtime;

// Trusted, offline build step. Read the same closed HLSL declarations and the exact checked
// logical layout of the DX11 baseline. No DXBC payload, compiler or source is shipped to a Player.
internal sealed partial class PortableCook(GraphicsBackend backend,string tools,string cache)
{
    private readonly Dictionary<string,ShaderDescriptor> _sources=new(StringComparer.Ordinal);
    private readonly SortedDictionary<string,string> _approved=new(StringComparer.Ordinal);
    private readonly SortedDictionary<string,byte[]> _compiled=new(StringComparer.Ordinal);
    private readonly List<object> _report=[];
    private int _hits;

    private void Catalog(RendererSession renderer)
    {
        void Add(params ShaderDescriptor?[] descriptors)
        {
            foreach(var item in descriptors)if(item!=null)_sources.TryAdd(item.ContentHash,item);
        }
        var ui=DefaultUiShaders.Select(DefaultUiShaders.CopyCatalog(renderer));
        Add(ui.Vertex,ui.Pixel,DefaultSkinShader.Select(DefaultSkinShader.CopyCatalog(renderer)));
        foreach(bool environment in new[]{false,true})
        foreach(bool shadows in new[]{false,true})
        {
            var catalog=environment?DefaultEnvironmentSceneShaders.CopyCatalog(renderer,shadows):DefaultSceneShaders.CopyCatalog(renderer,shadows);
            var selected=environment?DefaultEnvironmentSceneShaders.Select(catalog,shadows):DefaultSceneShaders.Select(catalog,shadows);
            Add(selected.GeometryVertex,selected.GeometryPixel,selected.ToneVertex,selected.TonePixel,selected.ShadowVertex,selected.ShadowPixel);
            var profile=environment?ShaderProfile.SceneEnvironment:ShaderProfile.Scene3D;
            if(shadows)Add(SceneShadowShaders.CreateHighPixel(profile));
            foreach(var curve in Enum.GetValues<SceneToneCurve>()){
                var tone=SceneTonePresets.Create(curve,profile);Add(tone.Vertex,tone.Pixel);
            }
        }
        foreach(var item in BloomFeature.CreatePrograms().CopyPrograms())Add(item.Vertex,item.Pixel);
    }
    private static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
    private static void Output(string path,byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        file.Write(bytes);file.Flush(true);
    }
    private byte[] Stage(string hash,int role,int variant)
    {
        if(!_sources.TryGetValue(hash,out var shader))throw new InvalidDataException($"No approved {backend} variant for {hash} / role {role}.");
        byte[] bytes=Compile(shader.CopyDefinition());
        var digest=Hash(bytes);
        // The compiled DLL can authorize only these exact target/role/feature combinations.
        _approved[$"{role:D2}/{variant}/{digest}"]=$"    {{ {role}u, {variant}u, \"{digest}\" }},";
        return bytes;
    }
    private byte[] Group(byte[] input,string expectedHash)
    {
        var template=RuntimeShaderPackage.Preflight(input,expectedHash);
        if(template.Backend!=GraphicsBackend.Direct3D11)throw new InvalidDataException("NCS1 template required.");
        using var stream=new MemoryStream();using var writer=new BinaryWriter(stream);
        writer.Write(0x3253434e);writer.Write(2);writer.Write(backend.Wire());
        writer.Write(input,12,12);writer.Write(new byte[36]);
        foreach(var item in template.CopyPage(0))
        {
            int variant=item.Role is RuntimeShaderRole.GeometryPixel or RuntimeShaderRole.EnvironmentGeometryPixel && template.Shadows ? 1 : 0;
            var bytes=Stage(item.AuthorContentHash,(int)item.Role,variant);
            writer.Write((int)item.Role);writer.Write(item.AssetId.ToByteArray());
            writer.Write(Convert.FromHexString(item.AuthorContentHash));writer.Write(Convert.FromHexString(item.BindingContractHash));
            writer.Write(0x10500);writer.Write(backend.Wire());writer.Write(bytes.Length);
            writer.Write(SHA256.HashData(bytes));writer.Write(bytes);
        }
        byte[] content=stream.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(content.AsSpan(24),content.Length);
        SHA256.HashData(content.AsSpan(60)).CopyTo(content,28);
        return RuntimeShaderPackage.Preflight(content,Hash(content)).CopyBytes();
    }
    private byte[] Post(byte[] input,string expectedHash)
    {
        var template=PostProcessPackage.Preflight(input,expectedHash);
        if(template.Backend!=GraphicsBackend.Direct3D11)throw new InvalidDataException("NPH1 template required.");
        using var stream=new MemoryStream();using var writer=new BinaryWriter(stream);
        writer.Write(0x3248504e);writer.Write(2);writer.Write(0);writer.Write(template.CopyPage().Length);
        writer.Write(0x10500);writer.Write(backend.Wire());
        using var reader=new BinaryReader(new MemoryStream(input,false));reader.BaseStream.Position=24;
        foreach(var row in template.CopyPage())
        {
            writer.Write(reader.ReadBytes(16));int count=reader.ReadInt32(),v=reader.ReadInt32(),p=reader.ReadInt32();
            var vh=reader.ReadBytes(32);var ph=reader.ReadBytes(32);reader.BaseStream.Position+=v+p;
            byte[] vertex=Stage(Convert.ToHexString(vh),11,0),pixel=Stage(Convert.ToHexString(ph),12,count);
            writer.Write(count);writer.Write(vertex.Length);writer.Write(pixel.Length);writer.Write(vh);writer.Write(ph);
            writer.Write(vertex);writer.Write(pixel);
        }
        var content=stream.ToArray();BinaryPrimitives.WriteInt32LittleEndian(content.AsSpan(8),content.Length);
        return PostProcessPackage.Preflight(content,Hash(content)).CopyBytes();
    }
    public void Write(RendererSession renderer,string root,string destination)
    {
        root=Path.GetFullPath(root);Catalog(renderer);InitializeTools();
        var inventory=new Dictionary<string,byte[]>(StringComparer.Ordinal);
        var replacements=new Dictionary<string,string>(StringComparer.Ordinal);
        foreach(string folder in new[]{"shaders","postprocess","shadows"})
        {
            string index=Path.Combine("assets",folder,"defaults.json");
            string json=File.ReadAllText(Path.Combine(root,index));
            using var document=JsonDocument.Parse(json);
            foreach(var field in document.RootElement.EnumerateObject().Where(f=>f.Value.ValueKind==JsonValueKind.Array))
            foreach(var entry in field.Value.EnumerateArray())
            {
                string path=entry.GetProperty("path").GetString()!,hash=entry.GetProperty("sha256").GetString()!;
                if(!path.StartsWith($"assets/{folder}/",StringComparison.Ordinal)||path.Contains("..")||path.Contains('\\')||path.Contains(':'))
                    throw new InvalidDataException("Shader template path.");
                var input=File.ReadAllBytes(Path.Combine(root,path));
                byte[] output=path.EndsWith(".nph",StringComparison.Ordinal)?Post(input,hash):Group(input,hash);
                Output(Path.Combine(destination,path),output);
                inventory.Add(path,output);
                replacements[hash]=Hash(output);
            }
            foreach(var (from,to) in replacements)json=json.Replace(from,to,StringComparison.Ordinal);
            var encoded=Encoding.UTF8.GetBytes(json);
            inventory.Add(index.Replace('\\','/'),encoded);
            Output(Path.Combine(destination,index),encoded);
        }
        using var files=RuntimeShaderFileSet.Load(destination);
        if(files.Count!=9 || files.Backend!=backend)throw new InvalidDataException("Portable shader closure.");
        string marker=ShaderInventory.Check(backend,inventory);
        string approvals=$"#pragma once\n#define NCMA_SHADER_INVENTORY \"{marker}\"\nconstexpr unsigned ApprovedBackend={backend.Wire()}u;\nconstexpr ApprovedProgram ApprovedPrograms[]={{\n"+
            string.Join("\n",_approved.Values)+"\n};\n";
        Output(Path.Combine(destination,"approval","PortablePrograms.h"),Encoding.ASCII.GetBytes(approvals));
        Output(Path.Combine(destination,"approval","cook.json"),JsonSerializer.SerializeToUtf8Bytes(new {
            backend=backend.ToString(),contract=2,tools=_toolIds,programs=_report,
            compiled=_compiled.Count-_hits,hits=_hits,packages=replacements.Count
        },new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"{backend} checked {_compiled.Count} stages, {_hits} cache hits, {_approved.Count} authorized bindings, {replacements.Count} files.");
    }
}
