using Ncma.Application;
using Ncma.Export;

namespace Ncma.Editor.Services;

// This is a historical build observation, never an install/restart ticket.
// Its only producer is a verified, sealed payload from this editor process.
public sealed class GamePluginEvidence
{
    private readonly string source, identity;
    public PluginBuildReceipt Build { get; }
    public string Payload { get; }

    internal GamePluginEvidence(string source, string identity, PluginBuildReceipt build, string payload)
        => (this.source, this.identity, Build, Payload) = (source, identity, build, payload);

    internal bool Matches(string path, WorkflowPhysicalPins pins) =>
        string.Equals(path, source, StringComparison.OrdinalIgnoreCase) &&
        GameExportWorkspace.ProjectIdentity(path, pins) == identity;
}

public sealed partial class PluginSettingsSession
{
    public bool TryObserveExport(GamePluginEvidence evidence)
    {
        Verify();
        ArgumentNullException.ThrowIfNull(evidence);
        var build = evidence.Build;
        if (Stale || build.ProjectId != Saved.ProjectId || build.Revision != Revision ||
            !Saved.Profiles.Any(p => p.ProfileId == build.ProfileId && p.After != null)) return false;
        using var pins = new WorkflowPhysicalPins();
        if (!evidence.Matches(path, pins)) return false;
        // Compilation can settle a C# dependency for this historical package.
        // Do not use that fact to approve a draft, restart, or live activation.
        if (!Saved.Conflicts.IsEmpty || Saved.Unverified.Any(domain => domain != UseKind.Script) ||
            (!Saved.IsConsistent && (Issues.IsEmpty || !Issues.All(GameExportWorkspace.NeedsCompiler)))) return false;
        RequireCurrent("plugin_observation_stale");
        AcceptBuildRows(build);
        return true;
    }
}

public sealed partial class GameExportWorkspace
{
    public GamePluginEvidence DescribeBuild(ExportReceipt result)
    {
        RequireIdle();
        if (lastBuild is not { Result.IsCompletedSuccessfully: true, Verified: { } product } ||
            !ReferenceEquals(lastBuild.Result.Result, result) || result.Step != ExportStep.Staged ||
            result.Artifact?.Identity != product.Identity || lastPlan is not { } plan ||
            result.Target.Plan != plan.Hash || result.Target.Project != ProjectId ||
            !product.Modules.ToHashSet(StringComparer.Ordinal).SetEquals(plan.Modules.Select(m => m.Key)))
            throw new InvalidOperationException("export_unknown_candidate");

        var files = product.Files.ToDictionary(f => f.Path, StringComparer.Ordinal);
        var selected = plan.Modules.Select(m => m.PluginId).ToHashSet(StringComparer.Ordinal);
        var libraries = ExportLibraries.Selected(plan.Closure).ToDictionary(l => l.Plugin, StringComparer.Ordinal);

        PluginProductRow Describe(string id)
        {
            bool included = selected.Contains(id);
            string? shared = id switch
            {
                RuntimeRenderPlan.ScenePlugin or RuntimeRenderPlan.FlatPlugin => "plugins/NcmaRenderer.dll",
                RuntimePhysicsPlan.Box2DPlugin or RuntimePhysicsPlan.JoltPlugin => "plugins/NcmaPhysics.dll",
                _ => null
            };
            if (shared is not null)
            {
                bool retained = files.ContainsKey(shared);
                if (shared == SolverPackagingRules.Library && retained && !included)
                {
                    if (lastBuild.BinarySolvers is 1 or 2) return new(id, PluginCompilation.NotCompiled, false,
                        "该求解器未进入所选独立库，运行状态需单独核对");
                }
                if (included && !retained) throw new InvalidDataException("export_missing_shared_payload");
                return new(id, retained ? PluginCompilation.Precompiled : PluginCompilation.NotCompiled, retained,
                    included ? "已选择；共用预编译库 " + shared :
                    retained ? "功能未选；共用库仍入包 " + shared : "功能未选；共用库未入包");
            }
            if (!included)
            {
                if (files.ContainsKey("Ncma.Plugin." + id + ".Runtime.dll"))
                    throw new InvalidDataException("export_unexpected_plugin_payload");
                return new(id, PluginCompilation.NotCompiled, false, "没有选入运行模块");
            }
            if (!libraries.TryGetValue(id, out var lib) ||
                !files.TryGetValue(lib.Assembly, out var dll) ||
                !plan.Inputs.Any(i => i.File == lib.File && i.Sha256 == dll.Sha256 && i.Length == dll.Size))
                throw new InvalidDataException("export_wrong_plugin_payload");
            return new(id, PluginCompilation.Precompiled, true, "已核实安装库与成品一致：" + lib.Assembly);
        }
        var receipt = new PluginBuildReceipt(ProjectId, Revision, result.Target.Profile, result.Target.Job,
            [.. initial.Saved.Saved.Select(choice => Describe(choice.Manifest.Id))]);
        return new(source, sourceIdentity, receipt, product.Identity);
    }
}
