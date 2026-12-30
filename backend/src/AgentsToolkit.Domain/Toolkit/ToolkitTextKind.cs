namespace AgentsToolkit.Domain.Toolkit;

/// <summary>Which part of an entry a text of its diff is (docs/toolkit-history/PLAN.md, T7, T8).</summary>
public enum ToolkitTextKind
{
    /// <summary>A file of a skill; the name is its path inside the skill.</summary>
    File,

    /// <summary>A rule's text.</summary>
    Body,

    /// <summary>A subagent's instructions.</summary>
    Instructions,

    /// <summary>The entry's fields, one per line; variables' and headers' values masked.</summary>
    Settings,

    /// <summary>The entry as one agent writes it; the name is the agent's format.</summary>
    Native,

    /// <summary>An MCP server as one agent writes it, shown only as a fingerprint: it holds the values.</summary>
    HiddenNative
}
