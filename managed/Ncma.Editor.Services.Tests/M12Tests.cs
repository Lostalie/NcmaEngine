using System.Text.Json;
using System.Text.Json.Nodes;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Scene;
using Ncma.Scene.Rendering;

internal static partial class M12Tests
{
    private static void Check(bool expected, string message)
    {
        if (!expected) throw new Exception("M12: " + message);
    }

    private static void Reject(Action operation, string reason)
    {
        try { operation(); }
        catch (Exception error) when (error is InvalidOperationException or InvalidDataException or ArgumentException or IOException or PluginConflict &&
            error.Message.Contains(reason, StringComparison.OrdinalIgnoreCase)) { return; }
        throw new Exception("Accepted " + reason);
    }

    internal static IEnumerable<(string,Action)> Cases(string output)
    {
        yield return ("F01 explicit entry, reorder, identity, anchors and conflicts", () => Catalog(output));
        yield return ("F01 copy, reorder, isolated Demo and verified recovery after interruption", () => Copies(output));
        yield return ("F01/07 editor commands, draft cancellation, review and reopen", () => WorkspaceStyleTests.LevelMenus(output));
        yield return ("F02/03 activation, duplicate suppression, failure and retry", () => Activation(output));
        yield return ("F03/04 migration, interruption, recovery and isolation", () => Progress(output));
        yield return ("F05/06 settings, mapping, volume and legacy mute", () => Preferences(output));
        yield return ("F06 committed damage identity, voice queue and signed PCM mix", () => Feedback(output));
        yield return ("F07 title handshake, per-level modules, timeline and compacted report", Routes);
    }

    private static void Catalog(string output)
    {
        var path = M11PrefabTests.Create(output);
        var root = Path.GetDirectoryName(path)!;
        const string title = "Scenes/Title.ncmascene";
        const string main = StarterProject.Main;
        string titleFile = Path.Combine(root,title);
        string profile = Path.Combine(root, StarterProject.Release);
        JsonObject Read(string file) => JsonNode.Parse(File.ReadAllBytes(file))!.AsObject();
        void Write(string file, JsonObject node) => File.WriteAllBytes(file, StarterProject.Json(node));
        File.Copy(Path.Combine(root,main), titleFile);
        var doc = Read(path);
        doc["scenes"] = new JsonArray(main,title);
        Write(path,doc);
        using var f = new M10WorkspaceTests.Fixture(path, output);
        var edit = new ProjectChanges(f.Project, f.Workspace, f.Scripts);
        var draft = edit.OpenLevels();
        draft.Set(main, "yard");
        draft.Set(title, "title", entry:true);
        draft.SetCheckpoint(main,"lamp",f.Player);
        var review = edit.PreviewLevels(draft);
        Check(f.Project.Profile.Levels.IsEmpty && review.Files.Length == 1, "preview must not switch");
        edit.Commit(review);
        f.Project.SelectProfile(f.Project.Stamp, "release", f.Workspace);
        var next = edit.OpenLevels();
        Check(next.Entry == title && next.Levels[1].Id == "title" &&
            next.Find(main)!.Checkpoints[0].ObjectId == f.Player, "title is the second scene");
        next.Set(main,"dock");
        next.SetCheckpoint(main,"west",f.Player,"lamp");
        var second = edit.PreviewLevels(next);
        edit.Commit(second);
        var current = f.Project.Profile.Levels[0];
        Check(current.Aliases.Contains("yard") && current.Checkpoints[0].Aliases.Contains("lamp"),"migration aliases");
        var original = File.ReadAllBytes(profile);
        void Refuse(Action<JsonObject> change, string code)
        {
            var copy = Read(profile);
            change(copy);
            Write(profile,copy);
            try { Reject(() => new GameExportWorkspace(path),code); }
            finally { File.WriteAllBytes(profile, original); }
        }
        Refuse(x => x["levels"]![1]!["id"]="dock","duplicate_level_key");
        Refuse(x => x["levels"]![1]!["id"]="yard","duplicate_level_key");
        Refuse(x => x["levels"]![0]!["checkpoints"]![0]!["objectId"]=Guid.NewGuid(),"checkpoint_anchor_missing");
        Refuse(x => x["levels"]![1]!["scene"]="Scenes/No.ncmascene","level_outside_profile");
        Refuse(x => x["levels"]![0]!["scene"]=title,"duplicate_level_scene");
        Refuse(x => x["schemaVersion"]=2,"unknown_field");
        var reordered = Read(profile);
        reordered["scenes"] = new JsonArray(title,main);
        Write(profile,reordered);
        var result = new GameExportWorkspace(path).Profiles.Single(p => p.ProfileId=="release");
        Check(result.Levels[0].Id=="title" && result.Levels[1].Id=="dock" &&
            result.StartupScene.Value == title,"stable keys after reordering");

        string target = Path.Combine(Path.GetDirectoryName(root)!,"review-"+Guid.NewGuid().ToString("N"));
        ExportPlan Inspect() => new GameExportWorkspace(path).Preflight(new("release",target));
        var prior = Inspect();
        var scene = SceneDocumentCodec.Decode(File.ReadAllBytes(titleFile));
        var camera = scene.Objects.Single(o=>o.Components.Any(c=>c.TypeId==CameraData.TypeId));
        var replacement = camera with { Id=Guid.NewGuid(), Name="Camera B" };
        var rest = scene.Objects.Where(o=>o!=camera).ToArray();
        void Cameras(params SceneObjectData[] items) => File.WriteAllBytes(titleFile,
            SceneDocumentCodec.Encode(scene with { Objects=[..rest,..items] }));
        Cameras(replacement);
        var changed = Inspect();
        Check(prior.CanBuild && changed.CanBuild && changed.RecipeHash!=prior.RecipeHash &&
            changed.LevelViews[0].Camera==replacement.Id && changed.LevelViews[1].Camera==camera.Id,
            "selected camera belongs to reviewed level");
        foreach (var cameras in new[]{Array.Empty<SceneObjectData>(),new[]{camera,replacement}})
        {
            Cameras(cameras);
            var blocked = Inspect();
            Check(!blocked.CanBuild && blocked.Diagnostics.Any(d=>d.Contains("title") && d.Contains(title) &&
                d.Contains("export_camera_selection")), "missing or ambiguous camera diagnosed before cook");
        }
        Cameras(camera);
        string generated = Path.Combine(root,"Assets","unverified.ncupak");
        File.WriteAllBytes(generated,[1,2,3]);
        var unknown = Inspect();
        Check(!unknown.CanBuild && unknown.Diagnostics.Any(d=>d.Contains("unverified.ncupak")),
            "arbitrary generated package rejected");
    }
}
