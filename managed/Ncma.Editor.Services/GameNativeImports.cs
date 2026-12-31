using System.Reflection.PortableExecutable;
using System.Text;
using Ncma.Runtime;

namespace Ncma.Export;

// SDK admission only. Inspect the captured bytes without loading DLLs on the build machine:
// a VC runtime installed there would otherwise mask an incomplete game on a clean machine.
internal static class GameNativeImports
{
    // System libraries shared by the three recipes. API-specific imports are admitted separately.
    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        "kernel32.dll", "user32.dll", "advapi32.dll", "gdi32.dll", "shell32.dll", "ole32.dll",
        "dwrite.dll", "d2d1.dll",
        "glfw3.dll", "NcmaPlatform.dll"
    };

    internal static void Verify(string file, byte[] bytes, GraphicsBackend backend = GraphicsBackend.Direct3D11)
    {
        bool renderer = file == "NcmaRenderer.dll";
        if (renderer && bytes.AsSpan().IndexOf("ncma_test_graphics_fault"u8) >= 0)
            throw new InvalidDataException("export_sdk_test_renderer");
        bool loader = file == "vulkan-1.dll" && backend == GraphicsBackend.Vulkan;
        var importsSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool Permit(string dependency) => dependency.ToLowerInvariant() switch
        {
            "d3d11.dll" or "dxgi.dll" or "d3dcompiler_47.dll" => renderer && backend == GraphicsBackend.Direct3D11,
            "bcrypt.dll" => renderer && backend is GraphicsBackend.Vulkan or GraphicsBackend.OpenGL,
            "vulkan-1.dll" => renderer && backend == GraphicsBackend.Vulkan,
            "cfgmgr32.dll" => loader,
            _ => Allowed.Contains(dependency)
        };
        using var stream = new MemoryStream(bytes, writable: false);
        using var pe = new PEReader(stream);
        var header = pe.PEHeaders;
        if (header.CoffHeader.Machine != Machine.Amd64 || !header.IsDll || pe.HasMetadata ||
            header.PEHeader is not { Magic: PEMagic.PE32Plus } image)
            throw new InvalidDataException($"export_sdk_native_x64:{file}");
        if (image.DelayImportTableDirectory is not { Size: 0, RelativeVirtualAddress: 0 })
            throw new InvalidDataException($"export_sdk_native_delay_import:{file}");

        const int descriptor = 20;
        var imports = image.ImportTableDirectory;
        if (imports.RelativeVirtualAddress <= 0 || imports.Size is < descriptor or > 4096 ||
            imports.Size % descriptor != 0)
            throw InvalidTable(file);
        var section = pe.GetSectionData(imports.RelativeVirtualAddress);
        if (section.Length < imports.Size) throw InvalidTable(file);
        var reader = section.GetReader(0, imports.Size);
        while (reader.RemainingBytes > 0)
        {
            var lookup = reader.ReadUInt32();
            var timestamp = reader.ReadUInt32();
            var forwarder = reader.ReadUInt32();
            var name = reader.ReadInt32();
            var addresses = reader.ReadUInt32();
            if (name == 0 && (lookup | timestamp | forwarder | addresses) == 0)
            {
                if (reader.RemainingBytes != 0 || reader.Offset == descriptor) throw InvalidTable(file);
                if (renderer && (importsSeen.Contains("d3d11.dll") != (backend == GraphicsBackend.Direct3D11) ||
                    importsSeen.Contains("vulkan-1.dll") != (backend == GraphicsBackend.Vulkan) ||
                    importsSeen.Contains("bcrypt.dll") != (backend != GraphicsBackend.Direct3D11)))
                    throw new InvalidDataException($"export_sdk_renderer_imports:{backend}:{file}");
                return;
            }
            if (name <= 0 || addresses == 0) throw InvalidTable(file);
            var data = pe.GetSectionData(name);
            var raw = data.GetReader(0, Math.Min(data.Length, 128));
            var ascii = raw.ReadBytes(raw.Length);
            int length = Array.IndexOf(ascii, (byte)0);
            if (length <= 0) throw InvalidTable(file);
            string dependency = Encoding.ASCII.GetString(ascii, 0, length);
            if (!dependency.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_'))
                throw InvalidTable(file);
            importsSeen.Add(dependency);
            if (!Permit(dependency))
                throw new InvalidDataException($"export_sdk_native_dependency:{file}:{dependency}");
        }
        throw InvalidTable(file);
    }

    private static InvalidDataException InvalidTable(string file) => new($"export_sdk_native_imports:{file}");
}
