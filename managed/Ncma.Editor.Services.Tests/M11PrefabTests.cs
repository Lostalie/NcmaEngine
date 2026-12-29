using System.Text.Json;
using Ncma.Assets;
using Ncma.Characters;
using Ncma.Editor.Core;
using Ncma.Editor.Services;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Prefabs;
using Ncma.Scene.Rendering;

internal static partial class M11PrefabTests
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception("M11: " + message);
    }
    private static void Reject(Action action, string expected)
    {
        try { action(); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or IOException or JsonException)
        {
            if (!e.Message.Contains(expected, StringComparison.OrdinalIgnoreCase)) throw;
            return;
        }
        throw new Exception("M11 unexpectedly accepted " + expected);
    }

    internal static string Create(string output)
    {
        var parent = Directory.CreateDirectory(Path.Combine(output, Guid.NewGuid().ToString("N")));
        return ProjectCreation.Preview(parent.FullName, "灯塔 M11").Commit();
    }

    internal sealed class Fixture : IDisposable
    {
        internal readonly AuthoringSession Project;
        internal readonly EditorSessionOwner Owner;
        internal readonly EditorWorkspace Workspace;
        internal readonly EditorPrefabLibrary Library;
        internal EditorViewStamp Stamp => Workspace.Stamp;
        internal EditSession Edit => Owner.Edit!;
        internal SceneDocument Document => Owner.Document;
        internal Guid Find(string name) => Document.CaptureSnapshot().Objects.Single(o => o.Name == name).Id;
        internal Guid Paint(string name) => MaterialCodec.Decode(File.ReadAllBytes(Project.Full("Assets/" + name + ".ncmaterial"))).AssetId;
        internal Guid Mesh(Guid id) => Document.GetComponent<StaticMeshData>(id).MeshId;
        internal Guid Material(Guid id) => Document.GetComponent<MaterialOverrideData>(id).MaterialId;
        internal Guid Model(string name)
        {
            var assets = Owner.Assets!;
            var record = assets.Snapshot.Catalog.List(0,128).Single(x => x.SourcePath == "assets/" + name + ".fbx");
            return assets.Imports.Generations.CopyManifest(record).Meshes.Single().Mesh;
        }
        internal Fixture(string file, Action<string>? fault = null)
        {
            Project = new(file);
            Owner = new(Project.Name, components: CompositionRegistry.Build(global::Ncma.Characters.Generated.ComponentModule.Module),
                validateComposition: CharacterComponents.RequireComposition);
            Workspace = new(Owner);
            Workspace.Open(Stamp, Project.ScenePath, true);
            Edit.Resynchronize();
            Owner.ConfigureAssets(Project.Root, Project.ProjectId, 1, fault: fault);
            Owner.Assets!.GenerationPreparation.GetAwaiter().GetResult();
            Owner.PrepareRenderAssets(Project.Root, Project.ProjectId);
            Library = new(Project, Workspace);
        }
        internal Guid Save(params Guid[] ids)
        {
            var before = Document.CaptureBytes();
            var review = Library.ReviewSave(Stamp, ids, "路灯", PrefabPoint.From(Document.GetComponent<TransformData>(ids[0]).Position));
            Check(review.CreatesTemplate && review.Affected.Select(o => o.Id).SequenceEqual(ids) &&
                review.TemplateName == "路灯" && !File.Exists(Template(review.PrefabId)) &&
                before.SequenceEqual(Document.CaptureBytes()), "incorrect or destructive preview");
            Commit(review);
            Check(before.SequenceEqual(Document.CaptureBytes()) && File.Exists(Template(review.PrefabId)), "source object changed");
            return review.PrefabId;
        }
        internal string Template(Guid id) => Project.Full($"Assets/{id:N}.ncprefab");
        internal string Sidecar => Directory.GetFiles(Project.Full("Assets"), "*.ncinstances").Single();
        internal void Commit(PrefabEditReview review)
        {
            var before = Edit.State;
            var result = Library.Commit(review, review.Delete);
            Check(result.Changed && !Edit.State.Dirty && Edit.State.UndoCount == Math.Min(EditSession.MaxHistoryEntries, before.UndoCount + 1),
                "expected one saved history entry");
            Check(Document.CaptureBytes().SequenceEqual(SceneDocumentCodec.Encode(SceneDocumentCodec.Decode(SceneDocumentFiles.ReadBytes(Project.ScenePath)))), "disk differs from edit");
        }
        internal Guid Place(Guid id, float x, float y = .6f, float z = .5f)
        {
            var plan = Library.ReviewPlace(Stamp, id, new(x, y, z));
            Check(plan.Placement == new PrefabPoint(x,y,z), "placement not disclosed");
            Commit(plan);
            var selected = Edit.State.Selection!.Value;
            Check(plan.Selection == selected && Document.GetComponent<TransformData>(selected).Position.X == x, "placement and selection");
            return selected;
        }
        public void Dispose() { Owner.Dispose(); Project.Dispose(); }
    }

    internal static (Guid Template, Guid A, Guid B) Lamps(Fixture f)
    {
        // Make the prototype tall enough to read as a street lamp from the game camera.
        // The original West rail and every other starter object stay untouched.
        Guid source = Guid.NewGuid();
        var west = f.Document.CaptureSnapshot().Objects.Single(o => o.Name == "West");
        var make = new List<object> { new { op = "create", objectId = source, name = "路灯" } };
        foreach (var c in west.Components)
        {
            var data = c.TypeId == "ncma.transform" ? JsonSerializer.SerializeToElement(new
            {
                position = new { x = 0, y = .95f, z = -.95f }, rotation = new { x = 0, y = 0, z = 0, w = 1 },
                scale = new { x = 1.04f, y = 1.9f, z = 1.04f }
            }) : c.Data;
            make.Add(new { op = "set_component", objectId = source, typeId = c.TypeId, version = c.Version, data });
        }
        f.Workspace.Transaction(f.Stamp, "制作路灯样件", [.. make], source);
        f.Workspace.Save(f.Stamp,null);
        var template = f.Save(source);
        f.Workspace.Delete(f.Stamp,source,source);
        f.Workspace.Save(f.Stamp,null);
        var a = f.Place(template, -2.7f, .95f, -.95f);
        var b = f.Place(template, 2.7f, .95f, -.95f);
        var members = f.Library.Members();
        Check(source != a && source != b && a != b && members.Length == 2 &&
            members.Select(m => m.Membership.InstanceId).Distinct().Count() == 2 &&
            members.Select(m => m.Membership.TemplateObjectId).Distinct().Count() == 1 &&
            members.Select(m => m.Membership.OverrideSetId).Distinct().Count() == 2, "membership UUIDs");
        f.Commit(f.Library.ReviewMaterial(f.Stamp, b, f.Paint("Mint")));
        Check(f.Material(a) == f.Paint("Amber") && f.Material(b) == f.Paint("Mint"), "material override leaked");
        return (template, a, b);
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        Console.WriteLine("M11 evidence " + output);
        yield return ("B01 save, place twice, tint one, swap both models, undo and reopen", () => RoundTrip(output));
        yield return ("B02 three-way conflict decisions, apply, inherited and stale template", () => Conflicts(output));
        yield return ("B03 flat membership, isolated member deletion and unpack", () => Members(output));
        yield return ("B04 scope, stale reviews, external edits, missing assets and history", () => Scope(output));
        yield return ("B05 compensate failed publication after the scene rename", () => Compensate(output));
        yield return ("B06 recover uncommitted and committed journals after process exit", () => Recover(output));
        yield return ("B09 stale saved scene, corrupted author files and export dependencies", () => AuthorFileScope(output));
        yield return ("B10 asset pages, direct references, replacement and stale preview", () => Shelf(output));
    }

    private static void RoundTrip(string output)
    {
        string file = Create(output);
        Guid a, b, id;
        using (var f = new Fixture(file))
        {
            (id, a, b) = Lamps(f);
            var scene = File.ReadAllBytes(f.Project.ScenePath);
            var state = File.ReadAllBytes(f.Sidecar);
            var original = File.ReadAllBytes(f.Template(id));
            Guid old = f.Mesh(a), next = f.Model("lantern");
            var plan = f.Library.ReviewTemplateModel(f.Stamp, b, next);
            Check(old != next && plan.Conflicts.IsEmpty && plan.Affected.Select(o => o.Id).ToHashSet().SetEquals([a,b]) &&
                plan.Affected.All(o => o.BeforeMesh == old && o.Mesh == next && o.BeforeMaterial == o.Material), "sync coverage");
            f.Commit(plan);
            Check(f.Mesh(a) == next && f.Mesh(b) == next && f.Material(a) == f.Paint("Amber") &&
                f.Material(b) == f.Paint("Mint") && f.Library.Members().All(m => m.Membership.BaseVersion == 2), "sync result");
            f.Workspace.History(f.Stamp, false);
            Check(f.Mesh(a) == old && f.Mesh(b) == old && f.Material(b) == f.Paint("Mint") &&
                original.SequenceEqual(File.ReadAllBytes(f.Template(id))) && scene.SequenceEqual(File.ReadAllBytes(f.Project.ScenePath)) &&
                state.SequenceEqual(File.ReadAllBytes(f.Sidecar)) && !f.Edit.State.Dirty, "undo not byte exact");
            f.Workspace.History(f.Stamp, true);
            Check(f.Mesh(a) == next && f.Mesh(b) == next && !f.Edit.State.Dirty, "redo");
            f.Workspace.History(f.Stamp, false);
        }
        using (var f = new Fixture(file))
        {
            Check(f.Mesh(a) == f.Model("block") && f.Mesh(b) == f.Model("block") && f.Material(b) == f.Paint("Mint"), "reopen after undo");
            f.Commit(f.Library.ReviewTemplateModel(f.Stamp, a, f.Model("lantern")));
        }
        using (var f = new Fixture(file))
        {
            Check(f.Library.List().Single() == new PrefabRow(id,"路灯",2,1,2) && f.Mesh(a) == f.Model("lantern") &&
                f.Mesh(b) == f.Mesh(a) && f.Material(b) == f.Paint("Mint"), "reopen after sync");
            f.Commit(f.Library.ReviewMaterial(f.Stamp,b,null));
            Check(f.Material(a) == f.Material(b) && !f.Library.Members().Any(m => m.Overridden), "revert");
        }
    }
}
