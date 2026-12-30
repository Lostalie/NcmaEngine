using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Platform;
using Ncma.Gui;

internal static unsafe partial class WorkspaceStyleTests
{
    internal static void M13Panel(string a, string b, string report)
    {
        using var owner = new EditorSessionOwner("诊断测试");
        var files = new Queue<string>([a,b]);
        var view = new EditorPresenter(new EditorWorkspace(owner), null, workspaceStyle:true,
            filePicker: k => k switch
            {
                LocalFileKind.OpenPerformanceTrace => files.Dequeue(),
                LocalFileKind.NewMarkdownReport => report,
                _ => throw new InvalidOperationException("unexpected selection")
            });
        ulong frame = 0;
        void Build()
        {
            view.Build(++frame,1440,900);
            // Status-bar labels draw at the vertical centre of their window, outside normal layout.
            Check(!view.Items.ToArray().SkipWhile(i => i.WidgetHigh != 1 || i.WidgetLow != 433)
                .TakeWhile(i => i.Kind != (uint)GuiItemKind.PanelEnd)
                .Any(i => i.Kind == (uint)GuiItemKind.Label && i.Minimum is 5 or 34 or 35),
                "floating status label obscures diagnostic rows");
        }
        bool Displays(string message) => view.Items.ToArray().Any(i => i.Kind == (uint)GuiItemKind.Label &&
            Label(view,i).Contains(message,StringComparison.Ordinal));
        void Click(ulong high, ulong low) { Input(view,high,low); Build(); }
        void Locate(string query, ulong key)
        {
            ulong generation = view.Frame.ViewGeneration;
            Input(view,89,14,query,2);
            Build();
            Check(view.Frame.ViewGeneration == generation, "typing lost focus");
            Check(Item(view,89,key).Enabled == 1, "search action disabled");
            Click(89,key);
        }
        void Wait()
        {
            for (int i=0; i<200 && !Has(view,89,4); ++i) { Thread.Sleep(10); Build(); }
            Check(Has(view,89,4), "pending background job");
        }
        Build();
        Click(24,12);
        Click(24,77);
        Check(Has(view,1,433) && Item(view,89,4).Enabled==0, "empty viewer");
        Input(view,89,10,a,2); Build();
        Check(Item(view,89,4).Enabled == 1, "pasted path should enable read without losing focus");
        Input(view,89,10,"",3); Build();
        Click(89,7); Click(89,8); Click(89,4); Wait();
        Check(Has(view,89,50) && Has(view,89,63), "read both traces");
        Click(89,23);
        Check(!Has(view,89,52), "retry filter");
        Click(89,51);
        Check(Displays("当前  #3") && !Displays("▶"), "selected frame marker");
        Click(89,15);
        Check(!Has(view,89,10) && !Has(view,89,11) && Displays("当前  #3"), "hide paths, preserve selection");
        Click(89,15);
        Check(Has(view,89,10) && Has(view,89,11) && Displays("当前  #3"), "show input paths again");
        Locate("#99",12);
        Check(Displays("没有该循环") && Displays("当前  #3"), "missing loop changed selection");
        Locate("1",12);
        Check(Displays("当前  #1") && Has(view,89,53), "jump outside filter");
        Locate("#3",12);
        Locate("lIgHtHoUsE",13);
        Check(view.Items.ToArray().Any(i => i.Kind == (uint)GuiItemKind.Label && i.Minimum == 3 &&
            Label(view,i).Contains("lighthouse")), "highlight matched detail");
        Locate("no such entry",13);
        Check(Displays("当前详情中未找到"), "missing detail");
        Click(89,63);
        Check(!Displays("当前详情中未找到"), "old search result after tab change");
        Click(89,5); Wait();
        string text = File.ReadAllText(report);
        Check(text.Contains("首次分歧") && text.Contains("#3") && !text.Contains(a), "offline comparison");
        Click(89,65); Click(89,66);
        Click(89,62); Click(89,67);
        Click(89,3);
        Check(Item(view,89,4).Enabled==0 && !Has(view,89,50), "switch drops old diagnosis");
        Click(89,1);
        Check(!Has(view,1,433), "closed diagnosis");
        Click(24,17); Click(88,1); Click(88,34);
        Check(!Has(view,1,432) && Has(view,1,433), "build settings opens package comparison");
        Click(89,1);
        Check(Has(view,1,432) && !Has(view,1,433), "return to build");
        Click(88,3);
        Check(owner.Play is null && owner.Document.ObjectCount == 0, "no play or edit side effects");
    }
}
