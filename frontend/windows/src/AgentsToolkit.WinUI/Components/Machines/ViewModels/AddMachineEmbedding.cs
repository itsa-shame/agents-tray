using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     Add machine's steps inside another flow (the Add subscription window, docs/remote-agents/ui.md): the host draws
///     the step header, Back on the first step leaves the steps, a set-up server goes on with Next, and the agent the
///     flow is for stays ticked.
/// </summary>
/// <param name="RequiredAgent">The agent the new server must get: ticked, and cannot be unticked.</param>
/// <param name="Leave">Back on the Server step: the host's step before it.</param>
/// <param name="Continue">Next once the server is set up: the server as it was stored.</param>
public sealed record AddMachineEmbedding(AgentKind RequiredAgent, Action Leave, Action<Machine> Continue);
