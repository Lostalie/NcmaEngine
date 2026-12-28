using System.Numerics;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.App;
using Ncma.Scene;
using Ncma.Scene.Rendering;
using TransformData = Ncma.Runtime.TransformData;

internal static unsafe partial class Program
{
    // An upright opaque quad passes through y=0 at the center of the image.
    // Guides must pass in front of its lower half, and behind its upper half.
    private static int SceneGridSurfaceTests(string plugins,string output)
    {
        plugins=Path.GetFullPath(plugins);
        output=Path.Combine(Path.GetFullPath(output),Guid.NewGuid().ToString("N"));
        var repo=new DirectoryInfo(plugins);
        while(!File.Exists(Path.Combine(repo.FullName,"Build.bat")))repo=repo.Parent??throw new Exception("Repo missing");
        foreach(var projection in new[]{CameraProjection.Perspective,CameraProjection.Orthographic})
        {
            var fixture=new SceneGpuFixture(output);
            var (doc,camera,_,_)=fixture.Scene();
            doc.SetComponent(camera,TransformData.Identity with {
                Position=new(0,2.4f,4), Rotation=Quaternion.CreateFromAxisAngle(Vector3.UnitX,-MathF.Atan2(2.4f,8)) });
            var data=CameraData.Default with {Projection=projection,OrthographicHeight=8};
            bool inset=projection==CameraProjection.Orthographic;
            if(inset) data=data with {ViewportX=.125f,ViewportY=.2f,ViewportWidth=.625f,ViewportHeight=.7f};
            doc.SetComponent(camera,data);
            SceneDocumentFiles.Save(doc,Path.Combine(fixture.Root,"start.ncmascene"));
            foreach(string suffix in new[]{".dll",".deps.json"})
                File.Copy(Path.Combine(repo.FullName,"out/managed/Ncma.Gameplay.Sample"+suffix),Path.Combine(fixture.Root,"gameplay"+suffix));
            string project=Path.Combine(fixture.Root,"project.ncmaproject");
            File.WriteAllBytes(project,JsonSerializer.SerializeToUtf8Bytes(new ProjectConfiguration(1,fixture.Project,
                "Grid depth","start.ncmascene","gameplay.dll","Direct3D11",[],SceneCamera:camera),
                new JsonSerializerOptions {PropertyNamingPolicy=JsonNamingPolicy.CamelCase}));
            using var editor=new CandidatePresentation(plugins,ProjectContext.Load(project),true,false,false);
            editor.Start();
            ulong frame=0;
            uint width=0,height=0;
            byte[] Draw(bool capture=false)
            {
                Check(editor.PumpPlatform(),"Window closed during grid test.");
                byte[] pixels=[];
                if(capture)editor.CaptureNextCompositeViewportForVerification((p,w,h)=>{pixels=p;width=w;height=h;});
                var f=new FrameContext(++frame,0);
                editor.ApplyEditorIntents(f);editor.PumpAgent(f);editor.BeginPresentation(f);
                editor.SubmitInput(f);editor.AdvancePlay(f);editor.Present(f);
                return pixels;
            }
            Draw();Draw();
            var view=editor.VerificationPresenter;
            Check(view.SceneCamera==camera && view.ShowSceneGrid,"Expected the project's scene camera and grid.");
            var on=Draw(true);
            Check(view.Shortcut(71,false,false,false,true) && !view.ShowSceneGrid,"Cannot hide grid.");
            var off=Draw(true);
            Check(width>100 && height>100 && on.Length==off.Length,"Missing scene image.");
            ExportBmp(Path.Combine(output,projection+"-on.bmp"),on,width,height);
            ExportBmp(Path.Combine(output,projection+"-off.bmp"),off,width,height);
            int above=0,below=0,outside=0;
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
            {
                int i=checked(4*(y*(int)width+x));
                if(on.AsSpan(i,3).SequenceEqual(off.AsSpan(i,3)))continue;
                float u=((x+.5f)/width-data.ViewportX)/data.ViewportWidth;
                float v=((y+.5f)/height-data.ViewportY)/data.ViewportHeight;
                if(u<-.01 || u>1.01 || v<-.01 || v>1.01)outside++;
                if(u<.4 || u>.6)continue;
                if(v>.3 && v<.45)above++;
                if(v>.55 && v<.7)below++;
            }
            Console.WriteLine($"{projection}: changed pixels above={above}, below={below}, outside={outside}");
            Check(above==0 && below>50 && outside==0,"Grid does not respect scene depth or camera bounds.");
            Check(editor.VerificationStats.ValidationErrors==0 && editor.VerificationStats.ValidationWarnings==0,"Grid DX11 validation.");
        }
        Console.WriteLine("PASS scene grid depth and inset camera: "+output);
        return 0;
    }
}
