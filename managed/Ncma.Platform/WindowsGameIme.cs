using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace Ncma.Platform;

/// <summary>Owner-thread IMM bridge. The GLFW character path remains the sole source
/// of committed characters. IMM supplies transient composition and candidate placement.</summary>
public sealed class WindowsGameIme
{
    private const int GcsCompStr = 8, NotifyComposition = 0x15, CancelComposition = 4;
    private static readonly UnicodeEncoding Utf16 = new(false, false, true);
    private readonly byte[] scratch = new byte[1024];
    private nint window;
    private Guid field;
    private readonly int owner = Environment.CurrentManagedThreadId;

    private void Verify()
    {
        if (owner != Environment.CurrentManagedThreadId) throw new InvalidOperationException("ime_owner");
    }

    private static bool Owned(nint hwnd) =>
        hwnd != 0 && GetWindowThreadProcessId(hwnd, out uint pid) == GetCurrentThreadId() && pid == Environment.ProcessId;

    public string Observe(Guid input, Vector2 pixels)
    {
        Verify();
        if (!OperatingSystem.IsWindows()) return "";
        nint active = GetFocus();
        if (field != input || window != active) Cancel();
        if (input == Guid.Empty || !Owned(active) || GetActiveWindow() != active) return "";
        nint context = ImmGetContext(active);
        if (context == 0) return "";
        window = active;
        field = input;
        try
        {
            var point = new Point((int)MathF.Round(pixels.X), (int)MathF.Round(pixels.Y));
            var composition = new CompositionForm { Style = 2, Point = point };
            var candidate = new CandidateForm { Style = 0x40, Point = point };
            _ = ImmSetCompositionWindow(context, ref composition);
            _ = ImmSetCandidateWindow(context, ref candidate);
            int length = ImmGetCompositionStringW(context, GcsCompStr, scratch, scratch.Length);
            if (length <= 0 || length > scratch.Length || length % 2 != 0) return "";
            string text = Utf16.GetString(scratch, 0, length);
            return text.Any(char.IsControl) ? "" : text;
        }
        catch (DecoderFallbackException) { return ""; }
        finally { _ = ImmReleaseContext(active, context); }
    }

    public void Cancel()
    {
        Verify();
        nint hwnd = window;
        field = Guid.Empty;
        window = 0;
        if (!OperatingSystem.IsWindows() || !Owned(hwnd)) return;
        nint context = ImmGetContext(hwnd);
        if (context == 0) return;
        try { _ = ImmNotifyIME(context, NotifyComposition, CancelComposition, 0); }
        finally { _ = ImmReleaseContext(hwnd, context); }
    }

    [StructLayout(LayoutKind.Sequential)] private readonly record struct Point(int X, int Y);
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct CompositionForm { public int Style; public Point Point; public Rect Rect; }
    [StructLayout(LayoutKind.Sequential)] private struct CandidateForm { public int Index, Style; public Point Point; public Rect Rect; }
    [DllImport("user32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetFocus();
    [DllImport("user32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetActiveWindow();
    [DllImport("user32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("kernel32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetCurrentThreadId();
    [DllImport("imm32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint ImmGetContext(nint window);
    [DllImport("imm32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ImmReleaseContext(nint window, nint context);
    [DllImport("imm32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ImmGetCompositionStringW(nint context, int index, [Out] byte[] data, int capacity);
    [DllImport("imm32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ImmSetCompositionWindow(nint context, ref CompositionForm form);
    [DllImport("imm32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ImmSetCandidateWindow(nint context, ref CandidateForm form);
    [DllImport("imm32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ImmNotifyIME(nint context, int action, int index, int value);
}
