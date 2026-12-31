using System.Runtime.InteropServices;
using System.Text.Json;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Player.App;
using Ncma.Rendering;
using Ncma.Runtime;

internal static unsafe partial class Program
{
    // Only load the dedicated, separately built negative fixture. Never mutate an SDK or a game.
    private static int GraphicsFaults(string name, string deployment, string probes, string folder)
    {
        var backend = GraphicsBackends.Parse(name);
        var output = Path.GetFullPath(folder);
        Check(!Directory.Exists(output), "fresh fault evidence directory");
        var plugins = Directory.CreateDirectory(Path.Combine(output, "plugins")).FullName;
        var root = Path.GetFullPath(deployment);
        var release = Path.Combine(backend == GraphicsBackend.Direct3D11 ? root : Path.Combine(root,"backends",name), "plugins");
        const string file = "NcmaRenderer.dll";
        const string export = "ncma_test_graphics_fault";
        Check(File.ReadAllBytes(Path.Combine(release,file)).AsSpan().IndexOf("ncma_test_graphics_fault"u8)<0,
            "probe export present in production module");
        foreach (string library in new[] { "NcmaPlatform.dll", "glfw3.dll", "vulkan-1.dll" })
        {
            if (library == "vulkan-1.dll" && backend != GraphicsBackend.Vulkan) continue;
            File.Copy(Path.Combine(release,library),Path.Combine(plugins,library));
        }
        var testModule = Path.Combine(plugins,file);
        File.Copy(Path.Combine(probes,name,file),testModule);
        using var loader = new PluginLoader();
        loader.Load(plugins,[
            new("platform",ModuleKind.Platform,"NcmaPlatform.dll","NcmaPlatform.dll",1,5,[]),
            new("renderer",ModuleKind.Renderer,"NcmaRenderer.dll","NcmaRenderer.dll",1,2,["platform"])]);
        var module = loader.Modules.Single(m=>m.Kind==ModuleKind.Renderer);
        var platform = loader.Modules.Single(m=>m.Kind==ModuleKind.Platform);
        var native = NativeLibrary.Load(testModule);
        var cases = new List<object>();
        var generations = new HashSet<ulong>();
        try
        {
            var arm = (delegate* unmanaged[Cdecl]<uint,uint>)NativeLibrary.GetExport(native,export);
            void Next(uint point) => Check(arm(point)==0,"previous probe not consumed");
            using var window = new PlatformWindow(platform,"M14 isolated fault probe",64,64,false,
                context:backend==GraphicsBackend.OpenGL ? GraphicsContext.OpenGl46Debug : GraphicsContext.None);
            RendererSession Open()
            {
                var value = new RendererSession(module,window,64,64,validation:true,backend:backend.Wire(),pureUi:true);
                Check(value.Device?.Backend==backend && generations.Add(value.Device.Generation) &&
                    value.ReadFirstFailure()==null, "fresh device generation");
                return value;
            }
            void Clean() => Check(module.Status.LiveResources==0 && module.OutstandingLeases==0,"native and managed balance");
            void Submit(RendererSession device, ulong frame) =>
                device.Submit(new ClearPipeline(.2f,.3f,.4f).Build(64,64).Compile(device.Capabilities),
                    null,RenderFrame.Reference(frame,64,64));
            static PluginException Denied(Action action)
            {
                try { action(); }
                catch(PluginException error) { return error; }
                throw new InvalidOperationException("operation unexpectedly succeeded");
            }
            void Startup()
            {
                Next((uint)GpuFailureOperation.Startup);
                var error=Denied(()=>Open().Dispose());
                var fault=error.NativeDiagnostic;
                Check(fault is { Generation:>0, Frame:0, NativeCode:not null } f && f.Backend==backend.Wire() &&
                    f.Operation==(uint)GpuFailureOperation.Startup && f.Result==PluginResult.DeviceLost &&
                    RendererSession.ReadStartupFailure(module)==fault,"startup diagnosis and window rollback");
                cases.Add(new { point="startup", fault });
                Clean();
            }
            Startup();
            if (backend==GraphicsBackend.Vulkan)
            {
                Next(107);
                var queue=Denied(()=>Open().Dispose());
                Check(queue.Message=="vulkan_present_queue" && queue.Result==PluginResult.UnsupportedFeature &&
                    queue.NativeDiagnostic is { Frame:0, NativeCode:null } &&
                    GraphicsBackends.FailureGuidance(queue.Message)!.Contains("呈现队列",StringComparison.Ordinal),
                    "missing present queue must reach the host without a fabricated VkResult");
                cases.Add(new {point=queue.Message,queue.NativeDiagnostic});
                Clean();
            }
            foreach (uint point in new uint[] { 102,103 })
            {
                Next(point);
                try { Open().Dispose(); throw new Exception("mismatched device accepted"); }
                catch (Exception e) when (point==102 && e is InvalidDataException || point==103 && e is NotSupportedException)
                {
                    cases.Add(new { point=point==102 ? "identity" : "features", rejected=e.GetType().Name });
                }
                Clean();
            }
            Next(101); // A real native debug callback, not a physical GPU fault.
            using (var device=Open())
            {
                var stats=device.Stats;
                Check(stats.ValidationErrors==1 && stats.ValidationWarnings==0 &&
                    module.ReadDiagnostics().Contains("Ncma probe message",StringComparison.Ordinal),"diagnostic channel active");
                cases.Add(new { point="injected validation message", stats.ValidationErrors, stats.ValidationWarnings });
            }
            Clean();
            foreach (var phase in new[] { GpuFailureOperation.Execution, GpuFailureOperation.Readback, GpuFailureOperation.Present })
            {
                NativeFailureDiagnostic? first;
                using (var device=Open())
                {
                    Submit(device,1);
                    device.Present();
                    if(phase!=GpuFailureOperation.Execution) Submit(device,2);
                    Next((uint)phase);
                    var error = Denied(phase switch {
                        GpuFailureOperation.Execution => () => Submit(device,2),
                        GpuFailureOperation.Readback => () => device.Capture(new byte[64*64*4]),
                        _ => () => device.Present()
                    });
                    first=device.ReadFirstFailure();
                    var state=device.ReadFrameState();
                    Check(error.Result==PluginResult.DeviceLost && first is {NativeCode:not null, Frame:2} f &&
                        f.Backend==backend.Wire() && f.Operation==(uint)phase && f.Generation==state.Generation &&
                        state.Failed && !state.Active && state.AbandonedFrames==(phase==GpuFailureOperation.Execution ? 0ul : 1ul) &&
                        device.Stats.Presents==1, $"unexpected {phase} failure {first} {state}");
                    _=Denied(device.Present);
                    Check(device.ReadFirstFailure()==first,"first native fault survives rejection");
                    Check(device.Stats is { ValidationErrors:0,ValidationWarnings:0 },module.ReadDiagnostics());
                    cases.Add(new { point=phase.ToString(),first,state });
                }
                Clean();
                if(phase==GpuFailureOperation.Present) Startup(); // Reject a replacement before the next explicit open.
            }
            using (var device=Open())
            {
                var pixels=new byte[64*64*4];
                Submit(device,1);
                device.Capture(pixels);
                Check(pixels[0]==51 && pixels[2]==102,"real draw after replacement");
                device.Present();
                if(backend==GraphicsBackend.Vulkan)
                {
                    foreach (uint point in new uint[] {104,105,106})
                    {
                        Submit(device,point);
                        Next(point);
                        device.Present();
                    }
                    Submit(device,107);
                    device.Present();
                    Check(device.ReadFrameState().AbandonedFrames==1 && device.Stats.Presents==4 &&
                        device.ReadFirstFailure()==null,"outdated/suboptimal swapchain lifecycle");
                    cases.Add(new { point="swapchain", frames=device.ReadFrameState(), device.Stats.Presents });
                }
                device.WaitIdle();
                Check(device.Stats is { ValidationErrors:0,ValidationWarnings:0 },module.ReadDiagnostics());
                Next((uint)GpuFailureOperation.CompletionTimeout);
                var error = Denied(device.Dispose);
                Check(error.Result==PluginResult.ShutdownTimeout && !device.IsClosed &&
                    device.ReadFirstFailure()?.Operation==(uint)GpuFailureOperation.CompletionTimeout &&
                    module.OutstandingLeases!=0,"timeout must retain ownership");
                cases.Add(new { point="retire",diagnostic=device.ReadFirstFailure(), module.OutstandingLeases });
            }
            Next(0);
            Clean();
            window.Dispose();
            Check(platform.Status.LiveResources==0 && platform.OutstandingLeases==1,"only renderer depends on platform");
        }
        finally { NativeLibrary.Free(native); }
        var balance = new { name,cases,simulated=true,module.Status.LiveResources,module.OutstandingLeases };
        module.Dispose();
        Check(platform.OutstandingLeases==0,"module dependency lease released");
        loader.Dispose();
        if (backend==GraphicsBackend.Vulkan)
            VerifyVulkanStartup(root,output,plugins,cases);
        File.WriteAllBytes(Path.Combine(output,"faults.json"),JsonSerializer.SerializeToUtf8Bytes(balance));
        Console.WriteLine($"PASS {backend} {cases.Count} isolated checks, clean shutdown");
        return 0;
    }

