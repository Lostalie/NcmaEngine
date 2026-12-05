using System.Text.Json;

internal static unsafe partial class Program
{
    public static int Main(string[] args)
    {
        if(args.SequenceEqual(new[]{"--rendering-apphost-partition-contract-tests"}))return RenderingApphostPartitionTests.Run();
        if(args.Length==0||args[0]!="--non-apphost-tests")return RunOriginal(args);
        // Explicit supplemental entry only: no environment switch and no recursion
        // into a new Main invocation that could lose the active scope.
        if(args.Length<4||!Enum.TryParse<RenderingPartitionKind>(args[1],false,out var kind)||!Enum.IsDefined(kind)||args[1]!=kind.ToString())return 2;
        string[] original=args[2..];
        bool valid=kind switch {
            RenderingPartitionKind.Main=>original.Length is 3 or 4 or 6 && !original[0].StartsWith("--",StringComparison.Ordinal),
            RenderingPartitionKind.SceneUiHosts=>original.Length==3&&original[0]=="--scene-ui-host-tests",
            RenderingPartitionKind.Publication=>original.Length==3&&original[0]=="--scene-ui-publication-products-tests",
            RenderingPartitionKind.RelocatedInteraction=>original.Length==3&&original[0]=="--scene-ui-relocated-interaction-tests",
            RenderingPartitionKind.Joint=>original.Length==3&&original[0]=="--scene-ui-joint-products-tests",
            RenderingPartitionKind.ShadowJoint=>original.Length==3&&original[0]=="--shadow-joint-products-tests",
            RenderingPartitionKind.Recovery=>original.Length==3&&original[0]=="--graphics-recovery-joint-tests",
            _=>original.Length==4&&original[0]=="--graphics-recovery-joint-tests"&&original[3]==kind.ToString()["Recovery".Length..]
        };
        if(!valid)return 2;
        string output=Path.GetFullPath(original[2]);Directory.CreateDirectory(output);
        var partition=new RenderingApphostPartition(kind);int exit=1;
        Console.WriteLine($"SCOPE Rendering.NonApphost/{kind}; supplemental; originalSuiteAccepted=false");
        try{exit=RunOriginal(original,partition);if(exit==0)partition.RequireComplete();return exit;}
        catch(Exception error){exit=1;Console.Error.WriteLine(error);return exit;}
        finally{File.WriteAllBytes(Path.Combine(output,"apphost-partition-"+Guid.NewGuid().ToString("N")+".json"),JsonSerializer.SerializeToUtf8Bytes(new{
            scope=kind.ToString(),originalSuiteAccepted=false,exitCode=exit,boundaries=partition.Snapshot().Select(row=>new{id=row.Id,status=row.Status})}));}
    }
}
