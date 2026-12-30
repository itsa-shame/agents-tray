namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Another package manager's run, as the daily unattended-upgrade makes one on a real Ubuntu: a local package whose
///     postinst sleeps, installed in the background, so dpkg holds its lock for a while. Root scripts for a test server.
/// </summary>
internal static class BusyDpkg
{
    /// <summary>Starts the run and returns once dpkg holds its lock (for 25 s from then).</summary>
    public const string Hold =
        """
        set -e
        # dpkg-deb wants its control folder 0755 at most 0775; a root step's wrapper runs under umask 077.
        umask 022
        d=/root/at-busy
        rm -rf "$d"; mkdir -p "$d/pkg/DEBIAN"
        printf 'Package: at-busy\nVersion: 1\nArchitecture: all\nMaintainer: Tests <tests@example.invalid>\nDescription: holds the dpkg lock for a while\n' > "$d/pkg/DEBIAN/control"
        printf '#!/bin/sh\nsleep 25\n' > "$d/pkg/DEBIAN/postinst"
        chmod 755 "$d/pkg/DEBIAN/postinst"
        dpkg-deb --build "$d/pkg" "$d/at-busy.deb" > /dev/null
        setsid sh -c "dpkg -i $d/at-busy.deb > $d/dpkg.log 2>&1" < /dev/null > /dev/null 2>&1 &
        i=0; until grep -qs 'Setting up at-busy' "$d/dpkg.log" || [ $i -ge 100 ]; do sleep 0.2; i=$((i + 1)); done
        grep -qs 'Setting up at-busy' "$d/dpkg.log"
        """;

    /// <summary>The run waited for, its package purged and its files removed.</summary>
    public const string Gone =
        """
        i=0; while grep -qs 'at-bus[y]' /proc/[0-9]*/cmdline && [ $i -lt 60 ]; do sleep 1; i=$((i + 1)); done
        DEBIAN_FRONTEND=noninteractive dpkg --purge at-busy > /dev/null
        rm -rf /root/at-busy
        """;
}
