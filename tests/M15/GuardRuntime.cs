using System.IO.Compression;
using System.Text.Json;
using Ncma.Assets.Runtime;
using Ncma.Editor.Services;
using Ncma.Mobile;

// Windows cross-check of the exact Android data. No GPU, Java or Android timing claims.
if (args.Length!=4) throw new ArgumentException("Expected examples, local SDK, Guard A and Guard B build directories.");
var work=Directory.CreateDirectory(Path.Combine("out","m15-tests",Guid.NewGuid().ToString("N"))).FullName;
var sdk=Path.GetFullPath(args[1]);
using var inventory=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(sdk,"ncma-game-sdk.json")));
string Library(string name)
{
    string expected=inventory.RootElement.EnumerateArray().Single(e=>e.GetProperty("Path").GetString()=="plugins/"+name)
        .GetProperty("Sha256").GetString()!;
    if (FlatContent.Hash(File.ReadAllBytes(Path.Combine(sdk,"plugins",name)))!=expected)
        throw new InvalidDataException("Changed native kernel "+name);
    return expected;
}
_ = Library("NcmaPhysics.dll");
string pose=Library("NcmaAnimationKernel.dll");
int total=0;
void Check(bool ok,string label)
{
    if (!ok) throw new InvalidOperationException(label);
    total++;
    Console.WriteLine($"PASS {label}");
}
void Reject(Action action,string label)
{
    try { action(); }
    catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException or InvalidDataException)
    {
        Check(true,label);
        return;
    }
    throw new InvalidOperationException("Not rejected: "+label);
}

var workspace=new GameExportWorkspace(Path.GetFullPath(Path.Combine(args[0],"Guard","Relay.ncmaproject")));
var flat=new GameExportWorkspace(Path.GetFullPath(Path.Combine(args[0],"Console","Relay.ncmaproject")));
var spec=AndroidTarget.Read("tests/M15/Guard-A.ncexport");
string path=Path.Combine(work,"review");
Reject(()=>workspace.ReviewAndroid(spec with { Renderer="AndroidCanvas" },path),"3D under Canvas");
Reject(()=>flat.ReviewAndroid(spec,path),"2D under Vulkan");
Reject(()=>workspace.ReviewAndroid(spec with { Renderer="Vulkan" },path),"desktop renderer");
var review=workspace.ReviewAndroid(spec,path);
Reject(()=>workspace.StageAndroid(review,review.Hash),"no model import during stage-only export");
Check(!Directory.Exists(path) && review.Recipe==FlatContent.SceneFormat && review.Scenes==2,"read-only Guard review");
Check(review.SceneSources.Count(s=>s.File.EndsWith(".fbx",StringComparison.Ordinal))==3 &&
    review.SceneSources.Count(s=>s.File.EndsWith(".ncmaterial",StringComparison.Ordinal))==11 &&
    review.SceneSources.All(s=>{
        byte[] source=File.ReadAllBytes(Path.Combine(args[0],"Guard",s.File));
        return s.Bytes==source.Length && s.Sha256==FlatContent.Hash(source);
    }),"all selected model and material inputs match review");

