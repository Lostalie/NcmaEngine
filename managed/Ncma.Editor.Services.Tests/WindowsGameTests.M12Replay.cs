using System.Diagnostics;
using System.Runtime.Loader;
using System.Text.Json;
using Ncma;
using Ncma.Application;
using Ncma.Characters;
using Ncma.Export;
using Ncma.Gameplay;
using Ncma.Platform;
using Ncma.Player.App;
using Ncma.Runtime;
using Ncma.Scene.Rendering;
using Ncma.Ui;

internal static partial class WindowsGameTests
{
    private sealed record InputStep(int Key = -1, int Hold = -1, string? Click = null, string? Text = null,
        bool Focus = true, bool Minimized = false, float Dpi = 1, string? Image = null, float Fraction = .5f);

    private static void ReplayLevels(Example example, GamePayload product, string root)
    {
        var script = product.Files.Single(f => f.Path == "Game.Logic.dll");
        var bytes = File.ReadAllBytes(Path.Combine(root, script.Path));
        Check(CookGraph.Hash(bytes) == script.Sha256,"changed replay code");
        using var source = new MemoryStream(bytes,writable:false);
        var linked = AssemblyLoadContext.Default.LoadFromStream(source);
        var link = new ShippingLink(product.Files.Single(f => f.Path == GameContent.FileName).Sha256,
            [linked],[global::NcmaPlayer.Generated.ComponentModule.Module]);
        var fixture = ReplayScene.From(example);
        string[]? baseline = null;
        for (int round = 0; round < 2; round++)
        {
            string dir = Directory.CreateDirectory(Path.Combine(example.Base,"route-" + round)).FullName;
            var a = Walk(fixture,product,root,dir,link,0,round==0);
            var b = Walk(fixture,product,root,dir,link,1,round==0);
            var c = Walk(fixture,product,root,dir,link,2,round==0);
            var d = Walk(fixture,product,root,dir,link,3,round==0);
            var result = new[]{a,b,c,d};
            if (baseline != null) Check(baseline.SequenceEqual(result),"different step or event sequence on repeat");
            baseline = result;
        }
    }

    private static unsafe void Held(ref WindowState state,int code)
    {
        for (int i=0;i<8;i++) state.Held[i] = 0;
        if (code >= 0) state.Held[code/64] = 1UL << (code%64);
    }

