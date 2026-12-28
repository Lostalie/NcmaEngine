using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Editor.Services;
using Ncma.Export;
using Project = LocalPluginTests.Project;
using Config = Ncma.Editor.Services.PluginPreparationConfiguration;

internal static class PluginCompileTests
{
    private static void Check(bool ok)
    {
        if (!ok) throw new Exception("Plugin compilation contract failed.");
    }

    private static void Reject(Action call, string error)
    {
        try { call(); }
        catch (Exception e) when ((e is IOException or InvalidOperationException) && e.Message == error) { return; }
        throw new Exception("Expected " + error);
    }

    internal static PluginSettingsSession Prepare(Project project, Config config = Config.Debug, TimeProvider? time = null)
    {
        var session = PluginOfflineTests.Capture(project, time);
        session.ConfirmPreparation(session.ReviewPreparation(config));
        return session;
    }

    internal static IEnumerable<(string, Action)> Contracts(string output)
    {
        yield return ("capture alone never grants compiler access", () =>
        {
            var p = new Project(output);
            p.Create();
            var session = PluginOfflineTests.Capture(p);
            Reject(() => session.ReviewCompilation(), "plugin_preparation_required");
            session.ReviewPreparation(Config.Debug);
            Reject(() => session.ReviewCompilation(), "plugin_preparation_required");
            Check(!Directory.Exists(Path.Combine(p.Root, "out")));
        });
        yield return ("commands use closed staged files, explicit module edges and no inherited SDK hooks", () =>
        {
            var p = new Project(output);
            p.Create();
            var session = Prepare(p);
            var review = session.ReviewCompilation();
            Check(!Directory.Exists(review.OutputDirectory) && review.Modules is [{ Scope: ModuleScope.Runtime }, { Scope: ModuleScope.Test }]);
            Check(review.Modules[0].References.IsEmpty && review.Modules[1].References.SequenceEqual([review.Modules[0].Assembly]));
            foreach (var command in review.Commands)
            {
                Check(command.CommandLine.Contains("-noconfig") && command.CommandLine.Contains("-nostdlib+") &&
                    command.CommandLine.Contains("-warnaserror+") && !command.CommandLine.Contains(p.Folder) &&
                    !command.CommandLine.Contains(".csproj") && !command.CommandLine.Contains("-analyzer") &&
                    !command.EnvironmentBlock.Contains("DOTNET_STARTUP_HOOKS") && !command.EnvironmentBlock.Contains("NUGET_"));
            }
            Check(!review.Commands[0].CommandLine.Contains("DamageChecks.cs"));
            session.CancelCompilation();
            Reject(() => session.ConfirmCompilation(review), "plugin_compile_not_current");
            Check(!Directory.Exists(review.OutputDirectory) && !session.Compiling);
        });
        yield return ("approval expires independently of preparation and belongs to one session", () =>
        {
            var p = new Project(output);
            p.Create();
            var clock = new PluginOfflineTests.Clock();
            var session = Prepare(p, Config.Release, clock);
            var review = session.ReviewCompilation();
            Reject(() => p.Session.ConfirmCompilation(review), "plugin_compile_not_current");
            clock.Seconds += PluginCompilationReview.LifetimeSeconds;
            Check(session.CompilationExpired);
            Reject(() => session.ConfirmCompilation(review), "plugin_compile_expired");
            Reject(() => session.ConfirmCompilation(review), "plugin_compile_not_current");
            Check(session.Prepared is not null && !Directory.Exists(review.OutputDirectory));
        });
        yield return ("changed prepared source never starts a compiler", () =>
        {
            var p = new Project(output);
            p.Create();
            var session = Prepare(p);
            var review = session.ReviewCompilation();
            string file = Path.Combine(review.Preparation.Plan.OutputDirectory, "source/Runtime/Damage.cs");
            var bytes = File.ReadAllBytes(file);
            bytes[0] ^= 1;
            File.WriteAllBytes(file, bytes);
            Reject(() => session.ConfirmCompilation(review), "plugin_output_modified");
            Check(!session.Compiling && session.Prepared is null && !Directory.Exists(review.OutputDirectory));
        });
    }

    internal static PluginCompilationReceipt Run(PluginSettingsSession session, bool cancel = false)
    {
        var review = session.ReviewCompilation();
        session.ConfirmCompilation(review);
        try
        {
            Reject(() => session.ConfirmCompilation(review), "plugin_compile_not_current");
            if (cancel) session.CancelCompilation();
        }
        finally
        {
            while (session.Compiling)
            {
                Thread.Sleep(15);
                session.PumpCompilation();
            }
        }
        return session.Compilation ?? throw new Exception("No receipt: " + session.CompilationFailure);
    }

    internal static IEnumerable<(string, Action)> Host(string output)
    {
        foreach (Config config in Enum.GetValues<Config>())
            yield return ("compile two distinct libraries from reviewed bytes: " + config, () =>
            {
                var p = new Project(output);
                p.Create();
                var project = File.ReadAllBytes(p.FileName);
                var session = Prepare(p, config);
                var result = Run(session);
                Check(result.Succeeded && result.Modules.Length == 2 &&
                    result.Modules.All(m => m.ExitCode == 0 && m.Assembly is not null && m.Report is not null));
                session.VerifyCompilation(result);
                string folder = result.Plan.OutputDirectory;
                var bytes = File.ReadAllBytes(Path.Combine(folder, "compilation.json"));
                Check(Convert.ToHexString(SHA256.HashData(bytes)) == result.ReceiptSha256);
                using var receipt = JsonDocument.Parse(bytes);
                var root = receipt.RootElement;
                Check(!root.GetProperty("installAuthorized").GetBoolean() && !root.GetProperty("loaded").GetBoolean() &&
                    !root.GetProperty("testsRun").GetBoolean() && project.AsSpan().SequenceEqual(File.ReadAllBytes(p.FileName)));
                Check(session.Runtime is null && session.Build is null && !Directory.Exists(Path.Combine(p.Root, "Settings")));
                if (config == Config.Debug)
                {
                    File.WriteAllText(Path.Combine(folder, "unexpected.txt"), "extra");
                    Reject(() => session.VerifyCompilation(result), "plugin_compilation_extra");
                }
                else
                {
                    string path = Path.Combine(folder, result.Modules[0].Assembly!.Path);
                    var dll = File.ReadAllBytes(path);
                    dll[^1] ^= 1;
                    File.WriteAllBytes(path, dll);
                    Reject(() => session.VerifyCompilation(result), "plugin_compilation_modified");
                }
                Check(session.Compilation is null);
            });
        yield return ("syntax error records code and blocks dependent module", () =>
        {
            var p = new Project(output);
            p.Create();
            File.AppendAllText(p.Runtime, "\n#error expected");
            var session = Prepare(p);
            var result = Run(session);
            Reject(() => session.ReviewValidation(), "plugin_validation_compilation_required");
            Check(!result.Succeeded && result.Status == "compiler_failed" && result.Modules[0].Diagnostic == "CS1029" &&
                result.Modules[1].Status == "not_run" && result.Modules[1].Assembly is null);
        });
        yield return ("cancel drains active job before releasing sources and prevents further work", () =>
        {
            var p = new Project(output);
            p.Create();
            var session = Prepare(p);
            var result = Run(session, true);
            Check(result.Status == "cancelled" && result.Modules[1].Status == "not_run" && !session.Compiling);
            using var released = File.Open(Path.Combine(session.Prepared!.Plan.OutputDirectory, "source/Runtime/Damage.cs"),
                FileMode.Open, FileAccess.Read, FileShare.None);
        });
    }
}
