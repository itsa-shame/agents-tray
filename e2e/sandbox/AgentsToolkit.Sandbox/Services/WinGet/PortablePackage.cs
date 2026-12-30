using System.IO.Compression;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.WinGet.Models;
using AgentsToolkit.Sandbox.Storage;

namespace AgentsToolkit.Sandbox.Services.WinGet;

/// <summary>
///     A WinGet portable package in the user's scope: its executable in
///     <c>%LOCALAPPDATA%\Microsoft\WinGet\Packages\&lt;id&gt;_Microsoft.Winget.Source_8wekyb3d8bbwe</c> (unpacked from a
///     zip when the installer is one), and the command's link in <c>…\WinGet\Links</c>, a folder WinGet adds to the
///     user's PATH. Where a link cannot be made, WinGet puts the package's own folder on PATH instead. WinGet's uninstall
///     entry in the registry is left out: a sandbox reads no registry, and the build tells its version.
/// </summary>
/// <param name="userEnvironment">Where the PATH entries go; null leaves PATH as it is.</param>
public sealed class PortablePackage(string localAppData, string id, SandboxUserEnvironment? userEnvironment)
{
    public string WinGetRoot => Path.Combine(localAppData, "Microsoft", "WinGet");

    public string Folder => Path.Combine(WinGetRoot, "Packages", id + SourceSuffix);

    public string LinksDir => Path.Combine(WinGetRoot, "Links");

    public bool IsInstalled => Directory.Exists(Folder) && Directory.EnumerateFiles(Folder, "*.exe").Any();

    public const string SourceSuffix = "_Microsoft.Winget.Source_8wekyb3d8bbwe";

    /// <summary>The version the installed executable carries; null when there is none.</summary>
    public string? InstalledVersion()
    {
        return IsInstalled ? Directory.EnumerateFiles(Folder, "*.exe").Select(EmulatorVersion.Read).FirstOrDefault() : null;
    }

    /// <summary>Puts the downloaded installer's executable in place and links its command; the messages WinGet prints.</summary>
    public IReadOnlyList<string> Install(string download, WinGetInstaller installer)
    {
        var messages = new List<string>();
        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        Directory.CreateDirectory(Folder);

        string executable;
        if (installer.Type == "zip")
        {
            var nested = installer.NestedFile ?? throw new InvalidDataException("The zip installer names no portable file.");
            ZipFile.ExtractToDirectory(download, Folder, true);
            executable = Path.Combine(Folder, nested);
            if (!File.Exists(executable)) throw new InvalidDataException($"The zip has no {nested}.");
        }
        else
        {
            executable = Path.Combine(Folder, Path.GetFileName(new Uri(installer.Url).AbsolutePath));
            File.Copy(download, executable, true);
        }

        if (userEnvironment?.AddToPath(LinksDir) == true)
            messages.Add("Path environment variable modified; restart your shell to use the new value.");

        var command = installer.Command ?? Path.GetFileNameWithoutExtension(executable);
        var link = Path.Combine(LinksDir, command + ".exe");
        try
        {
            Directory.CreateDirectory(LinksDir);
            if (File.Exists(link) || new FileInfo(link).LinkTarget is not null) File.Delete(link);
            File.CreateSymbolicLink(link, executable);
            messages.Add($"Command line alias added: \"{command}\"");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            userEnvironment?.AddToPath(Folder);
        }

        return messages;
    }

    /// <summary>Removes the package's folder and every link into it.</summary>
    public void Uninstall()
    {
        if (Directory.Exists(LinksDir))
            foreach (var link in Directory.EnumerateFiles(LinksDir, "*.exe"))
                if (new FileInfo(link).LinkTarget is { } target &&
                    Path.GetFullPath(target, LinksDir).StartsWith(Folder, StringComparison.OrdinalIgnoreCase))
                    File.Delete(link);

        if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
    }
}
