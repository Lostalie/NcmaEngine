using Ncma.Editor.Services;

internal static partial class WorkflowTests
{
    internal static IEnumerable<(string, Action)> PluginCases(string output, string repository)
    {
        const string tool = EditorWorkflows.PluginCapability;
        static bool Denied(System.Text.Json.JsonElement reply) => reply.GetProperty("isError").GetBoolean();
        yield return ("workflow plugin steps require an exact reviewed ticket and a separate local handoff", () =>
        {
            var project = new LocalPluginTests.Project(output);
            var session = project.Session;
            using var f = new GraphInspectionTests.Fixture(output, repository);
            var service = f.Owner.Workflows!;
            var list = new { op = "plugin.list", page = 0 };
            var create = new { op = "plugin.create.propose", id = "game.combat" };
            Reject(() => service.SelectPluginProject(session));
            session.Scan();
            service.SelectPluginProject(session);
            Registry(f);
            Check(Denied(f.Call(tool, list, Guid.NewGuid())));
            Guid id = Propose(f, [Step(tool, list), Step(tool, create)]);
            var review = service.CaptureReview(id);
            Check(review.Plugins!.ProjectId == session.Saved.ProjectId && review.Plugins.Revision == session.Revision);
            Reject(() => service.Approve(review with { Plugins = null }, review.Fingerprint, true));
            Approve(f, id);
            var query = Next(f, id);
            var result = Execute(f, query);
            Check(!Data(result).GetProperty("reviewOnly").GetBoolean() && !result.GetRawText().Contains(project.Root));
            CharacterInspectionTests.Schema(result.GetProperty("structuredContent"), WorkflowSchemas.Plugins().OutputSchema);
            Check(Denied(Execute(f, query)));
            var proposal = Next(f, id);
            Check(Data(Execute(f, proposal)).GetProperty("reviewOnly").GetBoolean());
            var pending = service.PendingPluginSuggestion()!;
            Check(pending.RequestId == proposal.RequestId && session.LocalReview is null);
            Check(service.CaptureAudit(id).Entries.All(e => e.Plugins == review.Plugins && e.SchemaVersion == 4));
            Reject(() => service.ReviewPluginSuggestion(pending with { Target = "other" }, session, true));
            service.ReviewPluginSuggestion(pending, session, true);
            Check(session.LocalReview?.PluginId == "game.combat" && !Directory.Exists(project.Folder));
            Reject(() => service.ReviewPluginSuggestion(pending, session, true));
        });
        yield return ("plugin impact / disable never directly changes settings; build requests never execute", () =>
        {
            var project = new PluginSettingsTests.Fixture(output);
            var session = project.Open();
            using var f = new GraphInspectionTests.Fixture(output, repository);
            var service = f.Owner.Workflows!;
            service.SelectPluginProject(session); Registry(f);
            var settings = File.ReadAllBytes(project.Settings);
            Guid build = Propose(f, [Step(tool, new { op = "build.request", profile = "release" })]);
            Approve(f, build);
            Check(Data(Execute(f, Next(f, build))).GetProperty("reviewOnly").GetBoolean());
            service.ReviewPluginSuggestion(service.PendingPluginSuggestion()!, session, false);
            Guid disable = Propose(f, [Step(tool, new { op = "plugin.impact", id = "sample", page = 0 }),
                Step(tool, new { op = "plugin.disable.propose", id = "sample" })]);
            Approve(f, disable);
            Check(Data(Execute(f, Next(f, disable))).GetProperty("rows")[0].GetProperty("detail").GetString() == "allowed");
            Data(Execute(f, Next(f, disable)));
            Check(!session.Draft.RestartRequired);
            service.ReviewPluginSuggestion(service.PendingPluginSuggestion()!, session, true);
            Check(!session.Draft.Enabled("sample") && session.Saved.Enabled("sample") &&
                File.ReadAllBytes(project.Settings).SequenceEqual(settings) && session.Build is null);
        });
        yield return ("new selection, revoked visibility, malformed fields and changed inputs cannot inherit tickets", () =>
        {
            var project = new PluginSettingsTests.Fixture(output);
            var session = project.Open();
            using var f = new GraphInspectionTests.Fixture(output, repository);
            var service = f.Owner.Workflows!;
            var step = Step(tool, new { op = "plugin.list", page = 0 });
            service.SelectPluginProject(session); Registry(f);
            object[] invalid = [Step(tool, new { op = "build.request", profile = "release", shell = "forbidden" })];
            Check(Denied(f.Call(EditorWorkflows.Capability, new { op = "propose", plan = Plan(Guid.NewGuid(), invalid) }, Guid.NewGuid())));
            Guid stale = Propose(f, [step]); Approve(f, stale);
            var ticket = Next(f, stale);
            service.SelectPluginProject(session); Registry(f);
            Check(Denied(Execute(f, ticket)));
            Guid revoked = Propose(f, [step]); Approve(f, revoked);
            ticket = Next(f, revoked); service.Revoke(); Registry(f);
            Check(Denied(Execute(f, ticket)));
            Guid drift = Propose(f, [step]); Approve(f, drift);
            ticket = Next(f, drift);
            File.AppendAllText(project.Script, "// changed");
            Check(Denied(Execute(f, ticket)) && service.PendingPluginSuggestion() is null && session.Stale);
        });
    }
}
