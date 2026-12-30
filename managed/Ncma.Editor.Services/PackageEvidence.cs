using System.Text;
using System.Text.Json;
using Ncma.Application;
using Ncma.Assets.Runtime;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed partial class PackageReview
{
    private static string Text(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 1024 || value.Any(char.IsControl) ||
            value.StartsWith('/') || value.Contains('\\') || value.Contains(":/") || value.Split('/').Contains(".."))
            throw new InvalidDataException("package_unexpected_label");
        return value;
    }
    private void Reason(string file, string text)
    {
        if (!files.ContainsKey(file)) return;
        if (!reasons.TryGetValue(file, out var list)) reasons.Add(file, list = []);
        if (++reasonCount > 131072) throw new InvalidDataException("package_reason_budget");
        list.Add(Text(text));
    }
    private void Edge(string consumer, string dependency, string reason)
    {
        if (dependencies.Count == 65536) throw new InvalidDataException("package_graph_budget");
        dependencies.Add(new(Text(consumer), Text(dependency), Text(reason)));
    }
    private void AssetSource(Guid asset, string path)
    {
        if (!assetInputs.TryGetValue(asset, out var list)) assetInputs.Add(asset, list = []);
        list.Add(Text(path));
    }

    private readonly HashSet<string> runtimeFiles = new(StringComparer.Ordinal);

    private void RuntimeEvidence(JsonElement build, JsonElement tools)
    {
        bool self = manifest.Identity.RuntimeMode == "SelfContained";
        if (!build.TryGetProperty("runtimeFiles", out var members))
        {
            if (self) gaps.Add("缺少自包含运行包的逐文件来源，不能判定额外程序集来自哪个运行包");
            return;
        }
        var packs = tools.GetProperty("Packages");
        if (packs.GetArrayLength() != (self ? 1 : 0) || members.GetArrayLength() > files.Count ||
            !self && members.GetArrayLength() != 0) throw new InvalidDataException("package_runtime_inputs");
        if (!self) return;
        string package = Text(packs[0].GetProperty("Path").GetString());
        string digest = Text(packs[0].GetProperty("Sha256").GetString());
        if (!TraceFormat.Hash(digest) || package != "microsoft.netcore.app.runtime.win-x64." +
            Text(tools.GetProperty("Net8").GetString()) + ".nupkg")
            throw new InvalidDataException("package_runtime_input");
        Edge("SelfContained", package, "离线运行包 SHA-256 " + digest);
        foreach (var element in members.EnumerateArray())
        {
            var item = element.Deserialize<RuntimePackMember>() ?? throw new InvalidDataException("package_runtime_member");
            string entry = Text(item.Entry), path = Text(item.Path);
            bool license = entry.ToUpperInvariant() is "LICENSE.TXT" or "THIRD-PARTY-NOTICES.TXT";
            if (item.Package != package || !runtimeFiles.Add(path) || !files.TryGetValue(path, out var file) ||
                item.Bytes != file.Size || item.Sha256 != file.Sha256 || (license ? path != "licenses/dotnet-" + entry :
                !entry.StartsWith("runtimes/win-x64/", StringComparison.Ordinal) ||
                Path.GetFileName(entry) != Path.GetFileName(path) || path.StartsWith("Ncma", StringComparison.Ordinal) ||
                path is "Game.Logic.dll" or "game.index.json" || path.StartsWith("plugins/", StringComparison.Ordinal)))
                throw new InvalidDataException("package_runtime_member");
            Reason(path, $"自包含运行包 {package} → {entry}");
            Edge(package, path, entry);
        }
        if (!runtimeFiles.IsSupersetOf(["coreclr.dll", "hostpolicy.dll", "hostfxr.dll", "System.Private.CoreLib.dll"]) ||
            !runtimeFiles.Any(p => p.StartsWith("licenses/dotnet-LICENSE", StringComparison.Ordinal)))
            throw new InvalidDataException("package_runtime_incomplete");
    }

    private void BuildEvidence(ExportReceipt receipt, uint allowed)
    {
        var artifact = receipt.Artifact!;
        var target = receipt.Target;
        using var document = JsonDocument.Parse(Read(Path.Combine(receipt.Folder, "build-report.json"),
            16 * 1024 * 1024, artifact.Evidence), new JsonDocumentOptions { MaxDepth = 32 });
        var build = document.RootElement;
        var profile = build.GetProperty("Profile");
        var tools = build.GetProperty("tools");
        if (build.GetProperty("schemaVersion").GetInt32() != 1 ||
            build.GetProperty("Hash").GetString() != target.Plan || build.GetProperty("InputHash").GetString() != target.Inputs ||
            build.GetProperty("RecipeHash").GetString() != target.Recipe ||
            tools.GetProperty("Fingerprint").GetString() != target.Toolchain ||
            build.GetProperty("approvedOffline").GetString() != target.Approval ||
            build.GetProperty("manifest").GetString() != artifact.Manifest ||
            build.GetProperty("PackageIndexHash").GetString() != manifest.PackagesHash ||
            profile.GetProperty("ProjectId").GetGuid() != target.Project || profile.GetProperty("ProfileId").GetString() != target.Profile ||
            profile.GetProperty("RuntimeMode").GetProperty("Value").GetString() != manifest.Identity.RuntimeMode)
            throw new InvalidDataException("package_evidence_identity");
        RuntimeEvidence(build, tools);
        if (tools.TryGetProperty("Solvers", out var solver))
        {
            var pick = solver.Deserialize<SolverSelection>() ?? throw new InvalidDataException("package_selection");
            if (!Enum.IsDefined(pick.Policy) || pick.Requested != allowed || pick.Binary > 3 ||
                (pick.Policy == SolverPackaging.SelectedOnly ? allowed : allowed == 0 ? 0U : 3U) != pick.Binary ||
                (pick.Proof != null) != (pick.Binary is 1 or 2) || !TraceFormat.Hash(pick.Key) ||
                pick.Proof != null && (pick.Proof.Mask != pick.Binary || pick.Proof.Sha256.ToUpperInvariant() != pick.Sha256 ||
                    !TraceFormat.Hash(pick.Proof.MapSha256) || !TraceFormat.Hash(pick.Proof.LibrarySha256)) ||
                pick.Sha256 != files.GetValueOrDefault(SolverPackagingRules.Library)?.Sha256 ||
                files.ContainsKey(SolverPackagingRules.BoxLicense) != ((pick.Binary & 1) != 0) ||
                files.ContainsKey(SolverPackagingRules.JoltLicense) != ((pick.Binary & 2) != 0))
                throw new InvalidDataException("package_solver_evidence");
            selection = pick;
        }
        if (build.TryGetProperty("PluginRequests", out var requested))
            foreach (var pair in requested.EnumerateObject()) requests.Add(Text(pair.Name), pair.Value.GetBoolean());
        if (build.TryGetProperty("generatedTypes", out var roots)) generated.AddRange(roots.EnumerateArray().Select(x => Text(x.GetString())));
        if (build.TryGetProperty("sceneTypes", out var usage))
            foreach (var row in usage.EnumerateArray()) sceneTypes.Add(row.EnumerateArray().Select(x => Text(x.GetString())).ToArray());
        if (build.TryGetProperty("Edges", out var edges))
            foreach (var link in edges.Deserialize<PluginEdge[]>()!) Edge(link.Consumer, link.Dependency, link.Reason);
        if (build.TryGetProperty("Providers", out var providers))
            foreach (var provider in providers.EnumerateObject()) Edge(provider.Name, Text(provider.Value.GetString()), "能力提供者");

        var modules = build.GetProperty("Modules").Deserialize<ExportModule[]>()!;
        if (!modules.Select(m => m.Key).Order(StringComparer.Ordinal).SequenceEqual(manifest.Modules))
            throw new InvalidDataException("package_module_manifest");
        foreach (var unit in build.GetProperty("Units").Deserialize<RuntimeBuildUnit[]>()!)
        {
            foreach (var dependency in unit.Dependencies) Edge(unit.Id, dependency, "构建引用");
            registrations.Add(Text(unit.Id), unit.Components.Concat(unit.Behaviours).Select(Text).ToArray());
        }
        foreach (var module in modules)
        {
            units[module.Key] = Text(module.BuildUnit);
            Edge(module.PluginId, module.Key, "运行模块");
            Edge(module.Key, module.BuildUnit, "构建单元");
        }
        var scenes = profile.GetProperty("Scenes").GetProperty("Value").Deserialize<string[]>()!;
        if (scenes.Length != manifest.Scenes.Length) throw new InvalidDataException("package_scene_count");
        for (int i = 0; i < scenes.Length; ++i)
        {
            string source = Text(scenes[i]);
            string id = manifest.Levels?[i].Id ?? source;
            Edge(target.Profile, source, "发布场景");
            Edge(source, manifest.Scenes[i].File, "烘焙关卡");
            Reason(manifest.Scenes[i].File, $"{target.Profile} → {id} → {source}");
        }
        foreach (var path in profile.GetProperty("DynamicAssets").GetProperty("Value").EnumerateArray())
            Edge(target.Profile, Text(path.GetString()), "显式动态资源");
        foreach (var link in build.GetProperty("Paths").Deserialize<CookLink[]>()!)
        {
            Edge(link.Consumer, link.Dependency, link.Reason);
            int index = link.Reason.LastIndexOf(':');
            if (index >= 0 && Guid.TryParse(link.Reason[(index + 1)..], out var asset)) AssetSource(asset, link.Dependency);
        }
        if (build.TryGetProperty("assets", out var assets))
            foreach (var asset in assets.Deserialize<CookAsset[]>()!) AssetSource(asset.Id, asset.File);
        var inputs = build.GetProperty("Inputs").Deserialize<ExportInput[]>()!.ToLookup(x => x.Sha256, x => x.File, StringComparer.Ordinal);
        foreach (var item in manifest.Resources)
        {
            var paths = inputs[item.Sha256].ToList();
            if (Guid.TryParse(item.Key, out var id) && assetInputs.TryGetValue(id, out var parents)) paths.AddRange(parents);
            foreach (var input in paths.Distinct(StringComparer.Ordinal))
            {
                Edge(input, item.File, item.Kind);
                Reason(item.File, $"{target.Profile} → {input} → {item.Kind} / {item.Key}");
            }
        }
        foreach (var input in inputs.SelectMany(g => g))
        {
            string notice = "licenses/" + CookGraph.Hash(Encoding.UTF8.GetBytes(input)) + ".txt";
            Reason(notice, "授权对应 " + input);
        }
        ComparableContent = WorkflowEvidenceRules.Digest(new
        {
            target.Inputs, manifest.Display, manifest.Levels, manifest.Scripts,
            manifest.Box2D, manifest.Jolt, manifest.Modules, manifest.PackagesHash, manifest.Entry
        });
        inspected = true;
    }

    private void RunEvidence(ExportReceipt receipt, ExportLaunch run, GamePayload game, uint allowed)
    {
        string file = Path.Combine(receipt.Folder, "run-" + run.ReportHash + ".json");
        if (!File.Exists(file)) return;
        using var document = JsonDocument.Parse(Read(file, 1024 * 1024, run.ReportHash));
        var root = document.RootElement;
        var status = root.GetProperty("game");
        if (root.GetProperty("projectId").GetGuid() != game.ProjectId || root.GetProperty("exitCode").GetInt32() != 0 ||
            root.GetProperty("renderedFrames").GetUInt64() != run.Frames || root.GetProperty("tick").GetUInt64() != run.Ticks ||
            status.GetProperty("planHash").GetString() != game.PlanHash || status.GetProperty("allowedSolvers").GetUInt32() != allowed)
            throw new InvalidDataException("package_launch_report");
        if (!status.TryGetProperty("payload", out var payload)) return;
        if (payload.GetString() != game.Identity) throw new InvalidDataException("package_launch_identity");
        compiled = status.GetProperty("binarySolvers").GetUInt32();
        active = status.GetProperty("activeSolvers").GetUInt32();
        steps = status.GetProperty("planeSteps").GetUInt64();
        if (compiled > 3 || selection != null && compiled != selection.Binary || (active & ~allowed) != 0 ||
            (compiled & allowed) != allowed) throw new InvalidDataException("package_run_solvers");
        types = status.GetProperty("types").EnumerateArray().Select(i => Text(i.GetString())).ToArray();
        void Include(JsonElement item, string nativeKey, string managedKey)
        {
            foreach (var name in item.GetProperty(nativeKey).EnumerateArray())
            {
                string value = Text(name.GetString());
                if (!files.ContainsKey("plugins/" + value)) throw new InvalidDataException("package_unbound_native");
                native.Add(value);
            }
            foreach (var name in item.GetProperty(managedKey).EnumerateArray())
            {
                string value = Text(name.GetString());
                if (!files.ContainsKey(value + ".dll")) throw new InvalidDataException("package_unbound_managed");
                managed.Add(value);
            }
        }
        Include(status, "native", "managed");
        scopes.Add("首次就绪");
        if (status.TryGetProperty("route", out var route))
        {
            foreach (var segment in route.GetProperty("segments").EnumerateArray())
            {
                Include(segment, "native", "managed");
                scopes.Add(Text(segment.GetProperty("level").GetString()) + " / " + Text(segment.GetProperty("operation").GetString()));
            }
        }
        if (status.TryGetProperty("closingNative", out _))
        {
            Include(status, "closingNative", "closingManaged");
            scopes.Add("退出前");
        }
        else gaps.Add("缺少退出前快照");
        launch = run.ReportHash;
    }

    private List<PackageAsset> InspectAssets(string root, CancellationToken token)
    {
        List<PackageAsset> result = [];
        var packs = gamePacks();
        if (packs.Length > RuntimePackageSet.MaxPackages || packs.Sum(x => x.Size) > RuntimePackageSet.MaxBytes)
            throw new InvalidDataException("package_shard_budget");
        foreach (var pack in packs)
        {
            token.ThrowIfCancellationRequested();
            var index = RuntimeAssetPackage.Inspect(Read(Path.GetFullPath(Path.Combine(root, pack.Path)), RuntimeAssetPackage.MaxBytes, pack.Sha256),
                manifest.Identity.ProjectId);
            // Index offsets start at the payload. Decode already verifies that all
            // entries are contiguous and no trailing data remains. Report file offsets.
            int dataOffset = checked((int)(pack.Size - index.Assets.Sum(a => (long)a.Length)));
            foreach (var a in index.Assets)
            {
                if (result.Count == RuntimePackageSet.MaxEntries) throw new InvalidDataException("package_asset_budget");
                string[] sources = (assetInputs.GetValueOrDefault(a.AssetId) ?? []).Distinct(StringComparer.Ordinal).ToArray();
                result.Add(new(pack.Path, a.AssetId, a.Kind.ToString(), a.Generation, checked(dataOffset + a.Offset), a.Length, a.Hash, sources));
                foreach (var source in sources) Edge(source, pack.Path, $"{a.Kind} / {a.AssetId:D}");
            }
            Reason(pack.Path, $"运行资源容器 · {index.Assets.Length} 项，分段长度另列，文件只计一次");
        }
        return result;
        PayloadFile[] gamePacks() => files.Values.Where(f => f.Path.EndsWith(".ncpak", StringComparison.Ordinal)).ToArray();
    }
}
