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
#if NCMA_MOBILE_SCENE
    private VulkanSurfaceView? surface;
#endif
    private AlertDialog? dialog;
    private SoundPool? pool;
    private AudioManager? manager;
    private AudioFocusRequestClass? focus;
    private bool audible, resumed, focused;
    private readonly Dictionary<string,int> sounds=[];
    private readonly HashSet<int> loaded=[];

    protected override void OnCreate(Bundle? saved)
    {
        base.OnCreate(saved);
        MarkLaunch("activity");
        try
        {
            byte[] Read(string name)
            {
                using var stream=Assets!.Open(name);
                using var buffer=new MemoryStream();
                stream.CopyTo(buffer);
                if(buffer.Length>(name=="scene.ncpak" ? 64*1024*1024 : FlatContent.MaxBytes))
                    throw new InvalidDataException(name);
                return buffer.ToArray();
            }
            string storage=FilesDir!.AbsolutePath;
            if (PackageName!=GameLink.ApplicationId) throw new InvalidDataException("android_package");
#pragma warning disable CS0618, CA1422 // The player also runs on API 26 and 27.
            using var info=PackageManager!.GetPackageInfo(PackageName,PackageInfoFlags.Activities)!;
            long code=OperatingSystem.IsAndroidVersionAtLeast(28) ? info.LongVersionCode : info.VersionCode;
#pragma warning restore CS0618, CA1422
            if (code!=GameLink.Version) throw new InvalidDataException("android_version");
#if NCMA_MOBILE_SCENE
            var game=MobileGame.OpenScene(Read,GameLink.Identity,PackageName,GameLink.Version,storage,GameLink.Create,Play,
                SceneLink.Identity,ApplicationInfo!.NativeLibraryDir!,SceneLink.PoseIdentity,MarkLaunch);
#else
            var game=MobileGame.Open(Read,GameLink.Identity,PackageName,GameLink.Version,storage,GameLink.Create,Play);
#endif
            game.EditName+=Edit;
            MarkLaunch("game");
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
#if NCMA_MOBILE_SCENE
            var exchange=view.Stream;
            surface=new(this,window=>new VulkanSceneRenderer(window,exchange),reason=>
            {
                Log("Vulkan failed " + reason);
                view.SetForegroundState(false);
                SetContentView(new TextView(this){Text="无法显示 3D 场景。\n"+reason,TextSize=19});
            });
            surface.AvailabilityChanged+=view.OnSurfaceState;
            var layers=new FrameLayout(this);
            layers.AddView(surface);
            layers.AddView(view);
            SetContentView(layers);
#else
            SetContentView(view);
#endif
            Log("created " + GameLink.Identity + " " + Build.SupportedAbis?.FirstOrDefault());
            MarkLaunch("views");
        }
        catch(Exception e)
        {
            global::Android.Util.Log.Error("NcmaMobile",e.ToString());
            SetContentView(new TextView(this){Text="无法启动游戏，请检查安装包。\n"+e.Message,TextSize=19});
        }
    }
    internal static void Log(string message)=>global::Android.Util.Log.Info("NcmaMobile",message);
    internal static void MarkLaunch(string stage) =>
        Log($"launch={stage} elapsedMs={(SystemClock.ElapsedRealtime()-global::Android.OS.Process.StartElapsedRealtime)}");
    private void Play(string name,float volume)
    {
        if(resumed && focused && audible && pool!=null && sounds.TryGetValue(name,out var id) && loaded.Contains(id))
        {
            int stream=pool.Play(id,volume,volume,1,0,1f);
            if (name=="impact") Log($"cue=impact played={stream>0}");
        }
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
        dialog!.DismissEvent+=(_,_)=>
        {
            view?.SetForegroundState(resumed && focused);
            view?.Invalidate();
        };
        dialog.Show();
        edit.RequestFocus();
        dialog.Window?.SetSoftInputMode(SoftInput.StateAlwaysVisible);
    }
    protected override void OnResume()
    {
        base.OnResume();
        resumed=true;
#if NCMA_MOBILE_SCENE
        surface?.SetResumed(true);
#endif
        audible=focus!=null && manager?.RequestAudioFocus(focus)==AudioFocusRequest.Granted;
        focused=HasWindowFocus;
        view?.SetForegroundState(focused);
    }
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        focused=hasFocus;
        if (!focused) pool?.AutoPause();
        // An owned name dialog has already paused gameplay. It can still commit its input.
        if (dialog?.IsShowing!=true) view?.SetForegroundState(resumed && focused);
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
#if NCMA_MOBILE_SCENE
        surface?.SetResumed(false);
#endif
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
#if NCMA_MOBILE_SCENE
        surface?.Close();
        surface=null;
#endif
        view?.Close();
        pool?.Release();
        pool?.Dispose();
        focus?.Dispose();
        view=null;
        base.OnDestroy();
        Log("destroyed");
    }
}
