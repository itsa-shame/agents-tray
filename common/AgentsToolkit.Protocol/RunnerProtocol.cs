namespace AgentsToolkit.Protocol;

/// <summary>
///     The protocol between the backend and the CLI's <c>run</c> (the runner: the process that starts an agent in its
///     terminal and waits for it), over the backend's own channel. The runner connects while its agent runs and says
///     <see cref="Attach" /> first; the open connection is how the backend knows it runs (the system closes it when the
///     runner ends, however it ends). The backend then asks the runner to <see cref="Focus" /> or <see cref="Stop" /> its
///     session. A runner never starts a backend and never asks one to exit: without one it tries again every
///     <see cref="RetryEvery" />. Described in <c>docs/protocol/runner.md</c>.
/// </summary>
public static class RunnerProtocol
{
    /// <summary>Raised on any change of a method's name, parameters or result; the backend refuses other versions.</summary>
    public const int Version = 1;

    // The runner's first message; its answer is a RunnerWelcome.
    public const string Attach = "runner.attach";

    // The runner's last request, once its agent ended: {exitCode, stopped}, answered with null. On macOS the backend then
    // closes the runner's Terminal window when the run ended with 0 (Terminal's default profile keeps it).
    public const string End = "runner.end";

    // The backend's requests.
    public const string Focus = "runner.focus";
    public const string Stop = "runner.stop";

    /// <summary>One attempt to paste a prompt into the agent's input, with Enter only when the call says so.</summary>
    public const string Type = "runner.type";

    /// <summary>What a runner can do on its system, in <c>RunnerAttach.Can</c>: the methods it serves.</summary>
    public const string CanFocus = "focus";

    public const string CanStop = "stop";

    public const string CanType = "type";

    /// <summary>How often a runner tries the backend's channel while it has no connection.</summary>
    public static readonly TimeSpan RetryEvery = TimeSpan.FromSeconds(2);

    /// <summary>How long a runner waits before it tries a backend again that refused its attach (another version).</summary>
    public static readonly TimeSpan RetryRefusedEvery = TimeSpan.FromSeconds(30);

    /// <summary>How long an ending runner waits for the backend's answer to <see cref="End" />.</summary>
    public static readonly TimeSpan EndTimeout = TimeSpan.FromSeconds(1);
}
