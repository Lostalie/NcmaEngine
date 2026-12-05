using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Rendering;

internal static unsafe partial class Program
{
    private static void TargetRetentionContract(string plugins,Action<bool,string> pass)
    {
        void Pass(bool ok,string why)=>pass(ok,"retention ABI: "+why);
        using var loader=new PluginLoader();loader.Load(plugins,Specs().Take(2).ToArray());
        var module=loader.Modules.Single(m=>m.Kind==ModuleKind.Renderer);
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        byte[] table=(byte[])typeof(PluginModule).GetField("_table",flags)!.GetValue(module)!;
        ulong context=(ulong)typeof(PluginModule).GetField("_context",flags)!.GetValue(module)!;
        nint library=(nint)typeof(PluginModule).GetField("_library",flags)!.GetValue(module)!;
        var query=(delegate* unmanaged[Cdecl]<ulong,uint,void*,uint,void*,uint>)(nint)BitConverter.ToInt64(table,144);
        var gui=(delegate* unmanaged[Cdecl]<ulong,ulong,GuiImageToken,ulong,uint,nint*,void*,uint>)
            NativeLibrary.GetExport(library,"ncma_renderer_gui_image_v1");
        byte* error=stackalloc byte[528];byte* api=stackalloc byte[24];
        new Span<byte>(api,24).Fill(0xA5);
        Pass(query(context,23,api,23,error)==(uint)PluginResult.BufferTooSmall&&new ReadOnlySpan<byte>(api,24).ToArray().All(v=>v==0xA5),"short query leaves output unchanged");
        Pass(query(context,23,null,24,error)==(uint)PluginResult.InvalidArgument,"null query rejected");
        Pass(query(context,24,api,24,error)==(uint)PluginResult.AbiMismatch,"unknown query rejected");
        Pass(query(context,23,api,24,error)==0&&*(uint*)api==24&&*(uint*)(api+4)==1&&*(ulong*)(api+8)==1&&*(nint*)(api+16)!=0,"query23 exact layout and capabilities");
        var retain=(delegate* unmanaged[Cdecl]<ulong,ulong,GuiImageToken,ulong,ulong,void*,uint>)(*(nint*)(api+16));
        using var window=new PlatformWindow(loader.Modules.Single(m=>m.Kind==ModuleKind.Platform),"Target retention contract",64,64,false);
        using var renderer=new RendererSession(module,window,64,64);
        using var target=renderer.CreateViewTarget(64,64);
        using var empty=renderer.CreateViewTarget(64,64);
        var token=target.ImageToken;ulong generation=token.Generation;
        ResourceLighting light=new(Vector3.Zero,Vector3.UnitY,Vector4.One);
        Pass(retain(context,0,token,1,2,error)==(uint)PluginResult.InvalidHandle,"invalid renderer rejected");
        Pass(retain(context,generation,token with{Generation=generation+1},1,2,error)==(uint)PluginResult.InvalidHandle,"foreign generation rejected");
        Pass(retain(context,generation,token with{Value=0},1,2,error)==(uint)PluginResult.InvalidHandle,"unknown target rejected");
        Pass(retain(context,generation,token,0,2,error)==(uint)PluginResult.InvalidArgument,"zero source rejected");
        Pass(retain(context,generation,token,2,2,error)==(uint)PluginResult.InvalidArgument,"same source and destination rejected");
        Pass(retain(context,generation,token,2,1,error)==(uint)PluginResult.InvalidArgument,"reverse frames rejected");
        Pass(retain(context,generation,token,1,2,error)==(uint)PluginResult.Busy,"no active frame rejected");
        renderer.SubmitResources(1,[],new(0,0,64,64),new(.1f,.2f,.3f,1),light,target);
        byte[] original=new byte[64*64*4];renderer.CaptureTarget(target,original);renderer.Present();
        renderer.SubmitResources(2,[],new(0,0,64,64),Vector4.One,light);
        Pass(retain(context,generation,empty.ImageToken,1,2,error)==(uint)PluginResult.Busy,"never-rendered target rejected");
        Pass(retain(context,generation,token,1,3,error)==(uint)PluginResult.Busy,"noncurrent destination rejected");
        nint view=123;
        Pass(gui(context,generation,token,2,0,&view,error)==(uint)PluginResult.Busy&&view==123,"stale GUI image remains unauthorized before explicit retain");
        var before=renderer.Stats;var resources=renderer.ResourceStats;
        renderer.RetainTargetForFrame(target,1,2);
        Pass(gui(context,generation,token,2,0,&view,error)==0&&view!=0,"explicit retain authorizes current GUI frame");
        byte[] retained=new byte[original.Length];renderer.CaptureTarget(target,retained);
        Pass(original.SequenceEqual(retained),"retention preserves exact target pixels");
        var after=renderer.Stats;
        Pass(before.SubmittedFrames==after.SubmittedFrames&&before.Presents==after.Presents&&resources.Equals(renderer.ResourceStats),"retention creates no frame, draw, upload, or resource");
        renderer.Present();
        Pass(retain(context,generation,token,1,2,error)==(uint)PluginResult.Busy,"ended frame rejected");
        renderer.SubmitResources(3,[],new(0,0,64,64),Vector4.One,light);
        view=123;
        Pass(gui(context,generation,token,3,0,&view,error)==(uint)PluginResult.Busy&&view==123,"retention does not leak into next frame");
        Pass(retain(context,generation,token,2,3,error)==(uint)PluginResult.Busy,"retained frame cannot masquerade as actual source");
        renderer.RetainTargetForFrame(target,1,3);
        Pass(gui(context,generation,token,3,0,&view,error)==0,"consecutive Busy can reuse original source with renewed authorization");
        renderer.Present();
        renderer.SubmitResources(4,[],new(0,0,64,64),new(.6f,.1f,.1f,1),light,target);renderer.Present();
        renderer.SubmitResources(5,[],new(0,0,64,64),Vector4.One,light);
        Pass(retain(context,generation,token,1,5,error)==(uint)PluginResult.Busy,"overwritten source rejected");
        renderer.RetainTargetForFrame(target,4,5);
        renderer.CaptureTarget(target,retained);
        Pass(!original.SequenceEqual(retained)&&gui(context,generation,token,5,0,&view,error)==0,"new actual source replaces obsolete provenance");
        renderer.Present();
        Pass(renderer.Stats.ValidationErrors==0&&renderer.Stats.ValidationWarnings==0,"native API zero validation errors and warnings");
    }
}
