using Ncma.Extensions.Hosting;
using Ncma.Gameplay;
using Ncma.Physics;

namespace Ncma.Export.Physics;

// One native module shared by the two selected extensions. No ECS/world references here.
// Play performs its managed preflight BEFORE entering the irreversible solver phase.
internal sealed class SolverPair : ICoupledStepParticipant
{
    private readonly string root;
    private readonly PhysicsSolvers solvers;
    private Box2D[] boxes2;
    private Box3D[] boxes3;
    internal Solver? Two { get; }
    internal Solver? Three { get; }
    internal PhysicsService? Service { get; private set; }
    internal ulong CommittedSteps { get; private set; }
    internal bool Valid { get; private set; }

    internal SolverPair(RuntimePhysicsPlan plan, string root, Box2D[] boxes2, Box3D[] boxes3)
    {
        this.root = root;
        this.boxes2 = boxes2;
        this.boxes3 = boxes3;
        if (plan.Box2D) { solvers |= PhysicsSolvers.Box2D; Two = new(this, PhysicsSimulationSettings.TwoD); }
        if (plan.Jolt) { solvers |= PhysicsSolvers.Jolt; Three = new(this, PhysicsSimulationSettings.ThreeD); }
    }

    internal sealed class Solver(SolverPair owner, PhysicsSimulationSettings settings) : IManagedExtension
    {
        internal PhysicsSimulation? World { get; private set; }

        public void Start(ExtensionAccess access)
        {
            owner.Service ??= new PhysicsService(owner.root, owner.solvers);
            var module = owner.Service.Inspect();
            if (!module.ModuleLoaded || module.AbiMajor != RuntimePhysicsPlan.AbiMajor ||
                module.AbiMinor != RuntimePhysicsPlan.AbiMinor)
                throw new InvalidOperationException("physics_preview_abi");
            // Publish ownership before body creation so even partial startup can be closed.
            World = owner.Service.CreateWorld(settings);
            if (settings.Dimension == PhysicsDimension.Two && owner.boxes2.Length != 0)
            {
                World.CreateBoxes2D(owner.boxes2, new PhysicsBodyReference[owner.boxes2.Length]);
                owner.boxes2 = [];
            }
            if (settings.Dimension == PhysicsDimension.Three && owner.boxes3.Length != 0)
            {
                World.CreateBoxes3D(owner.boxes3, new PhysicsBodyReference[owner.boxes3.Length]);
                owner.boxes3 = [];
            }
            World.Resume();
        }

        public void Dispose()
        {
            World?.Dispose();
            World = null;
            if (owner.Two?.World is null && owner.Three?.World is null)
            {
                owner.Service?.Dispose();
                owner.Service = null;
            }
        }
    }

    public void Start()
    {
        if (Service?.Inspect().ActiveSolvers != solvers) throw new InvalidOperationException("physics_activation_incomplete");
        Valid = true;
    }

    public void BeginStep() => Valid = false;
    public void Preflight()
    {
        if (CommittedSteps == ulong.MaxValue ||
            (Two is not null && Two.World?.State != PhysicsSimulationState.Running) ||
            (Three is not null && Three.World?.State != PhysicsSimulationState.Running))
            throw new InvalidOperationException("physics_step_unavailable");
    }

    public void ExecuteAndStage()
    {
        ulong next = CommittedSteps + 1;
        if (Two is not null && Two.World!.Step() != next ||
            Three is not null && Three.World!.Step() != next)
            throw new InvalidOperationException("physics_sequence_mismatch");
    }

    public void Committed() { ++CommittedSteps; Valid = true; }
    public void Faulted() => Valid = false;
    public void Stop() => Valid = false; // Extension group owns reverse-order teardown after Play drains.
    public void RebuildStartup() => throw new InvalidOperationException("Recompose the physics target before restarting.");
}
