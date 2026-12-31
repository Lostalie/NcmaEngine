using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ncma.Application;
using Ncma.Editor.Services;

namespace Ncma.Export;

public enum ExportStep
{
    Staging, Staged, StageLaunch, StageVerified, BackupIntent, BackedUp,
    SwitchIntent, Installed, InstalledLaunch, Completed,
    RollbackIntent, Quarantined, Restored, Cancelled, Failed, RecoveryRequired
}

public sealed record ExportGraphics(string Requested, string? Actual, string? Adapter, string? Driver,
    string? ApiVersion, bool? Validation, string? FailedStage);

public sealed record ExportLaunch(int ProcessId, bool Exited, int? ExitCode, ulong Frames, ulong Ticks,
    string Reason, string? ReportHash, long ElapsedMilliseconds)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExportGraphics? Graphics { get; init; }
    public bool Passed => ProcessId > 0 && Exited && ExitCode == 0 && Frames > 0 && Ticks > 0 &&
        Reason == "window_closed" && ReportHash is { Length: 64 } && ReportHash.All(char.IsAsciiHexDigitUpper);
}

public sealed record ExportArtifact(string Identity, string DirectoryIdentity, long Size, int Files,
    string Manifest, string Evidence, int CacheHits, int CacheMisses);
public sealed record ExportTarget(Guid Job, Guid Project, string Profile, string Destination, string ParentIdentity,
    string JobIdentity, string Plan, string Inputs, string Recipe, string Toolchain, string Approval,
    string? OldIdentity, string? OldDirectory);
public sealed record ExportReceipt(int Schema, ExportTarget Target, int Sequence, string Previous, ExportStep Step,
    long ElapsedMilliseconds, DateTimeOffset Created, ExportArtifact? Artifact, string? InstallApproval,
    ExportLaunch? CandidateRun, ExportLaunch? InstalledRun, string? Diagnostic)
{
    [JsonIgnore] public string Identity => ExportJournal.Digest(ExportJournal.Encode(this));
    [JsonIgnore] public string Folder => ExportJournal.Location(Target.Destination, Target.Job);
    [JsonIgnore] public string Staging => Path.Combine(Folder, "payload");
    [JsonIgnore] public string Backup => Path.Combine(Folder, "previous");
    [JsonIgnore] public string Rejected => Path.Combine(Folder, "rejected");
    [JsonIgnore] public bool RequiresRecovery => Step is ExportStep.BackupIntent or ExportStep.BackedUp or
        ExportStep.SwitchIntent or ExportStep.Installed or ExportStep.InstalledLaunch or ExportStep.RollbackIntent or
        ExportStep.Quarantined or ExportStep.RecoveryRequired;
}

