namespace AgentsToolkit.Core.Services.Launch.Apps.Models;

/// <summary>A JetBrains IDE install, as its product-info.json describes it.</summary>
/// <param name="Id">The launch method's code (<see cref="Domain.Launch.Methods.LaunchAppIds.JetBrains" />).</param>
/// <param name="Name">The product's name and its release: "WebStorm 2026.3".</param>
/// <param name="Build">The build number (<c>263.7307.348</c>): the newer of two installs of one product wins.</param>
/// <param name="Home">The install folder (macOS: the .app bundle).</param>
/// <param name="Launcher">The program that opens a project, in a running instance when there is one.</param>
/// <param name="Icon">The product's SVG icon, when the install has one.</param>
/// <param name="DataDirectoryName">The name of its configuration and plugins folders (<c>WebStorm2026.3</c>).</param>
public sealed record JetBrainsInstall(
    string Id,
    string Name,
    string Version,
    string Build,
    string Home,
    string Launcher,
    string? Icon,
    string DataDirectoryName);
