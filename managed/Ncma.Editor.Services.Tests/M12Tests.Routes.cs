using System.Text.Json;
using System.Text.Json.Nodes;
using Ncma.Application;
using Ncma.Export;
using Ncma.Player.App;

internal static partial class M12Tests
{
    private static void Routes()
    {
        var content = Fixture();
        content.Levels![0] = content.Levels[0] with { Fonts=true };
        var packaged = new HashSet<string>(["NcmaRenderer.dll","NcmaText.dll"], StringComparer.OrdinalIgnoreCase);
        var ready = new GameReady(1,1,content.Identity.PlanHash,Guid.NewGuid(),2,3,"fixture.json") { Run=Guid.NewGuid() };
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        GameLevelSegment Item(ulong n,string level,string op) => new(level,op,
            n==1 ? ready.Session : Guid.NewGuid(),Guid.NewGuid(),n,n-1,5,7,n==1 ? 0UL : 1UL,null,
            n==1 ? ["NcmaRenderer.dll"] : [..packaged],["Game.Logic"]);
        JsonObject Record(GameLevelSegment[] rows,ulong omitted=0) => JsonSerializer.SerializeToNode(new
        {
            tick=5*(omitted+(ulong)rows.Length),renderedFrames=7*(omitted+(ulong)rows.Length),
            sessionId=rows[^1].Session,worldId=rows[^1].World,game=new
            {
                ready.PlanHash,landedHits=omitted+(ulong)rows.Length-1,native=packaged,managed=new[]{"Game.Logic"},
                route=new {ready.Run,segments=rows,earlierTicks=5*omitted,earlierFrames=7*omitted,earlierHits=omitted}
            }
        },options)!.AsObject();
        bool Accepted(JsonObject row) => GameHostCommand.ValidateRoute(content,
            JsonSerializer.SerializeToElement(row),ready,packaged);
        var start = Item(1,"title","Launch");
        var play = Item(2,"console","NewGame");
        var resume = Item(3,"console","Retry") with { Checkpoint="lamp" };
        var done = Item(4,"title","Complete");
        JsonObject Example() => Record([start,play,resume,done]);
        Check(Accepted(Example()),"continuous report");
        foreach (var broken in new[] { play with { Session=start.Session },play with { World=done.World },
            play with { Generation=7 },play with { Sequence=0 },play with { Managed=[] },
            play with { Native=["NcmaRenderer.dll"] }, play with { Native=[..packaged,"unknown.dll"] },
            play with { Level="elsewhere" },play with { Operation="Retry" },play with { Checkpoint="lamp" } })
            Check(!Accepted(Record([start,broken,resume,done])),"bad segment " + broken);
        Check(!Accepted(Record([start,play,resume with { Checkpoint="signal" },done])),"alias not an active checkpoint");
        foreach (string field in new[] { "tick","renderedFrames","sessionId","worldId","planHash","run","landedHits" })
        {
            var row = Example();
            if (field=="planHash") row["game"]![field] = "other";
            else if (field=="landedHits") row["game"]![field]=0;
            else if (field=="run") row["game"]!["route"]![field]=Guid.NewGuid();
            else row[field]=field.EndsWith("Id") ? JsonValue.Create(Guid.NewGuid()) : JsonValue.Create(11);
            Check(!Accepted(row),"mismatched " + field);
        }
        var tail = Enumerable.Range(9,192).Select(i=>Item((ulong)i,"console","Retry")).ToArray();
        Check(Accepted(Record([start,..tail],7)) && !Accepted(Record([start,..tail[1..]],8)),
            "only a full bounded route can omit intermediate segments");
    }
}
