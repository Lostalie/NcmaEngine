using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using Ncma.Export;
using Ncma.Export.Physics;
using Ncma.Export.Rendering;
using Ncma.Extensions.Hosting;
using Ncma.Runtime;

internal static unsafe partial class Program
{
    // Closed audit of the added dispatch layer, not a claim about arbitrary BCL or native internals.
    private static class DispatchBoundary
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private static readonly Dictionary<short, OpCode> Instructions = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(OpCode))
            .Select(f => (OpCode)f.GetValue(null)!).ToDictionary(op => op.Value);

        private static IEnumerable<MethodBase> Calls(MethodBase method)
        {
            var body = method.GetMethodBody()?.GetILAsByteArray() ?? throw new InvalidDataException(method.Name);
            for (int p = 0; p < body.Length;)
            {
                short value = body[p++];
                if (value == 0xfe) value = unchecked((short)(0xfe00 | body[p++]));
                var op = Instructions[value];
                if (op == OpCodes.Calli) throw new InvalidOperationException("Indirect IL inside dispatch");
                if (op.OperandType == OperandType.InlineMethod)
                    yield return method.Module.ResolveMethod(BitConverter.ToInt32(body, p),
                        method.DeclaringType?.GetGenericArguments(), method.GetGenericArguments())!;
                p = checked(p + (op.OperandType switch
                {
                    OperandType.InlineNone => 0,
                    OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                    OperandType.InlineVar => 2,
                    OperandType.InlineI8 or OperandType.InlineR => 8,
                    OperandType.InlineSwitch => checked(4 + 4 * BitConverter.ToInt32(body, p)),
                    _ => 4
                }));
                if (p > body.Length) throw new InvalidDataException("Bad IL");
            }
        }

        // Never executed. Each forbidden family must still be detected by the IL walker.
        private static void Counterexample(ExtensionAccess access, MethodInfo method, System.IO.Pipes.PipeStream pipe)
        {
            access.RequireActive();
            _ = AuthoringProject.Load("negative");
            method.Invoke(null, null);
            if (OperatingSystem.IsWindows()) pipe.WaitForPipeDrain();
        }

        private static string? Classify(MethodBase call)
        {
            var type = call.DeclaringType!;
            string ns = type.Namespace ?? "";
            if (type == typeof(ExtensionApplicationService) && call.Name == "RevokeAccess") return null;
            if (ns.StartsWith("Ncma.Extensions", StringComparison.Ordinal)) return "lookup";
            if (ns == "Ncma.Export" && type != typeof(RuntimePluginSession) ||
                ns is "System.Text.Json" or "System.Xml" || ns.StartsWith("Ncma.Scripting", StringComparison.Ordinal)) return "descriptor";
            if (ns.StartsWith("System.Reflection", StringComparison.Ordinal) || type == typeof(Type) ||
                type == typeof(Activator) || call.Name == "DynamicInvoke") return "reflection";
            if (ns.StartsWith("System.IO", StringComparison.Ordinal) || ns.StartsWith("System.Net", StringComparison.Ordinal) ||
                type == typeof(System.Diagnostics.Process) || ns.StartsWith("Ncma.Modules", StringComparison.Ordinal)) return "ipc";
            return null;
        }

        internal static void Verify(string root)
        {
            var categories = new[] { "lookup", "descriptor", "reflection", "ipc" };
            var probes = Calls(typeof(DispatchBoundary).GetMethod(nameof(Counterexample), Flags)!).Select(Classify).ToArray();
            Check(categories.All(c => probes.Contains(c)), "Negative controls");
            var binding = typeof(RenderPreview).GetNestedType("Binding", Flags)!;
            var layer = typeof(RenderPreview).Assembly.GetType("Ncma.Export.Rendering.SceneLayer", true)!;
            var solver = typeof(PhysicsPreview).Assembly.GetType("Ncma.Export.Physics.SolverPair", true)!;
            var work = typeof(ScheduleExecutor).Assembly.GetType("Ncma.Runtime.ScheduleWork", true)!;
            var queue = new Queue<MethodBase>();
            var seen = new HashSet<MethodBase>();
            void Add(Type type, params string[] names)
            {
                foreach (string name in names) queue.Enqueue(type.GetMethod(name, Flags) ?? throw new MissingMethodException(name));
            }
            Add(typeof(RuntimePluginSession), "AdvanceFixedStep", "BeginPresentation", "EndPresentation");
            Add(typeof(RenderPreview), "Submit");
            Add(solver, "BeginStep", "Preflight", "ExecuteAndStage", "Committed");
            Add(typeof(RelayKernels), "Sample", "Damage");
            Add(typeof(ScheduleContext), "Invoke");
            Add(work, "Run");
            var counts = categories.ToDictionary(k => k, _ => 0);
            var edges = new List<string>();
            var audit = new[] { typeof(RuntimePluginSession), typeof(RenderPreview), binding, layer, solver,
                typeof(RelayKernels), typeof(ScheduleContext), work };
            while (queue.TryDequeue(out var m))
            {
                if (!seen.Add(m)) continue;
                foreach (var call in Calls(m))
                {
                    var type = call.DeclaringType!;
                    string edge = $"{m.DeclaringType!.FullName}.{m.Name} -> {type.FullName}.{call.Name}";
                    edges.Add(edge);
                    string? violation = Classify(call);
                    if (violation is not null) ++counts[violation];
                    else if (audit.Contains(type)) queue.Enqueue(call);
                    else if (type.Assembly == typeof(RenderPreview).Assembly ||
                        type.Assembly == typeof(PhysicsPreview).Assembly && type.DeclaringType != solver ||
                        type.Assembly == typeof(Program).Assembly)
                        throw new InvalidOperationException("Unreviewed dispatch edge: " + edge);
                }
            }
            File.WriteAllBytes(Path.Combine(root, "dispatch.json"), JsonSerializer.SerializeToUtf8Bytes(
                new { Scope = "binding IL call sites only", counts, edges }, new JsonSerializerOptions { WriteIndented = true }));
            Check(seen.Any(m => m.DeclaringType == binding) && seen.Any(m => m.DeclaringType == layer) &&
                counts.Values.All(n => n == 0),
                "Forbidden calls at binding boundaries; see dispatch.json");
        }
    }
}
