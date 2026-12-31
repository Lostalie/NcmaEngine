using System.Diagnostics;
using System.Text.Json;

namespace Ncma.Editor.Services;

public sealed record MiniGamePackage(string Path, string[] Platforms, long Bytes);

public sealed class MiniGameBuildTools
{
    private readonly string repo, shell, shellHash;
    private readonly Dictionary<string,string> scripts = [];
    internal string Scratch => Path.Combine(repo,"out","mg1");

    public static MiniGameBuildTools Discover()
    {
        for (var dir=new DirectoryInfo(AppContext.BaseDirectory);dir!=null;dir=dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName,"platforms","MiniGame","Player","Ncma.MiniGame.Player.csproj")))
                return new(dir.FullName);
        throw new InvalidOperationException("请从引擎源码工作区运行编辑器，也可单独导出构建输入。");
    }

    private MiniGameBuildTools(string root)
    {
        repo=root;
        using var pins=new WorkflowPhysicalPins();
        var config=Path.Combine(Scratch,"toolchain.json");
        if (!File.Exists(config))
            throw new InvalidOperationException("请先在 PowerShell 7 中执行 scripts/Configure-MG1.ps1。");
        scripts.Add(config,pins.Observe(config,16384).Sha256);
        using var settings=JsonDocument.Parse(File.ReadAllBytes(config));
        shell=WorkflowPhysicalPins.Absolute(settings.RootElement.GetProperty("PowerShell").GetString() ?? "");
        if (!Path.GetFileName(shell).Equals("pwsh.exe",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("minigame_powershell_path");
        shellHash=settings.RootElement.GetProperty("Sha256").GetString() ?? "";
        PinShell(pins);
        foreach (var name in new[]{"Build-MG1.ps1","Verify-MG1.mjs","Build-MG0.mjs"})
        {
            var path=Path.Combine(repo,"scripts",name);
            try { scripts.Add(path,pins.Observe(path,131072).Sha256); }
            catch (IOException e) { throw new IOException(name+" · "+e.Message,e); }
        }
    }

    private void PinShell(WorkflowPhysicalPins pins)
    {
        try { pins.PinRunner(shell,shellHash); }
        catch (IOException e) { throw new IOException("请核对 PowerShell 并重新运行 Configure-MG1.ps1。"+e.Message,e); }
    }

    internal async Task<MiniGamePackage> Run(MiniGameReview review,string stage,string parentId,
        string[] assets,CancellationToken stop)
    {
        using var guard=new WorkflowPhysicalPins();
        PinShell(guard);
        foreach (var (script,digest) in scripts) guard.File(script,digest);
        string parent=Path.GetDirectoryName(review.Destination)!;
        guard.Directory(parent);
        if (guard.ObservedIdentity(parent)!=parentId) throw new IOException("minigame_parent_changed");
        var name="local-"+Guid.NewGuid().ToString("N");
        var start=new ProcessStartInfo(shell) {
            WorkingDirectory=repo,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardOutput=true,RedirectStandardError=true
        };
        foreach (var arg in new[]{"-NoLogo","-NoProfile","-NonInteractive","-File",Path.Combine(repo,"scripts","Build-MG1.ps1"),
            "-Offline","-Stage",stage,"-ApprovedHash",review.Hash,"-BuildName",name}) start.ArgumentList.Add(arg);
        // The editor creates test projects only. Never inherit a developer's production ID.
        start.Environment.Remove("NCMA_WECHAT_APPID");
        start.Environment.Remove("NCMA_DOUYIN_APPID");
        start.Environment["MSBUILDDISABLENODEREUSE"]="1";
        stop.ThrowIfCancellationRequested();
        using var child=Process.Start(start) ?? throw new IOException("minigame_process");
        var output=child.StandardOutput.ReadToEndAsync();
        var errors=child.StandardError.ReadToEndAsync();
        using var cancel=stop.Register(()=>{
            try { if (!child.HasExited) child.Kill(entireProcessTree:true); }
            catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        });
        await child.WaitForExitAsync().ConfigureAwait(false);
        string stdout=await output.ConfigureAwait(false),stderr=await errors.ConfigureAwait(false);
        stop.ThrowIfCancellationRequested();
        if (child.ExitCode!=0)
            throw new IOException("小游戏离线构建失败。请核对 Node、.NET 和本机依赖缓存。"+stderr.Trim()+" "+stdout[Math.Max(0,stdout.Length-600)..]);
        return Publish(review,Path.Combine(Scratch,name),parent,assets,stop);
    }

    // Copy only the expected package files. Scratch sources, SDK outputs and private IDE data stay out.
    private static MiniGamePackage Publish(MiniGameReview review,string build,string parent,string[] assets,CancellationToken stop)
    {
        using var pins=new WorkflowPhysicalPins(2048);
        string receipt=Path.Combine(build,"build.json");
        pins.Observe(receipt,1024*1024);
        using var doc=JsonDocument.Parse(File.ReadAllBytes(receipt));
        var root=doc.RootElement;
        var game=root.GetProperty("game");
        var targets=root.GetProperty("targets");
        string[] platforms=review.Target.Platform=="all" ? ["wechat","douyin","kuaishou"] : [review.Target.Platform];
        if (root.GetProperty("entry").GetString()!="Ncma.MiniGame.Player" ||
            game.GetProperty("plan").GetString()!=review.Hash || game.GetProperty("content").GetString()!=review.ContentHash ||
            game.GetProperty("project").GetGuid()!=review.Project || game.GetProperty("slot").GetString()!=review.Slot ||
            game.GetProperty("version").GetInt32()!=review.Target.Version ||
            targets.EnumerateObject().Count()!=platforms.Length) throw new InvalidDataException("minigame_receipt_mismatch");
        long bytes=0;
        var files=new List<string>{"build.json"};
        foreach (string platform in platforms)
        {
            var target=targets.GetProperty(platform);
            var table=target.GetProperty("files");
            string[] required=["game.js","host.js","game.json","project.config.json","bytes.wasm","engine/game.js",
                "engine/check0.wasm","engine/check1.wasm","engine/assemblies.bin","engine/LICENSE.txt",
                platform=="kuaishou"?"engine/dotnet.native.wasm":"engine/dotnet.native.wasm.br",
                ..assets.Select(a=>"engine/Assets/"+a)];
            if (table.EnumerateObject().Count()!=required.Length) throw new InvalidDataException("minigame_file_count");
            long total=0;
            foreach (string file in required)
            {
                stop.ThrowIfCancellationRequested();
                var item=table.GetProperty(file);
                var relative=Path.Combine(platform,file.Replace('/','\\'));
                var actual=pins.Observe(Path.Combine(build,relative),64*1024*1024);
                if (actual.Bytes!=item.GetProperty("bytes").GetInt64() ||
                    actual.Sha256!=item.GetProperty("sha256").GetString()?.ToUpperInvariant())
                    throw new InvalidDataException("minigame_file_mismatch:"+file);
                total+=actual.Bytes;
                files.Add(relative);
            }
            if (target.GetProperty("total").GetInt64()!=total) throw new InvalidDataException("minigame_size");
            bytes+=total;
        }
        string temp;
        using (var output=new WorkflowPhysicalPins())
        {
            output.Directory(parent);
            temp=output.CreateStageChild(parent,"mg-package-"+Guid.NewGuid().ToString("N"));
            foreach (var platform in platforms)
            {
                var folder=output.CreateStageChild(temp,platform);
                var engine=output.CreateStageChild(folder,"engine");
                if (assets.Length>0) output.CreateStageChild(engine,"Assets");
            }
            foreach (var file in files)
            {
                stop.ThrowIfCancellationRequested();
                File.Copy(Path.Combine(build,file),Path.Combine(temp,file));
            }
        }
        stop.ThrowIfCancellationRequested();
        Directory.Move(temp,review.Destination);
        return new(review.Destination,platforms,bytes);
    }
}

public sealed partial class GameExportWorkspace
{
    public Task<MiniGamePackage> BuildMiniGame(MiniGameReview review,string approvedHash,MiniGameBuildTools tools,
        CancellationToken cancellationToken)
    {
        Verify();
        cancellationToken.ThrowIfCancellationRequested();
        if (mobile is not { } batch || !ReferenceEquals(batch.Review,review) || batch.Hash!=approvedHash)
            throw new InvalidOperationException("minigame_unreviewed");
        Directory.CreateDirectory(tools.Scratch);
        var stage=WriteMobileInputs(review,approvedHash,tools.Scratch);
        var assets=batch.Capture.Content.Files.Select(f=>f.Name).ToArray();
        var parent=batch.Capture.Source.ParentIdentity;
        return Task.Run(()=>tools.Run(review,stage,parent,assets,cancellationToken),cancellationToken);
    }
}
