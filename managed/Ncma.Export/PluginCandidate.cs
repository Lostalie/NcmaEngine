namespace Ncma.Export;

// The host grants access to one specific file, never to a search path supplied by a plugin.
public sealed class PluginCandidate
{
    public PluginSource Source { get; }
    public PluginManifest Manifest { get; }

    private PluginCandidate(PluginSource source, PluginManifest manifest)
        => (Source, Manifest) = (source, manifest);

    public static PluginCandidate Read(PluginSource source, string approvedFile)
    {
        if (source is not (PluginSource.Engine or PluginSource.Shared or PluginSource.ThirdParty))
            throw new ArgumentOutOfRangeException(nameof(source));
        var files = new ProjectFiles(approvedFile, ".ncplugin");
        return new(source, PluginReader.ReadManifest(files, files.ProjectFile));
    }
}
