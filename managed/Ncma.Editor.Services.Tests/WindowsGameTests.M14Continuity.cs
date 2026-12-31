using System.Diagnostics;
using System.Text.Json;
using Ncma.Application;
using Ncma.Gameplay;
using Ncma.Editor.Services;
using Ncma.Runtime;
using Ncma.Platform;
using Ncma.Player.App;

internal static partial class WindowsGameTests
{
    // Each measured segment runs in a fresh process. Only the progress directory
    // is shared with the second segment of this exact pair.
    private static void MeasureGraphics(GraphicsCase test,GamePayload product,string root,ShippingLink link,string kind)
    {
        int phase=kind[^1]-'0';
        string folder=kind[..^2], directory=Path.Combine(test.Scene.Base,folder);
        if (phase==0)
        {
            if (Directory.Exists(directory)) throw new IOException("measurement directory was used");
            Directory.CreateDirectory(directory);
        }
        else
        {
            var first=JsonSerializer.Deserialize<ReplayMeasurement>(File.ReadAllBytes(Path.Combine(directory,"retry-measure.json")))!;
            Check(first.Pid!=Environment.ProcessId && !File.Exists(Path.Combine(directory,"continue-input.json")) &&
                first.Events==File.ReadAllText(Path.Combine(test.Scene.Base,"route-0","retry-events.sha256")),"resume measurement");
        }
        bool profile=kind.StartsWith("profile-",StringComparison.Ordinal) || kind.StartsWith("debugprofile-",StringComparison.Ordinal);
        bool validation=kind.StartsWith("validation-",StringComparison.Ordinal) || kind.StartsWith("debugprofile-",StringComparison.Ordinal);
        var experiment=new ReplayCase(test.Scene,test.Project,test.Identity,phase,folder,profile,test.Source,test.Toolchain,ReuseBuffer:true);
        string digest=Walk(test.Scene,product,root,directory,link,phase,false,experiment,validate:validation);
        var prefix=phase==0 ? "retry" : "continue";
        Check(digest==File.ReadAllText(Path.Combine(test.Scene.Base,"route-0",prefix+"-events.sha256")),
            "measurement changed steps/events");
        CheckGraphicsTrace(test,Path.Combine(directory,prefix),profile,validation,false);
        Console.WriteLine($"PASS {test.Profile} {kind} {test.Scene.Level} {digest}");
    }

