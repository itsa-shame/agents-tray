namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     A failure a command ends with. <see cref="Command" /> logs the message as an error (the terminal shows the message,
///     the file also the cause's stack) and returns <see cref="ExitCode" />.
/// </summary>
internal sealed class CommandFailure(string message, int exitCode = ExitCodes.Failed, Exception? cause = null)
    : Exception(message, cause)
{
    public int ExitCode { get; } = exitCode;
}
