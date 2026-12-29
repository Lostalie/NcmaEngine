using System.Diagnostics;
using Ncma.Application;
using Ncma.Characters;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Platform;
using Ncma.Runtime;
using Ncma.Scene.Rendering;

internal static unsafe partial class WorkspaceStyleTests
{
    // Use the presenter's emitted widget IDs/stamps and actual command router.
    // This complements (and does not replace) the desktop walkthrough.
    internal static void AuthoringMenus(string output, string? sdk = null)
    {
        string parent = Directory.CreateDirectory(Path.Combine(output,"菜单 路径")).FullName;
        string? created = null;
        using var empty = new EditorSessionOwner("Untitled");
        var view = new EditorPresenter(new EditorWorkspace(empty),null,workspaceStyle:true,
            filePicker:kind=>kind==LocalFileKind.NewProjectName ? Path.Combine(parent,"工作台 1.ncmaproject") : null);
        view.AttachProjectLauncher(path=>created=path);
        ulong frame = 0;
        void Build()
        {
            view.Build(++frame,1440,900);
            view.UpdateAuthoringTitle();
        }
        string Describe() => string.Join(" | ",view.Items.ToArray().Where(i=>i.WidgetHigh is 3 or 238 or 239 or 240 or 244 or 246 or 88)
            .Select(i=>$"{i.WidgetHigh}/{i.WidgetLow} {Label(view,i)}").TakeLast(28));
        void Click(ulong high,ulong low,string text="")
        {
            Check(Has(view,high,low) && Item(view,high,low).Enabled != 0,$"unavailable {high}/{low} " + Describe());
            Input(view,high,low,text);
            Build();
        }
        void WaitFor(ulong low)
        {
            var clock = Stopwatch.StartNew();
            while (!Has(view,244,low) && !Has(view,244,18) && clock.Elapsed.TotalSeconds < 90)
            {
                Thread.Sleep(40);
                Build();
            }
            Check(Has(view,244,low),"script step " + low + " " + Describe());
        }
        void Project(ulong command) { Click(24,10); Click(240,command); }
        Build();
        Project(13);
        Click(239,3);
        Click(239,4);
        Check(!Directory.EnumerateFileSystemEntries(parent).Any() && Has(view,239,8),"new project preview created files");
        Click(238,4);
        Check(!Directory.EnumerateFileSystemEntries(parent).Any() && created == null,"new project cancelled");
        Project(13);
        Click(239,4);
        Click(239,8);
        Check(created != null && File.Exists(created),"missing project " + Describe());
        using var project = new AuthoringSession(created!);
        using var owner = new EditorSessionOwner(project.Name,components:CompositionRegistry.Build(global::Ncma.Characters.Generated.ComponentModule.Module),
            validateComposition:CharacterComponents.RequireComposition);
        var workspace = new EditorWorkspace(owner);
        workspace.Open(workspace.Stamp,project.ScenePath,true);
        owner.Edit!.Resynchronize();
        owner.PrepareRenderAssets(project.Root,project.ProjectId);
        var player = owner.Document.CaptureSnapshot().Objects.Single(o=>o.Behaviours.Length==1);
        workspace.Select(workspace.Stamp,player.Id);
        string title = "";
        view = new EditorPresenter(workspace,null,project.Root,workspaceStyle:true,projectName:project.Name,
            filePicker:_=>throw new Exception("unexpected project picker"));
        view.AttachAuthoring(project,t=>title=t,output);
        try
        {
            Build();
            Check(title.Contains("release") && title.Contains(project.Name) && title.Contains("已保存"),"title " + title);
            Project(10);
            Check(Has(view,1,241),"missing project information");
            Click(238,4);
            Click(244,20);
            Click(244,15);
            Click(244,3);
            Click(244,18);
            Click(244,7);
            WaitFor(1);
            Click(244,1);
            WaitFor(18);
            Click(244,12);
            Check(title.Contains("未保存") && owner.Edit.State.Dirty && workspace.Capture().Selected!.Behaviours.Length == 2,
                "script binding " + Describe());
            Check(view.Shortcut(83,true,false,false,true),"Ctrl+S");
            Build();
            Click(24,30);
            Check(owner.Play == null && Has(view,244,9), "Play without review " + Describe());
            Click(244,9);
            Check(owner.Play != null, "Play missing " + Describe());
            var play = owner.Play!;
            var held = new ulong[Ncma.InputState.WordCount];
            held['D'/64] = 1UL << ('D'%64);
            play.SubmitInput(new(play.SessionId,1,true,held,new ulong[held.Length],new ulong[held.Length]));
            play.AdvanceFrame(1.0/30);
            var world = play.Scene.World;
            Check(world.Get<TransformData>(world.FindEntity(player.Id)).Position.X > .01f, "menu Play did not move");
            Click(24,32);
            Check(owner.Play == null, "stop");
            Project(15);
            Click(246,4);
            Click(246,163);
            Check(Has(view,246,162) && !File.Exists(project.Full("Scenes/Demo.ncmascene")), "comparison must precede writing");
            Click(246,162);
            Click(246,2);
            Check(title.Contains("demo") && project.Profile.ProfileId == "demo", "Demo selection " + Describe());
            Click(238,4);
            workspace.CreateObject(workspace.Stamp);
            Build();
            Project(15);
            ulong release = (ulong)(10 + project.Profiles.Select(p=>p.ProfileId).ToList().IndexOf("release"));
            Click(246,release);
            Click(238,3);
            Check(title.Contains("demo") && owner.Edit.State.Dirty,"cancel lost draft");
            Project(15);
            Click(246,release);
            Click(238,1);
            Check(title.Contains("release") && !owner.Edit.State.Dirty, "save and switch");
            Project(15);
            Click(246,5);
            Click(246,2);
            Click(246,6);
            Click(246,2);
            Click(246,7);
            Click(246,152);
            Click(246,156);
            Click(246,157);
            Click(246,158);
            Click(246,159);
            Click(246,6);
            Click(246,2);
            Click(238,4);
            Check(project.Profile.ProfileId == "release","disable loopback did not return to release");
            Click(24,10);
            Click(87,1);
            Check(Has(view,1,431) && view.Items.ToArray().Any(i=>Label(view,i).Contains("game.network")), "plugin view");
            Click(87,4);
            Click(24,17);
            Click(88,1);
            Click(88,9,Path.Combine(parent,"Publish"));
            Click(88,10);
            Check(Has(view,88,14) && view.Items.ToArray().Any(i=>Label(view,i).Contains("计划 SHA256")),
                "build view " + Describe());
            if (sdk != null)
            {
                void FinishExport(string profile)
                {
                    Check(project.Profile.ProfileId == profile && title.Contains(profile), "profile mismatch " + title);
                    string target = Path.Combine(parent,"Game " + profile);
                    Click(88,19,sdk);
                    Click(88,9,target);
                    Check(!Has(view,88,14), "old review survived output change");
                    if (Has(view,88,20)) Click(88,6);
                    Click(88,10);
                    Click(88,12);
                    Click(88,21);
                    WaitForExport(22);
                    Click(88,22);
                    WaitForExport(13);
                    Check(!Directory.Exists(target), "unapproved target install");
                    Click(88,13);
                    Click(88,24);
                    WaitForExport(25);
                    var payload = GamePayload.Verify(target,project.ProjectId,profile);
                    Check(view.Items.ToArray().Any(i => Label(view,i).Contains("目标启动")), "installation " + Describe());
                    Click(88,25);
                    WaitForExport(25);
                    Check(view.Items.ToArray().Any(i => Label(view,i).Contains("ZIP 摘要")), "ZIP missing " + Describe());
                    Console.WriteLine($"A07 via editor controls {profile} {payload.Identity} {target}");
                    Click(88,3);
                }
                void WaitForExport(ulong command)
                {
                    var clock = Stopwatch.StartNew();
                    while (Has(view,88,23) && !Has(view,88,command) && clock.Elapsed.TotalSeconds < 300)
                    {
                        Thread.Sleep(70);
                        Build();
                    }
                    Check(Has(view,88,command), "missing export control " + command + " " + Describe());
                }
                FinishExport("release");
                Project(15);
                ulong demo = (ulong)(10 + project.Profiles.Select(p=>p.ProfileId).ToList().IndexOf("demo"));
                Click(246,demo);
                Click(238,4);
                Click(24,17);
                Click(88,1);
                FinishExport("demo");
                using var again = new AuthoringSession(created!);
                Check(again.ProjectId == project.ProjectId && again.Profiles.Length == 3, "reopen after UI publish");
            }
            else Click(88,3);
            Console.WriteLine($"A03 routed M10 menus, last title {title}");
        }
        finally { view.DrainGameExport(); view.DrainBehaviours(); }
    }
}
