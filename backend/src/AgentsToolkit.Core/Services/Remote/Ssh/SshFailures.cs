using System.Globalization;
using AgentsToolkit.Core.Services.Remote.Models;

namespace AgentsToolkit.Core.Services.Remote.Ssh;

/// <summary>
///     Why an <c>ssh</c> ended without getting through: its exit code (255 for its own failures, 127 when the server's
///     shell did not find the command) and OpenSSH's messages on stderr, which are the same on every OS.
/// </summary>
public static class SshFailures
{
    /// <summary>ssh's exit code for its own failures (connection, host key, authentication).</summary>
    public const int SshError = 255;

    /// <summary>The server's shell found no such command.</summary>
    public const int CommandNotFound = 127;

    private const int DetailLines = 3;

    private const int MaxDetailLength = 400;

    private static readonly string[] Unreachable =
    [
        "Could not resolve hostname", "Connection refused", "Connection timed out", "timed out", "No route to host",
        "Network is unreachable", "Connection reset", "Connection closed by", "kex_exchange_identification"
    ];

    /// <summary>What a server's shell says when the command is not there.</summary>
    private static readonly string[] NotFound = [": No such file or directory", ": command not found", ": not found"];

    private static readonly string[] Refused =
        ["Permission denied", "Too many authentication failures", "Authentication failed"];

    public static SshFailure Classify(int exitCode, string errors)
    {
        var detail = Detail(exitCode, errors);
        // The shell's own words count too: the Windows client sometimes crashes at exit and loses the 127.
        if (exitCode == CommandNotFound || (exitCode != SshError && NotFound.Any(text => Has(errors, text))))
            return new SshFailure(SshFailureKind.RemoteCommandMissing, detail);
        if (Has(errors, "REMOTE HOST IDENTIFICATION HAS CHANGED"))
            return new SshFailure(SshFailureKind.HostKeyChanged, detail);
        if (Has(errors, "Host key verification failed") || Has(errors, "host key is known"))
            return new SshFailure(SshFailureKind.HostKeyUnknown, detail);
        if (Refused.Any(text => Has(errors, text))) return new SshFailure(SshFailureKind.AuthenticationFailed, detail);
        if (Unreachable.Any(text => Has(errors, text))) return new SshFailure(SshFailureKind.Unreachable, detail);

        return new SshFailure(SshFailureKind.Failed, detail);
    }

    /// <summary>ssh's last lines, joined; its exit code when it said nothing.</summary>
    private static string Detail(int exitCode, string errors)
    {
        var lines = errors.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var text = string.Join(" ", lines.TakeLast(DetailLines));
        if (text.Length == 0) return $"ssh ended with {exitCode.ToString(CultureInfo.InvariantCulture)}.";

        return text.Length <= MaxDetailLength ? text : text[..MaxDetailLength] + "…";
    }

    private static bool Has(string errors, string text)
    {
        return errors.Contains(text, StringComparison.OrdinalIgnoreCase);
    }
}
