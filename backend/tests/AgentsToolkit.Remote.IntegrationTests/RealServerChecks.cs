using System.Globalization;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     What the real-server run checks as root (docs/remote-agents/PLAN.md, R3): the probe's facts against the machine,
///     the server part as setup left it (linger, the helper and its one rule, modes and owners, the record, no transient
///     unit left), everything gone after a full clean, and which lines of a snapshot difference are the tray's.
/// </summary>
internal static class RealServerChecks
{
    public const string Home = "/home/agents-toolkit";

    public const string Helper = "/usr/local/lib/agents-toolkit-remote/agents-toolkit-remote";

    /// <summary>Large folders of a desktop machine that are none of the tray's (left out of the snapshots).</summary>
    private static readonly string[] Caches = ["/var/lib/snapd", "/var/lib/flatpak", "/var/lib/docker", "/var/lib/containerd"];

    /// <summary>Path, mode, owner and group as setup leaves them (stat -L).</summary>
    private static readonly string[] Modes =
    [
        "/usr/local/lib/agents-toolkit-remote 755 root root",
        $"{Helper} 755 root root",
        "/etc/sudoers.d/agents-toolkit-remote 440 root root",
        "/var/lib/agents-toolkit-remote 755 root root",
        "/var/lib/agents-toolkit-remote/install.json 644 root root",
        "/run/agents-toolkit-remote/jobs 700 root root",
        $"{Home}/.ssh 700 agents-toolkit agents-toolkit",
        $"{Home}/.ssh/authorized_keys 600 agents-toolkit agents-toolkit",
        $"{Home}/.local/share/AgentsToolkit 700 agents-toolkit agents-toolkit",
        $"{Home}/.local/lib/agents-toolkit/current/agents-toolkit-cli 755 agents-toolkit agents-toolkit",
        $"{Home}/.local/lib/agents-toolkit/current/agents-toolkit-server 755 agents-toolkit agents-toolkit"
    ];

