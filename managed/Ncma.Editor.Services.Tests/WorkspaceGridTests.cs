using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Platform;
using Ncma.Scene;

internal static unsafe partial class WorkspaceStyleTests
{
    // Without a project the smoke host uses a reference preview with no scene target.
    private static void SceneGridHost(string repository, string plugins, string output)
    {
        string root=Path.Combine(output,"grid-project");
        Directory.CreateDirectory(root);
        foreach (string suffix in new[] { ".dll", ".deps.json" })
            File.Copy(Path.Combine(repository,"out/managed/Ncma.Gameplay.Sample"+suffix),Path.Combine(root,"gameplay"+suffix));
        var document=new SceneDocument("Grid");
        document.CreateObject("GameObject");
        SceneDocumentFiles.Save(document,Path.Combine(root,"start.ncmascene"));
        string path=Path.Combine(root,"project.ncmaproject");
        File.WriteAllBytes(path,JsonSerializer.SerializeToUtf8Bytes(
            new ProjectConfiguration(1,Guid.NewGuid(),"Grid","start.ncmascene","gameplay.dll","Direct3D11",[]),
            new JsonSerializerOptions { PropertyNamingPolicy=JsonNamingPolicy.CamelCase }));
        using var host=new CandidatePresentation(plugins,ProjectContext.Load(path),true,false,false);
        host.Start();
        var view=host.VerificationPresenter;
        var window=(PlatformWindow)typeof(CandidatePresentation).GetField("_window",
            System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(host)!;
        Check(host.PumpPlatform(),"Grid test window did not start.");
        var state=window.State;
        state.Focused=1;state.Overflow=state.InputReset=0;
        ulong frame=0;
        void Step(params InputEvent[] events)
        {
            for(int i=0;i<events.Length;i++) events[i].Sequence=++state.Sequence;
            host.SetWindowInputForVerification(state,events);
            var f=new FrameContext(++frame,1d/60);
            host.ApplyEditorIntents(f);host.PumpAgent(f);host.BeginPresentation(f);
            host.SubmitInput(f);host.AdvancePlay(f);host.Present(f);
        }
        (byte[] Raw, byte[] Visible) Capture()
        {
            byte[] raw=[], visible=[];
            host.CaptureNextViewportForVerification((p,_,_)=>raw=p);
            host.CaptureNextCompositeViewportForVerification((p,_,_)=>visible=p);
            Step();
            Check(raw.Length>0 && visible.Length>0,"Expected a live scene viewport.");
            return (raw,visible);
        }
        Step();Step();
        var shown=Capture();
        Step(new InputEvent {Kind=1,Key=71,Action=1});
        var hidden=Capture();
        Check(!view.ShowSceneGrid && shown.Raw.AsSpan().SequenceEqual(hidden.Raw) &&
              !shown.Visible.AsSpan().SequenceEqual(hidden.Visible),"G must only change the GUI composite.");
        Step(new InputEvent {Kind=1,Key=71,Action=1});
        Check(view.ShowSceneGrid && shown.Visible.AsSpan().SequenceEqual(Capture().Visible),"G did not restore the same grid.");
        var v=view.Viewport;double x=v.X+v.Width/2,y=v.Y+v.Height/2;
        Step(new InputEvent{Kind=2,Key=1,Action=1,X=x,Y=y},new InputEvent{Kind=3,X=x+24,Y=y+7},
            new InputEvent{Kind=2,Key=1,Action=0,X=x+24,Y=y+7});
        Check(!shown.Visible.AsSpan().SequenceEqual(Capture().Visible),"Grid did not follow the rotated camera.");
        Step(new InputEvent {Kind=1,Key=268,Action=1});
        Check(shown.Visible.AsSpan().SequenceEqual(Capture().Visible),"Grid did not follow the reset camera.");
    }

    private static void SceneGridControls(string output)
    {
        string path = Path.Combine(output, "scene-grid-layout.json");
        File.WriteAllText(path, """{"version":1,"left":0.21,"right":0.23,"bottom":0.28,"assets":0.62,"ai":0.19,"showAi":false}""");
        using var owner = new EditorSessionOwner("网格");
        var workspace = new EditorWorkspace(owner);
        var view = new EditorPresenter(workspace, null, workspaceStyle:true);
        var layout = new EditorWorkspaceSettingsStore(path);
        view.AttachLayout(layout);
        ulong frame=0;
        void Build() { view.Build(++frame,1280,720); view.AttachViewport(new(7,9)); }
        Build();
        var stamp=workspace.Stamp;
        var before=owner.Edit!.State;
        Check(view.ShowSceneGrid && Label(view,Item(view,15,6))=="网格" && Item(view,15,1).Value==1,"Missing default grid for old layouts.");
        Input(view,15,6); Build();
        var reopened=new EditorWorkspaceSettingsStore(path);
        Check(!view.ShowSceneGrid && Item(view,15,1).Value==0 && reopened.Current.HideSceneGrid &&
              reopened.Current.Left==.21f && !reopened.Current.ShowAi,"Toggle did not persist independently.");
        view.AttachLayout(reopened);
        view.Shortcut(71,false,false,true,true);
        view.Shortcut(71,false,false,false,false);
        view.Shortcut(71,true,false,false,true);
        view.Shortcut(71,false,true,false,true);
        Check(!view.ShowSceneGrid && reopened.Revision==0,"Text entry, modifiers or focus bypassed input guards.");
        Check(view.Shortcut(71,false,false,false,true) && view.ShowSceneGrid && !new EditorWorkspaceSettingsStore(path).Current.HideSceneGrid,
              "G failed to restore the grid.");
        Check(workspace.Stamp==stamp && owner.Document.ObjectCount==0 && owner.Edit.State==before,"Grid changes touched the document.");
        Build();
        view.Shortcut(290,false,false,false,true);Build();
        view.Shortcut(71,false,false,false,true);
        Check(view.ShowSceneGrid,"A modal dialog let G reach the scene.");
        view.EscapeInteraction();
        string broken = Path.Combine(output,"broken-grid-layout.json");
        File.WriteAllText(broken,"{}");
        view.AttachLayout(new(broken));Build();Input(view,15,6);
        Check(!view.ShowSceneGrid && File.ReadAllText(broken)=="{}","Invalid local layout was overwritten.");
    }
}
