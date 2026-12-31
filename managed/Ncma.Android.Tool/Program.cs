using System.Text.Json;
using Ncma.Editor.Services;

if (args.Length is not (4 or 5) || (args.Length == 4 ? args[0] != "plan" : args[0] is not ("stage" or "build")))
{
    Console.Error.WriteLine("plan <project> <target.ncexport> <new-directory> | stage or build <same arguments> <approved-hash>");
    return 2;
}
try
{
    var workspace = new GameExportWorkspace(Path.GetFullPath(args[1]));
    var review = workspace.ReviewAndroid(AndroidTarget.Read(args[2]),Path.GetFullPath(args[3]));
    if (args[0] == "stage") workspace.StageAndroid(review,args[4]);
    if (args[0] == "build")
    {
        using var stop = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
        var result = await workspace.BuildAndroid(review, args[4], AndroidBuildTools.Discover(review.Target), stop.Token);
        Console.WriteLine(JsonSerializer.Serialize(result));
    }
    else Console.WriteLine(JsonSerializer.Serialize(review));
    return 0;
}
catch (Exception e) when (e is not OutOfMemoryException)
{
    Console.Error.WriteLine("Android: " + e.Message);
    return 1;
}
