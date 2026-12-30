using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.ServerSide;

namespace AgentsToolkit.Sandbox.Services.ServerSetup;

/// <summary>
///     The server part's upload (Core's upload.sh) on a fake server: exactly N bytes of stdin, their SHA-256 checked
///     (<c>agents-toolkit-refused: damaged</c>, 92), the archive read for <c>&lt;folder&gt;/agents-toolkit-cli</c> and
///     <c>agents-toolkit-server</c>, then the build installed as <c>~/.local/lib/agents-toolkit/&lt;build&gt;</c> and made
///     <c>current</c> (<see cref="ServerPart" />); the old builds removed.
/// </summary>
public sealed class UploadPlayer(ServerSession session)
{
    public async Task<int> RunAsync(long size, string sha256, string build, string folder)
    {
        session.Record("upload", new JsonObject { ["build"] = build, ["bytes"] = size });
        var behaviour = session.Scenario.StepOf("upload");
        var archive = new MemoryStream();
        var buffer = new byte[81920];
        while (archive.Length < size)
        {
            var count = await session.Input.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, size - archive.Length)));
            if (count == 0) break;
            archive.Write(buffer, 0, count);
        }

        if (archive.Length != size || Convert.ToHexStringLower(SHA256.HashData(archive.ToArray())) != sha256)
        {
            session.Print("agents-toolkit-refused: damaged");
            session.Error("agents-toolkit: the archive was damaged in transit");
            return Exit(92);
        }

        session.Print("agents-toolkit-step: start");
        if (behaviour.DelayMs > 0) await Task.Delay(behaviour.DelayMs, session.Cut);
        if (behaviour.FailExit is { } failed)
        {
            session.Error(behaviour.FailError ?? "agents-toolkit: the upload failed");
            return Exit(failed);
        }

        archive.Position = 0;
        if (!Holds(archive, folder))
        {
            session.Error($"agents-toolkit: the archive holds no {folder}/agents-toolkit-cli");
            return Exit(1);
        }

        ServerPart.Install(session.Server, session.Scenario, build);
        session.Update(state => state with { Build = build });
        session.Print($"build {build} is current");
        return Exit(0);
    }

    private static bool Holds(Stream archive, string folder)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        using (var gzip = new GZipStream(archive, CompressionMode.Decompress, true))
        using (var tar = new TarReader(gzip))
        {
            while (tar.GetNextEntry() is { } entry) names.Add(entry.Name.StartsWith("./", StringComparison.Ordinal) ? entry.Name[2..] : entry.Name);
        }

        return names.Contains(folder + "/agents-toolkit-cli") && names.Contains(folder + "/agents-toolkit-server");
    }

    private int Exit(int code)
    {
        session.Print("agents-toolkit-exit:" + code.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return code;
    }
}
