using AgentsTray.Core.Platform;

namespace AgentsTray.Backend;

/// <summary>
///     How a backend opens: the OS it serves, where the CLI that terminals run lives, and whether it serves made-up data
///     (a screenshot run: nothing read from the machine, nothing saved).
/// </summary>
public sealed record BackendOptions(HostOs Os, string CliPath, bool Demo = false);
