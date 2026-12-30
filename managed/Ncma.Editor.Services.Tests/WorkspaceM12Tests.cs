using Ncma.Application;
using Ncma.Characters;
using Ncma.Runtime;
using Ncma.Scene.Rendering;
using Ncma.Editor.App;
using Ncma.Editor.Services;

internal static unsafe partial class WorkspaceStyleTests
{
    internal static void LevelMenus(string output)
    {
        string path = M11PrefabTests.Create(output);
        using var project = new AuthoringSession(path);
        using var owner = new EditorSessionOwner(project.Name,
            components:CompositionRegistry.Build(global::Ncma.Characters.Generated.ComponentModule.Module),
            validateComposition:CharacterComponents.RequireComposition);
        var workspace = new EditorWorkspace(owner);
        workspace.Open(workspace.Stamp,project.ScenePath,true);
        owner.Edit!.Resynchronize();
        owner.PrepareRenderAssets(project.Root,project.ProjectId);
        var view = new EditorPresenter(workspace,null,project.Root,workspaceStyle:true,projectName:project.Name);
        view.AttachAuthoring(project,_=>{},output);
        ulong frame = 0;
        void Draw() => view.Build(++frame,1440,900);
        string State() => string.Join(" | ",view.Items.ToArray().Where(i=>i.WidgetHigh is 246 or 238 or 240 or 1)
            .Select(i=>$"{i.WidgetHigh}/{i.WidgetLow} {Label(view,i)}").TakeLast(24));
        void Use(ulong low,string text="",ulong high=246)
        {
            Check(Has(view,high,low) && Item(view,high,low).Enabled!=0,$"level command {high}/{low} " + State());
            Input(view,high,low,text);
            Draw();
        }
        try
        {
            var saved = File.ReadAllBytes(path);
            Draw();
            Use(10,high:24);
            Use(15,high:240);
            Use(170); // edit levels
            Use(187); // duplicate
            Use(186); // discard the entire draft
            Check(File.ReadAllBytes(path).SequenceEqual(saved) && project.Profile.Levels.IsEmpty &&
                !Directory.EnumerateFiles(project.Full("Scenes"),"Level-*.ncmascene").Any(),"draft created files");
            Use(170);
            Use(173,"title");
            Use(175);
            Use(187);
            Use(173,"dock");
            Use(174);
            Use(188); // title remains the entry even though second
            Use(180,"west");
            Use(183);
            Use(185);
            Use(163);
            Check(!Has(view,246,2) && File.ReadAllBytes(path).SequenceEqual(saved),"comparison committed draft");
            Use(162);
            Use(3);
            Use(185);
            Use(2);
            Check(Has(view,246,170) && owner.Play==null && !owner.Edit!.State.Dirty,
                "return to profiles " + State());
            using var again = new AuthoringSession(path);
            var levels = again.Profile.Levels;
            Check(levels.Length==2 && levels[1].Id=="title" && levels[1].Scene==again.Profile.StartupScene.Value &&
                levels[0].Id=="dock" && levels[0].Checkpoints.Single().Id=="west" &&
                File.Exists(again.Full(levels[0].Scene)),"editor level review not restored");
        }
        finally { view.DrainGameExport(); view.DrainBehaviours(); }
    }
}
