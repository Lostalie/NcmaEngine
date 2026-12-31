using System.Collections.Immutable;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ncma.Application;
using Ncma.Export;
using Ncma.Mobile;
using Ncma.Scene;
using Ncma.Ui;

namespace Ncma.Editor.Services;

// The selected desktop profile supplies the content closure, never a Windows runtime or build command.
public sealed record AndroidTarget(string Profile, string ApplicationId, int Version, int ProgressFormat = 2)
{
    public static AndroidTarget Read(string file)
    {
        using var input = File.OpenRead(file);
        if (input.Length is 0 or > 4096) throw new InvalidDataException("android_target_size");
        using var doc = JsonDocument.Parse(input);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count()!=7 ||
            !root.TryGetProperty("schemaVersion",out var schema) || !schema.TryGetInt32(out var schemaId) || schemaId!=1 ||
            !root.TryGetProperty("platform",out var os) || os.GetString()!="Android" ||
            !root.TryGetProperty("renderer",out var renderer) || renderer.GetString()!="AndroidCanvas" ||
            !root.TryGetProperty("profile",out var id) || id.GetString() is not {Length:>0} profile ||
            !root.TryGetProperty("applicationId",out var app) || app.GetString() is not string name ||
            !root.TryGetProperty("versionCode",out var code) || !code.TryGetInt32(out var version) ||
            !root.TryGetProperty("progressFormat",out var format) || !format.TryGetInt32(out var progress))
            throw new InvalidDataException("android_target_schema");
        var value = new AndroidTarget(profile,name,version,progress);
        value.Validate();
        return value;
    }

    public static AndroidTarget Default(Guid project, BuildProfile profile) =>
        new(profile.ProfileId, $"org.ncma.p{project:N}.{profile.DataSlot}", 1);

    internal void Validate()
    {
        if (ProgressFormat is not (1 or 2) || Version is < 1 or > 2100000000 || ApplicationId is not {Length: >= 3 and <= 140} ||
            !Regex.IsMatch(ApplicationId, @"\A[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+\z"))
            throw new InvalidDataException("android_identity");
    }
}

public sealed record AndroidReview(AndroidTarget Target, Guid Project, string Hash, string ContentHash,
    string Slot, string Entry, int Scenes, int Scripts, int Items, long ContentBytes, string Destination,
    string Title, string SourceHash, string Recipe, string[] Resources);

public sealed partial class GameExportWorkspace
{
    private sealed record AndroidCapture(AndroidReview Review, ExportPlan Source, Dictionary<string, byte[]> Files);
    private AndroidCapture? mobile;

