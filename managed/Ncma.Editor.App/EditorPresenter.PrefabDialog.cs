using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Scene.Prefabs;
using Ncma.Scene.Rendering;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private void PrefabButton(ulong id, string title, string command, Guid target = default, int index = 0,
        bool enabled = true, Visual visual = Visual.Default, object? review = null) =>
        AddStyled(GuiItemKind.Button, 248, id, title, new(command, target, Index:index, Operation:review),
            enabled:enabled, visual:visual);

    private void PrefabDialog(ref ulong label)
    {
        BeginDialog(247, "预制体", 696, 576);
        if (_prefabMessage.Length != 0) Note(ref label,_prefabMessage,
            _prefabSaved ? Visual.Success : Visual.Warning);
        if (_prefabReview is { } review)
        {
            PrefabConfirmation(ref label, review);
            End();
            return;
        }
        string[] tabs = ["模板库","当前实例","制作模板"];
        for (int i = 0; i < tabs.Length; ++i)
        {
            if (i > 0) Line();
            PrefabButton((ulong)i + 1, tabs[i], "pf_page", index:i,
                visual:(_prefabPage == PrefabPage.Move ? (int)PrefabPage.Instance : (int)_prefabPage) == i
                    ? Visual.ActiveTab : Visual.Tab);
        }
        Line(); PrefabButton(4,"刷新","pf_reload");
        Line(); PrefabButton(5,"返回场景","dialog_close");
        if (_page!.State.Dirty) Note(ref label,"请返回场景，用 Ctrl+S 保存当前编辑。",Visual.Warning);
        switch (_prefabPage)
        {
            case PrefabPage.Create: PrefabCreation(ref label); break;
            case PrefabPage.Move:
                if (_member != null)
                {
                    Note(ref label,"调整整份实例的放置基准",Visual.Heading);
                    Note(ref label,"所有成员一起移动，保留彼此的相对位置和已设置的材质。");
                    PositionFields(_movePosition);
                    PrefabButton(42,"预览位置调整","pf_move",enabled:!_page.State.Dirty,visual:Visual.Primary);
                }
                PrefabButton(43,"返回当前实例","pf_page",index:(int)PrefabPage.Instance);
                break;
            case PrefabPage.Instance: PrefabInstance(ref label); break;
            case PrefabPage.Templates: PrefabTemplatesPage(ref label); break;
        }
        End();
    }

    private void PrefabCreation(ref ulong label)
    {
        if (_page!.Selected is not { } selected || _member != null)
        {
            Note(ref label,"返回场景，选择一个未关联的对象作为放置基准。",Visual.Heading);
            return;
        }
        Note(ref label,$"基准对象    {BoundMessage(selected.Name,72)}      ·      已选 {_sourceObjects.Count} / 16",Visual.Heading);
        Add(GuiItemKind.Text,248,10,"模板名称",new("pf_name"),value:_templateName);
        PrefabButton(11,"预览保存","pf_save",enabled:!_page.State.Dirty && !string.IsNullOrWhiteSpace(_templateName),
            visual:Visual.Primary);
        Note(ref label,"保留原对象。可勾选其他对象一并保存，各自保持相对位置。");
        foreach (var row in _sourceRows.Skip(_memberOffset).Take(7))
            Add(GuiItemKind.Checkbox,249,AssetWidget(row.Id),BoundMessage(row.Name,72) + "   ·   " + row.Id.ToString("N")[..8],
                new("pf_member",row.Id),number:_sourceObjects.Contains(row.Id) ? 1 : 0);
        PrefabPages(12, "pf_sources", _memberOffset, _sourceRows.Length, 7);
    }

    private void PrefabTemplatesPage(ref ulong label)
    {
        if (_templates.Length == 0)
        {
            Note(ref label,"还没有模板",Visual.Heading);
            Note(ref label,"选中场景对象，打开“制作模板”保存第一份预制体。");
            return;
        }
        foreach (var item in _templates.Skip(_templateOffset).Take(4))
            AddStyled(GuiItemKind.Button,250,AssetWidget(item.Id),
                $"{BoundMessage(item.Name,60)}     v{item.Version}    ·    {item.Objects} 个对象    ·    本场景 {item.Instances} 份实例",
                new("pf_choose",item.Id),value:item.Id.ToString("D"),visual:item.Id == _template ? Visual.AssetSelected : Visual.AssetRow);
        PrefabPages(20,"pf_more",_templateOffset,_templates.Length,4);
        if (_templates.FirstOrDefault(t => t.Id == _template) is not { } current) return;
        Note(ref label,"放置位置    /    " + BoundMessage(current.Name,72),Visual.Heading);
        PositionFields(_prefabPosition);
        PrefabButton(25,"预览放置","pf_place",enabled:!_page!.State.Dirty,visual:Visual.Primary);
        Line(); PrefabButton(26,"同步当前场景","pf_sync",enabled:!_page.State.Dirty && current.Instances > 0);
        Note(ref label,"放置后会选中新实例。打开“当前实例”可更换它的材质或更新同源模型。");
    }

    private void PositionFields(System.Numerics.Vector3 value)
    {
        for (int i = 0; i < 3; i++)
            Add(GuiItemKind.Number,248,(ulong)(22+i),"XYZ"[i].ToString(),new("pf_position",Index:i),
                number:value[i],min:-10000,max:10000);
    }

    private void PrefabPages(ulong first, string command, int offset, int count, int size)
    {
        if (count <= size) return;
        PrefabButton(first, "上一页",command,index:Math.Max(0,offset-size),enabled:offset>0);
        Line(); PrefabButton(first+1,"下一页",command,index:offset+size,enabled:offset+size<count);
    }

    private void PrefabInstance(ref ulong label)
    {
        if (_member is not { } member)
        {
            Note(ref label,"请在场景中选中一个预制体实例，再打开此页。",Visual.Heading);
            return;
        }
        var info = member.Membership;
        string name = _templates.FirstOrDefault(t => t.Id == info.PrefabId)?.Name ?? "缺少模板";
        Note(ref label,$"{BoundMessage(name,55)}    v{info.BaseVersion}    /    {BoundMessage(member.Name,55)}",Visual.Heading);
        Note(ref label,"实例    " + info.InstanceId.ToString("D"));
        bool ready = !_page!.State.Dirty;
        if (workspace.Owner.Document.HasComponent<MaterialOverrideData>(member.Id) && _paints.Length > 0)
        {
            var saved = workspace.Owner.Document.GetComponent<MaterialOverrideData>(member.Id).MaterialId;
            string source = member.Overridden ? "本地覆盖" : "继承模板";
            string materialName = _paints.FirstOrDefault(p => p.Id == saved)?.Name ?? "默认";
            Note(ref label,$"当前材质    ·    {BoundMessage(materialName,42)}    /    {source}",Visual.Heading);
            AssetChoice(30,_paints,_paint,"pf_paint");
            PrefabButton(32,"仅改此实例","pf_override",enabled:ready,visual:Visual.Primary);
            Line(); PrefabButton(33,"还原材质","pf_revert",enabled:ready && member.Overridden);
            Line(); PrefabButton(34,"应用覆盖到模板","pf_apply",enabled:ready && member.Overridden);
            Line(); PrefabButton(35,"更改模板材质","pf_default",enabled:ready);
        }
        else Note(ref label,"需要有材质覆盖组件和可用的材质文件才能单独改色。");
        if (workspace.Owner.Document.HasComponent<StaticMeshData>(member.Id) && _models.Length > 0)
        {
            Note(ref label,"同源模型    ·    更新当前场景的所有同源实例",Visual.Heading);
            AssetChoice(36,_models,_mesh,"pf_mesh");
            PrefabButton(38,"预览模型更新","pf_model",enabled:ready);
        }
        Note(ref label,"位置调整和解除关联影响整份实例。删除只影响当前对象。");
        PrefabButton(41,"调整位置…","pf_start_move",enabled:ready);
        Line();
        PrefabButton(39,"解除整份实例的关联","pf_unpack",enabled:ready);
        Line(); PrefabButton(40,"删除当前对象…","pf_delete",enabled:ready);
    }

    private void AssetChoice(ulong id, ShelfAsset[] items, Guid selected, string command)
    {
        int index = Array.FindIndex(items,i => i.Id == selected);
        PrefabButton(id,"上一项",command,items[(Math.Max(0,index)+items.Length-1)%items.Length].Id);
        Line();
        var text = index < 0 ? "请选取资源" :
            $"{BoundMessage(items[index].Name,46)}    {index+1}/{items.Length}";
        AddStyled(GuiItemKind.Label,248,id+100,text,visual:Visual.Default);
        Line(); PrefabButton(id+1,"下一项",command,items[(index+1)%items.Length].Id);
    }

    private string PrefabValues(PrefabReviewedObject row)
    {
        static string Value(ShelfAsset[] items, Guid? id) => id == null || id == Guid.Empty ? "无" :
            items.FirstOrDefault(i => i.Id == id) is { } asset ? BoundMessage(asset.Name,22) : id.Value.ToString("N")[..8];
        static string Change(ShelfAsset[] items, Guid? before, Guid? after) => before == null || before == after
            ? Value(items,after) : Value(items,before) + " → " + Value(items,after);
        var values = new List<string>();
        if (row.Mesh != null || row.BeforeMesh != null)
            values.Add("模型  " + Change(_models,row.BeforeMesh,row.Mesh));
        if (row.Material != null || row.BeforeMaterial != null)
            values.Add("材质  " + Change(_paints,row.BeforeMaterial,row.Material) +
                (row.LocalOverride == true ? "（本地覆盖）" : ""));
        return string.Join("      ",values);
    }

    private void PrefabConfirmation(ref ulong label, PrefabEditReview review)
    {
        string what = review.CreatesTemplate ? "个来源对象" : "个对象有改动";
        Note(ref label,$"{review.Label}    /    {BoundMessage(review.TemplateName,58)}    v{review.Version}    ·    {review.Affected.Length} {what}",Visual.Heading);
        if (review.PreviousPlacement is { } prior)
            Note(ref label,$"原位置        X {prior.X:G6}     Y {prior.Y:G6}     Z {prior.Z:G6}");
        if (review.Placement is { } at)
            Note(ref label,$"放置位置    X {at.X:G6}     Y {at.Y:G6}     Z {at.Z:G6}");
        Note(ref label, BoundMessage(review.Scene,160));
        Note(ref label, (review.WritesTemplate ? "写入模板    " : "核对模板    ") + review.PrefabId.ToString("N") + ".ncprefab");
        if (review.Delete is Guid deleted) Note(ref label,"仅删除当前对象    " + deleted.ToString("D"),Visual.Warning);
        if (!review.Conflicts.IsEmpty)
        {
            var conflict = review.Conflicts[0];
            Note(ref label,$"材质冲突    ·    尚有 {review.Conflicts.Length} 处待决定",Visual.Warning);
            Note(ref label,"对象    " + conflict.ObjectId.ToString("D"));
            string Paint(Guid id) => (_paints.FirstOrDefault(p => p.Id == id)?.Name ?? "未登记") + "    " + id.ToString("D");
            Note(ref label,"原值        " + Paint(conflict.Original));
            Note(ref label,"模板值    " + Paint(conflict.Template));
            Note(ref label,"本地值    " + Paint(conflict.Local));
            PrefabButton(50,"保留本地材质","pf_resolve",index:(int)PrefabResolution.KeepLocal,review:review);
            Line(); PrefabButton(51,"采用模板材质","pf_resolve",index:(int)PrefabResolution.UseTemplate,review:review);
        }
        else
        {
            if (review.TemplateChange is { } change)
                Note(ref label,"模板默认值    " + PrefabValues(change),Visual.Heading);
            foreach (var row in review.Affected.Skip(_affectedOffset).Take(4))
            {
                Note(ref label,BoundMessage(row.Name,42) + "    " + row.Id.ToString("D"));
                string details = PrefabValues(row);
                if (details.Length != 0) Note(ref label,details);
            }
            PrefabPages(52,"pf_changes",_affectedOffset,review.Affected.Length,4);
            Note(ref label,review.CreatesTemplate ? "保存新模板，来源对象保持独立。" :
                "确认后立即保存。场景与关联文件可一起撤销。");
            PrefabButton(54,review.Delete.HasValue ? "确认删除此对象" : "确认保存","pf_commit",review.Delete ?? default,
                visual:review.Delete.HasValue ? Visual.Danger : Visual.Primary,review:review);
        }
        Line(); PrefabButton(55,"返回修改","pf_back");
        Line(); PrefabButton(56,"取消","dialog_close");
    }
}
