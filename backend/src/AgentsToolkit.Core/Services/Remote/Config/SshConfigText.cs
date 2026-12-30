using System.Globalization;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote.Helpers;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Config.Machines;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Core.Services.Remote.Config;

/// <summary>
///     The text of the tray's SSH configuration (docs/remote-agents/PLAN.md, decision 8): one <c>Host</c> entry per
///     server, named <c>agents-toolkit-&lt;id&gt;</c>, with its address, port, user, identity file (when one is stored),
///     the known hosts (the tray's file, then the user's), strict host key checking and keep-alive; then an
///     <c>Include</c> of the user's own configuration under <c>Match all</c>. ssh takes the first value it reads for
///     each keyword, so the tray's entries win for its own hosts and the user's file adds what they leave open (a jump
///     host, an agent) for every host. Without the <c>Match all</c> the <c>Include</c> would belong to the last
///     <c>Host</c> entry (OpenSSH reads an <c>Include</c> inside a block as part of it): the user's file would reach
///     only that server, and neither the other servers nor a setup login of another address would see it.
/// </summary>
public static class SshConfigText
{
    /// <remarks>Kept from the time the app was Agents Tray: Mutagen's sessions and git name the servers so.</remarks>
    public const string HostPrefix = "agents-tray-";

    /// <summary>Seconds between keep-alive messages: a dead link is noticed within a minute.</summary>
    public const int KeepAliveSeconds = 15;

    public const int KeepAliveCount = 3;

    public const int ConnectTimeoutSeconds = 10;

    private const string Indent = "    ";

    private static readonly string[] Header =
    [
        "# Agents Toolkit's SSH configuration: one Host entry per server it reaches. The tray writes this file again",
        "# whenever its servers change, so edits here are lost. Your own configuration is included at the end, for",
        "# every host, and never edited by the tray."
    ];

    /// <summary>A server's <c>Host</c> name.</summary>
    public static string HostOf(string machineId)
    {
        return HostPrefix + machineId;
    }

    /// <summary>The login a configuration written by <see cref="Of" /> gives a server; null when it has none.</summary>
    public static string? UserIn(string configuration, string machineId)
    {
        return configuration.Split('\n').Select(line => line.Trim())
            .SkipWhile(line => line != $"Host {HostOf(machineId)}").Skip(1)
            .TakeWhile(line => !line.StartsWith("Host ", StringComparison.Ordinal) && line != "Match all")
            .FirstOrDefault(line => line.StartsWith("User ", StringComparison.Ordinal))?["User ".Length..];
    }

    /// <param name="servers">The servers; this computer and machines without an endpoint are left out.</param>
    /// <param name="knownHostsFile">The tray's known hosts.</param>
    /// <param name="user">The user's own files, read after the tray's.</param>
    /// <param name="os">The OS whose paths these are.</param>
    /// <exception cref="ArgumentException">The tray's or the user's file cannot be written into a configuration.</exception>
    public static string Of(IEnumerable<ServerMachine> servers, string knownHostsFile, SshUserFiles user, HostOs os)
    {
        var trayHosts = Required(SshConfigValue.Path(knownHostsFile, os, true), knownHostsFile);
        var userHosts = Required(SshConfigValue.Path(user.KnownHosts, os, true), user.KnownHosts);
        var include = Required(SshConfigValue.Path(user.Config, os, false), user.Config);

        var lines = new List<string>(Header);
        foreach (var server in servers)
        {
            if (server.IsLocal || server.Endpoint is null) continue;

            lines.Add("");
            lines.AddRange(Entry(server, server.Endpoint, $"{trayHosts} {userHosts}", os));
        }

        lines.Add("");
        lines.Add("Match all");
        lines.Add($"Include {include}");
        return string.Join('\n', lines) + "\n";
    }

    private static IEnumerable<string> Entry(ServerMachine server, SshEndpoint endpoint, string knownHosts, HostOs os)
    {
        var identity = endpoint.IdentityFile is { } file ? SshConfigValue.Path(file, os, true) : null;
        if (!MachineIds.IsServerId(server.Id) || (endpoint.IdentityFile is not null && identity is null))
        {
            // Without its entry, ssh says the host is unknown: a clear failure, never another key or host.
            yield return $"# {Comment(server.Id)}: left out, its id or identity file cannot be written here.";
            yield break;
        }

        yield return $"Host {HostOf(server.Id)}";
        yield return Line("HostName", SshConfigValue.Of(SshAddresses.Bare(endpoint.Address), true)!);
        yield return Line("Port", endpoint.Port.ToString(CultureInfo.InvariantCulture));
        yield return Line("User", endpoint.User);
        if (identity is not null)
        {
            yield return Line("IdentityFile", identity);
            yield return Line("IdentitiesOnly", "yes");
        }

        yield return Line("UserKnownHostsFile", knownHosts);
        yield return Line("StrictHostKeyChecking", "yes");
        yield return Line("ServerAliveInterval", KeepAliveSeconds.ToString(CultureInfo.InvariantCulture));
        yield return Line("ServerAliveCountMax", KeepAliveCount.ToString(CultureInfo.InvariantCulture));
        yield return Line("ConnectTimeout", ConnectTimeoutSeconds.ToString(CultureInfo.InvariantCulture));
    }

    private static string Line(string keyword, string value)
    {
        return $"{Indent}{keyword} {value}";
    }

    private static string Required(string? value, string original)
    {
        return value ?? throw new ArgumentException($"This path cannot be written into an SSH configuration: {original}");
    }

    /// <summary>An id as a comment may show it: letters, digits, dashes and dots only.</summary>
    private static string Comment(string id)
    {
        return new string(id.Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.').Take(40).ToArray());
    }
}
