using AgentsToolkit.Core.Processes;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests;

/// <summary>Records the commands it is asked to run and answers from a script.</summary>
public sealed class FakeRunner(Func<ProcessStartSpec, string?, CommandResult> answer) : ICommandRunner
{
    public List<(ProcessStartSpec Spec, string? Input)> Calls { get; } = [];

    public CommandResult Run(ProcessStartSpec spec, string? input = null)
    {
        Calls.Add((spec, input));
        return answer(spec, input);
    }

    public static CommandResult Ok(string output = "")
    {
        return new CommandResult(0, output, "");
    }

    public static CommandResult Fail(int code = 1, string error = "failed")
    {
        return new CommandResult(code, "", error);
    }
}