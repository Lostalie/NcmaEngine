using System.Reflection.PortableExecutable;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;

namespace Ncma.Export;

public enum SolverPackaging { Shared, SelectedOnly }

// The SDK builder records the actual MSVC library and map hashes. No loading,
// discovery callbacks, custom link arguments or third-party source paths.
public sealed record SolverProof(int Schema, uint Mask, uint Abi, uint Minor, string Solver, string Implementation,
    string Compiler, string Configuration, string PluginSha256, string WorldSha256, string LibrarySha256,
    string MapSha256, string Sha256);
public sealed record SolverSelection(SolverPackaging Policy, uint Requested, uint Binary, string? Source,
    string? Sha256, string[] Licenses, string? Reason, SolverProof? Proof, string Key);

internal static class SolverPackagingRules
{
    internal const string Library = "plugins/NcmaPhysics.dll";
    internal const string BoxLicense = "licenses/box2d-LICENSE.txt";
    internal const string JoltLicense = "licenses/JoltPhysics-LICENSE.txt";
    internal static readonly string[] Options = ["box2d", "Jolt"];
    internal static string Binary(string solver) => $"solvers/{solver}/NcmaPhysics.dll";
    internal static string Proof(string solver) => $"solvers/{solver}/solver.json";
    internal static bool Optional(string path) => Options.Any(name => path == Binary(name) || path == Proof(name));

    internal static uint BinaryMarker(byte[] data)
    {
        using var pe = new PEReader(new MemoryStream(data, writable: false));
        var sections = pe.PEHeaders.SectionHeaders.Where(h => h.Name == ".ncmask").ToArray();
        if (sections.Length == 0) return 3; // legacy shared SDK; never proves exclusion
        if (sections.Length != 1 || sections[0].VirtualSize != 12 ||
            (sections[0].SectionCharacteristics & (SectionCharacteristics.MemExecute | SectionCharacteristics.MemWrite)) != 0)
            throw new InvalidDataException("export_solver_section");
        var s = pe.GetSectionData(sections[0].VirtualAddress).GetContent(0, 12).AsSpan();
        if (!s[..7].SequenceEqual("NCMAPHY"u8) || s[7] != 1 || s[8] is not (1 or 2) ||
            s[9] != 1 || s[10] != 1 || s[11] != 0) throw new InvalidDataException("export_solver_marker");
        return s[8];
    }

    internal static SolverProof? CheckVariant(IReadOnlyDictionary<string, byte[]> files, string solver)
    {
        bool binary = files.TryGetValue(Binary(solver), out var bytes);
        bool proof = files.TryGetValue(Proof(solver), out var record);
        if (!binary && !proof) return null;
        if (bytes == null || record == null || record.Length is 0 or > 4096)
            throw new InvalidDataException("export_solver_incomplete:" + solver);
        var item = JsonSerializer.Deserialize<SolverProof>(record) ?? throw new InvalidDataException("export_solver_record");
        uint mask = solver == "box2d" ? 1U : 2U;
        GameNativeImports.Verify(Library, bytes);
        if (!record.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(item)) ||
            item.Schema != 1 || item.Abi != 1 || item.Minor != mask || item.Mask != mask || item.Solver != solver ||
            item.Implementation != (mask == 1 ? "PhysicsWorld2D.cpp" : "PhysicsWorld3D.cpp") ||
            item.Configuration is not ("Debug" or "Release" or "RelWithDebInfo" or "MinSizeRel") ||
            item.Compiler is not { Length: > 5 and <= 64 } || !item.Compiler.StartsWith("MSVC-", StringComparison.Ordinal) ||
            !item.Compiler[5..].All(c => char.IsAsciiDigit(c) || c == '.') ||
            new[] { item.LibrarySha256, item.MapSha256, item.PluginSha256, item.WorldSha256, item.Sha256 }
                .Any(hash => hash is not { Length:64 } || !hash.All(char.IsAsciiHexDigit)) ||
            item.Sha256.ToUpperInvariant() != CookGraph.Hash(bytes) || BinaryMarker(bytes) != mask)
            throw new InvalidDataException("export_solver_provenance:" + solver);
        return item;
    }

    internal static void Validate(IReadOnlyDictionary<string, byte[]> files)
    {
        if (BinaryMarker(files[Library]) != 3) throw new InvalidDataException("export_solver_shared_mismatch");
        foreach (var solver in Options) _ = CheckVariant(files, solver);
    }

    internal static SolverSelection Select(GameKit kit, RuntimePhysicsPlan requirements, SolverPackaging policy)
    {
        if (!Enum.IsDefined(policy)) throw new InvalidDataException("export_solver_policy");
        uint requested = requirements.Mask;
        uint binary = requested == 0 ? 0u : 3u;
        string? source = requested == 0 ? null : Library;
        SolverProof? proof = null;
        if (policy == SolverPackaging.SelectedOnly && requested is 1 or 2)
        {
            string solver = requested == 1 ? "box2d" : "Jolt";
            proof = CheckVariant(kit.Files, solver) ?? throw new InvalidDataException("export_solver_required:" + solver);
            binary = requested;
            source = Binary(solver);
        }
        string? hash = source == null ? null : CookGraph.Hash(kit.Files[source]);
        string[] licenses = binary switch
        {
            1 => [BoxLicense], 2 => [JoltLicense], 3 => [BoxLicense, JoltLicense], _ => []
        };
        foreach (var license in licenses)
            if (!kit.Files.TryGetValue(license, out var notice) || notice.Length == 0)
                throw new InvalidDataException("export_solver_license:" + license);
        string key = WorkflowEvidenceRules.Digest(new
        {
            recipe = "player-physics-v1", requested, binary, policy, source, hash, proof,
            licenses = licenses.Select(path => new { path, digest = CookGraph.Hash(kit.Files[path]) }).ToArray()
        });
        return new(policy, requested, binary, source, hash, licenses,
            binary != requested ? "shared_box2d_jolt_binary" : null, proof, key);
    }
}
