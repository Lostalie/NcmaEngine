using System.Diagnostics;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Animation.Native;
using Ncma.Assets;
using Ncma.Export;
using Ncma.Export.Physics;
using Ncma.Export.Rendering;
using Ncma.Extensions.Hosting;
using Ncma.Gameplay;
using Ncma.Interop;
using Ncma.Physics;
using Ncma.Platform;
using Ncma.Rendering;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scripting;
using Ncma.Ui;
using Ncma.Ui.Rendering;

internal static unsafe partial class Program
{
    private const int Heat = 64, Samples = 256;
    private sealed record Percentiles(int Count, double P50, double P95, double P99);
    private static Percentiles Percent(double[] values)
    {
        Check(values.Length > 0 && values.All(v => double.IsFinite(v) && v >= 0), "Invalid timing");
        Array.Sort(values);
        double P(int rank) => values[(rank * values.Length + 99) / 100 - 1];
        return new(values.Length, P(50), P(95), P(99));
    }

    private sealed class Cost(bool bound)
    {
        internal bool Bound => bound;
        internal readonly double[] Fixed = new double[Samples], Damage = new double[Samples], Pose = new double[Samples],
            Solver = new double[Samples], Draw = new double[Samples], Present = new double[Samples];
        internal readonly List<double> Gpu = new(Samples);
        internal long FixedAlloc, DrawAlloc, DamageBytes, DamageAlloc, PoseBytes, PoseAlloc, Resident, PrivateBytes;
        internal ulong PoseCalls, Bones, PoseResident, SolverBatches, SolverBytes, UiDraws, UiSubmits, UiUpload, UiResident;
        internal string Graph = "", Outputs = "", Bodies = "", Pixels = "";
        internal void ObserveMemory()
        {
            using var proc = Process.GetCurrentProcess();
            Resident = Math.Max(Resident, proc.WorkingSet64);
            PrivateBytes = Math.Max(PrivateBytes, proc.PrivateMemorySize64);
        }

        internal int Finished;
        internal object? Read() => Finished != 3 ? null : new
        {
            Bound, Graph, Outputs, Bodies, Pixels,
            CpuUs = new { Fixed = Percent(Fixed), Damage = Percent(Damage), Pose = Percent(Pose),
                NativeBoxStep = Percent(Solver), DrawSubmit = Percent(Draw), Present = Percent(Present) },
            GpuMs = Gpu.Count == 0 ? null : Percent([.. Gpu]),
            Bytes = new { DamageBytes, PoseBytes, SolverBytes, UiUpload },
            ManagedOwnerAllocated = new { DamageAlloc, PoseAlloc, FixedAlloc, DrawAlloc },
            Native = new { PoseCalls, Bones, SolverBatches, UiDraws, UiSubmits },
            Residency = new { PoseResident, UiResident, ProcessWorkingSet = Resident, PrivateBytes }
        };
    }

    private sealed class HotLifetime : IManagedExtension
    {
        public int Starts, Stops;
        public void Start(ExtensionAccess access) => ++Starts;
        public void Dispose() => ++Stops;
    }

    // Same strongly typed buffers/delegates for both paths. Neither callback takes an extension handle.
    private sealed class RelayKernels(PoseKernel kernel, PoseRig rig, PoseClip clip)
    {
        private readonly int[] health = new int[4096];
        private readonly PoseSample[] requests = new PoseSample[16];
        private readonly PoseTrs[] locals = new PoseTrs[16 * 64];
        private readonly Matrix4x4[] models = new Matrix4x4[16 * 64];

        internal void Damage(ScheduleContext context)
        {
            int tick = (int)context.Tick;
            for (int i = 0; i < health.Length; ++i)
                health[i] = Math.Max(0, (health[i] > 0 ? health[i] : 100) - ((i + tick) % 17 + 1));
        }

        internal void Sample(ScheduleContext context)
        {
            for (int i = 0; i < requests.Length; ++i)
            {
                double t = ((int)context.Tick + i) % 60 / 60.0;
                requests[i] = new(rig, clip, new(t, t, 1));
            }
            if (kernel.Sample(requests, locals, models) != models.Length) throw new InvalidOperationException();
        }

