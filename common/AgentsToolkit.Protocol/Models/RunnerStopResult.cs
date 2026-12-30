namespace AgentsToolkit.Protocol.Models;

/// <summary>
///     What a runner did for <see cref="RunnerProtocol.Stop" />: the session's process ended, and <paramref name="Ended" />
///     of the <paramref name="Started" /> other processes of the session (everything the runner's agent started, orphans
///     included).
/// </summary>
public sealed record RunnerStopResult(int Ended, int Started);
