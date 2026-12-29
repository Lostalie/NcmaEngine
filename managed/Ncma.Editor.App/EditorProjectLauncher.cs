using System.Diagnostics;
using Ncma.Platform;

namespace Ncma.Editor.App;

internal static class EditorProjectLauncher
{
    internal static void Attach(EditorPresenter presenter, string? currentRoot)
    {
        string host=Path.Combine(AppContext.BaseDirectory,"NcmaEngine.exe");
        if (!string.Equals(host,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase)) return;
        presenter.AttachProjectLauncher(file =>
        {
            var request=Prepare(host,currentRoot,file);
            if (!new WindowsConfirmation().Confirm(
                (request.ArgumentList.Count > 2
                    ? "将在新窗口打开 v2 工程。只读取项目数据，试跑脚本需另行确认。\n\n"
                    : "将在新窗口加载下列项目及其 C# 程序集。请仅打开来源可信的项目。\n\n")+
                request.ArgumentList[1]+"\n\n当前窗口和未保存的内容会保留。是否继续？","打开项目")) return;
            using var process=Process.Start(request) ?? throw new InvalidOperationException("无法启动新编辑器窗口。");
        });
    }

    // Only an explicit, local file picker action can reach this path. No shell,
    // command-line concatenation, executable from the project, or implicit grants.
    internal static ProcessStartInfo Prepare(string host,string? currentRoot,string file)
    {
        if (!Path.IsPathFullyQualified(file) || file.StartsWith(@"\\",StringComparison.Ordinal) ||
            file.Length>2048 || file.Any(char.IsControl) || !file.EndsWith(".ncmaproject",StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请选择本机的 .ncmaproject 文件。");
        string path=Path.GetFullPath(file);
        if (currentRoot is not null && string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(currentRoot)),
            Path.GetDirectoryName(path),StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("当前窗口已在使用该项目目录。");
        var request = new ProcessStartInfo(host) { UseShellExecute=false, WorkingDirectory=AppContext.BaseDirectory,
            ArgumentList={"--project",path} };
        try
        {
            var project=EditorProject.Read(path);
            using var source = project.Authoring;
            if (project.Configuration.Renderer!="Direct3D11" || project.Configuration.PluginOverrides!=0)
                throw new ArgumentException("仅支持 DX11 且不允许 v1 插件覆盖。");
            if (source != null)
            {
                request.ArgumentList.Add("--authoring-stamp");
                request.ArgumentList.Add(source.StartupFingerprint);
            }
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            throw new ArgumentException("无法打开项目。请检查工程版本、入口和依赖。"+error.Message,error);
        }
        return request;
    }
}
