using System.Text;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.StatusLine.Abstractions;
using AgentsToolkit.Core.Services.StatusLine.Editors;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.StatusLine;

/// <summary>The status lines of this machine's agents; the records go to the app's data folder.</summary>
public sealed class StatusLineService(IAgentsService agents, AppPaths paths) : IStatusLineService
{
    private const int MaxInputBytes = 1 << 20;

    public IReadOnlyList<AgentKind> Agents { get; } =
        agents.All.Where(agent => agent.StatusLine is not null).Select(agent => agent.Kind).ToList();

    public StatusLineFile FileOf(AgentKind agent, TrayCli cli)
    {
        return StatusLineOf(agent).FileFor(cli);
    }

    public void Save(AgentKind agent, Stream input, ILogger logger)
    {
        var line = StatusLineOf(agent);
        try
        {
            var json = ReadLimited(input);
            if (!line.Save(json, paths))
                logger.LogError("The {Agent} status-line input ({Length} chars) is not JSON or {Unusable}", line.Name,
                    json.Length, line.Unusable);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
                                          or InvalidOperationException)
        {
            logger.LogError(error, "Could not save the {Agent} status-line record", line.Name);
        }
    }

    private IAgentStatusLine StatusLineOf(AgentKind agent)
    {
        return agents.Find(agent).StatusLine
               ?? throw new ArgumentException($"{AgentKinds.DisplayName(agent)} has no status line.", nameof(agent));
    }

    private static string ReadLimited(Stream input)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = input.Read(chunk, 0, chunk.Length)) > 0)
        {
            if (buffer.Length + read > MaxInputBytes)
                throw new ArgumentException("The status-line input is larger than 1 MB.");

            buffer.Write(chunk, 0, read);
        }

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }
}