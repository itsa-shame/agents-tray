using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class UploadCommandTests
{
    private static readonly string Hash = new('a', 64);

    [Fact]
    public void The_command_is_the_upload_script_with_the_archive_s_size_hash_build_and_folder()
    {
        var command = UploadCommand.For(41_943_040, Hash, "0.10.0+ea8f066", "agents-toolkit-server-0.10.0-linux-x64");

        Assert.Equal("exec sh -c " + ShellQuote.Posix(ScriptSource.Text("upload")) + " agents-toolkit-upload 41943040 " +
                     Hash + " '0.10.0+ea8f066' 'agents-toolkit-server-0.10.0-linux-x64'", command.Text);
    }

    [Theory]
    [InlineData("current")]
    [InlineData("jobs")]
    [InlineData("../x")]
    [InlineData(".hidden")]
    [InlineData("a b")]
    public void A_build_the_server_s_folders_must_not_be_named_after_is_refused(string build)
    {
        Assert.Throws<ArgumentException>(() => UploadCommand.For(1, Hash, build, "folder"));
    }

    [Fact]
    public void A_hash_that_is_not_a_sha256_is_refused()
    {
        Assert.Throws<ArgumentException>(() => UploadCommand.For(1, "abc", "0.10.0", "folder"));
    }
}
