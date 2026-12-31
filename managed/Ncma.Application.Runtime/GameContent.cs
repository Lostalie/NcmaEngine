using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ncma.Assets;

namespace Ncma.Application;

// No authoring paths, process options, editor state or assembly search directories.
public sealed record GamePhysicsLink(uint Solvers, string Sha256, string Selection);
public sealed record GameIdentity(Guid ProjectId, string ProfileId, string PlanHash, string DisplayName,
    string Version, string DataSlot, string Purpose, string RuntimeMode);
public sealed record GameDisplay(int Width, int Height, bool Fullscreen, string Quality, string View,
    Guid? Camera, string? Icon, int FrameLimit);
public sealed partial record GameContent(int Schema, GameIdentity Identity, GameDisplay Display, int Entry,
    GameSceneFile[] Scenes, GameResource[] Resources, string PackagesHash, ShaderPackageSelection Shaders,
    ShadowLibraryReference? Shadows, PostProcessLibraryReference? Post, bool Box2D, bool Jolt, string[] Modules,
    string[] Scripts)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GamePhysicsLink? PhysicsLink { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GameGraphicsLink? Graphics { get; init; }
    public const string FileName = "game.runtime.json";
    public const int MaxBytes = 2 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        MaxDepth = 16,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public byte[] Encode()
    {
        Validate();
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(this, Json);
        if (bytes.Length > MaxBytes) throw new InvalidDataException("game_content_budget");
        return bytes;
    }

    public static GameContent Read(byte[] bytes, string expectedHash, GamePayload seal)
    {
        if (bytes is not { Length: > 0 and <= MaxBytes } ||
            Convert.ToHexString(SHA256.HashData(bytes)) != expectedHash)
            throw new InvalidDataException("game_content_hash");
        var game = JsonSerializer.Deserialize<GameContent>(bytes, Json) ?? throw new InvalidDataException("game_content_json");
        if (!game.Encode().AsSpan().SequenceEqual(bytes) ||
            seal.ProjectId != game.Identity.ProjectId || seal.ProfileId != game.Identity.ProfileId ||
            seal.PlanHash != game.Identity.PlanHash || !seal.Modules.SequenceEqual(game.Modules))
            throw new InvalidDataException("game_content_identity");
        var inventory = seal.Files.ToDictionary(f => f.Path, StringComparer.Ordinal);
        void Require(string path, string? hash = null)
        {
            if (!inventory.TryGetValue(path, out var file) || hash is not null && hash != file.Sha256)
                throw new InvalidDataException("game_content_file");
        }
        Require(FileName, expectedHash);
        Require("assets/packages.index", game.PackagesHash);
        Require("plugins/NcmaPlatform.dll");
        Require("plugins/NcmaRenderer.dll", game.Graphics?.RendererHash);
        if (game.Graphics?.RuntimeHash is { } runtime)
        {
            Require(GameGraphicsLink.Loader, runtime);
            Require(GameGraphicsLink.Notice, GameGraphicsLink.NoticeHash);
        }
        else if (inventory.ContainsKey(GameGraphicsLink.Loader) || inventory.ContainsKey(GameGraphicsLink.Notice))
            throw new InvalidDataException("game_extra_graphics_runtime");
        if (game.Shadows != null) Require(ShadowLibrarySelection.IndexPath, game.Shadows.IndexHash);
        if (game.Post != null) Require(PostProcessLibrarySelection.IndexPath, game.Post.IndexHash);
        if (game.Graphics != null)
        {
            var variants = game.Shaders.Packages.Select(row => row.Path).ToHashSet(StringComparer.Ordinal);
            foreach (string path in inventory.Keys)
                if ((path.StartsWith("assets/shaders/", StringComparison.Ordinal) && !variants.Contains(path)) ||
                    (game.Shadows == null && path.StartsWith("assets/shadows/", StringComparison.Ordinal)) ||
                    (game.Post == null && path.StartsWith("assets/postprocess/", StringComparison.Ordinal)) ||
                    (game.Display.View == "Flat2D" && path == "plugins/NcmaAnimationKernel.dll"))
                    throw new InvalidDataException("game_extra_graphics_file:" + path);
        }
        if (game.Box2D || game.Jolt) Require("plugins/NcmaPhysics.dll");
        else if (inventory.ContainsKey("plugins/NcmaPhysics.dll")) throw new InvalidDataException("game_extra_physics");
        if (game.PhysicsLink is { } link)
        {
            Require("plugins/NcmaPhysics.dll", link.Sha256);
            if (inventory.ContainsKey("licenses/box2d-LICENSE.txt") != game.Box2D ||
                inventory.ContainsKey("licenses/JoltPhysics-LICENSE.txt") != game.Jolt)
                throw new InvalidDataException("game_solver_notices");
        }
        foreach (var s in game.Scenes) Require(s.File, s.Sha256);
        foreach (var a in game.Resources) Require(a.File, a.Sha256);
        foreach (var shader in game.Shaders.Packages) Require(shader.Path, shader.Sha256.ToUpperInvariant());
        return game;
    }

    private void Validate()
    {
        if (PhysicsLink is { } link && (link.Solvers is not (1 or 2) ||
            (link.Solvers == 1) != Box2D || (link.Solvers == 2) != Jolt ||
            link.Sha256 is not { Length:64 } || !link.Sha256.All(char.IsAsciiHexDigitUpper) ||
            link.Selection is not { Length:64 } || !link.Selection.All(char.IsAsciiHexDigit)))
            throw new InvalidDataException("game_solver_link");
        static bool Label(string? name) => !string.IsNullOrWhiteSpace(name) && name.Length <= 256 &&
            name.Trim() == name && !name.Any(char.IsControl);
        if (Schema is not (1 or 2 or 3 or 4) || Identity is null || Display is null || Identity.ProjectId == Guid.Empty ||
            !Label(Identity.ProfileId) || !Label(Identity.DisplayName) || !Version.TryParse(Identity.Version, out var version) ||
            version.Major < 1 || version.Build < 0 || version.Revision >= 0 ||
            Identity.RuntimeMode is not ("SelfContained" or "FrameworkDependent") ||
            Identity.Purpose is not ("Release" or "LowSpec" or "Development" or "Demo" or "CombatTest" or "Benchmark") ||
            Identity.DataSlot != (Identity.Purpose is "Release" or "LowSpec" ? "game" : Identity.Purpose.ToLowerInvariant()))
            throw new InvalidDataException("game_identity");
        AssetRecordCodec.ValidateHash(Identity.PlanHash);
        AssetRecordCodec.ValidateHash(PackagesHash);
        if (Display.Width is < 1 or > 8192 || Display.Height is < 1 or > 8192 ||
            Display.FrameLimit is < 1 or > 240 || Display.Quality is not ("Low" or "Medium" or "High") ||
            Display.View is not ("Flat2D" or "Scene3DWithHud") || Display.Camera == Guid.Empty ||
            Scenes is not { Length: > 0 and <= 128 } || Entry < 0 || Entry >= Scenes.Length ||
            Resources is not { Length: <= 4096 } || Modules is not { Length: <= 4096 } || Scripts is not { Length: <= 4096 } ||
            Shaders is null || Scripts.Any(s => !Label(s)) || Modules.Any(s => !Label(s)) ||
            !Scripts.SequenceEqual(Scripts.Distinct().Order(StringComparer.Ordinal)) ||
            !Modules.SequenceEqual(Modules.Distinct().Order(StringComparer.Ordinal)))
            throw new InvalidDataException("game_content_limits");
        _ = Shaders.CopyValidated();
        _ = Shadows?.Validate();
        _ = Post?.Validate();
        if (Display.View == "Flat2D" && (Jolt || Display.Camera.HasValue || Shadows is not null || Post is not null ||
            Shaders.Packages.Any(p => p.Profile != "Flat2D")))
            throw new InvalidDataException("game_flat_scope");
        for (int i = 0; i < Scenes.Length; i++)
        {
            var scene = Scenes[i];
            if (scene is null || scene.File != $"scenes/scene-{i:D3}.ncruntime" ||
                scene.ObjectCount is < 0 or > Ncma.Runtime.World.MaxObjects)
                throw new InvalidDataException("game_scene_contract");
            AssetRecordCodec.ValidateHash(scene.Sha256);
        }
        ValidateGraphics();
        ValidateLevels();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in Resources)
        {
            if (r is null || !Label(r.Key) || !names.Add(r.Key) || !paths.Add(r.File))
                throw new InvalidDataException("game_resource_contract");
            AssetPaths.Validate(r.File);
            AssetRecordCodec.ValidateHash(r.Sha256);
            if (!(r.Kind switch
            {
                "Ui" => r.File.EndsWith(".ncupak", StringComparison.Ordinal),
                "Audio" => r.File.EndsWith(".wav", StringComparison.Ordinal),
                "Font" => Path.GetExtension(r.File) is ".ttf" or ".otf",
                "Icon" => r.File.EndsWith(".ico", StringComparison.Ordinal),
                "Text" => r.File.EndsWith(".txt", StringComparison.Ordinal),
                _ => false
            })) throw new InvalidDataException("game_resource_kind");
        }
        if (Display.Icon is not null && !Resources.Any(r => r.Kind == "Icon" && r.File == Display.Icon))
            throw new InvalidDataException("game_icon");
    }
}

public sealed record GameReady(int ProcessId, long StartFileTime, string PlanHash, Guid Session,
    ulong Ticks, ulong Frames, string Report)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Guid? Run { get; init; }
    [JsonIgnore] public string Name => $"ready-{ProcessId}-{StartFileTime}.json";
}

public sealed record GameSceneFile(string File, string Sha256, int ObjectCount);
public sealed record GameResource(string Key, string Kind, string File, string Sha256);
