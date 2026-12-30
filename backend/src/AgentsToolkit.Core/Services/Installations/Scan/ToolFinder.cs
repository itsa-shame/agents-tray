using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;

namespace AgentsToolkit.Core.Services.Installations.Scan;

/// <summary>Finds a tool's executable by name, the way a terminal would, plus the places a GUI app's short PATH misses.</summary>
public static class ToolFinder
{
    /// <summary>Beside <paramref name="near" /> first (npm next to node), then PATH and the usual folders.</summary>
    public static string? Find(InstallEnvironment env, string tool, string? near)
    {
        var folders = new List<string>();
        if (near is not null && Path.GetDirectoryName(near) is { } beside) folders.Add(beside);

        folders.AddRange(env.PathEntries);
        if (env.Os == HostOs.Windows)
            folders.AddRange(new[]
            {
                env.ProgramFiles is { } programs ? Path.Combine(programs, "nodejs") : null,
                env.LocalAppData is { } local ? Path.Combine(local, "Microsoft", "WindowsApps") : null,
                Path.Combine(env.Home, ".bun", "bin")
            }.OfType<string>());
        else
            folders.AddRange([
                .. env.BrewPrefixes.Select(prefix => Path.Combine(prefix, "bin")), env.System("usr", "bin"),
                Path.Combine(env.Home, ".bun", "bin"), Path.Combine(env.Home, ".npm-global", "bin")
            ]);

        return folders
            .SelectMany(folder => InstallFinders.CommandFiles(env.Os, tool).Select(file => Path.Combine(folder, file)))
            .FirstOrDefault(File.Exists);
    }
}