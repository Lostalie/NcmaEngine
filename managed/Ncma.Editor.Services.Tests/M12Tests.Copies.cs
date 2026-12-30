using System.Text.Json;
using Ncma.Editor.Services;
using Ncma.Export;

internal static partial class M12Tests
{
    private static void Copies(string output)
    {
        var path = M11PrefabTests.Create(output);
        using var f = new M10WorkspaceTests.Fixture(path,output);
        var author = f.Project;
        var edits = new ProjectChanges(author,f.Workspace,f.Scripts);
        const string main = StarterProject.Main;
        var draft = edits.OpenLevels();
        draft.Set(main,"title");
        draft.SetCheckpoint(main,"lamp",f.Player);
        string next = draft.Duplicate(main);
        Check(draft.Find(next)!.Id!=draft.Find(main)!.Id && draft.Find(next)!.Aliases.IsEmpty,"copy identity");
        draft.Set(next,"harbor");
        draft.Move(next,0);
        string temporary = draft.Duplicate(next);
        draft.Remove(temporary);
        Check(draft.Levels.Length==2 && draft.Find(temporary)==null &&
            draft.Levels[0].Id=="harbor" && draft.Entry==main && draft.Find(next)!.Checkpoints.Single().ObjectId==f.Player,
            "reorder and discard unsaved copy");
        Reject(()=>draft.Remove(main),"启动关卡");
        string scene = author.Full(next);
        byte[] manifest = File.ReadAllBytes(path);
        var candidate = edits.PreviewLevels(draft);
        Check(candidate.Files.Length==3 && !File.Exists(scene),"nonwriting preview");
        FileStream? held = null;
        try
        {
            Reject(()=>edits.Commit(candidate,null,()=>
            {
                held = File.Open(scene,FileMode.Open,FileAccess.Read,FileShare.None);
                throw new IOException("interrupted level commit");
            }),"保留恢复记录");
            Check(held!=null && File.Exists(scene),"interrupt after switches");
        }
        finally { held?.Dispose(); }
        var journal = edits.RecoveryPath!;
        var bytes = File.ReadAllBytes(journal);
        var body = JsonSerializer.Deserialize<ProjectJournal>(bytes)!;
        Check(body.LevelProfile=="release","typed recovery journal");
        File.WriteAllBytes(journal,StarterProject.Json(body with
            { Steps=[body.Steps[0] with { Path=main },.. body.Steps[1..]] }));
        Reject(()=>ProjectRecovery.Preview(journal),"非法");
        File.WriteAllBytes(journal,StarterProject.Json(body with { LevelProfile="demo" }));
        Reject(()=>ProjectRecovery.Preview(journal).Restore(),"关卡配置无效");
        Check(File.Exists(scene) && File.Exists(author.Full(main)),"forged journal must not move files");
        File.WriteAllBytes(journal,bytes);
        ProjectRecovery.Preview(journal).Restore();
        Check(!File.Exists(scene) && File.ReadAllBytes(path).SequenceEqual(manifest) &&
            author.Snapshot(author.Stamp,true).Revision==candidate.Before,"exact restore after reopening journal");
        edits.Commit(edits.PreviewLevels(draft));
        author.SelectProfile(author.Stamp,"release",f.Workspace);
        Check(author.Profile.Levels[0].Scene==next && author.Profile.Levels[1].Scene==main &&
            author.Profile.StartupScene.Value==main && author.Profile.Levels[0].Aliases.IsEmpty,"committed catalog");
        edits.Commit(edits.Preview(ProjectChangeKind.AddDemo));
        author.SelectProfile(author.Stamp,"demo",f.Workspace);
        var demo = edits.OpenLevels();
        demo.Set(demo.Entry,"demo-title");
        string tutorial = demo.Duplicate(demo.Entry);
        demo.Set(tutorial,"tutorial");
        edits.Commit(edits.PreviewLevels(demo));
        author.SelectProfile(author.Stamp,"demo",f.Workspace);
        string target = Path.Combine(Path.GetDirectoryName(author.Root)!,"demo-"+Guid.NewGuid().ToString("N"));
        var export = author.OpenExport(author.Stamp);
        var plan = export.Preflight(new("demo",target));
        Check(plan.CanBuild && plan.Profile.DataSlot=="demo" && plan.Profile.Levels.Length==2 &&
            !plan.Profile.Levels.Any(l=>l.Id=="harbor"),"no full game in Demo");
        Reject(()=>export.Preflight(new("demo",target,StartupScene:next)),"export_entry_scope");
    }
}
