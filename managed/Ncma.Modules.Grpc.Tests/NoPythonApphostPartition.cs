// Explicit test-only boundary selection; null preserves the complete original entry.
internal sealed class NoPythonApphostPartition
{
    private readonly HashSet<string> deferred = new(StringComparer.Ordinal);
    private readonly TextWriter output;
    internal NoPythonApphostPartition(TextWriter? output = null) => this.output = output ?? Console.Out;
    internal static string[] Expected => ["editor.validate", "editor.smoke", "playerNull.ticks"];
    internal static bool Actual(NoPythonApphostPartition? scope, string id, Action original)
    {
        ArgumentNullException.ThrowIfNull(original);
        if (scope is null) { original(); return true; }
        if (!Expected.Contains(id, StringComparer.Ordinal)) throw new ArgumentException("partition_unknown:" + id);
        if (!scope.deferred.Add(id)) throw new InvalidOperationException("partition_duplicate:" + id);
        scope.output.WriteLine("DEFERRED(user) NoPythonApphostPartition / " + id);
        return false;
    }
    internal (string Id, string Status)[] Snapshot() => Expected.Order(StringComparer.Ordinal)
        .Select(id => (id, deferred.Contains(id) ? "deferred(user)" : "not-reached")).ToArray();
    internal void RequireComplete()
    {
        if (deferred.Count != Expected.Length) throw new InvalidOperationException("partition_incomplete:" +
            string.Join(',', Snapshot().Where(row => row.Status == "not-reached").Select(row => row.Id)));
    }
    internal static int RunContracts() => CaseHarness.Run("NoPythonApphostPartition contracts", [
        ("default executes original", () => { int calls=0; Check(Actual(null,"original",()=>calls++)); Check(calls==1); }),
        ("default preserves exception identity", () => {
            var error=new IOException("injected"); try { Actual(null,"original",()=>throw error); }
            catch(IOException caught) when(ReferenceEquals(error,caught)) { return; } throw new Exception("Original failure swallowed");
        }),
        ("exact closed set defers only original callbacks", () => {
            using var text=new StringWriter();var scope=new NoPythonApphostPartition(text);Check(Expected.Length==3&&Expected.Distinct().Count()==3);
            foreach(string id in Expected) Check(!Actual(scope,id,()=>throw new Exception("Executed")));
            scope.RequireComplete();Check(scope.Snapshot().All(row=>row.Status=="deferred(user)")&&!text.ToString().Contains("PASS"));
        }),
        ("ordinary failure and later case remain active", () => {
            using var text=new StringWriter();using var errors=new StringWriter();var scope=new NoPythonApphostPartition(text);
            var harness=new CaseHarness("retained",text,errors);int reached=0;
            harness.Case("mixed",()=>{Actual(scope,Expected[0],()=>reached=-100);reached++;throw new Exception("ordinary");});
            harness.Case("later",()=>reached++);Check(harness.Finish()==1&&reached==2&&harness.Failed==1);
        }),
        ("unknown IDs reject without changing coverage", () => {
            using var text=new StringWriter();var scope=new NoPythonApphostPartition(text);Reject(()=>Actual(scope,"foreign",()=>{}));Check(scope.Snapshot().All(row=>row.Status=="not-reached"));
        }),
        ("missing and duplicate boundaries reject", () => {
            using var text=new StringWriter();var scope=new NoPythonApphostPartition(text);Reject(scope.RequireComplete);
            Actual(scope,Expected[0],()=>{});Reject(()=>Actual(scope,Expected[0],()=>{}));
            foreach(string id in Expected.Skip(1)) Actual(scope,id,()=>{});scope.RequireComplete();
        }),
        ("snapshot and expected set are detached", () => {
            using var text=new StringWriter();var scope=new NoPythonApphostPartition(text);var rows=scope.Snapshot();rows[0]=("changed","passed");
            var ids=Expected;ids[0]="changed";Check(scope.Snapshot()[0].Status=="not-reached"&&!Expected.Contains("changed"));Reject(scope.RequireComplete);
        }),
        ("null callbacks reject before deferral", () => {
            using var text=new StringWriter();var scope=new NoPythonApphostPartition(text);Reject(()=>Actual(scope,Expected[0],null!));Reject(()=>Actual(null,"original",null!));Reject(scope.RequireComplete);
        }),
        ("instances cannot share coverage", () => {
            using var text=new StringWriter();var a=new NoPythonApphostPartition(text);var b=new NoPythonApphostPartition(text);
            foreach(string id in Expected) Actual(a,id,()=>{});a.RequireComplete();Reject(b.RequireComplete);
        }),
        ("all-case aggregation remains active",CaseHarness.VerifyAggregation)
    ]);
    private static void Check(bool value) { if(!value) throw new Exception("Partition contract failed"); }
    private static void Reject(Action action) { try { action(); } catch(Exception e) when(e is ArgumentException or InvalidOperationException) { return; } throw new Exception("Expected refusal"); }
}
