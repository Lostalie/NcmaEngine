using System.Buffers.Binary;

namespace Ncma.Game.Network;

internal enum WireKind : byte { Input = 1, Position = 2 }
internal enum Rejection { Protocol, Connection, Authority, Sequence, Tick, Rate, Value, DuplicateTick }

// One fixed-width protocol. Only the application-level network ID and X are
// sent. Neither ECS handles nor the serialization of a component are on wire.
internal readonly record struct WirePacket(WireKind Kind, uint Sender, ulong Epoch, ulong Sequence, ulong Tick,
    uint NetworkId, float Value)
{
    internal const ushort Version = 1;
    internal const int Size = 40;

    internal void Write(Span<byte> bytes)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, Version);
        bytes[2] = (byte)Kind;
        bytes[3] = Size;
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[4..], Sender);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[8..], Epoch);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[16..], Sequence);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[24..], Tick);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[32..], NetworkId);
        BinaryPrimitives.WriteSingleLittleEndian(bytes[36..], Value);
    }

    internal static bool TryRead(ReadOnlySpan<byte> bytes, out WirePacket packet)
    {
        packet = default;
        if (bytes.Length != Size || bytes[3] != Size || BinaryPrimitives.ReadUInt16LittleEndian(bytes) != Version)
            return false;
        packet = new((WireKind)bytes[2], BinaryPrimitives.ReadUInt32LittleEndian(bytes[4..]),
            BinaryPrimitives.ReadUInt64LittleEndian(bytes[8..]), BinaryPrimitives.ReadUInt64LittleEndian(bytes[16..]),
            BinaryPrimitives.ReadUInt64LittleEndian(bytes[24..]), BinaryPrimitives.ReadUInt32LittleEndian(bytes[32..]),
            BinaryPrimitives.ReadSingleLittleEndian(bytes[36..]));
        return true;
    }
}

// Per-connection sequence window. The observer sends one axis per target tick.
// A late snapshot cannot rewind the observer, and a second input never replaces
// an already accepted command. Authentication is local endpoint ownership only.
internal sealed class NetworkSession(WireKind expected)
{
    internal const uint Observer = 1, Authority = 2, Actor = 101;
    internal const int Horizon = 8, MaxPerStep = 16;
    private readonly long[] rejects = new long[8];
    private readonly WirePacket[] pending = new WirePacket[Horizon];
    private ulong highest, seen;
    internal ulong Epoch { get; private set; }
    internal long Accepted { get; private set; }
    internal long Rejected(Rejection kind) => rejects[(int)kind];
    internal long RejectedCount { get; private set; }

    internal void Open(ulong epoch, ushort peerVersion)
    {
        if (Epoch != 0 || epoch == 0 || peerVersion != WirePacket.Version)
            throw new InvalidOperationException("network_handshake_failed");
        Epoch = epoch;
    }

    private void Reject(Rejection kind) { rejects[(int)kind]++; RejectedCount++; }

    internal bool Drain(LoopbackTransport inbox, ulong tick, out float value)
    {
        value = 0;
        if (Epoch == 0) return false;
        Span<byte> bytes = stackalloc byte[LoopbackTransport.MaxBytes];
        int length;
        for (int i = 0; (length = inbox.Receive(tick, bytes)) > 0; i++)
        {
            if (i >= MaxPerStep) { Reject(Rejection.Rate); continue; }
            if (!WirePacket.TryRead(bytes[..length], out var p) || p.Kind != expected)
            { Reject(Rejection.Protocol); continue; }
            if (p.Epoch != Epoch) { Reject(Rejection.Connection); continue; }
            if (p.NetworkId != Actor || p.Sender != (expected == WireKind.Input ? Observer : Authority))
            { Reject(Rejection.Authority); continue; }
            if (!float.IsFinite(p.Value) || (expected == WireKind.Input ? p.Value is not (-1 or 0 or 1) : Math.Abs(p.Value) > 5))
            { Reject(Rejection.Value); continue; }
            if (p.Tick < tick || p.Tick - tick >= Horizon || (expected == WireKind.Position && p.Tick != tick))
            { Reject(Rejection.Tick); continue; }
            if (p.Sequence == 0 || (p.Sequence <= highest && (highest - p.Sequence >= 64 ||
                (seen & (1UL << (int)(highest - p.Sequence))) != 0)))
            { Reject(Rejection.Sequence); continue; }
            int slot = (int)(p.Tick % Horizon);
            if (pending[slot].Epoch != 0) { Reject(Rejection.DuplicateTick); continue; }
            if (p.Sequence > highest)
            {
                ulong skip = p.Sequence - highest;
                seen = skip >= 64 ? 0 : seen << (int)skip;
                highest = p.Sequence;
            }
            seen |= 1UL << (int)(highest - p.Sequence);
            pending[slot] = p;
            Accepted++;
        }
        int current = (int)(tick % Horizon);
        if (pending[current].Epoch != Epoch || pending[current].Tick != tick) return false;
        value = pending[current].Value;
        pending[current] = default;
        return true;
    }

    internal void Close()
    {
        Array.Clear(pending);
        Epoch = highest = seen = 0;
    }
}
