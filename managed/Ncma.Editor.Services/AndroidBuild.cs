using System.Diagnostics;
using System.Text.Json;
using Ncma.Mobile;

namespace Ncma.Editor.Services;

public sealed record AndroidPackage(string Path, long Bytes, string Sha256, string Certificate);

/// <summary>Locate the trusted engine checkout from the running binary, never the opened project or working directory.</summary>
public sealed partial class AndroidBuildTools
{
    private sealed record Settings(string PowerShell, string AndroidSdk, string JavaSdk, string OfflineSource,
        string? PackageCache, string? WorkloadRoot);
    private readonly Settings settings;
    private readonly string script, scriptHash, config, configHash, repo;
    private string? sceneToolHash;
    internal string Scratch => Path.GetDirectoryName(config)!;
    public string Description => $"API 34 · Build Tools 35.0.0 · {settings.AndroidSdk} · JDK {settings.JavaSdk}";

    public static AndroidBuildTools Discover()
    {
        for (var at = new DirectoryInfo(AppContext.BaseDirectory); at != null; at = at.Parent)
            if (File.Exists(Path.Combine(at.FullName, "platforms", "Android", "Player", "Ncma.Android.csproj")) &&
                File.Exists(Path.Combine(at.FullName, "scripts", "Build-Android.ps1")))
                return new(at.FullName);
        throw new InvalidOperationException("请从引擎源码工作区运行编辑器，也可单独导出构建输入。");
    }

    public static AndroidBuildTools Discover(AndroidTarget target)
    {
        var result=Discover();
        if (target.Scene3D)
        {
            string manifest=Path.Combine(result.Scratch,"scene-tools.json");
            if (!File.Exists(manifest))
                throw new InvalidDataException("请先运行 scripts/Build-AndroidSceneNative.ps1 准备 Vulkan、Jolt 与模型导入工具。");
            using var pins=new WorkflowPhysicalPins();
            result.sceneToolHash=pins.Observe(manifest,16384).Sha256;
        }
        return result;
    }

