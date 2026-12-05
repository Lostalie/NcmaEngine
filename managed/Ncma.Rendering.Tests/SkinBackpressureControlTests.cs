using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Gameplay;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Scene;
using Ncma.Scene.Rendering;

internal static unsafe partial class Program
{
    // Isolated path characterization, NOT a replacement for the original Medium test.
    // A managed test delegate returns Busy once; this does not prove native slot exhaustion.
    private static int SkinBackpressureControlTests(string plugins, string output)
    {
        plugins=Path.GetFullPath(plugins);
        output=Path.Combine(Path.GetFullPath(output),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(output);
        var repo=new DirectoryInfo(plugins);
        while(!File.Exists(Path.Combine(repo.FullName,"Build.bat")))repo=repo.Parent??throw new Exception("Repo missing");
        var fixture=new SkinFixture(output);var(document,camera,actors)=fixture.Scene();
        string gameplay=Path.Combine(repo.FullName,"out/managed/Ncma.Gameplay.Sample.dll");
        File.Copy(gameplay,Path.Combine(fixture.Root,"gameplay.dll"));
        File.Copy(Path.ChangeExtension(gameplay,".deps.json"),Path.Combine(fixture.Root,"gameplay.deps.json"));
        SceneDocumentFiles.Save(document,Path.Combine(fixture.Root,"start.ncmascene"));
        string project=Path.Combine(fixture.Root,"project.ncmaproject");
        File.WriteAllBytes(project,JsonSerializer.SerializeToUtf8Bytes(
            new ProjectConfiguration(1,fixture.Project,"Skin Busy control","start.ncmascene","gameplay.dll","Direct3D11",[],SceneCamera:camera),
            new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase}));
        var checks=new List<object>();var failures=new List<string>();var observations=new List<object>();
        string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
        void Pass(bool ok,string label) { checks.Add(new{label,passed=ok});if(!ok)failures.Add(label);Console.WriteLine((ok?"PASS ":"FAIL ")+label); }
        TargetRetentionContract(plugins,Pass);
        foreach(bool suspend in new[]{false,true}) {
            string label=suspend?"restore":"visible";
            // Each scenario owns a new real Editor and native generation.
            using(var editor=new CandidatePresentation(plugins,ProjectContext.Load(project),true,false,false)) {
                editor.Start();ulong frame=0;var renderer=EnvironmentProductEvidence.Field<RendererSession>(editor,"_renderer");
                var state=EnvironmentProductEvidence.Field<PlatformWindow>(editor,"_window").State;
                state.Focused=1;state.InputReset=state.Overflow=0;
                int waits=0;
                void Drain() { renderer.WaitIdle();waits++; } // Existing native 2s bound; this new control only, never Medium.
                (byte[] Raw,byte[] Composite) Draw(bool capture=true) {
                    byte[]? raw=null,composite=null;
                    if(capture) {
                        editor.CaptureNextViewportForVerification((p,_,_)=>raw=p);
                        editor.CaptureNextCompositeViewportForVerification((p,_,_)=>composite=p);
                    }
                    editor.SetWindowInputForVerification(state,[]);
                    var f=new FrameContext(++frame,0);
                    editor.ApplyEditorIntents(f);editor.PumpAgent(f);editor.BeginPresentation(f);
                    editor.SubmitInput(f);editor.AdvancePlay(f);
                    try {editor.Present(f);}
                    catch(Exception error) {
                        Console.WriteLine("PRIMARY Present "+error.GetType().Name+
                            (error is PluginException native?$" phase={native.Phase} result={native.Result}":""));
                        throw;
                    }
                    return capture?(raw??throw new Exception("Raw capture absent"),composite??throw new Exception("Composite capture absent")):([],[]);
                }
                Drain();Draw();Drain();Draw();
                var owner=editor.VerificationEditor;var author=owner.Document.CaptureBytes();var history=owner.Edit!.State;
                var play=owner.StartPlay();play.Pause();Drain();Draw();
                var playHistory=owner.Edit.State;
                Pass(!history.Frozen&&playHistory==history with{Frozen=true}&&author.SequenceEqual(owner.Document.CaptureBytes()),label+": StartPlay changes only the declared edit freeze");
                var scene=EnvironmentProductEvidence.Field<SceneRenderSession>(editor,"_playScene");
                Check(scene.Costs.GpuSubmitted&&scene.Costs.GeometryDraws>0&&scene.Animation is not null,"Control needs a real visible animated scene");
                string State()=>JsonSerializer.Serialize(new{play.Status,world=play.Scene.World.Identity,play.Tick,
                    checkpoint=Hash(play.Scene.CaptureCheckpoint().CopyBytes())});
                var view=editor.VerificationViewport;
                byte[] clearReference=new byte[checked((int)(view.Width*view.Height*4))];
                // Independent native clear target oracle; no replacement of the Editor target.
                using(var clear=renderer.CreateViewTarget(view.Width,view.Height)) {
                    renderer.SubmitResources(++frame,[],new(0,0,view.Width,view.Height),new(.015f,.02f,.03f,1),
                        new(System.Numerics.Vector3.Zero,System.Numerics.Vector3.UnitY,System.Numerics.Vector4.One),clear);
                    renderer.CaptureTarget(clear,clearReference);renderer.Present();
                }
                Drain();var before=Draw();var expectedState=State();var simulation=editor.LastSimulationCosts;
                var target=EnvironmentProductEvidence.Field<GpuViewTarget>(editor,"_viewportTarget");var token=target.ImageToken;
                var beforeStats=renderer.Stats;var beforeSkin=renderer.SkinStats;ulong pressure=scene.SkinBackpressureFrames;
                Check(!before.Raw.SequenceEqual(clearReference)&&scene.Costs.GpuSubmitted,"Control baseline must contain geometry, not an already blank frame");
                if(suspend) {
                    var visible=state;state.Minimized=1;state.FramebufferWidth=state.FramebufferHeight=0;Draw(false);
                    state.Minimized=0;state.FramebufferHeight=visible.FramebufferHeight;Draw(false);state=visible;
                    Pass(renderer.Stats.Presents==beforeStats.Presents&&renderer.Stats.SubmittedFrames==beforeStats.SubmittedFrames,label+": suspension submits no frames");
                    Pass(State()==expectedState&&target.ImageToken==token,label+": suspension retains state and target");
                }
                var field=typeof(RendererSession).GetField("_updateSkin",BindingFlags.Instance|BindingFlags.NonPublic)??throw new Exception("Update seam absent");
                var original=field.GetValue(renderer) as UpdateSkin??throw new Exception("Native update delegate absent");
                int injectedCalls=0;bool validBatch=true;
                UpdateSkin busy=(module,generation,batch,requests,palette,error)=>{
                    injectedCalls++;
                    validBatch&=module!=0&&generation==beforeSkin.Generation&&batch!=null&&batch->Size==32&&batch->Frame==frame&&
                        batch->Generation==generation&&batch->Count>0&&batch->Palettes>0&&requests!=null&&palette!=null&&error!=null;
                    if(error!=null)*error=default;
                    return (uint)PluginResult.Busy;
                };
                (byte[] Raw,byte[] Composite) skipped;
                field.SetValue(renderer,busy);
                try { skipped=Draw(); }
                finally {
                    bool owned=ReferenceEquals(field.GetValue(renderer),busy);
                    field.SetValue(renderer,original);
                    Check(owned&&ReferenceEquals(field.GetValue(renderer),original),"Control restores exactly the saved delegate even on draw failure");
                }
                Pass(injectedCalls==1&&validBatch,label+": one valid injected Busy, original native update not called");
                Pass(!scene.Costs.GpuSubmitted&&scene.Costs.GeometryDraws>0&&scene.View?.Camera is not null,label+": valid scene declined GPU submission");
                Pass(scene.SkinBackpressureFrames==pressure+1&&scene.ReadAnimationPresentation() is null,label+": one backpressure with no fabricated animation submission");
                Pass(renderer.SkinStats.Batches==beforeSkin.Batches&&renderer.SkinStats.PaletteBytes==beforeSkin.PaletteBytes,label+": Busy submits no skin batch or palette bytes");
                Pass(renderer.Stats.SubmittedFrames==beforeStats.SubmittedFrames+1&&renderer.Stats.Presents==beforeStats.Presents+1,label+": Editor still presents one fallback frame");
                Pass(skipped.Raw.SequenceEqual(before.Raw)&&!skipped.Raw.SequenceEqual(clearReference),label+": v2 Busy retains exact valid scene image");
                Pass(skipped.Composite.SequenceEqual(before.Composite),label+": v2 retained viewport reaches actual GUI composite");
                Pass(State()==expectedState&&editor.LastSimulationCosts==simulation,label+": paused simulation and sample unchanged");
                Pass(ReferenceEquals(target,EnvironmentProductEvidence.Field<GpuViewTarget>(editor,"_viewportTarget"))&&target.ImageToken==token,label+": same target identity, not target loss or resize");
                var busyHistory=owner.Edit.State;var busyAuthor=owner.Document.CaptureBytes();
                Pass(author.SequenceEqual(busyAuthor)&&busyHistory==playHistory,label+": author bytes and complete in-Play history unchanged");
                Drain();var resumed=Draw();
                Pass(scene.Costs.GpuSubmitted&&scene.SkinBackpressureFrames==pressure+1&&renderer.SkinStats.Batches==beforeSkin.Batches+1,label+": saved native update resumes without another Busy");
                Pass(resumed.Raw.SequenceEqual(before.Raw)&&resumed.Composite.SequenceEqual(before.Composite),label+": resumed native submission restores exact raw and composite image");
                Pass(State()==expectedState,label+": resumed rendering does not advance paused simulation");
                Pass(renderer.Stats.ValidationErrors==0&&renderer.Stats.ValidationWarnings==0,label+": native API zero errors and warnings");
                ulong finalPressure=scene.SkinBackpressureFrames;
                // v2 negative controls: stale/absent images must not be resurrected by Busy.
                int initialInjectedCalls=injectedCalls;
                bool Clear(byte[] pixels) {
                    if(pixels.Length==0||pixels.Length%4!=0)return false;
                    for(int i=0;i<pixels.Length;i++)if(pixels[i]!=clearReference[i%4])return false;
                    return true;
                }
                (byte[] Raw,byte[] Composite) BusyDraw() {
                    int prior=injectedCalls;field.SetValue(renderer,busy);
                    try {var result=Draw();Check(injectedCalls==prior+1&&validBatch,"One valid Busy for boundary control");return result;}
                    finally {field.SetValue(renderer,original);Check(ReferenceEquals(field.GetValue(renderer),original),"Restore boundary delegate");}
                }
                var beforeResize=state;state.Width-=31;state.Height-=17;state.FramebufferWidth-=31;state.FramebufferHeight-=17;
                var resized=BusyDraw();
                Pass(Clear(resized.Raw)&&resized.Raw.Length!=before.Raw.Length,label+": resized first Busy clears new target, not old dimensions");
                state=beforeResize;Drain();Draw();
                var world=play.Scene.World;var cameraEntity=world.FindEntity(camera);var savedCamera=world.Get<CameraData>(cameraEntity);
                world.Remove<CameraData>(cameraEntity);var noCamera=Draw();
                Pass(Clear(noCamera.Raw)&&scene.SubmissionOutcome==SceneSubmissionOutcome.NoCamera&&scene.SubmissionFrame==frame,label+": missing camera clears and publishes this-frame reason");
                world.Set(cameraEntity,savedCamera);var cameraBusy=BusyDraw();
                Pass(Clear(cameraBusy.Raw)&&scene.SubmissionOutcome==SceneSubmissionOutcome.Backpressure,label+": camera restored into Busy cannot revive invalidated image");
                Drain();Draw();
                var actor=world.FindEntity(actors[0]);var skin=world.Get<SkinnedMeshData>(actor);
                world.Remove<SkinnedMeshData>(actor);var empty=Draw();
                Pass(Clear(empty.Raw)&&scene.SubmissionOutcome==SceneSubmissionOutcome.Empty&&scene.SubmissionFrame==frame,label+": empty scene clears instead of stale Busy retention");
                world.Set(actor,skin);var emptyBusy=BusyDraw();
                Pass(Clear(emptyBusy.Raw),label+": empty-to-Busy does not resurrect obsolete pixels");
                Drain();Draw();
                owner.StopPlay();var another=owner.StartPlay();another.Pause();var changed=BusyDraw();
                Pass(another.Scene.World.Identity!=world.Identity&&Clear(changed.Raw),label+": new Play world first Busy cannot reuse previous scene");
                owner.StopPlay();Drain();Draw();
                var stoppedHistory=owner.Edit.State;
                Pass(author.SequenceEqual(owner.Document.CaptureBytes())&&stoppedHistory==history,label+": Stop restores exact original author bytes and edit state");
                observations.Add(new{label,injectedCalls=initialInjectedCalls,boundaryInjectedCalls=injectedCalls-initialInjectedCalls,syntheticBusy=true,nativeSlotExhaustionProven=false,waits,
                    busySubmitted=false,pressureBefore=pressure,pressureAfter=finalPressure,
                    historyBefore=history,historyInPlay=playHistory,historyAfterBusy=busyHistory,historyAfterStop=stoppedHistory,
                    authorBefore=Hash(author),authorAfterBusy=Hash(busyAuthor),
                    rawBefore=Hash(before.Raw),rawBusy=Hash(skipped.Raw),rawResumed=Hash(resumed.Raw),clear=Hash(clearReference),
                    compositeBefore=Hash(before.Composite),compositeBusy=Hash(skipped.Composite),compositeResumed=Hash(resumed.Composite),
                    stateSha256=Hash(System.Text.Encoding.UTF8.GetBytes(expectedState))});
                File.WriteAllBytes(Path.Combine(output,label+"-before.png"),Png(view.Width,view.Height,before.Raw));
                File.WriteAllBytes(Path.Combine(output,label+"-busy.png"),Png(view.Width,view.Height,skipped.Raw));
                File.WriteAllBytes(Path.Combine(output,label+"-resumed.png"),Png(view.Width,view.Height,resumed.Raw));
            }
            Pass(EnvironmentProductEvidence.NativePaths(plugins).Length==0,label+": all native modules unloaded");
        }
        File.WriteAllText(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{
            kind="m8.7.skin-backpressure-retention.v2",checks,observations,failures,
            originalMediumExecuted=false,historicalFailureResolved=false,productionChanged=true,stageAccepted=false}));
        Console.WriteLine($"Skin backpressure control completed: scenarios=2 checks={checks.Count} failures={failures.Count}; {output}");
        return failures.Count==0?0:1;
    }
}

