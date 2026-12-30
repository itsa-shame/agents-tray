namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     One ref moved by the exchange, guarded by its old value: <c>update-ref &lt;ref&gt; &lt;to&gt; &lt;from&gt;</c>; a
///     null <see cref="To" /> deletes it, a null <see cref="From" /> creates it. A <c>HEAD</c> move takes a value as
///     <see cref="CopyRefs" /> gives them.
/// </summary>
public sealed record RefMove(string Ref)
{
    public string? From { get; init; }

    public string? To { get; init; }
}
