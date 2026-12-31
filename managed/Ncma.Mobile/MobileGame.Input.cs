namespace Ncma.Mobile;

public readonly record struct MobileViewport(float X,float Y,float Scale)
{
    public static MobileViewport Fit(int width,int height,int logicalWidth,int logicalHeight,
        int left=0,int top=0,int right=0,int bottom=0)
    {
        if (width<=0 || height<=0 || logicalWidth<=0 || logicalHeight<=0 ||
            left<0 || top<0 || right<0 || bottom<0) throw new ArgumentOutOfRangeException();
        if (width-left<=right || height-top<=bottom) return default;
        int availableWidth=width-left-right,availableHeight=height-top-bottom;
        float scale=Math.Min(availableWidth/(float)logicalWidth,availableHeight/(float)logicalHeight);
        return new(left+(availableWidth-logicalWidth*scale)/2,top+(availableHeight-logicalHeight*scale)/2,scale);
    }
    public (float X,float Y) ToLogical(float x,float y) => Scale>0
        ? ((x-X)/Scale,(y-Y)/Scale) : throw new InvalidOperationException("android_surface_unavailable");
}

public sealed partial class MobileGame
{
    private readonly Dictionary<string,float> dragValues = new(StringComparer.Ordinal);
    internal bool Visible(MobileItem e)
    {
        if (e.Page!=Page && e.Page!="Status") return false;
        // Touch-only configuration has no desktop key-capture screen.
        return e.Name!="Bindings" && e.Action!="flow.reset" && !e.Action.StartsWith("flow.key.",StringComparison.Ordinal);
    }

    internal string Label(MobileItem e) => e.Name switch
    {
        "menu.profile" => prefs.Name,
        "menu.notice" => Notice,
        "menu.shortcuts" => content.Title + "   /   v" + content.Version,
        "menu.state" => active.Failed ? "信号中断" : "已暂停",
        "menu.question" => confirm=="flow.recover" ? "恢复备份？当前进度会另行保留。" : "开始新游戏？原进度会保留为备份。",
        "menu.master" => $"总音量   {Volume("flow.master"):P0}",
        "menu.interface" => $"界面   {Volume("flow.interface"):P0}",
        "menu.effects" => $"音效   {Volume("flow.effects"):P0}",
        _ when e.Action=="flow.name" => prefs.Name,
        _ when e.Action=="flow.mute" => prefs.Muted ? "恢复声音" : "静音",
        _ => active.HudValues.GetValueOrDefault(e.Name,e.Text)
    };
    internal bool Available(MobileItem e) => e.Action switch
    {
        "flow.resume" => !active.Failed,
        "flow.continue" => saved is { Completed:false },
        "flow.recover" => !newerProgress && storage.HasBackup,
        _ when e.Action.StartsWith("flow.new.",StringComparison.Ordinal) => !newerProgress,
        _ => true
    };
    internal float Value(MobileItem e) => Volume(e.Action);
    private float Volume(string action) => dragValues.TryGetValue(action,out var preview) ? preview : action switch
    {
        "flow.master"=>prefs.Master, "flow.interface"=>prefs.Interface, "flow.effects"=>prefs.Effects, _=>0
    };
    internal bool Pressed(MobileItem e) => touches.ContainsValue(e);
    public string? Hud(string name) => active.HudValues.GetValueOrDefault(name);
    private static bool Contains(MobileItem item,float x,float y) =>
        x>=item.X && x<item.X+item.Width && y>=item.Y-(item.Kind=="Slider" ? 9 : 0)
        && y<item.Y+item.Height+(item.Kind=="Slider" ? 9 : 0);

