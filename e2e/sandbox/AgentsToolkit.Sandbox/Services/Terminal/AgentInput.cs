using System.Text;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Clients.Hub;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Terminal;

/// <summary>
///     The input line of an emulated agent's session, where its terminal can be typed into: a paste shows on the screen
///     and goes into the hub's <c>input</c> sink (<c>pid</c>, <c>text</c>); an Enter, which the tray types only for an
///     agent that may send its prompt, goes there as <c>{"enter": true}</c>. While the folder holds <see cref="QuestionFile" />, the agent asks a question
///     before its input, as the real ones ask whether to trust a folder: what is typed then is swallowed.
/// </summary>
public sealed class AgentInput(HubClient hub, ILogger logger)
{
    public const string Sink = "input";
    public const string QuestionFile = ".sandbox-question";

    /// <summary>Reads on a thread of its own until the terminal goes; nothing where there is none.</summary>
    public void Start()
    {
        IAgentConsole? console;
        try
        {
            console = OperatingSystem.IsWindows() ? WindowsAgentConsole.Open() : UnixAgentConsole.Open();
        }
        catch (IOException error)
        {
            logger.LogDebug(error, "No terminal to read from");
            return;
        }

        if (console is null) return;

        new Thread(() => Read(console)) { IsBackground = true, Name = "input" }.Start();
    }

    private void Read(IAgentConsole console)
    {
        var question = Path.Combine(Environment.CurrentDirectory, QuestionFile);
        var reader = new PasteReader();
        console.Write(File.Exists(question) ? "Do you trust the files in this folder?\r\n" : "> ");
        try
        {
            while (console.Read() is { Length: > 0 } read)
            {
                if (File.Exists(question)) continue;

                var (pastes, enter) = reader.Take(read);
                foreach (var text in pastes)
                {
                    console.Write(text.Replace("\n", "\r\n", StringComparison.Ordinal));
                    Tell(new JsonObject { ["pid"] = Environment.ProcessId, ["text"] = text });
                }

                if (enter) Tell(new JsonObject { ["pid"] = Environment.ProcessId, ["enter"] = true });
            }
        }
        catch (Exception error) when (error is IOException or HttpRequestException)
        {
            logger.LogDebug(error, "The input ended");
        }
    }

    private void Tell(JsonObject record)
    {
        hub.SinkAsync(Sink, record).GetAwaiter().GetResult();
    }
}
