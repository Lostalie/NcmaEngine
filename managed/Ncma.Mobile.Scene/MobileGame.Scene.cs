using Ncma.Animation.Native;
using Ncma.Assets.Runtime;
using Ncma.Characters;
using Ncma.Gameplay;
using Ncma.Physics;
using Ncma.Rendering.Scene;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;

namespace Ncma.Mobile;

public sealed partial class MobileGame
{
    private readonly SceneDevice sceneDevice;

    // The package, physics module and numerical kernel outlive individual levels
    // and Android surfaces. No render worker calls back into gameplay.
    private sealed class SceneDevice : IDisposable
    {
        internal readonly RuntimeAssetSnapshot Package;
        internal readonly PhysicsService Physics;
        internal readonly PoseKernel Poses;
        internal Action<string>? Launch;
        internal SceneDevice(byte[] bytes, Guid project, string hash, string libraries, string poseHash, Action<string>? launch)
        {
            Launch=launch;
            Package = RuntimeAssetPackage.PrepareMemory(bytes, project, hash);
            try
            {
                launch?.Invoke("package");
                Physics = new(libraries, PhysicsSolvers.Jolt, characterSupport:true);
                string filename=OperatingSystem.IsAndroid() ? "libNcmaAnimationKernel.so" : "NcmaAnimationKernel.dll";
                try { Poses = new(Path.Combine(libraries,filename), poseHash); }
                catch { Physics.Dispose(); throw; }
            }
            catch { Package.Dispose(); throw; }
        }
        public void Dispose()
        {
            Poses.Dispose();
            Physics.Dispose();
            Package.Dispose();
        }
    }

    internal static MobileGame OpenScene(Func<string,byte[]> asset, string identity, string applicationId, int version,
        string storageRoot, Func<string,Behaviour> create, Action<string,float> audio,
        string packageHash, string libraries, string poseHash, Action<string>? launch=null)
    {
        // Only cold metadata travels between threads. AssetManager, leases, kernels,
        // the World and every gameplay callback stay on the calling thread.
        var registration=Task.Run(static () => CompositionRegistry.Build(Ncma.Characters.Generated.ComponentModule.Module));
        FlatContent package;
        ComponentRegistry registry;
        try
        {
            package=ReadPackage(asset,identity,applicationId,version,FlatContent.SceneFormat);
            launch?.Invoke("content");
        }
        finally { registry=registration.GetAwaiter().GetResult(); }
        launch?.Invoke("registry");
        var reading=Task.Run(() => ReadLevels(package,registry));
        SceneDevice? device=null;
        try
        {
            Dictionary<string,RuntimeSceneImage> levels;
            try
            {
                device=new SceneDevice(asset("scene.ncpak"),package.Project,packageHash,libraries,poseHash,launch);
                launch?.Invoke("kernels");
            }
            finally { levels=reading.GetAwaiter().GetResult(); }
            var game=new MobileGame(package,storageRoot,create,audio,device,registry,levels);
            device.Launch=null;
            return game;
        }
        catch { device?.Dispose(); throw; }
    }

    partial void CloseDevice() => sceneDevice.Dispose();

    internal string SceneStatus => active.Status;
    internal ulong Hits => active.LandedHits;
    internal float? Health => active.Health;
    internal void PublishScene(SceneStream stream, int width, int height)
    {
        if (width<=0 || height<=0 || hidden || detached || disposed) return;
        active.Present(stream, (uint)width, (uint)height);
    }

    private sealed partial class Active : IControlledHealthSink, ICommittedCombatSink
    {
        private PreparedSceneAssetLease? assets;
        private ScenePlayRuntime? simulation;
        private SceneAnimationSession? animation;
        private ScenePresentation presentation = null!;
        private RuntimeSceneSnapshot startup = null!;
        private float pendingDamage;
        private ulong hitTick;
        private readonly HashSet<(Guid Actor,ulong Instance,Guid Target)> impacts = [];
        internal float Yaw;
        public ulong LandedHits { get; private set; }
        public float? Health { get; private set; }

