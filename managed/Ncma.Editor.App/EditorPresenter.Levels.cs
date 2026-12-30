using Ncma.Editor.Services;
using Ncma.Gui;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private LevelDraft? _levels;
    private int _levelIndex, _anchorIndex, _pointIndex;
    private string _levelName = "", _checkpointName = "";

    private void PickLevel(LevelDraft draft, int index, int point = -1)
    {
        var source = draft.Sources[index];
        var row = draft.Find(source.Scene);
        _levelIndex = index;
        _levelName = row?.Id ?? "";
        _pointIndex = point;
        _checkpointName = "";
        _anchorIndex = 0;
        if (row != null && point >= 0)
        {
            var value = row.Checkpoints[point];
            _checkpointName = value.Id;
            _anchorIndex = source.Anchors.IndexOf(source.Anchors.First(a => a.Id == value.ObjectId));
        }
    }

    private void LevelCommand(ActionView action)
    {
        if (action.Kind == "level_open")
        {
            RequireSaved();
            _levels = _changes!.OpenLevels();
            PickLevel(_levels, _levels.Sources.IndexOf(_levels.Sources.First(x => x.Scene == _levels.Entry)));
            return;
        }
        if (_levels is not { } draft || !ReferenceEquals(action.Operation, draft)) return;
        var source = draft.Sources[_levelIndex];
        var scene = source.Scene;
        var level = draft.Find(scene);
        switch (action.Kind)
        {
            case "level_select": PickLevel(draft, action.Index); break;
            case "level_point": PickLevel(draft, _levelIndex, action.Index); break;
            case "level_anchor": _anchorIndex = action.Index; break;
            case "level_add":
            case "level_entry":
                if (string.IsNullOrWhiteSpace(_levelName)) throw new ArgumentException("请先填写关卡 ID。");
                draft.Set(scene, _levelName, action.Kind == "level_entry");
                PickLevel(draft, _levelIndex);
                break;
            case "level_copy":
                string path = draft.Duplicate(scene);
                PickLevel(draft,draft.Sources.IndexOf(draft.Sources.Single(s => s.Scene == path)));
                break;
            case "level_move":
                draft.Move(scene,action.Index);
                break;
            case "level_remove":
                draft.Remove(scene);
                PickLevel(draft, Math.Min(_levelIndex,draft.Sources.Length-1));
                break;
            case "level_assign":
                if (string.IsNullOrWhiteSpace(_checkpointName)) throw new ArgumentException("请填写检查点 ID。");
                draft.SetCheckpoint(scene, _checkpointName, source.Anchors[_anchorIndex].Id,
                    _pointIndex >= 0 ? level!.Checkpoints[_pointIndex].Id : null);
                PickLevel(draft, _levelIndex, _pointIndex < 0 ? draft.Find(scene)!.Checkpoints.Length - 1 : _pointIndex);
                break;
            case "level_delete":
                draft.RemoveCheckpoint(scene, level!.Checkpoints[_pointIndex].Id);
                PickLevel(draft, _levelIndex);
                break;
            case "level_preview":
                RequireSaved();
                _changes!.PreviewLevels(draft);
                break;
            case "level_cancel": _levels = null; break;
        }
    }

    private void LevelsDialog(ref ulong label, LevelDraft draft)
    {
        var source = draft.Sources[_levelIndex];
        var current = draft.Find(source.Scene);
        int count = current?.Checkpoints.Length ?? 0;
        void Button(ulong id, string name, string action, bool enabled = true, int index = 0, bool primary = false) =>
            ProfileButton(170 + id, name, "level_" + action, enabled, primary, draft, index);
        Note(ref label,$"关卡目录    ·    已选 {draft.Levels.Length}    /    入口 {draft.Entry}",Visual.Heading);
        Button(1,"上一场景","select",_levelIndex > 0,_levelIndex - 1);
        Line(); Button(2,"下一场景","select",_levelIndex + 1 < draft.Sources.Length,_levelIndex + 1);
        Line(); Note(ref label,BoundMessage($"{_levelIndex+1}/{draft.Sources.Length}    {source.Scene}",400));
        Add(GuiItemKind.Text,246,173,"关卡 ID",new("level_name",Operation:draft),value:_levelName);
        Button(4,current == null ? "加入配置" : "更新 ID","add");
        Line(); Button(5,"设为入口","entry");
        Line(); Button(6,"从配置移除","remove",current != null && source.Scene != draft.Entry);
        Note(ref label,"用小写字母开头，可用数字、点和短横线。改名保留旧 ID 供读档。",Visual.Muted);
        if (current != null)
        {
            int position = draft.Levels.IndexOf(current);
            Button(17,"复制为新关卡","copy");
            Line(); Button(18,"上移","move",position>0,position-1);
            Line(); Button(19,"下移","move",position+1<draft.Levels.Length,position+1);
            Line(); Note(ref label,$"发布顺序 {position+1}/{draft.Levels.Length}");
        }
        if (current != null && !source.Anchors.IsEmpty)
        {
            Note(ref label,$"检查点    ·    {count} 处",Visual.Heading);
            Button(7,"新检查点","point",true,-1);
            Line(); Button(8,"上一处","point",_pointIndex>0,_pointIndex-1);
            Line(); Button(9,"下一处","point",_pointIndex+1<count,_pointIndex+1);
            Line(); Note(ref label,_pointIndex<0 ? "新增" : $"编辑第 {_pointIndex+1} 处");
            Add(GuiItemKind.Text,246,180,"检查点 ID",new("level_checkpoint",Operation:draft),value:_checkpointName);
            var anchor = source.Anchors[_anchorIndex];
            Button(11,"上一对象","anchor",_anchorIndex>0,_anchorIndex-1);
            Line(); Button(12,"下一对象","anchor",_anchorIndex+1<source.Anchors.Length,_anchorIndex+1);
            Line(); Note(ref label,BoundMessage(anchor.Name,120) + "   " + anchor.Id.ToString("N")[..8]);
            Button(13,_pointIndex<0 ? "添加到草稿" : "更新检查点","assign");
            Line(); Button(14,"移除检查点","delete",_pointIndex>=0);
        }
        else Note(ref label,current == null ? "先把场景加入配置，再选择检查点。" : "此场景没有带变换的对象。",Visual.Muted);
        Note(ref label,"仅预览已加入草稿的更改。移除关卡或检查点可能影响旧进度。",Visual.Warning);
        Button(15,"预览保存…","preview",primary:true);
        Line(); Button(16,"放弃草稿","cancel");
    }
}
