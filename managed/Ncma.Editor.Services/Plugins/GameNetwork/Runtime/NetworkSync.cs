using System.Buffers.Binary;
using Ncma.Gameplay;
using Ncma.Runtime;
using Ncma.Scene;

namespace Ncma.Game.Network;

// A trusted test scene per endpoint. The only state replicated is the X
// position. The transport and protocol never receive a live World reference.
internal sealed class NetworkSync : IDisposable
{
    private const string Command = "net.command";
    private readonly PlaySession play;
    private readonly ScheduleExecutor schedule;
    private readonly Guid actor;
    private readonly Entity entity;
    private Guid session;
    private ulong mapping;
    private bool stopped;
    internal Guid WorldId => play.Scene.World.Identity;
    internal Guid SessionId => play.SessionId;
    internal ulong Tick => play.Tick;
    internal float X => play.Scene.World.Get<TransformData>(entity).Position.X;
    internal bool Mapped => mapping != 0;

    internal NetworkSync(string name, float start, bool observer)
    {
        var components = CompositionRegistry.Build();
        var document = new SceneDocument(name, components);
        actor = document.CreateObject("Actor");
        document.SetComponent(actor, TransformData.Identity with { Position = new(start, 0, 0) });
        var scene = document.BakeRuntime(document.Revision).Image.Instantiate(components);
        entity = scene.World.FindEntity(actor);
        play = new(scene, FrameTimePolicy.Strict, advanceMode: PlayAdvanceMode.FixedSteps);
        try
        {
            var graph = ScheduleGraph.Compile(components,
                [new("net.apply", 0, ScheduleAffinity.OwnerThread,
                    [ScheduleAccess.Write<TransformData>(components), ScheduleAccess.Resource(Command, ScheduleAccessMode.Read)],
                    [], [])], [new(Command)]);
            schedule = new(scene.World, graph, [new("net.apply", context => Apply(context, actor, observer))],
                [ScheduleComponent.Of<TransformData>()], new Dictionary<string, byte[]> { [Command] = new byte[5] });
            play.ConfigureSchedule(schedule);
            play.Start(_ => throw new InvalidOperationException("network_lab_does_not_load_project_scripts"));
        }
        catch { play.Dispose(); schedule?.Dispose(); throw; }
    }

    private static void Apply(ScheduleContext context, Guid actor, bool observer)
    {
        Span<byte> command = stackalloc byte[5];
        if (context.ReadResource(Command, command) != command.Length) throw new InvalidDataException("network_command");
        if (command[0] == 0) return;
        float value = BinaryPrimitives.ReadSingleLittleEndian(command[1..]);
        int index = context.Find<TransformData>(actor);
        var transform = context.Read<TransformData>(index);
        var position = transform.Position;
        position.X = observer ? value : Math.Clamp(position.X + value * (float)(4 * context.FixedDeltaSeconds), -4.8f, 4.8f);
        context.Write(index, transform with { Position = position });
    }

    internal void Bind(ulong epoch)
    {
        if (epoch == 0 || stopped || Mapped || !play.Scene.World.TryFindEntity(actor, out var live) || live != entity)
            throw new InvalidOperationException("network_mapping_invalid");
        session = SessionId;
        mapping = epoch;
    }

    internal void Unbind() { session = Guid.Empty; mapping = 0; }

    internal void Advance(ulong epoch, ulong tick, bool received, float value)
    {
        if (!Mapped || mapping != epoch || session != SessionId || entity.WorldIdentity != WorldId ||
            tick != Tick + 1 || !play.Scene.World.TryFindEntity(actor, out var live) || live != entity)
            throw new InvalidOperationException("network_stale_entity");
        Span<byte> command = stackalloc byte[5];
        command[0] = received ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteSingleLittleEndian(command[1..], value);
        schedule.UpdateResource(Command, command);
        var result = play.AdvanceFixedStep();
        if (result.State != PlayState.Running || result.Tick != tick)
            throw new InvalidOperationException("network_step_failed " + result.Fault?.Code);
    }

    public void Dispose()
    {
        Unbind();
        if (!stopped)
        {
            play.Stop();
            play.Dispose();
            stopped = true;
        }
        schedule.Dispose();
    }
}