    /// <summary>The snapshots leave out the homes of every account but the service user's, and the caches.</summary>
    public static async Task<IReadOnlyList<string>> LeftOutAsync(ITestServer server)
    {
        var homes = await server.RunAsync($"for h in /home/*; do [ \"$h\" = {Home} ] || echo \"$h\"; done");
        return [.. homes.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), .. Caches];
    }

    /// <summary>Each fact of the probe as the machine itself says it.</summary>
    public static async Task CheckProbeAsync(ITestServer server, MachineProbe probe, RunLog log)
    {
        var said = (await server.RunAsync(
                ". /etc/os-release; echo \"$ID\"; echo \"$VERSION_ID\"; uname -m; getconf GNU_LIBC_VERSION | cut -d' ' -f2; " +
                "df -Pk /home | awk 'NR == 2 { print $4 }'; sudo --version | head -n 1"))
            .Split('\n', StringSplitOptions.TrimEntries);
        log.Line($"machine: {string.Join(" | ", said)}");
        Assert.Equal(said[0], probe.OsId);
        Assert.Equal(said[1], probe.OsVersion);
        Assert.Equal(said[2], probe.Cpu);
        Assert.Equal(said[3], probe.Glibc);
        var free = long.Parse(said[4], CultureInfo.InvariantCulture) / 1024;
        Assert.InRange(probe.FreeMegabytes, free - 512, free + 512);
        Assert.True(probe.Systemd, "the probe saw no systemd");
        Assert.Equal(RootAccess.SudoPassword, probe.RootAccess);
        foreach (var package in probe.MissingPackages)
            Assert.False(await server.HoldsAsync($"dpkg-query -W -f '${{db:Status-Abbrev}}' {package} 2>/dev/null | grep -q '^ii'"),
                $"{package} is installed, but the probe calls it missing");
    }

    public static async Task<string> ServiceUidAsync(ITestServer server)
    {
        return (await server.RunAsync("id -u agents-toolkit")).Trim();
    }

    /// <summary>The server part as a setup leaves it; the packages the record says it added.</summary>
    public static async Task<IReadOnlyList<string>> CheckInstalledAsync(ITestServer server, RunLog log, string build)
    {
        var uid = await ServiceUidAsync(server);
        Assert.Equal("yes", (await server.RunAsync("loginctl show-user agents-toolkit -p Linger --value")).Trim());
        Assert.True(await server.HoldsAsync("test -e /var/lib/systemd/linger/agents-toolkit"));
        Assert.Equal("active", (await server.RunAsync($"systemctl is-active user@{uid}.service || true")).Trim());

        log.Line("visudo -c: " + (await server.RunAsync("visudo -c 2>&1; echo \"exit $?\"")).ReplaceLineEndings(" | "));
        Assert.True(await server.HoldsAsync("visudo -c"), "visudo -c refuses the sudoers files");
        log.Line("sudo -n -l as the service user: " +
                 (await server.RunAsync("runuser -u agents-toolkit -- sudo -n -l 2>&1; echo \"exit $?\"")).ReplaceLineEndings(" | "));
        // The rule runs the helper without a password (no arguments: its usage, exit 2), and nothing else.
        Assert.Contains("usage: agents-toolkit-remote",
            await server.RunAsync($"runuser -u agents-toolkit -- sudo -n {Helper} 2>&1; true"));
        Assert.False(await server.HoldsAsync("runuser -u agents-toolkit -- sudo -n true"), "the service user's sudo runs more than the helper");

        var modes = await server.RunAsync(
            "for p in " + string.Join(' ', Modes.Select(item => item.Split(' ')[0])) + "; do stat -L -c '%n %a %U %G' \"$p\"; done; " +
            $"stat -c '%n %a %U %G' {Home}");
        log.Line("modes: " + modes.ReplaceLineEndings(" | "));
        foreach (var expected in Modes) Assert.Contains(expected, modes);
        Assert.Matches($"{Home} 7[0-5][0-5] agents-toolkit agents-toolkit", modes);
        // The service user's job folder exists once an agent was installed.
        Assert.True(await server.HoldsAsync(
            $"d={Home}/.local/lib/agents-toolkit/jobs; ! test -e $d || test \"$(stat -c '%a %U' $d)\" = '700 agents-toolkit'"));

        var record = await server.RunAsync("cat /var/lib/agents-toolkit-remote/install.json");
        log.Line("install record: " + record.ReplaceLineEndings(" "));
        Assert.Contains("\"state\": \"installed\"", record);
        Assert.Contains($"\"build\": \"{build}\"", record);
        Assert.Contains("\"userCreated\": true", record);
        Assert.Contains("\"lingerSet\": true", record);

        Assert.Equal("", (await server.RunAsync("systemctl list-units --all --no-legend --plain 'agents-toolkit-*'")).Trim());
        Assert.Equal("", (await server.RunAsync(
            $"runuser -u agents-toolkit -- env XDG_RUNTIME_DIR=/run/user/{uid} systemctl --user list-units --all --no-legend --plain 'agents-toolkit-*'"))
            .Trim());
        log.Line("root jobs: " + (await server.RunAsync(
            "for s in /run/agents-toolkit-remote/jobs/*.status; do echo \"$s: $(cat \"$s\")\"; done")).ReplaceLineEndings(" | "));
        log.Line("user jobs: " + (await server.RunAsync(
            $"for s in {Home}/.local/lib/agents-toolkit/jobs/*.status; do [ -f \"$s\" ] && echo \"$s: $(cat \"$s\")\"; done; true"))
            .ReplaceLineEndings(" | "));

        var line = record.Split('\n').FirstOrDefault(item => item.Contains("\"packagesAdded\"", StringComparison.Ordinal)) ?? "";
        return line[(line.IndexOf('[') + 1)..line.LastIndexOf(']')]
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(item => item.Trim('"'))
            .ToList();
    }

    /// <summary>After a full clean: the account, its home, manager, runtime folder, linger, units, files and processes gone.</summary>
    public static async Task CheckGoneAsync(ITestServer server, string uid, RunLog log)
    {
        var script =
            $$"""
              check() { if eval "$2"; then echo "ok $1"; else echo "FAIL $1"; fi; }
              i=0; while [ -e /run/user/{{uid}} ] && [ $i -lt 30 ]; do sleep 1; i=$((i + 1)); done
              check account "! getent passwd agents-toolkit >/dev/null"
              check group "! getent group agents-toolkit >/dev/null"
              check home "! test -e {{Home}}"
              check linger "! test -e /var/lib/systemd/linger/agents-toolkit"
              check record "! test -e /var/lib/agents-toolkit-remote"
              check helper "! test -e /usr/local/lib/agents-toolkit-remote"
              check rule "! test -e /etc/sudoers.d/agents-toolkit-remote"
              check root-jobs "! test -e /run/agents-toolkit-remote"
              check runtime-folder "! test -e /run/user/{{uid}}"
              check manager "! systemctl is-active --quiet user@{{uid}}.service"
              check units "test -z \"$(systemctl list-units --all --no-legend --plain 'agents-toolkit-*')\""
              check processes "! grep -qs '^Uid:[[:space:]]*{{uid}}[[:space:]]' /proc/[0-9]*/status"
              check tmp "test -z \"$(find /tmp /var/tmp -xdev -mindepth 1 -maxdepth 1 -uid {{uid}})\""
              echo "runtime folder gone after $i s"
              """;
        var result = await server.RunAsync(script.ReplaceLineEndings("\n"));
        log.Line("gone: " + result.ReplaceLineEndings(" | "));
        Assert.DoesNotContain("FAIL", result);
    }

    /// <summary>
    ///     Whether a line of a snapshot difference is the tray's: it names the service user or its files, a linger
    ///     entry, a process or file of the service user's uid (a removed account's files show the number), or a
    ///     package a setup recorded as added.
    /// </summary>
    public static bool IsTrayTrace(string line, IReadOnlyCollection<string> uids, IReadOnlyCollection<string> packages)
    {
        var body = line.Length > 2 ? line[2..] : line;
        if (body.Contains("agents-toolkit", StringComparison.Ordinal) || body.StartsWith("linger ", StringComparison.Ordinal))
            return true;

        var fields = body.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return fields[0] switch
        {
            "proc" => fields.Length > 1 && uids.Contains(fields[1]),
            "file" => fields.Length >= 6 && (uids.Contains(fields[^2]) || uids.Contains(fields[^1]) ||
                                             uids.Any(uid => fields[1].Contains($"/run/user/{uid}", StringComparison.Ordinal) ||
                                                             fields[1].EndsWith($"-{uid}", StringComparison.Ordinal))),
            "pkg" or "ver" => fields.Length > 1 && packages.Contains(fields[^1]) || fields.Length > 2 && packages.Contains(fields[1]),
            _ => false
        };
    }
}
