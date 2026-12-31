using System.Text.Json;

namespace Ncma.Mobile;

internal sealed record ProgressData(string Level, string? Checkpoint, byte[] Value, bool Completed = false);
internal sealed class NewerSaveException() : IOException("save_requires_newer_player");
internal sealed record Preferences(string Name, float Master, float Effects, float Interface, bool Muted)
{
    public static Preferences Default { get; } = new("访客",1,1,1,false);
}

internal sealed class MobileStorage
{
    private sealed record Envelope(int Format, Guid Project, string Slot, int Version, byte[] Data, string Digest);
    private sealed record ProgressV2(string LevelId, string? PointId, byte[] ScriptState, string Status);
    private readonly FlatContent content;
    private readonly string directory;
    private const string Checkpoint = "checkpoint.dat";

    internal MobileStorage(FlatContent content, string parent)
    {
        this.content = content;
        directory = Path.Combine(parent,content.Project.ToString("N"),content.Slot);
        Directory.CreateDirectory(directory);
    }

    internal bool HasSave => File.Exists(Path.Combine(directory,Checkpoint));
    internal bool HasBackup => File.Exists(Path.Combine(directory,Checkpoint + ".previous"));
    internal long Writes { get; private set; }

    // A future envelope can add fields that this version's strict decoder rejects.
    // Read the format and writer version before interpreting (or rotating) its body.
    private JsonDocument ReadDocument(string key)
    {
        using var input = File.OpenRead(Path.Combine(directory,key));
        if (input.Length is 0 or > 2097152) throw new InvalidDataException("save_size");
        var doc=JsonDocument.Parse(input);
        var root=doc.RootElement;
        int latest = key.StartsWith(Checkpoint,StringComparison.Ordinal) ? content.ProgressFormat : 1;
        if (root.ValueKind==JsonValueKind.Object && (Exceeds("Format",latest) || Exceeds("Version",content.Version)))
        {
            doc.Dispose();
            throw new NewerSaveException();
        }
        return doc;

        bool Exceeds(string field,int limit) => root.TryGetProperty(field,out var value) &&
            value.ValueKind==JsonValueKind.Number && (!value.TryGetInt32(out var n) || n>limit);
    }

    private Envelope Read(string key)
    {
        using var doc=ReadDocument(key);
        var row = doc.RootElement.Deserialize<Envelope>(FlatContent.Json);
        if (row is null || row.Format < 1 || row.Project != content.Project || row.Slot != content.Slot ||
            row.Version < 1 || row.Version > content.Version || row.Data == null || FlatContent.Hash(row.Data) != row.Digest)
            throw new InvalidDataException("save_incompatible");
        return row;
    }

    private bool IsNewer(string key)
    {
        try { using var doc=ReadDocument(key); return false; }
        catch (NewerSaveException) { return true; }
        catch (JsonException) { return false; }
        catch (InvalidDataException) { return false; }
    }

    private void Write(string key,byte[] bytes,bool backup=true,int format=1)
    {
        string path=Path.Combine(directory,key);
        string temp=path + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                JsonSerializer.Serialize(stream,new Envelope(format,content.Project,content.Slot,content.Version,
                    bytes,FlatContent.Hash(bytes)),FlatContent.Json);
                stream.Flush(true);
            }
            if (!Read(Path.GetFileName(temp)).Data.AsSpan().SequenceEqual(bytes)) throw new IOException("save_readback");
            if (File.Exists(path))
            {
                if (IsNewer(key)) throw new NewerSaveException();
                if (backup && File.Exists(path+".previous") && IsNewer(key+".previous")) backup=false;
                // Recover preserves the unreadable original separately, never rotating it onto a good backup.
                string before=backup ? path+".previous" : path+".before-"+Guid.NewGuid().ToString("N");
                File.Replace(temp,path,before);
            }
            else File.Move(temp,path);
            Writes++;
        }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }

    internal (ProgressData Data,bool Changed) Load(bool backup)
    {
        var row=Read(Checkpoint + (backup ? ".previous" : ""));
        ProgressData? data;
        if (row.Format==1) data=JsonSerializer.Deserialize<ProgressData>(row.Data,FlatContent.Json);
        else
        {
            var next=JsonSerializer.Deserialize<ProgressV2>(row.Data,FlatContent.Json);
            if (next?.Status is not ("playing" or "finished")) throw new InvalidDataException("progress_status");
            data=new(next.LevelId,next.PointId,next.ScriptState,next.Status=="finished");
        }
        if (data is null || data.Value == null || data.Value.Length > 65536) throw new InvalidDataException("progress_invalid");
        var level=content.Levels.SingleOrDefault(l=>l.Id==data.Level || l.Aliases.Contains(data.Level));
        if (level==null || level.Id==content.Entry) throw new InvalidDataException("progress_level");
        var point=data.Checkpoint==null ? null : level.Points.SingleOrDefault(c=>c.Id==data.Checkpoint || c.Aliases.Contains(data.Checkpoint));
        if (data.Checkpoint!=null && point==null) throw new InvalidDataException("progress_checkpoint");
        return (data with { Level=level.Id, Checkpoint=point?.Id },
            backup || row.Format!=content.ProgressFormat || level.Id!=data.Level ||
            point?.Id!=data.Checkpoint || row.Version!=content.Version);
    }

    internal void Save(ProgressData data,bool preserve=false) =>
        Write(Checkpoint,content.ProgressFormat==1 ? JsonSerializer.SerializeToUtf8Bytes(data,FlatContent.Json) :
            JsonSerializer.SerializeToUtf8Bytes(new ProgressV2(data.Level,data.Checkpoint,data.Value,
                data.Completed ? "finished" : "playing"),FlatContent.Json),!preserve,content.ProgressFormat);
    internal Preferences Settings()
    {
        if(!File.Exists(Path.Combine(directory,"options.dat"))) return Preferences.Default;
        var prefs=JsonSerializer.Deserialize<Preferences>(Read("options.dat").Data,FlatContent.Json);
        if(prefs?.Name is not {Length:>0 and <=32} || prefs.Name.Any(char.IsControl) || prefs.Master is <0 or >1 ||
            prefs.Effects is <0 or >1 || prefs.Interface is <0 or >1) throw new InvalidDataException("options_invalid");
        return prefs;
    }
    internal void Save(Preferences prefs) => Write("options.dat",JsonSerializer.SerializeToUtf8Bytes(prefs,FlatContent.Json));

    private static string Key(int slot) => slot is >=0 and <32 ? $"slot-{slot}.dat" : throw new ArgumentOutOfRangeException(nameof(slot));
    internal byte[]? Load(int slot) => File.Exists(Path.Combine(directory,Key(slot))) ? Read(Key(slot)).Data : null;
    internal void Save(int slot,byte[] data) => Write(Key(slot),data);
}
