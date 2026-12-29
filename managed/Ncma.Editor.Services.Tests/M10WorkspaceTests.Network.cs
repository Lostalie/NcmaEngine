using System.Text.Json;
using System.Text.Json.Nodes;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Game.Network;

internal static partial class M10WorkspaceTests
{
    private static Fixture ConnectedFixture(string output)
    {
        var fixture = new Fixture(Create(output),output);
        try
        {
            ApplyChange(fixture,ProjectChangeKind.RegisterNetwork);
            fixture.Compile();
            ApplyChange(fixture,ProjectChangeKind.EnableLoopback);
            fixture.Project.SelectProfile(fixture.Project.Stamp,NetworkPackage.ProfileId,fixture.Workspace);
            return fixture;
        }
        catch { fixture.Dispose(); throw; }
    }

    private static void NetworkSelection(string output)
    {
        using var f = ConnectedFixture(output);
        var project = f.Project;
        using var lab = new NetworkExperiment(project,f.Workspace,f.Scripts);
        var review = lab.Preview();
        var saved = project.Snapshot(project.Stamp,true);
        var resolved = saved.Analysis.Resolve("loopback");
        var plugin = resolved.StartupOrder.Single().Manifest;
        Check(plugin.Id == NetworkPackage.Id && plugin.Modules.Length == 4 &&
            plugin.Modules.Count(m => m.Scope == ModuleScope.Runtime) == 3 && review.Manifest == plugin.ManifestSha256,
            "wrong module selection");
        Console.WriteLine(JsonSerializer.Serialize(new { plugin.Id, plugin.Version, plugin.Modules, plugin.ManifestSha256 }));
        string path = project.Full(NetworkPackage.Manifest);
        byte[] original = File.ReadAllBytes(path);
        void Bad(string name, Action<JsonObject,JsonArray> corrupt)
        {
            var document = JsonNode.Parse(original)!.AsObject();
            corrupt(document,document["modules"]!.AsArray());
            File.WriteAllText(path,document.ToJsonString());
            try { Reject(() => lab.Preview(), name); }
            finally { File.WriteAllBytes(path,original); }
            Check(!lab.Running && lab.Last == null, "partial session for " + name);
        }
        File.AppendAllText(path," ");
        Reject(() => lab.Start(review), "stale external manifest");
        File.WriteAllBytes(path,original);
        Bad("missing transport", (_,m) => m.RemoveAt(0));
        Bad("module cycle", (_,m) => m[0]!["dependencies"] = new JsonArray("net.sync"));
        Bad("editor dependency in runtime", (_,m) => m[0]!["scope"] = "Editor");
        Bad("wrong module unit", (_,m) => m[1]!["buildUnit"] = "user.code");
        Bad("version mismatch", (p,_) => p["version"] = "1.2.0");
        Bad("extra inspector", (_,m) => m.Add(m[3]!.DeepClone()));
        Bad("external candidate", (p,_) => p["displayName"] = "untrusted");
        string release = project.Full(StarterProject.Release);
        var bytes = File.ReadAllBytes(release);
        var node = JsonNode.Parse(bytes)!;
        node["plugins"]!.AsArray().Add(NetworkPackage.Id);
        File.WriteAllText(release,node.ToJsonString());
        var changes = new ProjectChanges(project,f.Workspace,f.Scripts);
        Reject(() => changes.Preview(ProjectChangeKind.DisableLoopback), "strong reference in release");
        File.WriteAllBytes(release,bytes);
        var source = project.Full("Scripts/Game.cs");
        var src = File.ReadAllBytes(source);
        File.AppendAllText(source,"\nclass Strong { Ncma.Game.Network.LoopbackPair net = new(); }\n");
        Reject(() => changes.Preview(ProjectChangeKind.DisableLoopback), "unverified shared source");
        Reject(() => lab.Preview(), "source changed since standalone proof");
        File.WriteAllBytes(source,src);
        Check(project.Snapshot(project.Stamp,true).Revision == saved.Revision && !lab.Running, "broken candidate changed saved choice");
    }

