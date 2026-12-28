using Ncma.Export;

if (args.Length != 6 || args[0] != "create")
{
    Console.Error.WriteLine("create <Player source folder> <Player build> <CodeGen build> <deployed runtime assets> <fresh SDK directory>");
    return 2;
}
try
{
    Console.WriteLine(WindowsGameSdk.Create(args[1], args[2], args[3], args[4], args[5]));
    return 0;
}
catch (Exception e) when (e is not OutOfMemoryException)
{
    Console.Error.WriteLine($"sdk_creation_failed: {e.GetType().Name}: {e.Message}");
    return 1;
}
