using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Scan;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Tests.Services.Installations;

/// <summary>A fake machine for the install scanner: a home, app-data folders and a system root under one temp folder.</summary>
public sealed class ScannerFixture : IDisposable
{
    private readonly TempDir _dir = new();

    public ScannerFixture(HostOs os)
    {
        Os = os;
        Directory.CreateDirectory(Home);
    }

    public HostOs Os { get; }

    public string Home => _dir.Combine("home");

    public string LocalAppData => _dir.Combine("local");

    public string AppData => _dir.Combine("roaming");

    public string ProgramFiles => _dir.Combine("programs");

    public string Root => _dir.Combine("root");

    public string Backups => _dir.Combine("backups");

    public List<string> PathEntries { get; } = [];

    public Dictionary<string, string> UninstallVersions { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, string> ProbedVersions { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Probed { get; } = [];

    public string? CodexHome { get; set; }

    public string? XdgDataHome { get; set; }

    public void Dispose()
    {
        _dir.Dispose();
    }

    public string Combine(params string[] parts)
    {
        return _dir.Combine(parts);
    }

    /// <summary>Writes a file under the fixture (path parts relative to its root folder).</summary>
    public string File(string content, params string[] parts)
    {
        var path = _dir.Combine(parts);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, content);
        return path;
    }

    public InstallScanner Scanner()
    {
        return new InstallScanner(Environment(), new FakeProbe(this), new FakeRegistry(this));
    }

    public AgentInstalls Scan(AgentKind agent)
    {
        return Scanner().Scan(TestAgents.Find(agent));
    }

    public InstallEnvironment Environment()
    {
        return new InstallEnvironment(Os, Home, LocalAppData, AppData, ProgramFiles, PathEntries)
        {
            CodexHome = CodexHome,
            XdgDataHome = XdgDataHome,
            SystemRoot = Root,
            HomebrewPrefixes = [Combine("brew")],
            AgyBackups = Backups
        };
    }

    private sealed class FakeProbe(ScannerFixture fixture) : IVersionProbe
    {
        public string? Version(AgentKind agent, string executable)
        {
            fixture.Probed.Add(executable);
            return fixture.ProbedVersions.GetValueOrDefault(executable);
        }
    }

    private sealed class FakeRegistry(ScannerFixture fixture) : IUninstallRegistry
    {
        public string? DisplayVersion(string keyName)
        {
            return fixture.UninstallVersions.GetValueOrDefault(keyName);
        }
    }
}