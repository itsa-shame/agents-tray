using System.Globalization;

namespace AgentsToolkit.Sandbox.Services.Ssh;

/// <summary>
///     What OpenSSH's client prints on stderr when it does not get through, word for word as the tray reads it
///     (Core's SshFailures, StepFailures; docs/remote-agents/measurements/s1b-s6.md). Its own failures end with 255.
/// </summary>
public static class SshMessages
{
    public const int Failure = 255;

    public static string UnknownHost(string alias)
    {
        return $"ssh: Could not resolve hostname {alias}: Name or service not known";
    }

    public static string TimedOut(string host, int port)
    {
        return $"ssh: connect to host {host} port {port.ToString(CultureInfo.InvariantCulture)}: Connection timed out";
    }

    public static string Refused(string host, int port)
    {
        return $"ssh: connect to host {host} port {port.ToString(CultureInfo.InvariantCulture)}: Connection refused";
    }

    public static IReadOnlyList<string> NoKnownKey(string kind, string pattern)
    {
        return [$"No {kind} host key is known for {pattern} and you have requested strict checking.", "Host key verification failed."];
    }

    public static IReadOnlyList<string> KeyChanged(string kind, string fingerprint)
    {
        return
        [
            "@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@",
            "@    WARNING: REMOTE HOST IDENTIFICATION HAS CHANGED!     @",
            "@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@",
            "IT IS POSSIBLE THAT SOMEONE IS DOING SOMETHING NASTY!",
            $"The fingerprint for the {kind} key sent by the remote host is",
            fingerprint + ".",
            "Host key verification failed."
        ];
    }

    public static string Added(string pattern, string kind)
    {
        return $"Warning: Permanently added '{pattern}' ({kind}) to the list of known hosts.";
    }

    public static string Denied(string user, string host, string methods)
    {
        return $"{user}@{host}: Permission denied ({methods}).";
    }

    public const string TryAgain = "Permission denied, please try again.";

    public static IReadOnlyList<string> Expired { get; } =
        ["WARNING: Your password has expired.", "Password change required but no TTY available."];

    /// <summary>A connection that ended under a running command: keep-alives unanswered.</summary>
    public static string NotResponding(string host)
    {
        return $"Timeout, server {host} not responding.";
    }

    public static string ClosedByRemote(string host)
    {
        return $"Connection to {host} closed by remote host.";
    }

    /// <summary>The server's login shell found no such command.</summary>
    public static string NotFound(string command)
    {
        return $"sh: 1: {command}: not found";
    }

    public const int CommandNotFound = 127;
}
