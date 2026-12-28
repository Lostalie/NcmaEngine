using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Editor.Services;
using Ncma.Export;
using Project = LocalPluginTests.Project;
using Config = Ncma.Editor.Services.PluginPreparationConfiguration;
using static PluginCompileTests;

internal static class PluginValidationTests
{
    private static void Check(bool ok)
    {
        if (!ok) throw new Exception("Plugin static validation contract failed.");
    }

    private static void Reject(Action call, string error)
    {
        try { call(); }
        catch (Exception e) when ((e is IOException or InvalidOperationException) && e.Message == error) { return; }
        throw new Exception("Expected " + error);
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        yield return ("approval is independent, local, expiring and single use", () =>
        {
            var p = new Project(output);
            p.Create();
            var clock = new PluginOfflineTests.Clock();
            var session = Prepare(p, Config.Debug, clock);
            Reject(() => session.ReviewValidation(), "plugin_validation_compilation_required");
            Check(Run(session).Succeeded && session.Validation is null && session.ValidationReview is null);
            var cancelled = session.ReviewValidation();
            session.CancelValidation();
            Reject(() => session.ConfirmValidation(cancelled), "plugin_validation_not_current");
            var review = session.ReviewValidation();
            Reject(() => p.Session.ConfirmValidation(review), "plugin_validation_not_current");
            Reject(() => session.ReviewCompilation(), "plugin_preparation_required");
            clock.Seconds += PluginValidationReview.LifetimeSeconds;
            Check(session.ValidationExpired);
            Reject(() => session.ConfirmValidation(review), "plugin_validation_expired");
            Reject(() => session.ConfirmValidation(review), "plugin_validation_not_current");
            Check(!Directory.Exists(review.OutputDirectory) && !Directory.Exists(cancelled.OutputDirectory));
        });
        yield return ("template identities, actual references, static evidence and tamper detection", () =>
        {
            var p = new Project(output);
            p.Create();
            var source = File.ReadAllBytes(p.FileName);
            var session = Prepare(p, Config.Release);
            var compilation = Run(session);
            var review = session.ReviewValidation();
            var result = session.ConfirmValidation(review);
            Reject(() => session.ConfirmValidation(review), "plugin_validation_not_current");
            Check(result.Succeeded && result.Modules is [{ Scope: ModuleScope.Runtime }, { Scope: ModuleScope.Test }] &&
                result.Modules.All(m => m.Mvid.HasValue && m.Mvid != Guid.Empty && m.Diagnostic is null) &&
                result.Modules[0].Mvid != result.Modules[1].Mvid &&
                result.Modules[1].References.Any(r => r.StartsWith("Ncma.Plugin.game.combat.Runtime,", StringComparison.Ordinal)));
            session.VerifyValidation(result);
            string file = Path.Combine(review.OutputDirectory, "validation.json");
            byte[] bytes = File.ReadAllBytes(file);
            Check(Convert.ToHexString(SHA256.HashData(bytes)) == result.ReceiptSha256);
            using var doc = JsonDocument.Parse(bytes);
            var root = doc.RootElement;
            Check(root.GetProperty("compilation").GetString() == compilation.ReceiptSha256 &&
                root.GetProperty("status").GetString() == "validated" && !root.GetProperty("installAuthorized").GetBoolean() &&
                !root.GetProperty("loaded").GetBoolean() && !root.GetProperty("testsRun").GetBoolean() &&
                source.AsSpan().SequenceEqual(File.ReadAllBytes(p.FileName)) && !Directory.Exists(Path.Combine(p.Root, "Settings")) &&
                session.Build is null && session.Runtime is null);
            File.AppendAllText(file, " ");
            Reject(() => session.VerifyValidation(result), "plugin_validation_modified");
            Check(session.Validation is null && session.Compilation == compilation);
            Reject(() => session.VerifyValidation(result), "plugin_validation_not_current");

            // The DLL really references Runtime. Removing permission from the
            // manifest must fail even with the original successful build receipt.
            var manifest = session.ReviewedSource!.Review.Manifest!;
            var restricted = manifest with { Modules = [.. manifest.Modules.Select(m => m with { Dependencies = [] })] };
            using var pins = new WorkflowPhysicalPins(1024);
            session.RequirePrepared(compilation.Plan.Preparation, pins);
            new PluginCompilerOutput(compilation.Plan, pins).Verify(compilation);
            var results = new PluginArtifactValidation(pins).Inspect(compilation, restricted);
            Check(results[0].Diagnostic is null && results[1].Diagnostic == "plugin_validation_reference");
        });
        yield return ("native imports and initializers both reported without loading either library", () =>
        {
            var p = new Project(output);
            p.Create();
            File.AppendAllText(p.Runtime, """

                public static class Native
                {
                    [System.Runtime.InteropServices.DllImport("not-a-library")]
                    public static extern void Placeholder();
                }
                """);
            File.AppendAllText(Path.Combine(p.Folder, "Tests", "DamageChecks.cs"), """

                public static class Startup
                {
                    [System.Runtime.CompilerServices.ModuleInitializer]
                    public static void Start() => throw new InvalidOperationException();
                }
                """);
            var session = Prepare(p);
            Check(Run(session).Succeeded);
            var result = session.ConfirmValidation(session.ReviewValidation());
            Check(!result.Succeeded && result.Modules is [
                { Diagnostic: "plugin_validation_interop_or_external" }, { Diagnostic: "plugin_validation_initializer" }]);
            session.VerifyValidation(result);
            Check(!result.Succeeded);
            Reject(() => session.ReviewInstallation(), "plugin_install_validation_required");
            session.CancelReview();
            Check(session.Validation is null);
        });
        yield return ("changed assembly after approval invalidates the compilation before any validation output", () =>
        {
            var p = new Project(output);
            p.Create();
            var session = Prepare(p);
            var compiled = Run(session);
            var review = session.ReviewValidation();
            string file = Path.Combine(compiled.Plan.OutputDirectory, compiled.Modules[0].Assembly!.Path);
            byte[] bytes = File.ReadAllBytes(file);
            bytes[^1] ^= 1;
            File.WriteAllBytes(file, bytes);
            Reject(() => session.ConfirmValidation(review), "plugin_compilation_modified");
            Check(session.Validation is null && session.Compilation is null && session.ValidationReview is null &&
                !Directory.Exists(review.OutputDirectory));
        });
    }
}
