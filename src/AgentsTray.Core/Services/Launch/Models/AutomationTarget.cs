using AgentsTray.Core.Services.Launch.Focus;
using AgentsTray.Core.Services.Launch.Terminals;

namespace AgentsTray.Core.Services.Launch.Models;

/// <summary>
///     A terminal app the macOS shell drives through Apple events (<see cref="MacTerminalCommands" />,
///     <see cref="MacSessionFocus" />).
/// </summary>
public sealed record AutomationTarget(string Name, string BundleId);