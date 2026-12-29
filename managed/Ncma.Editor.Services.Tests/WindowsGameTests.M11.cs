using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Scene.Rendering;

internal static partial class WindowsGameTests
{
    private static void M11Product(string dir, string mode, WindowsGameTools tools)
    {
        string project = M11PrefabTests.Create(dir);
        Guid a, b, mesh, first, second, template;
        using (var edit = new M11PrefabTests.Fixture(project))
        {
            (template, a, b) = M11PrefabTests.Lamps(edit);
            mesh = edit.Model("lantern");
            (first,second) = (edit.Material(a),edit.Material(b));
            Check(first != second && edit.Mesh(a) != mesh, "invalid test inputs");
            edit.Commit(edit.Library.ReviewTemplateModel(edit.Stamp,a,mesh));
            edit.Workspace.History(edit.Stamp,false);
            edit.Workspace.History(edit.Stamp,true);
        }

        Edition product;
        using (var f = new M10WorkspaceTests.Fixture(project,dir))
        {
            Check(f.Owner.Document.GetComponent<StaticMeshData>(a).MeshId == mesh &&
                f.Owner.Document.GetComponent<MaterialOverrideData>(b).MaterialId == second, "reopen mismatch");
            product = Publish(f,dir,"release",mode,tools);
        }

        // The two Play sessions run against the extracted package, with all author files
        // (including the derived cache and scene sidecar) unavailable at their old paths.
        string root = Path.GetDirectoryName(project)!;
        string held = root + ".unavailable";
        if (!Path.GetFullPath(root).StartsWith(Path.GetFullPath(dir) + Path.DirectorySeparatorChar,StringComparison.Ordinal)
            || Directory.Exists(held) || File.Exists(held) ||
            (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0) throw new IOException("M11 test root mismatch.");
        int observations = 0;
        Directory.Move(root,held);
        try
        {
            var replay = product with { VerifyLoaded = play =>
            {
                var world = play.Scene.World;
                var left = world.FindEntity(a);
                var right = world.FindEntity(b);
                Check(world.Get<StaticMeshData>(left).MeshId == mesh && world.Get<StaticMeshData>(right).MeshId == mesh &&
                    world.Get<MaterialOverrideData>(left).MaterialId == first &&
                    world.Get<MaterialOverrideData>(right).MaterialId == second, "shipping Prefab values diverged");
                observations++;
            } };
            var movement = PlayEdition(replay,Directory.CreateDirectory(Path.Combine(dir,"replay")).FullName,null);
            Check(movement.X > .1f && observations == 4, "missing replay observations");
            File.WriteAllBytes(Path.Combine(dir,"m11-player.json"),JsonSerializer.SerializeToUtf8Bytes(new
            {
                mode, template, a, b, mesh, first, second, observations, movement.Session,
                product.Payload.Identity, product.Archive.Sha256
            }));
        }
        finally { Directory.Move(held,root); }
        using var reopened = new M11PrefabTests.Fixture(project);
        Check(reopened.Library.List().Single().Instances == 2 && reopened.Material(b) == second,
            "export altered authoring state");
    }
}
