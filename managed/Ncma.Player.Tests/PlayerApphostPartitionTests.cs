internal static class PlayerApphostPartitionTests
{
    internal static int Run() => CaseHarness.Run("Player apphost partition contracts", [
        ("closed twelve process boundaries", () => Check(Enum.GetValues<PlayerApphostCheck>().Length == 12)),
        ("default invokes original callback", () => {
            int calls = 0;
            foreach (var check in Enum.GetValues<PlayerApphostCheck>()) PlayerApphostPartition.Actual(null, check, () => calls++);
            Check(calls == 12);
        }),
        ("default preserves original failure", () => {
            var failure = new IOException("injected");
            try { PlayerApphostPartition.Actual(null, PlayerApphostCheck.PackageEditor, () => throw failure); }
            catch (IOException error) when (ReferenceEquals(error, failure)) { return; }
            throw new Exception("Original exception was hidden or substituted");
        }),
        ("explicit scope never invokes deferred callback", () => {
            using var output = new StringWriter(); var partition = new PlayerApphostPartition(output);
            foreach (var check in Enum.GetValues<PlayerApphostCheck>())
                PlayerApphostPartition.Actual(partition, check, () => throw new Exception("Deferred callback executed"));
            partition.RequireComplete(); Check(partition.Snapshot().All(row => row.Status == "deferred(user)"));
            Check(output.ToString().Split("DEFERRED(user)").Length == 13 && !output.ToString().Contains("PASS"));
        }),
        ("later ordinary assertion remains reachable", () => {
            using var output = new StringWriter(); using var errors = new StringWriter();
            var partition = new PlayerApphostPartition(output); var harness = new CaseHarness("retained", output, errors);
            int reached = 0;
            harness.Case("mixed", () => {
                PlayerApphostPartition.Actual(partition, PlayerApphostCheck.PackageEditor, () => reached = -100);
                reached++; throw new ArgumentException("ordinary assertion");
            });
            harness.Case("later independent case", () => reached++);
            Check(reached == 2 && harness.Finish() == 1 && harness.Total == 2 && harness.Failed == 1);
        }),
        ("unknown boundary rejects", () => {
            using var output = new StringWriter(); var partition = new PlayerApphostPartition(output);
            Reject<ArgumentOutOfRangeException>(() => PlayerApphostPartition.Actual(partition, (PlayerApphostCheck)999, () => { }));
            Check(partition.Snapshot().All(row => row.Status == "not-reached"));
        }),
        ("duplicate boundary rejects", () => {
            using var output = new StringWriter(); var partition = new PlayerApphostPartition(output);
            PlayerApphostPartition.Actual(partition, PlayerApphostCheck.PackageNull, () => { });
            Reject<InvalidOperationException>(() => PlayerApphostPartition.Actual(partition, PlayerApphostCheck.PackageNull, () => { }));
        }),
        ("incomplete coverage cannot pass", () => {
            using var output = new StringWriter(); var partition = new PlayerApphostPartition(output);
            Reject<InvalidOperationException>(partition.RequireComplete);
            PlayerApphostPartition.Actual(partition, PlayerApphostCheck.UnrelatedCwd, () => { });
            Reject<InvalidOperationException>(partition.RequireComplete);
            Check(partition.Snapshot().Count(row => row.Status == "not-reached") == 11);
        }),
        ("snapshot and instances are independent", () => {
            using var output = new StringWriter(); var first = new PlayerApphostPartition(output); var second = new PlayerApphostPartition(output);
            PlayerApphostPartition.Actual(first, PlayerApphostCheck.PackageNull, () => { });
            var snapshot = first.Snapshot(); snapshot[0] = ("changed", "passed");
            Check(second.Snapshot().All(row => row.Status == "not-reached"));
            Check(first.Snapshot()[0].Check == "UnrelatedCwd" && first.Snapshot().Count(row => row.Status == "deferred(user)") == 1);
        }),
        ("all-case failure aggregation remains active", CaseHarness.VerifyAggregation)
    ]);

    private static void Check(bool value) { if (!value) throw new Exception("Partition contract failed"); }
    private static void Reject<T>(Action action) where T : Exception
    { try { action(); } catch (T) { return; } throw new Exception("Expected " + typeof(T).Name); }
}
