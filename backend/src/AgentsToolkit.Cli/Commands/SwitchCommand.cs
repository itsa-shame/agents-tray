using System.ComponentModel;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Installations;
using AgentsToolkit.Core.Services.Installations.Feeds;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Versions;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     Runs in the terminal the versions page opens: moves one install of an agent to another version with the install
///     method's own command (shown before it runs, so its questions and progress are the user's to see), or, for the
///     Antigravity CLI's script install, downloads the build, checks its hash and swaps the binary. The install is looked
///     up again by a fresh scan, so only a real install of the agent can be the target. Waits for Enter at the end.
/// </summary>
internal sealed class SwitchCommand(AppPaths paths, IAgentsService agents) : Command
{
    public override string Name => "switch";

    public override string Usage =>
        """
        switch --agent claude|codex|antigravity --install <path> --to <version>
            Moves that install of the agent to the version with its install method's own command (shown before it
            runs); waits for Enter at the end.
        """;

    public override CommandWindow Window => CommandWindow.ToolWindow;

    protected override IReadOnlyCollection<string> Options => ["--agent", "--install", "--to"];

    protected override async Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var agent = arguments.Agent();
        var path = arguments.Required("--install", Path.IsPathFullyQualified, "a full path");
        var version = SemanticVersion.Parse(arguments.Required("--to"))?.ToString()
                      ?? throw arguments.BadValue("--to", "a version such as 2.1.3");

        using var http = new HttpText();
        var installations = InstallationFor(paths, agents, http, logger);
        var name = AgentKinds.DisplayName(agent);
        var install = installations.Scan(agent).Find(path)
                      ?? throw new CommandFailure($"{name} is not installed at {path}.");

        logger.LogInformation("Agents Toolkit: {Agent} ({Method}) {From} -> {To}", name,
            InstallMethodNames.Of(install.Method), install.Version ?? "?", version);
        logger.LogInformation("{Path}", install.Executable);

        var plan = installations.PlanSwitch(install, version);
        int code;
        try
        {
            code = plan switch
            {
                SwitchPlan.Run run => RunVisibly(run, logger),
                SwitchPlan.ReplaceAgy => await ReplaceAgyAsync(installations, install, version, logger),
                _ => throw new CommandFailure(WhyNot(plan))
            };
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or HttpRequestException
                                            or InvalidDataException
                                            or TaskCanceledException or ArgumentException or Win32Exception)
        {
            throw new CommandFailure(failure.Message, cause: failure);
        }

        var now = installations.Scan(agent).Find(path)?.Version;
        if (now == version)
            logger.LogInformation("Done: {Agent} {Version}.", name, now);
        else
            logger.LogWarning("The install reports {Version} now.", now ?? "no version");

        if (install.Updates == UpdateOwner.Agent && !installations.FreezeOf(agent).IsFrozen)
        {
            logger.LogWarning(
                "Its updates are not frozen: it may update itself again. Freeze them on the tray's versions page.");
        }

        return code;
    }

    /// <summary>
    ///     A kept backup of the version, else its build (checked against its hash), in place of the script install's
    ///     binary.
    /// </summary>
    private static async Task<int> ReplaceAgyAsync(IInstallationService installations, AgentInstall install,
        string version, ILogger logger)
    {
        var staged = installations.AgySwap.Backup(version);
        if (staged is not null)
        {
            logger.LogInformation("Using the copy of {Version} kept by the tray.", version);
        }
        else
        {
            var build = await installations.AgyBuildAsync(version, CancellationToken.None)
                        ?? throw new CommandFailure(
                            $"No download of the Antigravity CLI {version} is known for this system.");
            staged = await DownloadAsync(installations.StagingDir, build, logger);
        }

        try
        {
            logger.LogInformation("Replacing {Path}", install.Executable);
            installations.AgySwap.Install(install.Executable, install.Version, staged);
            return ExitCodes.Ok;
        }
        finally
        {
            if (staged.StartsWith(installations.StagingDir, StringComparison.OrdinalIgnoreCase))
                SharedFile.TryDelete(staged);
        }
    }

    internal static async Task<string> DownloadAsync(string staging, AgyBuild build, ILogger logger)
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

        logger.LogInformation("  {HashKind} checked.", build.HashKind);
        if (!name.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)) return file;

        var extracted = AgyBinarySwap.Extract(file, "antigravity", Path.Combine(staging, "extract"));
        SharedFile.TryDelete(file);
        return extracted;
    }

    private static string WhyNot(SwitchPlan plan)
    {
        return plan switch
        {
            SwitchPlan.Unsupported { Reason: SwitchBlock.HomebrewKeepsNewest } =>
                "Homebrew keeps only the newest version of a cask; this install cannot go to another one.",
            SwitchPlan.Unsupported { Reason: SwitchBlock.SystemPackage } =>
                "This install belongs to the system's package manager; pick its version there.",
            SwitchPlan.Unsupported { Reason: SwitchBlock.ToolMissing } missing =>
                $"{missing.Tool} was not found on PATH.",
            _ => "The tray does not know how this install got here, so it cannot change its version."
        };
    }
}