        partial void PrepareScene()
        {
            startup=host.images[level.Id].CopySnapshot();
            using var source=host.sceneDevice.Package.AcquireLease();
            assets=SceneAssetPreparation.FromLease(startup,source);
            var world=Session.Scene.World;
            if (SpawnObject is { } anchor)
            {
                var point=world.Get<TransformData>(world.FindEntity(anchor));
                foreach (var obj in startup.Objects)
                {
                    var entity=world.FindEntity(obj.Id);
                    if (!world.Has<CharacterData>(entity) || !world.Get<CharacterData>(entity).Controlled) continue;
                    var body=world.Get<TransformData>(entity);
                    world.Set(entity,body with { Position=point.Position,Rotation=point.Rotation });
                }
            }
            // A purely static scene still owns a normal PlaySession and World.
            // Any behaviour or non-render component takes the full simulation path.
            bool staticScene=startup.Objects.All(o => o.Behaviours.Length==0 && o.Components.All(c =>
                c.TypeId is "ncma.transform" or StaticMeshData.TypeId or MaterialOverrideData.TypeId or
                    CameraData.TypeId or DirectionalLightData.TypeId or SceneShadowData.TypeId));
            if (!staticScene) simulation=ScenePlayRuntime.Compose(Session,host.sceneDevice.Physics,assets);
            host.sceneDevice.Launch?.Invoke("simulation");
        }

        partial void BindPresentation()
        {
            if (Session.State!=PlayState.Running) throw new InvalidOperationException(Session.Status.Fault?.Message ?? "android_scene_start");
            if (simulation!=null)
            {
                animation=new(Session.Scene.World,host.sceneDevice.Poses);
                animation.Prepare(assets!,startup,simulation.Characters,simulation.Animators);
                animation.Attach(Session);
                host.sceneDevice.Launch?.Invoke("animation");
            }
            presentation=new(Session,assets!,startup,animation);
        }

        internal void Present(SceneStream stream,uint width,uint height) =>
            presentation.Publish(stream,width,height,Yaw,host.generation);
        internal string Status => FormattableString.Invariant(
            $"{presentation.Status} health={Health} hits={LandedHits} yaw={Yaw:F3} tick={Session.Status.Tick}");

        public bool TakeDamage(float amount)
        {
            if (!ReferenceEquals(host.active,this) || !host.Playing || Health is not > 0 ||
                !float.IsFinite(amount) || amount<=0) return false;
            pendingDamage=Math.Min(Health.Value,pendingDamage+amount);
            return true;
        }
        float IControlledHealthSink.TakePendingDamage()
        {
            float result=pendingDamage;
            pendingDamage=0;
            return result;
        }
        void IControlledHealthSink.PublishHealth(float health) => Health=health;
        void ICommittedCombatSink.ObserveCommitted(ReadOnlySpan<CombatEvent> events)
        {
            foreach (ref readonly var hit in events)
            {
                if (hit.SessionId!=Session.SessionId || hit.WorldId!=Session.Scene.World.Identity ||
                    hit.Kind!=CombatEventKind.Hit || !float.IsFinite(hit.Damage) || hit.Damage<=0 || hit.Tick<hitTick)
                    continue;
                if (hit.Tick!=hitTick) { impacts.Clear(); hitTick=hit.Tick; }
                if (!impacts.Add((hit.Actor,hit.Instance,hit.Target))) continue;
                LandedHits++;
                PlayCue("impact",CuePriority.Critical);
            }
        }

        partial void ClosePresentation() => animation?.Dispose();
        partial void CloseScene()
        {
            // DetachCoupledParticipant needs a stopped, still-live session.
            // Disposing the session first leaves the next level on the old pause page.
            Session.Stop();
            simulation?.Dispose();
            assets?.Dispose();
        }
    }
}
