using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.InteropServices;
using Ncma.Assets;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Rendering;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private EditorAssetShelf? _shelf;
    private int _shelfOffset, _usageOffset, _imageInsert;
    private ShelfAsset? _detail;
    private AssetUse[] _uses = [];
    private string _previewError = "";
    private float _previewAngle = -.56f;
    private ImmutableArray<AssetThumbnail> _thumbnails;
    private CancellationTokenSource? _imageCancel;
    private Task<ImmutableArray<AssetThumbnail>>? _imageJob;
    internal bool AssetPreviewActive => _shelf != null;
    internal bool AssetPageReady => !_thumbnails.IsDefaultOrEmpty;
    internal bool AssetPageSubmitted { get; private set; }

    private void OpenAssetShelf()
    {
        CancelInteraction();
        ClosePopovers();
        _shelf = new(_authoring!,workspace);
        _shelfOffset = 0;
        LoadShelf(null);
        _generation = checked(_generation+1);
    }

    private void LoadShelf(ShelfAsset? item)
    {
        var shelf = _shelf!;
        if (_imageJob != null) throw new InvalidOperationException("请等待上一页预览加载完成。");
        _thumbnails = default;
        _detail = item;
        _uses = item == null ? [] : shelf.Uses(item.Id);
        _usageOffset = 0;
        _previewError = "";
        _previewAngle = -.56f;
        Guid[] ids = item != null ? [item.Id] :
            shelf.Items.Skip(_shelfOffset).Take(EditorAssetShelf.PageSize).Select(i => i.Id).ToArray();
        if (ids.Length == 0) return;
        _imageCancel = new();
        _imageJob = shelf.PrepareAsync(ids,_imageCancel.Token);
    }

    internal void CloseAssetShelf()
    {
        _shelf = null; _detail = null; _uses = []; _thumbnails = default;
        _imageCancel?.Cancel();
        if (_imageJob != null)
        {
            var cancellation = _imageCancel;
            _ = _imageJob.ContinueWith(t => { _ = t.Exception; cancellation?.Dispose(); },
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
        else _imageCancel?.Dispose();
        _imageJob = null; _imageCancel = null; _previewError = "";
    }

    private void ShelfCommand(ActionView action, GuiEvent e, string text)
    {
        if (e.Phase != 3) return;
        try
        {
            var shelf = _shelf!;
            switch (action.Kind)
            {
                case "shelf_close": DismissWorkspaceDialog(); return;
                case "shelf_reload": CloseAssetShelf(); OpenAssetShelf(); return;
                case "shelf_page": _shelfOffset = action.Index; LoadShelf(null); break;
                case "shelf_detail": LoadShelf(shelf.Items.Single(i => i.Id == action.Object)); break;
                case "shelf_rotate": _previewAngle = MathF.IEEERemainder(_previewAngle + action.Index * .4f, MathF.Tau); break;
                case "shelf_uses": _usageOffset = action.Index; break;
                case "shelf_locate":
                    shelf.Locate(_detail!.Id,action.Object);
                    RevealRow(action.Object);
                    DismissWorkspaceDialog();
                    FocusSceneObject();
                    return;
                case "shelf_image":
                    if (!AssetPageReady || _detail != null) return;
                    var parts = text.Split(' ');
                    if (parts.Length != 2 || !float.TryParse(parts[0],CultureInfo.InvariantCulture,out var x) ||
                        !float.TryParse(parts[1],CultureInfo.InvariantCulture,out var y) ||
                        !(x >= 0 && x < 1 && y >= 0 && y < 1)) return;
                    int columns = AssetPreviewRenderer.Columns(_thumbnails.Length, Viewport.Width/Viewport.Height);
                    int rows = (_thumbnails.Length+columns-1)/columns;
                    int index = (int)(y*rows)*columns+(int)(x*columns);
                    if (index < _thumbnails.Length) LoadShelf(_thumbnails[index].Asset);
                    break;
                default: return;
            }
        }
        catch (Exception e1) when (e1 is not OutOfMemoryException and not AccessViolationException)
        { _previewError = BoundMessage(e1.Message,320); }
        _generation = checked(_generation+1);
    }

    private GuiFrame BuildShelf(ulong frameId, float width, float height)
    {
        AssetPageSubmitted = false;
        var shelf = _shelf!;
        if (_imageJob is { IsCompleted:true } completed)
        {
            _imageJob = null; _imageCancel?.Dispose(); _imageCancel = null;
            try { _thumbnails = completed.GetAwaiter().GetResult(); }
            catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
            {
                _previewError = error.Message switch
                {
                    "asset_material_changed" or "asset_mesh_changed" => "模型或材质已变化，请刷新并重新选择。",
                    _ when error is FileNotFoundException or DirectoryNotFoundException => "找不到模型或材质文件，请检查路径并刷新。",
                    _ => BoundMessage(error.Message,320)
                };
            }
            _generation = checked(_generation+1);
        }
        if (!shelf.IsCurrent)
        {
            _thumbnails = default;
            _previewError = "资源或场景已变化，请刷新预览。";
        }
        float side = Math.Min(Math.Clamp(width*.29f,282,422),width*.55f);
        ulong label = 10000;
        void Button(ulong id, string name, string kind, int index = 0, bool enabled = true, Visual visual = Visual.Default) =>
            AddStyled(GuiItemKind.Button,252,id,name,new(kind,Index:index),enabled:enabled,visual:visual);
        Panel(251,"资源预览与引用",0,0,side,height,"Esc  返回",Visual.Folder);
        Button(1,"返回场景","shelf_close",visual:Visual.Primary);
        Line(); Button(2,"刷新","shelf_reload",enabled:_imageJob == null);
        if (_previewError.Length > 0) Note(ref label,_previewError,Visual.Warning);
        if (_detail is { } item)
        {
            Button(3,"所有缩略图","shelf_page",_shelfOffset,_imageJob == null);
            Note(ref label,BoundMessage(item.Name,68),Visual.Heading);
            Note(ref label,BoundMessage(item.Path,170));
            if (item.Material is { } m)
            {
                Note(ref label,$"线性 RGB    {m.BaseColor.R:0.##}   {m.BaseColor.G:0.##}   {m.BaseColor.B:0.##}");
                Note(ref label,$"金属度    {m.Metallic:0.##}      粗糙度    {m.Roughness:0.##}");
            }
            else if (AssetPageReady && _thumbnails[0].Mesh is { } mesh)
                Note(ref label,$"{mesh.VertexCount:N0} 个顶点    ·    {mesh.Indices.Length/3:N0} 个三角形");
            Button(4,"向左旋转","shelf_rotate",-1); Line(); Button(5,"向右旋转","shelf_rotate",1);
            Note(ref label,$"当前场景直接引用    {_uses.Length}",Visual.Heading);
            foreach (var use in _uses.Skip(_usageOffset).Take(10))
                AddStyled(GuiItemKind.Button,254,AssetWidget(use.ObjectId),
                    BoundMessage(use.Name,48) + "   ·   " + use.ObjectId.ToString("N")[..8],
                    new("shelf_locate",use.ObjectId),value:use.Component,enabled:shelf.IsCurrent,visual:Visual.ObjectRow);
            if (_uses.Length > 10)
            {
                Button(6,"上一页","shelf_uses",_usageOffset-10,_usageOffset>0);
                Line(); Button(7,"下一页","shelf_uses",_usageOffset+10,_usageOffset+10<_uses.Length);
            }
        }
        else
        {
            Note(ref label,$"静态网格与材质    {shelf.Items.Length}",Visual.Heading);
            int number = _shelfOffset;
            foreach (var asset in shelf.Items.Skip(_shelfOffset).Take(EditorAssetShelf.PageSize))
                AddStyled(GuiItemKind.Button,253,AssetWidget(asset.Id),
                    $"{++number:00}    {AssetKindLabel(asset.Kind)}    /    {BoundMessage(asset.Name,45)}",
                    new("shelf_detail",asset.Id),value:asset.Path,enabled:_imageJob == null && shelf.IsCurrent,visual:Visual.AssetRow);
            if (shelf.Items.Length > EditorAssetShelf.PageSize)
            {
                Button(8,"上一页","shelf_page",_shelfOffset-EditorAssetShelf.PageSize,_shelfOffset>0 && _imageJob == null);
                Line(); Button(9,"下一页","shelf_page",_shelfOffset+EditorAssetShelf.PageSize,
                    _shelfOffset+EditorAssetShelf.PageSize<shelf.Items.Length && _imageJob == null);
            }
            Note(ref label,"点击缩略图查看详情。选择引用对象可返回场景并对准它。");
        }
        End();
        Panel(252,_detail == null ? "缩略图" : _detail.Kind == AssetKind.Material ? "材质球" : "模型",
            side+6,0,Math.Max(1,width-side-6),height,"独立相机",Visual.Viewport);
        if (!AssetPageReady) Note(ref label,_imageJob != null ? "正在准备预览…" :
            _previewError.Length != 0 ? "请检查资源后重试。" : "当前没有可预览的网格或材质。");
        Viewport = (side+14,42,Math.Max(1,width-side-22),Math.Max(1,height-50));
        _imageInsert = _items.Count;
        if (AssetPageReady && _detail == null)
        {
            Add(GuiItemKind.OverlayBegin,252,20,"");
            SetRect(Viewport.X,Viewport.Y,Viewport.Width,Viewport.Height);
            int columns = AssetPreviewRenderer.Columns(_thumbnails.Length, Viewport.Width/Viewport.Height);
            int rows = (_thumbnails.Length+columns-1)/columns;
            for (int i=0;i<_thumbnails.Length;i++)
            {
                float x = (i%columns+.06f)/columns, y = (i/columns+.05f)/rows;
                Add(GuiItemKind.CanvasText,252,(ulong)(30+i),$"{_shelfOffset+i+1:00}   {BoundMessage(_thumbnails[i].Asset.Name,24)}",
                    number:0xffe9e2d7,min:14,max:14);
                SetRect(x,y,0,0);
            }
            Add(GuiItemKind.CanvasEnd,252,21,"");
        }
        End();
        _frame = new() { StructSize = (uint)Marshal.SizeOf<GuiFrame>(), Frame = frameId, ViewGeneration = _generation,
            DocumentGeneration = _page!.Stamp.Generation, Revision = _page.Stamp.Revision,
            ItemCount = (uint)_items.Count, TextBytes = (uint)_text.Count };
        return _frame;
    }

    internal GuiFrame AttachAssetPreview(AssetPreviewRenderer renderer, ulong frame, float dpiX, float dpiY)
    {
        var area = Viewport;
        // Match the logical grid for labels and hit testing even when the target is
        // downsampled on high-DPI displays or rounding straddles the column threshold.
        float scale = Math.Min(Math.Max(dpiX,dpiY),2048f / Math.Max(area.Width,area.Height));
        var token = renderer.Submit(frame,_thumbnails,Math.Clamp((uint)Math.Ceiling(area.Width*scale),1,2048),
            Math.Clamp((uint)Math.Ceiling(area.Height*scale),1,2048),area.Width/area.Height,_previewAngle);
        AssetPageSubmitted = true;
        _items.Insert(_imageInsert,GuiItem.Image(252,10,token,area.X,area.Y,area.Width,area.Height,enabled:_detail == null));
        _actions.Add((252,10),new("shelf_image"));
        _frame.ItemCount = (uint)_items.Count;
        return _frame;
    }
}
