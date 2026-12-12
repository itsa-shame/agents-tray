using AgentsTray.Protocol;

namespace AgentsTray.BackendHost;

/// <summary>The backend's switches.</summary>
/// <param name="CliPath">--cli &lt;path&gt;: the CLI terminals run; by default the one beside this executable.</param>
/// <param name="InstanceDir">--instance &lt;folder&gt;: the folder of the lock and the channel; by default the data folder's.</param>
/// <param name="Demo">--demo: made-up data for screenshots, nothing read from the machine, nothing saved.</param>
/// <param name="Server">
///     --server: a server's backend (docs/protocol/relay.md), started by the CLI's <c>relay</c>: no desktop parts, a key
///     file, alive while a client or a runner is attached, a clean stop on SIGTERM.
/// </param>
public sealed record HostOptions(string? CliPath, string? InstanceDir, bool Demo, bool Server = false)
{
    public const string CliSwitch = "--cli";
    public const string InstanceSwitch = "--instance";
    public const string DemoSwitch = "--demo";
    public const string ServerSwitch = BackendProtocol.ServerSwitch;

    public static HostOptions Parse(IReadOnlyList<string> args)
    {
        string? ValueAfter(string name)
        {
            for (var i = 0; i < args.Count - 1; i++)
                if (args[i] == name)
                    return Path.GetFullPath(args[i + 1]);

            return null;
        }

        return new HostOptions(ValueAfter(CliSwitch), ValueAfter(InstanceSwitch), args.Contains(DemoSwitch),
            args.Contains(ServerSwitch));
    }
}
