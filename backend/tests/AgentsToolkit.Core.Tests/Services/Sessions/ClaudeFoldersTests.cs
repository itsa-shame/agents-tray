using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

/// <summary>Claude's sessions, history and sign-ins across the main folder and each subscription's own.</summary>
public class ClaudeFoldersTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Trait("Paths", "Windows")]
    [Fact]
    public void A_folder_s_sessions_and_history_belong_to_its_subscription_and_its_sign_in_gives_the_plan()
    {
        using var dir = new TempDir();
        var main = ClaudePaths.Resolve(null, dir.Path);
        var team = dir.Combine("data", "claude", "team");
        var signedOut = dir.Combine("data", "claude", "other");
        dir.Write(@".claude\sessions\100.json", Session(100, "aaa", @"D:\Projects\site", 1_000));
        dir.Write(@"data\claude\team\sessions\200.json", Session(200, "bbb", @"D:\Projects\work", 2_000));
        dir.Write(@".claude\projects\D--Projects-old\ccc.jsonl", Transcript("Main's old", @"D:\Projects\old"));
        dir.Write(@"data\claude\team\projects\D--Projects-work\ddd.jsonl", Transcript("Team's old", @"D:\Projects\work"));
        dir.Write(@"data\claude\team\.claude.json", """{"oauthAccount":{"planDisplayName":"Max"}}""");
        Directory.CreateDirectory(signedOut);
        var sources = new SessionSources(new AppPaths(dir.Combine("data")), new NoProcesses(), new AliveProbe(),
            HostOs.Windows, new TranscriptCache(), agent => agent == AgentKind.Claude
                ?
                [
                    new SubscriptionFolder(AccountsState.MainId, main.ConfigDir),
                    new SubscriptionFolder("team", team), new SubscriptionFolder("other", signedOut)
                ]
                : []);
        var sessions = new ClaudeSessions(main, sources);

        var scan = sessions.Scan(Now);
        var history = sessions.History(new HashSet<string>(), 5);

        Assert.Equal(["bbb", "aaa"], scan.Sessions.Select(session => session.SessionId));
        Assert.Equal(["team", AccountsState.MainId], scan.Sessions.Select(session => session.AccountId));
        Assert.Equal(new Dictionary<string, string> { ["team"] = "Max" }, scan.Plans);
        Assert.Equal(["Main's old", "Team's old"], history.Select(session => session.Title).Order());
        Assert.Equal("team", history.Single(session => session.Title == "Team's old").AccountId);
        Assert.Null(history.Single(session => session.Title == "Main's old").AccountId);
    }

    private static string Session(int pid, string id, string cwd, long startedAt)
    {
        return
            $$"""{"pid":{{pid}},"sessionId":"{{id}}","cwd":"{{cwd.Replace("\\", "\\\\")}}","startedAt":{{startedAt}},"name":"n{{pid}}","nameSource":"derived","status":"idle"}""";
    }

    private static string Transcript(string title, string cwd)
    {
        return $$"""{"type":"user","cwd":"{{cwd.Replace("\\", "\\\\")}}","timestamp":"2026-11-17T10:00:00Z"}""" + "\n" +
               $$"""{"type":"ai-title","aiTitle":"{{title}}"}""" + "\n";
    }

    private sealed class AliveProbe : IProcessProbe
    {
        public bool IsAlive(int pid, long? procStart, DateTimeOffset? startedAt)
        {
            return true;
        }
    }

    private sealed class NoProcesses : IProcessLister
    {
        public IReadOnlyList<AgentProcess> List(IReadOnlyList<string> names)
        {
            return [];
        }
    }
}
