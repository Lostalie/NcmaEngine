using System.Text.Json;
using Ncma.Editor.Core;
using Ncma.Runtime;
using Ncma.Scene.Prefabs;
using Ncma.Scene.Rendering;

internal static partial class M11PrefabTests
{
    private static void Conflicts(string output)
    {
        using var f = new Fixture(Create(output));
        var (template, a, b) = Lamps(f);
        var mint = f.Paint("Mint");
        var slate = f.Paint("Slate");
        var amber = f.Paint("Amber");
        var plan = f.Library.ReviewTemplateMaterial(f.Stamp, a, slate);
        Check(plan.TemplateChange is { } change && change.BeforeMaterial == amber && change.Material == slate,
            "missing template default in review");
        var conflict = plan.Conflicts.Single();
        Check(conflict.ObjectId == b && conflict.Original == amber && conflict.Local == mint &&
            conflict.Template == slate && conflict.Key.FieldPath == "/materialId", "incorrect conflict values");
        Reject(() => f.Library.Commit(plan), "prefab_conflict_unresolved");
        var keep = f.Library.Resolve(plan, conflict.Key, PrefabResolution.KeepLocal);
        var replace = f.Library.Resolve(plan, conflict.Key, PrefabResolution.UseTemplate);
        f.Commit(keep);
        Check(f.Material(a) == slate && f.Material(b) == mint, "local resolution");
        Reject(() => f.Library.Commit(replace), "prefab_requires_current_idle_edit");
        f.Workspace.History(f.Stamp, false);
        plan = f.Library.ReviewTemplateMaterial(f.Stamp, a, slate);
        f.Commit(f.Library.Resolve(plan, plan.Conflicts.Single().Key, PrefabResolution.UseTemplate));
        Check(f.Material(a) == slate && f.Material(b) == slate && f.Library.Members().All(m => !m.Overridden), "template resolution");
        f.Commit(f.Library.ReviewMaterial(f.Stamp, b, mint));
        f.Commit(f.Library.ReviewApplyMaterial(f.Stamp, b));
        Check(f.Material(a) == mint && f.Material(b) == mint && !f.Library.Members().Any(m => m.Overridden), "apply to template");
        var policy = RenderPrefabPolicy.Create(f.Document.Components);
        var source = PrefabDocumentCodec.Decode(File.ReadAllBytes(f.Template(template)),policy);
        var update = PrefabSynchronization.Update(source, policy,
            new PrefabFieldOverride(source.Objects.Single().Id, MaterialOverrideData.TypeId, "/materialId", amber));
        File.WriteAllBytes(f.Template(template), PrefabDocumentCodec.Encode(update with { BaseVersion = source.BaseVersion }, policy));
        Reject(() => f.Library.ReviewSync(f.Stamp, template), "prefab_same_version_changed");
        File.WriteAllBytes(f.Template(template), PrefabDocumentCodec.Encode(update, policy));
        Reject(() => f.Library.ReviewTemplateModel(f.Stamp, a, f.Model("lantern")), "prefab_sync_first");
        f.Commit(f.Library.ReviewSync(f.Stamp, template));
        Check(f.Material(a) == amber && f.Material(b) == amber, "external template sync");
        f.Workspace.History(f.Stamp, false);
        Check(f.Material(a) == mint && f.Material(b) == mint && f.Library.List().Single().Version == update.BaseVersion,
            "undo overwrote a prior external update");
    }

