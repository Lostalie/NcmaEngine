using System.Security.Cryptography;
using System.Text;
using Ncma.Application;

namespace Ncma.Player.App;

// One bounded record per purpose. Keep the exact bytes observed by this launch, even if
// invalid. Recheck them after staging and flush, under a short per-file writer lock.
internal sealed class GameRecord(GameStorage storage, string directory, string name)
{
    private const int Budget = 72 * 1024;
    private byte[]? observed, previous;
    private bool loaded;
#if !NCMA_SHIPPING
    internal Action? BeforeReplace { get; set; }
    internal RecordClock? Measurement;
    internal void ObserveWrites() => (Measurement ??= new()).Reset();
#endif

    private static byte[]? ReadFile(string? path)
    {
        if (path == null || !GameStorage.Present(path)) return null;
        // Each bounded read fills its final array exactly once. A second
        // FileStream buffer would be allocated at every pre/post-flush check.
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1);
        if (file.Length > Budget) throw new IOException("game_record_size");
        byte[] bytes = new byte[(int)file.Length];
        file.ReadExactly(bytes);
        return bytes;
    }

    internal byte[]? Inspect()
    {
        observed = ReadFile(storage.Existing(directory, name));
        previous = ReadFile(storage.Existing(directory, name + ".previous"));
        loaded = true;
        return observed;
    }

    internal byte[]? Backup => previous;

    private static void Match(byte[]? expected, byte[]? current)
    {
        if ((expected == null) != (current == null) || !current.AsSpan().SequenceEqual(expected))
            throw new IOException("game_record_changed");
    }

    internal void Recheck()
    {
        if (!loaded) throw new IOException("game_record_unreadable");
        Match(observed, ReadFile(storage.Existing(directory, name)));
        Match(previous, ReadFile(storage.Existing(directory, name + ".previous")));
    }

    internal void Replace(byte[] bytes, bool archiveOriginal)
    {
#if !NCMA_SHIPPING
        using var timer = Measurement?.Begin(bytes.Length);
#endif
        if (!loaded || bytes.Length > Budget) throw new IOException("game_record_blocked");
        string path = storage.CheckedPath(directory, name);
        string gate = path + ".lock";
        _ = GameStorage.Present(gate);
        using var writer = File.Open(gate, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        Recheck();
        string stage = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var file = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 1))
        {
            file.Write(bytes);
#if !NCMA_SHIPPING
            timer?.Flushing();
#endif
            file.Flush(true);
#if !NCMA_SHIPPING
            timer?.CheckedFlush();
#endif
        }
#if !NCMA_SHIPPING
        BeforeReplace?.Invoke();
#endif
        GamePayload.DirectoryPath(Path.GetDirectoryName(path)!);
        Match(bytes, ReadFile(stage));
        Recheck();
#if !NCMA_SHIPPING
        timer?.Switching();
#endif
        if (observed == null) File.Move(stage, path);
        else
        {
            string keep = archiveOriginal
                ? path + ".before-" + Convert.ToHexString(SHA256.HashData(observed)) + "-" + Guid.NewGuid().ToString("N")
                : path + ".previous";
            if (GameStorage.Present(keep) && archiveOriginal) throw new IOException("game_archive_collision");
            File.Replace(stage, path, keep);
            if (!archiveOriginal) previous = observed;
        }
        observed = bytes;
#if !NCMA_SHIPPING
        timer?.Committed();
#endif
    }

    private static readonly UTF8Encoding Utf8 = new(false, true);
    internal static byte[] Encode(Action<BinaryWriter> write)
    {
        using var stream = new MemoryStream();
        using var file = new BinaryWriter(stream, Utf8, true);
        stream.SetLength(32);
        stream.Position = 32;
        write(file);
        file.Flush();
        byte[] bytes = stream.ToArray();
        SHA256.HashData(bytes.AsSpan(32), bytes.AsSpan(0, 32));
        return bytes;
    }

    internal static T Decode<T>(byte[] bytes, Func<BinaryReader, T> read)
    {
        if (bytes.Length < 32 || bytes.Length > Budget ||
            !SHA256.HashData(bytes.AsSpan(32)).AsSpan().SequenceEqual(bytes.AsSpan(0, 32)))
            throw new InvalidDataException("game_record_hash");
        using var stream = new MemoryStream(bytes, 32, bytes.Length - 32, false);
        using var file = new BinaryReader(stream, Utf8);
        T result = read(file);
        if (stream.Position != stream.Length) throw new InvalidDataException("game_record_tail");
        return result;
    }

    internal static bool Recoverable(Exception error) =>
        error is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or FormatException;
}

internal sealed record GameProgress(string Level, string? Checkpoint, byte[] Payload, ulong Revision, bool Completed = false);

internal sealed class CheckpointStore(GameStorage storage, GameIdentity identity, GameLevel[] levels, int entry)
{
    internal const int MaxPayload = 64 * 1024;
    internal readonly GameRecord File = new(storage, "Saves", "checkpoint.sav");
    internal GameProgress? Current { get; private set; }
    internal GameProgress? Recovery { get; private set; }
    internal string Issue { get; private set; } = "";
    internal bool Migrating { get; private set; }
    internal bool Blocked => Issue.Length != 0;
    internal int Writes { get; private set; }
    internal int Migrations { get; private set; }
    internal int Restores { get; private set; }

