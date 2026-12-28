using Ncma.Application;

namespace Ncma.Export;

// Publication is always a named child of an existing local directory. A user file
// or even an empty, unrecognized destination directory is never taken over.
public static class ExportOutput
{
    public static string Check(string destination, string projectRoot)
    {
        string path = GamePayload.DirectoryPath(destination, allowMissingLeaf: true);
        static bool Contains(string parent, string candidate) =>
            candidate.Equals(parent, StringComparison.OrdinalIgnoreCase) ||
            candidate.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        string editor = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        if (Contains(projectRoot, path) || Contains(path, projectRoot) ||
            Contains(editor, path) || Contains(path, editor) || Path.GetDirectoryName(path)!.Length <= 3 ||
            path.Length > 760) throw new InvalidDataException("export_destination_protected");
        var parts = path[3..].Split(Path.DirectorySeparatorChar);
        for (int i = 0; i < parts.Length; ++i)
        {
            string part = parts[i].ToLowerInvariant();
            if (part is ".git" or ".nuget" or ".vs" or "obj" or "bin" or "managed" or "engine" or
                "assets" or "cache" or ".cache" or "scripts" or "plugins" or "settings" or "windows" or
                "program files" or "program files (x86)" or "programdata" or "appdata" ||
                part.StartsWith(".ncma-", StringComparison.Ordinal) || part.Contains('~'))
                throw new InvalidDataException("export_destination_protected");
        }
        return path;
    }
}