    private static void Members(string output)
    {
        using var f = new Fixture(Create(output));
        Guid template = f.Save(f.Find("West"), f.Find("West light"));
        Guid first = f.Place(template,-1);
        Guid other = f.Library.Members().Single(m => m.Id != first).Id;
        Check(f.Document.GetComponent<TransformData>(other).Position.Y > .6f, "relative placement lost");
        Reject(() => f.Save(first), "prefab_nested_unsupported");
        var beforeMove = f.Document.GetComponent<TransformData>(other).Position;
        var move = f.Library.ReviewMove(f.Stamp, other, new(2,.6f,.5f));
        Check(move.PreviousPlacement == new PrefabPoint(-1,.6f,.5f) && move.Affected.Length == 2,
            "move confirmation");
        f.Commit(move);
        Check(f.Document.GetComponent<TransformData>(first).Position.X == 2 &&
            f.Document.GetComponent<TransformData>(other).Position == beforeMove + new System.Numerics.Vector3(3,0,0),
            "member offset lost on move");
        f.Workspace.History(f.Stamp,false);
        Check(f.Document.GetComponent<TransformData>(other).Position == beforeMove, "move undo");
        var review = f.Library.ReviewDeleteMember(f.Stamp,other);
        Check(review.Affected is [var removal] && removal.Id == other && removal.Material == null,
            "delete confirmation included unrelated members");
        var tint = f.Library.ReviewMaterial(f.Stamp,first,f.Paint("Mint"));
        Check(tint.Affected is [var changed] && changed.Id == first && changed.BeforeMaterial == f.Paint("Amber") &&
            changed.Material == f.Paint("Mint"), "tint preview included an unchanged object");
        Reject(() => f.Library.Commit(review,first), "delete_confirmation_required");
        f.Commit(review);
        Check(f.Document.ContainsObject(first) && !f.Document.ContainsObject(other) &&
            f.Library.Members().Single().Id == first, "deleted another object");
        f.Commit(f.Library.ReviewTemplateModel(f.Stamp,first,f.Model("lantern")));
        Check(!f.Document.ContainsObject(other), "sync recreated deleted object");
        f.Workspace.History(f.Stamp,false);
        f.Workspace.History(f.Stamp,false);
        Check(f.Document.ContainsObject(other) && f.Library.Members().Length == 2, "delete undo lost member");
        byte[] before = f.Document.CaptureBytes();
        f.Commit(f.Library.ReviewUnpack(f.Stamp, first));
        Check(!f.Library.IsMember(f.Project.ScenePath,other) && f.Library.Members().Length == 0 && File.Exists(f.Template(template)) &&
            before.SequenceEqual(f.Document.CaptureBytes()), "unpack damaged scene");
        f.Workspace.Transaction(f.Stamp,"Rename", [new { op = "rename", objectId = other, name = "Detached" }]);
        Check(f.Document.GetObjectName(other) == "Detached", "ordinary editing denied");
        f.Workspace.History(f.Stamp,false);
        f.Workspace.History(f.Stamp,false);
        Check(f.Library.IsMember(f.Project.ScenePath,first) && f.Library.Members().Length == 2, "unpack undo");
    }

    private static void AuthorFileScope(string output)
    {
        using var f = new Fixture(Create(output));
        var (template, a, b) = Lamps(f);
        string file = f.Template(template);
        string sidecar = f.Sidecar;
        var saved = File.ReadAllBytes(f.Project.ScenePath);
        var state = File.ReadAllText(sidecar);
        var original = File.ReadAllBytes(file);
        string target = Path.Combine(output,"review-" + Guid.NewGuid().ToString("N"));
        void Expect(string? code)
        {
            var request = f.Project.OpenExport(f.Project.Stamp);
            var plan = request.Preflight(new("release",target));
            Check(!Directory.Exists(target) && (code == null ? plan.CanBuild &&
                request.SelectedAssets.All(a => !a.File.EndsWith(".ncprefab") && !a.File.EndsWith(".ncinstances")) :
                !plan.CanBuild && plan.Diagnostics.Any(d => d.Contains(code))),
                "unexpected scan result " + code + " " + string.Join(" ",plan.Diagnostics));
        }

        Expect(null);
        try
        {
            File.WriteAllBytes(file,"{}"u8.ToArray());
            Expect("invalid_content");
            File.WriteAllBytes(file,original);
            var altered = state.Replace(f.Material(b).ToString(),f.Paint("Slate").ToString(),StringComparison.OrdinalIgnoreCase);
            Check(altered != state,"override not changed for test");
            File.WriteAllText(sidecar,altered);
            Expect("prefab_member_diverged");
            Reject(() => f.Workspace.Save(f.Stamp,null), "prefab_instances_changed");
            File.WriteAllText(sidecar,state);
            Check(f.Library.IsMember(f.Project.ScenePath,a),"membership index");
            f.Workspace.Select(f.Stamp,a);
            var ordinary = f.Workspace.CreateObject(f.Stamp);
            Check(!f.Library.IsMember(f.Project.ScenePath,ordinary) && f.Edit.State.Dirty,
                "unlinked edit was blocked by the previous selection");
            var external = f.Document.CaptureBytes();
            File.WriteAllBytes(f.Project.ScenePath,external);
            Reject(() => f.Workspace.Save(f.Stamp,null), "prefab_scene_stale");
            Check(external.SequenceEqual(File.ReadAllBytes(f.Project.ScenePath)) && f.Edit.State.Dirty,
                "save clobbered the newer version or cleared dirty state");
        }
        finally
        {
            File.WriteAllBytes(file,original);
            File.WriteAllBytes(f.Project.ScenePath,saved);
            File.WriteAllText(sidecar,state);
        }
        f.Workspace.History(f.Stamp,false);
        Expect(null);
    }

