using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using Ncma.Game.Network;

internal static partial class M10WorkspaceTests
{
    // Inspect the actual test graph, including closures emitted by the C# compiler.
    // A dispatch call site outside our module is not counted as evidence about that module.
    private static class NetworkCalls
    {
        private static readonly Dictionary<short,OpCode> Opcodes = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(OpCode))
            .Select(f => (OpCode)f.GetValue(null)!).ToDictionary(o => o.Value);

        private static IEnumerable<MethodBase> Calls(MethodBase method)
        {
            var bytes = method.GetMethodBody()?.GetILAsByteArray()
                ?? throw new InvalidOperationException("uninspectable network method " + method.Name);
            int pos = 0;
            while (pos < bytes.Length)
            {
                short code = bytes[pos++];
                if (code == 0xfe) code = unchecked((short)(0xfe00 | bytes[pos++]));
                var opcode = Opcodes[code];
                if (opcode.OperandType == OperandType.InlineMethod)
                    yield return method.Module.ResolveMethod(BitConverter.ToInt32(bytes,pos),
                        method.DeclaringType?.GetGenericArguments(),method.IsGenericMethod ? method.GetGenericArguments() : null)
                        ?? throw new InvalidOperationException("unresolved network call");
                pos += opcode.OperandType switch
                {
                    OperandType.InlineNone => 0,
                    OperandType.ShortInlineI or OperandType.ShortInlineBrTarget or OperandType.ShortInlineVar => 1,
                    OperandType.InlineVar => 2,
                    OperandType.InlineI8 or OperandType.InlineR => 8,
                    OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(bytes,pos),
                    OperandType.InlineSig => throw new InvalidOperationException("network indirect call " + opcode.Name),
                    _ => 4
                };
            }
            Check(pos == bytes.Length, "invalid IL boundary");
        }

        internal static void Validate(string output)
        {
            var module = typeof(LoopbackPair).Assembly;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly |
                BindingFlags.NonPublic | BindingFlags.Public;
            var methods = module.GetTypes().Where(t => t.Namespace == typeof(LoopbackPair).Namespace)
                .SelectMany(t => t.GetMethods(flags).Cast<MethodBase>().Concat(t.GetConstructors(flags))).ToArray();
            Check(methods.Any(m => m.Name == "Step") && methods.Any(m => m.Name == "Apply") &&
                methods.Any(m => m.Name == "Drain") && methods.Any(m => m.Name == "Receive"), "missing network implementation");
            var calls = methods.SelectMany(method => Calls(method).Select(callee => new
            {
                Caller = method.DeclaringType!.FullName + "." + method.Name,
                Type = callee.DeclaringType?.FullName ?? throw new InvalidOperationException("global method"),
                Method = callee.Name
            })).ToArray();
            static bool Starts(string name, params string[] paths) => paths.Any(p => name.StartsWith(p,StringComparison.Ordinal));
            int lookups = calls.Count(c => Starts(c.Type,"Ncma.Extensions","Ncma.Export","Ncma.Editor") ||
                c.Type.Contains("Plugin",StringComparison.Ordinal));
            int reflection = calls.Count(c => Starts(c.Type,"System.Reflection.","System.Activator","System.Runtime.Loader.",
                "System.Linq.Expressions.","Microsoft.CSharp.RuntimeBinder.") ||
                c.Method is "DynamicInvoke" or "InvokeMember" || c.Type == "System.Type" && c.Method.StartsWith("GetMethod",StringComparison.Ordinal));
            int ipc = calls.Count(c => Starts(c.Type,"System.IO.Pipes.","System.IO.MemoryMappedFiles.","System.Net.",
                "System.Diagnostics.Process","System.Threading.WaitHandle","System.Runtime.InteropServices.Marshal","Grpc."));
            var report = new { Module = module.ManifestModule.ModuleVersionId, Methods = methods.Length, Calls = calls.Length,
                PluginLookupSites = lookups, ReflectionDispatchSites = reflection, IpcSites = ipc };
            File.WriteAllBytes(Path.Combine(output,"a09-calls.json"),JsonSerializer.SerializeToUtf8Bytes(new { report, calls }));
            Console.WriteLine(JsonSerializer.Serialize(report));
            Check(calls.Length > 0 && lookups == 0 && reflection == 0 && ipc == 0, "network dispatch call sites");
        }
    }
}
