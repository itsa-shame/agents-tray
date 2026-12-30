namespace AgentsToolkit.ServerHost;

/// <summary>The server part's switches.</summary>
/// <param name="CliPath">--cli &lt;path&gt;: the CLI its status lines and terminal commands name; by default the install's.</param>
/// <param name="InstanceDir">--instance &lt;folder&gt;: the folder of the lock and the channel; by default the data folder's.</param>
public sealed record ServerOptions(string? CliPath, string? InstanceDir)
{
    public const string CliSwitch = "--cli";
    public const string InstanceSwitch = "--instance";

    public static ServerOptions Parse(IReadOnlyList<string> args)
    {
        string? ValueAfter(string name)
        {
            for (var i = 0; i < args.Count - 1; i++)
                if (args[i] == name)
                    return Path.GetFullPath(args[i + 1]);

            return null;
        }

        return new ServerOptions(ValueAfter(CliSwitch), ValueAfter(InstanceSwitch));
    }
}
