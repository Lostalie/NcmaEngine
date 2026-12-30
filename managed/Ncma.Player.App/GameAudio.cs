using System.Runtime.InteropServices;
using System.Buffers.Binary;
using Ncma.Application;

namespace Ncma.Player.App;

// WinMM accepts a pointer to the header as well as to the samples. Both must
// stay at fixed addresses until unprepare succeeds, including on reset/close.
internal sealed class GameAudio : IDisposable
{
    private const int VoiceCount = 8;
    private readonly Voice[] voices = Enumerable.Range(0, VoiceCount).Select(_ => new Voice()).ToArray();
    private long order;
    internal long Played { get; private set; }
    internal long Dropped { get; private set; }

    internal long Unavailable { get; private set; }
    internal long Effects { get; private set; }
    internal long Interface { get; private set; }

    internal static void Scale(ReadOnlySpan<byte> original, Span<byte> output, int gain)
    {
        if (gain is < 0 or > 10000 || (original.Length & 1) != 0 || output.Length < original.Length)
            throw new ArgumentException("game_audio_gain");
        for (int i = 0; i < original.Length; i += 2)
        {
            int sample = BinaryPrimitives.ReadInt16LittleEndian(original[i..]);
            BinaryPrimitives.WriteInt16LittleEndian(output[i..], (short)(sample * gain / 10000));
        }
    }

    public void Play(GameWave wave, CuePriority priority, CueGroup group = CueGroup.Effects, int gain = 10000)
    {
        if (gain == 0) return;
        Voice? victim = null;
        foreach (var v in voices)
        {
            if (!v.Active) { victim = v; break; }
            if (v.Priority <= priority && (victim == null || v.Priority < victim.Priority ||
                v.Priority == victim.Priority && v.Order < victim.Order)) victim = v;
        }
        if (victim == null) { Dropped++; return; }
        if (victim.Active) { victim.Stop(); Dropped++; }
        if (!victim.Play(wave, priority, ++order, group, gain)) { Unavailable++; return; }
        Played++;
        if (group == CueGroup.Interface) Interface++; else Effects++;
    }

    public void Reclaim()
    {
        foreach (var v in voices) v.Reclaim();
    }

    public void Pause(bool paused, bool suspended = false)
    {
        foreach (var v in voices) v.Pause(suspended || paused && v.Group == CueGroup.Effects);
    }

    public void Dispose()
    {
        Exception? first = null;
        foreach (var v in voices)
            try { v.Stop(); } catch (Exception e) { first ??= e; }
        if (first != null) throw first;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        internal ushort Format, Channels;
        internal uint Rate, BytesPerSecond;
        internal ushort BlockAlign, Bits, Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        internal nint Data;
        internal uint Length, Recorded;
        internal nuint User;
        internal uint Flags, Loops;
        internal nint Next;
        internal nuint Reserved;
    }

    private sealed class Voice
    {
        private static readonly uint Size = checked((uint)Marshal.SizeOf<WaveHeader>());
        private nint device, header;
        private GCHandle samples;
        private bool prepared, pinned;
        internal bool Active => device != 0;
        internal CuePriority Priority { get; private set; }
        internal long Order { get; private set; }

        internal CueGroup Group { get; private set; }
        private byte[]? scaled;
        internal bool Play(GameWave cue, CuePriority priority, long order, CueGroup group, int gain)
        {
            uint rate = (uint)cue.SampleRate;
            ushort stride = (ushort)(cue.Channels * 2);
            var format = new WaveFormat { Format = 1, Channels = (ushort)cue.Channels, Rate = rate,
                BytesPerSecond = rate * stride, BlockAlign = stride, Bits = 16 };
            if (waveOutOpen(out nint output, uint.MaxValue, ref format, 0, 0, 0) != 0) return false;
            Group = group;
            device = output;
            Priority = priority;
            Order = order;
            try
            {
                if (!MemoryMarshal.TryGetArray(cue.Samples, out var slice) || slice.Array is null || slice.Offset != 0)
                    throw new InvalidOperationException("game_audio_storage");
                byte[] pcm = slice.Array;
                if (gain != 10000)
                {
                    if (scaled == null || scaled.Length < slice.Count) scaled = new byte[slice.Count];
                    Scale(slice.AsSpan(), scaled, gain);
                    pcm = scaled;
                }
                samples = GCHandle.Alloc(pcm, GCHandleType.Pinned);
                pinned = true;
                header = Marshal.AllocHGlobal((int)Size);
                Marshal.StructureToPtr(new WaveHeader { Data = samples.AddrOfPinnedObject(), Length = (uint)cue.Samples.Length }, header, false);
                Check(waveOutPrepareHeader(device, header, Size));
                prepared = true;
                Check(waveOutWrite(device, header, Size));
                return true;
            }
            catch { Stop(); throw; }
        }

        internal void Pause(bool paused)
        {
            if (Active) Check(paused ? waveOutPause(device) : waveOutRestart(device));
        }

        internal void Reclaim()
        {
            if (prepared && (Marshal.PtrToStructure<WaveHeader>(header).Flags & 1) != 0) Stop();
        }

        internal void Stop()
        {
            if (prepared)
            {
                Check(waveOutReset(device));
                Check(waveOutUnprepareHeader(device, header, Size));
                prepared = false;
            }
            if (header != 0) { Marshal.FreeHGlobal(header); header = 0; }
            if (pinned) { samples.Free(); pinned = false; }
            if (Active) { Check(waveOutClose(device)); device = 0; }
        }
    }

    private static void Check(uint result)
    {
        if (result != 0) throw new IOException("game_audio_device_" + result);
    }

    [DllImport("winmm.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint waveOutOpen(out nint device, uint id, ref WaveFormat format, nint callback, nint instance, uint flags);

    [DllImport("winmm.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint waveOutPrepareHeader(nint device, nint header, uint size);

    [DllImport("winmm.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint waveOutWrite(nint device, nint header, uint size);

    [DllImport("winmm.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint waveOutUnprepareHeader(nint device, nint header, uint size);

    [DllImport("winmm.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint waveOutPause(nint device);

    [DllImport("winmm.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint waveOutRestart(nint device);

    [DllImport("winmm.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint waveOutReset(nint device);

    [DllImport("winmm.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint waveOutClose(nint device);
}