    private AndroidBuildTools(string root)
    {
        repo = root;
        script = Path.Combine(repo, "scripts", "Build-Android.ps1");
        config = Path.Combine(repo, "out", "android", "toolchain.json");
        if (!File.Exists(config))
            throw new InvalidDataException("尚未配置 Android 工具链。请运行 scripts/Configure-Android.ps1。");
        using var pins = new WorkflowPhysicalPins();
        scriptHash = pins.Observe(script, 131072).Sha256;
        configHash = pins.Observe(config, 16384).Sha256;
        settings = JsonSerializer.Deserialize<Settings>(File.ReadAllBytes(config), FlatContent.Json)
            ?? throw new InvalidDataException("android_toolchain_config");
        if (string.IsNullOrEmpty(settings.PowerShell) || string.IsNullOrEmpty(settings.AndroidSdk) ||
            string.IsNullOrEmpty(settings.JavaSdk) || string.IsNullOrEmpty(settings.OfflineSource) ||
            !Path.GetFileName(settings.PowerShell).Equals("pwsh.exe",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("android_toolchain_paths");
        foreach (var path in new[] { settings.AndroidSdk, settings.JavaSdk, settings.OfflineSource,
                                     settings.PackageCache, settings.WorkloadRoot })
            if (path != null && !Directory.Exists(WorkflowPhysicalPins.Absolute(path)))
                throw new DirectoryNotFoundException(path);
        foreach (var file in new[] { settings.PowerShell, Path.Combine(settings.JavaSdk, "bin", "java.exe"),
                     Path.Combine(settings.AndroidSdk, "platforms", "android-34", "android.jar"),
                     Path.Combine(settings.AndroidSdk, "build-tools", "35.0.0", "aapt2.exe"),
                     Path.Combine(settings.AndroidSdk, "build-tools", "35.0.0", "apksigner.bat") })
            if (!File.Exists(WorkflowPhysicalPins.Absolute(file))) throw new FileNotFoundException("缺少工具 " + file);
    }

    internal async Task<AndroidPackage> Run(AndroidReview review, string stage, string parentIdentity, CancellationToken stop,
        string? sceneHash = null)
    {
        using var pins = new WorkflowPhysicalPins();
        pins.File(config, configHash);
        pins.File(script, scriptHash);
        string parent = Path.GetDirectoryName(review.Destination)!;
        pins.Directory(parent);
        if (pins.ObservedIdentity(parent) != parentIdentity) throw new IOException("android_parent_changed");
        var start = new ProcessStartInfo(settings.PowerShell)
        {
            WorkingDirectory = repo, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardError = true, RedirectStandardOutput = true,
            StandardErrorEncoding = System.Text.Encoding.UTF8, StandardOutputEncoding = System.Text.Encoding.UTF8
        };
        foreach (string arg in new[] { "-NoLogo", "-NoProfile", "-NonInteractive", "-File", script,
            "-EditorBuild", "-Stage", stage, "-ApprovedHash", review.Hash, "-Output", review.Destination,
            "-OfflineSource", settings.OfflineSource, "-JavaSdk", settings.JavaSdk, "-AndroidSdk", settings.AndroidSdk })
            start.ArgumentList.Add(arg);
        if (sceneHash != null)
        {
            start.ArgumentList.Add("-SceneDerivedHash");
            start.ArgumentList.Add(sceneHash);
        }
        var env = start.Environment;
        env["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        env["DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"] = "true";
        env["MSBUILDDISABLENODEREUSE"] = "1";
        if (settings.PackageCache != null) env["NUGET_PACKAGES"] = settings.PackageCache;
        if (settings.WorkloadRoot != null)
            env["DOTNETSDK_WORKLOAD_PACK_ROOTS"] = settings.WorkloadRoot + ";" +
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet");
        stop.ThrowIfCancellationRequested();
        using var child = Process.Start(start) ?? throw new IOException("无法启动 PowerShell 7。");
        var output = child.StandardOutput.ReadToEndAsync();
        var errors = child.StandardError.ReadToEndAsync();
        using var cancel = stop.Register(() =>
        {
            try { if (!child.HasExited) child.Kill(entireProcessTree: true); }
            catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        });
        await child.WaitForExitAsync().ConfigureAwait(false);
        var log = (await output.ConfigureAwait(false)) + (await errors.ConfigureAwait(false));
        if (child.ExitCode != 0)
        {
            stop.ThrowIfCancellationRequested();
            throw new IOException("Android 构建失败 " + log.Trim());
        }

        // A successful process exit alone is not a verified package.
        string apk = Path.Combine(review.Destination, review.Target.ApplicationId + ".apk");
        string receipt = Path.Combine(review.Destination, "build.json");
        pins.Observe(receipt, 1048576);
        using var document = JsonDocument.Parse(File.ReadAllBytes(receipt));
        var r = document.RootElement;
        var certificate = r.GetProperty("certificate").GetString();
        if (r.GetProperty("schema").GetInt32() != 1 || !r.GetProperty("developmentOnly").GetBoolean() ||
            r.GetProperty("target").Deserialize<AndroidTarget>(FlatContent.Json) != review.Target ||
            r.GetProperty("project").GetGuid() != review.Project || r.GetProperty("slot").GetString() != review.Slot ||
            r.GetProperty("plan").GetString() != review.Hash || r.GetProperty("content").GetString() != review.ContentHash ||
            r.GetProperty("renderer").GetString() != review.Target.Renderer ||
            (sceneHash != null && r.GetProperty("scene").GetString() != sceneHash) ||
            certificate is not { Length: 64 } || !certificate.All(char.IsAsciiHexDigit))
            throw new InvalidDataException("android_receipt_mismatch");
        var actual = pins.Observe(apk, 64 * 1024 * 1024);
        if (r.GetProperty("apk").GetString() != actual.Sha256 || r.GetProperty("bytes").GetInt64() != actual.Bytes)
            throw new InvalidDataException("android_apk_mismatch");
        return new(apk, actual.Bytes, actual.Sha256, certificate);
    }
}

public sealed partial class GameExportWorkspace
{
    public Task<AndroidPackage> BuildAndroid(AndroidReview review, string approvedHash, AndroidBuildTools tools,
        CancellationToken cancellationToken)
    {
        Verify();
        cancellationToken.ThrowIfCancellationRequested();
        var batch = mobile?.Capture ?? throw new InvalidOperationException("android_unreviewed");
        var projectRoot = Path.GetDirectoryName(source)!;
        var stage = WriteMobileInputs(review, approvedHash, tools.Scratch);
        return Task.Run(() =>
        {
            string? scene = review.Target.Scene3D
                ? tools.CookScene(projectRoot, review, stage, batch.Source, batch.SceneInputs!, batch.Content, cancellationToken)
                : null;
            return tools.Run(review, stage, batch.Source.ParentIdentity, cancellationToken, scene);
        }, cancellationToken);
    }
}