    // v1 has no completion bit. Only these two envelopes are interpretable. The
    // payload belongs to the game and can never be inferred from numbered slots.
    internal static byte[] Encode(GameIdentity id, GameProgress p, int version = 2) =>
        GameRecord.Encode(w =>
        {
            w.Write("ncma.checkpoint");
            w.Write(version);
            w.Write(id.ProjectId.ToByteArray());
            w.Write(id.DataSlot);
            w.Write(p.Revision);
            if (version >= 2) w.Write((byte)(p.Completed ? 1 : 0));
            w.Write(p.Level);
            w.Write(p.Checkpoint ?? "");
            w.Write(p.Payload.Length);
            w.Write(p.Payload);
        });

    private (GameProgress Data, bool Changed) Read(byte[] raw) => GameRecord.Decode(raw, r =>
    {
        if (r.ReadString() != "ncma.checkpoint") throw new InvalidDataException("game_progress_origin");
        int version = r.ReadInt32();
        if (version is not (1 or 2)) throw new InvalidDataException("game_progress_version");
        if (new Guid(r.ReadBytes(16)) != identity.ProjectId || r.ReadString() != identity.DataSlot)
            throw new InvalidDataException("game_progress_origin");
        ulong revision = r.ReadUInt64();
        int completed = version == 1 ? 0 : r.ReadByte();
        string key = r.ReadString(), name = r.ReadString();
        int length = r.ReadInt32();
        if (length is < 0 or > MaxPayload || revision == 0 || revision == ulong.MaxValue || completed > 1)
            throw new InvalidDataException("game_progress_shape");
        byte[] data = r.ReadBytes(length);
        if (data.Length != length) throw new InvalidDataException("game_progress_short");
        int index = Array.FindIndex(levels, l => l.Id == key || l.Aliases.Contains(key));
        if (index < 0 || index == entry) throw new InvalidDataException("game_progress_level");
        var level = levels[index];
        var anchor = name.Length == 0 ? null :
            level.Checkpoints.SingleOrDefault(c => c.Id == name || c.Aliases.Contains(name)) ??
            throw new InvalidDataException("game_progress_anchor");
        return (new GameProgress(level.Id, anchor?.Id, data, revision, completed != 0),
            version != 2 || key != level.Id || name != (anchor?.Id ?? ""));
    });

    internal void Open()
    {
        try
        {
            if (File.Inspect() is { } raw)
            {
                (Current, Migrating) = Read(raw);
                // Rotation would overwrite the other file too. Refuse to replace an
                // unrecognised or newer backup, even when the primary is readable.
                if (File.Backup is { } previous)
                {
                    try
                    {
                        if (Read(previous).Data.Revision >= Current.Revision)
                            Issue = "备份修订不早于主档，请核对版本后重开";
                    }
                    catch (Exception error) when (GameRecord.Recoverable(error))
                    {
                        if (error.Message is not ("game_progress_level" or "game_progress_anchor"))
                            Issue = "备份异常，已保护存档，请核对版本后重开";
                    }
                }
                return;
            }
        }
        catch (Exception error) when (GameRecord.Recoverable(error))
        {
            Issue = error.Message switch
            {
                "game_progress_origin" => "其他游戏的进度，已保护原件",
                "game_progress_version" => "存档版本不兼容，请使用匹配的游戏版本",
                "game_progress_level" or "game_progress_anchor" => "存档目标已移除，请核对关卡版本",
                _ => "进度无法读取，已保留原档"
            };
            if (error.Message is "game_progress_origin" or "game_progress_version" ||
                error is IOException and not EndOfStreamException or UnauthorizedAccessException) return;
        }
        try
        {
            if (File.Backup is { } previous)
            {
                var backup = Read(previous).Data;
                if (!backup.Completed)
                {
                    Recovery = backup;
                    string reason = Issue.Length == 0 ? "主档缺失" :
                        Issue.Contains("目标", StringComparison.Ordinal) ? "目标已移除" : "主档损坏";
                    Issue = $"{reason}，可恢复 {backup.Level} / {backup.Checkpoint ?? "入口"} · 修订 {backup.Revision}";
                }
                else Issue = "仅找到已通关备份，已保护原件，请核对版本";
            }
        }
        catch (Exception error) when (GameRecord.Recoverable(error)) { Issue = "无可用备份，已保护存档"; }
    }

    internal void Write(GameProgress desired, bool recover = false)
    {
        if (recover ? Recovery == null || desired != Recovery : Blocked)
            throw new InvalidDataException("game_progress_protected");
        var next = desired with { Revision = checked((Current?.Revision ?? Recovery?.Revision ?? 0) + 1) };
        var bytes = Encode(identity, next);
        _ = Read(bytes);
        File.Replace(bytes, recover || Migrating);
        Current = next;
        if (recover) Restores++;
        else if (Migrating) Migrations++;
        Recovery = null;
        Migrating = false;
        Issue = "";
        Writes++;
    }
}
