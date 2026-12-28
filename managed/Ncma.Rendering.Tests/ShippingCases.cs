using System.Security.Cryptography;
using Ncma.Application;
using Ncma.Assets;
using Ncma.Player.App;
using Ncma.Scene;

internal static class ShippingCases
{
    private static string Hash(byte[] raw) => Convert.ToHexString(SHA256.HashData(raw));
    private static void Check(bool ok) { if (!ok) throw new InvalidOperationException("Shipping invariant"); }
    private static void Reject<T>(Action invoke) where T : Exception
    {
        try { invoke(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    internal static int Run(string parent)
    {
        string root = Directory.CreateDirectory(Path.Combine(parent, "发布 验证 " + Guid.NewGuid().ToString("N"))).FullName;
        var cases = new CaseHarness("M9 standalone contracts");
        var game = new GameIdentity(Guid.NewGuid(), "release", new string('A', 64), "试运行", "1.2.3", "game", "Release", "FrameworkDependent");
        cases.Case("pause attribution uses preceding state and counts overlapping causes once", () =>
        {
            var span = new GamePauseTimes();
            span.Observe(0, false, false, false, false, false);
            span.Observe(10, true, true, true, false, false);
            span.Observe(20, true, false, true, true, false);
            span.Observe(30, false, false, false, false, false);
            span.Observe(40, true, false, false, false, true);
            span.Observe(50, true, true, false, false, true);
            Check(span.Summary() == new GamePauseSummary(2, 100, 20, 50, 30, 50, true, true, false, false, true));
            span.Observe(60, false, false, false, false, false);
            Check(span.Summary() == new GamePauseSummary(2, 160, 80, 50, 30, 110, false, false, false, false, false));
        });
        cases.Case("absent reads do not create user data; non-directories still fail", () =>
        {
            var store = new GameStorage(game with { ProjectId = Guid.NewGuid() }, root);
            string data = Directory.GetParent(Path.GetDirectoryName(store.Report)!)!.FullName;
            Check(!store.Muted && store.Load(31) is null);
            Reject<ArgumentOutOfRangeException>(() => store.Load(-1));
            Reject<ArgumentOutOfRangeException>(() => store.Save(32, []));
            Check(Directory.EnumerateFileSystemEntries(data).Single() == Path.Combine(data, "Logs"));
            foreach (string folder in new[] { "Settings", "Saves" })
                using (File.Open(Path.Combine(data, folder), FileMode.CreateNew, FileAccess.Write)) { }
            Reject<InvalidDataException>(() => _ = store.Muted);
            Reject<InvalidDataException>(() => store.Load(0));
        });
        cases.Case("slot revision, settings, channel split and corruption", () =>
        {
            var store = new GameStorage(game, root);
            Check(store.Load(0) == null && !store.Muted);
            store.Save(0, [1, 2]);
            store.Save(0, [2, 3]);
            store.Save(0, [4]);
            store.Muted = true;
            var again = new GameStorage(game with { Purpose = "LowSpec", ProfileId = "low" }, root);
            Check(again.Muted && again.Load(0)!.SequenceEqual(new byte[] { 4 }));
            Check(new GameStorage(game with { Purpose = "Demo", DataSlot = "demo" }, root).Load(0) == null);
            Reject<ArgumentOutOfRangeException>(() => store.Load(32));
            Reject<ArgumentOutOfRangeException>(() => store.Save(1, new byte[GameStorage.MaxSave + 1]));
            string slot = Directory.GetFiles(root, "slot-00.sav", SearchOption.AllDirectories).Single();
            Check(File.ReadAllBytes(slot + ".previous")[32..].SequenceEqual(new byte[] { 2, 3 }));
            File.WriteAllBytes(slot, new byte[33]);
            Reject<IOException>(() => store.Load(0));
        });
        cases.Case("bounded PCM / no device needed", () =>
        {
            var wave = Convert.FromHexString("524946462600000057415645666D74201000000001000100401F0000803E00000200100064617461020000000000");
            Check(GameWave.Decode(wave) is { SampleRate: 8000, Channels: 1, Samples.Length: 2 });
            Reject<InvalidDataException>(() => GameWave.Decode(wave[..^1]));
            wave[20] = 3;
            Reject<InvalidDataException>(() => GameWave.Decode(wave));
            wave[20] = 1;
            wave[40] = 255;
            Reject<InvalidDataException>(() => GameWave.Decode(wave));
        });
        cases.Case("failed frame discards queue and unknown cue fails", () =>
        {
            var store = new GameStorage(game, root);
            using (var s = new GameServices(store, [], (_, _) => throw new Exception()))
            {
                s.Save(1, [7]);
                Reject<KeyNotFoundException>(() => s.PlayCue("missing", Ncma.CuePriority.Action));
                Check(s.Load(1) is [7] && store.Load(1) == null);
            }
            Check(store.Load(1) == null);
            using var ready = new GameServices(store, [], (_, _) => throw new Exception());
            ready.Save(1, [9]);
            ready.Commit();
            Check(store.Load(1) is [9] && ready.SavesCommitted == 1);
        });
        cases.Case("sealed startup is independent of authoring and rejects drift", () =>
        {
            string folder = Directory.CreateDirectory(Path.Combine(root, "standalone")).FullName;
            string Put(string name, byte[] bytes)
            {
                string file = Path.Combine(folder, name);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                using var output = File.Open(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                output.Write(bytes);
                return Hash(bytes);
            }
            var document = new SceneDocument();
            document.CreateObject("无作者文件");
            var image = document.BakeRuntime(document.Revision).Image;
            const string scene = "scenes/scene-000.ncruntime", shader = "assets/shaders/flat.ncshader";
            Put(scene, image.CopyBytes());
            Put("plugins/NcmaPlatform.dll", [0]);
            Put("plugins/NcmaRenderer.dll", [1]);
            // Identity/scene tests only. These sentinels never load as native code, shaders or packages.
            var content = new GameContent(1, game, new(800, 600, false, "Low", "Flat2D", null, null, 60), 0,
                [new(scene, image.ContentHash, 1)], [], Put("assets/packages.index", [2]),
                new ShaderPackageSelection(2, [new(shader, Put(shader, [3]), "Flat2D", false, false)]),
                null, null, false, false, [], []);
            Reject<InvalidDataException>(() => (content with { Jolt = true }).Encode());
            var link = new ShippingLink(Put(GameContent.FileName, content.Encode()),
                [typeof(PlayerRunner).Assembly], [global::NcmaPlayer.Generated.ComponentModule.Module]);
            var seal = GamePayload.Seal(folder, game.ProjectId, game.ProfileId, game.PlanHash, []);
            Reject<InvalidDataException>(() => new GameLaunch(folder, link with { ContentHash = new string('D', 64) }, root));
            using var launch = new GameLaunch(folder, link, root);
            using var catalog = new Ncma.Scripting.ScriptCatalogService();
            launch.Link(catalog);
            Check(launch.Baked.Image.ContentHash == image.ContentHash && launch.Options.Project == null &&
                double.IsPositiveInfinity(launch.Options.MaxRuntimeSeconds) && launch.Options.Ticks == null);
            File.WriteAllBytes(Path.Combine(folder, scene), [1]);
            Reject<InvalidDataException>(() => GamePayload.Verify(folder, identity: seal.Identity));
        });
        return cases.Finish();
    }
}