    private static string Walk(ReplayScene example,GamePayload product,string root,string dir,ShippingLink link,
        int phase,bool pictures, ReplayCase? experiment = null, bool? validate = null, bool recoverPresentation = false,
        string cycleFolder = "cycle-input")
    {
        string local = phase >= 2 ? Directory.CreateDirectory(Path.Combine(dir,"restored")).FullName : dir;
        string? original = null;
        byte[] broken = [0x17,0x05,0x03], legacy = [];
        if (phase >= 2)
        {
            var content = GameContent.Read(File.ReadAllBytes(Path.Combine(root,GameContent.FileName)),link.ContentHash,product);
            var storage = new GameStorage(content.Identity,local);
            original = storage.CheckedPath("Saves","checkpoint.sav");
            legacy = CheckpointStore.Encode(content.Identity,new("relay","signal",[1],10),1);
            if (phase == 2)
            {
                Check(!File.Exists(original) && !File.Exists(original+".previous"),"recovery fixture reused");
                File.WriteAllBytes(original,broken);
                File.WriteAllBytes(original+".previous",legacy);
            }
        }
        using var game = new GameLaunch(root,link,local);
        using var runner = new PlayerRunner { ValidateReplay = validate };
        var flow = game.Flow!;
        string name = phase switch { 0 => "retry", 1 => "continue", 2 => "recover", _ => "reopen" };
        string prefix = Path.Combine(dir,name);
        PlaySession play = null!;
        PlayerPresentation screen = null!;
        string? injection = null, image = null;
        var marks = new List<string>();
        var costs = new List<object>();
        var cycleDiagnostics = new List<string>();
        // Replay a persisted input stream on a fresh profile. The iterator remains
        // the assertions and fault schedule, never an external command channel.
        InputStep[]? recording = null;
        if (!pictures)
        {
            string path = Path.Combine(example.Base,experiment?.Cycles > 0 ? cycleFolder : "route-0",name+"-input.json");
            if (experiment is { Cycles: > 0, Enabled: false }) path = "";
            if (path != "")
            {
            using var data = JsonDocument.Parse(File.ReadAllBytes(path));
            recording = data.RootElement.GetProperty("inputs").EnumerateArray()
                    .Select(x => x.GetProperty("step").Deserialize<InputStep>()!).ToArray();
            }
        }
        var applied = new List<InputStep>();
        static string HashSteps(IEnumerable<InputStep> steps) => CookGraph.Hash(JsonSerializer.SerializeToUtf8Bytes(steps));
        if (experiment != null)
        {
            runner.PlainReplay = !experiment.Enabled;
            if (experiment.Enabled)
            {
                runner.ProfileFile = prefix + ".nctrace";
                runner.ReplayProfile = new((example.Flat ? "Console/" : "Guard/") + name,
                    HashSteps(recording!), experiment.Source, experiment.Tools, ProfileBudgetMs, experiment.ReuseBuffer);
            }
        }
        var inputs = new List<object>();
        var shots = new Dictionary<string,string>();
        Exception? callbackError = null;
        int frame=0;
        ulong sequence=0, lastHostFrame=0;
        void At(bool valid,string detail)
        {
            if (!valid) throw new Exception($"{detail} at {name} frame {frame}, {flow.Active.LevelId} / {play.Tick}, " +
                $"notice={flow.Message} error={flow.LastFailure} paused={play.State}");
            marks.Add($"{frame}:{flow.Active.Generation}:{play.Tick}:{detail}");
        }
        runner.VerifyTransition = point =>
        {
            if (point != injection) return;
            injection = null;
            throw new IOException("injected_" + point);
        };

        IEnumerable<InputStep> Steps()
        {
            while (!game.Ready) yield return new();
            At(flow.Active.IsTitle && play.Tick >= 2 && game.Services.LandedHits == 0, "title");
            yield return new(Image:"title");
            Guid initial = play.SessionId;
            if (phase == 2)
            {
                bool Intact() => File.ReadAllBytes(original!).SequenceEqual(broken) &&
                    File.ReadAllBytes(original+".previous").SequenceEqual(legacy);
                At(flow.Active.CanRecover && !flow.Active.CanContinue && flow.Store.Blocked &&
                    flow.Message.Contains("主档损坏") && flow.Message.Contains("amber") && Intact(),"corrupt primary");
                yield return new(Click:"flow.recover");
                yield return new(Click:"flow.back");
                At(Intact() && flow.Active.IsTitle && flow.Store.Writes==0,"recovery cancelled");
                injection = "started";
                yield return new(Click:"flow.recover");
                yield return new(Click:"flow.accept");
                At(Intact() && flow.Active.IsTitle && flow.Store.Writes==0 &&
                    flow.Failures==1 && flow.Active.CanRecover,"failed recovery preserves both files");
                yield return new(Click:"flow.recover");
                yield return new(Click:"flow.accept");
                yield return new();
                var keep = Directory.GetFiles(Path.GetDirectoryName(original)!,"checkpoint.sav.before-*").Single();
                At(flow.Store.Restores==1 && flow.Store.Current!.Revision==11 && !flow.Active.CanRecover &&
                    File.ReadAllBytes(keep).SequenceEqual(broken) &&
                    File.ReadAllBytes(original+".previous").SequenceEqual(legacy),"confirmed recovery with archive");
            }
            else if (phase == 3)
            {
                var hash = CookGraph.Hash(File.ReadAllBytes(original!));
                At(flow.Active.CanContinue && !flow.Store.Migrating && !flow.Active.CanRecover,"reopen recovered progress");
                yield return new(Click:"flow.continue");
                yield return new();
                At(flow.Store.Writes==0 && flow.Store.Current!.Revision==11 && !flow.Active.IsTitle &&
                    hash==CookGraph.Hash(File.ReadAllBytes(original!)),"no repeated restore");
            }
            else if (phase == 0)
            {
                At(!flow.Active.HasProgress && !flow.Active.CanContinue,"fresh");
                yield return new(Click:"flow.options");
                yield return new(Click:"flow.name");
                yield return new(Text:"小舟");
                At(flow.Active.DisplayName=="小舟" && screen.LevelUi!.Widget(screen.LevelUi.Focus).Text=="小舟","committed name");
                yield return new(Key:258);
                yield return new(Key:263);
                At(flow.Settings.Value.Master == 95,"slider by keyboard");
                yield return new(Click:"flow.master",Fraction:.8f);
                yield return new(Click:"flow.interface",Fraction:.5f);
                yield return new(Click:"flow.effects",Fraction:.7f);
                At(flow.Settings.Value is { Master:80, Interface:50, Effects:70 },"gain");
                yield return new(Click:"flow.key.Confirm");
                yield return new(Key:74);
                yield return new(Click:"flow.back",Image:"conflict-cancel");
                At(flow.Active.Bindings[GameAction.Confirm] == 257,"conflict cancelled");
                yield return new(Click:"flow.key.Confirm");
                yield return new(Key:74);
                yield return new(Click:"flow.accept");
                At(flow.Active.Bindings[GameAction.Confirm] == 74 && flow.Active.Bindings[GameAction.Attack]==257,"swap");
                yield return new(Click:"flow.reset");
                yield return new(Click:"flow.key.Confirm");
                yield return new(Key:70);
                yield return new(Click:"flow.key.Forward");
                yield return new(Key:82);
                yield return new(Click:"flow.key.Attack");
                yield return new(Key:71);
                yield return new(Click:"flow.key.Left");
                yield return new(Key:385);
                At(flow.Active.Bindings[GameAction.Left]==385,"mouse binding");
                yield return new(Image:"settings");
                yield return new(Click:"flow.back");
                yield return new(Key:258);
                yield return new(Key:257);
                At(flow.Active.IsTitle && !flow.Active.HasProgress,"old confirm ignored");
                injection = "resources";
                yield return new(Key:70);
                At(flow.Failures==1 && play.SessionId==initial && play.State==PlayState.Running &&
                    !flow.Active.HasProgress,"resource rollback");
                injection = "started";
                yield return new(Click:"flow.new."+example.Level);
                At(flow.Failures==2 && play.SessionId==initial && !flow.Active.HasProgress,"startup rollback");
                var old = flow.Active;
                var oldUi = screen.LevelUi!.Stamp;
                injection = "retire";
                yield return new(Click:"flow.new."+example.Level);
                At(flow.CloseFailures==1 && flow.Retiring && flow.Active.LevelId==example.Level &&
                    flow.Store.Writes==1 && !flow.Active.Retry() && !old.NewGame(example.Level,true),
                    "retained owner and old callback rejected");
                yield return new(Key:71);
                At(!flow.Retiring && play.Tick==0 && flow.Store.Writes==1 && game.Services.LandedHits==0 &&
                    screen.LevelUi!.Stamp.Instance != oldUi.Instance,"retry close without replay");
                yield return new();
                yield return new(Key:80);
                ulong paused = play.Tick;
                yield return new(Focus:false);
                yield return new(Minimized:true);
                yield return new(Dpi:1.5f);
                yield return new(Dpi:2);
                yield return new();
                yield return new(Key:77);
                At(play.Tick==paused && play.State==PlayState.Paused && game.Services.Muted,"pause focus DPI mute");
                yield return new(Key:77);
                yield return new(Click:"flow.options");
                yield return new(Click:"flow.interface",Fraction:.6f);
                yield return new(Click:"flow.back");
                At(play.Tick==paused && !game.Services.Muted && flow.Settings.Value.Interface==60,"paused settings");
                injection="resources";
                yield return new(Click:"flow.retry");
                At(play.Tick==paused && play.State==PlayState.Paused && flow.Failures==3 &&
                    flow.Store.Writes==1,"rollback preserves pause");
                yield return new(Click:"flow.retry");
                yield return new();
                At(flow.Active.Generation==3 && flow.Active.SpawnObject==null && !flow.Active.IsTitle,"retry at entry");
                if (example.Flat)
                {
                    yield return new(Click:"relay.amber");
                    yield return new(Image:"signal");
                    At(flow.Active.SavedCheckpoint=="amber","first signal");
                    yield return new(Click:"relay.blue");
                }
                else
                {
                    var world = play.Scene.World;
                    var left = world.FindEntity(example.Amber);
                    var right = world.FindEntity(example.Mint);
                    At(world.Get<StaticMeshData>(left).MeshId==example.Lantern && world.Get<StaticMeshData>(right).MeshId==example.Lantern &&
                        world.Get<MaterialOverrideData>(left).MaterialId==example.Warm &&
                        world.Get<MaterialOverrideData>(right).MaterialId==example.Cool && example.Warm!=example.Cool &&
                        screen.LevelCamera==example.Camera,"shipped lamps and camera");
                    yield return new(Click:"relay.send"); // HUD focus must not swallow unrelated keys.
                    for (int i=0;i<5;i++) yield return new(Hold:87);
                    At(world.Get<TransformData>(world.FindEntity(example.Hero)).Position.Z>3.45f,"old forward ignored");
                    for (int i=0;i<100 && flow.Active.SavedCheckpoint==null;i++) yield return new(Hold:82);
                    yield return new(Image:"checkpoint");
                    At(flow.Active.SavedCheckpoint=="amber","walk through checkpoint");
                    for (int i=0;i<120 && play.State==PlayState.Running;i++) yield return new(Hold:68);
                }
                yield return new();
                yield return new(Image:"failed");
                At(flow.Active.Failure!=null && play.State==PlayState.Paused && flow.Store.Writes==2 &&
                    (example.Flat || flow.Active.Health==0),"defeat");
                yield return new(Click:"flow.retry");
                yield return new();
                At(flow.Active.Generation==4 && flow.Store.Current!.Revision==2,"retry at checkpoint");
            }
            else
            {
                At(flow.Active.CanContinue && flow.Active.DisplayName=="小舟" &&
                    flow.Active.Bindings[GameAction.Attack]==71 && flow.Active.Bindings[GameAction.Confirm]==70 &&
                    flow.Settings.Value is { Master:80,Interface:60,Effects:70,Muted:false },"reopen settings");
                yield return new(Click:"flow.new."+example.Level);
                yield return new(Click:"flow.back");
                At(flow.Store.Current!.Revision==2 && flow.Active.IsTitle,"cancel new game");
                yield return new(Click:"flow.continue");
                yield return new();
                At(flow.Store.Writes==0 && !flow.Active.IsTitle,"clean continue");
            }

            At(flow.Active.CheckpointId=="amber" && flow.Active.SpawnObject==example.Anchor &&
                flow.Active.Progress.Span is [1] && play.SessionId!=initial &&
                play.State==PlayState.Running,"restored rule payload");
            if (!example.Flat)
            {
                var world = play.Scene.World;
                var spawn = world.Get<TransformData>(world.FindEntity(example.Anchor));
                var actor = world.Get<TransformData>(world.FindEntity(example.Hero));
                At(Math.Abs(actor.Position.Z-spawn.Position.Z)<.05f && Math.Abs(actor.Position.X-spawn.Position.X)<.05f &&
                    Math.Abs(System.Numerics.Quaternion.Dot(actor.Rotation,spawn.Rotation))>.99f &&
                    flow.Active.Health==100 && screen.LevelCamera==example.Camera,"restored transform, health and camera");
            }
            yield return new(Image:"respawn");
            if (experiment is { Cycles: > 0 })
            {
                // Independent of the exact F08 route. Warm the restored scene
                // before observing an uninterrupted interval of 120 idle inputs.
                for (int i = 0; i < 10; ++i) yield return new();
                At(play.State == PlayState.Running && flow.Active.Generation == 4, "steady start");
                ulong warm = play.Tick;
                for (int i = 0; i < 120; ++i) yield return new();
                At(play.Tick == warm + 120 && flow.Store.Writes == 2 && flow.Active.Generation == 4, "steady end");
                for (int pass = 1; pass <= experiment.Cycles; pass++)
                {
                    yield return new(Key:80);
                    yield return new(Click:"flow.title");
                    yield return new();
                    At(flow.Active.IsTitle && !flow.Retiring && flow.Active.CanContinue,"title " + pass);
                    if (cycleFolder=="cycles") cycleDiagnostics.Add(screen.ProfileDeviceDiagnostics());
                    if (example.Flat)
                    {
                        for (int open = 0; open < 2; ++open)
                        {
                            yield return new(Click:"flow.options");
                            yield return new(Click:"flow.back");
                        }
                        At(flow.Store.Writes==2 && flow.Settings.Value.Master==80,"settings unchanged " + pass);
                    }
                    yield return new(Click:"flow.continue");
                    yield return new();
                    At(flow.Active.SavedCheckpoint=="amber" && !flow.Retiring &&
                        flow.Store.Writes==2 && game.PriorHits+game.Services.LandedHits==0,"continued " + pass);
                    yield return new(Key:80);
                    yield return new(Click:"flow.retry");
                    yield return new();
                    At(!flow.Retiring && flow.Active.CheckpointId=="amber" && flow.Store.Writes==2,
                        "retry " + pass);
                }
            }
            if (phase != 1) yield break;
            if (example.Flat)
            {
                yield return new(Key:258);
                yield return new(Key:258);
                yield return new(Key:70);
                yield return new(Key:258);
                yield return new(Key:70);
                At(flow.Active.Failure==null && ReadLabel(screen,"progress")=="3  /  3","keyboard puzzle");
            }
            else
            {
                yield return new(Key:74);
                for(int i=0;i<39;i++) yield return new();
                At(game.Services.LandedHits==0,"old attack ignored");
                yield return new(Key:71);
                for (int i=0;i<70 && game.Services.LandedHits==0;i++) yield return new();
                yield return new(Image:"impact");
                var world=play.Scene.World;
                At(game.Services.LandedHits==1 && game.Services.ImpactRequests==1 &&
                    world.Get<HealthData>(world.FindEntity(example.Goal)).Current==0 &&
                    ReadLabel(screen,"hits")=="命中    1","one impact, HP and HUD");
            }
            for (int i=0;i<8;i++) yield return new();
            flow.Store.File.BeforeReplace = () => throw new IOException("full");
            yield return new(Click:"relay.send");
            At(flow.SaveFailures==1 && !flow.Active.IsTitle && flow.Store.Current!.Revision==2,
                "failed completion preserves checkpoint");
            flow.Store.File.BeforeReplace = null;
            yield return new(Click:"relay.send");
            yield return new();
            yield return new(Image:"completed");
            At(flow.Active.Completed && !flow.Active.CanContinue && flow.Active.IsTitle &&
                flow.Store.Writes==1 && flow.Store.Current!.Revision==3,"one completed result");
            yield return new(Click:"flow.new."+example.Level);
            yield return new(Click:"flow.accept");
            yield return new();
            At(flow.Store.Current is { Completed:false,Revision:4,Checkpoint:null } && !flow.Active.IsTitle,
                "confirmed new game");
            yield return new(Key:80);
            yield return new(Click:"flow.title");
            yield return new();
            At(flow.Active.IsTitle && flow.Active.CanContinue && flow.Store.Writes==2,"return title");
        }

        // The saved stream observes a hit/checkpoint on the following frame. Interrupt
        // the presentation of the committing step, after the simulation has advanced.
        int faultFrame = !recoverPresentation ? -1 : phase == 1 && example.Flat ? 15 :
            Array.FindIndex(recording!,s => s.Image == (phase == 1 ? "impact" : example.Flat ? "signal" : "checkpoint"));
        int approvals = 0;
        PlayerGraphicsReview? reviewed = null;
        bool verified = false;
        bool Confirm(PlayerGraphicsRecoveryRequest request)
        {
            Check(++approvals == 1 && !request.Retry && request.Review.Play == play.Status &&
                request.Review.RendererGeneration == screen.Identity?.Generation && frame == faultFrame, "exact graphics approval");
            reviewed = request.Review;
            return true;
        }
        using var steps = Steps().GetEnumerator();
        bool Input(PlaySession session,PlayerPresentation presenter,WindowState state)
        {
            play = session;
            screen = presenter;
            try
            {
                if (!verified && reviewed is { } previousReview)
                {
                    Check(session.Status == previousReview.Play && session.Scene.Revision == previousReview.SceneRevision &&
                        presenter.Identity?.Backend == game.Content.Backend &&
                        presenter.Identity?.Generation != previousReview.RendererGeneration,"recovery preserves simulation");
                    verified = true;
                }
                if (++frame > 1200) throw new TimeoutException("route stalled");
                if (frame>1 && presenter.LastPresentationCosts is { } previous && previous.HostFrame != lastHostFrame)
                {
                    Check(previous.HostFrame == lastHostFrame+1, "missing presentation sample");
                    lastHostFrame = previous.HostFrame;
                    costs.Add(new { frame=frame-1,previous.HostFrame,previous.Completed,previous.IncludesDiagnosticCapture,
                        previous.CpuWallMilliseconds,previous.OwnerThreadAllocatedBytes,previous.Counters });
                }
                if (!steps.MoveNext())
                {
                    Check(recording==null || recording.Length==inputs.Count,"trailing recorded input");
                    if (runner.ReplayProfile is { } evidence)
                    {
                        evidence.Applied = HashSteps(applied);
                        evidence.Events = CookGraph.Hash(JsonSerializer.SerializeToUtf8Bytes(
                            marks.Select(x => x[(x.IndexOf(':') + 1)..])));
                    }
                    runner.EndReplay = true;
                    return false;
                }
                InputStep step = recording == null ? steps.Current : recording[frame-1];
                Check(step==steps.Current,"recorded input drift at " + frame);
                if (experiment != null) applied.Add(step);
                if (experiment is { Regress: true } && frame == 8)
                {
                    long stamp = Stopwatch.GetTimestamp();
                    while (Stopwatch.GetElapsedTime(stamp).TotalMilliseconds < 32) Thread.SpinWait(64);
                }
                var events = new List<InputEvent>();
                state.Focused = step.Focus ? 1u : 0u;
                state.Minimized = step.Minimized ? 1u : 0u;
                state.InputReset = state.Overflow = 0;
                state.ScaleX = state.ScaleY = step.Dpi;
                Held(ref state,step.Hold);
                state.PointerX = state.PointerY = 0;
                if (step.Key >= 0)
                {
                    bool mouse=step.Key>=384;
                    for (int n=1;n>=0;n--) events.Add(new InputEvent
                    {
                        Kind=mouse ? 2u : 1u, Key=(uint)(mouse ? step.Key-384 : step.Key),
                        Action=(uint)n, Sequence=++sequence
                    });
                }
                if (step.Text != null)
                    foreach (var rune in step.Text.EnumerateRunes())
                        events.Add(new InputEvent { Kind=5,Codepoint=(uint)rune.Value,Sequence=++sequence });
                if (step.Click != null)
                {
                    var runtime = presenter.LevelUi!;
                    var viewport = runtime.PreparedViewport;
                    var box = runtime.Layout(viewport).ToArray().SingleOrDefault(b =>
                        b.Enabled && runtime.Element(b.Id).Action==step.Click);
                    if (box.Id==Guid.Empty) throw new Exception($"missing {step.Click} in {flow.Active.LevelId} at {frame}: {flow.Message}");
                    var pos = System.Numerics.Vector2.Transform(new(box.Rect.Width*step.Fraction, box.Rect.Height/2),box.Transform);
                    state.PointerX = pos.X*viewport.Scale/state.ScaleX;
                    state.PointerY = pos.Y*viewport.Scale/state.ScaleY;
                    for (int n=1;n>=0;n--) events.Add(new InputEvent { Kind=2, Action=(uint)n, X=state.PointerX,
                        Y=state.PointerY, Sequence=++sequence });
                }
                image = step.Image;
                inputs.Add(new { frame,level=flow.Active.LevelId,flow.Active.Generation,play.Tick,
                    checkpoint=flow.Active.SavedCheckpoint,revision=flow.Store.Current?.Revision ?? 0,
                    hits=game.PriorHits+game.Services.LandedHits,step,events=events.Select(e =>
                    new { e.Sequence,e.Kind,e.Action,e.Key,e.Codepoint,e.X,e.Y }).ToArray() });
                state.Sequence=sequence;
                presenter.ProcessInput(play,state,events.ToArray());
                return pictures && image!=null || frame==faultFrame;
            }
            catch (Exception e) { callbackError = e; throw; }
        }

        void Capture(byte[] pixels,uint w,uint h)
        {
            if (frame==faultFrame)
                throw new InvalidOperationException("probe_interrupt_presentation");
            int light=0,dark=0;
            for (int i=0;i<pixels.Length;i+=4)
            {
                int sum=pixels[i]+pixels[i+1]+pixels[i+2];
                if (sum>440) light++;
                if (sum<256) dark++;
            }
            if(light<100 || dark<100) throw new InvalidDataException("missing frame content");
            shots.Add(image!,CookGraph.Hash(pixels));
            SaveFrame(prefix+"-"+image+".bmp",(int)w,(int)h,pixels);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread();
        var report = runner.VerifyGame(game,Input,Capture,recoverPresentation ? Confirm : null);
        allocated = GC.GetAllocatedBytesForCurrentThread()-allocated;
        File.WriteAllBytes(prefix+"-frames.json",JsonSerializer.SerializeToUtf8Bytes(new
            { product.PlanHash,product.Identity,report.Graphics,costs }));
        File.WriteAllBytes(prefix+"-input.json",JsonSerializer.SerializeToUtf8Bytes(new
            { inputs, marks, shots, allocated, report.Tick, report.SessionId, report.Reason, log=game.Options.Report,
              latest=flow.Message, flow.LastFailure, flow.LastSaveFailure }));
        Console.WriteLine($"  {name} tick={report.Tick} frames={report.RenderedFrames} {report.Reason}, " +
            $"marks={marks.LastOrDefault()} failure={flow.LastFailure} message={flow.Message} site={report.Game?.FailureSite}");
        if (cycleDiagnostics.Count>0)
            File.WriteAllBytes(prefix+"-devices.json",JsonSerializer.SerializeToUtf8Bytes(cycleDiagnostics));
        if (callbackError!=null) throw new InvalidDataException("input step failed",callbackError);
        if (recoverPresentation)
        {
            Check(verified && approvals==1 && report.Graphics is { Recoveries:1, FailedStage:null,
                FirstFault.Operation:(uint)Ncma.Rendering.GpuFailureOperation.ExplicitAbandon,
                Frames:{ Abandoned:1, Pending:false } totals } && totals.Submitted==totals.Presented+1 &&
                report.RenderedFrames==totals.Presented,"same-backend recovery and separate retired frame " +
                JsonSerializer.Serialize(report.Graphics));
        }
        var stats = report.Game!;
        Check(report.ExitCode==0 && report.ShutdownErrors.Length==0 && report.ValidationErrors==0 &&
            report.ValidationWarnings==0 && stats.Route!=null && costs.Count==(runner.PlainReplay ? 0 : (int)report.RenderedFrames) && report.Graphics?.Validation==(validate ?? true) &&
            report.Graphics?.Actual==game.Content.Backend.ToString() && report.Graphics?.Compiled==report.Graphics?.Requested &&
            stats.Dx11DebugLayerEnabled==(game.Content.Backend==Ncma.Runtime.GraphicsBackend.Direct3D11 ? validate ?? true : (bool?)null) &&
            stats.ImpactRequests==(phase==1 && !example.Flat ? 1UL : 0) && stats.LandedHits==stats.ImpactRequests,
            "level replay report");
        Check(stats.CuesPlayed+stats.AudioUnavailable>0 && stats.CuesDropped==0 &&
            (stats.AudioUnavailable>0 || (phase!=1 && stats.InterfacePlayed>0 || phase==1 && stats.EffectsPlayed>0)),
            "audio feedback or explicit device result");
        using var process=Process.GetCurrentProcess();
        var logs=Path.GetDirectoryName(game.Options.Report)!;
        string signal=Path.Combine(logs,$"ready-{process.Id}-{process.StartTime.ToFileTimeUtc()}.json");
        var ready=JsonSerializer.Deserialize<GameReady>(File.ReadAllBytes(signal))!;
        File.Move(signal,prefix+"-ready.json",overwrite:false);
        using var file=JsonDocument.Parse(File.ReadAllBytes(game.Options.Report));
        Check(GameHostCommand.ValidateRoute(game.Content,file.RootElement,ready,
            product.Files.Where(f => f.Path.StartsWith("plugins/",StringComparison.Ordinal))
                .Select(f => Path.GetFileName(f.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase)),"route continuity");
        var digest = CookGraph.Hash(JsonSerializer.SerializeToUtf8Bytes(new
        {
            inputs,marks,stats.LandedHits,stats.ImpactRequests,stats.Route!.Writes,stats.Route.Revision,
            actions=stats.Route.Segments.Select(s => new {s.Level,s.Operation,s.Ticks,s.Hits,s.Checkpoint})
        }));
        File.WriteAllText(prefix+"-events.sha256",digest);
        if (experiment != null)
        {
            using var observer = Process.GetCurrentProcess();
            var measurement = new ReplayMeasurement(observer.Id, report.SessionId, experiment.Enabled,
                digest, report.Tick, report.RenderedFrames, stats.Cadence!, allocated, report.ElapsedSeconds,
                observer.PrivateMemorySize64, observer.WorkingSet64, observer.HandleCount,
                stats.ImpactRequests, stats.LandedHits, stats.CuesPlayed, stats.CuesDropped, stats.AudioUnavailable);
            File.WriteAllBytes(prefix+"-measure.json",JsonSerializer.SerializeToUtf8Bytes(measurement));
        }
        return digest;
    }

    private static string ReadLabel(PlayerPresentation screen,string name)
    {
        var runtime=screen.LevelUi!;
        return runtime.Text(runtime.CaptureDefinition().Elements.Single(e => e.Name==name).Id);
    }
}
