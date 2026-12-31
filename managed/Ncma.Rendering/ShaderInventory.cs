using System.Security.Cryptography;
using System.Text;
using Ncma.Assets;
using Ncma.Runtime;

namespace Ncma.Rendering;

// Both the build-time compiler and SDK admission compute this from closed, hash-verified inputs.
// The marker is read as data from a PE image. No SDK code runs while reviewing an export.
public static class ShaderInventory
{
    public static string Check(GraphicsBackend backend, IReadOnlyDictionary<string, byte[]> files)
    {
        const string main = "assets/shaders/defaults.json";
        var used = new HashSet<string>(StringComparer.Ordinal);
        byte[] Take(string path)
        {
            if (!used.Add(path) || !files.TryGetValue(path, out var bytes))
                throw new InvalidDataException($"shader_inventory_file:{backend}:{path}");
            return bytes;
        }
        void ProgramFile(string path, string hash, string profile, bool shadow, bool skin)
        {
            var package = RuntimeShaderPackage.Preflight(Take(path), hash);
            if (package.Backend != backend || package.Profile.ToString() != profile ||
                package.Shadows != shadow || package.Skinning != skin)
                throw new InvalidDataException($"shader_inventory_program:{backend}:{path}");
        }
        var selection = ShaderPackageSelection.Decode(Take(main));
        foreach (var row in selection.Packages)
            ProgramFile(row.Path, row.Sha256, row.Profile, row.Shadows, row.Skinning);
        var high = ShadowLibrarySelection.Decode(Take(ShadowLibrarySelection.IndexPath));
        foreach (var row in high.Programs)
            ProgramFile(row.Path, row.Sha256, row.Profile, true, row.Skinning);
        var post = PostProcessLibrarySelection.Decode(Take(PostProcessLibrarySelection.IndexPath));
        foreach (var row in post.Tones)
            ProgramFile(row.Path, row.Sha256, row.Profile, row.Shadows, row.Skinning);
        foreach (var row in post.Programs)
            if (PostProcessPackage.Preflight(Take(row.Path), row.Sha256).Backend != backend)
                throw new InvalidDataException($"shader_inventory_post:{backend}:{row.Path}");
        if (selection.Packages.Length != 9 ||
            !used.SetEquals(files.Keys.Where(path => path.StartsWith("assets/", StringComparison.Ordinal))))
            throw new InvalidDataException($"shader_inventory_closure:{backend}");
        string entries = string.Concat(used.Order(StringComparer.Ordinal).Select(path =>
            path + "=" + Convert.ToHexString(SHA256.HashData(files[path])) + "\n"));
        return "NCMA_PROGRAMS_V2:" + backend.Key() + ":" +
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(entries)));
    }
}
