using Traika.Core.Services.Remote.Models;

namespace Traika.Core.Tests.Services.Remote;

public sealed class RemoteCommandTests
{
    [Fact]
    public void Every_word_is_one_single_quoted_word_for_the_server_s_shell()
    {
        var command = RemoteCommand.Exec("traika-cli", "run", "--cwd", "/home/traika/projects/it's here; rm -rf ~");

        Assert.Equal("exec 'traika-cli' 'run' '--cwd' '/home/traika/projects/it'\\''s here; rm -rf ~'",
            command.Text);
    }

    [Fact]
    public void A_reporting_command_runs_in_sh_and_ends_its_output_with_its_exit_code()
    {
        var command = RemoteCommand.Reporting("id", "-un");

        Assert.Equal("exec sh -c ''\\''id'\\'' '\\''-un'\\''; echo traika-exit:$?'", command.Text);
    }

    [Fact]
    public void A_server_s_command_goes_to_its_folder_then_env_sets_its_variables_before_the_program()
    {
        var spec = new Domain.Processes.ProcessStartSpec("/home/traika/.local/lib/traika/current/traika-cli",
            ["install", "--agent", "claude", "--method", "own"],
            new Dictionary<string, string?>
                { ["PATH"] = "/home/traika/.local/bin:/usr/bin", ["AGY_CLI_DISABLE_AUTO_UPDATE"] = "true", ["NVIM"] = null },
            "/home/traika");

        Assert.Equal(
            "cd '/home/traika' && exec env 'AGY_CLI_DISABLE_AUTO_UPDATE=true' '-u' 'NVIM' " +
            "'PATH=/home/traika/.local/bin:/usr/bin' '/home/traika/.local/lib/traika/current/traika-cli' " +
            "'install' '--agent' 'claude' '--method' 'own'",
            RemoteCommand.Of(spec).Text);
        Assert.Equal("exec '/usr/bin/true'", RemoteCommand.Of(Domain.Processes.ProcessStartSpec.Of("/usr/bin/true")).Text);
    }

    [Fact]
    public void A_server_s_command_needs_an_absolute_program_and_real_variable_names()
    {
        Assert.Throws<ArgumentException>(() =>
            RemoteCommand.Of(Domain.Processes.ProcessStartSpec.Of("traika-cli", "install")));
        Assert.Throws<ArgumentException>(() => RemoteCommand.Of(new Domain.Processes.ProcessStartSpec("/usr/bin/true", [],
            new Dictionary<string, string?> { ["A=B"] = "x" }, null)));
    }

    [Fact]
    public void A_command_needs_a_program()
    {
        Assert.Throws<ArgumentException>(() => RemoteCommand.Exec());
        Assert.Throws<ArgumentException>(() => RemoteCommand.Reporting());
    }
}