        internal string Output()
        {
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            digest.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(health.AsSpan()));
            digest.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(models.AsSpan()));
            Check(health.Distinct().Count() > 1 && models[^1].M41 > 0 && models[^1].M42 > 60, "Active jobs");
            return Convert.ToHexString(digest.GetHashAndReset());
        }
    }

    private static double Micro(long ticks) => 1_000_000.0 * ticks / Stopwatch.Frequency;
    private static void RunScheduled(Cost result, PluginAnalysis analysis, string animation, string fixtureRoot)
    {
        using var kernel = new PoseKernel(animation, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(animation))));
        var rest = new ImportTransform(Vector3.Zero, Quaternion.Identity, Vector3.One);
        using var rig = kernel.CreateRig(new(Enumerable.Range(0, 64).Select(i =>
            new ImportBone("joint" + i, i - 1, i == 0 ? rest : rest with { Position = Vector3.UnitY })).ToArray()));
        using var clip = kernel.CreateClip(rig, new(64, new("move", 1,
            [new(0, [new(0, rest), new(1, rest with { Position = Vector3.UnitX })])])));
        var hot = new RelayKernels(kernel, rig, clip);
        RuntimeJob[] jobs = [new(new("damage", 0, ScheduleAffinity.OwnerThread, [], [], []), hot.Damage),
            new(new("pose", 0, ScheduleAffinity.OwnerThread, [], [], []), hot.Sample)];
        var registry = CompositionRegistry.Build();
        using var scripts = new ScriptCatalogService();
        void Measure(Func<PlayStatus> step, Func<ScheduleReport> inspect)
        {
            PoseStatistics before = default;
            for (int i = -Heat; i < Samples; ++i)
            {
                if (i == 0) before = kernel.Statistics;
                long bytes = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
                var status = step();
                long elapsed = Stopwatch.GetTimestamp() - start, allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
                Check(status.State == PlayState.Running && status.Tick == (ulong)(i + Heat + 1), "Step " + i);
                if (i < 0) continue;
                result.Fixed[i] = Micro(elapsed);
                result.FixedAlloc += allocated;
                var report = inspect();
                Check(report.State == "committed" && report.AttemptTick == status.Tick && report.Tasks.Length == 2, "Task receipt");
                result.Graph = report.GraphHash;
                var a = report.Tasks.Single(x => x.TaskId == "damage");
                var b = report.Tasks.Single(x => x.TaskId == "pose");
                result.Damage[i] = Micro(a.ElapsedTimestampTicks);
                result.Pose[i] = Micro(b.ElapsedTimestampTicks);
                result.DamageBytes += a.Bytes!.Value;
                result.PoseBytes += b.Bytes!.Value;
                result.DamageAlloc += a.AllocatedBytes!.Value;
                result.PoseAlloc += b.AllocatedBytes!.Value;
            }
            var after = kernel.Statistics;
            result.PoseCalls = after.SampleCalls - before.SampleCalls;
            result.Bones = after.SampledBones - before.SampledBones;
            result.PoseResident = after.RetainedBytes;
            result.Outputs = hot.Output();
            result.ObserveMemory();
        }

        if (result.Bound)
        {
            var graph = new RuntimeBuildGraph(analysis, "cost");
            var lifetime = new HotLifetime();
            RuntimeTarget target = new(RuntimeCore.Minimal, [new("game.relay", null) { Jobs = [.. jobs] }],
                scripts, new([], [], [], []), [new(graph.Resolution.Plan.StartupOrder.Single(), c => c.Attach(lifetime))]);
            using (var session = graph.Prepare(target, registry, scripts))
            {
                session.Start();
                Measure(session.AdvanceFixedStep, session.InspectSchedule);
                Check(lifetime.Starts == 1 && lifetime.Stops == 0, "Lifetime must not be revisited by Play");
            }
            Check(lifetime.Stops == 1, "One cold close");
        }
        else
        {
            var document = new SceneDocument(components: registry);
            document.RestoreSnapshot(SceneDocumentCodec.Decode(File.ReadAllBytes(Path.Combine(fixtureRoot, FlatFile))));
            var instance = document.BakeRuntime(document.Revision).Image.Instantiate(registry);
            var graph = ScheduleGraph.Compile(registry, jobs.Select(j => j.Task), []);
            using var executor = new ScheduleExecutor(instance.World, graph, jobs.Select(j => new ScheduleKernel(j.Task.Id, j.Execute)), []);
            using var play = new PlaySession(instance, FrameTimePolicy.Strict, advanceMode: PlayAdvanceMode.FixedSteps);
            play.ConfigureSchedule(executor);
            play.Start(scripts.Instantiate);
            Measure(play.AdvanceFixedStep, executor.Inspect);
        }
    }

    private static void RunBox(Cost result, PluginAnalysis analysis, string plugins)
    {
        Box2D[] boxes = Enumerable.Range(0, 128).Select(i => new Box2D
        {
            Correlation = (ulong)i + 1, Position = new(i % 16 * 2, 4 + i / 16 * 2), HalfExtents = new(.4f, .4f),
            Density = 1, Dynamic = 1
        }).ToArray();
        var states = new BodyState2D[boxes.Length];
        void Measure(Func<ulong> step, Func<PhysicsWorldInspection> inspect)
        {
            PhysicsCounters before = default;
            for (int i = -Heat; i < Samples; ++i)
            {
                if (i == 0) before = inspect().Native;
                ulong tick = step();
                Check(tick == (ulong)(i + Heat + 1), "Physics step");
                var stats = inspect();
                Check(stats.SnapshotValid && stats.PublishedSequence == tick && stats.Native.Errors == 0 &&
                    stats.Native.LiveBodies == (ulong)boxes.Length && stats.Native.LiveJobs == 0, "Solver state");
                if (i >= 0) result.Solver[i] = 1000 * stats.Native.LastStepMilliseconds;
            }
            var after = inspect().Native;
            result.SolverBatches = after.Batches - before.Batches;
            result.SolverBytes = after.CopiedBytes - before.CopiedBytes;
            result.ObserveMemory();
        }
        if (result.Bound)
        {
            using var scripts = new ScriptCatalogService();
            RuntimeTarget target = new(RuntimeCore.Minimal, [], scripts, new([], [], [], []), []);
            using var preview = PhysicsPreview.Prepare(new(analysis, "bodies"), target, CompositionRegistry.Build(), scripts, plugins, boxes);
            preview.Session.Start();
            Measure(() => preview.Session.AdvanceFixedStep().Tick, () => preview.Inspect().Box2D!);
            Check(preview.CopyStates2D(states) == boxes.Length, "Bound body set");
        }
        else
        {
            using var service = new PhysicsService(plugins, PhysicsSolvers.Box2D);
            using var world = service.CreateWorld(PhysicsSimulationSettings.TwoD);
            world.CreateBoxes2D(boxes, new PhysicsBodyReference[boxes.Length]);
            world.Resume();
            Measure(world.Step, world.Inspect);
            Check(world.CopyStates2D(states) == boxes.Length, "Direct body set");
        }
        Check(states.All(b => b.Sequence == Heat + Samples && b.Position.Y < 0), "Dynamic positions");
        result.Bodies = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(states.Select(s =>
            new { s.Correlation, s.Sequence, X = s.Position.X, Y = s.Position.Y, Vx = s.Velocity.X, Vy = s.Velocity.Y, s.Angle }))));
    }

    private static void RunDraw(Cost result, PluginAnalysis analysis, Guid project, string plugins)
    {
        using var loader = new PluginLoader();
        loader.Load(plugins, [new("platform", ModuleKind.Platform, "NcmaPlatform.dll", "NcmaPlatform.dll", 1, 0, []),
            new("renderer", ModuleKind.Renderer, "NcmaRenderer.dll", "NcmaRenderer.dll", 1, 2, ["platform"])]);
        using var window = new PlatformWindow(loader.Modules.Single(m => m.Kind == ModuleKind.Platform), "M9 costs", 256, 256, false);
        using var renderer = new RendererSession(loader.Modules.Single(m => m.Kind == ModuleKind.Renderer), window, 256, 256, pureUi: true);
        var view = new UiViewport(256, 256, 1, default);
        using var hud = PreviewHud(plugins, project, true);
        void Measure(Action<ulong> submit)
        {
            UiRenderStats before = default;
            ulong last = 0;
            for (int i = -Heat; i < Samples; ++i)
            {
                if (i == 0) before = renderer.UiStats;
                ulong frame = (ulong)(i + Heat + 1);
                long allocated = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
                submit(frame);
                long elapsed = Stopwatch.GetTimestamp() - start;
                allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
                start = Stopwatch.GetTimestamp();
                renderer.Present();
                long present = Stopwatch.GetTimestamp() - start;
                renderer.WaitIdle(); // Explicit test fence, never included in submit or Present.
                var stats = renderer.Stats;
                Check(stats.SubmittedFrames == frame && stats.Presents == frame && stats.ValidationErrors == 0, "Draw sequence");
                if (i < 0) continue;
                result.Draw[i] = Micro(elapsed);
                result.Present[i] = Micro(present);
                result.DrawAlloc += allocated;
                var gpu = renderer.ReadGpuTimingSnapshot(GpuTimingDomain.MainSubmissionBeforePresent).LastResolved.Timing;
                if (gpu.IsValid && gpu.Sequence > last && gpu.OriginFrame > Heat && gpu.OriginFrame <= frame)
                {
                    result.Gpu.Add(gpu.Milliseconds);
                    last = gpu.Sequence;
                }
            }
            var after = renderer.UiStats;
            result.UiSubmits = after.Submits - before.Submits;
            result.UiDraws = after.Draws - before.Draws;
            result.UiResident = after.ResidentBytes;
            result.UiUpload = after.UploadedBytes - before.UploadedBytes;
            result.ObserveMemory();
            submit(Heat + Samples + 1);
            var pixels = new byte[256 * 256 * 4];
            renderer.Capture(pixels);
            renderer.Present();
            renderer.WaitIdle();
            Check(pixels[(16 * 256 + 16) * 4] != pixels[0], "Visible HUD");
            result.Pixels = Convert.ToHexString(SHA256.HashData(pixels));
        }
        if (result.Bound)
        {
            using var scripts = new ScriptCatalogService();
            RuntimeTarget target = new(RuntimeCore.Minimal, [], scripts, new([], [], [], []), []);
            var graph = new RuntimeBuildGraph(analysis, "flat");
            var preview = new RenderPreview(graph, renderer, plugins, view, new Dictionary<string, RenderInput> { [FlatFile] = new(hud) });
            using var session = graph.Prepare(preview.Bind(target), CompositionRegistry.Build(), scripts);
            session.Start();
            Measure(frame => preview.Submit(frame, view));
        }
        else
        {
            using var ui = new SceneUiPresentation();
            ui.Prepare(hud, renderer, plugins, view);
            Measure(frame => { ui.PrepareView(view); ui.Submit(frame, overlay: false); });
        }
    }

    private static int HotPaths(string plugins, string animation, string output)
    {
        var fixture = new SceneGpuFixture(Path.GetFullPath(output));
        var analysis = ViewProject(fixture, fixture.Scene().Item1, costFixture: true);
        var runs = new Cost[] { new(false), new(true), new(true), new(false) };
        string evidence = Path.Combine(fixture.Root, "hot.json");
        var harness = new CaseHarness("M9 binding costs");
        harness.Case("No cold path in dispatch", () => DispatchBoundary.Verify(fixture.Root));
        foreach (var row in runs)
        {
            harness.Case("Schedule " + row.Bound, () => { RunScheduled(row, analysis, animation, fixture.Root); ++row.Finished; });
            harness.Case("Box " + row.Bound, () => { RunBox(row, analysis, plugins); ++row.Finished; });
            harness.Case("Draw " + row.Bound, () => { RunDraw(row, analysis, fixture.Project, plugins); ++row.Finished; });
        }
        File.WriteAllBytes(evidence, JsonSerializer.SerializeToUtf8Bytes(new { Heat, Samples, Stopwatch.Frequency,
            Rows = runs.Select(c => c.Read()) }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("M9 cost evidence: " + evidence);
        harness.Case("Identical content, work and valid measurements", () =>
        {
            var first = runs[0];
            foreach (var r in runs)
            {
                Check(r.Finished == 3 && r.Outputs == first.Outputs && r.Bodies == first.Bodies &&
                    r.Pixels == first.Pixels && r.Graph == first.Graph, "Work does not match");
                Check(r.PoseCalls == Samples && r.Bones == Samples * 1024 && r.UiSubmits == Samples &&
                    r.UiDraws == first.UiDraws && r.UiDraws >= Samples && r.UiUpload == 0 &&
                    r.SolverBatches == first.SolverBatches && r.SolverBytes == first.SolverBytes &&
                    r.PoseResident == first.PoseResident && r.UiResident == first.UiResident &&
                    r.PoseResident > 0 && r.UiResident > 0, "ABI/retention regression");
                Check(r.DamageBytes == 0 && r.PoseBytes == 0 && r.DamageAlloc == 0 && r.PoseAlloc == 0, "Callback allocation");
                Check(r.Gpu.Count >= Samples * 3 / 4 && Percent([.. r.Gpu]).P95 < 16.667, "GPU sample coverage/time");
            }
        });
        harness.Case("Fixed load budget", () =>
        {
            var direct = runs.Where(r => !r.Bound).ToArray();
            var bound = runs.Where(r => r.Bound).ToArray();
            Check(runs.All(c => c.Finished == 3), "Comparison unavailable");
            void Cap(string name, Func<Cost, double[]> metric, double allowance)
            {
                var a = Percent([.. direct.SelectMany(metric)]);
                var b = Percent([.. bound.SelectMany(metric)]);
                Check(a.P95 > 0 && b.P95 > 0 && b.P95 <= 1.5 * a.P95 + allowance,
                    $"{name} p95 us: direct={a.P95}, bound={b.P95}, allowance={allowance}");
            }
            Cap("step", r => r.Fixed, 50);
            Cap("damage", r => r.Damage, 5);
            Cap("pose", r => r.Pose, 15);
            Cap("box", r => r.Solver, 10);
            Cap("draw", r => r.Draw, 50);
            Check(bound.Sum(x => x.FixedAlloc + x.DrawAlloc) <= direct.Sum(x => x.FixedAlloc + x.DrawAlloc) +
                2 * Samples * 64, "Added per-frame allocation");
        });
        return harness.Finish();
    }
}