    public void Down(int id,float x,float y)
    {
        if (hidden || detached || id<0 || touches.Count>=10 || touches.ContainsKey(id)) return;
        for (int i=content.Items.Length-1;i>=0;i--)
        {
            var e=content.Items[i];
            if (e.Action.Length==0 || !Visible(e) || !Contains(e,x,y) || !Available(e)) continue;
            if (!touches.ContainsValue(e))
            {
                touches.Add(id,e);
                if (e.Kind=="Slider") Move(id,x,y);
                Revision++;
            }
            return;
        }
        if (Playing) ControlDown(id,x,y);
    }
    partial void ControlDown(int id,float x,float y);
    partial void ControlMove(int id,float x,float y);
    partial void ControlEnd(int id,bool cancel);
    partial void ResetControls();
    // A slider preview is never persisted until its own pointer is released.
    public void Move(int id,float x,float y)
    {
        if (!touches.TryGetValue(id,out var item)) { ControlMove(id,x,y); return; }
        if (item.Kind=="Slider")
        {
            if (Math.Abs(y-(item.Y+item.Height/2))>36) { Cancel(id); return; }
            dragValues[item.Action]=Math.Clamp((x-item.X)/item.Width,0,1);
            Revision++;
        }
        else if (!Contains(item,x,y)) Cancel(id);
    }
    public void Cancel(int id)
    {
        if(!touches.Remove(id,out var item)) { ControlEnd(id,true); return; }
        dragValues.Remove(item.Action);
        Revision++;
    }
    public void CancelAll() { touches.Clear(); dragValues.Clear(); pending=null; ResetControls(); Revision++; }
    public void Up(int id,float x,float y)
    {
        Move(id,x,y);
        if(!touches.Remove(id,out var e)) { ControlEnd(id,false); return; }
        if (hidden || detached) return;
        dragValues.Remove(e.Action);
        Revision++;
        if(!Visible(e) || !Available(e)) return;
        if(e.Action.StartsWith("flow.",StringComparison.Ordinal))
        {
            Command(e.Action,Math.Clamp((x-e.X)/e.Width,0,1));
            Play("tap",true);
        }
        else if(Playing && pending==null) pending=e;
    }
    public void Back()
    {
        if(hidden || detached) return;
        if(Page=="menu.play") Command("flow.pause");
        else if(Page=="menu.pause" && !active.Failed) Command("flow.resume");
        else if(Page=="menu.options" || Page=="menu.confirm") Command("flow.back");
    }

    private void ChangeSettings(Preferences next)
    {
        if (settingsBlocked) { Notice="请先恢复原设置文件"; return; }
        try { storage.Save(next); prefs=next; Notice="设置已保存"; }
        catch (Exception e) when(StorageFailure(e)) { Notice="设置写入失败，已保留原设置"; }
        Revision++;
    }
    public void SetName(string text)
    {
        if (Page!="menu.options" || hidden || detached || disposed) return;
        text=text.Trim();
        if (text.Length is 0 or >32 || text.Any(char.IsControl)) { Notice="请输入 1 到 32 个字符"; Revision++; return; }
        ChangeSettings(prefs with { Name=text });
    }

    private void Command(string action,float value=0)
    {
        Revision++;
        try
        {
            switch (action)
            {
                case "flow.options":
                    fromOptions=Page;
                    SetPage("menu.options");
                    break;
                case "flow.back":
                    SetPage(Page=="menu.confirm" ? "menu.title" : fromOptions);
                    break;
                case "flow.pause": SetPage("menu.pause"); break;
                case "flow.resume": if(!active.Failed) SetPage("menu.play"); break;
                case "flow.retry": Retry(); Notice=SavedCheckpoint==null ? "已重新开始" : "已回到检查点"; break;
                case "flow.title": Switch(null,false); break;
                case "flow.name": EditName?.Invoke(prefs.Name); break;
                case "flow.master": ChangeSettings(prefs with { Master=value }); break;
                case "flow.interface": ChangeSettings(prefs with { Interface=value }); break;
                case "flow.effects": ChangeSettings(prefs with { Effects=value }); break;
                case "flow.mute": ChangeSettings(prefs with { Muted=!prefs.Muted }); break;
                case "flow.continue": Continue(false); break;
                case "flow.accept" when confirm!=null: Confirm(confirm); break;
                case "flow.recover":
                case var _ when action.StartsWith("flow.new.",StringComparison.Ordinal):
                    if (action=="flow.recover" || storage.HasSave)
                    {
                        SetPage("menu.confirm");
                        confirm=action;
                    }
                    else Confirm(action);
                    break;
            }
        }
        catch(Exception e) when (StorageFailure(e) || e is InvalidOperationException or ArgumentException)
        {
            if (Page=="menu.confirm") SetPage("menu.title");
            Notice="无法载入，原进度已保留";
        }
    }
    private void Continue(bool backup)
    {
        var row=storage.Load(backup);
        if (row.Data.Completed) { SetPage("menu.title"); Notice="此进度已通关"; return; }
        Switch(row.Data,row.Changed,row.Changed);
        saved=row.Data;
        unreadable=false;
        Notice=backup ? "备份已恢复" : row.Changed ? "旧进度已迁移" : "已读取进度";
    }

    private void Confirm(string action)
    {
        if (newerProgress) { Notice="请使用新版游戏读取此进度，已保留原件"; return; }
        if(action=="flow.recover") { Continue(true); return; }
        Switch(new(action[9..],null,[]),true,unreadable);
        Notice="新游戏已保存";
    }
}
