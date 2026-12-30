namespace AgentsToolkit.Sandbox.Clients.Net;

/// <summary>
///     What a step asks the backend to answer, passed along with the request in headers of the emulator's own, so the
///     test's step stays the one place a turn is described: the hub's backend answers with this reply and these tokens,
///     and only an emulator ever sends these headers (a real agent's recorded request has none).
/// </summary>
public static class EmulatorHints
{
    public const string Reply = "x-emulator-reply";
    public const string ContextTokens = "x-emulator-context-tokens";

    public static Dictionary<string, string> For(string reply, long contextTokens)
    {
        return new Dictionary<string, string>
        {
            [Reply] = Uri.EscapeDataString(reply),
            [ContextTokens] = contextTokens.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
    }
}
