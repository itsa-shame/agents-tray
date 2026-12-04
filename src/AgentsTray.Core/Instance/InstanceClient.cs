using AgentsTray.Core.Instance.Protocol;
using AgentsTray.Core.Instance.Transports;
using AgentsTray.Domain.Launch;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Instance;

/// <summary>
///     The end of the instance channel that is not the app: a second start passing on --show or --exit, and the CLI
///     asking the running app for a launch's settings, so that a launch from the tray does not open the database on its
///     way to the agent.
/// </summary>
public sealed class InstanceClient(IInstanceTransport transport)
{
    /// <summary>How long the CLI waits for the app's answer before it reads the database itself.</summary>
    public static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Tells the running app something; false when none listens.</summary>
    public bool Signal(InstanceMessage message)
    {
        using var connection = transport.Connect();
        if (connection is null) return false;

        try
        {
            // Written synchronously: a head's UI thread calls this before its UI runs.
            InstanceProtocol.WriteLine(connection, InstanceProtocol.Encode(message));
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>
    ///     The running app's settings for a launch; null when no app listens, it cannot answer yet or is of a version that
    ///     does not, or its answer did not come within <see cref="AnswerTimeout" /> or was not usable (those two logged).
    /// </summary>
    public async Task<LaunchSettings?> AskAsync(LaunchQuery query, ILogger logger,
        CancellationToken cancellationToken = default)
    {
        await using var connection = transport.Connect();
        if (connection is null) return null;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(AnswerTimeout);
        string? line;
        try
        {
            await InstanceProtocol.WriteLineAsync(connection, InstanceProtocol.Encode(query), timeout.Token);
            line = await InstanceProtocol.ReadLineAsync(connection, InstanceProtocol.MaxAnswerBytes, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("settings: the tray app did not answer within {Seconds} s; reading the database",
                AnswerTimeout.TotalSeconds);
            return null;
        }
        catch (IOException error)
        {
            logger.LogWarning("settings: the tray app hung up ({Message}); reading the database", error.Message);
            return null;
        }

        var answer = line is null ? LaunchAnswer.Bad("too long") : LaunchWire.DecodeAnswer(line, query);
        if (answer.Problem is { } problem)
            logger.LogWarning("settings: the tray app's answer is not usable ({Problem}); reading the database",
                problem);

        return answer.Settings;
    }
}
