using AgentsTray.Core.Services.Remote.Models;

namespace AgentsTray.Core.Tests.Services.Remote;

public sealed class RemoteCommandTests
{
    [Fact]
    public void Every_word_is_one_single_quoted_word_for_the_server_s_shell()
    {
        var command = RemoteCommand.Exec("agents-tray-cli", "run", "--cwd", "/home/agents-tray/projects/it's here; rm -rf ~");

        Assert.Equal("exec 'agents-tray-cli' 'run' '--cwd' '/home/agents-tray/projects/it'\\''s here; rm -rf ~'",
            command.Text);
    }

    [Fact]
    public void A_reporting_command_runs_in_sh_and_ends_its_output_with_its_exit_code()
    {
        var command = RemoteCommand.Reporting("id", "-un");

        Assert.Equal("exec sh -c ''\\''id'\\'' '\\''-un'\\''; echo agents-tray-exit:$?'", command.Text);
    }

    [Fact]
    public void A_command_needs_a_program()
    {
        Assert.Throws<ArgumentException>(() => RemoteCommand.Exec());
        Assert.Throws<ArgumentException>(() => RemoteCommand.Reporting());
    }
}
