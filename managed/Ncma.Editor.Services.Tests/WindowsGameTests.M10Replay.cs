using System.Runtime.Loader;
using System.Text.Json;
using Ncma.Application;
using Ncma.Export;
using Ncma.Gameplay;
using Ncma.Platform;
using Ncma.Player.App;
using Ncma.Runtime;

internal static partial class WindowsGameTests
{
    private sealed record Movement(Guid Session, float X, ShippingLink Link, string ScriptHash);

    private static Movement PlayEdition(Edition product, string probe, Movement? reference)
    {
        var payload = product.Payload;
        Movement? result = null;
        RunRelocated(product.Evidence,payload.ProjectId,payload.ProfileId,payload,product.Archive.Extracted,
            product.User,false,(game,_) => CheckModules(game,product.Evidence), root =>
        {
            var script = payload.Files.Single(f => f.Path == "Game.Logic.dll");
            byte[] bytes = File.ReadAllBytes(Path.Combine(root,script.Path));
            Check(CookGraph.Hash(bytes) == script.Sha256 && (reference == null || reference.ScriptHash == script.Sha256),
                "expected identical compiled shared source");
            using var image = new MemoryStream(bytes,false);
            var link = new ShippingLink(payload.Files.Single(f => f.Path == GameContent.FileName).Sha256,
                reference?.Link.Scripts ?? [AssemblyLoadContext.Default.LoadFromStream(image)],
                [global::NcmaPlayer.Generated.ComponentModule.Module]);
            var first = MoveEdition(product,root,probe,link,script.Sha256,null);
            result = MoveEdition(product,root,probe,link,script.Sha256,first);
        });
        return result ?? throw new InvalidOperationException("replay did not run");
    }

    private static Movement MoveEdition(Edition product, string root, string probe, ShippingLink link, string script,
        Movement? prior)
    {
        using var game = new GameLaunch(root,link,probe);
        using var runner = new PlayerRunner();
        var slot = product.Slot;
        bool demo = slot == "demo";
        string name = prior == null ? "replay" : "reentry";
        char move = demo ? 'A' : 'D';
        int frame = 0;
        ulong sequence = 0;
        var pixels = new List<string>();
        static float? Load(GameLaunch game)
        {
            var value = game.Services.Load(0);
            if (value == null) return null;
            Check(value.Length == sizeof(float), "checkpoint format");
            return BitConverter.ToSingle(value);
        }
        Check(game.Content.Identity.DataSlot == slot && Load(game) == prior?.X, "save storage before input");
        float? start = null, last = null;
        unsafe bool Input(PlaySession play, PlayerPresentation player, WindowState state)
        {
            ++frame;
            state.Focused = 1;
            state.InputReset = state.Overflow = 0;
            // Mirror the native snapshot as well as its press/release edges.
            for (int word = 0; word < 8; ++word) state.Held[word] = 0;
            if (prior == null && frame is >= 15 and < 45) state.Held[move / 64] = 1UL << (move % 64);
            InputEvent Key(char key,uint action) => new() { Kind=1,Key=key,Action=action,Sequence=++sequence };
            InputEvent[] input = frame switch
            {
                15 when prior == null => [Key(move,1)],
                45 when prior == null => [Key(move,0)],
                65 => [Key(' ',1),Key(' ',0)],
                _ => []
            };
            if (frame is 10 or 60)
            {
                product.VerifyLoaded?.Invoke(play);
                var world = play.Scene.World;
                float x = world.Get<TransformData>(world.FindEntity(product.Actor)).Position.X;
                if (frame == 10) start = x; else last = x;
            }
            state.Sequence = sequence;
            player.ProcessInput(play,state,input);
            return frame is 10 or 60;
        }
        void Capture(byte[] rgba, uint width, uint height)
        {
            Check(width > 0 && height > 0 && rgba.Length == width*height*4, "frame readback");
            pixels.Add(CookGraph.Hash(rgba));
            SaveFrame(Path.Combine(product.Evidence,name + "-" + frame + ".bmp"), (int)width,(int)height,rgba);
        }
        var report = runner.VerifyGame(game,Input,Capture);
        float? saved = Load(game);
        var record = new { report.ProjectId, report.SessionId, report.ExitCode, report.Reason, report.Tick,
            report.RenderedFrames, report.Fault, report.Game, slot, script, start, last, saved, pixels };
        File.WriteAllBytes(Path.Combine(product.Evidence,name + ".json"),JsonSerializer.SerializeToUtf8Bytes(record));
        Console.WriteLine($"M10 {slot} {name} {report.Reason} {report.SessionId} {start} -> {last} saved {saved}");
        Check(report.ExitCode == 0 && report.Tick >= 155 && report.RenderedFrames >= 90 && report.Fault == null &&
            report.ShutdownErrors.Length == 0 && report.ValidationErrors == 0 && report.ValidationWarnings == 0 &&
            report.Game is { Dx11DebugLayerEnabled:true, NativeFailureCode:null, SavesCommitted:1 } &&
            report.ProjectId == product.Payload.ProjectId && report.SessionId != Guid.Empty && report.SessionId != prior?.Session,
            "M10 player " + report.Game?.FailureStage + " " + report.Game?.FailureSite);
        Check(pixels.Count == 2 && start == (prior?.X ?? 0f) && saved != null && last == saved &&
            (prior != null ? prior.X == saved : pixels[0] != pixels[1] && (demo ? last < -.1f : last > .1f)),
            "movement or checkpoint diverged");
        ArchiveReplayNotice(game,report,probe,name,slot);
        return new(report.SessionId,saved!.Value,link,script);
    }
}
