using AgentsToolkit.Sandbox.Services.Terminal;

namespace AgentsToolkit.Sandbox.Tests.Services.Terminal;

/// <summary>An emulated agent's input: what counts as a paste and what as an Enter.</summary>
public sealed class PasteReaderTests
{
    private const string Escape = "\u001b";

    private readonly PasteReader _reader = new();

    [Fact]
    public void A_paste_is_one_text_with_its_line_breaks_and_no_enter()
    {
        var (pastes, enter) = _reader.Take($"{Escape}[200~Fix\rit{Escape}[201~");

        Assert.Equal(["Fix\nit"], pastes);
        Assert.False(enter);
    }

    [Fact]
    public void A_paste_that_comes_in_pieces_waits_for_its_end()
    {
        Assert.Empty(_reader.Take($"{Escape}[20").Pastes);
        Assert.Empty(_reader.Take("0~Fix\r").Pastes);

        var (pastes, enter) = _reader.Take($"it{Escape}[201~");

        Assert.Equal(["Fix\nit"], pastes);
        Assert.False(enter);
    }

    [Fact]
    public void An_enter_outside_a_paste_sends()
    {
        Assert.True(_reader.Take("hello\r").Enter);
        Assert.True(_reader.Take($"{Escape}[200~a{Escape}[201~\r").Enter);
        Assert.False(_reader.Take("hello").Enter);
    }
}
