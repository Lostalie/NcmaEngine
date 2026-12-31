using System.Collections.Immutable;
using Ncma.Application;
using Ncma.Editor.Services;

namespace Ncma.Export;

public sealed record WindowsGameTools(string Kit, string? OfflineFeed = null, SolverPackaging Solvers = SolverPackaging.Shared);
public sealed record GameToolEvidence(string Sdk, string Net8, string KitSha256, string HostSha256,
    string ReferenceSha256, ImmutableArray<WorkflowEvidenceFile> Packages, string Fingerprint, SolverSelection Solvers);

internal sealed class GameToolchain : IDisposable
{
    private readonly WorkflowPhysicalPins pins = new(512, 512);
    private readonly WorkflowToolchain sdk;
    private readonly Dictionary<string, string> sources = new(StringComparer.Ordinal);
    internal string Dotnet { get; }
    internal PluginOfflinePack Framework { get; }
    internal GameToolEvidence Evidence { get; }
    internal GameKit Kit { get; }

    internal GameToolchain(WindowsGameTools tools, ExportPlan plan)
    {
        WorkflowToolchain? held = null;
        try
        {
            Kit = WindowsGameSdk.Open(tools.Kit, plan.SourceRoot, plan.Options.OutputDirectory, plan.Render.Backend);
            var solvers = SolverPackagingRules.Select(Kit, plan.Physics, tools.Solvers);
            string root = PluginOfflinePack.InstalledRoot;
            Dotnet = Path.Combine(root, "dotnet.exe");
            Framework = new(pins, root);
            sdk = held = new(Dotnet, Framework.Tools.Single(t => t.Path == "dotnet.exe").Sha256, Framework.Sdk);
            string host = Path.Combine(root, "packs", "Microsoft.NETCore.App.Host.win-x64", Framework.Version,
                "runtimes", "win-x64", "native", "apphost.exe");
            var apphost = pins.Observe(host, 4 * 1024 * 1024);
            var packages = ImmutableArray.CreateBuilder<WorkflowEvidenceFile>();
            var facts = new List<string> { pins.ObservedIdentity(host), pins.ObservedIdentity(Dotnet) };
            foreach (string part in new[] { "Microsoft.NETCoreSdk.BundledVersions.props", "Sdks/Microsoft.NET.Sdk/Sdk/Sdk.props",
                "Sdks/Microsoft.NET.Sdk/Sdk/Sdk.targets", "Sdks/Microsoft.NET.Sdk/targets/Microsoft.NET.Publish.targets" })
            {
                string path = Path.GetFullPath(Path.Combine(root, "sdk", Framework.Sdk, part));
                facts.Add(pins.Observe(path, 4 * 1024 * 1024).Sha256);
                facts.Add(pins.ObservedIdentity(path));
            }
            if (plan.Profile.RuntimeMode.Value == "SelfContained")
            {
                const string name = "microsoft.netcore.app.runtime.win-x64";
                string version = Framework.Version;
                string file = name + "." + version + ".nupkg";
                string directory = tools.OfflineFeed ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".nuget", "packages", name, version);
                string path = Path.Combine(directory, file);
                if (!File.Exists(path)) throw new FileNotFoundException("export_offline_runtime_pack_required", path);
                GamePayload.DirectoryPath(directory);
                string normalized = Path.GetFullPath(path);
                if (normalized.StartsWith(plan.SourceRoot + "\\", StringComparison.OrdinalIgnoreCase) ||
                    normalized.StartsWith(plan.Options.OutputDirectory + "\\", StringComparison.OrdinalIgnoreCase))
                    throw new IOException("export_feed_not_isolated");
                var asset = pins.Observe(path, 64 * 1024 * 1024);
                facts.Add(pins.ObservedIdentity(path));
                sources.Add(file, path);
                packages.Add(new(file, asset.Bytes, asset.Sha256));
            }

            var files = packages.ToImmutable();
            string stamp = WorkflowEvidenceRules.Digest(new { recipe = "game-sdk-offline-v2", plan.TargetRecipe, solvers.Key, Kit.Hash, Kit.Physical,
                Framework.ToolStamp, Framework.PackStamp, sdk.Fingerprint, apphost.Sha256, files, facts });
            Evidence = new(Framework.Sdk, Framework.Version, Kit.Hash, apphost.Sha256, Framework.PackStamp, files, stamp, solvers);
        }
        catch { held?.Dispose(); pins.Dispose(); throw; }
    }

    internal void Supply(string folder)
    {
        foreach (var package in Evidence.Packages)
        {
            using var output = new FileStream(Path.Combine(folder, package.Path),
                FileMode.CreateNew, FileAccess.Write, FileShare.None);
            pins.CopyObserved(sources[package.Path], package.Sha256, package.Bytes, output, new byte[65536]);
            output.Flush(true);
        }
    }

    internal void Check()
    {
        pins.VerifyObserved();
        _ = sdk.CopyFiles();
        if (WorkflowToolchain.InspectInstalledVersion(Dotnet) != Evidence.Sdk)
            throw new IOException("export_sdk_changed");
    }

    public void Dispose() { sdk.Dispose(); pins.Dispose(); }
}
