using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Assets;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Rendering;
using Ncma.Runtime;

internal static unsafe partial class Program
{
    // Tests drive only the unique HWND created by this process.
    private static class TestWindow
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern nint FindWindowW(string? cls, string title);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(nint window, out uint process);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(nint window, nint after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(nint window, out WinRect rect);
        [DllImport("user32.dll")] internal static extern bool ShowWindow(nint window, int command);
        [StructLayout(LayoutKind.Sequential)] internal struct WinRect { public int Left, Top, Right, Bottom; }
    }

    private static int GraphicsProbe(string name, string deployment, string folder, string mode)
    {
        var backend = GraphicsBackends.Parse(name);
        bool borderless = mode is "borderless" or "borderless-normal";
        bool visible = borderless || mode is "windows" or "windows-normal";
        bool validate = mode is not ("normal" or "windows-normal" or "borderless-normal");
        Check(visible || mode is "scene" or "normal" or "validation", "probe mode");
        Directory.CreateDirectory(folder);
        deployment = Path.GetFullPath(deployment);
        string path = backend == GraphicsBackend.Direct3D11 ? deployment : Path.Combine(deployment, "backends", name);
        string title = "Ncma M14 " + Guid.NewGuid().ToString("N");
        using var loader = new PluginLoader();
        loader.Load(Path.Combine(path, "plugins"), [
            new("platform", ModuleKind.Platform, "NcmaPlatform.dll", "NcmaPlatform.dll", 1, 5, []),
            new("renderer", ModuleKind.Renderer, "NcmaRenderer.dll", "NcmaRenderer.dll", 1, 2, ["platform"])]);
        var module = loader.Modules.Single(m => m.Kind == ModuleKind.Renderer);
        Check(RendererSession.CompiledBackend(module) == backend, "compiled API");
        var context = backend == GraphicsBackend.OpenGL ? validate ? GraphicsContext.OpenGl46Debug : GraphicsContext.OpenGl46 : GraphicsContext.None;
        using var window = new PlatformWindow(loader.Modules.Single(m => m.Kind == ModuleKind.Platform),
            title, 256, mode == "scene" ? 256u : 192u, visible,
            mode:borderless ? WindowMode.BorderlessPixels : WindowMode.Windowed, context: context);
        var state = window.Poll();
        Reject(() => new RendererSession(module, window, 256, 192, backend:backend == GraphicsBackend.Direct3D11 ? 2u : 1u).Dispose());
        if (mode == "scene") return VerifyScenePrograms(module,window,backend,path,folder);
        var selection = ShaderPackageSelection.Decode(File.ReadAllBytes(Path.Combine(path, RuntimeShaderFileSet.DefaultSelectionPath)));
        using var files = RuntimeShaderFileSet.Load(path, selection with { Packages = [selection.Packages.Single(p => p.Profile == "Flat2D")] });
        Check(files.Backend == backend, "program API");
        var cases = new List<object>();
        using (var renderer = new RendererSession(module, window, 256, 192, validation:validate, backend:backend.Wire(), pureUi:true))
        {
            try
            {
                var device = renderer.Device!;
                Console.WriteLine(JsonSerializer.Serialize(device));
                Check(device is { PureUi:true } && device.Backend == backend &&
                    device.Supports(DeviceFeatures.Validation) == validate, "device and validation state");
                if (backend == GraphicsBackend.Vulkan && validate)
                    Check(device!.Supports(DeviceFeatures.SyncValidation), "Vulkan sync validation");
                files.InstallSelection(renderer, () => true);
                renderer.PrepareDefaultUiShaders();
                var surface = new RendererWindowSurface(renderer);
                Check(surface.Prepare(state), "startup");
                var missing = state;
                missing.FramebufferWidth = 0;
                for (int i = 0; i < 20; i++) Check(!surface.Prepare(missing), "zero suspends");
                Check(surface.Prepare(state), "restore");
                using (var white = renderer.CreateUiImage(1,1,[255,255,255,255]))
                using (var image = renderer.CreateUiImage(2,2,[255,0,0,255, 0,255,0,255, 0,0,255,255, 255,255,0,255]))
                {
                    var builder = new UiDisplayListBuilder(renderer);
                    builder.Quad(new(Guid.NewGuid(), new(0,0,100,80), Matrix3x2.CreateTranslation(8,16), new(0,0,256,192),1,true,-1),image,new(1,1,1,1));
                    builder.Quad(new(Guid.NewGuid(), new(0,0,96,80), Matrix3x2.CreateTranslation(128,24), new(142,30,60,40),1,true,-1),white,new(1,0,0,1));
                    builder.Quad(new(Guid.NewGuid(), new(0,0,64,64), Matrix3x2.CreateTranslation(160,42), new(0,0,256,192),1,true,-1),white,new(0,0,1,.5f));
                    builder.Quad(new(Guid.NewGuid(), new(0,0,82,35), Matrix3x2.CreateTranslation(17,127), new(0,0,256,192),1,true,-1),
                        white, new(1,1,1,1), radius:8.5f);
                    using var list = builder.Build();
                    Reject(image.Dispose);
                    using var cache = renderer.CreateUiTarget(256,192);
                    renderer.SubmitUiTarget(cache,list,1,1,Vector4.Zero);
                    var offscreen = renderer.CaptureUiTarget(cache);
                    InspectCorners(offscreen, 256);
                    File.WriteAllBytes(Path.Combine(folder,"cache.rgba"),offscreen);
                    ulong frame = 2;
                    void Draw(bool capture)
                    {
                        renderer.SubmitUi(list,frame++,Vector4.Zero);
                        byte[]? rgba = null;
                        if (capture)
                        {
                            rgba = new byte[checked((int)(state.FramebufferWidth * state.FramebufferHeight * 4))];
                            renderer.Capture(rgba);
                        }
                        renderer.Present();
                        if (rgba == null) return;
                        File.WriteAllBytes(Path.Combine(folder,$"frame-{frame-1}.rgba"), rgba);
                        InspectCorners(rgba,state.FramebufferWidth);
                        cases.Add(new { frame=frame-1, state.FramebufferWidth, state.FramebufferHeight,
                            sha256=Convert.ToHexString(SHA256.HashData(rgba)) });
                        if (state.FramebufferWidth == 256 && state.FramebufferHeight == 192)
                            Check(offscreen.SequenceEqual(rgba), "identical direct and cached UI");
                    }
                    Draw(true);
                    for (int i=0;i<24;i++) Draw(false);
                    if (visible && !borderless)
                    {
                        nint hwnd = TestWindow.FindWindowW(null,title);
                        Check(hwnd!=0 && TestWindow.GetWindowThreadProcessId(hwnd,out uint pid)!=0 && pid==Environment.ProcessId,"own window");
                        for(int i=0;i<20;i++)
                        {
                            int width=i%2==0 ? 337+i : 256, height=i%2==0 ? 221+i : 192;
                            Check(TestWindow.GetWindowRect(hwnd,out var rect),"window bounds");
                            Check(TestWindow.SetWindowPos(hwnd,0,0,0,rect.Right-rect.Left+width-(int)state.Width,
                                rect.Bottom-rect.Top+height-(int)state.Height,0x16),"resize");
                            state=window.Poll();
                            Check(state.Width==width && state.Height==height && surface.Prepare(state),"resize pixels");
                            Draw(true);
                            if (i % 5 != 0) continue;
                            _=TestWindow.ShowWindow(hwnd,7);
                            state=window.Poll();
                            Check(!surface.Prepare(state),"actual minimize");
                            _=TestWindow.ShowWindow(hwnd,4);
                            state=window.Poll();
                            Check(surface.Prepare(state),"actual restore");
                            Draw(true);
                        }
                    }
                    Draw(true);
                    if (borderless)
                    {
                        nint hwnd = TestWindow.FindWindowW(null,title);
                        Check(hwnd!=0 && TestWindow.GetWindowThreadProcessId(hwnd,out uint pid)!=0 && pid==Environment.ProcessId &&
                            state.FramebufferWidth==256 && state.FramebufferHeight==192,"borderless physical size");
                        _=TestWindow.ShowWindow(hwnd,7);
                        state=window.Poll();
                        Check(!surface.Prepare(state),"suspend borderless");
                        window.RequestClose();
                        state=window.Poll();
                        Check(state.CloseRequested!=0 && state.Minimized!=0,"close while minimized");
                    }
                    renderer.WaitIdle();
                    Check(renderer.UiStats.PureUi==1 && renderer.PipelineStats.Pipelines==0 && renderer.SkinStats.Meshes==0,
                        "pure UI has no geometry or skin");
                }
                renderer.WaitIdle();
                var stats = renderer.Stats;
                var ui = renderer.UiStats;
                Check(ui is { Images:0, Lists:0 } && stats.Presents>=26,"release and real presents");
                Check(stats is { ValidationErrors:0, ValidationWarnings:0 }, "API validation " + module.ReadDiagnostics());
                File.WriteAllBytes(Path.Combine(folder,"graphics.json"), JsonSerializer.SerializeToUtf8Bytes(
                    new { name, mode, device, stats, ui, cases, state.Minimized, state.CloseRequested, frame=renderer.ReadFrameState() }, new JsonSerializerOptions{IncludeFields=true}));
                Console.WriteLine($"PASS {backend} {mode} {stats.Presents} presents, {cases.Count} probes, validation 0/0.");
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                Console.Error.WriteLine(module.ReadDiagnostics());
                Console.Error.WriteLine(JsonSerializer.Serialize(renderer.ReadFirstFailure()));
                if (renderer.ReadFrameState() is { Active:true, Failed:false } f) renderer.AbandonFrameForShutdown(f.Frame);
                throw;
            }
        }
        return 0;
    }

    private static void InspectCorners(byte[] bytes, uint width)
    {
        void Expect(int x,int y,int r,int g,int b)
        {
            int offset=checked((int)((y*width+x)*4));
            Check(Math.Abs(bytes[offset]-r)<=2 && Math.Abs(bytes[offset+1]-g)<=2 && Math.Abs(bytes[offset+2]-b)<=2,
                $"anchor ({x},{y}) got {bytes[offset]} {bytes[offset+1]} {bytes[offset+2]} expected {r} {g} {b}");
        }
        Expect(12,20,255,0,0); Expect(102,20,0,255,0); Expect(12,91,0,0,255); Expect(102,91,255,255,0);
        Expect(140,37,0,0,0); Expect(145,37,255,0,0); Expect(170,50,127,0,128);
        Expect(175,78,0,0,128); Expect(233,80,0,0,0);
        Expect(17,127,0,0,0); Expect(25,140,255,255,255);
    }
}
