using System.Collections.Immutable;
using Ncma.Assets.Authoring.Storage;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed record ProjectFilePreview(string RelativePath, int Bytes, string Sha256);

/// <summary>One immutable, data-only review. Nothing is created until Commit.</summary>
public sealed class ProjectCreation
{
    private readonly string parent;
    private readonly string parentId;
    private readonly string? emptyId;
    private readonly Dictionary<string, byte[]> files;
    private int consumed;
    public Guid ProjectId { get; } = Guid.NewGuid();
    public string Name { get; }
    public string Target { get; }
    public string ProjectFile => Path.Combine(Target, Name + ".ncmaproject");
    public string Staging => Path.Combine(parent, "ncma-create-" + ProjectId.ToString("N"));
    public ImmutableArray<ProjectFilePreview> Files { get; }
    public const string Template = "3D · A / D 移动";

    public static ProjectCreation Preview(string parentDirectory, string name) => new(parentDirectory, name);

    private ProjectCreation(string directory, string name)
    {
        parent = WorkflowPhysicalPins.Absolute(directory);
        Name = Segment(name);
        Target = WorkflowPhysicalPins.Absolute(Path.Combine(parent, name));
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(parent);
        parentId = pins.ObservedIdentity(parent);
        emptyId = CheckTarget(pins);
        files = StarterProject.Create(name, ProjectId);
        files["out/project-creation.json"] = StarterProject.Json(new
        {
            version = 1, projectId = ProjectId, name, parentId, emptyId,
            entries = files.Select(p => Describe(p.Key, p.Value)).ToArray()
        });
        Files = [.. files.Select(p => Describe(p.Key, p.Value))];
        foreach (var file in Files)
        {
            _ = Full(Target, file.RelativePath);
            _ = Full(Staging, file.RelativePath);
        }
    }

