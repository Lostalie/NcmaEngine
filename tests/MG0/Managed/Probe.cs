using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using Ncma.Runtime;

namespace Ncma.Mobile;

// MG.0 uses the original level bytes and fixed-step player. The host draws diagnostic
// controls with a system font and does not load any Android font or sound resources.
public sealed partial class MobileGame
{
    internal static MobileGame OpenProbe(FlatContent content,string root) =>
        new(content,root,type => type=="Relay.Session" ? new Relay.Session() :
            throw new InvalidDataException("Unexpected game binding"),(_,_)=>{});

    internal int[] SavedBytes => saved?.Value.Select(b => (int)b).ToArray() ?? [];
    internal bool HasProgress => saved!=null;
}

[SupportedOSPlatform("browser")]
public static partial class Probe
{
    private const string Identity="8C6FBE0F3FE443C1474301F54C64E65C59024EEF6862B0C8316F3E40426AD3D4";
    private static MobileGame? game;
    private static string checkpoint="";
    private static bool visible;
    public static void Main() { }

    [JSExport]
    public static string Hello() => "Ncma.MG0/1";

    [JSExport]
    public static bool CheckTransform()
    {
        var registry=CompositionRegistry.Build();
        var expected=new TransformData(new(.25f,-1,2),new(.5f,-.5f,.5f,.5f),new(2,3,4));
        var data=registry.Encode(expected);
        var decoded=registry.Decode<TransformData>(new("ncma.transform",1,data));
        return decoded==expected && registry.Encode(decoded).GetRawText()==data.GetRawText();
    }

    [JSExport]
    public static string Start(string previous)
    {
        game?.Dispose();
        game=null;
        using var input=typeof(Probe).Assembly.GetManifestResourceStream("Relay.content")!;
        using var memory=new MemoryStream();
        input.CopyTo(memory);
        var content=FlatContent.Open(memory.ToArray(),Identity,"org.ncma.m15.relay",1);
        const string root="/tmp/ncma-mg0";
        string folder=Path.Combine(root,content.Project.ToString("N"),content.Slot);
        Directory.CreateDirectory(folder);
        checkpoint=Path.Combine(folder,"checkpoint.dat");
        if (previous.Length>16384) throw new InvalidDataException("Oversized checkpoint");
        if (previous.Length>0) File.WriteAllBytes(checkpoint,Convert.FromBase64String(previous));
        else File.Delete(checkpoint);
        var next=MobileGame.OpenProbe(content,root);
        if (previous.Length>0 && !next.HasProgress)
        {
            next.Dispose();
            throw new InvalidDataException("Unreadable checkpoint. Original preserved.");
        }
        game=next;
        visible=true;
        if (next.Completed) return Snapshot(next);
        return Tap(next.HasProgress?"flow.continue":"flow.new.console");
    }

    [JSExport]
    public static string Step(string action)
    {
        var g=game ?? throw new InvalidOperationException("Not started");
        if (action is "hide" or "show")
        {
            visible=action=="show";
            g.Visibility(visible);
            return Snapshot(g);
        }
        if (!visible) return Snapshot(g);
        return action switch {
            "amber" or "mint" or "blue" or "send" => Tap("relay."+action),
            "retry" => Tap("flow.retry"),
            "new" => Tap("flow.new.console"),
            "state" => Snapshot(g),
            _ => throw new InvalidDataException("Unknown MG.0 action")
        };
    }

    private static string Tap(string action)
    {
        var g=game!;
        var item=g.Items.SingleOrDefault(i=>i.Action==action && g.Visible(i) && g.Available(i));
        if (item==null) return Snapshot(g);
        float x=item.X+item.Width/2, y=item.Y+item.Height/2;
        g.Down(1,x,y);
        g.Up(1,x,y);
        g.Frame(.02);
        if (g.Page=="menu.confirm" && action=="flow.new.console") return Tap("flow.accept");
        return Snapshot(g);
    }

    private static string Snapshot(MobileGame g) => JsonSerializer.Serialize(new Report(
        g.Page,g.Level,g.Tick,g.Hud("progress"),g.Hud("mission"),g.Notice,g.SavedCheckpoint,
        g.SavedBytes,g.Completed,File.Exists(checkpoint)?Convert.ToBase64String(File.ReadAllBytes(checkpoint)):""));

    private sealed record Report(string Page,string Level,ulong Tick,string? Progress,string? Mission,string Notice,
        string? Checkpoint,int[] Data,bool Completed,string Save);
}
