// Test-only, explicit supplemental coverage. Never selected by an environment
// variable and never used by a product. Null means the ORIGINAL full behavior.
internal enum PlayerApphostCheck
{
    UnrelatedCwd,
    PhysicsNull, PhysicsNullTamper, PhysicsDx11, PhysicsDx11Tamper,
    PackageNull, PackageEditor, PackageTamper,
    PackedAsciiNull, PackedAsciiDx11, PackedBinaryNull, PackedBinaryDx11
}

internal sealed class PlayerApphostPartition
{
    private readonly HashSet<PlayerApphostCheck> _deferred = [];
    private readonly TextWriter _output;
    internal PlayerApphostPartition(TextWriter? output = null) => _output = output ?? Console.Out;

    internal static void Actual(PlayerApphostPartition? partition, PlayerApphostCheck check, Action original)
    {
        if (!Enum.IsDefined(check)) throw new ArgumentOutOfRangeException(nameof(check));
        ArgumentNullException.ThrowIfNull(original);
        if (partition is null) { original(); return; }
        if (!partition._deferred.Add(check)) throw new InvalidOperationException("apphost_partition_duplicate:" + check);
        partition._output.WriteLine("DEFERRED(user) Player apphost / " + check);
    }

    internal (string Check, string Status)[] Snapshot() => Enum.GetValues<PlayerApphostCheck>()
        .Select(check => (check.ToString(), _deferred.Contains(check) ? "deferred(user)" : "not-reached")).ToArray();

    internal void RequireComplete()
    {
        if (_deferred.Count != Enum.GetValues<PlayerApphostCheck>().Length)
            throw new InvalidOperationException("apphost_partition_incomplete:" +
                string.Join(',', Snapshot().Where(row => row.Status == "not-reached").Select(row => row.Check)));
    }
}
