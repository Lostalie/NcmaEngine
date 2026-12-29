using Ncma.Assets;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Runtime;
using Ncma.Scene.Prefabs;
using Ncma.Scene.Rendering;
using V3 = System.Numerics.Vector3;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private enum PrefabPage { Templates, Instance, Create, Move }
    private EditorPrefabLibrary? _prefabs;
    private bool _prefabDialog, _prefabSaved;
    private PrefabPage _prefabPage;
    private PrefabRow[] _templates = [];
    private PrefabMember? _member;
    private Guid _template, _paint, _mesh;
    private int _templateOffset, _memberOffset, _affectedOffset;
    private string _templateName = "", _prefabMessage = "";
    private V3 _prefabPosition, _movePosition;
    private PrefabEditReview? _prefabReview;
    private readonly HashSet<Guid> _sourceObjects = [];
    private EditorObjectRow[] _sourceRows = [];
    private ShelfAsset[] _paints = [], _models = [];

    private void OpenPrefabDialog()
    {
        ClosePopovers();
        CancelInteraction();
        _prefabSaved = false;
        _prefabMessage = "";
        _prefabReview = null;
        _prefabDialog = true;
        _memberOffset = _affectedOffset = 0;
        _sourceObjects.Clear();
        _templateName = _page!.Selected?.Name ?? "预制体";
        if (_page.Selected is { } selected) _sourceObjects.Add(selected.Id);
        _prefabPosition = SelectedPivot() + new V3(2,0,0);
        ReloadPrefabs();
        _prefabPage = _member != null ? PrefabPage.Instance :
            _templates.Length == 0 ? PrefabPage.Create : PrefabPage.Templates;
        _generation = checked(_generation + 1);
    }

    private V3 SelectedPivot() => workspace.Owner.Edit!.State.Selection is { } selected &&
        workspace.Owner.Document.HasComponent<TransformData>(selected) ?
        workspace.Owner.Document.GetComponent<TransformData>(selected).Position : V3.Zero;

    private void ReloadPrefabs()
    {
        _templates = []; _member = null; _sourceRows = []; _models = []; _paints = [];
        try
        {
            var selected = workspace.Owner.Edit!.State.Selection;
            var members = _prefabs!.Members();
            var linked = members.Select(m => m.Id).ToHashSet();
            _sourceRows = workspace.Owner.Document.CaptureSnapshot().Objects
                .Where(o => o.Id != selected && !linked.Contains(o.Id))
                .Select(o => new EditorObjectRow(o.Id, o.Name, o.Components.Length, o.Behaviours.Length)).ToArray();
            _member = members.SingleOrDefault(m => m.Id == selected);
            _templates = _prefabs.List();
            if (_member != null) _template = _member.Membership.PrefabId;
            if (!_templates.Any(row => row.Id == _template)) _template = _templates.FirstOrDefault()?.Id ?? Guid.Empty;
            _templateOffset = Math.Max(0, Array.FindIndex(_templates,t => t.Id == _template)) / 4 * 4;
            var items = new EditorAssetShelf(_authoring!, workspace).Items;
            _paints = items.Where(i => i.Kind == AssetKind.Material).ToArray();
            _models = items.Where(i => i.Kind == AssetKind.StaticMesh).ToArray();
            if (_member != null)
            {
                var document = workspace.Owner.Document;
                _paint = document.HasComponent<MaterialOverrideData>(_member.Id) ?
                    document.GetComponent<MaterialOverrideData>(_member.Id).MaterialId : Guid.Empty;
                _mesh = document.HasComponent<StaticMeshData>(_member.Id) ?
                    document.GetComponent<StaticMeshData>(_member.Id).MeshId : Guid.Empty;
            }
        }
        catch (Exception e) when (e is not OutOfMemoryException and not AccessViolationException)
        { _prefabSaved = false; _prefabMessage = PrefabError(e); }
    }

    private void ClosePrefabDialog()
    {
        _prefabReview = null; _prefabDialog = false;
        _sourceObjects.Clear(); _templates = []; _sourceRows = []; _member = null; _models = []; _paints = [];
    }

    private void PrefabCommand(ActionView action, GuiEvent e, string text)
    {
        if (action.Kind == "pf_name") { if (e.Phase != 1) _templateName = text; return; }
        if (e.Phase != 3) return;
        _prefabSaved = false;
        _prefabMessage = "";
        try
        {
            var library = _prefabs!;
            var stamp = _page!.Stamp;
            switch (action.Kind)
            {
                case "dialog_close": DismissWorkspaceDialog(); return;
                case "pf_page": _prefabPage = (PrefabPage)action.Index; break;
                case "pf_reload": _prefabReview = null; ReloadPrefabs(); break;
                case "pf_start_move":
                    if (_member == null) return;
                    _movePosition = _member.Placement.ToVector();
                    _prefabPage = PrefabPage.Move;
                    break;
                case "pf_more": _templateOffset = action.Index; break;
                case "pf_sources": _memberOffset = action.Index; break;
                case "pf_changes": _affectedOffset = action.Index; break;
                case "pf_choose": _template = action.Object; break;
                case "pf_position":
                    if (e.Value is < -10000 or > 10000) throw new ArgumentException("位置超出范围。");
                    if (_prefabPage == PrefabPage.Move) _movePosition[action.Index] = (float)e.Value;
                    else _prefabPosition[action.Index] = (float)e.Value;
                    return;
                case "pf_member":
                    if (e.Value == 0) _sourceObjects.Remove(action.Object);
                    else if (_sourceObjects.Count < PrefabDocumentCodec.MaxObjects) _sourceObjects.Add(action.Object);
                    else throw new ArgumentException("最多可选择 16 个对象。");
                    break;
                case "pf_paint": _paint = action.Object; break;
                case "pf_mesh": _mesh = action.Object; break;
                case "pf_back": _prefabReview = null; break;
                case "pf_resolve":
                    if (!ReferenceEquals(action.Operation, _prefabReview)) return;
                    _prefabReview = library.Resolve(_prefabReview!, _prefabReview!.Conflicts[0].Key,
                        (PrefabResolution)action.Index);
                    break;
                case "pf_commit":
                    if (action.Operation is not PrefabEditReview reviewed || !ReferenceEquals(reviewed, _prefabReview)) return;
                    RequireSaved();
                    library.Commit(reviewed, reviewed.Delete.HasValue ? action.Object : null);
                    _prefabReview = null; _refreshRenderAssets = true;
                    _template = reviewed.PrefabId;
                    if (reviewed.Placement != null)
                    {
                        if (reviewed.PreviousPlacement == null) _prefabPosition.X += 2;
                        FocusSceneObject();
                    }
                    _prefabSaved = true;
                    _prefabPage = PrefabPage.Templates;
                    _prefabMessage = reviewed.Label + "已保存。可用 Ctrl+Z 撤销。";
                    _sourceObjects.Clear();
                    if (reviewed.Selection is Guid selected)
                    {
                        _sourceObjects.Add(selected);
                        _templateName = workspace.Owner.Document.GetObjectName(selected);
                        RevealRow(selected);
                    }
                    ReloadPrefabs();
                    break;
                default:
                    if (!action.Kind.StartsWith("pf_", StringComparison.Ordinal)) return;
                    RequireSaved();
                    _affectedOffset = 0;
                    _prefabReview = action.Kind switch
                    {
                        "pf_save" => library.ReviewSave(stamp, _sourceObjects.OrderBy(id => id != _page.State.Selection)
                            .ThenBy(id => id).ToArray(), _templateName.Trim(), PrefabPoint.From(SelectedPivot())),
                        "pf_place" => library.ReviewPlace(stamp, _template, PrefabPoint.From(_prefabPosition)),
                        "pf_sync" => library.ReviewSync(stamp, _template),
                        "pf_override" => library.ReviewMaterial(stamp, _member!.Id, _paint),
                        "pf_move" => library.ReviewMove(stamp, _member!.Id, PrefabPoint.From(_movePosition)),
                        "pf_revert" => library.ReviewMaterial(stamp, _member!.Id, null),
                        "pf_apply" => library.ReviewApplyMaterial(stamp, _member!.Id),
                        "pf_model" => library.ReviewTemplateModel(stamp, _member!.Id, _mesh),
                        "pf_default" => library.ReviewTemplateMaterial(stamp, _member!.Id, _paint),
                        "pf_unpack" => library.ReviewUnpack(stamp, _member!.Id),
                        "pf_delete" => library.ReviewDeleteMember(stamp, _member!.Id),
                        _ => throw new ArgumentException("未知预制体操作。")
                    };
                    break;
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
        { _prefabMessage = PrefabError(error); }
        _generation = checked(_generation + 1);
    }

    private void RevealRow(Guid id)
    {
        _objectSearch = "";
        _offset = Math.Max(0, Array.IndexOf(workspace.Owner.Document.GetObjectIds(), id)) / 32 * 32;
    }

    private static string PrefabError(Exception error) => error.Message switch
    {
        "prefab_template_limit" => "已达到 256 份模板上限，请先整理工程。",
        "prefab_no_change" => "当前已经是这个版本，没有需要保存的改动。",
        "prefab_sync_first" => "模板文件已更新，请先在模板库中同步当前场景。",
        "prefab_member_diverged" => "实例与已保存的覆盖记录不一致，请检查外部改动。",
        "prefab_instances_changed" => "实例记录被外部修改。请检查文件，再重开工程。",
        "prefab_review_stale" or "asset_file_conflict" or "prefab_assets_changed" or "prefab_review_required"
            => "文件或资源版本已变化。请刷新并重新核对。",
        "prefab_requires_current_idle_edit" or "prefab_scene_scope" => "请先停止运行，再打开已登记的项目场景。",
        "prefab_same_version_changed" => "同一版本的模板内容被改动，请核对模板版本。",
        "prefab_template_stale" => "模板文件早于当前实例的基准版本，请核对后再同步。",
        "prefab_template_member_removed" or "prefab_template_member_added" =>
            "模板的成员数量或标识已改变，暂不支持自动合并。原有对象保持不变。",
        "prefab_component_structure_changed" => "组件类型或版本已改变，暂不支持结构合并。",
        "prefab_scene_stale" => "场景内容已在外部修改，请重开后再试。",
        "prefab_missing" => "找不到当前实例的模板文件，请先恢复模板。",
        "prefab_nested_unsupported" => "请先解除实例关联，再用它制作新模板。",
        _ when error.Message.StartsWith("prefab_binding_not_trusted", StringComparison.Ordinal) =>
            "当前模板不支持脚本绑定，请选择没有绑定行为的对象。",
        _ => BoundMessage(error.Message,480)
    };
}