    private static void CheckGraphicsTrace(GraphicsCase test,string prefix,bool enabled,bool validation,bool cycles)
    {
        string trace=prefix+".nctrace";
        Check(File.Exists(trace)==enabled,"trace selection");
        if (!enabled) return;
        var measurement=JsonSerializer.Deserialize<ReplayMeasurement>(File.ReadAllBytes(prefix+"-measure.json"))!;
        var review=PerformanceTrace.Open(trace);
        var h=review.Header;
        Check(review.Complete && h.Product==test.Identity && h.ReusesBuffer && h.DebugLayer==validation &&
            h.Renderer==test.Backend.PlayerKey() && h.Adapter!=null && h.Driver!=null &&
            h.ReplayHash==review.Footer.InputDigest && review.Footer.EventDigest!=null &&
            review.Footer.Ticks==measurement.Ticks && review.Footer.Frames==measurement.Frames &&
            review.Frames.All(f=>!f.Readback) && review.Gpu.Single(g=>g.Lane==ProfileLane.Frame).Expected>0,
            "incomplete or mismatched performance evidence");
        if (cycles)
        {
            var steady=review.Frames.Where(f=>f.SourceGeneration==4 && f.State.Generation==4 &&
                !f.Paused && !f.Unfocused && !f.NoSurface && !f.Readback && f.TransitionTicks==0 &&
                f.Loop.Outcome==LoopCostOutcome.Completed && f.TickAfter==f.TickBefore+1).TakeLast(120).ToArray();
            Check(steady.Length==120 && steady[^1].Loop.Sequence-steady[0].Loop.Sequence==119 &&
                steady.All(f=>f.State.Revision==2 && !f.State.Title),"steady samples");
            var times=PerformanceTrace.Summarize(steady.Select(f=>(f.Loop.Sequence,
                (double?)((f.Loop.EndedTimestamp-f.Loop.StartedTimestamp)*1000d/h.Frequency))),h.BudgetMs);
            var titles=review.Frames.Select((frame,index)=>(frame,index)).Where(row=>
                row.frame.State.Title && row.frame.State.Generation>1 && row.frame.SourceGeneration==row.frame.State.Generation &&
                !row.frame.Paused && !row.frame.Unfocused && !row.frame.NoSurface && row.frame.Memory!=null &&
                row.frame.State.Revision==2 && !row.frame.State.Retiring)
                .GroupBy(row=>row.frame.State.Generation).Select(group=>group.First()).ToArray();
            Check(titles.Length==20 && titles.All(t=>t.frame.State.Bodies==0 && t.frame.Memory!.Available),
                "20 drained title views");
            var comparisons=titles.Skip(1).Select(t=>review.CompareResources(titles[0].index,t.index)).ToArray();
            Check(comparisons.All(c=>c.SameDevice && c.SameState && c.FullInventory &&
                !c.Domains.Any(d=>d.Domain.ToString() is "Skin" or "Meshes" && d.LiveResources>0)) &&
                titles.Skip(1).All(t=>titles[0].frame.Memory!.Assets.Select(a=>a.Asset).Order()
                    .SequenceEqual(t.frame.Memory!.Assets.Select(a=>a.Asset).Order())),"retained level state");
            File.WriteAllBytes(prefix+"-cycles.json",JsonSerializer.SerializeToUtf8Bytes(new
            {
                start=steady[0].Loop.Sequence,last=steady[^1].Loop.Sequence,times,comparisons,
                titles=titles.Select(t=>new {t.frame.Loop.Sequence,t.frame.Memory!.PrivateBytes,t.frame.Memory!.Handles})
            }));
        }
        review.Export(prefix+"-review.json",review.Select(ProfileFilter.Slowest).First());
    }

