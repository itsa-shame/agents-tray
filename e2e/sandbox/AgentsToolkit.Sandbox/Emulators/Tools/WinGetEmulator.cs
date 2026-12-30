using AgentsToolkit.Core.IO;
using AgentsToolkit.Sandbox.Clients.Net;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.WinGet;
using AgentsToolkit.Sandbox.Services.WinGet.Models;
using AgentsToolkit.Sandbox.Storage;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     Plays WinGet for portable packages, which is how the agents' WinGet packages install: <c>winget --version</c>;
///     <c>winget install --id &lt;id&gt; [--version v] [--force]</c> reads the package's manifest from the source
///     (<see cref="WinGetSource" />), downloads its installer, checks its sha256 and installs it
///     (<see cref="PortablePackage" />); <c>winget uninstall --id &lt;id&gt;</c> removes it. Prints what WinGet prints, on
///     the stream WinGet prints it (its failures too go to stdout), and exits with its error codes. Runs only in a
///     sandbox, where the real WinGet would install into the user's own profile and registry.
/// </summary>
public sealed class WinGetEmulator(EmulatorContext context) : IEmulator
{
    public const string Name = "winget";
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

    private readonly ILogger _logger = context.Logs.CreateLogger<WinGetEmulator>();

    public async Task<int> RunAsync()
    {
        var line = WinGetCommandLine.Parse(context.Args);
        if (line?.Command == WinGetCommandLine.ShowVersion)
        {
            _logger.LogInformation("{Version}", Version);
            return 0;
        }

        if (line?.Id is not { Length: > 0 } id)
        {
            _logger.LogError(
                "Argument name was not recognized for the current command (sandbox-emulator plays install and uninstall --id).");
            return BadArguments;
        }

        if (SandboxHome.Home(_logger) is not { } home) return ExitCodes.OutsideSandbox;

        var localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA") is { Length: > 0 } local
            ? local
            : Path.Combine(home, "AppData", "Local");
        var package = new PortablePackage(localAppData, id, SandboxUserEnvironment.Open(_logger));
        return line.Command == WinGetCommandLine.Install
            ? await InstallAsync(line, package)
            : Uninstall(id, package);
    }

    private async Task<int> InstallAsync(WinGetCommandLine line, PortablePackage package)
    {
        var manifest = await new WinGetSource(context.Cloud).ManifestAsync(line.Id!, line.Version);
        if (manifest?.ForThisMachine() is not { } installer)
        {
            if (line.Version is null)
                _logger.LogInformation("No package found matching input criteria.");
            else
                _logger.LogInformation("No version found matching: {Version}", line.Version);
            return NoPackageFound;
        }

        _logger.LogInformation("Found {Name} [{Id}] Version {Version}", manifest.Name, manifest.Id, manifest.Version);
        if (!line.Force && package.InstalledVersion() == manifest.Version)
        {
            _logger.LogInformation("Found an existing package already installed. Trying to upgrade the installed package...");
            _logger.LogInformation("No available upgrade found.");
            _logger.LogInformation("No newer package versions are available from the configured sources.");
            return NoUpgrade;
        }

        _logger.LogInformation("This application is licensed to you by its owner.");
        _logger.LogInformation(
            "Microsoft is not responsible for, nor does it grant any licenses to, third-party packages.");
        _logger.LogInformation("Downloading {Url}", installer.Url);
        var download = Path.Combine(Path.GetTempPath(), "WinGet", $"{manifest.Id}.{manifest.Version}",
            Path.GetFileName(new Uri(installer.Url).AbsolutePath));
        if (!await Download.ToFileAsync(context.Cloud, installer.Url, download, WinGetSource.Headers))
        {
            _logger.LogInformation("Download request status is not success.");
            return DownloadFailed;
        }

        try
        {
            if (!string.Equals(ExecutableFile.Sha256(download), installer.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Installer hash does not match; this cannot be overridden when running as admin");
                return HashMismatch;
            }

            _logger.LogInformation("Successfully verified installer hash");
            _logger.LogInformation("Starting package install...");
            foreach (var message in package.Install(download, installer)) _logger.LogInformation("{Message}", message);
            _logger.LogInformation("Successfully installed");
            return 0;
        }
        finally
        {
            SharedFile.TryDelete(download);
        }
    }

    private int Uninstall(string id, PortablePackage package)
    {
        if (!package.IsInstalled)
        {
            _logger.LogInformation("No installed package found matching input criteria.");
            return NoPackageFound;
        }

        _logger.LogInformation("Found {Name} [{Id}]", id, id);
        _logger.LogInformation("Starting package uninstall...");
        package.Uninstall();
        _logger.LogInformation("Successfully uninstalled");
        return 0;
    }
}
