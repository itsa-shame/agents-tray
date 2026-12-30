using AgentsToolkit.Core.Services.ServerSetup.Steps;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class StepParameterTests
{
    [Theory]
    [InlineData("owner", "0123456789abcdef0123456789abcdef")]
    [InlineData("job_token", "0123456789abcdef")]
    [InlineData("key", "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAILl user@workstation")]
    [InlineData("key", "ssh-rsa AAAAB3Nza==")]
    [InlineData("command", "codex")]
    [InlineData("url", "https://claude.ai/install.sh")]
    [InlineData("runner", "bash")]
    public void A_value_its_pattern_allows_is_quoted_into_the_preamble(string name, string value)
    {
        var parameter = new StepParameter(name, value);

        Assert.Equal($"{name}='{value}'", parameter.Line);
    }

    [Theory]
    [InlineData("owner", "0123456789ABCDEF0123456789ABCDEF")]
    [InlineData("owner", "x'; rm -rf / #")]
    [InlineData("job_token", "0123")]
    [InlineData("key", "ssh-ed25519 AAAA\nsecond line")]
    [InlineData("key", "ssh-ed25519 AA'AA")]
    [InlineData("command", "rm")]
    [InlineData("url", "http://claude.ai/install.sh")]
    [InlineData("url", "https://claude.ai/install.sh?x=$(id)")]
    [InlineData("url", "https://claude.ai/a b")]
    [InlineData("runner", "python3")]
    [InlineData("PATH", "/tmp")]
    public void A_name_or_value_no_script_takes_is_refused(string name, string value)
    {
        Assert.Throws<ArgumentException>(() => new StepParameter(name, value));
    }

    [Fact]
    public void A_key_comment_with_quotes_stays_one_quoted_word()
    {
        var parameter = StepParameter.Key("ssh-ed25519 AAAA it's mine");

        Assert.Equal("key='ssh-ed25519 AAAA it'\\''s mine'", parameter.Line);
    }
}
