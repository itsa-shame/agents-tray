using AgentsTray.Domain.Processes;

namespace AgentsTray.Domain.Launch;

/// <summary>
///     What a backend would run in a terminal for a sign-in, <c>claude setup-token</c> or a CLI's install, switch or
///     uninstall, without opening one: the command (<see cref="Spec" />: absolute paths, the variables it needs, the
///     folder), or why there is none (<see cref="Refusal" />: an outcome other than started). A server's backend answers
///     it, and the local backend runs it in a local terminal through <c>ssh -t</c> (docs/remote-agents/PLAN.md, Launching).
/// </summary>
public sealed record LaunchCommand(ProcessStartSpec? Spec = null, LaunchOutcome? Refusal = null)
{
    public static LaunchCommand Of(ProcessStartSpec spec)
    {
        return new LaunchCommand(spec);
    }

    public static LaunchCommand Refused(LaunchOutcome outcome)
    {
        return new LaunchCommand(null, outcome);
    }
}
