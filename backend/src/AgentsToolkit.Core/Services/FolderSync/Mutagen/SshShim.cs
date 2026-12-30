using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     The <c>ssh</c> and <c>scp</c> Mutagen and the exchange's git run (decision 8; S4): every one reads the tray's SSH
///     configuration. On macOS and Linux two sh scripts in Mutagen's folder (<c>exec ssh -F &lt;config&gt; -o
///     BatchMode=yes "$@"</c>, the same for scp), written when their text differs. On Windows the tray's CLI under those
///     names, from the CLI's own <c>mutagen-ssh</c> folder (application hosts its build makes, which run
///     <c>..\agents-toolkit-cli.dll</c>): it takes the remote command's exit code from the output, as Windows' ssh may lose
///     it at its exit, and copies a file with <c>ssh … cat</c> (docs/remote-agents/measurements/s4-s5-folders.md).
/// </summary>
/// <param name="cli">The tray's CLI (its folder holds the Windows shim).</param>
/// <param name="unixFolder">Where the scripts go on macOS and Linux (<see cref="MutagenFiles.UnixShimDir" />).</param>
public sealed class SshShim(HostOs os, string cli, string unixFolder)
{
    /// <summary>The folder <c>MUTAGEN_SSH_PATH</c> names.</summary>
    public string Folder => os == HostOs.Windows
        ? Path.Combine(Path.GetDirectoryName(cli) ?? "", WindowsFolder)
        : unixFolder;

    /// <summary>The shim's ssh (git's <c>GIT_SSH</c>).</summary>
    public string Ssh => Path.Combine(Folder, os == HostOs.Windows ? "ssh.exe" : "ssh");

    /// <summary>The CLI's subfolder holding the Windows shim (the CLI's project makes it).</summary>
    public const string WindowsFolder = "mutagen-ssh";

    /// <summary>The shim in place: the scripts written (macOS, Linux), or the CLI's hosts checked (Windows).</summary>
    /// <param name="config">The tray's SSH configuration.</param>
    /// <param name="ssh">The system's ssh.</param>
    /// <param name="scp">The system's scp (macOS, Linux); null when there is none.</param>
    /// <exception cref="MutagenException"><see cref="MutagenFailureKind.ShimMissing" />, or the scripts could not be written.</exception>
    public void Ensure(string config, string ssh, string? scp)
    {
        if (os == HostOs.Windows)
        {
            if (!File.Exists(Ssh) || !File.Exists(Path.Combine(Folder, "scp.exe")))
                throw new MutagenException(MutagenFailureKind.ShimMissing, $"{Folder} lacks ssh.exe or scp.exe");
            return;
        }

        try
        {
            Directory.CreateDirectory(Folder);
            Write(Path.Combine(Folder, "ssh"), Script(ssh, config));
            Write(Path.Combine(Folder, "scp"), Script(scp ?? Path.Combine(Path.GetDirectoryName(ssh) ?? "/usr/bin", "scp"),
                config));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new MutagenException(MutagenFailureKind.ShimMissing, $"{Folder}: {error.Message}", error);
        }
    }

    /// <summary>A script that runs the program with the tray's configuration, never asking anything.</summary>
    public static string Script(string program, string config)
    {
        return "#!/bin/sh\n" +
               "# Agents Toolkit: Mutagen's and git's ssh, through the tray's SSH configuration. Written by the tray.\n" +
               $"exec {ShellQuote.Posix(program)} -F {ShellQuote.Posix(config)} -o BatchMode=yes \"$@\"\n";
    }

    private static void Write(string file, string text)
    {
        if (!File.Exists(file) || File.ReadAllText(file) != text) File.WriteAllText(file, text);

        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
}
