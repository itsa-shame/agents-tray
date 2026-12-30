using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Keys;
using AgentsToolkit.Sandbox.Emulators.Tools;
using AgentsToolkit.Sandbox.Services.Ssh;
using AgentsToolkit.Sandbox.Services.Ssh.Models;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.Ssh;

/// <summary>ssh's command line, configuration and known hosts as the stand-in reads them.</summary>
public class SshArgumentsTests
{
    [Fact]
    public void The_trays_command_lines_read_as_openssh_reads_them()
    {
        var attach = SshArguments.Parse(SshCommandLine.Attach("ssh", new SshTarget("/c", "agents-tray-s1"),
            RemoteCommand.Exec(ServerNames.Current.Cli, "attach", "0123")).Arguments);
        var shim = SshArguments.Parse(["-F", "/c", "-o", "BatchMode=yes", "-o", "SendEnv=GIT_PROTOCOL", "agents-tray-s1",
            "git-upload-pack '/home/agents-toolkit/projects/site'"]);

        Assert.True(attach.Terminal);
        Assert.Equal("5", attach.Option("ServerAliveInterval"));
        Assert.Equal("exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'attach' '0123'", attach.Command);
        Assert.Equal("agents-tray-s1", shim.Destination);
        Assert.Equal("yes", shim.Option("batchmode"));
        Assert.Equal("git-upload-pack '/home/agents-toolkit/projects/site'", shim.Command);
    }

    [Fact]
    public void A_known_hosts_option_keeps_a_quoted_path_with_a_space_whole()
    {
        var settings = SshSettings.Of(SshArguments.Parse(
            ["-F", "none", "-o", "UserKnownHostsFile=\"/home/user/Library/Application Support/k\" /home/user/c", "203.0.113.10", "true"]),
            new Dictionary<string, IReadOnlyList<string>>(), "/home/user");

        Assert.Equal(["/home/user/Library/Application Support/k", "/home/user/c"],
            settings.KnownHosts.Select(file => file.Replace('\\', '/')));
    }

    [Fact]
    public void A_host_entry_and_an_included_users_entry_give_the_settings()
    {
        var root = Path.Combine(Path.GetTempPath(), "at-cfg-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        try
        {
            var user = Path.Combine(root, "user config");
            File.WriteAllText(user, "Host 203.0.113.20\n    IdentityFile ~/.ssh/id_work\n    User admin\n");
            var config = Path.Combine(root, "config");
            // An Include after a Host line belongs to that Host (OpenSSH): a Match all first makes it everyone's.
            File.WriteAllText(config, "Host agents-tray-s1\n    HostName 203.0.113.10\n    Port 2222\n    User agents-toolkit\n" +
                                      $"    UserKnownHostsFile \"{root}/a b\" {root}/c\n\nMatch all\nInclude \"{user}\"\n");

            var tray = SshSettings.Of(SshArguments.Parse(["-F", config, "agents-tray-s1", "true"]),
                SshConfigFile.For(config, "agents-tray-s1", root), root);
            var own = SshSettings.Of(SshArguments.Parse(["-F", config, "203.0.113.20", "true"]),
                SshConfigFile.For(config, "203.0.113.20", root), root);

            Assert.Equal(("203.0.113.10", 2222, "agents-toolkit"), (tray.HostName, tray.Port, tray.User));
            Assert.Equal(2, tray.KnownHosts.Count);
            Assert.Equal("admin", own.User);
            Assert.Contains(Path.Combine(root, ".ssh", "id_work"), own.Identities);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void The_trays_file_includes_the_users_for_every_host_and_its_own_values_win()
    {
        var root = Path.Combine(Path.GetTempPath(), "at-cfg-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        try
        {
            var user = Path.Combine(root, "user-config");
            File.WriteAllText(user, "Host 203.0.113.50\n    User admin-from-config\nHost *\n    User someone-else\n    Port 2200\n");
            var servers = new[]
            {
                AgentsToolkit.Domain.Config.Machines.Machine.Server("a", "A",
                    new AgentsToolkit.Domain.Config.Machines.SshEndpoint("203.0.113.10", 22, "agents-toolkit", null)),
                AgentsToolkit.Domain.Config.Machines.Machine.Server("b", "B",
                    new AgentsToolkit.Domain.Config.Machines.SshEndpoint("203.0.113.11", 2222, "agents-toolkit", null))
            };
            var config = Path.Combine(root, "config");
            File.WriteAllText(config, AgentsToolkit.Core.Services.Remote.Config.SshConfigText.Of(servers, Path.Combine(root, "known_hosts"),
                new SshUserFiles(user, Path.Combine(root, "user-known")), AgentsToolkit.Core.Platform.Host.Current));
            SshSettings For(string host) => SshSettings.Of(SshArguments.Parse(["-F", config, host, "true"]),
                SshConfigFile.For(config, host, root), root);

            Assert.Equal(("agents-toolkit", 22), (For("agents-tray-a").User, For("agents-tray-a").Port));
            Assert.Equal(("agents-toolkit", 2222), (For("agents-tray-b").User, For("agents-tray-b").Port));
            Assert.Equal(("admin-from-config", 2200), (For("203.0.113.50").User, For("203.0.113.50").Port));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void A_hashed_known_hosts_line_names_the_host_and_another_key_of_its_type_is_a_changed_one()
    {
        var file = Path.GetTempFileName();
        try
        {
            var salt = RandomNumberGenerator.GetBytes(20);
            var hash = HMACSHA1.HashData(salt, Encoding.ASCII.GetBytes("[203.0.113.10]:2222"));
            File.WriteAllText(file, $"|1|{Convert.ToBase64String(salt)}|{Convert.ToBase64String(hash)} {ScenarioHostKey.Default.Type} {ScenarioHostKey.Default.Base64}\n");
            var other = new ScenarioHostKey("ssh-ed25519", "AAAAC3NzaC1lZDI1NTE5AAAAICIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIiIi");

            Assert.Equal(KnownHostCheck.Known, KnownHosts.Check([file], "203.0.113.10", 2222, ScenarioHostKey.Default));
            Assert.Equal(KnownHostCheck.Changed, KnownHosts.Check([file], "203.0.113.10", 2222, other));
            Assert.Equal(KnownHostCheck.Unknown, KnownHosts.Check([file], "203.0.113.10", 22, other));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void A_made_key_reads_as_an_ed25519_public_key_with_its_comment()
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, SshKeygenEmulator.PublicLine(RandomNumberGenerator.GetBytes(32), "agents-toolkit") + "\n");

            var key = PublicKeys.Read(file);

            Assert.NotNull(key);
            Assert.Equal("ssh-ed25519", key.Type);
            Assert.StartsWith("SHA256:", key.Fingerprint, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(file);
        }
    }
}
