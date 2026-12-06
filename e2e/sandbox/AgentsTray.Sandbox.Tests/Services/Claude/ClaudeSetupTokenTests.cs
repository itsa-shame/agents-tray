using AgentsTray.Sandbox.Clients.Net;
using AgentsTray.Sandbox.Services.Claude;

namespace AgentsTray.Sandbox.Tests.Services.Claude;

public class ClaudeSetupTokenTests
{
    [Fact]
    public async Task Nothing_pasted_after_the_prompt_cancels_and_sends_nothing()
    {
        using var terminal = new TerminalCapture();
        using var cloud = new Cloud(null);

        var exitCode = await new ClaudeSetupToken(cloud, new StringReader(""), terminal.Logger<ClaudeSetupToken>())
            .RunAsync();

        Assert.Equal(ClaudeSetupToken.Cancelled, exitCode);
        // The prompt keeps the cursor on its line; closed input ends that line, as Ctrl+D does.
        Assert.EndsWith("\n\nPaste code here if prompted > \n", terminal.Output);
        Assert.Contains("https://claude.ai/oauth/authorize?code=true&client_id=" + ClaudeSetupToken.ClientId, terminal.Output);
        Assert.Equal("Cancelled.\n", terminal.Errors);
    }
}
