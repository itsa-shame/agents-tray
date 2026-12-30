namespace AgentsToolkit.WinUI.Common;

/// <summary>How much a state wants the user (its colour): nothing, a wait, a look, an action.</summary>
public enum StateLevel
{
    Normal,
    Busy,
    Caution,
    Critical
}
