using System.Diagnostics;
using System.Runtime.Versioning;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>A local runner of a server's session, running in a pseudo console; what was typed into it last.</summary>
[SupportedOSPlatform("windows")]
internal sealed class LocalTerminal(SessionDriver driver, PseudoConsole console, string launch) : IAsyncDisposable
{
    public SessionDriver Driver => driver;

    public PseudoConsole Console => console;

    public string Launch => launch;

    public string? Typed { get; private set; }

    public ValueTask DisposeAsync()
    {
        console.Dispose();
        return ValueTask.CompletedTask;
    }

    /// <summary>A line typed here, read back from the server's tmux screen.</summary>
    public async Task TypeAsync(string line)
    {
        console.Type(line + "\r");
        Typed = line;
        var until = DateTime.UtcNow.AddSeconds(30);
        while (!(await driver.ScreenAsync(launch)).Contains("you said: " + line, StringComparison.Ordinal))
        {
            if (DateTime.UtcNow > until) throw new TimeoutException("the server's screen did not show " + line);

            await Task.Delay(200);
        }

        Assert.True(await console.WaitForAsync("you said: " + line, TimeSpan.FromSeconds(10)), console.Text);
    }

    /// <summary>The runner's ssh killed, as when the connection drops.</summary>
    public void KillSsh()
    {
        var runner = driver.Backend.Runners.FindRemote(driver.Machine.Id, launch, null)
                     ?? throw new InvalidOperationException($"no local runner shows session {launch}");
        using var ssh = Process.GetProcessById(runner.Info.AgentPid);
        ssh.Kill();
    }
}
