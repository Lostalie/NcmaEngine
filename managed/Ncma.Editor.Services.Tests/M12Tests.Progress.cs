using Ncma;
using Ncma.Application;
using Ncma.Player.App;

internal static partial class M12Tests
{
    private static GameContent Fixture(string slot = "game", Guid? project = null)
    {
        var id = new GameIdentity(project ?? Guid.NewGuid(), "release", new string('A',64), "Lighthouse",
            "1.0.0", slot, "Release","FrameworkDependent");
        return new(2,id,new(1280,720,false,"High","Flat2D",null,null,60),1,[],[],"",null!,null,null,
            false,false,[],[])
        {
            Levels = [new("console",null,[new("lamp",Guid.NewGuid(),["signal"])],["relay"]),
                new("title",null,[],[])]
        };
    }

    private static GameFlowRun Run(GameContent content, string output)
    {
        Directory.CreateDirectory(output);
        var flow = new GameFlowRun(content, new GameStorage(content.Identity,output));
        flow.Enable(Guid.NewGuid());
        return flow;
    }

    private static void Publish(GameFlowRun flow)
    {
        var command = flow.Take() ?? throw new Exception("no request");
        var candidate = flow.Candidate(command);
        candidate.Bind(Guid.NewGuid());
        Check(flow.CommitProgress(command), "progress commit");
        flow.Publish(command,candidate);
        Check(flow.Take() == null, "one frame, one commit");
    }

    private static void Activation(string output)
    {
        var game = Fixture();
        var flow = Run(game,output);
        var title = flow.Active;
        Check(!title.Enter("console") && !title.Continue() && !title.NewGame("absent"), "invalid title action");
        Check(title.NewGame("console") && !title.NewGame("console"), "repeated event");
        var item = flow.Take()!;
        var next = flow.Candidate(item);
        Check(!next.Complete() && !next.SaveCheckpoint("lamp",[1]) && !title.NewGame("console"), "frozen startup");
        flow.Abort(item,"injected");
        Check(flow.Active == title && !flow.Active.HasProgress && title.NewGame("console"),"abort preserves source");
        Publish(flow);
        Check(!title.NewGame("console",true) && !next.ReturnToTitle() && !flow.Active.SaveCheckpoint("signal",[2]),"stale and alias");
        var start = flow.Active;
        start.Fail("defeat");
        Check(!start.Complete() && !start.Enter("console") && !start.SaveCheckpoint("lamp",[1]),"defeat cannot settle");
        Check(start.Retry(),"retry before checkpoint");
        Publish(flow);
        Check(flow.Active.SpawnObject == null && flow.Active.Progress.IsEmpty, "entry retry");
        byte[] payload = [1,2];
        Check(flow.Active.SaveCheckpoint("lamp",payload), "checkpoint queue");
        payload[0] = 3;
        Check(flow.Take() == null && flow.Store.Current!.Payload[0] == 1 && flow.Active.Retry(),"copied data");
        Publish(flow);
        Check(flow.Active.SpawnObject == game.Levels![0].Checkpoints[0].ObjectId && flow.Active.Progress.Span[0] == 1,
            "retry resolves current UUID");
        Check(flow.Active.ReturnToTitle(),"return");
        Publish(flow);
        Check(!flow.Active.NewGame("console") && flow.Active.Continue(),"new game needs confirmation");
        Publish(flow);
        flow.Store.File.BeforeReplace = () => throw new IOException("disk full");
        Check(flow.Active.SaveCheckpoint("lamp",[4]) && flow.Take() == null && flow.Store.Current!.Payload[0] == 1,
            "checkpoint failure preserves previous");
        Check(flow.Active.Complete(), "completion attempt");
        var failed = flow.Take()!;
        Check(!flow.CommitProgress(failed),"failed completion");
        flow.Abort(failed,null);
        flow.Store.File.BeforeReplace = null;
        Check(!flow.Active.IsTitle && flow.Active.Complete() && !flow.Active.Complete(),"one retryable completion");
        Publish(flow);
        flow = Run(game,output);
        Check(flow.Active.Completed && !flow.Active.Continue() && flow.Active.NewGame("console", true),"restart completed");
        Publish(flow);
        Check(!flow.Active.Completed && flow.Store.Current!.Checkpoint == null,"new entry persisted");
        Check(flow.Active.SaveCheckpoint("lamp",[2]),"queue before close");
        flow.Close();
        Check(flow.Take()==null && !flow.Active.Retry() && !flow.Active.SaveCheckpoint("lamp",[3]) &&
            Run(game,output).Store.Current!.Checkpoint==null,"close revokes callbacks and queued state");
        Reject(() => flow.Active.Hud("caption","late"),"game_hud_stale");
    }

