using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;
using Ncma.Assets.Runtime;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed record PackageItem(string Path, string Category, long Bytes, string Sha256, long? CompressedBytes,
    string[] Reasons, string[] Duplicates);
public sealed record PackageAsset(string Container, Guid Asset, string Kind, ulong Generation, int Offset, int Bytes,
    string Sha256, string[] Sources);
public sealed record ModuleFootprint(string Id, bool? Requested, bool Selected, bool? Active, string Registration,
    string Build, bool? Packaged, bool? Loaded, string[] Files, string[] Reasons, bool ExclusionProven);
public sealed record PackageObservation(string Product, string Plan, Guid Project, string Profile, string Mode,
    string Purpose, Guid? Job, long Bytes, int Files, long IndexBytes, long? ZipBytes, string? ZipSha256,
    long? ExpandedBytes, string? BuildReport, string? LaunchReport, uint Required, uint? Binary, uint? Active,
    ulong? PlaneSteps, string[] Native, string[] Managed, string[] RegisteredTypes, string[] Coverage, long? LaunchMs);
public sealed record PackageDelta(string File, string State, long? Before, long? After, long Delta,
    long? ZipEntryDelta, string? OldHash, string? NewHash);
public sealed record PackageDependency(string Consumer, string Dependency, string Reason);

/// <summary>Read-only. A loose game folder proves its inventory, never its build or launch.</summary>
public sealed partial class PackageReview
{
    public PackageObservation Summary { get; }
    public IReadOnlyList<PackageItem> Files { get; }
    public IReadOnlyList<ModuleFootprint> Plugins { get; }
    public IReadOnlyList<PackageAsset> Assets { get; }
    public IReadOnlyList<PackageDependency> Dependencies { get; }
    public IReadOnlyList<string> Gaps { get; }
    public IReadOnlyList<string> GeneratedTypes { get; }
    public IReadOnlyList<string[]> SceneTypes { get; }
    public string? SelectionKey { get; }
    public string? ComparableContent { get; private set; }
    public SolverProof? Link { get; }
    private readonly GameContent manifest;
    private readonly Dictionary<string, PayloadFile> files;
    private readonly List<PackageDependency> dependencies = [];
    private readonly Dictionary<string, List<string>> reasons = new(StringComparer.Ordinal);
    private readonly List<string> gaps = [];
    private readonly Dictionary<string, long> sizes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> requests = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string[]> registrations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> units = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, List<string>> assetInputs = [];
    private readonly List<string> generated = [];
    private readonly List<string[]> sceneTypes = [];
    private SolverSelection? selection;
    private bool inspected;
    private string? launch;
    private uint? active, compiled;
    private ulong? steps;
    private readonly HashSet<string> native = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> managed = new(StringComparer.Ordinal);
    private string[] types = [];
    private readonly List<string> scopes = [];
    private string? archiveHash;
    private long? archiveSize, expanded;
    private int reasonCount;

    private static byte[] Read(string path, int limit, string? digest = null)
    {
        using var pins = new WorkflowPhysicalPins();
        var bytes = WindowsGameSdk.Read(pins, path, limit);
        if (digest != null && CookGraph.Hash(bytes) != digest) throw new InvalidDataException("package_file_changed");
        pins.VerifyObserved();
        return bytes;
    }

