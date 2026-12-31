using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using Ncma.MiniGameHost;

namespace Ncma.Mobile;

public sealed partial class MobileGame
{
    internal static MobileGame OpenPlayer(FlatContent content,string root,Action<string,float> sound) =>
        new(content,root,GameLink.Create,sound);
    internal bool InvalidStorage => unreadable || settingsBlocked;
    internal long Writes => storage.Writes;
    internal void VerifySlot(int slot) => storage.Load(slot);
}

// Only C# resolves UI visibility, gameplay input, fixed ticks and checkpoint migration.
[SupportedOSPlatform("browser")]
public static partial class Player
{
    private const string Root = "/tmp/ncma-mg1";
    private const int StorageLimit = 1024 * 1024;
    private static readonly List<Cue> cues = [];
    private static readonly string[] keys = ["checkpoint.dat","checkpoint.dat.previous","options.dat",
        ..Enumerable.Range(0,32).Select(i=>$"slot-{i}.dat")];
    private static string folder = "";
    private static MobileGame? game;
    private static long writes;
    private static string? edit;
    public static void Main() { }

    [JSExport]
    public static string Identity() => GameLink.Identity;

    [JSExport]
    public static string Start(string previous)
    {
        game?.Dispose();
        game=null;
        cues.Clear();
        edit=null;
        using var input=typeof(Player).Assembly.GetManifestResourceStream("Game.content")!;
        using var memory=new MemoryStream();
        input.CopyTo(memory);
        var content=FlatContent.Open(memory.ToArray(),GameLink.Identity,GameLink.ApplicationId,GameLink.Version,
            FlatContent.MiniGameFormat);
        folder=Path.Combine(Root,content.Project.ToString("N"),content.Slot);
        Directory.CreateDirectory(folder);
        foreach (string key in keys) File.Delete(Path.Combine(folder,key));
        if (previous.Length>0)
        {
            if (previous.Length>StorageLimit) throw new InvalidDataException("save_size");
            var files=JsonSerializer.Deserialize<Dictionary<string,byte[]>>(previous,FlatContent.Json);
            if (files is not { Count:>0 }) throw new InvalidDataException("save_empty");
            foreach (var (key,bytes) in files)
            {
                if (!keys.Contains(key) || bytes is not { Length:>0 }) throw new InvalidDataException("save_key");
                File.WriteAllBytes(Path.Combine(folder,key),bytes);
            }
        }
        var next=MobileGame.OpenPlayer(content,Root,(key,volume)=>cues.Add(new(key,volume)));
        try
        {
            if (next.InvalidStorage) throw new InvalidDataException("save_incompatible");
            for (int i=0;i<32;i++)
                if (File.Exists(Path.Combine(folder,$"slot-{i}.dat"))) next.VerifySlot(i);
            next.EditName+=name=>edit=name;
            writes=next.Writes;
            game=next;
            return Snapshot(next);
        }
        catch { next.Dispose(); game=null; throw; }
    }

    [JSExport]
    public static string Input(string action,int id,double x,double y)
    {
        var g=game ?? throw new InvalidOperationException("not_started");
        long revision=g.Revision;
        switch (action)
        {
            case "down": g.Down(id,(float)x,(float)y); break;
            case "move": g.Move(id,(float)x,(float)y); break;
            case "up": g.Up(id,(float)x,(float)y); break;
            case "cancel": g.CancelAll(); break;
            case "hide": g.Visibility(false); break;
            case "show": g.Visibility(true); break;
            case "frame": g.Frame(x); break;
            default: throw new InvalidDataException("minigame_input");
        }
        if (g.Revision==revision && writes==g.Writes && cues.Count==0 && edit==null) return "";
        return Snapshot(g);
    }

    [JSExport]
    public static string SetName(string text)
    {
        var g=game ?? throw new InvalidOperationException("not_started");
        g.SetName(text);
        return Snapshot(g);
    }

    private static string Snapshot(MobileGame g)
    {
        string? save=null;
        if (writes!=g.Writes)
        {
            var files=new Dictionary<string,byte[]>();
            long size=0;
            foreach (string key in keys)
            {
                string path=Path.Combine(folder,key);
                if (!File.Exists(path)) continue;
                size+=new FileInfo(path).Length;
                if (size>StorageLimit) throw new InvalidDataException("save_size");
                files.Add(key,File.ReadAllBytes(path));
            }
            save=JsonSerializer.Serialize(files);
            if (save.Length>StorageLimit) throw new InvalidDataException("save_size");
            writes=g.Writes;
        }
        var items=g.Items.Where(g.Visible).Select(e=>new DrawItem(e,g.Label(e),g.Available(e),g.Pressed(e),g.Value(e))).ToArray();
        var result=JsonSerializer.Serialize(new Frame(g.Page,g.Level,g.Tick,g.Paused,g.SavedCheckpoint,g.Completed,
            g.Notice,items,[..cues],edit,save));
        cues.Clear();
        edit=null;
        return result;
    }

    private sealed record Cue(string Key,float Volume);
    private sealed record DrawItem(MobileItem Box,string Label,bool Enabled,bool Pressed,float Value);
    private sealed record Frame(string Page,string Level,ulong Tick,bool Paused,string? Checkpoint,bool Completed,
        string Notice,DrawItem[] Items,Cue[] Cues,string? Edit,string? Save);
}
