using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps;
using AgentsToolkit.Core.Services.Launch.Helpers;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Launch;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Browsers;

/// <summary>The browsers on this computer and their profiles; opens a subscription's profile or makes a new one.</summary>
public interface IBrowsersService
{
    /// <summary>The browsers found (Chrome, then Edge) with their profiles.</summary>
    BrowserInventory Installed();

    /// <summary>The browser started on the profile.</summary>
    LaunchOutcome Open(BrowserProfile profile);

    /// <summary>
    ///     A new profile for the subscription: the browser started on a new folder named after it (<c>AgentsToolkit-&lt;id&gt;</c>,
    ///     numbered when taken); for Claude with the extension's store page open.
    /// </summary>
    NewBrowserProfile Create(BrowserKind browser, AgentKind agent, string accountId);
}

/// <param name="pathVariable">PATH as the app sees it (a sandbox's stand-in browser is found on it).</param>
/// <param name="programFilesX86">Windows' 32-bit Program Files (Edge's place); null elsewhere.</param>
/// <param name="xdgConfigHome">Linux's <c>$XDG_CONFIG_HOME</c>.</param>
public sealed class BrowsersService(
    HostOs os,
    Machine machine,
    ProcessLauncher launcher,
    ILogger<BrowsersService> logger,
    string? pathVariable,
    string? programFilesX86,
    string? xdgConfigHome) : IBrowsersService
{
    /// <summary>The prefix of a folder the tray makes for a subscription.</summary>
    public const string FolderPrefix = "AgentsToolkit-";

    public BrowserInventory Installed()
    {
        return new BrowserInventory(BrowserKinds.All
            .Where(browser => Program(browser) is not null)
            .Select(browser => new InstalledBrowser(browser, BrowserProfileReader.Read(UserData(browser))))
            .ToList());
    }

    public LaunchOutcome Open(BrowserProfile profile)
    {
        return Start(profile.Browser, profile.Folder, null);
    }

    public NewBrowserProfile Create(BrowserKind browser, AgentKind agent, string accountId)
    {
        var folder = FreeFolder(browser, FolderPrefix + accountId);
        if (folder is null)
            return new NewBrowserProfile(null, new LaunchOutcome.Failed($"Not a profile folder name: {accountId}"));

        var outcome = Start(browser, folder, agent == AgentKind.Claude ? BrowserLocations.ClaudeExtensionPage : null);
        return outcome is LaunchOutcome.Started
            ? new NewBrowserProfile(new BrowserProfile(browser, folder), outcome)
            : new NewBrowserProfile(null, outcome);
    }

    private LaunchOutcome Start(BrowserKind browser, string folder, string? url)
    {
        if (Program(browser) is not { } program)
            return new LaunchOutcome.Failed($"{BrowserKinds.DisplayName(browser)} is not installed.");

        try
        {
            var failure = launcher.Start(BrowserLocations.OpenCommand(os, program, folder, url));
            if (failure is not null) return new LaunchOutcome.Failed(failure);
        }
        catch (ArgumentException error)
        {
            return new LaunchOutcome.Failed(error.Message);
        }

        logger.LogInformation("browsers: opened a {Browser} profile", BrowserKinds.Code(browser));
        return new LaunchOutcome.Started();
    }

    /// <summary>The first of <paramref name="name" />, <c>name-2</c>, … that no profile and no folder has; null for a bad name.</summary>
    private string? FreeFolder(BrowserKind browser, string name)
    {
        if (!BrowserProfile.IsFolder(name)) return null;

        var userData = UserData(browser);
        var taken = BrowserProfileReader.Read(userData).Select(profile => profile.Folder)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var n = 1; n < 100; n++)
        {
            var folder = n == 1 ? name : $"{name}-{n}";
            if (!taken.Contains(folder) && !Directory.Exists(Path.Combine(userData, folder))) return folder;
        }

        return null;
    }

    private string UserData(BrowserKind browser)
    {
        return BrowserLocations.UserDataDir(os, browser, machine, xdgConfigHome);
    }

    /// <summary>The browser's program: on PATH, else where it installs; null when it is not on this computer.</summary>
    private string? Program(BrowserKind browser)
    {
        foreach (var name in BrowserLocations.PathNames(os, browser))
            if (Executables.OnPath(os, name, pathVariable) is { } found)
                return found;

        return BrowserLocations.InstallCandidates(os, browser, machine, programFilesX86)
            .FirstOrDefault(candidate => os == HostOs.MacOS ? Directory.Exists(candidate) : File.Exists(candidate));
    }
}
