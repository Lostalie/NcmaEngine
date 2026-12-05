using System.Text;
using Ncma.Assets.Authoring;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Ui;

internal static unsafe class UiNavigationTests
{
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static GuiEvent Event(EditorPresenter p, ulong high, ulong low, uint phase = 3, int length = 0) {
        var item = p.Items.ToArray().Single(i => i.WidgetHigh == high && i.WidgetLow == low);
        return new() { Kind=item.Kind, WidgetHigh=high, WidgetLow=low, Phase=phase, TextLength=(uint)length,
            Frame=p.Frame.Frame, ViewGeneration=p.Frame.ViewGeneration, DocumentGeneration=p.Frame.DocumentGeneration, Revision=p.Frame.Revision };
    }
    private static bool Review(EditorPresenter p) => p.Items.ToArray().Any(i => i.WidgetHigh == 130 && i.WidgetLow == 3);
    internal sealed class Fixture : IDisposable
    {
        internal readonly EditorSessionOwner Owner = new("UI navigation");
        internal readonly EditorWorkspace Workspace;
        internal readonly EditorUiWorkspace Ui;
        internal readonly EditorPresenter View;
        internal readonly string Path;
        internal readonly byte[] Before, Scene;
        internal readonly int History;
        internal int PickerCalls;
        private ulong frame;
        internal Fixture(string output) {
            string root=System.IO.Path.Combine(output,"ui-navigation-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(System.IO.Path.Combine(root,"assets"));
            Workspace=new(Owner);Ui=new(Workspace,root);Owner.ConfigureAssets(root,Guid.NewGuid(),1,uiScope:Ui.Scope);
            var review=Ui.ReviewFile(Workspace.Stamp,"assets/Hud.ncmaui",true);Ui.ConfirmFile(review.Review,review.Document,true);
            Path=System.IO.Path.Combine(root,"assets/Hud.ncmaui");Before=File.ReadAllBytes(Path);Scene=Owner.Document.CaptureBytes();History=Owner.Edit!.State.UndoCount;
            View=new(Workspace,null,root,filePicker:_=>{PickerCalls++;return null;},workspaceStyle:true);View.AttachUi(Ui,null);
            Build();Click(24,15);Build();Click(24,46);Build();
            Check(View.UiWorkspaceActive,"UI mode required.");
        }
        internal void Build() { View.SynchronizeUi();View.Build(++frame,1280,720); }
        internal void Click(ulong high,ulong low) => View.Apply([Event(View,high,low)],[]);
        internal void Draft(string name="Draft root") {
            var element=Ui.Capture()!.Elements.Single(e=>e.Id==Ui.Capture()!.Root);
            if(!Ui.HasDraft)Ui.Begin(Ui.Stamp);
            Ui.Update([new(UiEditKind.Replace,element.Id,element with{Name=name})]);Build();
        }
        internal void Ask() { Click(31,4);Build();Check(Review(View)&&View.UiWorkspaceActive&&Ui.HasDraft,"Navigation must retain draft."); }
        internal void Unchanged() {
            Check(Before.AsSpan().SequenceEqual(File.ReadAllBytes(Path))&&Owner.Edit!.State.UndoCount==History,"Unapproved UI file/history mutation.");
            Check(Scene.AsSpan().SequenceEqual(Owner.Document.CaptureBytes()),"Scene mutated by UI navigation.");
        }
        public void Dispose() { Ui.Dispose();Owner.Dispose(); }
    }