    public AndroidReview ReviewAndroid(AndroidTarget target, string output)
    {
        Verify();
        Discard();
        target.Validate();
        var destination = ExportOutput.Check(output, Path.GetDirectoryName(source)!);
        if (Directory.Exists(destination) || File.Exists(destination))
            throw new IOException("android_destination_exists");
        var plan = Capture(new(target.Profile, destination), out var inputs);
        if (plan.Render.View != RuntimeView.Flat2D || plan.Render.RequiresMigration ||
            plan.Physics.Box2D || plan.Physics.Jolt || plan.Profile.Levels.Length < 2)
            throw new InvalidDataException("Android 2D 需要无物理的 Flat2D、多关卡配置。");
        // Only the built-in neutral view has a mobile translation. An arbitrary Windows
        // plugin cannot gain Android support by listing a compatible renderer.
        foreach (var candidate in plan.Closure.StartupOrder)
        {
            var m = candidate.Manifest;
            if (m.Id != RuntimeRenderPlan.FlatPlugin || m.Modules.Length != 1 ||
                m.Modules[0].BuildUnit != RuntimeRenderPlan.NeutralUnit || !m.AssetRoots.IsEmpty)
                throw new InvalidDataException($"android_provider:{target.Profile} -> {m.File} -> {m.Id}");
        }
        if (!plan.CanBuild) throw new InvalidDataException(string.Join(", ",plan.Diagnostics));
        var p = plan.Profile;
        if (!p.Distributable || p.Configuration.Value != "Release" || p.Icon != null ||
            !Regex.IsMatch(p.Brand.Value.DisplayName, @"\A[\p{L}\p{N} _.-]{1,60}\z"))
            throw new InvalidDataException("android_release_profile_required");
        var graph = new CookGraph(plan, inputs);
        if (graph.Requests.Length != 0 || graph.Overlays.Count != 1 || plan.LevelViews.Any(l =>
            l.UiDocument != graph.Overlays.Single().Key || l.Camera != null))
            throw new InvalidDataException("android_single_ui_required");
        var ui = graph.Documents[graph.Overlays.Single().Key];
        var items = MobileLayout(ui, p.Window.Value);
        var fonts = ui.Elements.Select(e => e.Font).Where(f => f != Guid.Empty).Distinct().ToArray();
        if (fonts.Length != 1) throw new InvalidDataException("android_one_font_required");
        var font = graph.Fonts[fonts[0]];
        var staged = new Dictionary<string,byte[]>(StringComparer.Ordinal);
        var files = new List<MobileFile>();
        void Resource(string name, string file)
        {
            byte[] bytes = inputs[file];
            if (bytes.Length is 0 or > FlatContent.MaxBytes) throw new InvalidDataException("android_asset_size:" + file);
            staged.Add("Assets/" + name, bytes);
            files.Add(new(name, FlatContent.Hash(bytes), bytes.Length));
        }
        Resource("ui.ttf",font.File);
        Resource("ui.ttf.license",font.File + ".license");
        foreach (var file in p.DynamicAssets.Value)
        {
            var name = Path.GetFileName(file);
            if (!Regex.IsMatch(name, @"\A[a-z][a-z0-9_]{0,47}\.wav\z"))
                throw new InvalidDataException("android_asset_unsupported:" + file);
            _ = GameWave.Decode(inputs[file]);
            Resource(name,file);
            Resource(name + ".license", file + ".license");
        }
        var classes = new SortedSet<string>(StringComparer.Ordinal);
        var levels = p.Levels.Select(level =>
        {
            var scene = SceneDocumentCodec.Decode(inputs[level.Scene]);
            var objects = scene.Objects.Select(obj =>
            {
                foreach (var c in obj.Components)
                    if (c.TypeId is not ("ncma.transform" or "ncma.scene.ui"))
                        throw new InvalidDataException($"android_component:{level.Scene}:{obj.Id}:{c.TypeId}");
                foreach (var b in obj.Behaviours)
                {
                    if (b.Exports.Length > 0 || !Regex.IsMatch(b.TypeName, @"\A[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*\z"))
                        throw new InvalidDataException($"android_binding:{level.Scene}:{obj.Id}:{b.TypeName}");
                    classes.Add(b.TypeName);
                }
                // The overlay has already been resolved to a portable draw list.
                return obj with { Components = obj.Components.Where(c => c.TypeId != "ncma.scene.ui").ToArray() };
            }).ToArray();
            var doc = new SceneDocument();
            doc.RestoreBytes(SceneDocumentCodec.Encode(scene with { Objects = objects }));
            var image = doc.BakeRuntime(doc.Revision).Image;
            return new MobileLevel(level.Id,[..level.Aliases],
                [..level.Checkpoints.Select(c => new MobilePoint(c.Id,c.ObjectId,[..c.Aliases]))],
                image.CopyBytes(),image.ContentHash);
        }).ToArray();
        int count = 0;
        foreach (var file in plan.Inputs.Where(f => f.File.StartsWith(plan.ScriptRoot + "/",StringComparison.Ordinal)
            && f.File.EndsWith(".cs",StringComparison.OrdinalIgnoreCase)))
            staged.Add($"Scripts/Game{count++:D4}.cs", inputs[file.File]);
        if (count == 0 || classes.Count == 0) throw new InvalidDataException("android_game_binding_required");
        string entry = p.Levels.Single(l => l.Scene == p.StartupScene.Value).Id;
        var data = new FlatContent(1,FlatContent.Format,p.ProjectId,p.ProfileId,p.DataSlot,plan.InputHash,
            target.ApplicationId,target.Version,p.Brand.Value.DisplayName,entry,p.Window.Value.Width,p.Window.Value.Height,
            levels,items,[..files],target.ProgressFormat);
        byte[] payload = data.Encode();
        string digest = FlatContent.Hash(payload);
        _ = FlatContent.Open(payload,digest,target.ApplicationId,target.Version);
        staged.Add("Assets/content.ncma",payload);
        string constructors = string.Join("\n",classes.Select(c => $"        \"{c}\" => new global::{c}(),"));
        string link = $$"""
            namespace Ncma.AndroidHost;
            internal static class GameLink
            {
                internal const string Identity = "{{digest}}";
                internal const string ApplicationId = "{{target.ApplicationId}}";
                internal const int Version = {{target.Version}};
                internal static global::Ncma.Behaviour Create(string type) => type switch
                {
            {{constructors}}
                    _ => throw new global::System.IO.InvalidDataException("android_unknown_binding")
                };
            }
            """;
        staged.Add("GameLink.cs", Encoding.UTF8.GetBytes(link));
        var review = new AndroidReview(target,p.ProjectId,"",digest,p.DataSlot,entry,levels.Length,count,
            items.Length,files.Sum(f => (long)f.Size) + payload.Length,destination,p.Brand.Value.DisplayName,
            plan.Hash,FlatContent.Format,[..files.Select(f=>f.Name)]);
        // The approval covers every source and asset. Only the private in-memory copy is staged.
        var receipt = JsonSerializer.SerializeToUtf8Bytes(new {
            Review=review, Files=staged.OrderBy(f=>f.Key,StringComparer.Ordinal)
                .Select(f=>new { Path=f.Key, Size=f.Value.Length, Digest=FlatContent.Hash(f.Value) })
        });
        staged.Add("review.json",receipt);
        review=review with { Hash=FlatContent.Hash(receipt) };
        mobile = new(review,plan,staged);
        return review;
    }

