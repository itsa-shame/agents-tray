using System.Text.Json;
using AgentsTray.Core.Agents;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;

namespace AgentsTray.Core.Versions;

/// <summary>
/// Asks an executable for its version with <c>--version</c>, once per file: the answer is kept with the file's size and
/// time (<c>&lt;data&gt;/versions/probes.json</c>), so a scan runs the agent again only after it was replaced. The agents'
/// updaters are switched off for the call (<c>AGY_CLI_DISABLE_AUTO_UPDATE</c>, <c>DISABLE_AUTOUPDATER</c>): asking
/// for a version must never update anything. Not thread-safe: one scan at a time.
/// </summary>
public sealed class CachedVersionProbe(ICommandRunner runner, string cacheFile) : IVersionProbe
{
    private static readonly IReadOnlyDictionary<string, string?> QuietEnvironment = new Dictionary<string, string?>
    {
        [UpdateFreeze.AgyVariable] = "true",
        [ClaudeUpdateSettings.Variable] = "1",
    };

    private Dictionary<string, Entry>? _entries;

    public string? Version(AgentKind agent, string executable)
    {
        var stamp = Stamp(executable);
        if (stamp is null)
        {
            return null;
        }

        var entries = _entries ??= Load();
        if (entries.TryGetValue(executable, out var known) && known.Length == stamp.Value.Length && known.Ticks == stamp.Value.Ticks)
        {
            return known.Version;
        }

        var result = runner.Run(new ProcessStartSpec(executable, ["--version"], QuietEnvironment, null));
        var version = result.Succeeded ? SemanticVersion.Find(result.Output)?.ToString() ?? SemanticVersion.Find(result.Error)?.ToString() : null;
        entries[executable] = new Entry(stamp.Value.Length, stamp.Value.Ticks, version);
        Save(entries);
        return version;
    }

    private sealed record Entry(long Length, long Ticks, string? Version);

    /// <summary>The size and write time of the file itself (through links).</summary>
    private static (long Length, long Ticks)? Stamp(string executable)
    {
        try
        {
            var info = new FileInfo(executable);
            var target = info.LinkTarget is null ? info : info.ResolveLinkTarget(returnFinalTarget: true) as FileInfo ?? info;
            return target.Exists ? (target.Length, target.LastWriteTimeUtc.Ticks) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private Dictionary<string, Entry> Load()
    {
        var entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        using var document = JsonRead.TryParse(VersionFiles.TryRead(cacheFile));
        if (document is null || !document.RootElement.IsObject())
        {
            return entries;
        }

        foreach (var item in document.RootElement.EnumerateObject())
        {
            if (item.Value.IsObject() && item.Value.Long("length") is { } length && item.Value.Long("ticks") is { } ticks)
            {
                entries[item.Name] = new Entry(length, ticks, SemanticVersion.Parse(item.Value.Str("version"))?.ToString());
            }
        }

        return entries;
    }

    private void Save(Dictionary<string, Entry> entries)
    {
        var model = entries.ToDictionary(
            entry => entry.Key,
            entry => new Dictionary<string, object?>
            {
                ["length"] = entry.Value.Length,
                ["ticks"] = entry.Value.Ticks,
                ["version"] = entry.Value.Version,
            });
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cacheFile)!);
            SharedFile.WriteAllTextAtomic(cacheFile, JsonSerializer.Serialize(model, JsonOptions.Indented));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // A cache that cannot be written only means asking again next time.
        }
    }
}

/// <summary>The version WinGet's uninstall entry records (HKCU, then HKLM); nothing on other systems.</summary>
public sealed class WindowsUninstallRegistry : IUninstallRegistry
{
    private const string Uninstall = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\";

    public string? DisplayVersion(string keyName)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        foreach (var hive in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
        {
            try
            {
                using var key = hive.OpenSubKey(Uninstall + keyName);
                if (key?.GetValue("DisplayVersion") is string version)
                {
                    return version;
                }
            }
            catch (Exception error) when (error is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
                // Unreadable entry: try the next hive.
            }
        }

        return null;
    }
}
