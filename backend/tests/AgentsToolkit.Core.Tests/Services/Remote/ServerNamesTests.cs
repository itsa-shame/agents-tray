using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Steps;

namespace AgentsToolkit.Core.Tests.Services.Remote;

/// <summary>A server set up when the app was Agents Tray keeps its user, folders and root helper.</summary>
public class ServerNamesTests
{
    [Fact]
    public void The_stored_login_tells_the_names()
    {
        Assert.Equal(ServerNames.Old, ServerNames.Of("agents-tray"));
        Assert.Equal(ServerNames.Current, ServerNames.Of("agents-toolkit"));
        Assert.Equal(".local/lib/agents-tray/current/agents-tray-cli", ServerNames.Old.Cli);
        Assert.Equal("/usr/local/lib/agents-tray-remote/agents-tray-remote", ServerNames.Old.HelperPath);
    }

    [Fact]
    public void A_script_for_an_older_server_names_its_paths_and_prints_today_s_marks()
    {
        var script = ServerNames.Old.Script(StepScripts.HelperRun("update", "0123456789abcdef"));

        Assert.Contains("AT_USER=agents-tray\n", script, StringComparison.Ordinal);
        Assert.Contains("AT_STATE=/var/lib/agents-tray-remote", script, StringComparison.Ordinal);
        Assert.Contains(".local/lib/agents-tray/current", script, StringComparison.Ordinal);
        Assert.Contains("data=.local/share/AgentsTray", script, StringComparison.Ordinal);
        Assert.DoesNotContain("agents-toolkit-remote", script, StringComparison.Ordinal);
        Assert.Contains("printf 'agents-toolkit-%s: %s\\n'", script, StringComparison.Ordinal);
    }

    [Fact]
    public void An_older_root_helper_s_marks_are_read()
    {
        Assert.Equal(new StepMark("build", "0.13.0+1a2b3c"), StepOutput.MarkOf("agents-tray-build: 0.13.0+1a2b3c"));
    }

    [Fact]
    public void The_login_is_read_back_from_the_ssh_configuration()
    {
        const string text = "Host agents-tray-build\n    HostName 203.0.113.10\n    User agents-tray\n\nHost agents-tray-lab\n    User agents-toolkit\n\nMatch all\n";

        Assert.Equal("agents-tray", SshConfigText.UserIn(text, "build"));
        Assert.Equal("agents-toolkit", SshConfigText.UserIn(text, "lab"));
        Assert.Null(SshConfigText.UserIn(text, "gone"));
    }
}