    public void StageAndroid(AndroidReview reviewed, string approvedHash)
        => WriteAndroidInputs(reviewed, approvedHash, null);

    private string WriteAndroidInputs(AndroidReview reviewed, string approvedHash, string? privateRoot)
    {
        Verify();
        if (mobile is not { } batch || !ReferenceEquals(batch.Review,reviewed) || reviewed.Hash != approvedHash)
            throw new InvalidOperationException("android_unreviewed");
        mobile = null;
        var path = reviewed.Destination;
        if (Directory.Exists(path) || File.Exists(path) || Capture(batch.Source.Options,out _).Hash != batch.Source.Hash)
            throw new InvalidOperationException("android_stale_inputs");
        var parent = Path.GetDirectoryName(path)!;
        using var guard = new WorkflowPhysicalPins();
        guard.Directory(parent);
        if (guard.ObservedIdentity(parent) != batch.Source.ParentIdentity)
            throw new InvalidOperationException("android_parent_changed");
        if (privateRoot != null) parent = privateRoot;
        string temp;
        using (var pins = new WorkflowPhysicalPins())
        {
            pins.Directory(parent);
            temp = pins.CreateStageChild(parent, "android-stage-" + Guid.NewGuid().ToString("N"));
            pins.CreateStageChild(temp,"Assets");
            pins.CreateStageChild(temp,"Scripts");
            foreach (var file in batch.Files)
            {
                using var stream = new FileStream(Path.Combine(temp,file.Key),FileMode.CreateNew,FileAccess.Write,FileShare.None);
                stream.Write(file.Value);
                stream.Flush(true);
            }
        }
        // Drop deny-delete pins on children before the atomic rename. Keep the parent pinned.
        if (privateRoot == null) Directory.Move(temp,path);
        else path = temp;
        guard.Directory(path);
        using var verify = new WorkflowPhysicalPins(2048);
        foreach (var file in batch.Files)
            verify.File(Path.Combine(path,file.Key.Replace('/','\\')),FlatContent.Hash(file.Value),file.Value.Length);
        return path;
    }

    private static MobileItem[] MobileLayout(UiDefinition ui, WindowSettings window)
    {
        var pages = ui.Elements.Where(e => e.Parent == ui.Root).ToDictionary(e => e.Id);
        foreach (var name in new[]{"menu.title","menu.play","menu.options","menu.pause","menu.confirm","Status"})
            if (pages.Values.Count(p => p.Name==name)!=1)
                throw new InvalidDataException("android_menu_missing:" + name);
        static uint Color(UiColor c,float opacity)
        {
            static uint Byte(float x) => (uint)Math.Clamp((int)MathF.Round(x * 255),0,255);
            return Byte(c.A*opacity)<<24 | Byte(c.R)<<16 | Byte(c.G)<<8 | Byte(c.B);
        }
        var result = new List<MobileItem>();
        foreach (var page in pages.Values.OrderBy(p=>p.Order))
        {
            if (page.Kind != UiKind.Group || page.Layout.Width != window.Width || page.Layout.Height != window.Height ||
                page.Layout.Flow != UiFlow.Free || page.Layout.Rotation != 0)
                throw new InvalidDataException("android_page:" + page.Name);
            foreach (var e in ui.Elements.Where(e => e.Parent==page.Id).OrderBy(e=>e.Order).Prepend(page))
            {
                var l = e.Layout;
                var s = e.Style;
                if (l.Flow != UiFlow.Free || l.WidthMode != UiSizing.Fixed || l.HeightMode != UiSizing.Fixed ||
                    l.Rotation != 0 || e.Image != Guid.Empty || e.Kind is UiKind.ScrollView or UiKind.Image ||
                    s.FillToken != Guid.Empty || s.ForegroundToken != Guid.Empty || s.OpacityToken != Guid.Empty ||
                    (e!=page && (l.AnchorX!=0 || l.AnchorY!=0)))
                    throw new InvalidDataException("android_layout:" + e.Name);
                if (e!=page && (!e.Visible || !e.Enabled)) continue;
                result.Add(new(e.Id,page.Name,e.Name,e.Kind.ToString(),e.Action,e.Text,l.X,l.Y,l.Width,l.Height,
                    s.CornerRadius,e.FontSize,l.Padding.Left,l.Padding.Top,Color(s.Fill,s.Opacity),Color(s.Foreground,s.Opacity)));
            }
        }
        if (ui.Elements.Any(e => e.Id!=ui.Root && e.Parent!=ui.Root && !pages.ContainsKey(e.Parent)))
            throw new InvalidDataException("android_nested_layout");
        return [..result];
    }
}
