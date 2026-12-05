using System.Text;

// Test reports use the explicit, verified build configuration, never directory names.
internal static class AnimationReportPaths
{
    internal static string ResolveConfiguration(string? compiled, string? requested)
    {
        RequireConfiguration(compiled);
        if (requested is null) return compiled!;
        RequireConfiguration(requested);
        if (!string.Equals(compiled, requested, StringComparison.Ordinal))
            throw new ArgumentException("Requested test configuration does not match the compiled assembly.");
        return requested;
    }

    internal static string WeightsPath(string repository, string configuration)
    {
        RequireConfiguration(configuration);
        return Path.Combine(Path.GetFullPath(repository), "out", "verification", "m6-6", $"weights-{configuration}.json");
    }

    internal static void WriteWeights(string repository, string configuration, string json)
    {
        string path = WeightsPath(repository, configuration);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // A repeated run must use a fresh evidence root, not replace a prior report.
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static void RequireConfiguration(string? configuration)
    {
        if (configuration is not ("Debug" or "Release"))
            throw new ArgumentException("Animation test configuration must be exactly Debug or Release.");
    }
}

internal static class AnimationReportPathsTests
{
    internal static void Add(List<(string, Action)> cases, string repository)
    {
        cases.Add(("Report configuration uses compiled metadata and rejects invalid or mismatched requests", () =>
        {
            foreach (string configuration in new[] { "Debug", "Release" })
            {
                Check(AnimationReportPaths.ResolveConfiguration(configuration, null) == configuration);
                Check(AnimationReportPaths.ResolveConfiguration(configuration, configuration) == configuration);
                string other = configuration == "Debug" ? "Release" : "Debug";
                Reject<ArgumentException>(() => AnimationReportPaths.ResolveConfiguration(configuration, other));
            }
            foreach (string? invalid in new string?[] { null, "", "debug", "release", " Debug", "Release ", "../Release", "Debug/Release", "RelWithDebInfo" })
            {
                Reject<ArgumentException>(() => AnimationReportPaths.ResolveConfiguration(invalid, null));
                if (invalid is not null)
                {
                    Reject<ArgumentException>(() => AnimationReportPaths.ResolveConfiguration("Debug", invalid));
                    Reject<ArgumentException>(() => AnimationReportPaths.WeightsPath(repository, invalid));
                }
            }
        }));
        cases.Add(("Report paths distinguish configurations even under NcmaEngineRelease and Debug ancestors", () =>
        {
            foreach (string ancestor in new[] { "NcmaEngineRelease", "Debug", "Release/Debug", "ReleaseCandidate" })
            {
                string root = Path.GetFullPath(Path.Combine(repository, ancestor));
                string debug = AnimationReportPaths.WeightsPath(root, "Debug");
                string release = AnimationReportPaths.WeightsPath(root, "Release");
                Check(debug == Path.Combine(root, "out", "verification", "m6-6", "weights-Debug.json"));
                Check(release == Path.Combine(root, "out", "verification", "m6-6", "weights-Release.json"));
                Check(!string.Equals(debug, release, StringComparison.OrdinalIgnoreCase));
            }
        }));
        cases.Add(("Report publication preserves both configurations and rejects overwriting old evidence", () =>
        {
            string root = Path.Combine(repository, "out", "verification", "m6-6", "report-path-tests", Guid.NewGuid().ToString("N"), "NcmaEngineRelease");
            const string debugJson = "{\"configuration\":\"Debug\"}";
            const string releaseJson = "{\"configuration\":\"Release\"}";
            AnimationReportPaths.WriteWeights(root, "Debug", debugJson);
            byte[] debug = File.ReadAllBytes(AnimationReportPaths.WeightsPath(root, "Debug"));
            AnimationReportPaths.WriteWeights(root, "Release", releaseJson);
            byte[] release = File.ReadAllBytes(AnimationReportPaths.WeightsPath(root, "Release"));
            Reject<IOException>(() => AnimationReportPaths.WriteWeights(root, "Debug", "replacement"));
            Reject<IOException>(() => AnimationReportPaths.WriteWeights(root, "Release", "replacement"));
            Check(debug.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(debugJson)));
            Check(release.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(releaseJson)));
            Check(debug.AsSpan().SequenceEqual(File.ReadAllBytes(AnimationReportPaths.WeightsPath(root, "Debug"))));
            Check(release.AsSpan().SequenceEqual(File.ReadAllBytes(AnimationReportPaths.WeightsPath(root, "Release"))));
            Check(Directory.GetFiles(Path.GetDirectoryName(AnimationReportPaths.WeightsPath(root, "Debug"))!).Length == 2);
        }));
    }

    private static void Check(bool value)
    {
        if (!value) throw new Exception("Animation report path assertion failed.");
    }

    private static void Reject<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new Exception($"Expected {typeof(T).Name}.");
    }
}
