using System.Text;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class RootWrapperTests
{
    [Fact]
    public void The_command_is_the_fixed_wrapper_with_the_script_s_size_hash_and_mode()
    {
        var script = RootWrapper.Bytes("#!/bin/sh\necho hi\n");

        var root = RootWrapper.Command(script, true).Text;
        var user = RootWrapper.Command(script, false).Text;

        Assert.Equal("exec sh -c " + ShellQuote.Posix(ScriptSource.Text("wrapper")) + " agents-toolkit-wrapper " +
                     script.Length + " " + RootWrapper.Sha256(script) + " root", root);
        Assert.EndsWith(" user", user);
    }

    [Fact]
    public void Stdin_is_the_password_line_then_the_script_and_the_password_is_in_no_command()
    {
        var script = RootWrapper.Bytes("echo hi\n");
        const string password = "pa ss'wo\"rd $x \\ Пароль";

        var payload = RootWrapper.Payload(password, script);

        Assert.Equal(Encoding.UTF8.GetBytes(password + "\n").Concat(script), payload);
        Assert.DoesNotContain(password, RootWrapper.Command(script, true).Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_password_the_first_line_is_empty()
    {
        var payload = RootWrapper.Payload(null, [0x61]);

        Assert.Equal([(byte)'\n', 0x61], payload);
    }

    [Theory]
    [InlineData("two\nlines")]
    [InlineData("carriage\rreturn")]
    public void A_password_with_a_line_break_cannot_be_one_line(string password)
    {
        Assert.Throws<ArgumentException>(() => RootWrapper.Payload(password, []));
    }

    [Fact]
    public void A_script_s_bytes_are_utf8_with_lf_and_no_byte_order_mark()
    {
        var bytes = RootWrapper.Bytes("a\r\nb\n");

        Assert.Equal("a\nb\n"u8.ToArray(), bytes);
    }

    [Fact]
    public void The_wrapper_reads_one_line_then_exactly_the_script_and_never_passes_the_password_on_the_plain_way()
    {
        var wrapper = ScriptSource.Text("wrapper");

        Assert.Contains("IFS= read -r pw", wrapper);
        Assert.Contains("head -c \"$n\"", wrapper);
        Assert.Contains("sudo -k -S -p ''", wrapper);
        Assert.Contains("</dev/null", wrapper);
        Assert.DoesNotContain("sudo -S sh -s", wrapper);
    }

    /// <summary>
    ///     A terminated session (logind's terminate-user, a hang-up) ends the wrapper by a signal: its folder with the
    ///     step's script goes too, and no exit line is printed, so the tray takes the session for lost and follows the job.
    /// </summary>
    [Theory]
    [InlineData("HUP")]
    [InlineData("INT")]
    [InlineData("PIPE")]
    [InlineData("TERM")]
    public void A_signal_that_ends_the_wrapper_removes_its_folder_without_an_exit_line(string signal)
    {
        var line = ScriptSource.Text("wrapper").Split('\n').Single(item => item.EndsWith(" " + signal, StringComparison.Ordinal));

        Assert.StartsWith("trap 'trap - EXIT; rm -rf \"$d\"; exit ", line);
        Assert.DoesNotContain("agents-toolkit-exit", line);
    }
}
