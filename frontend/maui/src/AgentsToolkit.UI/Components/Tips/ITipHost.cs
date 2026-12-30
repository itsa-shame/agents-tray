namespace AgentsToolkit.UI.Components.Tips;

/// <summary>A page that shows session tips over its content (the card, the history window).</summary>
public interface ITipHost
{
    TipLayer Tips { get; }
}