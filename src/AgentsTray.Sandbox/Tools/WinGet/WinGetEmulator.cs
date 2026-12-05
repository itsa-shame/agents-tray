using AgentsTray.Sandbox.Net;

namespace AgentsTray.Sandbox.Tools.WinGet;

/// <summary>
///     Plays WinGet for portable packages, which is how the agents' WinGet packages install: <c>winget --version</c>;
///     <c>winget install --id &lt;id&gt; [--version v] [--force]</c> reads the package's manifest from the source
///     (<see cref="WinGetSource" />), downloads its installer, checks its sha256 and installs it
///     (<see cref="PortablePackage" />); <c>winget uninstall --id &lt;id&gt;</c> removes it. Prints what WinGet prints and
///     exits with its error codes. Runs only in a sandbox, where the real WinGet would install into the user's own
///     profile and registry.
/// </summary>
public sealed class WinGetEmulator(IReadOnlyList<string> args)
{
    public const string Version = "v1.12.350";

    /// <summary>APPINSTALLER_CLI_ERROR_NO_APPLICATIONS_FOUND (0x8A150014).</summary>
    public const int NoPackageFound = -1978335212;

    /// <summary>APPINSTALLER_CLI_ERROR_INSTALLER_HASH_MISMATCH (0x8A150011).</summary>
    public const int HashMismatch = -1978335215;

    /// <summary>APPINSTALLER_CLI_ERROR_UPDATE_NOT_APPLICABLE (0x8A15002B).</summary>
    public const int NoUpgrade = -1978335189;

    /// <summary>APPINSTALLER_CLI_ERROR_INVALID_CL_ARGUMENTS (0x8A150001).</summary>
    public const int BadArguments = -1978335231;

    /// <summary>APPINSTALLER_CLI_ERROR_DOWNLOAD_FAILED (0x8A150008).</summary>
    public const int DownloadFailed = -1978335224;

    public async Task<int> RunAsync()
    {
        var line = WinGetCommandLine.Parse(args);
        if (line?.Command == WinGetCommandLine.ShowVersion)
        {
            Console.WriteLine(Version);
            return 0;
        }

        if (line?.Id is not { Length: > 0 } id)
        {
            Console.Error.WriteLine(
                "Argument name was not recognized for the current command (sandbox-emulator plays install and uninstall --id).");
            return BadArguments;
        }

        if (SandboxHome.Home() is not { } home) return SandboxHome.OutsideSandbox;

        var localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA") is { Length: > 0 } local
            ? local
            : Path.Combine(home, "AppData", "Local");
        var package = new PortablePackage(localAppData, id);
        return line.Command == WinGetCommandLine.Install
            ? await InstallAsync(line, package)
            : Uninstall(id, package);
    }

    private static async Task<int> InstallAsync(WinGetCommandLine line, PortablePackage package)
    {
        using var cloud = Cloud.FromEnvironment();
        var manifest = await new WinGetSource(cloud).ManifestAsync(line.Id!, line.Version);
        if (manifest?.ForThisMachine() is not { } installer)
        {
            Console.WriteLine(line.Version is null
                ? "No package found matching input criteria."
                : $"No version found matching: {line.Version}");
            return NoPackageFound;
        }

        Console.WriteLine($"Found {manifest.Name} [{manifest.Id}] Version {manifest.Version}");
        if (!line.Force && package.InstalledVersion() == manifest.Version)
        {
            Console.WriteLine("Found an existing package already installed. Trying to upgrade the installed package...");
            Console.WriteLine("No available upgrade found.");
            Console.WriteLine("No newer package versions are available from the configured sources.");
            return NoUpgrade;
        }

        Console.WriteLine("This application is licensed to you by its owner.");
        Console.WriteLine("Microsoft is not responsible for, nor does it grant any licenses to, third-party packages.");
        Console.WriteLine($"Downloading {installer.Url}");
        var download = Path.Combine(Path.GetTempPath(), "WinGet", $"{manifest.Id}.{manifest.Version}",
            Path.GetFileName(new Uri(installer.Url).AbsolutePath));
        if (!await Download.ToFileAsync(cloud, installer.Url, download, WinGetSource.Headers))
        {
            Console.WriteLine("Download request status is not success.");
            return DownloadFailed;
        }

        try
        {
            if (!string.Equals(ExecutableFile.Sha256(download), installer.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Installer hash does not match; this cannot be overridden when running as admin");
                return HashMismatch;
            }

            Console.WriteLine("Successfully verified installer hash");
            Console.WriteLine("Starting package install...");
            foreach (var message in package.Install(download, installer)) Console.WriteLine(message);
            Console.WriteLine("Successfully installed");
            return 0;
        }
        finally
        {
            ExecutableFile.TryDelete(download);
        }
    }

    private static int Uninstall(string id, PortablePackage package)
    {
        if (!package.IsInstalled)
        {
            Console.WriteLine("No installed package found matching input criteria.");
            return NoPackageFound;
        }

        Console.WriteLine($"Found {id} [{id}]");
        Console.WriteLine("Starting package uninstall...");
        package.Uninstall();
        Console.WriteLine("Successfully uninstalled");
        return 0;
    }
}
