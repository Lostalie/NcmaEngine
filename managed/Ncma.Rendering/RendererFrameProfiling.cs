using System.Runtime.InteropServices;
using Ncma.Interop;

namespace Ncma.Rendering;

public readonly record struct AdapterDescription(string? Adapter, string? Driver, bool VSync);
public readonly record struct FrameTimingReading(ulong Generation, ulong Sequence, ulong OriginFrame,
    ulong ObservedFrame, ulong SkippedSamples, GpuSampleState State, double Milliseconds);
public readonly record struct FrameTimingPair(FrameTimingReading Current, FrameTimingReading LastResolved);

// Separate, optional ABI. Query21 still accepts precisely the original three domains.
public sealed unsafe partial class RendererSession
{
    [StructLayout(LayoutKind.Sequential)]
    private struct FrameTimingApi
    {
        public uint Size, Version;
        public ulong Caps;
        public nint Describe, Begin, Read;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterInfo
    {
        public uint Size, Version, VSync, Vendor, Device, Flags;
        public ulong Driver;
        public fixed char Name[128];
    }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint DescribeAdapter(ulong module, ulong renderer, AdapterInfo* value, PluginError* error);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate uint BeginMeasurement(ulong module, ulong renderer, ulong frame, PluginError* error);

    private bool _frameTimingRequested;
    private BeginMeasurement? _beginFrameTiming;
    private ReadGpuTimingSnapshotNative? _readFrameTiming;
    private AdapterDescription? _adapterDescription;

    public AdapterDescription? DescribeFrameDevice()
    {
        Verify();
        if (_frameTimingRequested) return _adapterDescription;
        _frameTimingRequested = true;
        if (Module.AbiMinor < 2) return null;
        if (sizeof(FrameTimingApi) != 40 || sizeof(AdapterInfo) != 288 || sizeof(GpuTimingSnapshotNative) != 176)
            throw new InvalidOperationException("Frame timing x64 layout.");
        FrameTimingApi api = default;
        PluginError error = default;
        uint code = Module.ReadFunction<QuerySceneRender>(144)(Module.Context, 24, &api, 40, &error);
        if (code != 0) return null; // Older modules have no whole-view timer.
        if (api.Size != 40 || api.Version != 1 || api.Caps != 1 || api.Begin == 0 || api.Read == 0 || api.Describe == 0)
            throw new InvalidOperationException("Frame timing query24/v1.");
        AdapterInfo info = new() { Size = 288 };
        PluginModule.Check(Module.Id, "describe_frame_adapter",
            Marshal.GetDelegateForFunctionPointer<DescribeAdapter>(api.Describe)(Module.Context, Handle, &info, &error), error);
        if (info.Size != 288 || info.Version != 1 || info.VSync > 1 || info.Flags is not (0 or 1 or 3) || info.Name[127] != 0)
            throw new InvalidOperationException("Invalid frame adapter identity.");
        _beginFrameTiming = Marshal.GetDelegateForFunctionPointer<BeginMeasurement>(api.Begin);
        _readFrameTiming = Marshal.GetDelegateForFunctionPointer<ReadGpuTimingSnapshotNative>(api.Read);
        if(Device!=null && Backend!=Ncma.Runtime.GraphicsBackend.Direct3D11)
            return _adapterDescription=new AdapterDescription(Device.Adapter,Device.Driver,info.VSync!=0);
        var v = info.Driver;
        return _adapterDescription = new AdapterDescription(info.Flags == 0 ? null :
            $"{new string(info.Name)} [{info.Vendor:x4}:{info.Device:x4}]",
            info.Flags != 3 ? null : $"{v >> 48}.{(v >> 32) & 65535}.{(v >> 16) & 65535}.{v & 65535}", info.VSync != 0);
    }

    /// <summary>Arm before view preparation. Native Present ends this scope before DXGI.</summary>
    public void BeginFrameTiming(ulong frame)
    {
        if (DescribeFrameDevice() is null) return;
        PluginError error = default;
        PluginModule.Check(Module.Id, "begin_gpu_frame", _beginFrameTiming!(Module.Context, Handle, frame, &error), error);
    }

    public FrameTimingPair? ReadFrameTiming()
    {
        Verify();
        if (_readFrameTiming is null) return null;
        GpuTimingSnapshotNative value = default;
        PluginError error = default;
        PluginModule.Check(Module.Id, "read_gpu_frame", _readFrameTiming(Module.Context, Handle, 4, &value, &error), error);
        FrameTimingReading ConvertSample(GpuWorkSampleNative native)
        {
            var s = ValidateGpuSnapshotSource(native, Handle, (GpuTimingDomain)4).Timing;
            return new(s.Generation, s.Sequence, s.OriginFrame, s.ObservedFrame, s.SkippedSamples, s.State, s.Milliseconds);
        }
        var a = ConvertSample(value.Current);
        var b = ConvertSample(value.LastResolved);
        if (b.Sequence > a.Sequence || b.ObservedFrame != a.ObservedFrame ||
            b.State is not (GpuSampleState.Unavailable or GpuSampleState.Valid or GpuSampleState.Disjoint or GpuSampleState.Invalid) ||
            (a.State is GpuSampleState.Valid or GpuSampleState.Disjoint or GpuSampleState.Invalid && a != b))
            throw new InvalidOperationException("Invalid frame query result.");
        return new(a, b);
    }
}
