using Ncma;
using Ncma.Application;
using Ncma.Characters;
using Ncma.Player.App;

internal static partial class M12Tests
{
    private static void Feedback(string output)
    {
        var game = Fixture();
        var flow = Run(game,output);
        Check(flow.Active.NewGame("console"),"new game for hit test");
        Publish(flow);
        var level = flow.Active;
        using var services = new GameServices(new GameStorage(game.Identity,output),
            [new GameResource("tap","Audio","",""),new GameResource("impact","Audio","","")],
            (item,_) => WindowsGameTests.Cue(item.Key=="impact")) { Level = level };
        var actor = Guid.NewGuid();
        var a = new CombatEvent(level.Session,Guid.NewGuid(),7,actor,Guid.NewGuid(),Guid.NewGuid(),1,CombatEventKind.Hit,10);
        var b = a with { Target=Guid.NewGuid() };
        var sink = (ICommittedCombatSink)services;
        sink.ObserveCommitted([a with { Kind=CombatEventKind.Blocked }, a with { Kind=CombatEventKind.Exit },
            a with { Damage=0 }, a with { Damage=float.NaN }, a with { Damage=-10 },
            a with { SessionId=Guid.NewGuid() }]);
        Check(services.ImpactRequests==0 && services.LandedHits==0,"no feedback for canceled, blocked or zero hits");
        sink.ObserveCommitted([a,b,a with { NotifyId=Guid.NewGuid() },a with { WorldId=Guid.NewGuid() }]);
        sink.ObserveCommitted([b,a]);
        Check(services.LandedHits==2 && services.ImpactRequests==2,"two targets and repeated committed events");
        sink.ObserveCommitted([a with { Actor=Guid.NewGuid() },a with { Instance=2 },a with { Tick=8 },b]);
        Check(services.LandedHits==5 && services.ImpactRequests==5 &&
            !services.PlayCue("impact",CuePriority.Critical),"actor, instance, tick, late event and reserved cue");
        for (int i=0;i<27;i++) Check(services.PlayCue("tap",CuePriority.Ambient),"queue ambient");
        Check(!services.PlayCue("tap",CuePriority.Ambient) && services.InterfaceCue() && services.CuesDropped==2,
            "saturation drops a low priority cue and replaces one for the UI");
        services.Muted=true;
        services.Commit();
        Check(services.CuesPlayed==0 && !services.InterfaceCue(),"silent queue discarded before device submission");
        services.Muted=false;
        services.Commit();
        var bytes = new byte[]{0,128,255,127,2,0,254,255};
        var copy = new byte[bytes.Length];
        GameAudio.Scale(bytes,copy,5000);
        Check(copy.AsSpan().SequenceEqual(new byte[]{0,192,255,63,1,0,255,255}),"signed PCM16 half gain");
        GameAudio.Scale(bytes,copy,0);
        Check(copy.All(v=>v==0),"silent gain");
        GameAudio.Scale(bytes,copy,10000);
        Check(copy.SequenceEqual(bytes),"full gain");
        Reject(()=>GameAudio.Scale(bytes,copy,10001),"game_audio_gain");
        Reject(()=>GameAudio.Scale(bytes.AsSpan(1),copy,1000),"game_audio_gain");
    }
}