    // Hidden real window and actual swap/present. No focus is taken from other
    // applications. This is an instrumented host check, separate from RunRelocated.
    private static void GraphicsContinuity(GraphicsCase test,string root,string dir,ShippingLink link,string kind)
    {
        bool interrupt=kind=="transition";
        int target=kind=="endurance" ? 3600 : interrupt ? 1 : 12;
        using var game=new GameLaunch(root,link,dir);
        using var runner=new PlayerRunner { PlainReplay=true, ValidateReplay=interrupt, VerifyEndurance=!interrupt };
        using var process=Process.GetCurrentProcess();
        using var samples=new StreamWriter(new FileStream(Path.Combine(dir,"samples.jsonl"),FileMode.CreateNew,
            FileAccess.Write,FileShare.Read)) { AutoFlush=true };
        var flow=game.Flow!;
        var time=new Stopwatch();
        bool issued=false, recovered=false, complete=false;
        int approvals=0, readings=0;
        Guid title=Guid.Empty;
        ulong initialDevice=0, frames=0, startFrames=0, startTick=0, skipped=0;
        double next=0;
        Exception? error=null;

        bool Input(PlaySession play,PlayerPresentation view,WindowState state)
        {
            try
            {
                state.Focused=1;
                state.InputReset=state.Overflow=0;
                Check(state.Minimized==0 && !view.CannotPresent && view.Identity?.Backend==test.Backend,"device and drawable");
                view.ProcessInput(play,state,[]);
                if (!game.Ready) return false;
                if (!issued)
                {
                    issued=true;
                    initialDevice=view.Identity!.Generation;
                    title=play.SessionId;
                    Check(flow.Active.IsTitle && flow.Active.NewGame(test.Scene.Level),
                        "schedule new game");
                    return interrupt;
                }
                if (interrupt && !recovered)
                {
                    Check(approvals==1 && flow.Active.IsTitle && flow.Active.Generation==1 && title==play.SessionId &&
                        flow.Store.Writes==0 && flow.Store.Current==null && flow.Rejected==1 && flow.Failures==0 &&
                        view.Identity!.Generation!=initialDevice && flow.Message.Contains("取消",StringComparison.Ordinal),
                        "cancel switch once, retain title state");
                    recovered=true;
                    Check(flow.Active.NewGame(test.Scene.Level),"new decision after recovery");
                    return false;
                }
                Check(flow.Active.LevelId==test.Scene.Level && flow.Active.Generation==2 && !flow.Retiring &&
                    flow.Active.Failure==null && flow.Store.Writes==1 && flow.Store.Current?.Revision==1 &&
                    play.SessionId!=title && play.State==PlayState.Running && game.Services.LandedHits==0,
                    "stable active level and unique new game");
                if (play.Tick==0) return false;
                ulong presented=view.TotalPresentedFrames;
                if (!time.IsRunning)
                {
                    startFrames=presented;
                    startTick=play.Tick;
                    time.Start();
                }
                double elapsed=time.Elapsed.TotalSeconds;
                if (presented-startFrames!=play.Tick-startTick) ++skipped;
                frames=presented-startFrames;
                complete=elapsed>=target;
                if (elapsed>=next || complete)
                {
                    var ledger=view.ProfileLedger!;
                    Check(!ledger.Failed && !ledger.ActiveFrame && ledger.PureUi==test.Scene.Flat &&
                        ledger.Generation==view.Identity!.Generation,"ledger state");
                    process.Refresh();
                    samples.WriteLine(JsonSerializer.Serialize(new { elapsed,presented,play.Tick,
                        process.PrivateMemorySize64,process.WorkingSet64,process.HandleCount,
                        cpu=process.TotalProcessorTime.TotalMilliseconds,ledger.Generation,ledger.Domains,
                        diagnostics=view.ProfileDeviceDiagnostics() }));
                    ++readings;
                    next=elapsed+5;
                }
                if (complete) { time.Stop(); runner.EndReplay=true; }
                return false;
            }
            catch(Exception e) { error=e; throw; }
        }
        void Disrupt(byte[] _,uint width,uint height) =>
            throw new InvalidOperationException("probe_disrupt_new_game");
        var report=runner.VerifyGame(game,Input,Disrupt,interrupt ? request =>
            ++approvals==1 && !request.Retry && request.Review.RendererGeneration==initialDevice &&
            request.Review.Play.SessionId==title : null);
        time.Stop();
        File.WriteAllBytes(Path.Combine(dir,"result.json"),JsonSerializer.SerializeToUtf8Bytes(new {
            test.Profile,test.Identity,kind,target,issued,recovered,complete,approvals,readings,
            startFrames,startTick,frames,skipped,seconds=time.Elapsed.TotalSeconds,report
        }));
        if (error!=null) throw new InvalidDataException("active level",error);
        Check(complete && frames>0 && skipped==0 && report.ExitCode==0 && report.ShutdownErrors.Length==0 &&
            report.ValidationErrors==0 && report.ValidationWarnings==0 && report.Tick==report.RenderedFrames &&
            report.Graphics is { FailedStage:null, Frames:{ Pending:false } counts } graphics &&
            graphics.Actual==test.Backend.ToString() && graphics.Validation==interrupt &&
            graphics.Recoveries==(interrupt ? 1 : 0) && approvals==graphics.Recoveries &&
            counts.Abandoned==(ulong)approvals && counts.Submitted==counts.Presented+counts.Abandoned &&
            counts.Presented==report.RenderedFrames && counts.Presented==startFrames+frames &&
            report.Game!.Route!.Writes==1 && report.Game.Route.Segments.Length==2 &&
            report.Game.Route.Segments[1].Ticks==startTick+frames &&
            report.Game.Route.Segments[0].Ticks+startTick==startFrames,"frame and level accounting");
    }
}