    public static IEnumerable<(string,Action)> Cases(string output)
    {
        yield return ("UI navigation: stay and queued events preserve the original draft",()=>{
            using var f=new Fixture(output);f.Draft();f.Ask();f.Unchanged();
            var stale=Event(f.View,130,1);var save=Event(f.View,31,17);
            f.View.Apply([Event(f.View,130,3),save],[]);f.Build();f.View.Apply([stale],[]);
            Check(f.Ui.HasDraft&&f.View.UiWorkspaceActive&&!Review(f.View),"Stay/replayed decision changed draft.");f.Unchanged();
        });
        yield return ("UI navigation: explicit discard changes workspace without content/history changes",()=>{
            using var f=new Fixture(output);f.Draft();f.Ask();f.Click(130,2);f.Build();
            Check(!f.Ui.HasDraft&&!f.View.UiWorkspaceActive,"Discard did not navigate.");f.Unchanged();
        });
        yield return ("UI navigation: explicit commit uses one original undoable file transaction",()=>{
            using var f=new Fixture(output);f.Draft();f.Ask();f.Click(130,1);f.Build();
            Check(!f.Ui.HasDraft&&!f.View.UiWorkspaceActive&&f.Owner.Edit!.State.UndoCount==f.History+1,"Commit/history failed.");
            Check(f.Ui.Capture()!.Elements.Single(e=>e.Id==f.Ui.Capture()!.Root).Name=="Draft root","Draft was not committed.");
            f.Workspace.History(f.Workspace.Stamp,false);f.Ui.Synchronize();f.Unchanged();
        });
        yield return ("UI navigation: changed draft invalidates an earlier navigation decision",()=>{
            using var f=new Fixture(output);f.Draft();f.Ask();f.Draft("Newer draft");
            Check(f.View.Items.ToArray().Single(i=>i.WidgetHigh==130&&i.WidgetLow==1).Enabled==0,"Changed stamp remained approved.");
            f.Click(130,1);Check(f.Ui.HasDraft&&f.View.UiWorkspaceActive,"Stale decision executed.");
            f.Click(130,3);f.Build();f.Unchanged();f.Ask();f.Click(130,2);f.Build();f.Unchanged();
        });
        yield return ("UI navigation: file conflict preserves the external file and does not navigate",()=>{
            using var f=new Fixture(output);f.Draft();f.Ask();
            byte[] external=UiCodec.Encode(UiCodec.Decode(f.Before) with{Name="External document"});
            File.WriteAllBytes(f.Path,external);f.Click(130,1);f.Build();
            Check(f.View.UiWorkspaceActive&&!Review(f.View)&&external.AsSpan().SequenceEqual(File.ReadAllBytes(f.Path))&&f.Owner.Edit!.State.UndoCount==f.History,"Failed commit navigated or overwrote external content.");
        });
        yield return ("UI navigation: shortcut review defers the file picker and consumes preview keys",()=>{
            using var f=new Fixture(output);f.Draft();
            Check(f.View.Shortcut(79,true,false,false,true),"Open shortcut not handled.");f.Build();
            Check(Review(f.View)&&f.PickerCalls==0,"Picker ran before decision.");
            Check(f.View.UiKeyboard(0,"x",false,false)&&f.View.Shortcut(83,true,false,false,true),"Modal input not consumed.");
            f.Unchanged();f.Click(130,3);f.Build();f.Unchanged();
            f.View.Shortcut(79,true,false,false,true);f.Build();f.Click(130,2);f.Build();
            Check(f.PickerCalls==1&&!f.Ui.HasDraft&&f.View.UiWorkspaceActive,"Approved cancelled picker changed workspace.");f.Unchanged();
        });
        yield return ("UI navigation: menu and Escape preserve draft but safety cancellation revokes review",()=>{
            using var f=new Fixture(output);f.Draft();f.Click(24,15);f.Build();
            Check(f.Ui.HasDraft,"Menu discarded draft.");f.Click(24,46);f.Build();
            Check(Review(f.View),"Menu navigation bypassed review.");f.View.EscapeInteraction();f.Build();
            Check(f.Ui.HasDraft&&!Review(f.View),"Escape discarded draft.");f.Unchanged();
            f.Ask();f.View.CancelInteraction();f.Build();Check(!f.Ui.HasDraft&&!Review(f.View)&&f.View.UiWorkspaceActive,"Safety cancellation retained stale review.");f.Unchanged();
        });
    }

    // Added to the original real-preview fixture: no fake controller/renderer injection.
    internal static void ResumeField(EditorPresenter presenter,EditorUiWorkspace ui,EditorWorkspace workspace,ref ulong frame)
    {
        ulong next=frame;
        void Build() { presenter.SynchronizeUi();presenter.Build(next++,1280,720); }
        void Text(uint phase,string value) { byte[] bytes=Encoding.UTF8.GetBytes(value);presenter.Apply([Event(presenter,31,100,phase,bytes.Length)],bytes); }
        Build();byte[] before=UiCodec.Encode(ui.Capture()!);int history=workspace.Owner.Edit!.State.UndoCount;
        Text(1,"");Text(2,"Pending element name");Build();
        presenter.Apply([Event(presenter,31,4)],[]);Build();Check(Review(presenter)&&ui.HasDraft,"Field navigation did not retain draft.");
        presenter.Apply([Event(presenter,130,3)],[]);Build();
        Text(1,"");Text(2,"Resumed element name");Text(3,"Resumed element name");Build();
        Check(!ui.HasDraft&&workspace.Owner.Edit.State.UndoCount==history+1&&ui.Capture()!.Elements.Any(e=>e.Name=="Resumed element name"),"Resumed input did not commit exactly once.");
        workspace.History(workspace.Stamp,false);Build();
        Check(before.AsSpan().SequenceEqual(UiCodec.Encode(ui.Capture()!)), "Undo did not restore original UI.");
        frame=next;
    }
}
