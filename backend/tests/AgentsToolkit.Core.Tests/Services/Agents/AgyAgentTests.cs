using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Models;

namespace AgentsToolkit.Core.Tests.Services.Agents;

public class AgyAgentTests
{
    private static AgyAgent Agent(HostOs os, LocatorFolders folders)
    {
        return new AgyAgent(AntigravityPaths.For(folders.Home), new AgentMachine(os, folders, null));
    }

    [Fact]
    public void Antigravity_is_found_where_its_installer_puts_it()
    {
        using var root = new TempDir();
        var folders = new LocatorFolders(root.Path, root.Combine("Local"), root.Combine("Roaming"));
        Assert.Null(Agent(HostOs.Windows, folders).FindExecutable());

        var winget = root.Write(Path.Combine("Local", "Microsoft", "WinGet", "Links", "agy.exe"), "");
        Assert.Equal(winget, Agent(HostOs.Windows, folders).FindExecutable());

        var installer = root.Write(Path.Combine("Local", "agy", "bin", "agy.exe"), "");
        Assert.Equal(installer, Agent(HostOs.Windows, folders).FindExecutable());

        var unix = root.Write(Path.Combine(".local", "bin", "agy"), "");
        Assert.Equal(unix, Agent(HostOs.Linux, folders).FindExecutable());
        Assert.Equal("agy", Agent(HostOs.Linux, folders).CommandName);
    }

    [Theory]
    [InlineData("history.jsonl")]
    [InlineData("conversation_summaries.db")]
    [InlineData("antigravity-oauth-token")]
    [InlineData("conversations/abc.pb")]
    public void Antigravity_is_signed_in_once_its_cli_has_worked_here(string file)
    {
        using var dir = new TempDir();
        var agent = Agent(HostOs.Linux, new LocatorFolders(dir.Path, null, null));
        dir.Write(Path.Combine(".gemini", "antigravity-cli", "settings.json"), "{}");

        var before = agent.IsSignedIn();
        dir.Write(Path.Combine(".gemini", "antigravity-cli", file), "x");

        Assert.False(before);
        Assert.True(agent.IsSignedIn());
    }
}