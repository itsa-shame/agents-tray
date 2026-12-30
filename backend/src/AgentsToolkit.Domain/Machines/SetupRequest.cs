using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Machines;

/// <summary>What the Add machine form asks of a setup, beyond the login its session holds.</summary>
/// <param name="Name">The machine's name in the tray (trimmed, at most <see cref="Config.Machines.Machine.MaxNameLength" />).</param>
/// <param name="PublicKey">The <c>.pub</c> file to authorize for the service user (<c>machines.publicKeys</c>).</param>
/// <param name="Agents">The agents' CLIs to install, each by its vendor's installer.</param>
/// <param name="AgentsSudo">
///     The agents may use sudo without a password (root), beside the helper's packages: true only when asked (null, as
///     an older client sends it, and false: no).
/// </param>
public sealed record SetupRequest(string Name, string PublicKey, IReadOnlyList<AgentKind> Agents, bool? AgentsSudo = null);