// One fixed-drive journal namespace per output. Each transition has its own
// write-once, flushed record. A torn record, broken chain, or unknown job
// stops reconciliation; a crash is never interpreted as an implicit approval.
internal sealed class ExportJournal : IDisposable
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        MaxDepth = 12, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter<ExportStep>(allowIntegerValues: false) }
    };
    private readonly WorkflowPhysicalPins pins = new();
    private readonly FileStream gate;
    private readonly string destination;
    private readonly Stopwatch timer = Stopwatch.StartNew();
    private long prior;
    public string Area { get; }
    public ExportReceipt Current { get; private set; } = null!;
    internal static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    internal static byte[] Encode(ExportReceipt receipt) => JsonSerializer.SerializeToUtf8Bytes(receipt, Json);
    internal static string Control(string target) => Path.Combine(Path.GetDirectoryName(target)!,
        ".ncma-release-" + Digest(Encoding.UTF8.GetBytes(Path.GetFileName(target).ToUpperInvariant())));
    internal static string Location(string target, Guid job) => Path.Combine(Control(target), job.ToString("N"));
    internal static string Stamp(string folder)
    {
        using var identity = new WorkflowPhysicalPins();
        identity.Directory(folder);
        return identity.ObservedIdentity(folder);
    }

    internal ExportJournal(string output, string parentIdentity, bool create)
    {
        destination = GamePayload.DirectoryPath(output, true);
        string parent = Path.GetDirectoryName(destination)!;
        FileStream? access = null;
        try
        {
            pins.Directory(parent);
            if (pins.ObservedIdentity(parent) != parentIdentity) throw new IOException("export_parent_replaced");
            Area = Control(destination);
            if (create && !Directory.Exists(Area)) pins.CreateStageChild(parent, Path.GetFileName(Area));
            else pins.Directory(Area);
            string path = Path.Combine(Area, "gate");
            access = File.Open(path, create ? FileMode.OpenOrCreate : FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            WorkflowPhysicalPins.ValidateHandle(access.SafeFileHandle, false);
            if (access.Length != 0 || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("export_gate_occupied");
            gate = access;
        }
        catch { access?.Dispose(); pins.Dispose(); throw; }
    }

    private static bool Allowed(ExportStep from, ExportStep to) => (from, to) switch
    {
        (ExportStep.Staging, ExportStep.Staged) or
        (ExportStep.Staged, ExportStep.StageLaunch) or
        (ExportStep.StageLaunch, ExportStep.StageVerified) or
        (ExportStep.StageVerified, ExportStep.BackupIntent or ExportStep.SwitchIntent) or
        (ExportStep.BackupIntent, ExportStep.BackedUp) or
        (ExportStep.BackedUp, ExportStep.SwitchIntent) or
        (ExportStep.SwitchIntent, ExportStep.Installed) or
        (ExportStep.Installed, ExportStep.InstalledLaunch) or
        (ExportStep.InstalledLaunch, ExportStep.Completed) or
        (ExportStep.RollbackIntent, ExportStep.Quarantined or ExportStep.Restored) or
        (ExportStep.Quarantined, ExportStep.Restored) => true,
        (ExportStep.Staging or ExportStep.Staged or ExportStep.StageLaunch or ExportStep.StageVerified or
            ExportStep.BackupIntent or ExportStep.SwitchIntent, ExportStep.Cancelled or ExportStep.Failed) => true,
        (ExportStep.BackupIntent or ExportStep.BackedUp or ExportStep.SwitchIntent or ExportStep.Installed or
            ExportStep.InstalledLaunch or ExportStep.RollbackIntent or ExportStep.Quarantined or ExportStep.RecoveryRequired,
            ExportStep.RollbackIntent or ExportStep.RecoveryRequired) => true,
        _ => false
    };

    private static void Validate(ExportReceipt? before, ExportReceipt record)
    {
        var t = record.Target;
        if (record.Schema != 1 || t is null || t.Job == Guid.Empty || t.Project == Guid.Empty ||
            record.Sequence != (before?.Sequence ?? 0) + 1 ||
            record.Previous != (before?.Identity ?? new string('0', 64)) ||
            record.ElapsedMilliseconds < (before?.ElapsedMilliseconds ?? 0) ||
            (before is null ? record.Step != ExportStep.Staging :
             t != before.Target || !Allowed(before.Step, record.Step) ||
             before.Artifact != null && record.Artifact != before.Artifact ||
             before.InstallApproval != null && before.InstallApproval != record.InstallApproval ||
             before.CandidateRun != null && before.CandidateRun != record.CandidateRun ||
             before.InstalledRun != null && before.InstalledRun != record.InstalledRun) ||
            (t.OldIdentity is null) != (t.OldDirectory is null) ||
            record.Step is not (ExportStep.Staging or ExportStep.Cancelled or ExportStep.Failed) && record.Artifact is null ||
            record.Step is ExportStep.Completed && (record.CandidateRun?.Passed != true || record.InstalledRun?.Passed != true) ||
            record.Diagnostic?.Length > 128)
            throw new InvalidDataException("export_record_invalid");
        foreach (string hash in new[] { t.Plan, t.Inputs, t.Recipe, t.Toolchain, t.Approval })
            WorkflowEvidenceRules.Hash(hash);
        if (t.OldIdentity != null) WorkflowEvidenceRules.Hash(t.OldIdentity);
    }

    internal ExportReceipt ReadJob(Guid job)
    {
        string folder = Location(destination, job);
        string id = Stamp(folder);
        string logs = GamePayload.DirectoryPath(Path.Combine(folder, "journal"));
        var files = Directory.EnumerateFileSystemEntries(logs).Take(65).Order(StringComparer.Ordinal).ToArray();
        if (files.Length is 0 or > 64) throw new InvalidDataException("export_record_count");
        using var reads = new WorkflowPhysicalPins(64);
        ExportReceipt? result = null;
        for (int i = 0; i < files.Length; ++i)
        {
            string path = files[i];
            if (Path.GetFileName(path) != $"{i + 1:D3}.json") throw new InvalidDataException("export_record_gap");
            var observed = reads.Observe(path, 32768);
            byte[] bytes = File.ReadAllBytes(path);
            var next = JsonSerializer.Deserialize<ExportReceipt>(bytes, Json) ?? throw new InvalidDataException("export_record_null");
            Validate(result, next);
            if (next.Target.Destination != destination || next.Target.Job != job || next.Target.JobIdentity != id ||
                next.Target.ParentIdentity != pins.ObservedIdentity(Path.GetDirectoryName(destination)!) ||
                next.Identity != observed.Sha256 || !bytes.AsSpan().SequenceEqual(Encode(next)))
                throw new InvalidDataException("export_record_identity");
            result = next;
        }
        return result!;
    }

    internal IEnumerable<ExportReceipt> History()
    {
        int jobs = 0;
        foreach (var path in Directory.EnumerateFileSystemEntries(Area))
        {
            string name = Path.GetFileName(path);
            if (name == "gate" || name == "cook-cache") continue;
            if (!Guid.TryParseExact(name, "N", out var job) || ++jobs > 4096)
                throw new InvalidDataException("export_unknown_job");
            yield return ReadJob(job);
        }
    }

    internal void Start(ExportPlan plan, string tools, string approval)
    {
        if (History().Any(r => r.RequiresRecovery)) throw new IOException("export_pending_recovery");
        Guid job = Guid.NewGuid();
        string folder = pins.CreateStageChild(Area, job.ToString("N"));
        pins.CreateStageChild(folder, "journal");
        var target = new ExportTarget(job, plan.Profile.ProjectId, plan.Options.ProfileId, destination, plan.ParentIdentity,
            pins.ObservedIdentity(folder), plan.Hash, plan.InputHash, plan.RecipeHash, tools, approval,
            plan.Previous?.Identity, plan.Previous?.DirectoryIdentity);
        Append(new(1, target, 0, "", ExportStep.Staging, 0, default, null, null, null, null, null));
    }

    internal void Resume(ExportReceipt expected)
    {
        pins.Directory(expected.Folder);
        pins.Directory(Path.Combine(expected.Folder, "journal"));
        var current = ReadJob(expected.Target.Job);
        if (current != expected || History().Any(r => r.Target.Job != current.Target.Job && r.RequiresRecovery))
            throw new IOException("export_journal_changed");
        Current = current;
        prior = current.ElapsedMilliseconds;
    }

    internal ExportReceipt Step(ExportStep next, string? diagnostic = null, ExportArtifact? artifact = null,
        string? approval = null, ExportLaunch? stage = null, ExportLaunch? installed = null)
        => Append(Current with { Step = next, Diagnostic = diagnostic, Artifact = artifact ?? Current.Artifact,
            InstallApproval = approval ?? Current.InstallApproval,
            CandidateRun = stage ?? Current.CandidateRun, InstalledRun = installed ?? Current.InstalledRun });

    private ExportReceipt Append(ExportReceipt next)
    {
        var record = next with { Previous = Current?.Identity ?? new string('0', 64),
            Sequence = (Current?.Sequence ?? 0) + 1, Created = DateTimeOffset.UtcNow,
            ElapsedMilliseconds = checked(prior + timer.ElapsedMilliseconds) };
        Validate(Current, record);
        string file = Path.Combine(record.Folder, "journal", $"{record.Sequence:D3}.json");
        var bytes = Encode(record);
        if (bytes.Length > 32768 || record.Sequence > 64) throw new IOException("export_journal_budget");
        using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            output.Write(bytes);
            output.Flush(true);
        }
        return Current = record;
    }

    public void Dispose() { gate.Dispose(); pins.Dispose(); }
}
