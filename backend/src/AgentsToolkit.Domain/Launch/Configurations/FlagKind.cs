namespace AgentsToolkit.Domain.Launch.Configurations;

/// <summary>How a flag takes its value: none (a switch), any text, one of fixed choices, or a text that may be left out.</summary>
public enum FlagKind
{
    Switch,
    Value,
    Choice,

    /// <summary><c>--remote-control [name]</c>: alone, or with its value joined as <c>--flag=value</c>.</summary>
    Optional
}