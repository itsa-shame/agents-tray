using System.Globalization;

namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>Whether a store answers on a loopback port: its <c>/healthz</c>, the one route that needs no token.</summary>
public static class MemoryHealth
{
    private static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(2);

    public static string Url(int port)
    {
        return "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);
    }

    public static async Task<bool> AnswersAsync(int port, CancellationToken cancel)
    {
        using var client = new HttpClient { Timeout = AnswerLimit };
        try
        {
            using var response = await client.GetAsync(Url(port) + "/healthz", cancel).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException &&
                                      !cancel.IsCancellationRequested)
        {
            return false;
        }
    }
}
