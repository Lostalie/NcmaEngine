using System.Runtime.InteropServices;
using Ncma.Mobile;
using Ncma.Rendering;

namespace Ncma.AndroidHost;

// Sole consumer of copied presentation data, created and destroyed on the surface worker.
internal sealed unsafe class VulkanSceneRenderer : IWindowRenderer
{
    private const string Library = "NcmaScene";
    [DllImport(Library)] private static extern nint ncma_mobile_window_v1(nint window);
    [DllImport(Library)] private static extern int ncma_mobile_mesh_v1(nint scene,uint index,byte* data,uint bytes,
        uint* indices,uint count,uint joints);
    [DllImport(Library)] private static extern int ncma_mobile_draw_v1(nint scene,in SceneView view,SceneDraw* draws,
        uint count,GpuSkinPalette* joints,uint bindings);
    [DllImport(Library)] private static extern void ncma_mobile_close_v1(nint scene);

    private readonly SceneStream source;
    private readonly SceneFrame frame=new();
    private SceneMesh[]? loaded;
    private nint handle;
    private int stale;
    private bool first=true, firstPlay=true;
    private readonly PresentIntervals intervals=new();

    internal VulkanSceneRenderer(nint window,SceneStream source)
    {
        if (sizeof(SceneView)!=176 || sizeof(SceneDraw)!=168 || sizeof(GpuSkinPalette)!=128)
            throw new PlatformNotSupportedException("Android Vulkan ABI");
        this.source=source;
        handle=ncma_mobile_window_v1(window);
        if (handle==0) throw new InvalidOperationException("Vulkan 1.2 设备或窗口不可用");
    }
    public void Render(long activeNanos)
    {
        if (!source.Read(frame) && stale==0) return;
        if (!ReferenceEquals(loaded,frame.Meshes))
        {
            for (int i=0;i<frame.Meshes.Length;i++)
            {
                var item=frame.Meshes[i];
                fixed (byte* data=item.Vertices)
                fixed (uint* indices=item.Indices)
                    if (ncma_mobile_mesh_v1(handle,(uint)i,data,(uint)item.Vertices.Length,indices,
                            (uint)item.Indices.Length,(uint)item.Bindings)!=1)
                        throw new InvalidOperationException("Vulkan 网格上传失败");
            }
            loaded=frame.Meshes;
        }
        fixed (SceneDraw* draws=frame.Draws)
        fixed (GpuSkinPalette* joints=frame.Bones)
        {
            int result=ncma_mobile_draw_v1(handle,in frame.View,draws,(uint)frame.DrawCount,joints,(uint)frame.BoneCount);
            if (result==1)
            {
                if (first) { MainActivity.MarkLaunch("present"); first=false; }
                if (firstPlay && frame.PlayGeneration.HasValue)
                {
                    MainActivity.MarkLaunch("world");
                    firstPlay=false;
                }
                intervals.Presented(frame.PlayGeneration);
                stale=0;
            }
            else if (result<0 || ++stale>60) throw new InvalidOperationException("Vulkan 绘制失败");
        }
    }
    public void Dispose()
    {
        if (handle==0) return;
        ncma_mobile_close_v1(handle);
        handle=0;
    }
}
