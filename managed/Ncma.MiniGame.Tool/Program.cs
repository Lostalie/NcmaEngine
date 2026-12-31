using System.Text.Json;
using Ncma.Editor.Services;

if (args is not ["plan",_,_,_] and not ["stage" or "build",_,_,_,_])
{
    Console.Error.WriteLine("plan <project> <target.ncexport> <new-directory> | stage or build <same arguments> <approved-hash>");
    return 2;
}
try
{
    var workspace = new GameExportWorkspace(Path.GetFullPath(args[1]));
    var review = workspace.ReviewMiniGame(MiniGameTarget.Read(args[2]),Path.GetFullPath(args[3]));
    if (args[0]=="stage") workspace.StageMiniGame(review,args[4]);
    if (args[0]=="build")
    {
        using var stop=new CancellationTokenSource();
        Console.CancelKeyPress+=(_,e)=>{e.Cancel=true;stop.Cancel();};
        var package=await workspace.BuildMiniGame(review,args[4],MiniGameBuildTools.Discover(),stop.Token);
        Console.WriteLine(JsonSerializer.Serialize(package));
    }
    else Console.WriteLine(JsonSerializer.Serialize(review));
    return 0;
}
catch (Exception e) when (e is not OutOfMemoryException)
{
    Console.Error.WriteLine("MiniGame: " + e.Message);
    return 1;
}
