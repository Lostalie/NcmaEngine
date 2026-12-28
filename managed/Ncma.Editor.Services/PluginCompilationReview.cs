using System.Collections.Immutable;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed record PluginCompileUnit(string ModuleId, ModuleScope Scope, string BuildUnit, string Assembly,
    ImmutableArray<string> Sources, ImmutableArray<string> References, string CommandSha256);

// Fixed csc entry only. No .csproj, shell, response files, analyzer, additional
// files, user command line, shared server, implicit framework or implicit restore.
internal sealed class PluginCompilerCommand
{
    internal string Executable { get; }
    internal string OutputDirectory { get; }
    internal string CommandLine { get; }
    internal string EnvironmentBlock { get; }
    internal PluginCompileUnit Unit { get; }
    internal string Log => Unit.Scope + ".sarif";

    internal PluginCompilerCommand(PluginPreparationReview preparation, PluginCompilerEnvironment compiler,
        string output, ModuleManifest module, IEnumerable<PluginCompileUnit> previous)
    {
        Executable = Path.Combine(PluginOfflinePack.InstalledRoot, "dotnet.exe");
        OutputDirectory = output;
        string folder = module.Scope switch {
            ModuleScope.Runtime => "Runtime", ModuleScope.Editor => "Editor", ModuleScope.Test => "Tests",
            _ => throw new InvalidOperationException("plugin_compilation_scope")
        };
        string assembly = $"Ncma.Plugin.{preparation.PluginId}.{module.Scope}.dll";
        string[] sources = preparation.Inputs.Select(i => i.Path)
            .Where(p => p.StartsWith($"source/{folder}/", StringComparison.Ordinal) && p.EndsWith(".cs", StringComparison.Ordinal)).ToArray();
        if (sources.Length == 0) throw new InvalidOperationException("plugin_compile_empty");
        string[] references = module.Dependencies.Select(id =>
            previous.SingleOrDefault(p => p.ModuleId == id)?.Assembly ??
                throw new InvalidOperationException("plugin_dependency_order")).ToArray();
        string input = preparation.OutputDirectory;
        string relative = Path.GetRelativePath(output, input);
        if (relative != Path.Combine("..", preparation.Id.ToString("N")) || input.IndexOfAny([',', '=']) >= 0)
            throw new InvalidOperationException("plugin_compile_layout");
        string FromInput(string name) => Path.Combine(relative, name.Replace('/', Path.DirectorySeparatorChar));
        bool debug = preparation.Configuration == PluginPreparationConfiguration.Debug;
        var arguments = new List<string> {
            Executable, "exec", "--fx-version", compiler.Runtime, "--roll-forward", "Disable", compiler.Compiler,
            "-noconfig", "-nostdlib+", "-target:library", "-nologo", "-langversion:12", "-codepage:65001",
            "-deterministic+", "-warnaserror+", "-unsafe-", "-utf8output", "-out:" + assembly,
            "-errorlog:" + module.Scope + ".sarif,version=2.1", "-pathmap:" + input + "=/_/plugin",
            debug ? "-optimize-" : "-optimize+", debug ? "-debug:embedded" : "-debug-",
            debug ? "-define:DEBUG;TRACE;NET8_0" : "-define:TRACE;NET8_0"
        };
        arguments.AddRange(preparation.Inputs.Where(i => i.Path.StartsWith("ref/", StringComparison.Ordinal))
            .Select(i => "-reference:" + FromInput(i.Path)));
        arguments.AddRange(references.Select(file => "-reference:" + file));
        arguments.AddRange(sources.Select(FromInput));
        CommandLine = string.Join(" ", arguments.Select(WorkflowWindowsProcess.Quote));
        if (CommandLine.Length > 30000) throw new InvalidOperationException("plugin_compiler_command_budget");
        EnvironmentBlock = WorkflowWindowsProcess.WorkerEnvironment(Executable, output);
        string digest = WorkflowEvidenceRules.Digest(new { CommandLine, EnvironmentBlock, OutputDirectory });
        Unit = new(module.Id, module.Scope, module.BuildUnit, assembly, [.. sources], [.. references], digest);
    }
}

public sealed class PluginCompilationReview
{
    public const string Recipe = "ncma.plugin.compile.net8.v1";
    public const int LifetimeSeconds = 60;
    public const int TimeoutSeconds = 60;
    public Guid Id { get; }
    public PluginPreparationReceipt Preparation { get; }
    public string OutputDirectory { get; }
    public string EnvironmentStamp { get; }
    public string CompilerRuntime { get; }
    public string Fingerprint { get; }
    public ImmutableArray<PluginCompileUnit> Modules { get; }
    internal ImmutableArray<PluginCompilerCommand> Commands { get; }
    internal long Created { get; }

    internal PluginCompilationReview(Guid id, PluginPreparationReceipt prepared, PluginManifest manifest,
        PluginCompilerEnvironment compiler, long created)
    {
        Id = id;
        Created = created;
        Preparation = prepared;
        EnvironmentStamp = compiler.Stamp;
        CompilerRuntime = compiler.Runtime;
        var input = prepared.Plan;
        OutputDirectory = Path.Combine(Path.GetDirectoryName(input.OutputDirectory)!, "compile-" + id.ToString("N"));
        var commands = new List<PluginCompilerCommand>();
        // The standalone recipe admits a single Runtime and at most one Editor
        // and Test. Both may only depend on Runtime; E/F validation rejects cycles.
        foreach (var module in manifest.Modules.OrderBy(m => m.Scope))
            commands.Add(new(input, compiler, OutputDirectory, module, commands.Select(c => c.Unit)));
        Commands = [.. commands];
        Modules = [.. commands.Select(c => c.Unit)];
        Fingerprint = WorkflowEvidenceRules.Digest(new { Recipe, Id, prepared.ReceiptSha256, input.Fingerprint,
            EnvironmentStamp, CompilerRuntime, OutputDirectory, Modules, TimeoutSeconds });
    }
}
