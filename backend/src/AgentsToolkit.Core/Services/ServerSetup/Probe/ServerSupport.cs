using System.Globalization;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Core.Services.ServerSetup.Probe;

/// <summary>
///     Which servers the tray sets up (docs/remote-agents/PLAN.md, decision 2): Debian 12+ and Ubuntu 22.04+, x86_64
///     and aarch64, glibc 2.34+ (the bundled SQLite needs it: S7), room for the server part, the packages and the
///     agents' CLIs; and no account named like the service user that the tray did not create.
/// </summary>
public static class ServerSupport
{
    /// <summary>Free space under /home a setup needs: the server part (about 90 MiB), the packages, three CLIs (1.1 GB).</summary>
    public const long MinFreeMegabytes = 2048;

    private static readonly SemanticVersion MinGlibc = new(2, 34, 0, "");

    /// <summary>Why the server cannot be set up; null when it can.</summary>
    /// <param name="serviceUserTaken">An account named like the service user exists and no install record says the tray made it.</param>
    public static SetupFailure? Refusal(MachineProbe probe, bool serviceUserTaken)
    {
        var os = $"{probe.OsId} {probe.OsVersion}".Trim();
        if (!IsSupportedOs(probe.OsId, probe.OsVersion))
            return Refused(SetupFailureReason.UnsupportedOs, probe.OsName ?? os);
        if (probe.Architecture is null) return Refused(SetupFailureReason.UnsupportedArchitecture, probe.Cpu ?? "");
        if (GlibcOf(probe.Glibc) is not { } glibc || glibc.CompareTo(MinGlibc) < 0)
            return Refused(SetupFailureReason.OldGlibc, probe.Glibc ?? "");
        if (probe.FreeMegabytes < MinFreeMegabytes)
            return Refused(SetupFailureReason.LowSpace,
                probe.FreeMegabytes.ToString(CultureInfo.InvariantCulture) + " MiB");

        return serviceUserTaken ? Refused(SetupFailureReason.ServiceUserTaken, "agents-toolkit") : ExistingRefusal(probe.Existing);
    }

    /// <summary>Why a server part already there keeps setup from running (only a clean helps); null when setup may run.</summary>
    public static SetupFailure? ExistingRefusal(ExistingInstall? existing)
    {
        return existing?.Kind switch
        {
            ExistingInstallKind.Foreign => Refused(SetupFailureReason.ForeignInstall, existing.Build ?? ""),
            ExistingInstallKind.Broken => Refused(SetupFailureReason.BrokenInstall, ""),
            ExistingInstallKind.Newer => Refused(SetupFailureReason.NewerInstall, existing.Build ?? ""),
            _ => null
        };
    }

    public static bool IsSupportedOs(string? id, string? version)
    {
        var parsed = VersionOf(version);
        return id switch
        {
            "debian" => parsed is { } debian && debian.Major >= 12,
            "ubuntu" => parsed is { } ubuntu && (ubuntu.Major > 22 || (ubuntu.Major == 22 && ubuntu.Minor >= 4)),
            _ => false
        };
    }

    private static SemanticVersion? GlibcOf(string? text)
    {
        return VersionOf(text);
    }

    /// <summary>"12", "24.04", "2.36" as versions (missing parts 0).</summary>
    private static SemanticVersion? VersionOf(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var parts = text.Trim().Split('.');
        if (parts.Length > 3) return null;

        var numbers = new int[3];
        for (var i = 0; i < parts.Length; i++)
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]))
                return null;

        return new SemanticVersion(numbers[0], numbers[1], numbers[2], "");
    }

    private static SetupFailure Refused(SetupFailureReason reason, string detail)
    {
        return new SetupFailure(reason, detail) { Step = SetupStep.Probe };
    }
}