    private static void Progress(string output)
    {
        var game = Fixture();
        var storage = new GameStorage(game.Identity,output);
        storage.Save(0,[1,2,3,4]);
        storage.Save(31,[9]);
        var preview = new GameStorage(game.Identity,output,preview:true);
        preview.Save(31,[5]);
        Check(preview.Load(0) == null && storage.Load(31)![0] == 9, "isolated editor trial");
        string path = storage.CheckedPath("Saves","checkpoint.sav");
        byte[] Old(int version = 1, string point = "signal", GameIdentity? id = null) =>
            CheckpointStore.Encode(id ?? game.Identity,new("relay",point,[11,19],17),version);
        File.WriteAllBytes(path,Old());
        var flow = Run(game,output);
        Check(flow.Store.Migrating && flow.Active.Continue(),"v1 aliases");
        var request = flow.Take()!;
        Check(flow.Candidate(request).SpawnObject == game.Levels![0].Checkpoints[0].ObjectId,"migrated anchor");
        flow.Store.File.BeforeReplace = () => throw new IOException("interrupted");
        Check(!flow.CommitProgress(request) && File.ReadAllBytes(path).SequenceEqual(Old()), "power cut before replace");
        flow.Abort(request,null);
        flow = Run(game,output);
        Check(flow.Active.Continue(),"resume after interruption");
        Publish(flow);
        var original = Directory.GetFiles(Path.GetDirectoryName(path)!,"checkpoint.sav.before-*").Single();
        Check(File.ReadAllBytes(original).SequenceEqual(Old()) && flow.Store.Current!.Revision == 18 &&
            flow.Store.Migrations == 1 && flow.Active.Progress.Span[1] == 19,"migration source and revision");
        flow = Run(game,output);
        Check(!flow.Store.Migrating && flow.Active.Continue(),"not migrated twice");
        Publish(flow);
        Check(flow.Store.Writes == 0 && storage.Load(0)!.Length == 4 && storage.Load(31)![0] == 9,"legacy slots");
        Check(!Run(Fixture("demo",game.Identity.ProjectId),output).Active.HasProgress &&
            !Run(Fixture(),output).Active.HasProgress, "slot and game isolation");
        var low = game with { Identity = game.Identity with { Purpose = "LowSpec", ProfileId = "low" } };
        Check(Run(low,output).Active.CanContinue,"shared release slot");
        flow.Store.File.BeforeReplace = () => File.WriteAllBytes(path,Old(2));
        Check(flow.Active.SaveCheckpoint("lamp",[99]) && flow.Take() == null &&
            flow.LastSaveFailure == "changed" && File.ReadAllBytes(path).SequenceEqual(Old(2)), "external replacement");
        foreach (byte[] bytes in new[]{Old(3),Old(1,"missing"),Old(1,"signal",Fixture().Identity),new byte[]{1,2,3}})
        {
            File.WriteAllBytes(path,bytes);
            flow = Run(game,output);
            Check(flow.Store.Blocked && !flow.Active.Continue() && !flow.Active.NewGame("console",true) &&
                File.ReadAllBytes(path).SequenceEqual(bytes), "blocked original");
        }
        File.WriteAllBytes(path + ".previous", Old());
        flow = Run(game,output);
        Check(flow.Active.CanRecover && !flow.Active.Recover(false) && flow.Active.Recover(true), "confirmed recovery");
        Publish(flow);
        Check(flow.Active.CheckpointId == "lamp" && flow.Store.Restores == 1 && Run(game,output).Active.CanContinue &&
            File.ReadAllBytes(path + ".previous").SequenceEqual(Old()),"recovery preserves valid backup");
        flow = Run(game,output);
        Check(flow.Active.Continue(),"reopen recovered record");
        Publish(flow);
        var valid = File.ReadAllBytes(path);
        flow.Store.File.BeforeReplace = () => File.WriteAllBytes(path+".previous",Old(99));
        Check(flow.Active.SaveCheckpoint("lamp",[5]) && flow.Take()==null && flow.LastSaveFailure=="changed" &&
            File.ReadAllBytes(path).SequenceEqual(valid) && File.ReadAllBytes(path+".previous").SequenceEqual(Old(99)),
            "external backup replaced after staging");
        flow = Run(game,output);
        Check(flow.Store.Blocked && !flow.Active.Continue() && !flow.Active.NewGame("console",true),
            "future backup protected");
        File.WriteAllBytes(path+".previous",Old());
        File.WriteAllBytes(path,Old(99));
        flow = Run(game,output);
        Check(!flow.Active.CanRecover && !flow.Active.NewGame("console",true), "unknown version cannot be overwritten");
    }

    private static void Preferences(string output)
    {
        var game = Fixture();
        var storage = new GameStorage(game.Identity,output) { Muted = true };
        var settings = new GamePreferences(storage,game.Identity);
        Check(settings.Value.Muted, "legacy mute");
        var map = settings.Value.Bindings;
        Reject(() => map.Rebind(GameAction.Confirm,74),"conflict");
        Reject(() => map.Rebind(GameAction.Back,384),"reserved");
        Check(map[GameAction.Confirm] == 257 && map[GameAction.Attack] == 74,"cancel");
        map = map.Rebind(GameAction.Confirm,74,true).Rebind(GameAction.Left,385);
        Check(map[GameAction.Attack] == 257 && map[GameAction.Left] == 385 && map.Assigned(65) == null,"key swap");
        var values = new GameOptions("灯塔",map,80,20,50,false);
        Check(settings.Apply(values) && values.Gain(CueGroup.Interface)==1600 && values.Gain(CueGroup.Effects)==4000,"group gain");
        var again = new GamePreferences(storage,game.Identity);
        Check(again.Value.Name == "灯塔" && again.Value.Bindings[GameAction.Confirm] == 74 &&
            !again.Value.Muted && again.Value.Effects == 50,"persisted settings");
        Check(again.Apply(again.Value with { Muted=true }) && again.Value.Gain(CueGroup.Interface)==0 &&
            again.Value.Master==80 && again.Value.Interface==20,"mute preserves sliders");
        Check(!settings.Apply(values with { Name="external" }),"stale preference writer");
    }
}