    public static PackageReview Open(string directory, CancellationToken token = default)
    {
        // For a verified ZIP, its original extraction is available beside it.
        bool archive = Path.GetFileName(directory) == "NcmaPlayer.zip";
        string root = GamePayload.DirectoryPath(archive ? Path.Combine(Path.GetDirectoryName(directory)!, "expanded") : directory);
        var game = GamePayload.Verify(root, cancellation: token);
        string parent = Path.GetDirectoryName(root)!;
        string? job = Path.GetFileName(root) switch
        {
            "payload" when Guid.TryParseExact(Path.GetFileName(parent), "N", out _) => parent,
            "expanded" when Path.GetFileName(parent).StartsWith("zip-", StringComparison.Ordinal) => Path.GetDirectoryName(parent),
            _ => null
        };
        if (job != null && File.Exists(Path.Combine(job, "journal", "001.json")))
        {
            // Never follow an arbitrary destination from JSON. Require the exact
            // same local parent, control namespace and job, then replay its chain.
            string first = Path.Combine(job, "journal", "001.json");
            using var doc = JsonDocument.Parse(Read(first, 32768));
            string target = doc.RootElement.GetProperty("target").GetProperty("destination").GetString()!;
            var id = Guid.ParseExact(Path.GetFileName(job), "N");
            if (Path.GetDirectoryName(target) != Path.GetDirectoryName(Path.GetDirectoryName(job)) ||
                ExportJournal.Location(target, id) != job) throw new InvalidDataException("package_job_mismatch");
            using var journal = new ExportJournal(target, ExportJournal.Stamp(Path.GetDirectoryName(target)!), false);
            var receipt = journal.ReadJob(id);
            if (root == receipt.Staging) _ = ExportTransaction.Candidate(receipt, root);
            return new(root, game, receipt, root == receipt.Staging ? null : parent, token);
        }
        if (archive) throw new InvalidDataException("package_zip_unbound");
        if (!Directory.Exists(ExportJournal.Control(root))) return new(root, game, null, null, token);
        using var audit = new ExportJournal(root, ExportJournal.Stamp(parent), false);
        string identity = ExportJournal.Stamp(root);
        var match = audit.History().Where(r => r.Step == ExportStep.Completed &&
            r.Artifact?.Identity == game.Identity && r.Artifact.DirectoryIdentity == identity).Take(2).ToArray();
        if (match.Length > 1) throw new InvalidDataException("package_ambiguous_job");
        return new(root, game, match.SingleOrDefault(), null, token);
    }

    private PackageReview(string root, GamePayload game, ExportReceipt? receipt, string? archiveDir, CancellationToken token)
    {
        files = game.Files.ToDictionary(f => f.Path, StringComparer.Ordinal);
        long indexBytes = game.Size - game.Files.Sum(f => f.Size);
        files.Add(GamePayload.IndexName, new(GamePayload.IndexName, indexBytes, game.Identity));
        string manifestHash = files[GameContent.FileName].Sha256;
        manifest = GameContent.Read(Read(Path.Combine(root, GameContent.FileName), GameContent.MaxBytes, manifestHash),
            manifestHash, game);
        uint allowed = (manifest.Box2D ? 1u : 0) | (manifest.Jolt ? 2u : 0);
        if (receipt != null)
        {
            if (receipt.Artifact is not { } artifact || artifact.Identity != game.Identity || artifact.Manifest != manifestHash ||
                artifact.Size != game.Size || artifact.Files != game.Files.Length || receipt.Target.Plan != game.PlanHash ||
                receipt.Target.Project != game.ProjectId || receipt.Target.Profile != game.ProfileId)
                throw new InvalidDataException("package_job_identity");
            BuildEvidence(receipt, allowed);
            if (receipt.Step == ExportStep.Completed && receipt.InstalledRun is { Passed:true } run)
                RunEvidence(receipt, run, game, allowed);
            if (archiveDir == null)
            {
                var archives = Directory.EnumerateDirectories(receipt.Folder, "zip-*").Take(65)
                    .Where(d => File.Exists(Path.Combine(d, "zip.json"))).Order(StringComparer.Ordinal).ToArray();
                if (archives.Length > 64) throw new InvalidDataException("package_zip_budget");
                archiveDir = archives.LastOrDefault();
            }
            if (archiveDir != null) Archive(archiveDir, game, token);
        }
        else gaps.Add("无匹配构建任务，仅核对当前目录和运行清单");
        if (launch == null) gaps.Add("未取得与此成品绑定的已验证进程报告，加载与激活未知");
        if (archiveSize == null) gaps.Add("未核对 ZIP 和解压副本");
        if (selection == null) gaps.Add("未取得独立链接记录，不能证明已裁剪");
        if (manifest.PhysicsLink is { } linked)
        {
            if (selection != null && (linked.Selection != selection.Key || selection.Proof == null ||
                selection.Binary != linked.Solvers || selection.Sha256 != linked.Sha256))
                throw new InvalidDataException("package_solver_binding");
            byte[] binary = Read(Path.GetFullPath(Path.Combine(root, SolverPackagingRules.Library)), 32 * 1024 * 1024, linked.Sha256);
            GameNativeImports.Verify(SolverPackagingRules.Library, binary);
            if (SolverPackagingRules.BinaryMarker(binary) != linked.Solvers)
                throw new InvalidDataException("package_solver_marker");
        }
        else if (selection?.Proof != null) throw new InvalidDataException("package_solver_missing_link");
        Summary = new(game.Identity, game.PlanHash, game.ProjectId, game.ProfileId, manifest.Identity.RuntimeMode,
            manifest.Identity.Purpose, receipt?.Target.Job, game.Size, files.Count, indexBytes, archiveSize, archiveHash,
            expanded, receipt?.Artifact?.Evidence, launch, allowed, compiled, active, steps,
            native.Order().ToArray(), managed.Order().ToArray(), types, scopes.ToArray(), receipt?.InstalledRun?.ElapsedMilliseconds);
        SelectionKey = selection?.Key;
        Link = selection?.Proof;
        Assets = InspectAssets(root, token);
        Plugins = BuildModules();
        Files = DescribeFiles();
        if (Files.Sum(f => f.Bytes) != Summary.Bytes) throw new InvalidDataException("package_total");
        GeneratedTypes = generated;
        SceneTypes = sceneTypes;
        Dependencies = dependencies;
        Gaps = gaps;
        if (GamePayload.Verify(root, game.ProjectId, game.ProfileId, game.Identity, token).PlanHash != Summary.Plan)
            throw new InvalidDataException("package_changed");
    }

