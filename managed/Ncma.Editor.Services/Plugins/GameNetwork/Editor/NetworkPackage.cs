using Ncma.Export;

namespace Ncma.Editor.Services;

// Only the bundled, statically bound test implementation can be selected.
// External manifests, including a same-name plugin, never supply test code.
internal static class NetworkPackage
{
    [ThreadStatic] private static long checks;
    internal static long Checks => checks;

    internal const string Id = "game.network";
    internal const string Manifest = "Plugins/Network/Network.ncplugin";
    internal const string Profile = "Settings/BuildProfiles/Loopback.ncexport";
    internal const string ProfileId = "loopback";

    internal static byte[] Read()
    {
        using var source = typeof(NetworkPackage).Assembly.GetManifestResourceStream("Ncma.Game.Network.ncplugin")
            ?? throw new InvalidOperationException("缺少受信的联网试验清单。");
        using var data = new MemoryStream();
        source.CopyTo(data);
        return data.ToArray();
    }

    internal static void Require(PluginChoice choice)
    {
        ++checks;
        var m = choice.Manifest;
        if (choice.Source != PluginSource.Project || m.Id != Id || m.File != Manifest ||
            m.ManifestSha256 != CookGraph.Hash(Read()))
            throw new InvalidDataException("联网试验清单与内置版本不同，请核对 " + m.File);
        // Independent of manifest ordering. A module supplies no authority to
        // bind a different build unit or to move an Editor module into Runtime.
        void Check(string id, ModuleScope scope, string unit, params string[] requires)
        {
            var module = m.Modules.SingleOrDefault(x => x.Id == id);
            if (module == null || module.Scope != scope || module.BuildUnit != unit ||
                !module.Dependencies.SequenceEqual(requires) || module.NativeAbi != null)
                throw new InvalidDataException("联网模块声明不匹配 " + id);
        }
        Check("net.transport", ModuleScope.Runtime, "game.net.transport");
        Check("net.session", ModuleScope.Runtime, "game.net.session", "net.transport");
        Check("net.sync", ModuleScope.Runtime, "game.net.sync", "net.session");
        Check("net.inspector", ModuleScope.Editor, "game.net.inspector", "net.session");
    }

    internal static void RequireExperiment(PluginResolution plan)
    {
        if (plan.Profile.Purpose != BuildPurpose.Development || plan.Profile.ProfileId != ProfileId ||
            plan.Profile.File != Profile || !plan.Profile.Plugins.Value.SequenceEqual([Id]) ||
            plan.StartupOrder.Length != 1 || !plan.StartupOrder[0].Enabled)
            throw new InvalidOperationException("仅可在显式选择 game.network 的 Development 回环配置中启动。");
        Require(plan.StartupOrder[0]);
    }
}
