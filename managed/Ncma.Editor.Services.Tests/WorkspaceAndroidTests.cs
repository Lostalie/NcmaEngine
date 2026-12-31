using System.Diagnostics;
using System.Text.Json;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Platform;

internal static unsafe partial class WorkspaceStyleTests
{
    // Explicit opt-in. Only use trusted M14 Console / Guard samples and a fresh local directory.
    internal static int AndroidPackageMenu(string sample, string destination, string mode, bool scene=false)
    {
        using var owner = new EditorSessionOwner("Android test");
        var view = new EditorPresenter(new EditorWorkspace(owner), null, workspaceStyle: true,
            filePicker: kind => kind == LocalFileKind.OpenAuthoringProject ? Path.GetFullPath(sample) : null);
        string output = Path.GetFullPath(destination);
        (string File, int Version) edition = (scene, mode) switch
        {
            (true, "build-upgrade") => ("Guard-B", 2),
            (true, _) => ("Guard-A", 1),
            (false, "build-initial") => ("Console-A", 1),
            (false, "build-upgrade") => ("Console-D", 4),
            _ => ("Console-C", 3)
        };
        string target = Path.GetFullPath($"tests/M15/{edition.File}.ncexport");
        ulong frame = 0;
        void Draw() => view.Build(++frame, 1440, 900);
        string Text() => string.Join(" | ", view.Items.ToArray().Where(i => i.WidgetHigh == 88 || i.WidgetHigh == 3)
            .Select(i => Label(view, i)));
        void Click(ulong high, ulong low, string text = "")
        {
            Check(Has(view, high, low) && Item(view, high, low).Enabled != 0, $"missing {high}/{low} " + Text());
            Input(view, high, low, text);
            Draw();
        }
        try
        {
            Check(!Directory.Exists(output) && !File.Exists(output), "fresh output required");
            Draw();
            Click(24, 17);
            Click(88, 1);
            Click(88, 2);
            Click(88, 9, output);
            Click(88, 44, target);
            Click(88, 45);
            Check(Has(view, 88, 46)!=scene && Has(view, 88, 47) && !Directory.Exists(output) &&
                Text().Contains(scene ? "Vulkan 1.2 + Jolt" : "Android Canvas"), "review " + Text());
            Check(scene==Text().Contains("Assets/relay.fbx") && scene==Text().Contains("Assets/Ceramic.ncmaterial"),
                "review must identify selected 3D source files only for Vulkan");
            Click(88, 9, output + "-changed");
            Check(!Has(view, 88, 47), "stale build action after edit");
            Click(88, 9, output);
            Click(88, 45);
            if (mode != "review")
            {
                Click(88, 47);
                Check(Has(view, 88, 23) && !Has(view, 88, 47), "build lock " + Text());
                if (mode == "cancel") Click(88, 23);
                var timer = Stopwatch.StartNew();
                while (Has(view, 88, 23) && timer.Elapsed.TotalSeconds < 240)
                {
                    Thread.Sleep(100);
                    Draw();
                }
                Check(!Has(view, 88, 23), "build timed out");
                if (mode is "build" or "build-initial" or "build-upgrade")
                {
                    Check(File.Exists(Path.Combine(output, "build.json")), "build failed " + Text());
                    using var receipt = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output, "build.json")));
                    var hash = receipt.RootElement.GetProperty("apk").GetString()!;
                    Check(receipt.RootElement.GetProperty("renderer").GetString()==(scene ? "AndroidVulkan" : "AndroidCanvas"), "wrong renderer");
                    using var project = JsonDocument.Parse(File.ReadAllBytes(sample));
                    var record = receipt.RootElement;
                    var descriptor = record.GetProperty("target");
                    Check(record.GetProperty("project").GetGuid()==project.RootElement.GetProperty("projectId").GetGuid() &&
                        record.GetProperty("slot").GetString()=="game" &&
                        descriptor.GetProperty("Version").GetInt32()==edition.Version &&
                        descriptor.GetProperty("ProgressFormat").GetInt32()==(!scene && edition.Version==1 ? 1 : 2),
                        "wrong project, slot, version or progress format");
                    Check(Text().Contains(hash) && Directory.GetFiles(output).Length == 2, "missing verified result " + Text());
                    Console.WriteLine(hash);
                }
                else Check(!Directory.Exists(output) && Text().Contains("已取消 APK"), "cancellation " + Text());
            }
            Click(88, 3);
            Console.WriteLine("PASS Android editor menu " + mode);
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { view.DrainGameExport(); }
    }
}
