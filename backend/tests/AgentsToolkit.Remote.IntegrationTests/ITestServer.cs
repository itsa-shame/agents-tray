namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A server the setup tests drive through the backend's API and look at as root: a container
///     (<see cref="SetupServer" />) or a real machine (<see cref="RealServer" />).
/// </summary>
internal interface ITestServer
{
    string Address { get; }

    int Port { get; }

    /// <summary>A shell script run as root on the server; its stdout, or a failure with what it said.</summary>
    Task<string> RunAsync(string script);

    /// <summary>Whether a shell test succeeds on the server (as root).</summary>
    Task<bool> HoldsAsync(string test);

    /// <summary>
    ///     Waits until the root helper's last job has ended: it removes its files 20 s after its status, so the step that
    ///     followed it had time to read it.
    /// </summary>
    Task<bool> JobsEndedAsync();
}

internal static class TestServers
{
    /// <summary>Polls until <c>/run/agents-toolkit-remote</c> is gone, up to a minute.</summary>
    public static async Task<bool> JobsEndedAsync(ITestServer server)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            if (await server.HoldsAsync("! test -e /run/agents-toolkit-remote")) return true;

            await Task.Delay(1000);
        }

        return false;
    }
}
