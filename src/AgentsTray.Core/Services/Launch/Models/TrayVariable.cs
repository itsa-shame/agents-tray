using AgentsTray.Core.Services.Launch.Configurations;

namespace AgentsTray.Core.Services.Launch.Models;

/// <summary>A variable the tray sets for the session: its name, the value as the page shows it (a secret is hidden), when.</summary>
public sealed record TrayVariable(string Name, string Value, TrayVariableWhen When, bool IsSecret = false)
{
    public string HelpKey => "TrayVariable" + KnownFlags.Pascal(Name);
}