    private static void NetworkLifecycle(string output)
    {
        using var f = new Fixture(Create(output),output);
        var project = f.Project;
        using var lab = new NetworkExperiment(project,f.Workspace,f.Scripts);
        Check(!File.Exists(project.Full(NetworkPackage.Manifest)), "network installed by default");
        Reject(() => lab.Preview(), "unregistered");
        ApplyChange(f,ProjectChangeKind.AddDemo);
        ApplyChange(f,ProjectChangeKind.RegisterNetwork);
        Reject(() => lab.Preview(), "registered offline");
        var plugins = project.OpenPlugins(project.Stamp);
        Check(!plugins.Saved.Enabled(NetworkPackage.Id), "automatic activation");
        Plan(f,output,false,true);
        f.Compile();
        f.Move();
        f.Owner.StopPlay();
        ApplyChange(f,ProjectChangeKind.EnableLoopback);
        Reject(() => lab.Preview(), "enabled but release selected");
        Plan(f,output,false,true);
        project.SelectProfile(project.Stamp,"demo",f.Workspace);
        Plan(f,output,true,true);
        project.SelectProfile(project.Stamp,"loopback",f.Workspace);
        var bytes = f.Owner.Document.CaptureBytes();
        var edit = f.Workspace.Stamp;
        var review = lab.Preview();
        lab.Start(review);
        var pair = lab.Pair;
        Check(pair.AuthorityWorld != pair.ObserverWorld && pair.AuthoritySession != pair.ObserverSession &&
            pair.Mappings == 2 && pair.Endpoints == 2, "shared world or session");
        Reject(() => project.SelectProfile(project.Stamp,"demo",f.Workspace), "switch while online");
        Reject(() => project.OpenExport(project.Stamp), "export while online");
        Reject(() => new ProjectChanges(project,f.Workspace,f.Scripts).Preview(ProjectChangeKind.DisableLoopback), "hot unload");
        var state = lab.Move(1,true);
        Check(state.Tick == 1 && state.Committed > review.InitialPosition && state.Replicated == state.Committed &&
            state.Applied == 1 && state.Duplicates == 1 && state.Snapshots == 1, "duplicate applied twice or missed commit");
        lab.Disconnect();
        Check(!lab.Connected && pair.Endpoints == 0 && pair.Mappings == 0, "disconnect leak");
        Reject(() => lab.Move(-1), "input during disconnect");
        var next = lab.Reconnect();
        Check(next.Generation > state.Generation && next.OldGeneration == 1 && next.Applied == 1 &&
            next.Committed == state.Committed && next.Replicated == state.Committed, "old epoch after reconnect");
        Check(lab.Move(-1).Applied == 2, "new epoch not usable");
        lab.Dispose();
        Check(lab.Last is { Closed:true, Endpoints:0, Mappings:0 } && !lab.Running &&
            f.Workspace.Stamp == edit && bytes.SequenceEqual(f.Owner.Document.CaptureBytes()), "network dirtied scene or leaked");
        Console.WriteLine(JsonSerializer.Serialize(lab.Last));
        Reject(() => lab.Start(review), "reused network approval");
        ApplyChange(f,ProjectChangeKind.DisableLoopback);
        Reject(() => lab.Preview(), "disabled loopback");
        Check(!project.OpenPlugins(project.Stamp).Saved.Enabled(NetworkPackage.Id), "disable was not saved");
        project.SelectProfile(project.Stamp,"release",f.Workspace);
        f.Compile();
        f.Move();
        f.Owner.StopPlay();
    }

    private static void NetworkFaults()
    {
        using var pair = new LoopbackPair();
        var sent = pair.Commands;
        var server = pair.Server;
        void Send(WirePacket packet, ulong delay = 0) =>
            Check(pair.Submit(packet,delay) == Delivery.Queued, "send");
        // Tick 2 can arrive before tick 1. The queue owns a copy of the bytes.
        var future = pair.Input(-1,2);
        var now = pair.Input(1,1);
        Send(future);
        var raw = new byte[WirePacket.Size];
        now.Write(raw);
        Check(sent.Send(raw,0) == Delivery.Queued, "first packet");
        Array.Fill(raw,(byte)0);
        var first = pair.Step(true);
        Check(first.Authority > 0 && first.Observer == 0 && first.Snapshots == 0 && pair.Snapshots.Lost == 1, "lost snapshot");
        var second = pair.Step();
        Check(second.Applied == 2 && second.Authority == 0 && second.Observer == 0, "reordered input");
        Send(pair.Input(1,3),4);
        Check(pair.Submit(pair.Input(-1,3),0,true) == Delivery.Dropped, "loss injection");
        Check(pair.Step().Applied == 2, "lost delivery applied");
        var p = pair.Input(1,4);
        Send(p with { Sender = NetworkSession.Authority });
        Send(p with { NetworkId = 0 });
        Send(p with { Kind = WireKind.Position });
        Send(p with { Value = float.NaN });
        Send(p with { Value = 10 });
        Send(p with { Tick = 4 + NetworkSession.Horizon });
        Send(p with { Sequence = 0 });
        Check(sent.Send(raw,0) == Delivery.Queued && sent.Send(raw.AsSpan(1),0) == Delivery.Queued, "bad packet setup");
        Send(p);
        Send(p);
        Send(pair.Input(-1,4));
        Check(pair.Step().Applied == 3 && server.Rejected(Rejection.Tick) == 2 &&
            server.Rejected(Rejection.Authority) == 2 && server.Rejected(Rejection.Value) == 2 &&
            server.Rejected(Rejection.Sequence) == 2 && server.Rejected(Rejection.DuplicateTick) == 1 &&
            server.Rejected(Rejection.Protocol) == 3, "protocol validation");
        Check(sent.Send(new byte[LoopbackTransport.MaxBytes + 1],0) == Delivery.Oversize &&
            sent.Send([],0) == Delivery.Oversize && sent.Count == 0 && sent.Malformed == 2,"invalid payload");
        for (int i=0; i<LoopbackTransport.Capacity; i++) Send(pair.Input(1,5));
        Check(pair.Submit(p) == Delivery.Backpressure && sent.Peak == LoopbackTransport.Capacity && sent.Full == 1,"queue capacity");
        Check(pair.Step().Applied == 4 && server.Rejected(Rejection.Rate) == LoopbackTransport.Capacity - NetworkSession.MaxPerStep,
            "bounded processing");
        Send(pair.Input(-1,7));
        Send(pair.Input(-1,6),9);
        pair.Step();
        pair.Disconnect();
        Check(pair.Submit(p) == Delivery.Disconnected && sent.Count == 0 && sent.Lost == 2, "stale queue");
        Reject(() => pair.Connect(2), "handshake version");
        Check(!pair.Connected && pair.Mappings == 0, "half opened connection");
        pair.Connect();
        Check(pair.Step().Applied == 4, "pending old epoch applied");
        Console.WriteLine(JsonSerializer.Serialize(new { pair.Frame, sent.Full, sent.Peak, sent.Lost, sent.Malformed,
            sent.BytesCopied, server.RejectedCount, Rejections = Enum.GetValues<Rejection>().ToDictionary(k => k,server.Rejected) }));
        pair.Dispose();
        Reject(() => pair.Step(),"fixed step after stop");
        Reject(() => pair.Connect(),"reopened disposed connection");
        Check(pair.Mappings == 0 && pair.Endpoints == 0 && pair.Closed, "leaked endpoints");
    }
}
