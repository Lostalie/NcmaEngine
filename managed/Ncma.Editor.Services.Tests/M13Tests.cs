using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Gameplay;
using Ncma.Interop;
using Ncma.Text;
using Ncma.Rendering;
using H = Ncma.Player.App;

internal static class M13Tests
{
    private static readonly Guid Project = Guid.NewGuid(), Session = Guid.NewGuid(), World = Guid.NewGuid();
    private static readonly string Hash = new('A', 64), Other = new('B', 64);
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }
    private static void Reject(Action action, string reason)
    {
        try { action(); }
        catch (Exception e) when (e is InvalidDataException or IOException or JsonException or ArgumentException)
        { return; }
        throw new Exception("accepted " + reason);
    }

    // Same read-only service as the editor. Never load a supplied assembly, start
    // an apphost, follow an unbound archive or write over an earlier report.
    internal static int Review(string[] args)
    {
        try
        {
            var output = Path.GetFullPath(args[3]);
            var left = Path.GetFullPath(args[1]);
            if (args[0] == "--m13-package-review")
            {
                var result = new PackageComparison(PackageReview.Open(left), PackageReview.Open(Path.GetFullPath(args[2])));
                int selected = result.Changes.ToList().FindIndex(c => c.File == "plugins/NcmaPhysics.dll");
                result.Export(output, Math.Max(0, selected));
                Console.WriteLine(string.Join(Environment.NewLine, result.Overview().Take(4)));
            }
            else
            {
                var trace = PerformanceTrace.Open(left);
                var candidate = args[2] == "-" ? null : PerformanceTrace.Open(Path.GetFullPath(args[2]));
                int selected = trace.Select(ProfileFilter.Slowest).FirstOrDefault();
                trace.Export(output, selected, candidate);
                Console.WriteLine(string.Join(Environment.NewLine, trace.Overview().Take(10)));
            }
            return 0;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Console.Error.WriteLine("Review failed: " + ex.Message);
            return 1;
        }
    }

    internal static IEnumerable<(string, Action)> Cases(string folder, string root, string plugins)
    {
        yield return ("P01 align events, reject changed input/progress/content and missing marker", Alignment);
        yield return ("P02 nearest rank, discontinuities, waits, pause and long capture", Timeline);
        yield return ("P02 nested preference and progress writes, incomplete writes and invalid intervals", RecordFiles);
        yield return ("P03 pending, repeat, disjoint, delayed origin, failed query and new generation", Gpu);
        yield return ("P04 retained, reused, retired, rebuild and incomplete inventories", Resources);
        yield return ("P04 actual draw to object, mesh and material textures across a scene switch", Bindings);
        yield return ("P04 release repeated DirectWrite file copies with overlapping text", () => FontResidency(root, plugins));
        yield return ("P05 bounded queue, byte and frame budgets, device full, interruption and untrusted data", Reliability);
        yield return ("P06 v1 writer compatibility and local process counters", RecorderCosts);
        yield return ("P06 retire, reuse and close silent audio outputs", AudioOutputs);
        yield return ("P08 staged input budgets, cancellation, exclusive handoff and failure", () => ReviewedInputs(folder));
        yield return ("P09 editor opens both records, filters a retry, compares, exports, and closes", () => Files(folder));
    }

    // Keep a previous scene's text alive while repeatedly preparing, discarding and
    // rejecting new fonts. Handle counts alone miss DirectWrite's retained file copies.
    private static void FontResidency(string root, string plugins)
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(root, "tests/M12/HarborSC.ttf"));
        var asset = new FontAsset(Guid.NewGuid(), bytes, "M12 Harbor SC test fixture", false);
        var malformed = new FontAsset(Guid.NewGuid(), new byte[40], "invalid test fixture", false);
        using var loader = new PluginLoader();
        loader.Load(plugins, [new("ncma.text", ModuleKind.Text, "NcmaText.dll", "NcmaText.dll", 1, 0, [])]);
        var module = loader.Modules.Single();
        using (var service = new TextService(module))
        {
            using var held = service.CreateFont(asset);
            using var anchor = service.Prepare(held, "HUD 100", 18, 120, 36);
            var expected = anchor.CopyRgba();
            Check(expected.Any(b => b != 0) && anchor.Metrics.ContentWidth > 0, "original glyphs");
            void Visit()
            {
                using (var font = service.CreateFont(asset))
                {
                    using var text = service.Prepare(font, anchor.Text, 18, 120, 36);
                    Check(anchor.Metrics.ContentWidth == text.Metrics.ContentWidth &&
                          expected.AsSpan().SequenceEqual(text.CopyRgba()), "font changed on reload");
                    try { font.Dispose(); throw new InvalidDataException("released pinned font"); }
                    catch (PluginException e) when (e.Result == PluginResult.Busy) { }
                }
                try { using var unused = service.CreateFont(malformed); throw new InvalidDataException("accepted invalid font"); }
                catch (PluginException e) when (e.Phase == "create_font") { }
                Check(module.Status.LiveResources == 2 && expected.AsSpan().SequenceEqual(anchor.CopyRgba()),
                    "overlapping font lifetime");
            }

            for (int i = 0; i < 8; ++i) Visit();
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            long start = process.PrivateMemorySize64;
            for (int i = 0; i < 96; ++i) Visit();
            process.Refresh();
            long growth = process.PrivateMemorySize64 - start;
            Console.WriteLine($"P04 font reloads=96 bytes={bytes.Length} privateDelta={growth}");
            Check(growth <= 64L * 1024 * 1024, "font reload private memory review threshold exceeded");
        }
        Check(module.Status.LiveResources == 0, "font resources after shutdown");
    }

    private static void ReviewedInputs(string folder)
    {
        string root = Path.Combine(folder, "reviewed");
        Directory.CreateDirectory(root);
        KeyValuePair<string, byte[]>[] inputs = [
            new("ref/first.dll", [1, 2]), new("ref/second.dll", [3, 4]), new("ref/last.dll", [5, 6])
        ];
        string PathOf(string key) => Path.Combine(root, key);
        void Exclusive(string key)
        {
            using var handle = File.Open(PathOf(key), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }
        var seen = new List<string>();
        using (var stage = new Ncma.Export.CookFiles(root, 6))
        {
            stage.PutReviewed(inputs, (key, data) =>
            {
                Check(File.ReadAllBytes(PathOf(key)).SequenceEqual(data), "changed reviewed bytes");
                if (seen.Count == 0) Reject(() => Exclusive("ref/last.dll"), "early release");
                seen.Add(key);
            }, default);
            Check(seen.SequenceEqual(inputs.Select(item => item.Key)), "verification order");
            Reject(() => stage.Put("overflow.dll", [7]), "bypassed combined budget");
        }
        Check(!File.Exists(PathOf("overflow.dll")), "budget left unreviewed output");
        using (var stage = new Ncma.Export.CookFiles(root, 1024))
        {
            Reject(() => stage.PutReviewed([new("ref/partial.dll", [9]), inputs[0]],
                (_, _) => throw new Exception("verified incomplete batch"), default), "replacement");
            Check(File.ReadAllBytes(PathOf("ref/first.dll")).SequenceEqual(inputs[0].Value), "overwrote occupant");
            Exclusive("ref/partial.dll");
        }
        using var cancelled = new CancellationTokenSource();
        using (var stage = new Ncma.Export.CookFiles(root, 1024))
        {
            int verified = 0;
            try
            {
                stage.PutReviewed([new("ref/stop-a.dll", [7]), new("ref/stop-b.dll", [8])],
                    (_, _) => { verified++; cancelled.Cancel(); }, cancelled.Token);
                throw new Exception("cancelled verification completed");
            }
            catch (OperationCanceledException e) when (e.CancellationToken == cancelled.Token) { }
            Check(verified == 1, "verification after cancellation");
            Exclusive("ref/stop-a.dll");
            Exclusive("ref/stop-b.dll");
        }
        using (var stage = new Ncma.Export.CookFiles(root, 1024))
        {
            Reject(() => stage.PutReviewed([new("ref/check-a.dll", [1]), new("ref/check-b.dll", [2])],
                (_, _) => throw new IOException("verification failed"), default), "failed verification");
            Exclusive("ref/check-a.dll");
            Exclusive("ref/check-b.dll");
        }
    }

    private static H.TraceHeader Header() => new(1, Guid.NewGuid(), Project, "demo", Hash, "Release",
        Hash, "Windows", "lab", "test", "1", "dx11", false, false, "High", 1200, 800, 1,
        60, 1d/60, 1000, "Console", Hash, Hash, 40, "net8.0", Hash, Hash, Hash, null, "Flat2D", null);
    private static H.TraceFooter End() => new(0,0,0,0,0,0,0,0,0,0,0,Hash,null,33,4,true,Hash,Other);
    private static H.TraceFrame Frame(ulong loop, H.TraceEvent flag = 0, long work = 7, long wait = 0)
    {
        long start = checked((long)loop * 100);
        var phases = new LoopPhaseTicks(0,0,0,0,0,0,work,0,0,wait);
        return new(new(loop, loop, LoopCostOutcome.Completed, start, start+work+wait, 512, phases, null, null, null),
            Session, World, 0, 0, false, false, false, false, "lighthouse", 1,
            new("lighthouse",1,false,"signal",1,0,0,1,0,0,false,false,100,0,0,1,0,0,0,false,0),
            flag,0,[],new(new(Session,World,loop,loop,SimulationAdvanceKind.Frame,PlayState.Running,
                0,0,true,true,0,work,512),null),null,null,null,1200,800,1);
    }

    private static byte[] Encode(H.TraceFrame[] rows, H.TraceHeader? header = null, int limit = 32768,
        long bytes = 128L * 1024 * 1024)
    {
        var memory = new MemoryStream();
        using var writer = new H.TraceWriter(header ?? Header(), memory, 1024, limit, bytes);
        foreach (var row in rows) writer.Publish(row);
        _ = writer.Finish(End());
        return memory.ToArray();
    }
    private static PerformanceTrace Read(byte[] bytes) => PerformanceTrace.Read(new MemoryStream(bytes, false));
    private static H.TraceFrame[] Route() =>
        [Frame(1,H.TraceEvent.Checkpoint), Frame(2,H.TraceEvent.Defeat), Frame(3,H.TraceEvent.Retry,49), Frame(4)];

    private static void RecorderCosts()
    {
        static void Same<T>(T value, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> shape)
        {
            var reference = JsonSerializer.SerializeToUtf8Bytes(value, H.TraceFormat.Json);
            Check(reference.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(value, shape)), "changed v1 JSON");
        }
        var output = H.TraceOutputJson.Default;
        Same(Header() with { Profile = "灯塔" }, output.TraceHeader);
        Same(End(), output.TraceFooter);
        var sample = Frame(1) with { Progress = new(1,1,52,3,1,1), Characters = [], Planes = [] };
        Same(sample, output.TraceFrame);
        foreach (bool reuse in new[] { false, true })
        {
            var data = Encode([sample, Frame(2)], Header() with { ReusesBuffer = reuse });
            var trace = Read(data);
            Check(trace.Complete && trace.Count == 2 && trace.Frames[0].Progress?.Total == 3 &&
                trace.Frames[1].Progress == null, "buffer carried a field across records");
        }
        var counters = H.ProfileProcess.Read();
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        Check(counters.Private > 0 && counters.WorkingSet > 0 && counters.Handles > 0 &&
            Math.Abs(process.PrivateMemorySize64 - counters.Private) < 32L * 1024 * 1024 &&
            Math.Abs(process.WorkingSet64 - counters.WorkingSet) < 32L * 1024 * 1024 &&
            Math.Abs(process.HandleCount - counters.Handles) <= 32, "current process counter layout");
    }

    private static void AudioOutputs()
    {
        if (!OperatingSystem.IsWindows()) return;
        var bytes = WindowsGameTests.Cue(false);
        bytes.AsSpan(44).Clear();
        var wave = GameWave.Decode(bytes);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(24), 48000);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(28), 96000);
        var otherRate = GameWave.Decode(bytes);
        using var old = new H.GameAudio();
        using var next = new H.GameAudio();
        old.Play(wave, Ncma.CuePriority.Action, gain:0);
        Check(old.ActiveVoices == 0 && old.Played == 0 && old.Unavailable == 0, "silent gain opened a port");
        old.Play(wave, Ncma.CuePriority.Action);
        if (old.Unavailable != 0)
        {
            Check(old.Unavailable == 1 && old.ActiveVoices == 0 && old.IdleOutputs == 0, "unavailable device retained");
            Console.WriteLine("No WinMM output. Reuse needs the DX11 replay host.");
            return;
        }
        old.Release(next);
        Check(old.ActiveVoices == 0 && old.IdleOutputs == 0 && next.IdleOutputs == 1 &&
            next.Played == 0 && next.ActiveVoices == 0, "retirement handed over a live voice");
        next.Play(otherRate, Ncma.CuePriority.Action);
        Check(next.ReusedOutputs == 0 && next.IdleOutputs == 1, "mixed rates shared an output");
        next.Play(wave, Ncma.CuePriority.Critical, Ncma.CueGroup.Interface, 5000);
        Check(next.ReusedOutputs == 1 && next.IdleOutputs == 0 && next.Interface == 1 && next.Dropped == 0,
            "compatible output not reused");
        next.Pause(true);
        next.Release(old);
        Check(old.IdleOutputs == 1 && next.ActiveVoices == 0, "paused effect crossed a level");
        old.Pause(false, true);
        Check(old.IdleOutputs == 0, "suspended output retained");
        old.Pause(false);
        for (int i = 0; i < 4; ++i) old.Play(wave, Ncma.CuePriority.Action);
        old.Release(next);
        Check(old.ActiveVoices == 0 && next.IdleOutputs == 2, "standby capacity exceeded");
        next.Expire(Environment.TickCount64 + 2001);
        Check(next.IdleOutputs == 0 && next.ActiveVoices == 0, "expired output retained");
    }

    private static void RecordFiles()
    {
        var count = new H.RecordClock();
        Check(count.Capture() == null, "no fabricated disk samples");
        using (var ok = count.Begin(24)!)
        {
            ok.Flushing();
            ok.CheckedFlush();
            ok.Switching();
            ok.Committed();
        }
        using (var failed = count.Begin(30)!) failed.Flushing();
        Check(count.Capture() is { Attempts:2, Saved:1, EncodedBytes:54 } cost &&
            cost.Flush >= 0 && cost.Publish >= 0 && cost.Total >= cost.Flush + cost.Publish, "incomplete flush");
        count.Reset();
        Check(count.Capture() == null, "no cross-frame carry");
        var snapshot = Frame(1) with { Preferences = new H.RecordWrites(1,1,10,4,2,1), Progress = new H.RecordWrites(1,0,25,2,0,0) };
        var trace = Read(Encode([snapshot,Frame(2)]));
        Check(trace.Select(ProfileFilter.Writes).SequenceEqual([0]) && trace.Loops.Max == 7 &&
            trace.Detail(0).Any(l => l.Contains("设置写入成功 1/1")) &&
            trace.Detail(0).Any(l => l.Contains("进度写入成功 0/1")), "record detail and enclosing wall time");
        Reject(() => Read(Encode([snapshot with { Progress = new H.RecordWrites(1,2,25,2,0,0) }])), "excess saved");
        Reject(() => Read(Encode([snapshot with { Progress = new H.RecordWrites(1,1,25,2,1,2) }])), "double counted I/O");
        Reject(() => Read(Encode([snapshot with { Progress = new H.RecordWrites(1,1,25,4,1,2) }])), "I/O outside loop");
        Check(trace.Compare(Read(Encode([Frame(1),Frame(2)]))).Differences.Contains("record_writes"), "changed writes");
    }

    private static void Alignment()
    {
        var a = Read(Encode(Route()));
        var b = Read(Encode([Frame(1), Frame(2,H.TraceEvent.Checkpoint), Frame(3,H.TraceEvent.Defeat),
            Frame(4,H.TraceEvent.Retry,14), Frame(5)]));
        Check(a.Compare(b) is { Comparable:true, Aligned:3, FirstDivergence:null } &&
            a.Align(2,b) == 3 && a.CompareAt(b,2).Any(x => x.Contains("#4")), "event match without frame equality");
        Check(a.CompareAt(b,2).Any(s => s.StartsWith("墙钟差 (B - A)  -35 ms  ", StringComparison.Ordinal)),
            "elapsed delta preserves direction and uses a label supported by the editor font");
        var fineA = Read(Encode([Frame(1,H.TraceEvent.Hit,7)], Header() with { Frequency = 10_000_000 }));
        var fineB = Read(Encode([Frame(1,H.TraceEvent.Hit,6)], Header() with { Frequency = 10_000_000 }));
        Check(fineA.CompareAt(fineB,0).Any(s => s.StartsWith("墙钟差 (B - A)  0 ms  ", StringComparison.Ordinal)),
            "sub-microsecond negative deltas round to zero at display precision");
        var gap = Read(Encode([Frame(1,H.TraceEvent.Checkpoint),Frame(2),Frame(3,H.TraceEvent.Retry)]));
        Check(a.Compare(gap) is { Comparable:false, FirstDivergence:1, Left.Loop:2, Right.Loop:3 } &&
            a.CompareAt(gap,2).Any(x => x.Contains("首次分歧")), "missing failure before retry");
        foreach (var (header, reason) in new[]
        {
            (Header() with { ReplayHash = Other }, "input"),
            (Header() with { InitialProgress = Other }, "initial_progress"),
            (Header() with { Plan = Other }, "plan/content/product"),
            (Header() with { Driver = null }, "renderer/adapter/driver"),
            (Header() with { Quality = "Low" }, "size/dpi/quality")
        })
        {
            var verdict = a.Compare(Read(Encode(Route(), header)));
            Check(!verdict.Comparable && verdict.Differences.Contains(reason), "unverified factor " + reason);
        }
        var alternate = Read(Encode(Route(), Header() with { ReusesBuffer = true }));
        Check(a.Compare(alternate).Differences.Contains("writer_mode") && a.Compare(alternate, compareWriter:true).Comparable &&
            a.Loops == alternate.Loops && a.Markers.SequenceEqual(alternate.Markers) &&
            a.Frames.SelectMany((_,i) => a.Detail(i)).SequenceEqual(alternate.Frames.SelectMany((_,i) => alternate.Detail(i))),
            "equivalent frame blocks with explicit isolated variable");
        var changed = Route();
        changed[2] = changed[2] with { State = changed[2].State with { Revision = 9 } };
        Check(a.Compare(Read(Encode(changed))) is { Comparable:false, FirstDivergence:2 }, "checkpoint mismatch");
    }

    private static void Timeline()
    {
        var stats = PerformanceTrace.Summarize(Enumerable.Range(1,101).Select(i => ((ulong)i,(double?)i)), 98);
        Check(stats is { Count:101,P50:51,P95:96,P99:100,Max:101,Exceeded:3,LongestStreak:3,SlowestLoop:101 },
            "nearest rank");
        Check(PerformanceTrace.Summarize([(1, 9),(2, null),(3, 10),(5, 11),(6, 7)],6) is
            { Count:4,Exceeded:4,LongestStreak:2 }, "gaps must end a streak");
        Check(PerformanceTrace.Summarize([(1, null)],5) is { Count:0, P50:null, Exceeded:null }, "no zeros for missing values");
        Reject(() => PerformanceTrace.Summarize([(1,8),(1,9)]),"out of order");
        Reject(() => PerformanceTrace.Summarize([(1,double.NaN)]),"NaN");
        var rows = Enumerable.Range(1,640).Select(i => Frame((ulong)i)).ToArray();
        rows[98] = Frame(99, H.TraceEvent.Pause, 0, 16) with { Paused=true };
        rows[100] = Frame(101) with { Unfocused=true };
        rows[603] = Frame(604, H.TraceEvent.Hit, 57);
        var result = Read(Encode(rows));
        Check(result.FindLoop(0) == -1 && result.FindLoop(1) == 0 && result.FindLoop(604) == 603 &&
            result.FindLoop(640) == 639 && result.FindLoop(ulong.MaxValue) == -1, "exact loop navigation");
        Check(result.Complete && result.Count == 640 && result.Loops.SlowestLoop == 604 &&
            result.Select(ProfileFilter.Slowest).First() == 603 && result.Select(ProfileFilter.Pause) is [98] &&
            result.Select(ProfileFilter.Focus) is [100] && result.Select(ProfileFilter.Hit) is [603] &&
            result.Gameplay.Count == 638 && result.Detail(98).Any(s => s.Contains("限帧 16")), "active vs wait");
    }

    private static void Gpu()
    {
        H.TraceFrame Sample(ulong frame, ulong generation, ulong render, ulong sequence, ulong origin,
            GpuSampleState state, double ms = 0, bool repeat = false)
        {
            var point = new FrameTimingReading(generation,sequence,origin,render,0,state,ms);
            var empty = new FrameTimingReading(generation,0,0,render,0,GpuSampleState.Unavailable,0);
            return Frame(frame) with
            {
                Presentation = new(generation,render,true,false,2,60,null,null,null,null),
                FrameGpu = new(point, repeat ? point : empty)
            };
        }
        var sequence = new[]
        {
            Sample(1, 1, 1, 1, 1, GpuSampleState.Pending),
            Sample(2, 1, 2, 1, 1, GpuSampleState.Valid, 3, true),
            Sample(3, 1, 3, 2, 3, GpuSampleState.Disjoint),
            Sample(4, 1, 4, 3, 4, GpuSampleState.Invalid),
            Sample(5, 1, 5, 4, 5, GpuSampleState.Failed),
            Sample(6, 2, 1, 1, 1, GpuSampleState.Valid, 1) with { Events=H.TraceEvent.DeviceRecovery },
            Sample(7, 2, 2, 2, 2, GpuSampleState.Pending)
        };
        var t = Read(Encode(sequence));
        Check(t.Gpu.Single(g => g.Lane == ProfileLane.Frame) is
            { Expected:7, Valid:2, Late:1, RepeatedReads:1, Pending:1, Invalid:1, Disjoint:1, Failed:1, Unknown:1 } &&
            t.Lane(ProfileLane.Frame) is { Count:2, P50:1, Max:3 } &&
            t.Select(ProfileFilter.MissingGpu) is [1,2,3,4,6] && t.Select(ProfileFilter.Recovery) is [5] &&
            t.Detail(0).Any(line => line.Contains("读取循环 #2")), "reconcile delayed GPU observations by device");
        var released = Sample(3, 1, 3, 1, 1, GpuSampleState.Abandoned);
        var resolved = new FrameTimingReading(1, 1, 1, 3, 0, GpuSampleState.Valid, 3);
        released = released with { FrameGpu = new(released.FrameGpu!.Value.Current, resolved) };
        foreach (var prefix in new[] { sequence[..1], sequence[..2] })
        {
            var history = Read(Encode([..prefix, released with { Loop = Frame((ulong)prefix.Length + 1).Loop }]));
            Check(history.Lane(ProfileLane.Frame) is { Count: 1, Max: 3 }, "resolved sample survives query retirement");
        }
        Reject(() => Read(Encode([sequence[0], Sample(2,1,2,1,2,GpuSampleState.Valid,3)])), "changed query origin");
        Reject(() => Read(Encode([Sample(1,1,1,1,1,GpuSampleState.Valid,1), sequence[1]])), "conflicting query result");
        Reject(() => Read(Encode([sequence[0] with { FrameGpu=sequence[5].FrameGpu }])), "foreign device reading");
    }

    private static void Bindings()
    {
        var mesh = new H.AssetReading(Guid.NewGuid(), "mesh", 1, 200, 1, 1, 1, Hash, Other);
        var texture = new H.AssetReading(Guid.NewGuid(), "texture", 1, 120, 2, 2, 1, Other, Other);
        var material = new H.AssetReading(Guid.NewGuid(), "material", 1, 0, 3, 3, 1, Hash, Hash, [2]);
        var memory = new H.ResourcePoint(200, 100, 1, 50, 80, 0, 0, 0, null, [mesh, texture, material], 0, true, 5);
        var draw = new Ncma.Rendering.Scene.DrawBinding(Guid.NewGuid(), mesh.Asset, 1, Other, Guid.NewGuid(),
            0, material.Asset, 3, false, false);
        H.TraceFrame Draw(ulong index) => Frame(index) with
        {
            Memory = memory, Presentation = new(7,index,true,false,2,60,null,null,null,null),
            View = new(5, new(index, new(1, 2, 1, 0, true), null, null, [draw], 0), null, null, null)
        };
        var changed = Draw(2) with { Memory = memory with { CacheGeneration = 6, Assets = [] },
            State = Frame(2).State with { Generation = 2, Level = "target" } };
        byte[] encoded = Encode([Draw(1), changed]);
        Check(System.Text.Encoding.UTF8.GetString(encoded).Contains("SameDrawsAs"), "fold stable scene bindings");
        var result = Read(encoded);
        Check(result.Frames[1].View?.Scene?.Draws is [var restored] && restored == draw &&
            result.ResourcesAt(1).Any(line => line.Contains(draw.Object.ToString("N"))) &&
            result.ResourcesAt(1).Any(line => line.Contains(texture.Asset.ToString("N"))) &&
            result.ResourcesAt(0).Any(line => line.Contains("循环 #1")), "resolve the issuing scene before replacement");
        var next = Draw(2);
        var reference = next.View! with { SameDrawsAs = 1, Scene = next.View!.Scene! with { Draws = [] } };
        Reject(() => Read(Encode([Draw(1), next with { View = reference with { Cache = 6 } }])), "foreign cache draw");
        Reject(() => Read(Encode([Draw(1), next with { View = reference with { SameDrawsAs = 2 } }])), "self draw reference");
        Reject(() => Read(Encode([Draw(1) with { Memory = memory with { Assets = [material with { Textures = [3] }] } }])),
            "recursive dependency");
        Reject(() => Read(Encode([Frame(1) with { Planes = [default] }])), "physics batch without a committed step");
    }

    private static void Resources()
    {
        var a = new H.AssetReading(Guid.NewGuid(),"texture",7,150,2,1,1,Hash);
        var b = a with { Asset = Guid.NewGuid(), Kind = "mesh", Created = 2 };
        H.TraceFrame Point(ulong n, ulong device, params H.AssetReading[] assets)
        {
            var ledger = new RendererResourceLedger(device,false,false,false,Enum.GetValues<RendererResourceDomain>()
                .Select(d => new RendererResourceReading(d, d == RendererResourceDomain.Meshes ? n : 0, 1)).ToArray());
            return Frame(n) with { Memory = new(234,345,2,75,(long)n,0,0,0,ledger,assets,0,true,device) };
        }
        var final = Point(5,2);
        var t = Read(Encode([Point(1,1,a,b),Point(2,1,a with { LastAcquired=3 }, b with { References=0 }),
            Point(3,1,a),Point(4,2,a),final with { Memory=final.Memory! with { OmittedAssets=1 } }, Frame(6)]));
        var pair = t.CompareResources(0,1);
        Check(pair.SameState && pair.SameDevice && pair.FullInventory && pair.Domains.Single(d =>
            d.Domain == RendererResourceDomain.Meshes).LogicalBytes == 1 && pair.Assets is [{ Status:"复用" },{ Status:"缓存待回收" }],
            "retained and reused");
        Check(t.CompareResources(1,2).Assets.Any(x => x.Asset == b.Asset && x.Status == "已离开活动缓存") &&
            t.CompareResources(2,3).Assets.Any(x => x.Status == "设备更换后重建") &&
            t.CompareResources(3,4).Assets is [{ Status:"后续未知" }] && t.ResourceAnchor(5) == 4,
            "new generation, missing assets and unknowns");
    }

    private sealed class Blocked : MemoryStream
    {
        internal readonly ManualResetEventSlim Entered = new(), Release = new();
        public override void Write(ReadOnlySpan<byte> bytes)
        {
            Entered.Set();
            if (!Release.Wait(10000)) throw new IOException("writer did not unblock");
            base.Write(bytes);
        }
    }
    private sealed class Full : MemoryStream
    {
        public override void Write(ReadOnlySpan<byte> bytes) => throw new IOException("test disk full");
    }
    private static void Reliability()
    {
        var oversized = Frame(2) with { SourceLevel = new string('C', H.TraceFormat.MaxBlock) };
        var gap = Read(Encode([Frame(1), oversized, Frame(3)]));
        Check(!gap.Complete && gap.Count == 2 && gap.Footer.BudgetDrops == 1 && gap.Frames[1].Loop.Sequence == 3 &&
            gap.Detail(1).Any(s => s.Contains("记录缺口 #2")), "oversized single frame cannot silence later samples");
        Check(gap.FindLoop(2) == -1 && gap.FindLoop(3) == 1, "don't jump across a recording gap");
        var blocked = new Blocked();
        using (var writer = new H.TraceWriter(Header(), blocked, 1))
        {
            try
            {
                Check(blocked.Entered.Wait(10000), "writer thread");
                writer.Publish(Frame(1));
                writer.Publish(Frame(2));
                writer.Publish(Frame(3));
            }
            finally { blocked.Release.Set(); }
            Check(writer.Finish(End()) is { Written:1, Produced:3, QueueDrops:2 }, "nonblocking bounded queue");
        }
        var t = Read(blocked.ToArray());
        Check(!t.Complete && t.Detail(0).Any(s => s.Contains("尾部缺口")), "dropped tail");
        Check(Read(Encode(Route(),limit:2)).Footer is { BudgetDrops:2, Written:2 }, "frame budget");
        var many = Enumerable.Range(1,64).Select(i => Frame((ulong)i)).ToArray();
        Check(Read(Encode(many,bytes:16384)).Footer is { Written:>0, BudgetDrops:>0 }, "file budget reserves trailer");
        using (var writer = new H.TraceWriter(Header(), new Full()))
            Reject(() => writer.Finish(End()), "disk full");
        var torn = new MemoryStream();
        using (var writer = new H.TraceWriter(Header(),torn)) writer.Publish(Frame(1));
        Reject(() => Read(torn.ToArray()), "interrupted");
        var bytes = Encode(Route());
        Reject(() => Read(bytes[..^1]), "truncated");
        Reject(() => Read([..bytes,0]), "trailing bytes");
        bytes[^1] ^= 1;
        Reject(() => Read(bytes), "bad digest");
        Reject(() => Read(Encode(Route(), Header() with {Version=2})), "unknown version");
        Reject(() => Read(Encode(Route(), Header() with {Route=@"C:\secret"})), "absolute path");
        Reject(() => Read(Encode([Frame(1) with { Loop=Frame(1).Loop with { EndedTimestamp=105 } }])), "phase mismatch");
    }

    private static void Files(string folder)
    {
        string a = Path.Combine(folder,"a.nctrace"), b = Path.Combine(folder,"b.nctrace");
        File.WriteAllBytes(a,Encode(Route()));
        File.WriteAllBytes(b,Encode([Frame(1,H.TraceEvent.Checkpoint),Frame(2),Frame(3,H.TraceEvent.Retry)]));
        var t = PerformanceTrace.Open(a);
        string json = Path.Combine(folder,"review.json");
        t.Export(json,2,PerformanceTrace.Open(b));
        using var report = JsonDocument.Parse(File.ReadAllBytes(json));
        Check(!report.RootElement.GetProperty("comparison").GetProperty("Comparable").GetBoolean(), "exported mismatch");
        Reject(() => t.Export(json), "overwrite");
        WorkspaceStyleTests.M13Panel(a,b,Path.Combine(folder,"review.md"));
    }
}
