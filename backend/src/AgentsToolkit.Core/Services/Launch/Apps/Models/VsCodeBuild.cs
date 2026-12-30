namespace AgentsToolkit.Core.Services.Launch.Apps.Models;

/// <summary>A build of VS Code the tray's extension runs in: where it installs itself on each OS.</summary>
/// <param name="Id">The launch method's code.</param>
/// <param name="WindowsFolder">Its install folder's name under Programs (per user) or Program Files.</param>
/// <param name="WindowsExe">Its executable in that folder.</param>
/// <param name="MacApp">Its bundle's name in /Applications.</param>
/// <param name="Command">Its command on PATH (Linux; also the script in the bundle's app/bin on macOS).</param>
/// <param name="ExtensionsFolder">Its extensions folder, under the home folder.</param>
public sealed record VsCodeBuild(
    string Id,
    string Name,
    string WindowsFolder,
    string WindowsExe,
    string MacApp,
    string Command,
    string ExtensionsFolder);
