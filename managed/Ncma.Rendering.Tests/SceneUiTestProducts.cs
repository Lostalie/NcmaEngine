using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;

// Test-only selection for Package-M2_7.ps1 -IsolatedIndex. Never replace the
// installed editor or change the legacy verification index to run a UI suite.
internal static class SceneUiTestProducts
{
    internal static JsonDocument Open(string repo, string configuration)
    {
        var selection = Environment.GetEnvironmentVariable("NCMA_TEST_UI_PACKAGES");
        if (selection is null)
            return JsonDocument.Parse(File.ReadAllBytes(Path.Combine(repo, "out/verification/m2-7", configuration, "packages.json")));

        var parts = selection.Split(',');
        if (configuration is not ("Debug" or "Release") || parts.Length != 3 ||
            !Guid.TryParseExact(parts[0], "N", out var id) || id.ToString("N") != parts[0] ||
            parts.Skip(1).Any(h => h.Length != 64 || !h.All(char.IsAsciiHexDigit)))
            throw new InvalidDataException("Expected package run ID, index SHA256 and source SHA256.");

        var root = Path.GetFullPath(Path.Combine(repo, "out/package/m2-7", configuration, parts[0]));
        var bytes = Read(Path.Combine(root, "packages.json"), 64 * 1024);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != parts[1])
            throw new InvalidDataException("Scene UI package index changed.");
        var index = JsonDocument.Parse(bytes);
        try
        {
            var data = index.RootElement;
            string Field(string key) => data.GetProperty(key).GetString() ?? throw new InvalidDataException(key);
            string capture = Field("capturedBuildRoot");
            if (data.GetProperty("schemaVersion").GetInt32() != 1 || Field("sourceInputsSha256") != parts[2] ||
                !Guid.TryParseExact(Path.GetFileName(capture), "N", out var captureId) ||
                capture != Path.GetFullPath(Path.Combine(repo, "out/captured-build", captureId.ToString("N"))))
                throw new InvalidDataException("Invalid isolated Scene UI source.");
            var manifest = Read(Path.Combine(capture, "capture.json"), 16 * 1024 * 1024);
            using var source = JsonDocument.Parse(manifest);
            if (Convert.ToHexString(SHA256.HashData(manifest)) != Field("captureManifestSha256") ||
                source.RootElement.GetProperty("sourceInputsSha256").GetString() != parts[2])
                throw new InvalidDataException("Scene UI source capture changed.");

            foreach (var (key, name) in new[] { ("editor", "editor"), ("playerDx11", "player-dx11"),
                ("playerNull", "player-null"), ("playerNullPhysics", "player-null-physics"),
                ("playerDx11Physics", "player-dx11-physics") })
            {
                var product = Path.Combine(root, name);
                if (Field(key) != product) throw new InvalidDataException(key);
                using var file = JsonDocument.Parse(Read(Path.Combine(product, DeploymentManifest.FileName), 4 * 1024 * 1024));
                var item = file.RootElement;
                if (item.GetProperty("configuration").GetString() != configuration ||
                    item.GetProperty("capturedBuildRoot").GetString() != capture ||
                    item.GetProperty("captureManifestSha256").GetString() != Field("captureManifestSha256") ||
                    item.GetProperty("sourceInputsSha256").GetString() != parts[2])
                    throw new InvalidDataException("Mixed Scene UI product origins.");
            }
            // Each consumer still validates the complete deployment before use.
            Console.WriteLine($"Scene UI isolated packages {configuration} {selection}");
            return index;
        }
        catch { index.Dispose(); throw; }
    }

    private static byte[] Read(string path, int limit)
    {
        for (string? part = path; part != null; part = Path.GetDirectoryName(part))
            if ((File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Linked product evidence.");
        using var file = File.OpenRead(path);
        if (file.Length <= 0 || file.Length > limit) throw new InvalidDataException("Product evidence size.");
        byte[] bytes = new byte[(int)file.Length];
        file.ReadExactly(bytes);
        return bytes;
    }
}
