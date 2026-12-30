using System.Text.Json;
using AgentsToolkit.Client;
using AgentsToolkit.Core.Instance.Protocol;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     <c>run</c>'s question to the running backend: what the launch reads from the settings in use. Null when no
///     backend runs (the CLI never starts one), when what listens on the channel is no backend (a server's part answers
///     the machine protocol only), when it does not answer within <see cref="AnswerTimeout" />, or when its answer is
///     not usable; the CLI reads the database then.
/// </summary>
public static class BackendLaunchSettings
{
    public static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(1);

    /// <param name="answerTimeout">How long the backend has for its answer; null = <see cref="AnswerTimeout" />.</param>
    public static async Task<LaunchSettings?> AskAsync(string backendDir, LaunchQuery query, ILogger logger,
        TimeSpan? answerTimeout = null)
    {
        var limit = answerTimeout ?? AnswerTimeout;
        using var timeout = new CancellationTokenSource(limit);
        var connector = new BackendConnector(new BackendClientOptions(backendDir, "agents-toolkit-cli"), logger);
        RpcConnection connection;
        try
        {
            (connection, _) = await connector.ConnectAsync(new RpcHandlers(), timeout.Token);
        }
        catch (BackendException error)
        {
            // Unavailable: nothing listens. Anything else: what listens refused the hello (a server's part).
            logger.LogDebug("settings: no backend to ask ({Message}); reading the database", error.Message);
            return null;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("settings: the backend did not answer within {Seconds} s; reading the database",
                limit.TotalSeconds);
            return null;
        }

        await using (connection)
        {
            JsonElement answer;
            try
            {
                answer = await connection.CallAsync<JsonElement>(BackendProtocol.LaunchSettings,
                    RpcArgs.Of("agent", query.Agent, "account", query.AccountId, "config", query.ConfigId), timeout.Token);
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("settings: the backend did not answer within {Seconds} s; reading the database",
                    limit.TotalSeconds);
                return null;
            }
            catch (BackendException error)
            {
                logger.LogWarning("settings: the backend could not answer ({Message}); reading the database",
                    error.Message);
                return null;
            }

            var decoded = LaunchWire.DecodeAnswer(answer.GetRawText(), query);
            if (decoded.Problem is { } problem)
                logger.LogWarning("settings: the backend's answer is not usable ({Problem}); reading the database",
                    problem);
            return decoded.Settings;
        }
    }
}
