using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Config.Machines;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class SshConfigTextTests
{
    private const string KnownHosts = "/home/user/.local/share/AgentsToolkit/ssh/known_hosts";

    private static readonly ServerMachine Build = ServerMachine.Server("build", "Build",
        new SshEndpoint("203.0.113.10", 22, "agents-toolkit", "/home/user/.ssh/id_ed25519"));

    [Fact]
    public void A_server_with_a_key_is_one_host_entry_and_the_user_s_configuration_comes_last()
    {
        var text = SshConfigText.Of([Build], KnownHosts, SshUserFiles.Default, HostOs.Linux);

        Assert.Equal(
            """
            # Agents Toolkit's SSH configuration: one Host entry per server it reaches. The tray writes this file again
            # whenever its servers change, so edits here are lost. Your own configuration is included at the end, for
            # every host, and never edited by the tray.

            Host agents-tray-build
                HostName 203.0.113.10
                Port 22
                User agents-toolkit
                IdentityFile /home/user/.ssh/id_ed25519
                IdentitiesOnly yes
                UserKnownHostsFile /home/user/.local/share/AgentsToolkit/ssh/known_hosts ~/.ssh/known_hosts
                StrictHostKeyChecking yes
                ServerAliveInterval 15
                ServerAliveCountMax 3
                ConnectTimeout 10

            Match all
            Include ~/.ssh/config

            """.ReplaceLineEndings("\n"), text);
    }

    [Fact]
    public void A_server_without_a_key_leaves_the_identity_to_the_agent_and_the_user_s_configuration()
    {
        var agent = ServerMachine.Server("lab", "Lab", new SshEndpoint("server.example", 2222, "agents-toolkit", null));

        var text = SshConfigText.Of([agent], KnownHosts, SshUserFiles.Default, HostOs.Linux);

        Assert.Contains("Host agents-tray-lab\n    HostName server.example\n    Port 2222\n", text);
        Assert.DoesNotContain("IdentityFile", text);
        Assert.DoesNotContain("IdentitiesOnly", text);
    }

    [Fact]
    public void Windows_paths_get_forward_slashes_and_quotes_around_a_space()
    {
        var server = ServerMachine.Server("build", "Build",
            new SshEndpoint("203.0.113.10", 22, "agents-toolkit", @"C:\Users\user\My Keys\id_ed25519"));

        var text = SshConfigText.Of([server], @"C:\Users\user\AppData\Local\AgentsToolkit\ssh\known_hosts",
            SshUserFiles.Default, HostOs.Windows);

        Assert.Contains("    IdentityFile \"C:/Users/user/My Keys/id_ed25519\"\n", text);
        Assert.Contains(
            "    UserKnownHostsFile C:/Users/user/AppData/Local/AgentsToolkit/ssh/known_hosts ~/.ssh/known_hosts\n", text);
    }

    [Fact]
    public void Percent_signs_are_doubled_where_ssh_expands_tokens_and_brackets_leave_an_ipv6_address()
    {
        var server = ServerMachine.Server("lab", "Lab",
            new SshEndpoint("[fe80::1%eth0]", 22, "agents-toolkit", "/home/user/keys/100%/id"));

        var text = SshConfigText.Of([server], KnownHosts, SshUserFiles.Default, HostOs.Linux);

        Assert.Contains("    HostName fe80::1%%eth0\n", text);
        Assert.Contains("    IdentityFile /home/user/keys/100%%/id\n", text);
    }

    [Fact]
    public void This_computer_and_machines_without_an_endpoint_get_no_entry()
    {
        var text = SshConfigText.Of([ServerMachine.Local("workstation"), new ServerMachine("bare", "Bare")], KnownHosts,
            SshUserFiles.Default, HostOs.Linux);

        Assert.DoesNotContain("\nHost ", text);
        Assert.EndsWith("\nMatch all\nInclude ~/.ssh/config\n", text);
    }

    [Fact]
    public void A_key_path_ssh_cannot_read_leaves_its_server_out_with_a_comment()
    {
        var server = ServerMachine.Server("lab", "Lab",
            new SshEndpoint("203.0.113.10", 22, "agents-toolkit", "/home/user/a\"b/id"));

        var text = SshConfigText.Of([server, Build], KnownHosts, SshUserFiles.Default, HostOs.Linux);

        Assert.Contains("# lab: left out, its id or identity file cannot be written here.\n", text);
        Assert.DoesNotContain("Host agents-tray-lab", text);
        Assert.Contains("Host agents-tray-build", text);
    }

    [Fact]
    public void A_user_file_that_cannot_be_written_into_a_configuration_is_refused()
    {
        Assert.Throws<ArgumentException>(() =>
            SshConfigText.Of([Build], KnownHosts, new SshUserFiles("/home/user/${HOME}/config", "~/.ssh/known_hosts"),
                HostOs.Linux));
    }

    [Fact]
    public void The_user_s_configuration_is_included_for_every_host_after_the_last_entry()
    {
        var other = ServerMachine.Server("lab", "Lab", new SshEndpoint("203.0.113.11", 22, "agents-toolkit", null));

        var text = SshConfigText.Of([Build, other], KnownHosts, SshUserFiles.Default, HostOs.Linux);

        // An Include inside a Host block would belong to that block only: Match all closes the last entry first.
        var lines = text.Split('\n');
        Assert.Equal(["Match all", "Include ~/.ssh/config", ""], lines[^3..]);
        Assert.True(Array.LastIndexOf(lines, "Host agents-tray-lab") < Array.IndexOf(lines, "Match all"));
    }

    [Fact]
    public void The_host_name_is_the_machine_s_id_after_the_tray_s_prefix()
    {
        Assert.Equal("agents-tray-build-2", SshConfigText.HostOf("build-2"));
    }
}
