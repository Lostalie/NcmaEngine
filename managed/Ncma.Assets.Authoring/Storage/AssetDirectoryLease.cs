namespace Ncma.Assets.Authoring.Storage;

internal sealed class AssetDirectoryLease : IDisposable
{
    private readonly List<WindowsAssetFile> _handles = [];
    public AssetDirectoryLease(AssetProjectPaths paths, IEnumerable<string> relativePaths)
    {
        try
        {
            var directories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string relative in relativePaths)
            {
                string canonical = relative.StartsWith("out/asset-authoring/", StringComparison.Ordinal)
                    ? AssetPaths.Validate(relative, "out/asset-authoring") : relative.StartsWith("out/assets/", StringComparison.Ordinal)
                    ? AssetPaths.Validate(relative, "out/assets") : paths.Sources.Physical(relative);
                string full = Path.Combine(paths.Root, canonical.Replace('/', Path.DirectorySeparatorChar));
                for (DirectoryInfo? directory = new(Path.GetDirectoryName(full)!); directory is not null; directory = directory.Parent)
                    directories.Add(directory.FullName);
            }
            foreach (string directory in directories.OrderBy(p => p.Length)) _handles.Add(WindowsAssetFile.Open(directory, directory: true));
            foreach (string relative in relativePaths)
                if (relative.StartsWith("out/asset-authoring/", StringComparison.Ordinal)) paths.ResolveCache(relative);
                else if (relative.StartsWith("out/assets/", StringComparison.Ordinal)) paths.ResolveDerived(relative); else paths.Resolve(relative);
        }
        catch { Dispose(); throw; }
    }
    public void Dispose() { for (int i = _handles.Count - 1; i >= 0; i--) _handles[i].Dispose(); _handles.Clear(); }
}
