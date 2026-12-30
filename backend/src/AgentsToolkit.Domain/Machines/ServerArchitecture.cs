namespace AgentsToolkit.Domain.Machines;

/// <summary>The server architectures the server part is built for (docs/remote-agents/PLAN.md, decision 2).</summary>
public enum ServerArchitecture
{
    /// <summary><c>uname -m</c> = x86_64.</summary>
    X64,

    /// <summary><c>uname -m</c> = aarch64.</summary>
    Arm64
}
