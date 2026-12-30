namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     The names of a server's install: the dedicated user, its install folder and CLI, the root helper. A server set up
///     until 0.13.0, when the app was Agents Tray, keeps its old ones: its user owns the agents' sign-ins and the copies,
///     and only root could rename it. Its stored login tells which they are.
/// </summary>
public sealed record ServerNames
{
    /// <summary>The user that owns the server part and runs the agents; the other names are made of it.</summary>
    public string User { get; }

    /// <summary>The CLI, by the path ssh's command runs it at in the user's home.</summary>
    public string Cli => $".local/lib/{User}/current/{User}-cli";

    /// <summary>The root helper by its fixed path, which the user's one sudoers rule allows.</summary>
    public string HelperPath => $"/usr/local/lib/{User}-remote/{User}-remote";

    public static readonly ServerNames Current = new("agents-toolkit");

    public static readonly ServerNames Old = new("agents-tray");

    private ServerNames(string user)
    {
        User = user;
    }

    /// <summary>The names of the server a user's login reaches.</summary>
    public static ServerNames Of(string? user)
    {
        return user == Old.User ? Old : Current;
    }

    /// <summary>A setup's script for a server of these names. What it prints for the tray stays as it is.</summary>
    public string Script(string text)
    {
        return this == Current
            ? text
            : text.Replace("AT_USER=" + Current.User, "AT_USER=" + User, StringComparison.Ordinal)
                .Replace(Current.User + "-remote", User + "-remote", StringComparison.Ordinal)
                .Replace(".local/lib/" + Current.User, ".local/lib/" + User, StringComparison.Ordinal)
                .Replace(".local/share/AgentsToolkit", ".local/share/AgentsTray", StringComparison.Ordinal);
    }

    /// <summary>The CLI of the install under <paramref name="home" /> by the path that outlives an update; null: none there.</summary>
    public static string? CliIn(string home)
    {
        return new[] { Current, Old }.Select(names => Path.Combine(home, names.Cli)).FirstOrDefault(File.Exists);
    }
}
