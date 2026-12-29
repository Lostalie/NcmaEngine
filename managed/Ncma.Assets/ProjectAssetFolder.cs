namespace Ncma.Assets;

// A loose project may store the canonical assets/ namespace under either the
// v1 directory assets or the v2 directory Assets. The choice is made once per
// capture, never per file. Derived stores and shipping packages are unchanged.
public sealed class ProjectAssetFolder
{
    private readonly string root;
    public string Name { get; }
    public string DirectoryPath => Path.Combine(root, Name);

    public ProjectAssetFolder(string projectRoot)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(projectRoot));
        var options = new EnumerationOptions
        {
            MatchType = MatchType.Simple, MatchCasing = MatchCasing.CaseInsensitive,
            AttributesToSkip = 0, IgnoreInaccessible = false
        };
        var entries = Directory.EnumerateFileSystemEntries(root,"assets",options).Take(2).ToArray();
        Name = entries.Length == 0 ? "assets" : Path.GetFileName(entries[0]);
        if (entries.Length > 1 || Name is not ("assets" or "Assets") ||
            entries.Length != 0 && (File.GetAttributes(entries[0]) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) !=
                FileAttributes.Directory)
            throw new ArgumentException("Missing, ambiguous or redirected project asset directory.");
    }

    public string Physical(string logical)
    {
        if (logical == "assets") return Name;
        return Name + AssetPaths.Validate(logical)["assets".Length..];
    }

    public string Logical(string absolute)
    {
        string relative = Path.GetRelativePath(root,absolute).Replace('\\','/');
        AssetPaths.Validate(relative, Name);
        return "assets" + relative[Name.Length..];
    }
}
