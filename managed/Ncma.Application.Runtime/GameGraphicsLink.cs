using System.Security.Cryptography;
using System.Text;
using Ncma.Assets;
using Ncma.Runtime;

namespace Ncma.Application;

// Schemas 1 and 2 have the frozen DX11 interpretation. Schemas 3 and 4 bind an
// entire portable recipe with its program indices and native implementation.
public sealed record GameGraphicsLink(string Renderer, string Provider, string Recipe, string BuildUnit,
    DeviceFeatures Required, string Programs, string RendererHash, string? RuntimeHash)
{
    public const string Loader = "plugins/vulkan-1.dll";
    public const string Notice = "licenses/VulkanRT-License.txt";
    // LunarG VulkanRT 1.4.370.0, x64 redistributable and accompanying license.
    public const string LoaderHash = "9498883131FF5CF0519700BDCDA52713C917B2355CC277AF8FADE5FD2FE45969";
    public const string NoticeHash = "404DEB98DABF3E54BF9070D59676B31D69A3DA2F9F6E56BDF09AD315C04C718C";

    public static DeviceFeatures Requirements(ShaderPackageSelection selection)
    {
        var features = DeviceFeatures.Rgba8 | DeviceFeatures.Linear | DeviceFeatures.Sync | DeviceFeatures.Readback;
        foreach (var file in selection.Packages)
        {
            if (file.Profile != "Flat2D") features |= DeviceFeatures.Hdr16 | DeviceFeatures.Depth32 | DeviceFeatures.Srgb;
            if (file.Profile == "SceneEnvironment") features |= DeviceFeatures.Cube;
            if (file.Skinning) features |= DeviceFeatures.Compute;
        }
        return features;
    }

    public static GameGraphicsLink For(GraphicsBackend backend, string view, string hash,
        ShaderPackageSelection shaders, ShadowLibraryReference? high, PostProcessLibraryReference? post)
    {
        string provider = view switch
        {
            "Flat2D" => "ncma.render.flat2d",
            "Scene3DWithHud" => "ncma.render.scene-hud",
            _ => throw new InvalidDataException("game_graphics_view")
        };
        string id = $"{backend.Key()}\n{Convert.ToHexString(SHA256.HashData(shaders.Encode()))}\n{high?.IndexHash}\n{post?.IndexHash}";
        return new(backend.ToString(), provider, backend.WindowsRecipe(), "ncma.render." + backend.Key(),
            Requirements(shaders), Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(id))),
            hash, backend == GraphicsBackend.Vulkan ? LoaderHash : null);
    }
}

public sealed partial record GameContent
{
    [System.Text.Json.Serialization.JsonIgnore]
    public GraphicsBackend Backend => Graphics == null ? GraphicsBackend.Direct3D11 : GraphicsBackends.Parse(Graphics.Renderer);

    private void ValidateGraphics()
    {
        if (Schema is 1 or 2 && Graphics == null) return;
        if (Schema is not (3 or 4) || Graphics is not { Renderer: "Vulkan" or "OpenGL", RendererHash.Length: 64 } link ||
            !link.RendererHash.All(char.IsAsciiHexDigitUpper) ||
            link != GameGraphicsLink.For(Backend, Display.View, link.RendererHash, Shaders, Shadows, Post) ||
            !Modules.Contains(link.Provider + ":" + link.Provider, StringComparer.Ordinal) ||
            Modules.Count(s => s.StartsWith("ncma.render.flat2d:", StringComparison.Ordinal) ||
                               s.StartsWith("ncma.render.scene-hud:", StringComparison.Ordinal)) != 1 ||
            !Shaders.Packages.Any(s => s.Profile == "Flat2D") ||
            (Display.View == "Scene3DWithHud") != Shaders.Packages.Any(s => s.Profile != "Flat2D"))
            throw new InvalidDataException("game_graphics_link");
    }
}
