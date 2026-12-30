namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     What a server looks like before a setup and after a clean (docs/remote-agents/PLAN.md, R3's done-when): the
///     accounts and groups, the installed packages, linger, the processes by user, and every file under /etc, /usr/local,
///     /var/lib, /home, /tmp and /root with its type, mode and owner, plus the content hash of the regular ones.
///     Left out on purpose: the package manager's own bookkeeping (/var/lib/dpkg, /var/lib/apt: its logs of what ran),
///     sudo's notes about the setup login (/var/lib/sudo: the lecture mark), the setup logins' own homes (sudo's
///     admin flag file), and the shadow tools' backups (/etc/passwd- and the like: each change rewrites them; the clean
///     makes sure they no longer name the account, which <see cref="BackupsNameNoServiceUser" /> checks). Packages are
///     compared by name and state; a version apt raised on the way is reported apart (<see cref="VersionsAgainst" />).
/// </summary>
internal sealed record ServerSnapshot(IReadOnlySet<string> Lines)
{
    private const string Version = "ver ";

    private const string Script =
        """
        set -u
        echo '## accounts'
        sort /etc/passwd /etc/group | sed 's/^/acct /'
        cut -d: -f1 /etc/shadow /etc/gshadow | sort | sed 's/^/shadow /'
        for f in /etc/subuid /etc/subgid; do [ -f "$f" ] && sed "s|^|$f |" "$f"; done
        echo '## packages'
        dpkg-query -W -f '${db:Status-Abbrev} ${Package}\n' | sed 's/^/pkg /' | sort
        dpkg-query -W -f '${Package} ${Version}\n' | sed 's/^/ver /' | sort
        echo '## linger'
        ls -1 /var/lib/systemd/linger 2>/dev/null | sed 's/^/linger /'
        echo '## processes'
        for p in /proc/[0-9]*; do
          [ -r "$p/status" ] || continue
          u=$(sed -n 's/^Uid:[[:space:]]*\([0-9]*\).*/\1/p' "$p/status" 2>/dev/null)
          c=$(cat "$p/comm" 2>/dev/null)
          [ -n "$c" ] && echo "proc $u $c"
        done | grep -v -E ' (sh|bash|sshd|sshd-session|sshd-auth|cat|sed|sort|find|md5sum|grep|dpkg-query|cut|ls|xargs|uniq|kworker/.*)$' | sort -u
        set -- -path /var/lib/dpkg -o -path /var/lib/apt -o -path /var/lib/sudo @left-out@ -o -name passwd- -o -name group- -o -name shadow- -o -name gshadow- -o -name subuid- -o -name subgid-
        echo '## files'
        find /etc /usr/local /var/lib /home /tmp /root -xdev \( "$@" \) -prune -o -printf 'file %p %y %m %u %g\n' | sort
        echo '## contents'
        find /etc /usr/local /var/lib /home /tmp /root -xdev \( "$@" \) -prune -o -type f -print0 | xargs -0 -r md5sum | sed 's/^/md5 /' | sort -k3
        """;

    /// <summary>The setup logins' homes of the container servers (<see cref="SetupServer" />).</summary>
    private static readonly string[] ContainerLogins = ["/home/admin", "/home/nopass", "/home/plain"];

    /// <param name="server">The server, looked at as root.</param>
    /// <param name="leftOut">
    ///     Folders left out besides the fixed ones: the setup logins' homes (the containers' by default), on a real
    ///     machine also its people's homes and large caches that are not the tray's.
    /// </param>
    public static async Task<ServerSnapshot> TakeAsync(ITestServer server, IReadOnlyList<string>? leftOut = null)
    {
        var paths = leftOut ?? ContainerLogins;
        if (paths.Any(path => !path.StartsWith('/') || path.Any(c => c is '\'' or '\n' or '\r')))
            throw new ArgumentException("Not a plain absolute path.", nameof(leftOut));

        var prune = string.Concat(paths.Select(path => $" -o -path '{path}'"));
        var text = await server.RunAsync(Script.Replace("@left-out@", prune, StringComparison.Ordinal).ReplaceLineEndings("\n"));
        return new ServerSnapshot(text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => !line.StartsWith("##", StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal));
    }

    /// <summary>The lines that are only before (<c>-</c>) and only after (<c>+</c>), sorted; package versions apart.</summary>
    public IReadOnlyList<string> Against(ServerSnapshot before)
    {
        return Differences(before, line => !line.StartsWith(Version, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Packages that were there before and changed their version: apt upgrades a dependency when something setup
    ///     installs needs a newer one (seen: libssl3t64 on Ubuntu 24.04), and a clean never downgrades it.
    /// </summary>
    public IReadOnlyList<string> VersionsAgainst(ServerSnapshot before)
    {
        return Differences(before, line => line.StartsWith(Version, StringComparison.Ordinal));
    }

    private IReadOnlyList<string> Differences(ServerSnapshot before, Func<string, bool> counted)
    {
        return before.Lines.Where(counted).Except(Lines).Select(line => "- " + line)
            .Concat(Lines.Where(counted).Except(before.Lines).Select(line => "+ " + line))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>The shadow tools' backups no longer name the service user.</summary>
    public static Task<bool> BackupsNameNoServiceUser(ITestServer server)
    {
        return server.HoldsAsync(
            "! grep -qs '^agents-toolkit:' /etc/passwd- /etc/group- /etc/shadow- /etc/gshadow- /etc/subuid- /etc/subgid-");
    }
}
