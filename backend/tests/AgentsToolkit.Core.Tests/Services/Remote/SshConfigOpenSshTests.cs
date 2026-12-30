using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Processes;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Core.Tests.Services.Remote;

/// <summary>
///     The tray's SSH configuration as the system's OpenSSH reads it (<c>ssh -G</c>: the settings for a host, nothing
///     connected), with a user configuration of its own: the user's options reach every tray host and the setup login's
///     address, and never replace the tray's own values. Does nothing on a machine without OpenSSH's client.
/// </summary>
public sealed class SshConfigOpenSshTests : IDisposable
{
    private readonly TempDir _dir = new();

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void A_user_s_host_star_option_reaches_every_tray_host_and_never_replaces_the_tray_s_values()
    {
        if (SshExecutable.Find(SshExecutable.Ssh) is not { } ssh) return; // a machine without OpenSSH's client

        var key = _dir.Combine("keys", "id_tray");
        var config = WriteConfig(UserConfig(), key);

        foreach (var (host, address, port) in new[] { ("agents-tray-build", "203.0.113.10", "22"), ("agents-tray-lab", "203.0.113.11", "2222") })
        {
            var settings = Settings(ssh, config, host);

            Assert.Equal("yes", settings["forwardagent"][0]);
            Assert.Equal(address, settings["hostname"][0]);
            Assert.Equal(port, settings["port"][0]);
            Assert.Equal("agents-toolkit", settings["user"][0]);
            Assert.Contains(settings["stricthostkeychecking"][0], new[] { "yes", "true" });
            Assert.EndsWith("ssh/known_hosts", Normal(settings["userknownhostsfile"][0]), StringComparison.Ordinal);
            Assert.DoesNotContain("user_known", Normal(string.Join(' ', settings["userknownhostsfile"])), StringComparison.Ordinal);
        }

        Assert.Equal(Normal(key), Normal(Settings(ssh, config, "agents-tray-build")["identityfile"][0]));
    }

    [Fact]
    public void The_setup_login_s_address_takes_the_user_s_entry_for_it()
    {
        if (SshExecutable.Find(SshExecutable.Ssh) is not { } ssh) return;

        var settings = Settings(ssh, WriteConfig(UserConfig(), _dir.Combine("keys", "id_tray")), "203.0.113.50");

        Assert.Equal("admin-from-config", settings["user"][0]);
        Assert.Equal("2250", settings["port"][0]);
        Assert.Equal("yes", settings["forwardagent"][0]);
    }

    [Fact]
    public void An_include_of_a_user_file_that_is_not_there_is_silent()
    {
        if (SshExecutable.Find(SshExecutable.Ssh) is not { } ssh) return;

        var config = WriteConfig(null, _dir.Combine("keys", "id_tray"));

        var result = new ProcessCommandRunner(TimeSpan.FromSeconds(30)).Run(ProcessStartSpec.Of(ssh, "-G", "-T", "-F", config, "agents-tray-build"));

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("", result.Error.Trim());
    }

    /// <summary>A user's file with an entry for the setup login's address and a <c>Host *</c> that tries to change everything.</summary>
    private string UserConfig()
    {
        return string.Join('\n',
            "Host 203.0.113.50",
            "    User admin-from-config",
            "    Port 2250",
            "Host *",
            "    ForwardAgent yes",
            "    HostName elsewhere.invalid",
            "    Port 2200",
            "    User someone-else",
            $"    IdentityFile {Forward(_dir.Combine("keys", "id_user"))}",
            "    StrictHostKeyChecking no",
            $"    UserKnownHostsFile {Forward(_dir.Combine("user_known"))}",
            "");
    }

    /// <summary>The tray's file for two servers (one with a key), including the user's file (none: a path not there).</summary>
    private string WriteConfig(string? user, string key)
    {
        var userFile = _dir.Combine("home", ".ssh", "config");
        Directory.CreateDirectory(Path.GetDirectoryName(userFile)!);
        if (user is not null) File.WriteAllText(userFile, user);

        ServerMachine[] servers =
        [
            ServerMachine.Server("build", "Build", new SshEndpoint("203.0.113.10", 22, "agents-toolkit", key)),
            ServerMachine.Server("lab", "Lab", new SshEndpoint("203.0.113.11", 2222, "agents-toolkit", null))
        ];
        var file = _dir.Combine("data", "ssh", "config");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, SshConfigText.Of(servers, _dir.Combine("data", "ssh", "known_hosts"),
            new SshUserFiles(userFile, _dir.Combine("home", ".ssh", "known_hosts")), Host.Current));
        return file;
    }

    /// <summary><c>ssh -G</c>'s settings for the host: each keyword (lower case) with its values in order.</summary>
    private static Dictionary<string, List<string>> Settings(string ssh, string config, string host)
    {
        var result = new ProcessCommandRunner(TimeSpan.FromSeconds(30)).Run(ProcessStartSpec.Of(ssh, "-G", "-T", "-F", config, host));
        Assert.True(result.ExitCode == 0, result.Error);
        var settings = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var line in result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var space = line.IndexOf(' ');
            if (space <= 0) continue;

            var keyword = line[..space];
            if (!settings.TryGetValue(keyword, out var values)) settings[keyword] = values = [];
            values.Add(line[(space + 1)..]);
        }

        return settings;
    }

    private static string Forward(string path)
    {
        return path.Replace('\\', '/');
    }

    /// <summary>A path as ssh prints it, compared without the separator and, on Windows, the case.</summary>
    private static string Normal(string path)
    {
        var forward = Forward(path.Trim('"'));
        return OperatingSystem.IsWindows() ? forward.ToLowerInvariant() : forward;
    }
}
