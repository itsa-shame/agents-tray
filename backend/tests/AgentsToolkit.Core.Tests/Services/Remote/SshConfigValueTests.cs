using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote.Config;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class SshConfigValueTests
{
    [Theory]
    [InlineData("/home/user/.ssh/id", true, "/home/user/.ssh/id")]
    [InlineData("/home/user/my keys/id", true, "\"/home/user/my keys/id\"")]
    [InlineData("/home/user/#keys/id", true, "\"/home/user/#keys/id\"")]
    [InlineData("/home/user/o'neil/id", true, "\"/home/user/o'neil/id\"")]
    [InlineData("/home/user/100%/id", true, "/home/user/100%%/id")]
    [InlineData("/home/user/100%/config", false, "/home/user/100%/config")]
    [InlineData("~/.ssh/config", false, "~/.ssh/config")]
    public void A_value_is_quoted_when_it_must_be_and_its_percent_signs_doubled_where_ssh_expands_them(string value,
        bool tokens, string expected)
    {
        Assert.Equal(expected, SshConfigValue.Of(value, tokens));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/home/user/a\"b")]
    [InlineData("/home/user/a\\b")]
    [InlineData("/home/user/${HOME}")]
    [InlineData("/home/user/a\nb")]
    public void A_value_the_parser_would_read_otherwise_cannot_be_written(string value)
    {
        Assert.Null(SshConfigValue.Of(value, true));
    }

    [Fact]
    public void A_windows_path_gets_forward_slashes_and_a_unix_one_keeps_its_backslash_refused()
    {
        Assert.Equal("C:/Users/user/.ssh/id", SshConfigValue.Path(@"C:\Users\user\.ssh\id", HostOs.Windows, true));
        Assert.Null(SshConfigValue.Path(@"/home/user/a\b", HostOs.Linux, true));
    }
}
