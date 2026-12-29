namespace Ncma.Game.Network;

internal enum Delivery { Queued, Backpressure, Oversize, Disconnected, Dropped }

// One bounded in-memory inbox per peer. No socket, worker or cross-World
// reference. The receiving side owns a copy even when delivery is delayed.
internal sealed class LoopbackTransport
{
    internal const int Capacity = 32, MaxBytes = 64;
    private readonly byte[] storage = new byte[MaxBytes * Capacity];
    private readonly int[] lengths = new int[Capacity];
    private readonly ulong[] ready = new ulong[Capacity];
    private int cursor;
    internal int Count { get; private set; }
    internal int Peak { get; private set; }
    internal long BytesCopied { get; private set; }
    internal long Full { get; private set; }
    internal long Lost { get; private set; }
    internal long Malformed { get; private set; }
    internal bool Connected { get; private set; }

    internal void Connect()
    {
        if (Connected) throw new InvalidOperationException("network_already_connected");
        Connected = true;
    }

    internal Delivery Send(ReadOnlySpan<byte> payload, ulong deliverAt, bool simulateLoss = false)
    {
        if (!Connected) return Delivery.Disconnected;
        if (payload.Length is 0 or > MaxBytes) { Malformed++; return Delivery.Oversize; }
        if (simulateLoss) { Lost++; return Delivery.Dropped; }
        if (Count == Capacity) { Full++; return Delivery.Backpressure; }
        int slot = cursor;
        while (lengths[slot] != 0) slot = (slot + 1) % Capacity;
        payload.CopyTo(storage.AsSpan(slot * MaxBytes, payload.Length));
        BytesCopied += payload.Length;
        ready[slot] = deliverAt;
        lengths[slot] = payload.Length;
        cursor = (slot + 1) % Capacity;
        Count++;
        Peak = Math.Max(Peak, Count);
        return Delivery.Queued;
    }

    internal int Receive(ulong tick, Span<byte> target)
    {
        if (Count == 0 || !Connected) return 0;
        // Bounded scan lets a ready datagram pass a delayed one.
        for (int i = 0; i < Capacity; i++)
        {
            int slot = (cursor + i) % Capacity;
            int count = lengths[slot];
            if (count == 0 || ready[slot] > tick) continue;
            storage.AsSpan(slot * MaxBytes, count).CopyTo(target);
            BytesCopied += count;
            lengths[slot] = 0;
            Count--;
            return count;
        }
        return 0;
    }

    internal void Close()
    {
        Lost += Count;
        Connected = false;
        Array.Clear(storage);
        Array.Clear(lengths);
        Array.Clear(ready);
        cursor = Count = 0;
    }
}