var cues=new List<string>();
MobileGame Open(string folder,int version)
{
    using var receipt=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(folder,"build.json")));
    var root=receipt.RootElement;
    string app=spec.ApplicationId;
    var file=Path.Combine(folder,app+".apk");
    Check(FlatContent.Hash(File.ReadAllBytes(file))==root.GetProperty("apk").GetString(),"local APK identity "+version);
    using var zip=ZipFile.OpenRead(file);
    byte[] Asset(string name)
    {
        using var stream=zip.GetEntry("assets/"+name)!.Open();
        using var copy=new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
    string identity=root.GetProperty("content").GetString()!;
    string package=root.GetProperty("package").GetString()!;
    byte[] bytes=Asset("scene.ncpak");
    var project=root.GetProperty("project").GetGuid();
    Check(project==review.Project && RuntimeAssetPackage.Inspect(bytes,project).Assets.Length>10,"typed NCP1 assets");
    Reject(()=>RuntimeAssetPackage.PrepareMemory(bytes,Guid.NewGuid(),package).Dispose(),"foreign project");
    bytes[^1]^=1;
    Reject(()=>RuntimeAssetPackage.PrepareMemory(bytes,project,package).Dispose(),"changed package");
    Reject(()=>RuntimeAssetPackage.PrepareMemory(bytes,project,FlatContent.Hash(bytes)).Dispose(),"changed asset digest");
    return MobileGame.OpenScene(Asset,identity,app,version,work,
        type=>type=="Relay.Session" ? new Relay.Session() : throw new InvalidDataException(type),
        (name,volume)=>cues.Add(name),package,Path.Combine(sdk,"plugins"),pose);
}
static void Tap(MobileGame game,float x,float y)
{
    game.Down(11,x,y);
    game.Up(11,x,y);
}
static void Step(MobileGame game,int count)
{
    for (int i=0;i<count;i++) game.Frame(1d/60);
}
var stream=new SceneStream();
var frame=new SceneFrame();
using (var a=Open(args[2],1))
{
    a.PublishScene(stream,1920,1032);
    Check(stream.Read(frame) && frame.PlayGeneration==null && frame.BoneCount==0 &&
        frame.DrawCount>0 && !stream.Read(frame),"one static title packet outside gameplay timing");
    Tap(a,209,255);
    Step(a,3);
    a.PublishScene(stream,1920,1032);
    Check(a.Level=="yard" && a.Health==100 && stream.Read(frame) && frame.BoneCount==16 &&
        frame.Meshes.Count(m=>m.Bindings>0)==1 && frame.PlayGeneration.HasValue,"Jolt character and rig");
    var generation=frame.PlayGeneration;
    var previousView=frame.View.Camera;
    var before=frame.Bones.AsSpan(0,frame.BoneCount).ToArray();
    a.Down(1,129,309);
    a.Move(1,129,195);
    a.Down(2,525,188);
    Check(a.SteeringAndLooking,"move and camera have independent touch owners");
    a.Move(2,540,188);
    Step(a,24);
    a.PublishScene(stream,1920,1032);
    Check(stream.Read(frame) && frame.View.Camera!=previousView &&
        !frame.Bones.AsSpan(0,frame.BoneCount).SequenceEqual(before),"follow camera and animated palette change while moving");
    a.Down(3,836,304);
    a.Visibility(false);
    var stopped=a.Tick;
    Step(a,120);
    Check(a.Tick==stopped && !a.Attacking && !a.SteeringAndLooking && a.Stick==default,"multi-touch interruption clears all owners");
    a.Visibility(true);
    a.Surface(false);
    Step(a,30);
    Check(a.Tick==stopped,"lost surface pauses simulation");
    a.Surface(true);
    Step(a,5);
    Check(a.Hits==0 && a.Tick==stopped+5,"resume without catch-up or stale input");
    a.PublishScene(stream,1920,1032);
    Check(stream.Read(frame) && frame.PlayGeneration.HasValue && frame.PlayGeneration!=generation,
        "new timing epoch after background and surface loss");
    a.Down(4,129,309);
    a.Move(4,129,175);
    for (int i=0;i<100 && a.SavedCheckpoint==null;i++) Step(a,1);
    a.Up(4,129,175);
    Check(a.SavedCheckpoint=="amber","checkpoint from actual movement");
}
using (var b=Open(args[3],2))
{
    Tap(b,209,307);
    Step(b,5);
    b.PublishScene(stream,2400,1032);
    Check(b.Level=="yard" && b.SavedCheckpoint=="amber" && b.Health==100 && stream.Read(frame) &&
        frame.Bones[0].Model!=default && frame.Draws.Any(d=>frame.Meshes[d.Mesh].Bindings>0 &&
            Math.Abs(d.Model.M43)<.01f && d.Base.Z>.95f),"reordered levels, new material and checkpoint spawn");
    b.Down(2,129,309);
    b.Move(2,355,309);
    Step(b,90);
    Check(b.Page=="menu.pause" && b.Health==0 && b.Hits==0,"hazard followed by death");
    for (int retry=0;retry<6;retry++)
    {
        if (retry>0) b.Back();
        Tap(b,479,229);
        Step(b,3);
        Check(b.Page=="menu.play" && b.Health==100 && b.SavedCheckpoint=="amber" && b.Tick==3,"retry "+retry);
    }
    b.Down(5,836,304);
    b.Cancel(5);
    Step(b,20);
    Check(b.Hits==0,"cancelled attack");
    Tap(b,836,304);
    Step(b,65);
    Check(b.Hits==1 && cues.Count(c=>c=="impact")==1 && b.Hud("hits")!.EndsWith("1",StringComparison.Ordinal),"one committed hit, HUD and cue");
    Tap(b,799,434);
    Step(b,2);
    Check(b.Completed && b.Page=="menu.title","completion returns to title");
}
using (var reopened=Open(args[3],2))
    Check(reopened.Completed && reopened.SavedCheckpoint==null,"completion survives restart");
Console.WriteLine($"M15 Guard PASS {total}  {work}");
