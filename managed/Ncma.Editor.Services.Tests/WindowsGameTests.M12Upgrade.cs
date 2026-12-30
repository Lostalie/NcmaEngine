using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Player.App;

internal static partial class WindowsGameTests
{
    private static ExportLaunch GuardTrial(Example project,GameExportWorkspace workspace,ExportReceipt staged,string preview)
    {
        string PathFor(string name) => Path.Combine(project.Base,name);
        string file = Path.Combine(preview,"Saves","checkpoint.sav");
        var id = new GameIdentity(project.ProjectId,"release","","","","game","","");
        var walk = Trial(workspace,staged,preview,TrialAction.WalkToLamp,PathFor("walk.json"));
        byte[] saved = File.ReadAllBytes(file);
        Check(saved.SequenceEqual(CheckpointStore.Encode(id,new("yard","amber",[1],2))),"3D checkpoint before window close");
        File.WriteAllBytes(PathFor("yard-checkpoint.sav"),saved);
        var win = Trial(workspace,staged,preview,TrialAction.WinAfterRestart,PathFor("preview.json"));
        var first = JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(PathFor("walk.json"))).GetProperty("game");
        var second = JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(PathFor("preview.json"))).GetProperty("game");
        var a = first.GetProperty("route");
        var b = second.GetProperty("route");
        var route = b.GetProperty("segments");
        Check(a.GetProperty("run").GetGuid()!=b.GetProperty("run").GetGuid() &&
            a.GetProperty("segments").GetArrayLength()==2 && a.GetProperty("writes").GetInt32()==2 &&
            a.GetProperty("revision").GetInt32()==2 && first.GetProperty("landedHits").GetInt32()==0 &&
            route.GetArrayLength()==3 && route[1].GetProperty("level").GetString()=="yard" &&
            route[1].GetProperty("operation").GetString()=="Continue" &&
            route[1].GetProperty("checkpoint").GetString()=="amber" &&
            route[2].GetProperty("operation").GetString()=="Complete" && b.GetProperty("completed").GetBoolean() &&
            second.GetProperty("landedHits").GetInt32()==1 && second.GetProperty("impactRequests").GetInt32()==1 &&
            b.GetProperty("writes").GetInt32()==1 && b.GetProperty("revision").GetInt32()==3 &&
            File.ReadAllBytes(file+".previous").SequenceEqual(saved) &&
            File.ReadAllBytes(file).SequenceEqual(CheckpointStore.Encode(id,new("yard",null,[],3,true))),
            "3D independent restart, finish, retain checkpoint");
        Console.WriteLine($"  3D walk/close, restart/continue/strike/finish: {walk.ProcessId}, {win.ProcessId}");
        return win;
    }

    // Exercise a real save by the prior LowSpec product, followed by two separate
    // launches of the new Release product. Only this test's preview slot is used.
    private static ExportLaunch UpgradeTrial(string repository,Example project,WindowsGameTools tools,
        GameExportWorkspace workspace,ExportReceipt staged,string preview)
    {
        // Sibling workspaces keep both staged DLL paths within the Windows loader limit.
        var previous = new Example(repository,Path.GetDirectoryName(project.Base)!,tools.Kit,true,false,
            levels:true,legacyProject:project.ProjectId);
        var source = new GameExportWorkspace(previous.Project);
        var low = source.Preflight(new("low-spec",previous.Target,RuntimeMode:"FrameworkDependent"));
        Check(previous.Anchor!=project.Anchor && low.Profile.DataSlot=="game","separate revision, shared game slot");
        var old = Build(source,low,tools);
        string file = Path.Combine(preview,"Saves","checkpoint.sav");
        string PathFor(string stem) => Path.Combine(project.Base,stem);
        JsonElement Verify(ExportReceipt receipt, GameExportWorkspace host, TrialAction action,string record,
            string level,string? checkpoint,int writes,int migrations,ulong revision,out ExportLaunch result)
        {
            result = Trial(host,receipt,preview,action,PathFor(record));
            var root = JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(PathFor(record)));
            var route = root.GetProperty("game").GetProperty("route");
            var parts = route.GetProperty("segments");
            Check(parts.GetArrayLength()==2 && parts[1].GetProperty("level").GetString()==level &&
                parts[1].GetProperty("operation").GetString()==(checkpoint==null ? "NewGame" : "Continue") &&
                parts[1].GetProperty("checkpoint").GetString()==checkpoint && parts[1].GetProperty("ticks").GetUInt64()>0 &&
                route.GetProperty("migrations").GetInt32()==migrations && route.GetProperty("writes").GetInt32()==writes &&
                route.GetProperty("revision").GetUInt64()==revision && route.GetProperty("failures").GetInt32()==0,
                "unexpected upgrade route " + action);
            return route;
        }

        var before = Verify(old,source,TrialAction.OldCheckpoint,"old-low.json","relay",null,2,0,2,out var legacy);
        byte[] original = File.ReadAllBytes(file);
        File.WriteAllBytes(PathFor("prior-checkpoint.sav"),original);
        var expected = CheckpointStore.Encode(new GameIdentity(project.ProjectId,"low-spec","","","","game","",""),
            new GameProgress("relay","signal",[1],2));
        Check(original.SequenceEqual(expected),"old game wrote a different mission state");
        var upgraded = Verify(staged,workspace,TrialAction.Upgrade,"upgrade.json","console","amber",1,1,3,out var upgrade);
        byte[] updated = File.ReadAllBytes(file);
        File.WriteAllBytes(PathFor("migrated-checkpoint.sav"),updated);
        string archive = Directory.GetFiles(Path.GetDirectoryName(file)!,"checkpoint.sav.before-*").Single();
        Check(File.ReadAllBytes(archive).SequenceEqual(original) &&
            updated.SequenceEqual(CheckpointStore.Encode(new GameIdentity(project.ProjectId,"release","","","","game","",""),
                new GameProgress("console","amber",[1],3))),"migrated aliases, payload and exact original");
        var reopened = Verify(staged,workspace,TrialAction.Reopen,"preview.json","console","amber",0,0,3,out var trial);
        Check(reopened.GetProperty("run").GetGuid()!=upgraded.GetProperty("run").GetGuid() &&
            File.ReadAllBytes(file).SequenceEqual(updated),"reopening migrated record must be read-only");
        File.WriteAllBytes(PathFor("upgrade-evidence.json"),JsonSerializer.SerializeToUtf8Bytes(new
        {
            old.Target.Plan,PreviousAnchor=previous.Anchor,project.Anchor,Original=CookGraph.Hash(original),
            Updated=CookGraph.Hash(updated),Archive=CookGraph.Hash(File.ReadAllBytes(archive)),
            before,upgraded,reopened,legacy,upgrade,trial
        }));
        Console.WriteLine($"  LowSpec relay/signal -> Release console/amber: {legacy.ProcessId}, {upgrade.ProcessId}, {trial.ProcessId}");
        return trial;
    }
}
