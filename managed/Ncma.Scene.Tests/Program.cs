using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Ncma.Runtime;
using Ncma.Scene;

static void Check(bool value, string message = "Assertion failed") { if (!value) throw new Exception(message); }
static void Reject(Action action)
{
    try { action(); }
    catch (Exception e) when (e is ArgumentException or InvalidOperationException or JsonException or KeyNotFoundException or IOException or UnauthorizedAccessException) { return; }
    throw new Exception("Invalid operation accepted");
}
static ComponentRegistry Registry()
{
    var registry = global::Ncma.Runtime.CompositionRegistry.Build();
    registry.Register<Health>("game.health", 1, """{"type":"object","additionalProperties":false,"required":["points"],"properties":{"points":{"type":"integer"}}}""",
        value => value.Points >= 0 ? value : throw new ArgumentException("Negative health."));
    return registry;
}
static BehaviourBindingData Binding() => new(Guid.NewGuid(), "Not.Installed.Behaviour", false, [
    new("Float", ExportKind.Float, 0.25), new("Double", ExportKind.Double, 1e100),
    new("Integer", ExportKind.Integer, 23), new("Boolean", ExportKind.Boolean, 1)]);
static SceneDocument Populated()
{
    var doc = new SceneDocument("Scene", Registry());
    Guid logic = doc.CreateObject("Logic");
    doc.SetComponent(logic, new Health(100));
    Guid hero = doc.CreateObject("Hero"); doc.SetComponent(hero, TransformData.Identity);
    doc.SetBindings(logic, [Binding(), Binding()]);
    _ = doc.Revision; return doc;
}
static void AtomicReject(SceneDocument doc, SceneDocumentSnapshot snapshot)
{
    byte[] before = doc.CaptureBytes(); ulong rev = doc.Revision; Guid identity = doc.SessionId;
    Reject(() => doc.RestoreSnapshot(snapshot));
    Check(before.SequenceEqual(doc.CaptureBytes()) && rev == doc.Revision && identity == doc.SessionId, "Failed restore modified scene.");
}
static string AssetPath(string name)
{
    string? root = AppContext.BaseDirectory;
    while (root is not null && !File.Exists(Path.Combine(root, "Build.bat"))) root = Path.GetDirectoryName(root);
    if (root is null) throw new InvalidOperationException("Cannot locate test workspace.");
    string directory = Path.Combine(root, "out", "tests", "scene-document-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    return Path.Combine(directory, name);
}
var cases = new (string, Action)[]
{
    ("Independent managed document", () => {
        var assembly = typeof(SceneDocument).Assembly;
        Check(!assembly.GetReferencedAssemblies().Any(a => a.Name!.Contains("Python") || a.Name.StartsWith("Ncma.Managed")));
        Check(!assembly.GetTypes().SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance))
            .Any(m => m.GetCustomAttribute<DllImportAttribute>() is not null));
    }),
    ("All components/scripts/exports roundtrip and stable bytes", () => {
        var doc = Populated(); byte[] before = doc.CaptureBytes(); var snapshot = doc.CaptureSnapshot();
        doc.RestoreBytes(before);
        Check(before.SequenceEqual(doc.CaptureBytes()));
        Guid logic = snapshot.Objects[0].Id;
        Check(!doc.HasComponent<TransformData>(logic) && doc.GetComponent<Health>(logic).Points == 100 && doc.GetBindings(logic).Length == 2);
    }),
    ("Snapshot and binding copies never alias live data", () => {
        var doc = Populated(); byte[] before = doc.CaptureBytes(); var snapshot = doc.CaptureSnapshot();
        snapshot.Objects[0].Behaviours[0].Exports[0] = new("Broken", ExportKind.Boolean, 99);
        snapshot.Objects[0].Components[0] = snapshot.Objects[1].Components[0];
        var bindings = doc.GetBindings(snapshot.Objects[0].Id); bindings[0].Exports[0] = new("Broken", ExportKind.Boolean, 99);
        Check(before.SequenceEqual(doc.CaptureBytes()));
    }),
    ("Deleted UUID removes authoring metadata and increments revision", () => {
        var doc = Populated(); Guid obj = doc.GetObjectIds()[0]; ulong rev = doc.Revision;
        doc.DeleteObject(obj); Check(doc.Revision == rev + 1);
        var clone = new SceneDocument("Clone", Registry()); clone.RestoreBytes(doc.CaptureBytes());
        Check(clone.ObjectCount == 1);
    }),
    ("Bindings update revision without changing object UUIDs or components", () => {
        var doc = Populated(); Guid obj = doc.GetObjectIds()[0]; ulong rev = doc.Revision; var ids = doc.GetObjectIds(); var components = doc.GetComponents(obj);
        var bindings = doc.GetBindings(obj); bindings[0] = bindings[0] with { Enabled = true };
        doc.SetBindings(obj, bindings);
        Check(doc.Revision == rev + 1 && ids.SequenceEqual(doc.GetObjectIds()) && doc.GetObjectName(obj) == "Logic" && JsonSerializer.Serialize(components)==JsonSerializer.Serialize(doc.GetComponents(obj)));
    }),
    ("Restore increments once and invalidates the prior bake source revision", () => {
        var doc = Populated(); Guid obj = doc.GetObjectIds()[0]; var id = obj; ulong rev = doc.Revision;
        doc.RestoreSnapshot(doc.CaptureSnapshot(), rev);
        Check(doc.Revision == rev + 1 && doc.GetObjectName(id) == "Logic"); Reject(() => doc.BakeRuntime(rev));
    }),
    ("Expected revision rejects before mutation", () => {
        var doc = Populated(); byte[] before = doc.CaptureBytes();
        Reject(() => doc.RestoreSnapshot(doc.CaptureSnapshot(), doc.Revision + 1)); Check(before.SequenceEqual(doc.CaptureBytes()));
    }),
    ("Duplicate object/behaviour UUIDs rejected atomically", () => {
        var doc = Populated(); var s = doc.CaptureSnapshot();
        AtomicReject(doc, s with { Objects = [s.Objects[0], s.Objects[0]] });
        var item = s.Objects[0] with { Behaviours = [s.Objects[0].Behaviours[0], s.Objects[0].Behaviours[0]] };
        AtomicReject(doc, s with { Objects = [item] });
    }),
    ("Unknown and duplicate components rejected atomically", () => {
        var doc = Populated(); var s = doc.CaptureSnapshot(); var item = s.Objects[0];
        var c = item.Components[0];
        foreach (var invalid in new[] { c with { TypeId = "not.registered" }, c with { Version = 999 } })
            AtomicReject(doc, s with { Objects = [item with { Components = [invalid] }] });
        AtomicReject(doc, s with { Objects = [item with { Components = [c, c] }] });
    }),
    ("Invalid component data rejected atomically", () => {
        var doc = Populated(); var s = doc.CaptureSnapshot(); var c = s.Objects[0].Components[0];
        var bad = c with { Data = JsonSerializer.SerializeToElement(new { points = -1 }) };
        AtomicReject(doc, s with { Objects = [s.Objects[0] with { Components = [bad] }] });
    }),
    ("Invalid Export types/values/names rejected atomically", () => {
        var doc = Populated(); var s = doc.CaptureSnapshot(); var item = s.Objects[0]; var binding = item.Behaviours[0];
        foreach (var bad in new[] { new ExportData("X", ExportKind.Boolean, 2), new("X", ExportKind.Integer, 1.5),
            new("X", ExportKind.Float, double.MaxValue), new("X", (ExportKind)99, 0), new("", ExportKind.Double, 0) })
            AtomicReject(doc, s with { Objects = [item with { Behaviours = [binding with { Exports = [bad] }] }] });
        AtomicReject(doc, s with { Objects = [item with { Behaviours = [binding with { Exports = [binding.Exports[0], binding.Exports[0]] }] }] });
    }),
    ("Malformed/duplicate/unknown/missing JSON fields rejected", () => {
        var doc = Populated(); byte[] before = doc.CaptureBytes();
        foreach (var json in new[] { "{", "{\"version\":1,\"version\":1,\"name\":\"A\",\"objects\":[]}",
            "{\"version\":1,\"name\":\"A\",\"objects\":[],\"language\":0}", "{\"version\":1,\"objects\":[]}" })
            Reject(() => doc.RestoreBytes(Encoding.UTF8.GetBytes(json)));
        Check(before.SequenceEqual(doc.CaptureBytes()));
        Reject(() => doc.RestoreBytes(before.AsSpan(0, before.Length - 1)));
    }),
    ("Removed scene snapshots are rejected without compatibility conversion", () => {
        var doc = Populated(); byte[] before = doc.CaptureBytes();
        ulong revision = doc.Revision; Guid identity = doc.SessionId;
        Guid live = doc.GetObjectIds()[0];
        string id = live.ToString();
        var payloads = new[] {
            """{"version":6,"name":"Legacy","objects":[]}""",
            """{"version":1,"name":"Legacy","objects":[{"id":"OBJECT_ID","name":"Logic","language":0,"hasTransform":false,"transform":{},"bindings":[]}]}""".Replace("OBJECT_ID", id),
            """{"version":1,"name":"Legacy","objects":[{"id":"OBJECT_ID","name":"Logic","logicLanguage":0,"localTransform":{},"behaviours":[]}]}""".Replace("OBJECT_ID", id)
        };
        foreach (string payload in payloads) {
            Reject(() => doc.RestoreBytes(Encoding.UTF8.GetBytes(payload)));
            Check(before.SequenceEqual(doc.CaptureBytes()) && revision == doc.Revision && identity == doc.SessionId);
            Check(doc.GetObjectName(live) == "Logic"); // Failed legacy input preserves authoring UUIDs and revision.
        }
        var assembly = typeof(SceneDocument).Assembly;
        Check(assembly.GetType("Ncma.Scene.SceneSnapshotCodec") is null);
        Check(assembly.GetType("Ncma.Scene.SceneSnapshot") is null);
        Check(assembly.GetType("Ncma.Scene.LegacySceneAdapter") is null);
        Check(assembly.GetType("Ncma.Scene.SceneDocumentCodec") is not null);
    }),
    ("Snapshot bounds and version checks", () => {
        var doc = Populated(); AtomicReject(doc, doc.CaptureSnapshot() with { Version = 99 });
        Reject(() => doc.RestoreBytes(new byte[SceneDocumentCodec.MaxBytes + 1]));
        var s = doc.CaptureSnapshot();
        AtomicReject(doc, s with { Objects = Enumerable.Repeat(s.Objects[0], World.MaxObjects + 1).ToArray() });
    }),
    ("Bounded encoder rejects total size and oversized bindings before commit", () => {
        var doc = new SceneDocument(); Guid a = doc.CreateObject("A"); Guid b = doc.CreateObject("B");
        var properties = Enumerable.Range(0, 1024).Select(i => new ExportData(i.ToString() + new string('x', 120), ExportKind.Double, 1)).ToArray();
        var values = Enumerable.Range(0, 12).Select(_ => new BehaviourBindingData(Guid.NewGuid(), "Type", false, properties)).ToArray();
        doc.SetBindings(a, values);
        byte[] before = doc.CaptureBytes(); ulong rev = doc.Revision;
        var more = Enumerable.Range(0, 24).Select(_ => new BehaviourBindingData(Guid.NewGuid(), "Type", false, properties)).ToArray();
        Reject(() => doc.SetBindings(b, more));
        Check(before.SequenceEqual(doc.CaptureBytes()) && rev == doc.Revision);
    }),
    ("Validator-normalized payload and total document size stay bounded", () => {
        var registry = global::Ncma.Runtime.CompositionRegistry.Build();
        registry.Register<Label>("game.label", 1, """{"type":"object","additionalProperties":false,"required":["value"],"properties":{"value":{"type":"string"}}}""",
            _ => new Label(new string('x', 50000)));
        var doc = new SceneDocument("Bounded", registry);
        var properties = Enumerable.Range(0, 1024).Select(i => new ExportData(i.ToString() + new string('x', 120), ExportKind.Double, 1)).ToArray();
        var bindings = Enumerable.Range(0, 12).Select(_ => new BehaviourBindingData(Guid.NewGuid(), "Type", false, properties)).ToArray();
        var objects = Enumerable.Range(0, 70).Select(i => new SceneObjectData(Guid.NewGuid(), "A",
            [new ComponentSnapshot("game.label", 1, JsonSerializer.SerializeToElement(new { value = "small" }))],
            i == 0 ? bindings : [])).ToArray();
        AtomicReject(doc, new(1, "Bounded", objects)); // Component payloads alone fit, combined normalized document does not.
        var hugeRegistry = global::Ncma.Runtime.CompositionRegistry.Build();
        hugeRegistry.Register<Label>("game.label", 1, """{"type":"object","additionalProperties":false,"required":["value"],"properties":{"value":{"type":"string"}}}""",
            _ => new Label(new string('x', 70000)));
        var huge = new SceneDocument("Huge", hugeRegistry);
        AtomicReject(huge, new(1, "Huge", [objects[1]]));
    }),
    ("Bindings validation cannot partially mutate", () => {
        var doc = Populated(); byte[] before = doc.CaptureBytes(); ulong rev = doc.Revision; var s = doc.CaptureSnapshot();
        Reject(() => doc.SetBindings(s.Objects[0].Id, [s.Objects[0].Behaviours[0], s.Objects[0].Behaviours[0]]));
        Check(before.SequenceEqual(doc.CaptureBytes()) && rev == doc.Revision);
    }),
    ("Owner-thread access rejected", () => {
        var doc = Populated();
        Check(Task.Run(() => { try { _ = doc.CaptureBytes(); return false; } catch (InvalidOperationException) { return true; } }).GetAwaiter().GetResult());
    }),
    ("Restore validator cannot mutate authoring objects or document", () => {
        SceneDocument? doc = null; bool armed = false; int blocked = 0;
        var registry = global::Ncma.Runtime.CompositionRegistry.Build();
        registry.Register<Health>("game.health", 1, """{"type":"object","additionalProperties":false,"required":["points"],"properties":{"points":{"type":"integer"}}}""", value => {
            if (armed) {
                try { doc!.CreateObject("Reentrant"); } catch (InvalidOperationException) { blocked++; }
                try { doc!.SetBindings(doc.GetObjectIds()[0], []); } catch (InvalidOperationException) { blocked++; }
            }
            return value;
        });
        doc = new("Protected", registry); Guid obj = doc.CreateObject("Hero"); doc.SetComponent(obj, new Health(1));
        var snapshot = doc.CaptureSnapshot(); armed = true; doc.RestoreSnapshot(snapshot);
        Check(blocked == 2 && doc.ObjectCount == 1);
    }),
    ("Complete document assets preserve all registered components and bindings", () => {
        var doc = Populated(); byte[] before = doc.CaptureBytes();
        var path = AssetPath("Scene" + SceneDocumentFiles.Extension);
        SceneDocumentFiles.Save(doc, path);
        var clone = new SceneDocument("Clone", Registry()); SceneDocumentFiles.Load(clone, path);
        Check(before.SequenceEqual(File.ReadAllBytes(path)) && before.SequenceEqual(clone.CaptureBytes()));
        Check(clone.GetComponent<Health>(clone.GetObjectIds()[0]).Points == 100 && !clone.HasComponent<TransformData>(clone.GetObjectIds()[0]));
        clone.SetComponent(clone.GetObjectIds()[0], new Health(7)); SceneDocumentFiles.Save(clone, path);
        SceneDocumentFiles.Load(doc, path); Check(doc.GetComponent<Health>(doc.GetObjectIds()[0]).Points == 7);
        Check(!Directory.EnumerateFiles(Path.GetDirectoryName(path)!, "*.tmp").Any());
    }),
    ("Unsupported text and document versions have no migration path", () => {
        var doc = Populated(); byte[] before = doc.CaptureBytes(); ulong revision = doc.Revision;
        var path = AssetPath("Unsupported.ncmascene");
        foreach (string data in new[] { "NCMA_SCENE 1\\n", "NCMA_SCENE 6\\n",
            """{"version":6,"name":"Old","objects":[]}""", "{", "" }) {
            File.WriteAllText(path, data, new UTF8Encoding(false));
            byte[] file = File.ReadAllBytes(path);
            Reject(() => SceneDocumentFiles.Load(doc, path));
            Reject(() => SceneDocumentFiles.Save(doc, path));
            Check(before.SequenceEqual(doc.CaptureBytes()) && revision == doc.Revision && file.SequenceEqual(File.ReadAllBytes(path)));
        }
    }),
    ("Only the new extension is accepted, even for valid JSON", () => {
        var doc = Populated();
        var path = AssetPath("Wrong.txt"); File.WriteAllBytes(path, doc.CaptureBytes());
        var oldPath = AssetPath("Removed.ncscene");
        try { SceneDocumentFiles.Load(doc, oldPath); throw new Exception("Old extension accepted."); }
        catch (ArgumentException) { }
        Reject(() => SceneDocumentFiles.Save(doc, oldPath)); Check(!File.Exists(oldPath));
        Reject(() => SceneDocumentFiles.Load(doc, path)); Reject(() => SceneDocumentFiles.Save(doc, path));
        Check(typeof(SceneDocument).Assembly.GetType("Ncma.Scene.LegacySceneAdapter") is null);
        var upper = AssetPath("Scene.NCMASCENE"); SceneDocumentFiles.Save(doc, upper); SceneDocumentFiles.Load(doc, upper);
    }),
    ("Oversized and unknown-component assets cannot partially load", () => {
        var doc = Populated(); byte[] before = doc.CaptureBytes(); ulong revision = doc.Revision;
        var path = AssetPath("Invalid.ncmascene");
        File.WriteAllBytes(path, new byte[SceneDocumentCodec.MaxBytes + 1]);
        Reject(() => SceneDocumentFiles.Load(doc, path));
        var snapshot = doc.CaptureSnapshot();
        snapshot.Objects[0].Components[0] = snapshot.Objects[0].Components[0] with { TypeId = "missing.component" };
        File.WriteAllBytes(path, SceneDocumentCodec.Encode(snapshot)); Reject(() => SceneDocumentFiles.Load(doc, path));
        Check(before.SequenceEqual(doc.CaptureBytes()) && revision == doc.Revision);
    }),
    ("Scene snapshot readers keep the old bytes across atomic replacement", () => {
        var doc = Populated(); string path = AssetPath("Snapshot.ncmascene");
        SceneDocumentFiles.Save(doc, path);
        byte[] before = doc.CaptureBytes();
        using var snapshot = SceneDocumentFiles.OpenSnapshot(path);
        if (OperatingSystem.IsWindows())
            Reject(() => { using var writer = File.Open(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete); });
        doc.SetComponent(doc.GetObjectIds()[0], new Health(42));
        SceneDocumentFiles.Save(doc, path);
        byte[] observed = new byte[before.Length];
        snapshot.ReadExactly(observed);
        Check(snapshot.ReadByte() == -1 && before.SequenceEqual(observed));
        Check(!before.SequenceEqual(doc.CaptureBytes()) && SceneDocumentFiles.ReadBytes(path).SequenceEqual(doc.CaptureBytes()));
        Check(!Directory.EnumerateFiles(Path.GetDirectoryName(path)!, "*.tmp").Any());
    }),
    ("Save failure preserves target and leaves no temporary files", () => {
        var doc = Populated(); var path = AssetPath("Locked.ncmascene"); SceneDocumentFiles.Save(doc, path);
        byte[] before = File.ReadAllBytes(path); doc.SetComponent(doc.GetObjectIds()[0], new Health(2));
        using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
            try { SceneDocumentFiles.Save(doc, path); throw new Exception("Locked replacement accepted"); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
                Check(error.InnerException is { } native && error.Message.Contains($"native=0x{native.HResult:X8}"));
                Check(error.Message.Contains("stage=replace;") && error.Message.Contains("cleanup=removed;"));
                Check(error.Message.Contains("parent_DELETE_CHILD_deny_ace="));
            }
        }
        Check(before.SequenceEqual(File.ReadAllBytes(path)));
        Check(!Directory.EnumerateFiles(Path.GetDirectoryName(path)!, "*.tmp").Any());
    }),
    ("Explicit bake keeps authoring and actual runtime state isolated", () => {
        var edit = Populated(); byte[] before = edit.CaptureBytes();
        var runtime = edit.BakeRuntime(edit.Revision).Image.Instantiate(edit.Components);
        Guid id = edit.GetObjectIds()[0]; var entity = runtime.World.FindEntity(id);
        runtime.World.Set(entity, new Health(2));
        var bindings = runtime.CopyRuntimeBindings(); bindings[id] = [];
        runtime.World.BeginStep();
        try {
            Action? publish = null;
            var commit = runtime.World.PrepareStepView(view => publish = runtime.PrepareRuntimeStep(view, bindings));
            commit(); publish!();
        } finally { runtime.World.AbortStep(); }
        Check(runtime.GetBindings(id).Length == 0 && runtime.World.Get<Health>(entity).Points == 2);
        Check(before.SequenceEqual(edit.CaptureBytes()) && edit.GetComponent<Health>(id).Points == 100 && edit.GetBindings(id).Length == 2);
    })
};
int failures = 0;
var allCases=cases.Concat(PrefabTests.Cases()).Concat(RuntimeSceneBakeTests.Cases()).Concat(RuntimeSceneStateTests.Cases()).Concat(RuntimeInspectionTests.Cases()).Concat(AuthoringStoreTests.Cases()).ToArray();
foreach (var (name, run) in allCases) {
    try { run(); Console.WriteLine("PASS " + name); }
    catch (Exception e) { failures++; Console.Error.WriteLine("FAIL " + name + ": " + e); }
}
Console.WriteLine($"Scene document: {allCases.Length - failures}/{allCases.Length} passed.");
failures += RuntimeMetadataTests.Run();
failures += SceneReadTests.Run();
return failures == 0 ? 0 : 1;
readonly record struct Health(int Points) : IComponent;
readonly record struct Label(string Value) : IComponent;
