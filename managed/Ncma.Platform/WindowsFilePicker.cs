using System.Runtime.InteropServices;
using System.Text;
namespace Ncma.Platform;

public enum LocalFileKind { OpenScene, SaveScene, OpenFbx, OpenUi, SaveUi, OpenAnimationGraph, SaveAnimationGraph, OpenAuthoringProject, OpenPluginManifest, NewProjectName, OpenBehaviour, ProjectRecovery,
    OpenPerformanceTrace, OpenGamePackage, NewMarkdownReport, NewJsonReport }

// Platform-only trusted local dialog adapter. It selects paths; never loads or mutates documents.
public sealed class WindowsFilePicker
{
    private readonly int _owner=Environment.CurrentManagedThreadId;
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    private struct Dialog {
        public uint Size; public nint Owner,Instance; public string Filter; public nint CustomFilter;
        public uint CustomMax,FilterIndex; public nint File; public uint FileMax; public nint FileTitle;
        public uint TitleMax; public nint InitialDirectory; public string? Title; public uint Flags; public ushort FileOffset,ExtensionOffset;
        public string DefaultExtension; public nint Data,Hook,Template,Reserved; public uint ReservedCount,ExtendedFlags;
    }
    [DllImport("comdlg32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetOpenFileNameW(ref Dialog dialog);
    [DllImport("comdlg32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSaveFileNameW(ref Dialog dialog);
    [DllImport("comdlg32.dll")] private static extern uint CommDlgExtendedError();
    [DllImport("user32.dll")] private static extern nint GetActiveWindow();
    public string? Choose(LocalFileKind kind) {
        if(Environment.CurrentManagedThreadId!=_owner)throw new InvalidOperationException("File picker owner thread required.");
        if(!OperatingSystem.IsWindows() || !Enum.IsDefined(kind))throw new NotSupportedException("Windows local file picker required.");
        nint buffer=Marshal.AllocHGlobal(32768*2);
        try {
            Marshal.Copy(new byte[32768*2],0,buffer,32768*2);
            bool fbx=kind==LocalFileKind.OpenFbx,graph=kind is LocalFileKind.OpenAnimationGraph or LocalFileKind.SaveAnimationGraph,ui=kind is LocalFileKind.OpenUi or LocalFileKind.SaveUi,save=kind is LocalFileKind.SaveScene or LocalFileKind.SaveUi or LocalFileKind.SaveAnimationGraph or LocalFileKind.NewProjectName or LocalFileKind.NewMarkdownReport or LocalFileKind.NewJsonReport;
            var dialog=new Dialog {Size=(uint)Marshal.SizeOf<Dialog>(),Owner=GetActiveWindow(),Filter=kind is LocalFileKind.OpenAuthoringProject or LocalFileKind.NewProjectName?"Ncma project (*.ncmaproject)\0*.ncmaproject\0\0":graph?"Ncma animation graphs (*.ncmaanim)\0*.ncmaanim\0\0":fbx?"FBX characters (*.fbx)\0*.fbx\0\0":ui?"Ncma UI (*.ncmaui)\0*.ncmaui\0\0":"Ncma scene (*.ncmascene)\0*.ncmascene\0\0",
                File=buffer,FileMax=32768,FilterIndex=1,DefaultExtension=kind is LocalFileKind.OpenAuthoringProject or LocalFileKind.NewProjectName?"ncmaproject":graph?"ncmaanim":fbx?"fbx":ui?"ncmaui":"ncmascene",Flags=0x80000|0x800|0x8|(save?0x2u:0x1000u)};
            if (kind == LocalFileKind.NewProjectName)
            {
                dialog.Title = "选择父目录并输入项目名 · 下一步预览同名子目录";
                // OFN_NOTESTFILECREATE. This is a proposed name, never an overwrite.
                dialog.Flags = (dialog.Flags & ~2u) | 0x10000u;
            }
            if (kind == LocalFileKind.ProjectRecovery)
            {
                dialog.Filter = "Ncma project recovery (*.ncrecovery)\0*.ncrecovery\0\0";
                dialog.Title = "选择工程 out 目录下的 change.ncrecovery";
                dialog.DefaultExtension = "ncrecovery";
            }
            if (kind == LocalFileKind.OpenBehaviour)
            {
                dialog.Filter = "C# behaviour (*.cs)\0*.cs\0\0";
                dialog.DefaultExtension = "cs";
            }
            if (kind == LocalFileKind.OpenPluginManifest)
            {
                dialog.Filter = "Ncma project plugin (*.ncplugin)\0*.ncplugin\0\0";
                dialog.DefaultExtension = "ncplugin";
            }
            if (kind == LocalFileKind.OpenPerformanceTrace)
            {
                dialog.Filter = "Ncma performance (*.nctrace)\0*.nctrace\0\0";
                dialog.DefaultExtension = "nctrace";
            }
            if (kind == LocalFileKind.OpenGamePackage)
            {
                dialog.Filter = "Ncma game (game.index.json, NcmaPlayer.zip)\0game.index.json;NcmaPlayer.zip\0\0";
                dialog.Title = "选择成品清单或保留解压副本的构建 ZIP";
                dialog.DefaultExtension = "";
            }
            if (kind is LocalFileKind.NewMarkdownReport or LocalFileKind.NewJsonReport)
            {
                bool md = kind == LocalFileKind.NewMarkdownReport;
                dialog.Title = "新建离线报告 · 请使用新文件名";
                dialog.Filter = md ? "Markdown (*.md)\0*.md\0\0" : "JSON (*.json)\0*.json\0\0";
                dialog.DefaultExtension = md ? "md" : "json";
                dialog.Flags = (dialog.Flags & ~2u) | 0x10000u;
            }
            bool selected=save?GetSaveFileNameW(ref dialog):GetOpenFileNameW(ref dialog);
            if(!selected) {uint error=CommDlgExtendedError();if(error!=0)throw new IOException($"File dialog failed: {error}.");return null;}
            string path=Marshal.PtrToStringUni(buffer)!;
            if(!Path.IsPathFullyQualified(path) || Encoding.UTF8.GetByteCount(path)>1023)throw new ArgumentException("Selected path exceeds the editor control budget.");
            return Path.GetFullPath(path);
        } finally {Marshal.FreeHGlobal(buffer);}
    }
}
