using System.Globalization;
using AgentsToolkit.Core.Services.ServerSetup.Records;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Probe;

/// <summary>
///     The probe's facts as <c>probe.sh</c> prints them (<c>agents-toolkit-fact: name=value</c>, then the install record's
///     lines as <c>agents-toolkit-record: …</c>), read into a <see cref="MachineProbe" /> without a session or failure yet.
/// </summary>
public static class ProbeFacts
{
    /// <summary>What <c>record</c> says: no record, one that reads, one that cannot be read by the login.</summary>
    public const string NoRecord = "no";

    public const string RecordThere = "yes";

    /// <param name="owner">This tray install's id, to tell its install from another's.</param>
    /// <param name="build">This tray's build.</param>
    public static MachineProbe Read(StepOutput output, string owner, string build)
    {
        var facts = output.Facts();
        var cpu = Value(facts, "machine");
        return new MachineProbe
        {
            OsId = Value(facts, "os-id"),
            OsVersion = Value(facts, "os-version"),
            OsName = Value(facts, "os-name"),
            Cpu = cpu,
            Architecture = ArchitectureOf(cpu),
            Glibc = Value(facts, "glibc"),
            FreeMegabytes = long.TryParse(Value(facts, "free-kb"), NumberStyles.None, CultureInfo.InvariantCulture,
                out var kb) ? kb / 1024 : 0,
            Systemd = Value(facts, "systemd") == "yes",
            MissingPackages = (Value(facts, "missing") ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            Existing = Existing(output, Value(facts, "record"), owner, build)
        };
    }

    /// <summary>Whether the server has an account named like the service user.</summary>
    public static bool HasServiceUser(StepOutput output)
    {
        return Value(output.Facts(), "service-user") == "yes";
    }

    /// <summary>Whether the login lacks root: the server has no sudo.</summary>
    public static bool HasSudo(StepOutput output)
    {
        return Value(output.Facts(), "sudo") == "yes";
    }

    public static ServerArchitecture? ArchitectureOf(string? cpu)
    {
        return cpu switch
        {
            "x86_64" or "amd64" => ServerArchitecture.X64,
            "aarch64" or "arm64" => ServerArchitecture.Arm64,
            _ => null
        };
    }

    private static ExistingInstall? Existing(StepOutput output, string? record, string owner, string build)
    {
        return record switch
        {
            null or NoRecord => null,
            RecordThere => ExistingInstalls.Of(InstallRecord.Parse(string.Join('\n', output.All(StepOutput.Record))),
                owner, build),
            _ => new ExistingInstall(ExistingInstallKind.Broken)
        };
    }

    private static string? Value(IReadOnlyDictionary<string, string> facts, string name)
    {
        return facts.TryGetValue(name, out var value) && value.Length > 0 ? value : null;
    }
}
