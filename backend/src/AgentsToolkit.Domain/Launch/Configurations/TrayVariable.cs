
namespace AgentsToolkit.Domain.Launch.Configurations;

/// <summary>A variable the tray sets for the session: its name, the value as the page shows it, when.</summary>
public sealed record TrayVariable(string Name, string Value, TrayVariableWhen When)
{
    public string HelpKey => "TrayVariable" + KnownFlags.Pascal(Name);
}