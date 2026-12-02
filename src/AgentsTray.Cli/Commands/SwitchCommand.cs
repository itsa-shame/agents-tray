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
internal sealed class SwitchCommand(AppPaths paths) : Command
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
        var versions = new AgentVersions(paths,
            () => new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Accounts, http);
        var name = AgentKinds.DisplayName(agent);
        var install = versions.Scanner.Scan(agent).Find(path)
                      ?? throw new CommandFailure($"{name} is not installed at {path}.");

        // The method as text: the file's {Message:lj} would quote an enum (JSON) where the terminal does not.
        logger.LogInformation("Agents tray: {Agent} ({Method}) {From} -> {To}", name, install.Method.ToString(),
            install.Version ?? "?", version);
        logger.LogInformation("{Path}", install.Executable);

        var plan = SwitchPlans.For(install, version, versions.Os, tool => versions.FindTool(tool, install.Executable));
        int code;
        try
        {
            code = plan switch
            {
                SwitchPlan.Run run => RunVisibly(run, logger),
                SwitchPlan.ReplaceAgy => await ReplaceAgyAsync(versions, install, version, logger),
                _ => throw new CommandFailure(WhyNot(plan))
            };
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or HttpRequestException
                                            or InvalidDataException
                                            or TaskCanceledException or ArgumentException or Win32Exception)
        {
            throw new CommandFailure(failure.Message, cause: failure);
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

        return code;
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
            var build = await versions.Feeds.AgyBuildAsync(version, CancellationToken.None)
                        ?? throw new CommandFailure(
                            $"No download of the Antigravity CLI {version} is known for this system.");
            staged = await DownloadAsync(versions.StagingDir, build, logger);
        }

        try
        {
            logger.LogInformation("Replacing {Path}", install.Executable);
            versions.Swap.Install(install.Executable, install.Version, staged);
            return ExitCodes.Ok;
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