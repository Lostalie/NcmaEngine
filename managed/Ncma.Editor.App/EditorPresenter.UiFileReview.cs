using Ncma.Assets.Authoring;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Platform;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private bool ReviewingUiFile => _uiMode && _ui?.Review is not null;

    private void SaveOrValidateUi()
    {
        var ui=_ui!;
        if (ui.DocumentId==Guid.Empty) { Feedback("请先新建或打开 UI 文件",true); return; }
        if (ui.HasDraft)
        {
            _uiPreview?.Prepare(ui,UiPreviewViewport);
            ui.Confirm();
            Feedback("已提交 UI 草稿");
        }
        else { ui.ValidateFile(); Feedback("UI 文件校验通过"); }
    }

    private void RequestUiFile(bool create, bool choose)
    {
        var ui=_ui!;
        var stamp=workspace.Stamp;
        string path=_uiPath;
        if (choose)
        {
            string? selected=filePicker?.Invoke(create?LocalFileKind.SaveUi:LocalFileKind.OpenUi);
            if (selected is null) return;
            path=UiAuthoringSource.ValidatePath(Path.GetRelativePath(projectRoot!,selected).Replace('\\','/'));
        }
        CancelUi();
        ui.ReviewFile(stamp,path,create);
        _uiPath=path;
        _uiConfirm="";
        _uiWrite=false;
        _uiShelf=true;
        _uiFocusCanvas=false;
        ClosePopovers();
        _generation=checked(_generation+1);
    }

    private void CancelUiFileReview()
    {
        if (_uiMode && _ui?.Review is { } review) _ui.CancelFileReview(review.Review);
        _uiConfirm="";
        _uiWrite=false;
    }

    private void BuildUiFileReview(UiFileReview review, ref ulong label)
    {
        var ui=_ui!;
        BeginDialog(233,review.Create?"新建 UI 文件":"打开 UI 文件",608,404);
        Note(ref label,review.Path,Visual.Default);
        Note(ref label,"SHA256  "+review.Hash);
        foreach (var dependency in ui.ReviewDependencies.Take(64))
            Note(ref label,$"依赖 {dependency.Kind}  {dependency.Id}");
        Note(ref label,"文档 UUID",Visual.Heading);
        Note(ref label,review.Document.ToString("D"),Visual.Identifier);
        Note(ref label,"核对文件后，选中上方 UUID，按 Ctrl+C 复制，再粘贴到确认框。");
        Add(GuiItemKind.Text,31,14,"确认 UUID",new("ui_confirm_text",Operation:new UiIntent(ui.Stamp)),_uiConfirm);
        bool matches=Guid.TryParse(_uiConfirm,out var confirmed) && confirmed==review.Document;
        if (_uiConfirm.Length!=0 && !matches) Note(ref label,"UUID 与当前文档不匹配。",Visual.Warning);
        Add(GuiItemKind.Checkbox,31,13,"批准写入此文件",new("ui_write",Operation:new UiIntent(ui.Stamp)),
            number:_uiWrite?1:0,max:1,enabled:!_page!.State.Frozen);
        Note(ref label,review.Create?"新建需要批准写入。不会覆盖同名文件。":"不勾选时以只读方式打开。仅在需要编辑此文件时批准写入。");
        bool valid=review.Edit==workspace.Stamp && (!review.Create || _uiWrite) && (!_uiWrite || !_page.State.Frozen);
        if (review.Edit!=workspace.Stamp) Note(ref label,"文档状态已变化，请取消后重新审阅。",Visual.Warning);
        AddStyled(GuiItemKind.Button,31,15,review.Create?"确认新建":_uiWrite?"确认打开并允许编辑":"以只读方式打开",
            new("ui_confirm",Operation:new UiIntent(ui.Stamp,review)),enabled:matches&&valid,visual:Visual.Primary);
        AddStyled(GuiItemKind.Button,238,4,"取消，返回 UI 创作",new("dialog_close"),visual:Visual.Full);
        End();
    }
}
