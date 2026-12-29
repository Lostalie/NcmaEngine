namespace Ncma.Game.Network;

internal readonly record struct LoopbackFrame(ulong Epoch, ulong Tick, float Authority, float Observer,
    long Applied, long Snapshots);

internal sealed class LoopbackPair : IDisposable
{
    internal readonly LoopbackTransport Commands = new(), Snapshots = new();
    internal readonly NetworkSession Server = new(WireKind.Input), Client = new(WireKind.Position);
    private readonly NetworkSync authority, observer;
    private readonly int owner = Environment.CurrentManagedThreadId;
    private ulong sent, published;
    private bool closed, stopping, faulted;
    internal Guid AuthorityWorld { get; }
    internal Guid ObserverWorld { get; }
    internal Guid AuthoritySession { get; }
    internal Guid ObserverSession { get; }
    internal ulong Epoch { get; private set; }
    internal LoopbackFrame Frame { get; private set; }
    internal int Mappings => (authority.Mapped ? 1 : 0) + (observer.Mapped ? 1 : 0);
    internal int Endpoints => (Commands.Connected ? 1 : 0) + (Snapshots.Connected ? 1 : 0);
    internal bool Closed => closed;
    internal bool Connected => !closed && !stopping && !faulted && Endpoints == 2;

    internal LoopbackPair(float start = 0)
    {
        if (!float.IsFinite(start) || Math.Abs(start) > 4.8f) throw new ArgumentOutOfRangeException(nameof(start));
        authority = new("Authority", start, false);
        try
        {
            observer = new("Observer", start, true);
            AuthorityWorld = authority.WorldId;
            ObserverWorld = observer.WorldId;
            AuthoritySession = authority.SessionId;
            ObserverSession = observer.SessionId;
            Frame = new(0,0,start,start,0,0);
            Connect();
        }
        catch { observer?.Dispose(); authority.Dispose(); throw; }
    }

    private void Verify()
    {
        if (owner != Environment.CurrentManagedThreadId) throw new InvalidOperationException("network_owner_thread");
    }

    internal void Connect(ushort version = WirePacket.Version)
    {
        Verify();
        if (stopping || closed || faulted || Connected) throw new InvalidOperationException("network_connect_state");
        ulong epoch = checked(Epoch + 1);
        try
        {
            Server.Open(epoch, version);
            Client.Open(epoch, version);
            authority.Bind(epoch);
            observer.Bind(epoch);
            Commands.Connect();
            Snapshots.Connect();
            Epoch = epoch;
            sent = published = 0;
            Frame = Frame with { Epoch = epoch };
        }
        catch { Disconnect(); throw; }
    }

    internal void Disconnect()
    {
        Verify();
        observer.Unbind();
        authority.Unbind();
        Client.Close();
        Server.Close();
        Snapshots.Close();
        Commands.Close();
    }

    internal WirePacket Input(float axis, ulong target)
    {
        Verify();
        if (!Connected) throw new InvalidOperationException("network_disconnected");
        return new(WireKind.Input, NetworkSession.Observer, Epoch, checked(++sent), target, NetworkSession.Actor, axis);
    }

    internal Delivery Submit(WirePacket packet, ulong deliverAt = 0, bool drop = false)
    {
        Verify();
        Span<byte> bytes = stackalloc byte[WirePacket.Size];
        packet.Write(bytes);
        return Commands.Send(bytes, deliverAt, drop);
    }

    internal LoopbackFrame Move(int axis, bool duplicate = false)
    {
        if (axis is < -1 or > 1) throw new ArgumentOutOfRangeException(nameof(axis));
        var packet = Input(axis, checked(Frame.Tick + 1));
        if (Submit(packet) != Delivery.Queued || duplicate && Submit(packet) != Delivery.Queued)
            throw new InvalidOperationException("network_backpressure");
        return Step();
    }

    internal LoopbackFrame Step(bool dropSnapshot = false)
    {
        Verify();
        if (!Connected) throw new InvalidOperationException("network_disconnected");
        ulong tick = checked(Frame.Tick + 1);
        try
        {
            bool input = Server.Drain(Commands, tick, out float axis);
            authority.Advance(Epoch, tick, input, axis);
            // Only a committed position can leave the simulation.
            float committed = authority.X;
            var packet = new WirePacket(WireKind.Position, NetworkSession.Authority, Epoch, checked(++published),
                tick, NetworkSession.Actor, committed);
            Span<byte> bytes = stackalloc byte[WirePacket.Size];
            packet.Write(bytes);
            if (Snapshots.Send(bytes, tick, dropSnapshot) is not (Delivery.Queued or Delivery.Dropped))
                throw new InvalidOperationException("network_snapshot_backpressure");
            bool position = Client.Drain(Snapshots, tick, out float x);
            observer.Advance(Epoch, tick, position, x);
            return Frame = new(Epoch, tick, committed, observer.X,
                Frame.Applied + (input ? 1 : 0), Frame.Snapshots + (position ? 1 : 0));
        }
        catch
        {
            faulted = true;
            Disconnect();
            throw;
        }
    }

    public void Dispose()
    {
        Verify();
        if (closed) return;
        stopping = true;
        Disconnect();
        observer.Dispose();
        authority.Dispose();
        closed = true;
    }
}