    private static void VerifyVulkanStartup(string root,string output,string probes,List<object> cases)
    {
        // Exercise the development Player before it starts a World, with no real user's
        // project, report path, progress data or production module modified.
        string project=Path.Combine(root,"sample","sample.ncmaproject");
        string deploy=Path.Combine(output,"host");
        string target=Path.Combine(deploy,"backends","Vulkan");
        string native=Directory.CreateDirectory(Path.Combine(target,"plugins")).FullName;
        string assets=Path.Combine(root,"backends","Vulkan","assets","shaders");
        string programs=Directory.CreateDirectory(Path.Combine(target,"assets","shaders")).FullName;
        foreach (var file in Directory.EnumerateFiles(assets)) File.Copy(file,Path.Combine(programs,Path.GetFileName(file)));
        void Verify(string stage)
        {
            using var runner=new PlayerRunner();
            var report=runner.Run(PlayerOptions.Parse(["--project",project,"--renderer","vulkan","--ticks","4",
                "--report",Path.Combine(output,stage+".json")]),pluginRoot:Path.Combine(deploy,"plugins"),visible:false);
            Check(report.ExitCode==(stage=="build" ? 7 : 3) && report is { Tick:0, RenderedFrames:0, ShutdownErrors.Length:0, ReportError:null } &&
                report.Graphics is { Requested:"Vulkan", Actual:null, Guidance:not null } detail &&
                detail.FailedStage==stage && (stage is "loader" or "build" || detail.Compiled=="Vulkan" &&
                detail.FirstFault is { Backend:2, Frame:0, NativeCode:null } &&
                detail.Guidance.Contains("呈现队列",StringComparison.Ordinal)), "unexpected startup evidence "+stage+
                " "+JsonSerializer.Serialize(report.Graphics));
            cases.Add(new {point="player "+stage,report.Graphics,report.Tick,report.ExitCode});
        }
        Verify("build");
        File.Copy(Path.Combine(probes,"NcmaRenderer.dll"),Path.Combine(native,"NcmaRenderer.dll"));
        Verify("loader");
        var handles=new Stack<nint>();
        try
        {
            foreach (string name in new[] {"glfw3.dll","NcmaPlatform.dll","vulkan-1.dll","NcmaRenderer.dll"})
            {
                string file=Path.Combine(native,name);
                if(name!="NcmaRenderer.dll")File.Copy(Path.Combine(probes,name),file);
                handles.Push(NativeLibrary.Load(file));
            }
            var inject=(delegate* unmanaged[Cdecl]<uint,uint>)NativeLibrary.GetExport(handles.Peek(),"ncma_test_graphics_fault");
            Check(inject(107)==0,"fault arm");
            Verify("vulkan_present_queue");
            Check(inject(0)==0,"queue refusal not exercised");
        }
        finally { while(handles.TryPop(out var handle)) NativeLibrary.Free(handle); }
    }
}
