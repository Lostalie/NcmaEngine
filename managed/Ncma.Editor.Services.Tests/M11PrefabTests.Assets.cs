using Ncma.Assets;
using Ncma.Editor.Services;

internal static partial class M11PrefabTests
{
    private static void Shelf(string output)
    {
        using var f = new Fixture(Create(output));
        var (_, a, b) = Lamps(f);
        var shelf = new EditorAssetShelf(f.Project, f.Workspace);
        var block = f.Model("block");
        var lantern = f.Model("lantern");
        var mint = f.Paint("Mint");
        var uses = shelf.Uses(mint);
        Check(uses.Length > 1 && uses.Any(u => u.ObjectId == b) && uses.All(u => u.ObjectId != a) &&
            shelf.Uses(lantern).Length == 0 && shelf.Uses(block).Any(u => u.ObjectId == a), "reference lookup");
        var before = f.Edit.State;
        var page = shelf.PrepareAsync([block, mint], default).GetAwaiter().GetResult();
        Check(page.Length == 2 && page[0].Mesh != null && page[1].Asset.Material != null &&
            f.Edit.State == before, "page changed the document");
        Reject(() => shelf.Locate(mint,a), "asset_reference_changed");
        Reject(() => shelf.PrepareAsync([block,block], default), "budget");
        Reject(() => shelf.PrepareAsync(shelf.Items.Select(i => i.Id).Take(7).ToArray(), default), "budget");

        var plan = f.Library.ReviewTemplateModel(f.Stamp, a, lantern);
        string meta = f.Project.Full("Assets/block.fbx.ncmeta");
        string paint = f.Project.Full("Assets/Mint.ncmaterial");
        var original = File.ReadAllBytes(meta);
        var color = File.ReadAllBytes(paint);
        try
        {
            File.WriteAllBytes(meta, File.ReadAllBytes(f.Project.Full("Assets/lantern.fbx.ncmeta")));
            Reject(() => shelf.PrepareAsync([block], default).GetAwaiter().GetResult(), "asset_mesh_changed");
            File.WriteAllBytes(meta,original);
            var changed = MaterialCodec.Decode(color) with { BaseColor = new(.82f,.31f,.06f,1) };
            File.WriteAllBytes(paint, MaterialCodec.Encode(changed));
            Reject(() => shelf.PrepareAsync([mint], default).GetAwaiter().GetResult(), "asset_material_changed");
            Reject(() => f.Library.Commit(plan), "prefab_assets_changed");
            Check(f.Edit.State == before && f.Mesh(a) == block && f.Material(b) == mint, "stale preview mutated state");
        }
        finally
        {
            File.WriteAllBytes(meta,original);
            File.WriteAllBytes(paint,color);
        }
        f.Owner.RefreshAssets(force:true);
        Reject(() => shelf.Locate(mint,b), "asset_preview_stale");
        var refreshed = new EditorAssetShelf(f.Project, f.Workspace);
        refreshed.Locate(block,a);
        Check(f.Edit.State.Selection == a && f.Edit.State.UndoCount == before.UndoCount, "locating added history");
    }
}
