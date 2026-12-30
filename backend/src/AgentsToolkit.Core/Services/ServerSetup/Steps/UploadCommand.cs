using System.Globalization;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.ServerSetup.Steps;

/// <summary>
///     The server part's archive sent as the service user (docs/remote-agents/PLAN.md, decision 23): the command is
///     <c>upload.sh</c> as one <c>sh -c</c> argument with the archive's size, SHA-256, the build it installs and the
///     folder inside the archive; stdin is the archive. The server reads exactly that many bytes, checks the hash,
///     unpacks into <c>~/.local/lib/agents-toolkit/&lt;build&gt;/</c> and makes it <c>current</c>.
/// </summary>
public static partial class UploadCommand
{
    private const string ArgumentZero = "agents-toolkit-upload";

    /// <param name="names">The server's names; null for the current ones.</param>
    /// <exception cref="ArgumentException">A build or folder name the server's paths must not take.</exception>
    public static RemoteCommand For(long size, string sha256, string build, string folder,
        ServerNames? names = null)
    {
        if (!IsName(build)) throw new ArgumentException($"Not a build a folder can be named after: {build}", nameof(build));
        if (!IsName(folder)) throw new ArgumentException($"Not an archive folder: {folder}", nameof(folder));
        if (!HashPattern().IsMatch(sha256)) throw new ArgumentException("Not a SHA-256.", nameof(sha256));

        return new RemoteCommand("exec sh -c " + 
                                 ShellQuote.Posix((names ?? ServerNames.Current).Script(ScriptSource.Text("upload"))) + " " + ArgumentZero +
                                 " " + size.ToString(CultureInfo.InvariantCulture) + " " + sha256 + " " +
                                 ShellQuote.Posix(build) + " " + ShellQuote.Posix(folder));
    }

    /// <summary>A name the server uses as a folder: what the root helper accepts as a build (<c>0.10.0+1a2b3c</c>).</summary>
    public static bool IsName(string name)
    {
        return NamePattern().IsMatch(name) && name is not ("current" or "incoming" or "jobs" or "dotfiles");
    }

    [GeneratedRegex(@"\A[0-9A-Za-z][0-9A-Za-z.+_-]{0,99}\z")]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"\A[0-9a-f]{64}\z")]
    private static partial Regex HashPattern();
}
