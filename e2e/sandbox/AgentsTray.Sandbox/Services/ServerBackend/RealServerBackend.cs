using System.Text;
using System.Text.Json.Nodes;
using AgentsTray.Sandbox.Services.ServerSetup;
using AgentsTray.Sandbox.Services.ServerSide;

namespace AgentsTray.Sandbox.Services.ServerBackend;

/// <summary>
///     The relay of a fake server as a real server runs it: this build's CLI by the path <c>current</c> gives it,
///     <c>relay</c>, with the server's environment, so it starts (or reaches) the real <c>agents-tray-backend --server</c>
///     on the fake home. One thing is played on the way: the build of the server part there
///     (<see cref="ServerSession.HelloBuild" />: a scenario's <c>build</c>, or an older tray's part a test left in the
///     state) replaces the build in the backend's welcome, as a server part of another build would answer (the tray then
///     asks for an update). After an upload it is this build, and the welcome stays as the backend wrote it.
/// </summary>
public sealed class RealServerBackend : IServerBackend
{
    public Task<int> RelayAsync(ServerSession session)
    {
        var server = session.Server;
        var environment = ServerEnvironment.For(server, session.Settings.HostName, session.Settings.Port, false);
        var build = session.HelloBuild();
        return ServerProcess.RunAsync(session, ServerPart.CurrentCli(server), ["relay"], environment, server.Home,
            build is null ? null : (from, to, cancel) => CopyRewritingAsync(from, to, build, cancel));
    }

    /// <summary>The backend's lines to the session, the welcome's build replaced; the rest as it is, each line flushed.</summary>
    public static async Task CopyRewritingAsync(Stream from, Stream to, string build, CancellationToken cancel)
    {
        using var reader = new StreamReader(from, new UTF8Encoding(false));
        var welcomed = false;
        try
        {
            while (await reader.ReadLineAsync(cancel) is { } line)
            {
                var sent = welcomed ? line : Rewritten(line, build, out welcomed);
                await to.WriteAsync(Encoding.UTF8.GetBytes(sent + "\n"), cancel);
                await to.FlushAsync(cancel);
            }
        }
        catch (Exception error) when (error is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // The relay or the session ended.
        }
    }

    /// <summary>A welcome (a result with protocol, info and state) with its build replaced; any other line as it is.</summary>
    public static string Rewritten(string line, string build, out bool welcome)
    {
        welcome = false;
        try
        {
            if (JsonNode.Parse(line) is not JsonObject message || message["result"] is not JsonObject result ||
                result["protocol"] is null || result["info"] is null)
                return line;

            result["build"] = build;
            welcome = true;
            return message.ToJsonString();
        }
        catch (System.Text.Json.JsonException)
        {
            return line;
        }
    }
}
