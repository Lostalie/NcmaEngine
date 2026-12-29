using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Platform;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private BehaviourWorkspace? _behaviours;
    private bool _scriptDialog;
    private string _newType = "Mover", _scriptMessage = "";
    private int _scriptType, _scriptPage;

    private void OpenBehaviours(bool play)
    {
        if (_behaviours == null) return;
        ClosePopovers();
        _scriptDialog = true;
        _scriptMessage = "";
        _scriptPage = 0;
        _generation++;
        if (play)
        {
            try
            {
                RequireSaved();
                if (!_behaviours.Stale) _behaviours.ReviewPlay();
                else _behaviours.ReviewInputs();
            }
            catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
            { _scriptMessage = error.Message; }
        }
    }

    private void PollBehaviourBuild()
    {
        if (_behaviours?.Building is not { Completion.IsCompleted:true }) return;
        try
        {
            _behaviours.Pump();
            _scriptType = Math.Max(0, _behaviours.BindingTypes.IndexOf(_behaviours.PendingBinding?.Type ?? ""));
            _scriptMessage = "";
            Feedback("C# 编译通过，尚未执行代码");
        }
        catch (OperationCanceledException) { _scriptMessage = "已取消编译。"; }
        catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
        { _scriptMessage = error.Message; Feedback("C# 编译未完成 · " + _scriptMessage, true); }
        _generation++;
    }

    internal void DrainBehaviours()
    {
        _experiment?.Dispose();
        if (_behaviours?.Building is not { } build) return;
        build.Cancel();
        while (!build.Completion.IsCompleted) Thread.Sleep(30);
        PollBehaviourBuild();
    }

    private void ScriptCommand(ActionView action, GuiEvent e, string text)
    {
        var scripts = _behaviours!;
        if (action.Kind == "script_type") { _newType = text; return; }
        if (e.Phase != 3) return;
        _scriptMessage = "";
        try
        {
            switch (action.Kind)
            {
                case "dialog_close": DismissWorkspaceDialog(); return;
                case "script_page": _scriptPage = action.Index; break;
                case "script_new": scripts.PreviewSource(action.Object, _newType, true); break;
                case "script_select":
                    if (filePicker?.Invoke(LocalFileKind.OpenBehaviour) is { } path)
                        scripts.PreviewSource(action.Object, path, false);
                    break;
                case "script_confirm": scripts.ConfirmSource((BehaviourSourceReview)action.Operation!); break;
                case "script_clear": scripts.CancelBinding(); break;
                case "script_review": RequireSaved(); _scriptPage = 0; scripts.ReviewInputs(); break;
                case "script_prepare":
                    RequireSaved(); scripts.Prepare((BehaviourPreparation)action.Operation!); break;
                case "script_compile":
                    RequireSaved(); scripts.ApproveCompile((BehaviourCompilation)action.Operation!); break;
                case "script_cancel": scripts.Dismiss(); break;
                case "script_next": _scriptType = (_scriptType+1) % scripts.BindingTypes.Length; break;
                case "script_bind":
                    scripts.Bind((BehaviourSourceReview)action.Operation!, action.Field);
                    DismissWorkspaceDialog();
                    Feedback("已绑定 " + action.Field + "，可用 Ctrl+Z 撤销。按 Ctrl+S 保存后试跑。");
                    return;
                case "script_review_play": RequireSaved(); scripts.ReviewPlay(); break;
                case "script_execute":
                    RequireSaved();
                    scripts.StartTrusted((BehaviourPlayReview)action.Operation!);
                    DismissWorkspaceDialog();
                    Feedback("试跑中 · A / D 移动，停止后返回编辑场景");
                    return;
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
        {
            _scriptMessage = error.Message;
        }
        _generation++;
    }

    private void ScriptChoices(ref ulong label)
    {
        var service = _behaviours!;
        if (service.PendingBinding is { } pending)
        {
            Note(ref label,$"待绑定    {pending.Path}   →   {_page!.Selected?.Name}",Visual.Heading);
            var choices = service.BindingTypes;
            if (!choices.IsEmpty)
            {
                _scriptType = Math.Clamp(_scriptType, 0, choices.Length-1);
                string type = choices[_scriptType];
                Note(ref label,$"行为类型    {type}    ·    {_scriptType+1}/{choices.Length}");
                AddStyled(GuiItemKind.Button,244,11,"下一类型",new("script_next"),enabled:choices.Length>1);
                Line(); AddStyled(GuiItemKind.Button,244,12,"确认绑定到所选对象",new("script_bind",Field:type,Operation:pending),visual:Visual.Primary);
            }
            else if (!service.Stale)
                Note(ref label,"此文件没有可绑定的公开行为。请检查类型或重新选择脚本。",Visual.Warning);
            AddStyled(GuiItemKind.Button,244,13,"取消绑定意图",new("script_clear"));
        }
        else if (_page!.Selected is { } target)
        {
            Note(ref label,"所选对象    " + BoundMessage(target.Name,160), Visual.Heading);
            Add(GuiItemKind.Text,244,14,"新行为类名",new("script_type"),_newType);
            AddStyled(GuiItemKind.Button,244,15,"预览新脚本",new("script_new",target.Id));
            Line(); AddStyled(GuiItemKind.Button,244,16,"选择已有 .cs…",new("script_select",target.Id),enabled:filePicker != null);
        }
        else Note(ref label,"如需创建或绑定行为，请先在场景中选择对象。");
        Note(ref label,"可在外部编辑器修改源文件并保存。再复核当前工程的脚本和引用。",Visual.Muted);
        if (workspace.Owner.Edit!.State.Dirty)
            Note(ref label,"请返回工作区按 Ctrl+S 保存场景，再编译或试跑。",Visual.Warning);
        if (!service.Diagnostics.IsEmpty)
        {
            _scriptPage = Math.Clamp(_scriptPage,0,(service.Diagnostics.Length-1)/3);
            foreach (var item in service.Diagnostics.Skip(_scriptPage*3).Take(3))
                Note(ref label,BoundMessage($"[{item.Profile}] {item.File} ({item.Line},{item.Column})  {item.Code}  {item.Message}",680),Visual.Error);
            if (service.Diagnostics.Length > 3)
                AddStyled(GuiItemKind.Button,244,17,"下一页诊断",new("script_page",Index:(_scriptPage+1)%((service.Diagnostics.Length+2)/3)));
        }
        AddStyled(GuiItemKind.Button,244,18,"复核编译输入",new("script_review"),visual:Visual.Primary);
        Line(); AddStyled(GuiItemKind.Button,244,19,"复核运行",new("script_review_play"),
            enabled:!service.Stale && service.PendingBinding==null);
    }

    private void ScriptDialog(ref ulong label)
    {
        var service = _behaviours!;
        void Button(ulong id, string title, string command, object? review = null, bool primary = false,
            bool enabled = true, Guid target = default, int index = 0, string field = "") =>
            AddStyled(GuiItemKind.Button,244,id,title,new(command,target,field,index,review),
                enabled:enabled,visual:primary ? Visual.Primary : Visual.Default);
        BeginDialog(243, "C# 行为与试跑", 738, 580);
        Note(ref label,$"{_authoring!.Name}    /    {_authoring.Profile.ProfileId}    ·    {SavedState()}", Visual.Heading);
        Note(ref label,BoundMessage(Path.Combine(_authoring.Root,_authoring.Project.ScriptRoot.Value),890), Visual.Muted);
        if (_scriptMessage.Length != 0) Note(ref label,BoundMessage(_scriptMessage,600), Visual.Warning);
        if (service.LastGoodHash != null)
            Note(ref label,(service.Stale ? "旧产物已过期，不能运行    " : "上次编译    ") + service.LastGoodHash, Visual.Muted);

        if (service.Building != null)
        {
            if (service.Building.Waiting is { } ready)
            {
                Note(ref label,"离线准备完成 · 只编译已审阅的输入，不启动游戏", Visual.Heading);
                Note(ref label,"命令摘要    " + ready.CommandHash);
                Note(ref label,"准备摘要    " + ready.Fingerprint);
                Button(1,"确认编译","script_compile",ready,true);
            }
            else Note(ref label,"正在准备或编译，请等待工作进程退出。");
            Button(2,"取消任务","script_cancel");
        }
        else if (service.SourceReview is { } source)
        {
            Note(ref label,source.Create ? "创建源文件 · 不覆盖现有文件" : "从已保存源码选择行为",Visual.Heading);
            Note(ref label,source.Create ? source.Path + "    ·    " + source.Type : source.Path);
            Note(ref label,"编译通过后再确认绑定。撤销场景绑定会保留源文件。");
            Button(3,source.Create ? "创建脚本" : "选择此文件","script_confirm",source,true);
            Line(); Button(4,"取消选择","script_clear");
        }
        else if (service.Preparation is { } inputs)
        {
            Note(ref label,$"准备离线编译    ·    SDK {inputs.Sdk}    ·    .NET {inputs.Framework}",Visual.Heading);
            Note(ref label,"工具与引用    " + inputs.ToolHash);
            Note(ref label,"已保存输入    " + inputs.SourceHash);
            Note(ref label,BoundMessage("独立目录    " + inputs.Destination,820));
            int last = (inputs.Scripts.Length - 1) / 5;
            foreach (var file in inputs.Scripts.Skip(_scriptPage*5).Take(5))
                Note(ref label,$"{file.RelativePath}   ·   {file.Bytes:N0} B   ·   {file.Sha256[..16]}");
            if (last > 0)
            {
                Button(5,"上一页","script_page",enabled:_scriptPage>0,index:_scriptPage-1);
                Line(); Button(6,"下一页","script_page",enabled:_scriptPage<last,index:_scriptPage+1);
            }
            Button(7,"确认准备文件和引用","script_prepare",inputs,true);
            Line(); Button(8,"取消准备","script_cancel");
        }
        else if (service.Execution is { } run)
        {
            Note(ref label,"仅运行你信任的项目代码",Visual.Heading);
            Note(ref label,"本次允许 C# 在编辑器进程内以当前用户权限执行，包括构造函数和生命周期方法。",Visual.Warning);
            Note(ref label,BoundMessage($"配置入口    {_authoring.Profile.StartupScene.Value}",720));
            Note(ref label,"已保存输入    " + run.SourceHash);
            Note(ref label,"程序集    " + run.ImageHash);
            Note(ref label,BoundMessage("行为    " + string.Join("、",run.Types.Take(20)),690));
            Button(9,"信任并运行一次","script_execute",run,true);
            Line(); Button(10,"取消授权","script_cancel");
        }
        else ScriptChoices(ref label);
        AddStyled(GuiItemKind.Button,238,4,"返回工作区",new("dialog_close"),visual:Visual.Full);
        End();
    }
}
