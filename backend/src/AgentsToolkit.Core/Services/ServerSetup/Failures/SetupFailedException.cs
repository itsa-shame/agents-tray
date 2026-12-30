using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Failures;

/// <summary>A step or a probe that failed for a reason the run reports as its outcome (not a fault of the call).</summary>
public sealed class SetupFailedException(SetupFailure failure) : Exception($"{failure.Reason}: {failure.Detail}")
{
    public SetupFailure Failure { get; } = failure;

    public static SetupFailedException Of(SetupFailureReason reason, SetupStep? step, string detail)
    {
        return new SetupFailedException(new SetupFailure(reason, detail) { Step = step });
    }
}
