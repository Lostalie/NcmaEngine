using System.Runtime.InteropServices;
using System.Text;
using Ncma.Interop;
using Ncma.Runtime;

namespace Ncma.Rendering;

public sealed record RendererDevice(GraphicsBackend Backend, ulong Generation, bool PureUi,
    string Adapter, string Driver, uint VendorId, uint DeviceId, Version ApiVersion,
    DeviceFeatures Features, uint MaxDimension, uint Samples)
{
    public bool Supports(DeviceFeatures features) => (Features & features) == features;
    public void Require(DeviceFeatures features)
    {
        if (!Supports(features))
            throw new NotSupportedException($"{Backend} on {Adapter} lacks {features & ~Features}. Check the driver or use another verified build.");
    }
    internal void Verify(GraphicsBackend expected, ulong handle, bool pureUi, bool validation)
    {
        bool version=Backend switch {
            GraphicsBackend.Direct3D11 => ApiVersion.Major==11,
            GraphicsBackend.Vulkan => ApiVersion>=new Version(1,2),
            GraphicsBackend.OpenGL => ApiVersion>=new Version(4,6),
            _ => false
        };
        if(Backend!=expected || Generation==0 || Generation!=handle || PureUi!=pureUi ||
           Samples!=1 || MaxDimension is 0 or >4096 || string.IsNullOrWhiteSpace(Adapter) || !version)
            throw new InvalidDataException($"Device mismatch. Requested {expected.Requirement()}, got {Backend} {ApiVersion}.");
        Require(DeviceFeatures.Rgba8 | DeviceFeatures.Linear | DeviceFeatures.Sync | DeviceFeatures.Readback);
        if(!pureUi)Require(DeviceFeatures.Srgb | DeviceFeatures.Hdr16 | DeviceFeatures.Depth32);
        if(validation)Require(DeviceFeatures.Validation | (Backend==GraphicsBackend.Vulkan ? DeviceFeatures.SyncValidation : 0));
    }
}

public sealed unsafe partial class RendererSession
{
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeDevice
    {
        public uint Size, Version, Backend, PureUi;
        public ulong Generation, Features;
        public uint Major, Minor, Patch, MaxDimension, Vendor, Device, Samples, Reserved;
        public fixed byte Adapter[256], Driver[128];
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceApi { public uint Size, Version, Backend, Reserved; public nint Read; }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint ReadDevice(ulong module, ulong handle, NativeDevice* output, PluginError* error);

    public RendererDevice? Device { get; }
    public GraphicsBackend Backend => Device?.Backend ?? GraphicsBackend.Direct3D11;
    public RenderCapabilities SceneCapabilities => new(Device?.MaxDimension ?? 4096,16,16,false,false,false,Device?.PureUi!=true,Backend);
    public static GraphicsBackend CompiledBackend(PluginModule module)
        => GraphicsBackends.FromWire(QueryDevice(module).Backend);

    private static DeviceApi QueryDevice(PluginModule module)
    {
        if(module.Kind!=ModuleKind.Renderer)throw new ArgumentException("Renderer module required.");
        if(sizeof(DeviceApi)!=24 || sizeof(NativeDevice)!=448)throw new InvalidOperationException("Device ABI layout.");
        if(module.AbiMinor<2)return new(){ Backend=1 }; // Frozen Renderer 1.0/1.1 only ever exposed DX11.
        DeviceApi api=default;PluginError error=default;
        var result=module.ReadFunction<QuerySceneRender>(144)(module.Context,25,&api,24,&error);
        if(result==(uint)PluginResult.AbiMismatch)return new(){ Backend=1 }; // Original 1.2 module.
        PluginModule.Check(module.Id,"query_renderer_device",result,error);
        if(api.Size!=24 || api.Version!=1 || api.Reserved!=0 || api.Backend is <1 or >3 || api.Read==0)
            throw new InvalidDataException("Renderer query25/v1.");
        return api;
    }
    private static RendererDevice ReadIdentity(PluginModule module,DeviceApi api,ulong handle,bool pureUi,bool validation)
    {
        NativeDevice value=default;PluginError error=default;
        PluginModule.Check(module.Id,"read_renderer_device",
            Marshal.GetDelegateForFunctionPointer<ReadDevice>(api.Read)(module.Context,handle,&value,&error),error);
        if(value.Size!=448 || value.Version!=1 || value.Reserved!=0 || value.PureUi>1 || value.Backend!=api.Backend || (value.Features & ~8191UL)!=0)
            throw new InvalidDataException("Invalid device snapshot.");
        static string Copy(byte* data,int size)
        {
            var span=new ReadOnlySpan<byte>(data,size);
            int end=span.IndexOf((byte)0);
            if(end<0)throw new InvalidDataException("Unterminated device string.");
            return new UTF8Encoding(false,true).GetString(span[..end]);
        }
        RendererDevice device=new(GraphicsBackends.FromWire(value.Backend),value.Generation,value.PureUi==1,
            Copy(value.Adapter,256),Copy(value.Driver,128),value.Vendor,value.Device,
            new(checked((int)value.Major),checked((int)value.Minor),checked((int)value.Patch)),
            (DeviceFeatures)value.Features,value.MaxDimension,value.Samples);
        device.Verify(GraphicsBackends.FromWire(api.Backend),handle,pureUi,validation);
        return device;
    }
}
