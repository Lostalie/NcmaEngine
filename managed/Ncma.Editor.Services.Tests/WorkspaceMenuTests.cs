using Ncma.Application;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Platform;
using System.Text.Json;

internal static unsafe partial class WorkspaceStyleTests
{
    private static void MenuBar()
    {
        using var owner=new EditorSessionOwner("菜单测试");
        var view=new EditorPresenter(new EditorWorkspace(owner),null,workspaceStyle:true);
        ulong frame=0;
        uint width=1440;
        void Build()=>view.Build(++frame,width,560);
        void Click(ulong h,ulong l){Input(view,h,l);Build();}
        void Key(uint key){Check(view.Shortcut(key,false,false,false,true),"Menu ignored "+key);Build();}
        Build();
        Check(!view.Shortcut(299,false,false,true,true) && !view.Shortcut(299,false,false,false,false),"Menu captured text or inactive input.");
        Key(299);
        Check(Label(view,Item(view,1,91))=="文件","F10 did not open File.");
        Key(262);Key(262);
        Check(Label(view,Item(view,1,91))=="编辑","Right navigation.");
        Input(view,2,8);
        Check(owner.Document.ObjectCount==0,"A background click escaped the menu.");
        Key(264);
        Check(Item(view,240,23).Value==2,"Disabled history was not skipped.");
        Key(257);
        Check(owner.Document.ObjectCount==1 && !Has(view,1,91),"Enter did not dispatch once.");
        width=520;Build();
        Click(24,15);
        Check(!Has(view,25,3) && Has(view,24,44) && Has(view,24,46),"Compact menu did not group actions.");
        foreach (int index in new[]{1,2,3,4,5,6})
        {
            Click(240,(ulong)(100+index));
            var panel=Item(view,1,91);
            Check(Has(view,240,108) && panel.Rect[0]>=0 && panel.Rect[0]+panel.Rect[2]<=width &&
                panel.Rect[1]+panel.Rect[3]<=560,"Submenu is off screen.");
            view.EscapeInteraction();Build();
            Check(Has(view,240,101),"Esc did not go back.");
        }
        Click(240,101);Key(263);
        Check(Label(view,Item(view,1,91))=="项目","Keyboard lost compact anchor.");
        view.EscapeInteraction();Build();
        Check(!Has(view,1,91) && owner.Document.ObjectCount==1,"Menu dismissal mutated content.");
    }

    private static void MenuOperations(string output)
    {
        using var owner=new EditorSessionOwner("菜单操作");
        var workspace=new EditorWorkspace(owner);
        var view=new EditorPresenter(workspace,null,workspaceStyle:true);
        var settings=new EditorWorkspaceSettingsStore(Path.Combine(output,"menu-layout.json"));
        settings.Save(0,settings.Current with { Left=.25f,ShowAi=false });
        view.AttachLayout(settings);
        ulong frame=0;
        void Build()=>view.Build(++frame,1440,900);
        void Click(ulong h,ulong l){Input(view,h,l);Build();}
        void Menu(int index)=>Click(24,(ulong)(10+index));
        Build();Menu(1);Click(240,23);
        Check(owner.Document.ObjectCount==1,"Create did not change the scene.");
        Menu(1);Click(240,22);
        Check(Item(view,2,11).Minimum==31,"Rename did not focus the inspector.");
        Menu(1);Click(240,25);
        Check(Item(view,2,12).Minimum==31 && owner.Document.ObjectCount==1,"Delete bypassed UUID confirmation.");
        Menu(1);Click(25,6);
        Check(owner.Document.ObjectCount==0,"Undo failed.");
        Menu(1);Click(25,7);
        Check(owner.Document.ObjectCount==1,"Redo failed.");
        Menu(5);Click(240,30);
        Check(!view.ShowSceneGrid && settings.Current.HideSceneGrid,"Grid toggle did not persist.");
        Menu(5);Click(240,12);
        Check(view.ShowSceneGrid,"Layout reset did not restore the grid.");
        Check(settings.Current==EditorWorkspaceSettings.Default && Has(view,1,93),"Default layout was not saved.");
        Menu(3);Click(240,29);
        Check(Has(view,19,1) && Has(view,240,109),"Camera settings unreachable.");
        Click(19,8);view.EscapeInteraction();Build();
        Check(Has(view,25,15) && !Has(view,19,1),"Camera back navigation.");
        view.EscapeInteraction();Build();
        Menu(3);Click(25,15);
        Check(owner.Play is not null,"Start failed.");
        Menu(1);Check(Item(view,240,23).Enabled==0 && Item(view,25,6).Enabled==0,"Editing while in Play.");
        Menu(3);Click(25,16);Menu(3);
        Check(Item(view,25,18).Enabled==1 && Item(view,25,16).Enabled==0,"Pause failed.");
        Click(25,18);Menu(3);Click(25,17);Menu(3);Click(25,21);
        Check(owner.Play is null && owner.Document.ObjectCount==1,"Play exit damaged the scene.");
        Menu(7);Click(240,1);
        Check(view.SceneCloseReady && !view.RequestEditorClose(),"Menu quit bypassed unsaved review.");
        Build();Click(238,3);
        Check(!view.SceneCloseReady && owner.Edit!.State.Dirty,"Cancelled exit lost dirty state.");
    }

    private static void ProjectMenu(string output)
    {
        string root=Path.Combine(output,"项目 with spaces");
        Directory.CreateDirectory(root);
        string file=Path.Combine(root,"example.ncmaproject");
        using var owner=new EditorSessionOwner("项目");
        var workspace=new EditorWorkspace(owner);
        workspace.Save(workspace.Stamp,Path.Combine(root,"start.ncmascene"));
        workspace.CreateObject(workspace.Stamp);
        var original=owner.Document.CaptureBytes();
        File.Copy(typeof(WorkspaceStyleTests).Assembly.Location,Path.Combine(root,"game.dll"));
        var project=new ProjectConfiguration(1,Guid.NewGuid(),"Example","start.ncmascene","game.dll","Direct3D11",[]);
        File.WriteAllBytes(file,JsonSerializer.SerializeToUtf8Bytes(project,new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.CamelCase}));
        var request=EditorProjectLauncher.Prepare("NcmaEngine.exe",null,file);
        Check(!request.UseShellExecute && request.ArgumentList.SequenceEqual(new[]{"--project",file}),"Invalid apphost arguments.");
        bool rejected=false;
        try { EditorProjectLauncher.Prepare("NcmaEngine.exe",root,file); } catch(ArgumentException){rejected=true;}
        Check(rejected,"Reopening a locked project directory.");
        string? chosen=null;int launches=0;
        var view=new EditorPresenter(workspace,null,workspaceStyle:true,filePicker:k=>k==LocalFileKind.OpenAuthoringProject?file:null);
        view.AttachProjectLauncher(p=>{chosen=p;launches++;});
        ulong frame=0;
        void Build()=>view.Build(++frame,1200,720);
        void Click(ulong h,ulong l){Input(view,h,l);Build();}
        Build();Click(24,10);Click(240,10);
        Check(Has(view,1,241),"Missing project details.");
        Click(2,8);
        Check(owner.Document.ObjectCount==1,"Project dialog leaked edits.");
        Click(238,4);Click(24,10);Input(view,240,11);Input(view,240,11);Build();
        Check(launches==1 && chosen==file && original.SequenceEqual(owner.Document.CaptureBytes()) && owner.Edit!.State.Dirty,
            "Opening another project replaced the current scene.");
    }
}
