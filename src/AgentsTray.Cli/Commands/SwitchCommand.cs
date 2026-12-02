using System.ComponentModel;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.IO;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Runs in the terminal the versions page opens: moves one install of an agent to another version with the install
///     method's own command (shown before it runs, so its questions and progress are the user's to see), or, for the
///     Antigravity CLI's script install, downloads the build, checks its hash and swaps the binary. The install is looked
///     up again by a fresh scan, so only a real install of the agent can be the target. Waits for Enter at the end.
/// </summary>
internal static class SwitchCommand
{
    public static async Task<int> RunAsync(string[] args, AppPaths paths, ILogger logger)
    {
        if (!TryParse(args, out var agent, out var path, out var version, out var error))
            return Finish(error, 2, logger);

        using var http = new HttpText();
        var versions = new AgentVersions(paths,
            () => new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Accounts, http);
        var name = AgentKinds.DisplayName(agent);
        var install = versions.Scanner.Scan(agent).Find(path);
        if (install is null) return Finish($"{name} is not installed at {path}.", 1, logger);

        // The method as text: the file's {Message:lj} would quote an enum (JSON) where the terminal does not.
        logger.LogInformation("Agents tray: {Agent} ({Method}) {From} -> {To}", name, install.Method.ToString(),
            install.Version ?? "?", version);
        logger.LogInformation("{Path}", install.Executable);
        Console.CancelKeyPress += (_, e) => e.Cancel = true;

        int code;
        try
        {
            code =
                SwitchPlans.For(install, version, versions.Os,
                        tool => versions.FindTool(tool, install.Executable)) switch
                    {
                        SwitchPlan.Run run => VisibleCommand.Run(run, logger),
                        SwitchPlan.ReplaceAgy => await ReplaceAgyAsync(versions, install, version, logger),
                        SwitchPlan.Unsupported unsupported => Report(unsupported, logger),
                        _ => 1
                    };
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or HttpRequestException
                                            or InvalidDataException
                                            or TaskCanceledException or ArgumentException or Win32Exception)
        {
            return Finish(failure.Message, 1, logger, failure);
        }

        var now = versions.Scanner.Scan(agent).Find(path)?.Version;
        if (now == version)
            logger.LogInformation("Done: {Agent} {Version}.", name, now);
        else
            logger.LogWarning("The install reports {Version} now.", now ?? "no version");

        if (install.Updates == UpdateOwner.Agent && !versions.Freeze.State(agent).IsFrozen)
        {
            logger.LogWarning(
                "Its updates are not frozen: it may update itself again. Freeze them on the tray's versions page.");
        }

        return Finish(null, code, logger);
    }

    /// <summary>
    ///     A kept backup of the version, else its build (checked against its hash), in place of the script install's
    ///     binary.
    /// </summary>
    private static async Task<int> ReplaceAgyAsync(AgentVersions versions, AgentInstall install, string version,
        ILogger logger)
    {
        var staged = versions.Swap.Backup(version);
        if (staged is not null)
        {
            logger.LogInformation("Using the copy of {Version} kept by the tray.", version);
        }
        else
        {
            var build = await versions.Feeds.AgyBuildAsync(version, CancellationToken.None);
            if (build is null)
            {
                logger.LogError("No download of the Antigravity CLI {Version} is known for this system.", version);
                return 1;
            }

            staged = await DownloadAsync(versions.StagingDir, build, logger);
        }

        try
        {
            logger.LogInformation("Replacing {Path}", install.Executable);
            versions.Swap.Install(install.Executable, install.Version, staged);
            return 0;
        }
        finally
        {
            if (staged.StartsWith(versions.StagingDir, StringComparison.OrdinalIgnoreCase))
                SharedFile.TryDelete(staged);
        }
    }

    private static async Task<string> DownloadAsync(string staging, AgyBuild build, ILogger logger)
    {
        Directory.CreateDirectory(staging);
        var name = Path.GetFileName(new Uri(build.Url).AbsolutePath);
        var file = Path.Combine(staging, name);
        logger.LogInformation("> download {Url}", build.Url);
        var shown = -1L;
        await HttpText.DownloadAsync(new Uri(build.Url), file, (done, total) =>
        {
            // Every tenth of the size (every 25 MB when the size is not known).
            var step = total is > 0 ? done * 10 / total.Value : done / (25L * 1024 * 1024);
            if (step == shown) return;

            shown = step;
            var megabytes = done / (1024 * 1024);
            if (total is { } size)
                logger.LogInformation("  {Done} / {Total} MB", megabytes, size / (1024 * 1024));
            else
                logger.LogInformation("  {Done} MB", megabytes);
        }, CancellationToken.None);
        if (!AgyBinarySwap.HashMatches(file, build))
        {
            SharedFile.TryDelete(file);
            throw new InvalidDataException("The download does not match its published hash; nothing was replaced.");
        }

        logger.LogInformation("  {HashKind} checked.", build.HashKind.ToString());
        if (!name.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)) return file;

        var extracted = AgyBinarySwap.Extract(file, "antigravity", Path.Combine(staging, "extract"));
        SharedFile.TryDelete(file);
        return extracted;
    }

    private static int Report(SwitchPlan.Unsupported unsupported, ILogger logger)
    {
        switch (unsupported.Reason)
        {
            case SwitchBlock.HomebrewKeepsNewest:
                logger.LogError(
                    "Homebrew keeps only the newest version of a cask; this install cannot go to another one.");
                break;
            case SwitchBlock.SystemPackage:
                logger.LogError("This install belongs to the system's package manager; pick its version there.");
                break;
            case SwitchBlock.ToolMissing:
                logger.LogError("{Tool} was not found on PATH.", unsupported.Tool);
                break;
            default:
                logger.LogError("The tray does not know how this install got here, so it cannot change its version.");
                break;
        }

        return 1;
    }

    private static bool TryParse(string[] args, out AgentKind agent, out string path, out string version,
        out string error)
    {
        agent = AgentKind.Claude;
        path = "";
        version = "";
        error = "";
        for (var i = 0; i < args.Length; i++)
        {
            var value = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--agent" when AgentKinds.Parse(value) is { } parsed:
                    agent = parsed;
                    i++;
                    break;
                case "--install" when value is not null && Path.IsPathFullyQualified(value):
                    path = value;
                    i++;
                    break;
                case "--to" when SemanticVersion.Parse(value) is { } parsed:
                    version = parsed.ToString();
                    i++;
                    break;
                default:
                    error = $"Unexpected argument: {args[i]}";
                    return false;
            }
        }

        if (path.Length == 0 || version.Length == 0)
        {
            error = "switch needs --install <path> and --to <version>.";
            return false;
        }

        return true;
    }

    private static int Finish(string? problem, int code, ILogger logger, Exception? error = null)
    {
        if (problem is not null) logger.LogError(error, "{Problem}", problem);

        logger.LogInformation("Press Enter to close this window.");
        Console.ReadLine();
        return code;
    }
}