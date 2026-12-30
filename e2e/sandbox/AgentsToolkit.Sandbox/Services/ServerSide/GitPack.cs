using System.Text.Json.Nodes;

namespace AgentsToolkit.Sandbox.Services.ServerSide;

/// <summary>
///     Git's transport on a fake server: the pack programs a push or fetch over ssh runs there (<c>git-receive-pack
///     '&lt;path&gt;'</c>, <c>git-upload-pack '&lt;path&gt;'</c>, or <c>git -c … receive-pack '&lt;path&gt;'</c> as the
///     exchange asks), run as real git on the fake home's copy, so the history exchange moves real objects and refs.
/// </summary>
public static class GitPack
{
    /// <summary>The git arguments of a pack command; null when the words are not one.</summary>
    public static IReadOnlyList<string>? Arguments(IReadOnlyList<string> words)
    {
        return words.ToArray() switch
        {
            ["git-receive-pack" or "git-upload-pack", var path] => [words[0][4..], path],
            ["git", .. var rest] when rest.Length >= 2 && rest[^2] is "receive-pack" or "upload-pack" &&
                                      rest.SkipLast(2).All(word => word == "-c" || word.Contains('=')) => rest,
            _ => null
        };
    }

    public static async Task<int> RunAsync(ServerSession session, IReadOnlyList<string> arguments)
    {
        var git = session.Scenario.Git ?? "git";
        var path = session.Server.OnDisk(arguments[^1]);
        session.Record("git", new JsonObject { ["command"] = arguments[^2], ["path"] = arguments[^1] });
        var environment = ServerEnvironment.For(session.Server, session.Settings.HostName, session.Settings.Port, false);
        return await ServerProcess.RunAsync(session, git, [.. arguments.SkipLast(1), path], environment, session.Server.Home);
    }
}
