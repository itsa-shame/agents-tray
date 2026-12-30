namespace AgentsToolkit.Domain.Config;

/// <summary>How the subscriptions are drawn above the selected one's details; the block keeps one size in every view.</summary>
public enum TileMode
{
    /// <summary>Tiles: limit rings around the agent's mark, the name under them, in one row.</summary>
    Row,

    /// <summary>Icons: smaller rings and the mark, no name (the details and the tooltip name it), in two rows.</summary>
    TwoRows,

    /// <summary>A search box over a scrolling list: mark, name, plan and the two rings' percentages per line.</summary>
    List
}
