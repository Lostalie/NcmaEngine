using System.Text.Json;

internal static class RenderingApphostPartitionTests
{
    internal static int Run() => CaseHarness.Run("Rendering apphost partition contracts", [
        ("ten closed profiles with exact boundary counts", () => {
            Check(Enum.GetValues<RenderingPartitionKind>().Length == 10);
            Check(Program.Main(["--non-apphost-tests","Main","missing"])==2);
            Check(Program.Main(["--non-apphost-tests","0","plugins","output"])==2);
            Check(Program.Main(["--non-apphost-tests","Publication","--scene-ui-joint-products-tests","plugins","output"])==2);
            int[] counts = [18,3,3,6,6,8,8,8,8,3]; int i=0;
            foreach(var kind in Enum.GetValues<RenderingPartitionKind>()) { var ids=RenderingApphostPartition.Expected(kind); Check(ids.Length==counts[i++] && ids.Distinct().Count()==ids.Length); }
        }),
        ("default original execution and exception identity", () => {
            int calls=0; Check(RenderingApphostPartition.Actual(null,"original",()=>calls++)); Check(calls==1);
            var error=new IOException("injected");try{RenderingApphostPartition.Actual(null,"original",()=>throw error);}catch(IOException caught)when(ReferenceEquals(error,caught)){return;}
            throw new Exception("Original failure swallowed");
        }),
        ("all profiles explicitly defer without executing callbacks", () => {
            using var output=new StringWriter();
            foreach(var kind in Enum.GetValues<RenderingPartitionKind>()) { var scope=new RenderingApphostPartition(kind,output);
                foreach(string id in RenderingApphostPartition.Expected(kind)) Check(!RenderingApphostPartition.Actual(scope,id,()=>throw new Exception("executed")));
                scope.RequireComplete();Check(scope.Snapshot().All(row=>row.Status=="deferred(user)")); }
            Check(!output.ToString().Contains("PASS"));
        }),
        ("ordinary failure and later independent case survive deferral", () => {
            using var output=new StringWriter();using var errors=new StringWriter();var scope=new RenderingApphostPartition(RenderingPartitionKind.Main,output);
            var harness=new CaseHarness("retained",output,errors);int reached=0;
            harness.Case("mixed",()=>{RenderingApphostPartition.Actual(scope,"host.Ncma.Editor.App",()=>reached=-100);reached++;throw new Exception("ordinary failure");});
            harness.Case("later",()=>reached++);Check(harness.Finish()==1&&reached==2&&harness.Failed==1);
        }),
        ("unknown and foreign-profile boundaries reject", () => {
            using var output=new StringWriter();var scope=new RenderingApphostPartition(RenderingPartitionKind.Main,output);
            Reject(()=>RenderingApphostPartition.Actual(scope,"unknown",()=>{}));Reject(()=>RenderingApphostPartition.Actual(scope,"ui-host.editor",()=>{}));
            Check(scope.Snapshot().All(row=>row.Status=="not-reached"));Reject(()=>RenderingApphostPartition.Expected((RenderingPartitionKind)99));
        }),
        ("duplicate and incomplete coverage reject", () => {
            using var output=new StringWriter();var scope=new RenderingApphostPartition(RenderingPartitionKind.SceneUiHosts,output);
            Reject(scope.RequireComplete);RenderingApphostPartition.Actual(scope,"ui-host.editor",()=>{});
            Reject(()=>RenderingApphostPartition.Actual(scope,"ui-host.editor",()=>{}));Reject(scope.RequireComplete);
        }),
        ("child request is explicit closed and relocated only", () => {
            Check(!RenderingApphostPartition.ChildDeferral(JsonSerializer.SerializeToElement(new{})));
            Check(!RenderingApphostPartition.ChildDeferral(JsonSerializer.SerializeToElement(new{apphostPartition=(string?)null})));
            foreach(string kind in new[]{"editor","player","null"}) Check(RenderingApphostPartition.ChildDeferral(Request("m87-scene-ui-hosts.v1",true,"scene-ui",kind)));
            Reject(()=>RenderingApphostPartition.ChildDeferral(Request("unknown",true,"scene-ui","editor")));
            Reject(()=>RenderingApphostPartition.ChildDeferral(Request("m87-scene-ui-hosts.v1",false,"scene-ui","editor")));
            Reject(()=>RenderingApphostPartition.ChildDeferral(Request("m87-scene-ui-hosts.v1",true,"pipeline","editor")));
            Reject(()=>RenderingApphostPartition.ChildDeferral(Request("m87-scene-ui-hosts.v1",true,"scene-ui","foreign")));
        }),
        ("child requires exact identity status and completed probe", () => {
            using var output=new StringWriter();var scope=new RenderingApphostPartition(RenderingPartitionKind.SceneUiHosts,output);
            foreach(var bad in new[]{Receipt("player","executed",true,3),Receipt("editor","deferred(user)",true,3),Receipt("player","deferred(user)",false,3),Receipt("player","deferred(user)",true,0)}) Reject(()=>scope.AcceptChild("player",bad));
            Check(scope.Snapshot().All(row=>row.Status=="not-reached"));
            foreach(string kind in new[]{"editor","player","null"}) scope.AcceptChild(kind,Receipt(kind,"deferred(user)",true,3));
            scope.RequireComplete();Reject(()=>scope.AcceptChild("player",Receipt("player","deferred(user)",true,3)));
        }),
        ("snapshot cannot change completion or another instance", () => {
            using var output=new StringWriter();var scope=new RenderingApphostPartition(RenderingPartitionKind.Joint,output);
            var rows=scope.Snapshot();rows[0]=("changed","passed");Reject(scope.RequireComplete);
            Check(new RenderingApphostPartition(RenderingPartitionKind.Joint,output).Snapshot().All(row=>row.Status=="not-reached"));
        }),
        ("main requires both transitive montage apphosts", () => {
            using var output=new StringWriter();var scope=new RenderingApphostPartition(RenderingPartitionKind.Main,output);
            foreach(string id in RenderingApphostPartition.Expected(RenderingPartitionKind.Main).Where(id=>!id.StartsWith("montage.",StringComparison.Ordinal))) RenderingApphostPartition.Actual(scope,id,()=>{});
            Reject(scope.RequireComplete);
            RenderingApphostPartition.Actual(scope,"montage.player.headless",()=>{});Reject(scope.RequireComplete);
            RenderingApphostPartition.Actual(scope,"montage.player.dx11",()=>{});scope.RequireComplete();
        }),
        ("interactive profile cannot select another original entry", () => {
            Check(Program.Main(["--non-apphost-tests","RelocatedInteraction","--scene-ui-host-tests","plugins","output"])==2);
            Check(Program.Main(["--non-apphost-tests","SceneUiHosts","--scene-ui-relocated-interaction-tests","plugins","output"])==2);
        }),
        ("all-case aggregation remains active",CaseHarness.VerifyAggregation)
    ]);
    private static JsonElement Request(string token,bool relocated,string probe,string kind)=>JsonSerializer.SerializeToElement(new{apphostPartition=token,relocated,probe,kind});
    private static JsonElement Receipt(string kind,string status,bool relocated,int checks)=>JsonSerializer.SerializeToElement(new{apphostBoundary="ui-host."+kind,apphostStatus=status,relocated,checks});
    private static void Check(bool value){if(!value)throw new Exception("Rendering partition contract failed");}
    private static void Reject(Action action){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException or KeyNotFoundException){return;}throw new Exception("Expected partition refusal");}
}
