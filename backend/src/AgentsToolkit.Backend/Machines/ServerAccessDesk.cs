using AgentsToolkit.Backend.Toolkit;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     The question before an agent starts on a server: what the server could have of this computer's, and the answer
///     put into effect before the agent reads its settings there.
/// </summary>
internal sealed class ServerAccessDesk(ServerAccess access, AppState state, ToolkitHost toolkit)
{
    /// <summary>What in an argument or an address says that it holds a key.</summary>
    private static readonly string[] SecretWords = ["key", "token", "secret", "password", "auth", "bearer"];

    /// <summary>Null when there is nothing a server could have: nobody is asked.</summary>
    public ServerAccessOffer? Offer(string machineId)
    {
        var set = state.Config.SharedToolkit ? toolkit.Entries : [];
        var servers = set.Select(item => item.Item).OfType<PortableServer>()
            .Select(server => new OfferedServer(server.Name, HasSecrets(server)))
            .OrderBy(server => server.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var guides = set.Count(item => item.Key.Kind != ToolkitKind.Servers);
        var (memory, sessions) = (state.Config.SharedMemory, state.Config.AgentTokens.Allowed.Any);
        if (servers.Count == 0 && guides == 0 && !memory && !sessions) return null;

        var last = access.LastOf(machineId);
        return new ServerAccessOffer(machineId, servers, guides, memory, sessions, new ServerAccessAnswer(
            last.Servers.Where(name => servers.Any(server => server.Name == name)).ToList(),
            last.Guides && guides > 0, last.Memory && memory, last.AgentSessions && sessions));
    }

    /// <summary>The answer for a launch, and the toolkit's entries brought there or taken back before it goes on.</summary>
    public async Task GiveAsync(string machineId, string launch, ServerAccessAnswer answer)
    {
        var before = access.Of(machineId);
        access.Give(machineId, launch, answer);
        var now = access.Of(machineId);
        if (state.Config.SharedToolkit && (now.Guides != before.Guides ||
                                           !now.Servers.ToHashSet(StringComparer.Ordinal).SetEquals(before.Servers)))
            await toolkit.PassAsync().ConfigureAwait(false);
    }

    public void TakeBack(string machineId, string launch)
    {
        access.TakeBack(machineId, launch);
    }

    private static bool HasSecrets(PortableServer server)
    {
        return server.Environment.Count > 0 || server.Headers.Count > 0 ||
               server.Arguments.Append(server.Url).Any(text =>
                   SecretWords.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }
}
