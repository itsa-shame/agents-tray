using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Browsers;

/// <summary>
///     Where Chrome and Edge keep their profiles and their program, per OS, and the command that opens a profile. The
///     folders come from <see cref="Machine" />, so a sandbox has its own.
/// </summary>
public static class BrowserLocations
{
    /// <summary>Claude in Chrome's id in the Chrome Web Store (Edge installs it from there too).</summary>
    public const string ClaudeExtensionId = "fcoeoabgfenejglbffodgkkbkcdhcgfn";

    /// <summary>The extension's store page, opened in a profile made for a Claude subscription.</summary>
    public const string ClaudeExtensionPage = "https://chromewebstore.google.com/detail/" + ClaudeExtensionId;

    /// <summary>
    ///     The browser's user data folder, which holds <c>Local State</c> and a folder per profile. Linux:
    ///     <c>$XDG_CONFIG_HOME</c>, else <c>~/.config</c>.
    /// </summary>
    public static string UserDataDir(HostOs os, BrowserKind browser, Machine machine, string? xdgConfigHome)
    {
        return (os, browser) switch
        {
            (HostOs.Windows, BrowserKind.Edge) => Path.Combine(machine.LocalAppData, "Microsoft", "Edge", "User Data"),
            (HostOs.Windows, _) => Path.Combine(machine.LocalAppData, "Google", "Chrome", "User Data"),
            (HostOs.MacOS, BrowserKind.Edge) => Path.Combine(machine.Home, "Library", "Application Support",
                "Microsoft Edge"),
            (HostOs.MacOS, _) => Path.Combine(machine.Home, "Library", "Application Support", "Google", "Chrome"),
            (_, BrowserKind.Edge) => Path.Combine(ConfigHome(machine, xdgConfigHome), "microsoft-edge"),
            _ => Path.Combine(ConfigHome(machine, xdgConfigHome), "google-chrome")
        };
    }

    /// <summary>The program's names looked for on PATH first (a sandbox's stand-in is found there).</summary>
    public static IReadOnlyList<string> PathNames(HostOs os, BrowserKind browser)
    {
        return (os, browser) switch
        {
            (HostOs.Windows, BrowserKind.Edge) => ["msedge.exe"],
            (HostOs.Windows, _) => ["chrome.exe"],
            (HostOs.MacOS, _) => [],
            (_, BrowserKind.Edge) => ["microsoft-edge-stable", "microsoft-edge"],
            _ => ["google-chrome-stable", "google-chrome"]
        };
    }

    /// <summary>
    ///     Where the browser is installed when it is not on PATH: Windows' Program Files folders (and Chrome's per-user
    ///     install), the app bundle on macOS. Linux has none: a browser there is on PATH.
    /// </summary>
    /// <param name="programFilesX86">Windows' 32-bit Program Files, where Edge lives; null when there is none.</param>
    public static IReadOnlyList<string> InstallCandidates(HostOs os, BrowserKind browser, Machine machine,
        string? programFilesX86)
    {
        string[] programFiles = programFilesX86 is { Length: > 0 } x86 ? [machine.ProgramFiles, x86] : [machine.ProgramFiles];
        return (os, browser) switch
        {
            (HostOs.Windows, BrowserKind.Edge) => programFiles
                .Select(root => Path.Combine(root, "Microsoft", "Edge", "Application", "msedge.exe"))
                .ToList(),
            (HostOs.Windows, _) => programFiles.Append(machine.LocalAppData)
                .Select(root => Path.Combine(root, "Google", "Chrome", "Application", "chrome.exe"))
                .ToList(),
            (HostOs.MacOS, BrowserKind.Edge) =>
            [
                Path.Combine(machine.SystemRoot, "Applications", "Microsoft Edge.app"),
                Path.Combine(machine.Home, "Applications", "Microsoft Edge.app")
            ],
            (HostOs.MacOS, _) =>
            [
                Path.Combine(machine.SystemRoot, "Applications", "Google Chrome.app"),
                Path.Combine(machine.Home, "Applications", "Google Chrome.app")
            ],
            _ => []
        };
    }

    /// <summary>
    ///     The browser started on the profile, with <paramref name="url" /> in a new window when one is given; a profile
    ///     folder that is not there yet is made by the browser. macOS starts the app bundle through <c>open -na</c>, so a
    ///     running browser gets the window.
    /// </summary>
    public static ProcessStartSpec OpenCommand(HostOs os, string program, string folder, string? url)
    {
        if (!BrowserProfile.IsFolder(folder))
            throw new ArgumentException($"Not a browser profile folder: {folder}", nameof(folder));

        string[] browserArguments = url is null
            ? [$"--profile-directory={folder}"]
            : [$"--profile-directory={folder}", url];
        return os == HostOs.MacOS
            ? new ProcessStartSpec("/usr/bin/open", ["-na", program, "--args", .. browserArguments],
                ProcessStartSpec.NoEnvironment, null)
            : new ProcessStartSpec(program, browserArguments, ProcessStartSpec.NoEnvironment, null);
    }

    private static string ConfigHome(Machine machine, string? xdgConfigHome)
    {
        return !string.IsNullOrWhiteSpace(xdgConfigHome) && Path.IsPathRooted(xdgConfigHome)
            ? xdgConfigHome
            : Path.Combine(machine.Home, ".config");
    }
}
