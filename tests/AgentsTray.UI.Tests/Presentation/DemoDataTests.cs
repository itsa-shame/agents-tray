using AgentsTray.Core.Platform;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.UI.Presentation;

namespace AgentsTray.UI.Tests.Presentation;

public class DemoDataTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Trait("Paths", "Windows")]
    [Fact]
    public void Demo_data_is_neutral_and_never_saved()
    {
        var demo = new DemoData(HostOs.MacOS, Now);
        var state = demo.State(Language.En);
        var snapshot = demo.Load(true);

        Assert.Equal("/Users/user/Projects/site", state.Config.DefaultFolder);
        Assert.StartsWith("/Users/user", state.Paths.DataDir, StringComparison.Ordinal);
        Assert.Equal(@"C:\Users\user\AppData\Local\AgentsTray",
            new DemoData(HostOs.Windows, Now).State(Language.En).Paths.DataDir);
        Assert.Equal(4, snapshot.Scan.Sessions.Count);
        Assert.Equal(3, snapshot.Recent.Count);
        Assert.Equal(AgentKinds.All, snapshot.Agents);
        Assert.Equal(AgentKinds.All, snapshot.Scan.Sessions.Select(s => s.Agent).Distinct().Order());
        Assert.Contains("codex", snapshot.Usage.Keys);
        Assert.Equal(4, snapshot.Usage["antigravity"].Windows.Count);
        Assert.All(snapshot.Scan.Sessions, s => Assert.StartsWith("/Users/user/Projects/", s.Cwd));
        Assert.Equal(@"D:\Projects\site", new DemoData(HostOs.Windows, Now).Folder("site"));
        Assert.Equal("/home/user", new DemoData(HostOs.Linux, Now).Home);
        Assert.Empty(demo.Load(false).Recent);
        demo.Housekeeping();

        state.UpdateAccounts(AccountsState.Initial(Now));
        Assert.False(File.Exists(state.Paths.AccountsFile));
    }

    [Fact]
    public void Demo_history_spreads_over_folders_and_agents()
    {
        var demo = new DemoData(HostOs.Windows, Now);

        var history = demo.History(new HashSet<string>());

        Assert.True(history.Count > 5);
        Assert.True(history.Select(s => s.Cwd).Distinct().Count() >= 3);
        Assert.Equal(AgentKinds.All, history.Select(s => s.Agent).Distinct().Order());
        Assert.All(history, s => Assert.StartsWith(@"D:\Projects\", s.Cwd));
    }

    [Fact]
    public void Demo_agents_are_all_installed_and_signed_in()
    {
        var snapshot = new DemoData(HostOs.Windows, Now).Load(false);

        Assert.Equal(AgentKinds.All, snapshot.Agents);
        Assert.Equal(AgentKinds.All, snapshot.SignedIn);
    }
}