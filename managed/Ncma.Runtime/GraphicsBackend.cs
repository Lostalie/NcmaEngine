namespace Ncma.Runtime;

// Render view (a project plugin) and graphics API (one engine build) are independent.
public enum GraphicsBackend { Direct3D11, Vulkan, OpenGL }

[Flags]
public enum DeviceFeatures : ulong
{
    Rgba8=1, Srgb=2, Hdr16=4, Depth32=8, Compute=16, Sync=32, Timestamps=64,
    Validation=128, SyncValidation=256, ResetNotification=512, Cube=1024, Linear=2048, Readback=4096
}

public static class GraphicsBackends
{
    public static GraphicsBackend Parse(string value) => value switch
    {
        "Direct3D11" => GraphicsBackend.Direct3D11,
        "Vulkan" => GraphicsBackend.Vulkan,
        "OpenGL" => GraphicsBackend.OpenGL,
        _ => throw new ArgumentException($"Unknown renderer '{value}'.", nameof(value))
    };

    public static uint Wire(this GraphicsBackend value) => value switch
    {
        GraphicsBackend.Direct3D11 => 1, GraphicsBackend.Vulkan => 2, GraphicsBackend.OpenGL => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static GraphicsBackend FromWire(uint value) => value switch
    {
        1 => GraphicsBackend.Direct3D11, 2 => GraphicsBackend.Vulkan, 3 => GraphicsBackend.OpenGL,
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static string Key(this GraphicsBackend value) => value switch
    {
        GraphicsBackend.Direct3D11 => "dx11", GraphicsBackend.Vulkan => "vulkan", GraphicsBackend.OpenGL => "opengl",
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    public static string PlayerKey(this GraphicsBackend value) =>
        value == GraphicsBackend.Direct3D11 ? "d3d11" : value.Key();

    public static GraphicsBackend FromPlayer(string value) => value switch
    {
        "d3d11" => GraphicsBackend.Direct3D11, "vulkan" => GraphicsBackend.Vulkan, "opengl" => GraphicsBackend.OpenGL,
        _ => throw new ArgumentException("invalid_renderer", nameof(value))
    };

    public const string Dx11Recipe = "ncma.windows.dx11.v2";
    public static string WindowsRecipe(this GraphicsBackend value) => value switch
    {
        GraphicsBackend.Direct3D11 => Dx11Recipe,
        GraphicsBackend.Vulkan => "ncma.windows.vulkan.v1",
        GraphicsBackend.OpenGL => "ncma.windows.opengl.v1",
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };

    // Only translate fixed engine labels. Never pass through arbitrary driver diagnostics.
    public static string DeviceFailureStage(string native) => native switch
    {
        "vulkan_hardware" or "vulkan_swapchain" or "vulkan_surface_format" or "vulkan_image_formats" or
        "vulkan_present_queue" or "opengl_spirv" or "opengl_hardware" => native,
        "Missing VK_LAYER_KHRONOS_validation." or "Vulkan debug utils / synchronization validation unavailable." or
        "OpenGL debug context unavailable." => "validation",
        _ => "device"
    };

    public static string? FailureGuidance(string? failure) => failure switch
    {
        null => null,
        "build" => "当前开发环境缺少所选后端，请安装对应的 Player 构建。",
        "loader" or "modules" or "module_identity" or "shaders" or "programs" =>
            "请重新取得完整且匹配的游戏包，检查所选后端的运行库和离线着色器。",
        "vulkan_present_queue" => "未找到同时支持图形和当前窗口的呈现队列。请更新显卡驱动，或取得另一个已验证的版本。",
        "vulkan_surface_format" => "当前窗口缺少可用的 Vulkan 呈现格式或传输能力。请检查显示设备和驱动。",
        "vulkan_image_formats" => "缺少本画面模式所需的纹理、深度或渲染目标格式。请检查显卡和驱动。",
        "vulkan_swapchain" => "驱动缺少 VK_KHR_swapchain。请更新显卡驱动。",
        "vulkan_hardware" => "未找到满足尺寸和版本要求的 Vulkan 1.2 硬件。请更新驱动或取得另一个已验证的版本。",
        "opengl_spirv" => "当前 OpenGL 驱动无法加载 SPIR-V。请安装支持 GL_ARB_gl_spirv 的驱动。",
        "opengl_hardware" => "未找到支持 OpenGL 4.6 Core 的硬件设备。请检查驱动或取得另一个已验证的版本。",
        "validation" => "开发验证环境不可用。请检查对应 API 的调试层、验证层或调试上下文。",
        _ => "请检查显卡是否支持所选后端并更新驱动，或取得另一个已验证的版本。"
    };

    public static string Requirement(this GraphicsBackend value) => value switch
    {
        GraphicsBackend.Direct3D11 => "Direct3D 11 FL 11.0",
        GraphicsBackend.Vulkan => "Vulkan 1.2 + Win32 surface + swapchain + SPIR-V 1.5",
        GraphicsBackend.OpenGL => "OpenGL 4.6 Core + GL_ARB_gl_spirv",
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };
}
