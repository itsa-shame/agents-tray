using System.Globalization;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Memory.Servers;

/// <summary>
///     The store's Linux build sent to a server as its service user (docs/shared-memory/PLAN.md, decision 2), the way
///     the server part's own archive goes: the command is <c>memory-upload.sh</c> as one <c>sh -c</c> argument with the
///     archive's size, SHA-256 and file name; stdin is the archive. The server reads exactly that many bytes, checks the
///     hash and keeps the file in a folder of the service user, whose path it prints (<see cref="StagedPrefix" />);
///     the server part unpacks it from there, checking the pinned hash once more.
/// </summary>
public static partial class MemoryUploadCommand
{
    /// <summary>How the script's line that names the folder with the archive starts.</summary>
    public const string StagedPrefix = "agents-toolkit-staged:";

    private const string ArgumentZero = "agents-toolkit-memory-upload";

    public static RemoteCommand For(MemoryArchive archive)
    {
        if (!NamePattern().IsMatch(archive.FileName))
            throw new ArgumentException($"Not an archive's file name: {archive.FileName}", nameof(archive));

        return new RemoteCommand("exec sh -c " + ShellQuote.Posix(ScriptSource.Text("memory-upload")) + " " +
                                 ArgumentZero + " " + archive.Bytes.ToString(CultureInfo.InvariantCulture) + " " +
                                 archive.Sha256 + " " + ShellQuote.Posix(archive.FileName));
    }

    /// <summary>The folder the script kept the archive in, from its output; null when it named none.</summary>
    public static string? StagedFolder(IEnumerable<string> lines)
    {
        return lines.Select(line => line.Trim())
            .LastOrDefault(line => line.StartsWith(StagedPrefix, StringComparison.Ordinal))?[StagedPrefix.Length..];
    }

    [GeneratedRegex(@"\A[0-9A-Za-z][0-9A-Za-z._-]{0,99}\z")]
    private static partial Regex NamePattern();
}
