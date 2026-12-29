using Ncma.Animation;
using Ncma.Editor.Services;
using Ncma.Ui;

internal static partial class M10WorkspaceTests
{
    private static void Drafts(string output)
    {
        using var first = new Fixture(Create(output),output);
        using var second = new Fixture(Create(output),output);
        ApplyChange(first,ProjectChangeKind.AddDemo);
        ApplyChange(second,ProjectChangeKind.AddDemo);
        using var ui = new EditorUiWorkspace(first.Workspace,first.Project.Root);
        using var graph = new EditorAnimationGraphWorkspace(second.Workspace,second.Project.Root,second.Project.ProjectId);
        first.Owner.ConfigureAssets(first.Project.Root,first.Project.ProjectId,1,uiScope:ui.Scope);
        second.Owner.ConfigureAssets(second.Project.Root,second.Project.ProjectId,1,graphScope:graph.Scope);
        const string uiFile = "assets/Hud.ncmaui", graphPath = "assets/Move.ncmaanim";
        var create = ui.ReviewFile(first.Workspace.Stamp,uiFile,true);
        ui.ConfirmFile(create.Review,create.Document,true);
        var a = AnimationGraphNode.Create(Guid.NewGuid(),"Idle",AnimationNodeKind.Clip) with
            { ClipId=Guid.NewGuid(), Loop=true, Speed=1, X=16, Y=16 };
        var b = AnimationGraphNode.Create(Guid.NewGuid(),"Output",AnimationNodeKind.Output) with { X=300,Y=16 };
        var model = new AnimationGraphDefinition(AnimationGraphCodec.CurrentVersion,Guid.NewGuid(),"Demo",Guid.NewGuid(),
            Guid.Empty,[],[a,b],[new(Guid.NewGuid(),a.Id,"pose",b.Id,"pose")],[],[]);
        graph.New(graphPath,model);
        graph.ApproveFileWrite(graph.Stamp,graphPath,model.AssetId,true);
        var beforeGraph = graph.Stamp;
        var beforeUi = ui.Stamp;
        var path = first.Project.Full("Assets/Hud.ncmaui");
        byte[] hud = File.ReadAllBytes(path);
        var definition = ui.Capture()!;
        var element = definition.Elements.Single(item => item.Id == definition.Root);
        ui.Begin(ui.Stamp);
        ui.Update([new(UiEditKind.Replace,element.Id,element with { Name="Draft UI" })]);
        graph.Begin(graph.Stamp);
        graph.ApplyDraft(AnimationGraphEdits.Operations(new { op="graph.rename", name="Draft graph" }));
        foreach (var window in new[] {first,second})
        {
            Reject(() => window.Project.SelectProfile(window.Project.Stamp,"demo",window.Workspace,true), "discarded auxiliary draft");
            Reject(() => window.Scripts.ReviewInputs(), "compile during draft");
            Reject(() => window.Project.OpenExport(window.Project.Stamp).Preflight(new("release",Path.Combine(output,"Draft"))),
                "export during draft");
        }
        Check(ui.HasDraft && graph.HasDraft && graph.Capture()!.Name == "Draft graph" &&
            ui.Capture()!.Elements.Any(e=>e.Name=="Draft UI") && File.ReadAllBytes(path).SequenceEqual(hud) &&
            !File.Exists(second.Project.Full("Assets/Move.ncmaanim")),"auxiliary draft changed or crossed windows");
        ui.Cancel();
        first.Project.SelectProfile(first.Project.Stamp,"demo",first.Workspace);
        ui.Synchronize();
        Reject(() => ui.Begin(beforeUi),"previous UI review");
        Check(graph.HasDraft && second.Project.Profile.ProfileId=="release", "independent graph lost");
        graph.Cancel();
        second.Project.SelectProfile(second.Project.Stamp,"demo",second.Workspace);
        graph.Synchronize();
        Reject(() => graph.Begin(beforeGraph),"previous graph write grant");
        Check(graph.Path == null && graph.Capture() == null && !graph.Writable,"graph grants survived selection");
        graph.New(graphPath,model);
        Check(graph.Capture()!.AssetId == model.AssetId && !graph.Writable, "graph workspace cannot reopen safely");
    }
}