    private static string Full(string root, string relative) =>
        WorkflowPhysicalPins.Absolute(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));

    private static ProjectFilePreview Describe(string path, byte[] bytes) => new(path, bytes.Length, CookGraph.Hash(bytes));

    internal static string Segment(string value, int maxLength = 96)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength || value != value.Trim() ||
            value.StartsWith('.') || value.EndsWith('.') || value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            value.Any(char.IsControl) || !value.IsNormalized())
            throw new ArgumentException("请输入有效的文件名，不能包含路径、控制符或首尾空格。");
        string stem = value.Split('.')[0].TrimEnd().ToUpperInvariant();
        if (stem is "CON" or "NUL" or "AUX" or "PRN" or "CONIN$" or "CONOUT$" ||
            stem.Length == 4 && (stem.StartsWith("LPT", StringComparison.Ordinal) ||
            stem.StartsWith("COM", StringComparison.Ordinal)) && "0123456789¹²³".Contains(stem[3]))
            throw new ArgumentException("Windows 保留名称 " + value);
        return value;
    }

    private string? CheckTarget(WorkflowPhysicalPins pins)
    {
        if (pins.ObservedIdentity(parent) != parentId) throw new IOException("父目录已替换 " + parent);
        var entries = Directory.EnumerateFileSystemEntries(parent, Name, new EnumerationOptions
        {
            MatchCasing = MatchCasing.CaseInsensitive, MatchType = MatchType.Simple, AttributesToSkip = 0,
            IgnoreInaccessible = false
        }).Take(2).ToArray();
        if (entries.Length == 0) return null;
        if (entries.Length != 1 || Path.GetFileName(entries[0]) != Name ||
            (File.GetAttributes(Target) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != FileAttributes.Directory)
            throw new IOException("名称冲突或目录重定向 " + Target);
        pins.Directory(Target);
        if (Directory.EnumerateFileSystemEntries(Target).FirstOrDefault() is { } collision)
            throw new IOException("目标目录非空 " + collision);
        return pins.ObservedIdentity(Target);
    }

    private void CheckContents(string root, bool includeManifest, string? branch = null)
    {
        using var pins = new WorkflowPhysicalPins();
        var expected = new HashSet<string>(StringComparer.Ordinal);
        var top = branch == null ? root : Path.Combine(root,branch);
        var directories = new HashSet<string>(StringComparer.Ordinal) { top };
        foreach (var file in Files)
        {
            if (branch != null && !file.RelativePath.StartsWith(branch + "/",StringComparison.Ordinal)) continue;
            if (!includeManifest && file.RelativePath == Path.GetFileName(ProjectFile)) continue;
            string path = Full(root, file.RelativePath);
            pins.File(path, file.Sha256, file.Bytes);
            expected.Add(path);
            for (var dir = Path.GetDirectoryName(path)!; dir != top; dir = Path.GetDirectoryName(dir)!)
            {
                expected.Add(dir);
                directories.Add(dir);
            }
        }
        foreach (string dir in directories)
            foreach (string path in Directory.EnumerateFileSystemEntries(dir))
                if (!expected.Remove(path)) throw new IOException("项目中出现未经审阅的内容 " + path);
        if (expected.Count != 0) throw new IOException("项目文件已变化 " + expected.First());
        if (!includeManifest) return;
        string manifest = Path.Combine(root, Path.GetFileName(ProjectFile));
        var project = AuthoringProject.Load(manifest);
        var release = project.ReadProfile(StarterProject.Release);
        if (project.ProjectId != ProjectId || project.Name != Name || project.StartupScene != StarterProject.Main ||
            project.ScriptRoot.Value != "Scripts" || release.ProfileId != "release" || release.Purpose != BuildPurpose.Release ||
            release.StartupScene.Value != StarterProject.Main || !release.Scenes.Value.SequenceEqual([StarterProject.Main]))
            throw new InvalidDataException("新建工程复核失败 " + manifest);
        _ = new PluginProjectSnapshot(manifest, scan: true).Analysis.Resolve("release");
    }

    public string Commit() => Commit(null);

    internal string Commit(Action<string>? checkpoint)
    {
        if (Interlocked.Exchange(ref consumed, 1) != 0) throw new InvalidOperationException("请重新预览项目。");
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(parent);
        if (CheckTarget(pins) != emptyId) throw new IOException("目标目录已变化 " + Target);
        var ids = new Dictionary<string, string>(StringComparer.Ordinal);
        bool ownStage = false;
        try
        {
            using (var stage = new WorkflowPhysicalPins())
            {
                stage.Directory(parent);
                stage.CreateStageChild(parent, Path.GetFileName(Staging));
                ownStage = true;
                ids[Staging] = stage.ObservedIdentity(Staging);
                foreach (var item in files.OrderBy(p => p.Key == "out/project-creation.json" ? 0 :
                    p.Key.EndsWith(".ncmaproject", StringComparison.Ordinal) ? 2 : 1))
                {
                    string folder = Staging;
                    string[] parts = item.Key.Split('/');
                    foreach (string part in parts[..^1])
                    {
                        string child = Path.Combine(folder, part);
                        if (!ids.ContainsKey(child))
                        {
                            stage.CreateStageChild(folder, part);
                            ids.Add(child, stage.ObservedIdentity(child));
                        }
                        folder = child;
                    }
                    string path = Full(Staging, item.Key);
                    using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        output.Write(item.Value);
                        output.Flush(true);
                    }
                    stage.File(path, CookGraph.Hash(item.Value), item.Value.Length);
                    checkpoint?.Invoke(item.Key);
                }
                CheckContents(Staging, true);
            }
            checkpoint?.Invoke("publish");
            if (CheckTarget(pins) != emptyId) throw new IOException("目标目录已变化 " + Target);
            CheckContents(Staging, true);
            if (emptyId is null)
            {
                using var staged = MoveLease(Staging, ids[Staging]);
                staged.Rename(Target);
                ownStage = false;
            }
            else PublishIntoEmpty(ids,checkpoint);
            CheckContents(Target, true);
            return ProjectFile;
        }
        catch (Exception error) when (ownStage)
        {
            throw new IOException($"创建中断。已保留暂存目录 {Staging} 和目标 {Target}。{error.Message}", error);
        }
    }

    private static WindowsAssetFile MoveLease(string directory, string identity)
    {
        var lease = WindowsAssetFile.ForDirectoryMove(directory);
        if (identity.StartsWith(lease.Identity + ":", StringComparison.Ordinal)) return lease;
        lease.Dispose();
        throw new IOException("暂存目录已替换 " + directory);
    }

    // Preserve the existing empty directory's ACL and physical identity. Publish
    // only owned top-level folders, without replacement. The manifest goes last.
    private void PublishIntoEmpty(Dictionary<string, string> ids, Action<string>? checkpoint)
    {
        using var stage = new WorkflowPhysicalPins();
        stage.Directory(Staging);
        if (stage.ObservedIdentity(Staging) != ids[Staging]) throw new IOException("暂存目录已变化 " + Staging);
        var moved = new Stack<(string From, string To)>();
        try
        {
            foreach (var directory in ids.Keys.Where(p => Path.GetDirectoryName(p) == Staging))
            {
                string destination = Path.Combine(Target, Path.GetFileName(directory));
                using var lease = MoveLease(directory, ids[directory]);
                lease.Rename(destination);
                moved.Push((directory, destination));
                checkpoint?.Invoke("published:" + Path.GetFileName(directory));
            }
            CheckContents(Target, false);
            string name = Path.GetFileName(ProjectFile);
            using var manifest = WindowsAssetFile.Open(Path.Combine(Staging, name));
            if (manifest.Hash(65536) != CookGraph.Hash(files[name])) throw new IOException("项目清单已变化 " + name);
            manifest.Rename(ProjectFile);
        }
        catch
        {
            // A new user file inside a published folder must stay at its original
            // location. Never move an unreviewed subtree back into staging.
            foreach (var item in moved) CheckContents(Target, false, Path.GetFileName(item.To));
            foreach (var item in moved)
            {
                using var lease = MoveLease(item.To, ids[item.From]);
                lease.Rename(item.From);
            }
            throw;
        }
        stage.Dispose();
        using var empty = MoveLease(Staging, ids[Staging]);
        empty.Delete(); // Windows only permits removal of this exact, now empty directory.
    }
}
