using AgentsToolkit.Core.Services.Launch.Focus;
using AgentsToolkit.Core.Services.Launch.Terminals;

namespace AgentsToolkit.Core.Services.Launch.Models;

/// <summary>
///     A terminal app the macOS shell drives through Apple events (<see cref="MacTerminalCommands" />,
///     <see cref="MacSessionFocus" />).
/// </summary>
public sealed record AutomationTarget(string Name, string BundleId);