using Ncma.Application;

namespace Ncma.Player.App;

internal sealed record GameOptions(string Name, GameBindings Bindings, int Master, int Interface, int Effects, bool Muted)
{
    internal int Gain(CueGroup group) => Muted ? 0 : Master * (group == CueGroup.Interface ? Interface : Effects);

    internal void Validate()
    {
        if (Master is < 0 or > 100 || Interface is < 0 or > 100 || Effects is < 0 or > 100 ||
            Name.Length > 32 || Name.Any(char.IsControl) || !Name.IsNormalized())
            throw new InvalidDataException("game_options_shape");
    }
}

internal sealed class GamePreferences
{
    private readonly GameRecord file;
#if !NCMA_SHIPPING
    internal GameRecord Record => file;
#endif
    private readonly GameIdentity identity;
    internal GameOptions Value { get; private set; }
    internal string Issue { get; private set; } = "";

    internal GamePreferences(GameStorage storage, GameIdentity id)
    {
        file = new(storage, "Settings", "player.bin");
        identity = id;
        Value = new("", GameBindings.Default, 100, 100, 100, storage.Muted);
        try
        {
            if (file.Inspect() is { } bytes)
                Value = GameRecord.Decode(bytes, r =>
                {
                    if (r.ReadString() != "ncma.options" || r.ReadInt32() != 1 ||
                        new Guid(r.ReadBytes(16)) != identity.ProjectId || r.ReadString() != identity.DataSlot)
                        throw new InvalidDataException("game_options_identity");
                    var name = r.ReadString();
                    var keys = GameBindings.Default.CopyKeys();
                    for (int i = 0; i < keys.Length; ++i) keys[i] = r.ReadInt32();
                    var item = new GameOptions(name, new(keys), r.ReadByte(), r.ReadByte(), r.ReadByte(),
                        r.ReadByte() switch { 0 => false, 1 => true, _ => throw new InvalidDataException("game_mute") });
                    item.Validate();
                    return item;
                });
        }
        catch (Exception e) when (GameRecord.Recoverable(e)) { Issue = "无法读取设置，已保留原文件"; }
    }

    internal bool Apply(GameOptions next)
    {
        if (Issue != "") return false;
        if (next == Value) return true;
        try
        {
            next.Validate();
            file.Replace(GameRecord.Encode(w =>
            {
                w.Write("ncma.options");
                w.Write(1);
                w.Write(identity.ProjectId.ToByteArray());
                w.Write(identity.DataSlot);
                w.Write(next.Name);
                foreach (int key in next.Bindings.CopyKeys()) w.Write(key);
                w.Write((byte)next.Master);
                w.Write((byte)next.Interface);
                w.Write((byte)next.Effects);
                w.Write(next.Muted);
            }), false);
            Value = next;
            return true;
        }
        catch (Exception e) when (GameRecord.Recoverable(e)) { return false; }
    }
}
