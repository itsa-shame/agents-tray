using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Core.Services.Launch.Apps.Models;

/// <summary>
///     An app the scan found: what clients see (<see cref="App" />) and what only the backend uses.
/// </summary>
/// <param name="HelperFolder">
///     An IDE's folder the tray's helper goes into: a VS Code build's extensions folder, a JetBrains IDE's plugins folder;
///     null for a terminal.
/// </param>
/// <param name="Cli">A VS Code build's command-line entry (what installs an extension); null elsewhere.</param>
public sealed record FoundApp(LaunchApp App, string? HelperFolder = null, string? Cli = null);