    private void Archive(string folder, GamePayload game, CancellationToken token)
    {
        string dir = GamePayload.DirectoryPath(folder);
        var proof = JsonSerializer.Deserialize<GameArchive>(Read(Path.Combine(dir, "zip.json"), 16384))
            ?? throw new InvalidDataException("package_zip_receipt");
        if (proof.Payload != game.Identity || proof.Zip != Path.Combine(dir, "NcmaPlayer.zip") ||
            proof.Extracted != Path.Combine(dir, "expanded") || proof.Files != files.Count)
            throw new InvalidDataException("package_zip_identity");
        expanded = GamePayload.Verify(proof.Extracted, game.ProjectId, game.ProfileId, game.Identity, token).Size;
        using var zip = File.OpenRead(proof.Zip);
        WorkflowPhysicalPins.ValidateHandle(zip.SafeFileHandle, false);
        if (zip.Length != proof.Bytes || zip.Length > GamePayload.MaxTotal + (64L << 20) ||
            Convert.ToHexString(SHA256.HashData(zip)) != proof.Sha256) throw new InvalidDataException("package_zip_changed");
        zip.Position = 0;
        using var archive = new ZipArchive(zip, ZipArchiveMode.Read, true);
        if (archive.Entries.Count != files.Count) throw new InvalidDataException("package_zip_count");
        byte[] buffer = new byte[65536];
        foreach (var entry in archive.Entries)
        {
            token.ThrowIfCancellationRequested();
            if (!files.TryGetValue(entry.FullName, out var item) || item.Size != entry.Length ||
                !sizes.TryAdd(item.Path, entry.CompressedLength)) throw new InvalidDataException("package_zip_entry");
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            using var bytes = entry.Open();
            long n = 0;
            int count;
            while ((count = bytes.Read(buffer)) > 0)
            {
                token.ThrowIfCancellationRequested();
                if ((n += count) > entry.Length) throw new InvalidDataException("package_zip_overflow");
                hash.AppendData(buffer, 0, count);
            }
            if (n != item.Size || Convert.ToHexString(hash.GetHashAndReset()) != item.Sha256)
                throw new InvalidDataException("package_zip_digest");
        }
        archiveSize = zip.Length;
        archiveHash = proof.Sha256;
    }
}
