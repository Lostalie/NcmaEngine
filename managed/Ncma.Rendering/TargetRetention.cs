using System.Runtime.InteropServices;
using Ncma.Interop;

namespace Ncma.Rendering;

[StructLayout(LayoutKind.Sequential)] internal struct TargetRetentionApiV1
{ public uint Size,Version;public ulong Caps;public nint Retain; }
[UnmanagedFunctionPointer(CallingConvention.Cdecl)] internal unsafe delegate uint RetainTargetFrameV1(
    ulong module,ulong renderer,GpuMeshKey target,ulong source,ulong destination,PluginError* error);

public sealed unsafe partial class RendererSession
{
    private RetainTargetFrameV1? _retainTarget;

    // Authorizes GUI sampling only in destinationFrame; never changes actual scene-frame provenance.
    public void RetainTargetForFrame(GpuViewTarget target,ulong sourceFrame,ulong destinationFrame)
    {
        ArgumentNullException.ThrowIfNull(target);Verify();
        if(target.Owner!=this)throw new ArgumentException("Foreign target.",nameof(target));
        if(sourceFrame==0||destinationFrame<=sourceFrame)throw new ArgumentOutOfRangeException(nameof(sourceFrame));
        if(_retainTarget is null) {
            if(!SupportsStaticMeshes)throw new NotSupportedException("Renderer resource query required.");
            var query=Module.ReadFunction<QuerySceneRender>(144);TargetRetentionApiV1 api=default;PluginError queryError=default;
            PluginModule.Check(Module.Id,"query_target_retention",query(Module.Context,23,&api,24,&queryError),queryError);
            if(api.Size!=24||api.Version!=1||api.Caps!=1||api.Retain==0)
                throw new PluginException(Module.Id,"query_target_retention",PluginResult.AbiMismatch,"Target retention service layout/capabilities.");
            _retainTarget=Marshal.GetDelegateForFunctionPointer<RetainTargetFrameV1>(api.Retain);
        }
        PluginError error=default;
        PluginModule.Check(Module.Id,"retain_target_frame",_retainTarget(Module.Context,Handle,target.Key,sourceFrame,destinationFrame,&error),error);
    }
}
