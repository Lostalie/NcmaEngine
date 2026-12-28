using System.Buffers.Binary;

namespace Ncma.Application;

// Small resident cues only. Both the cooker and the standalone host use the same
// decoder; stream/music sources need a separate contract, not a longer WAV budget.
public sealed class GameWave
{
    public const int MaxBytes = 4 * 1024 * 1024;
    public const int MaxTotal = 64 * 1024 * 1024;
    public int SampleRate { get; }
    public int Channels { get; }
    public ReadOnlyMemory<byte> Samples { get; }
    private GameWave(int rate, int channels, ReadOnlySpan<byte> data)
        => (SampleRate, Channels, Samples) = (rate, channels, data.ToArray());

    public static GameWave Decode(ReadOnlySpan<byte> wav)
    {
        static ushort U16(ReadOnlySpan<byte> bytes) => BinaryPrimitives.ReadUInt16LittleEndian(bytes);
        static int I32(ReadOnlySpan<byte> bytes) => BinaryPrimitives.ReadInt32LittleEndian(bytes);
        if (wav.Length is < 44 or > MaxBytes || !wav[..4].SequenceEqual("RIFF"u8) ||
            I32(wav[4..]) != wav.Length - 8 || !wav[8..12].SequenceEqual("WAVE"u8))
            throw new InvalidDataException("game_wave_header");
        int channels = 0, rate = 0;
        ReadOnlySpan<byte> data = default;
        for (int pos = 12; pos < wav.Length;)
        {
            if (wav.Length - pos < 8) throw new InvalidDataException("game_wave_chunk");
            var tag = wav.Slice(pos, 4);
            int size = I32(wav[(pos + 4)..]);
            pos += 8;
            if (size < 0 || size > wav.Length - pos || size + (size & 1) > wav.Length - pos)
                throw new InvalidDataException("game_wave_size");
            var bytes = wav.Slice(pos, size);
            if (tag.SequenceEqual("fmt "u8))
            {
                if (channels != 0 || size is not (16 or 18) || U16(bytes) != 1 ||
                    size == 18 && U16(bytes[16..]) != 0)
                    throw new InvalidDataException("game_wave_format");
                channels = U16(bytes[2..]);
                rate = I32(bytes[4..]);
                if (channels is not (1 or 2) || rate is < 8000 or > 48000 || U16(bytes[14..]) != 16 ||
                    U16(bytes[12..]) != 2 * channels || I32(bytes[8..]) != 2 * channels * rate)
                    throw new InvalidDataException("game_wave_pcm16");
            }
            else if (tag.SequenceEqual("data"u8))
            {
                if (channels == 0 || !data.IsEmpty || bytes.IsEmpty || size % (2 * channels) != 0 ||
                    size > 10 * 2 * channels * rate)
                    throw new InvalidDataException("game_wave_data");
                data = bytes;
            }
            pos += size + (size & 1);
        }
        return !data.IsEmpty ? new(rate, channels, data) : throw new InvalidDataException("game_wave_empty");
    }
}
