using Android.App;
using Android.Content.PM;
using Android.Graphics;
using Android.Media;
using Android.OS;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using Ncma.Mobile;
using Path = System.IO.Path;

namespace Ncma.AndroidHost;

[Activity(Name="org.ncma.player.MainActivity", MainLauncher=true, Exported=true,
    ScreenOrientation=ScreenOrientation.SensorLandscape,
    ConfigurationChanges=ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden)]
public sealed class MainActivity : Activity, AudioManager.IOnAudioFocusChangeListener
{
    private GameView? view;
    private AlertDialog? dialog;
    private SoundPool? pool;
    private AudioManager? manager;
    private AudioFocusRequestClass? focus;
    private bool audible, resumed;
    private readonly Dictionary<string,int> sounds=[];
    private readonly HashSet<int> loaded=[];

    protected override void OnCreate(Bundle? saved)
    {
        base.OnCreate(saved);
        try
        {
            byte[] Read(string name)
            {
                using var stream=Assets!.Open(name);
                using var buffer=new MemoryStream();
                stream.CopyTo(buffer);
                if(buffer.Length>FlatContent.MaxBytes) throw new InvalidDataException(name);
                return buffer.ToArray();
            }
            string storage=FilesDir!.AbsolutePath;
            if (PackageName!=GameLink.ApplicationId) throw new InvalidDataException("android_package");
#pragma warning disable CS0618, CA1422 // The player also runs on API 26 and 27.
            using var info=PackageManager!.GetPackageInfo(PackageName,PackageInfoFlags.Activities)!;
            long code=OperatingSystem.IsAndroidVersionAtLeast(28) ? info.LongVersionCode : info.VersionCode;
#pragma warning restore CS0618, CA1422
            if (code!=GameLink.Version) throw new InvalidDataException("android_version");
            var game=MobileGame.Open(Read,GameLink.Identity,PackageName,GameLink.Version,storage,GameLink.Create,Play);
            game.EditName+=Edit;
            manager=GetSystemService(AudioService) as AudioManager;
            using var attributesBuilder=new AudioAttributes.Builder();
            attributesBuilder.SetUsage(AudioUsageKind.Game);
            attributesBuilder.SetContentType(AudioContentType.Sonification);
            using var attributes=attributesBuilder.Build()!;
            using var request=new AudioFocusRequestClass.Builder(AudioFocus.Gain);
            request.SetAudioAttributes(attributes);
            request.SetOnAudioFocusChangeListener(this);
            focus=request.Build();
            using var builder=new SoundPool.Builder();
            builder.SetAudioAttributes(attributes);
            builder.SetMaxStreams(6);
            pool=builder.Build()!;
            pool.LoadComplete+=(_,e)=>{ if (e.Status==0) loaded.Add(e.SampleId); };
            foreach(var file in Assets!.List("")!.Where(f=>f.EndsWith(".wav",StringComparison.Ordinal)))
            {
                string key=Path.GetFileNameWithoutExtension(file);
                string cache=Path.Combine(CacheDir!.AbsolutePath,"cue-"+key+".wav");
                File.WriteAllBytes(cache,Read(file));
                sounds.Add(key,pool.Load(cache,1));
            }
            view=new GameView(this,game);
            SetContentView(view);
            Log("created " + GameLink.Identity + " " + Build.SupportedAbis?.FirstOrDefault());
        }
        catch(Exception e)
        {
            global::Android.Util.Log.Error("NcmaMobile",e.ToString());
            SetContentView(new TextView(this){Text="无法启动游戏，请检查安装包。\n"+e.Message,TextSize=19});
        }
    }
    internal static void Log(string message)=>global::Android.Util.Log.Info("NcmaMobile",message);
    private void Play(string name,float volume)
    {
        if(resumed && audible && pool!=null && sounds.TryGetValue(name,out var id) && loaded.Contains(id))
            pool.Play(id,volume,volume,1,0,1f);
    }
    private void Edit(string name)
    {
        if(dialog?.IsShowing==true) return;
        var edit=new EditText(this){ Text=name,InputType=InputTypes.ClassText };
        edit.SetSingleLine(true);
        edit.ImeOptions=ImeAction.Done | (ImeAction)(ImeFlags.NoExtractUi | ImeFlags.NoFullscreen);
        // An IME action may finish a composition. Only the dialog's confirm button commits.
        edit.SetSelectAllOnFocus(true);
        edit.SelectAll();
        using var builder=new AlertDialog.Builder(this);
        builder.SetTitle("显示名");
        builder.SetView(edit);
        builder.SetNegativeButton("取消",(_,_)=>{});
        builder.SetPositiveButton("确定",(_,_)=>{ if (resumed) view?.Game.SetName(edit.Text ?? ""); });
        dialog=builder.Create();
        dialog!.DismissEvent+=(_,_)=>view?.Invalidate();
        dialog.Show();
        edit.RequestFocus();
        dialog.Window?.SetSoftInputMode(SoftInput.StateAlwaysVisible);
    }
    protected override void OnResume()
    {
        base.OnResume();
        resumed=true;
        audible=focus!=null && manager?.RequestAudioFocus(focus)==AudioFocusRequest.Granted;
        view?.SetForegroundState(true);
    }
    public void OnAudioFocusChange(AudioFocus change)
    {
        audible=resumed && change==AudioFocus.Gain;
        if (!audible) pool?.AutoPause();
    }
    protected override void OnPause()
    {
        resumed=false;
        view?.SetForegroundState(false);
        audible=false;
        if(focus!=null) manager?.AbandonAudioFocusRequest(focus);
        pool?.AutoPause();
        dialog?.Dismiss();
        base.OnPause();
    }
    public override bool OnKeyDown(Keycode keyCode,KeyEvent? e)
    {
        if(keyCode!=Keycode.Back || view==null) return base.OnKeyDown(keyCode,e);
        if(e?.RepeatCount==0)
        {
            if(view.Game.Page=="menu.title") Finish();
            else view.Game.Back();
            view.Invalidate();
        }
        return true;
    }
    protected override void OnDestroy()
    {
        dialog?.Dismiss();
        view?.Close();
        pool?.Release();
        pool?.Dispose();
        focus?.Dispose();
        view=null;
        base.OnDestroy();
        Log("destroyed");
    }
}
