using System.Text;

namespace AgentsToolkit.Sandbox.Services.Terminal;

/// <summary>
///     Takes an agent's input apart as the agents do: a bracketed paste is one text with its line breaks, an Enter outside
///     one sends what stands there.
/// </summary>
public sealed class PasteReader
{
    private const string Start = "\u001b[200~";
    private const string End = "\u001b[201~";

    private readonly StringBuilder _pending = new();

    /// <summary>What <paramref name="read" /> completed: each paste's text, and whether an Enter came.</summary>
    public (IReadOnlyList<string> Pastes, bool Enter) Take(string read)
    {
        _pending.Append(read);
        var pastes = new List<string>();
        var enter = false;
        while (true)
        {
            var text = _pending.ToString();
            var start = text.IndexOf(Start, StringComparison.Ordinal);
            var end = start < 0 ? -1 : text.IndexOf(End, start, StringComparison.Ordinal);
            enter |= (start < 0 ? text : text[..start]).Contains('\r', StringComparison.Ordinal);
            if (end < 0)
            {
                // Keys outside a paste are done with; the beginning of a paste (or of its mark) waits for the rest.
                var keep = start >= 0 ? start : text.LastIndexOf('\u001b') is >= 0 and var mark ? mark : text.Length;
                _pending.Remove(0, keep);
                return (pastes, enter);
            }

            pastes.Add(text[(start + Start.Length)..end].Replace('\r', '\n'));
            _pending.Remove(0, end + End.Length);
        }
    }
}
