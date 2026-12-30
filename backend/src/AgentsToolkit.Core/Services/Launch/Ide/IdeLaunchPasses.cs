using System.Globalization;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Paths;

namespace AgentsToolkit.Core.Services.Launch.Ide;

/// <summary>
///     The one-time passes of IDE launches (docs/protocol/ide-helpers.md): written with a launch, used up by the CLI's
///     <c>run --launch &lt;id&gt;</c>, so a terminal an IDE restores and runs again starts nothing.
/// </summary>
public sealed class IdeLaunchPasses(AppPaths paths)
{
    /// <summary>A launch no helper opened within this time is dropped: the launch did not happen.</summary>
    public static readonly TimeSpan PickUpTime = TimeSpan.FromMinutes(3);

    /// <summary>How long a launch's pass is good: the pick-up time and a margin for the terminal to start the CLI.</summary>
    public static readonly TimeSpan PassLifetime = PickUpTime + TimeSpan.FromMinutes(1);

    /// <summary>A new launch's id: 32 lower-case hex digits.</summary>
    public static string NewId()
    {
        return Guid.NewGuid().ToString("N");
    }

    /// <summary>The launch's pass. Passes older than <see cref="PassLifetime" /> are swept on the way.</summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder is not writable.</exception>
    public void WritePass(string id, DateTimeOffset now)
    {
        Directory.CreateDirectory(paths.IdeLaunchesDir);
        foreach (var stale in Directory.GetFiles(paths.IdeLaunchesDir)
                     .Where(file => now - File.GetLastWriteTimeUtc(file) > PassLifetime))
            SharedFile.TryDelete(stale);
        SharedFile.WriteAllTextAtomic(PassOf(id),
            now.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture));
    }

    /// <summary>
    ///     Uses up the launch's pass: true when it was there and younger than <see cref="PassLifetime" />. False for a launch
    ///     this tray did not just ask for, as when an IDE restores an old terminal and runs its command again.
    /// </summary>
    public bool TakePass(string id, DateTimeOffset now)
    {
        var pass = PassOf(id);
        if (!File.Exists(pass)) return false;

        var fresh = now - File.GetLastWriteTimeUtc(pass) <= PassLifetime;
        return SharedFile.TryDelete(pass) && fresh;
    }

    /// <summary>The pass of a launch that did not happen (no helper opened it, the IDE did not start).</summary>
    public void DropPass(string id)
    {
        SharedFile.TryDelete(PassOf(id));
    }

    private string PassOf(string id)
    {
        return Path.Combine(paths.IdeLaunchesDir, id);
    }
}