    private static void Scope(string output)
    {
        using var f = new Fixture(Create(output));
        var (template, a, b) = Lamps(f);
        var state = File.ReadAllBytes(f.Sidecar);
        var source = File.ReadAllBytes(f.Template(template));
        var scene = f.Document.CaptureBytes();
        var stamp = f.Stamp;
        Check(!f.Edit.Describe().Any(d => d.Name == EditSession.SavedProjectPermission), "local command is remotely discoverable");
        Reject(() => f.Workspace.Delete(stamp,a,a), "requires_project_transaction");
        var item = f.Document.GetComponent<MaterialOverrideData>(b);
        var set = new { op = "set_component", objectId = b, typeId = MaterialOverrideData.TypeId,
            version = 1, data = f.Document.Components.Encode(item with { MaterialId = f.Paint("Slate") }) };
        Reject(() => f.Workspace.Transaction(stamp,"Change material",[set]), "requires_project_transaction");
        Reject(() => f.Workspace.Save(stamp,f.Project.Full("Scenes/Other.ncmascene")), "requires_unpack");
        var undo = f.Edit.Invoke(new(EditSession.ContractVersion, Guid.NewGuid(), f.Edit.SessionId, stamp.Revision,
            "ncma.history.undo", JsonSerializer.SerializeToElement(new { })),
            new(["ncma.history.undo", "ncma.scene.transaction"]));
        Check(undo.Status == "denied", "remote history granted");
        f.Edit.SetFrozen(true);
        Reject(() => f.Library.ReviewPlace(f.Stamp,template,new(0,0,0)), "prefab_requires_current_idle_edit");
        f.Edit.SetFrozen(false);
        var review = f.Library.ReviewMaterial(f.Stamp,b,null);
        f.Owner.RefreshAssets(force:true);
        Reject(() => f.Library.Commit(review), "prefab_review_stale");
        Reject(() => f.Library.ReviewMaterial(f.Stamp,b,Guid.NewGuid()), "missing");
        File.WriteAllBytes(f.Template(template), [..source, 32]);
        Reject(() => f.Workspace.History(f.Stamp,false), "asset_file_conflict");
        Check(File.ReadAllBytes(f.Template(template)).Length == source.Length + 1, "external template overwritten");
        File.WriteAllBytes(f.Template(template), source);
        File.WriteAllBytes(f.Sidecar, [.. state, 32]);
        Reject(() => f.Workspace.History(f.Stamp,false), "asset_file_conflict");
        Reject(() => f.Library.Members(), "prefab_instances_changed");
        File.WriteAllBytes(f.Sidecar, state);
        File.WriteAllBytes(f.Project.ScenePath, [.. scene, 32]);
        Reject(() => f.Workspace.History(f.Stamp,false), "asset_file_conflict");
        File.WriteAllBytes(f.Project.ScenePath, scene);
        Check(f.Stamp == stamp && scene.SequenceEqual(f.Document.CaptureBytes()), "refusal mutated scene");
        f.Workspace.History(f.Stamp,false);
        Check(f.Material(a) == f.Material(b), "retry after repair");
    }
}
