using AgentsTray.Core.Services.Subscriptions.Transfer.Models;

namespace AgentsTray.Core.Services.Toolkit.Models;

/// <summary>
///     An entry of the toolkit's set: what every connected folder is to hold under its key, in the form no agent owns,
///     with the entry's own text in each format a folder had it in while it said the same (docs/shared-toolkit/PLAN.md,
///     K1 and K7). A folder of such a format gets that text; a folder of another, the form written its agent's way.
/// </summary>
/// <param name="Item">The entry without a text of its own (<see cref="PortableItem.Native" /> is null).</param>
/// <param name="NeutralHash">Of <paramref name="Item" />.</param>
public sealed record ToolkitItem(ToolkitKey Key, PortableItem Item, string NeutralHash)
{
    /// <summary>The entry's own texts by format, each saying what <see cref="Item" /> says.</summary>
    public IReadOnlyDictionary<string, string> Natives { get; init; } = new Dictionary<string, string>();

    /// <summary>The folder its present value came from; empty when it is not known.</summary>
    public string Origin { get; init; } = "";

    /// <summary>The entry to write into a folder whose texts are in <paramref name="format" />.</summary>
    public PortableItem For(string? format)
    {
        return format is not null && Natives.TryGetValue(format, out var text)
            ? Item with { Native = new PortableNative(format, text) }
            : Item;
    }

    /// <summary>Whether the other says the same in every format both have.</summary>
    public bool Same(ToolkitItem other)
    {
        return NeutralHash == other.NeutralHash && Natives.Count == other.Natives.Count &&
               Natives.All(pair => other.Natives.TryGetValue(pair.Key, out var text) && text == pair.Value);
    }
}
