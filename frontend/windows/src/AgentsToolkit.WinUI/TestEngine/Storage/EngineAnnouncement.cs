using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.WinUI.TestEngine.Helpers;

namespace AgentsToolkit.WinUI.TestEngine.Storage;

/// <summary>
///     <c>engine.json</c> in the control folder: the protocol, the app's pid, the channel's address and the methods. The
///     client waits for the file, then connects to the address; it is replaced in one step, so it is never read half
///     written.
/// </summary>
public static class EngineAnnouncement
{
    public const string FileName = "engine.json";

    public static void Write(string controlDir, int protocol, string address, IEnumerable<string> methods)
    {
        var announcement = new
        {
            protocol,
            pid = Environment.ProcessId,
            address,
            methods = methods.Order(StringComparer.Ordinal).ToArray()
        };
        SharedFile.WriteAllTextAtomic(Path.Combine(controlDir, FileName),
            JsonSerializer.Serialize(announcement, RpcJson.Options));
    }
}
