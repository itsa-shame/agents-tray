namespace AgentsToolkit.Sandbox.Clients.Net;

/// <summary>Fetches a file or a short text through the <see cref="Cloud" /> (the hub's copy of the internet).</summary>
public static class Download
{
    /// <summary>The body as text, trimmed; null offline or on an error status.</summary>
    public static async Task<string?> TextAsync(Cloud cloud, string url,
        IReadOnlyDictionary<string, string>? headers = null)
    {
        using var response = await cloud.GetAsync(cloud.Map(url), headers);
        if (response is not { IsSuccessStatusCode: true }) return null;

        return (await response.Content.ReadAsStringAsync()).Trim();
    }

    /// <summary>Saves the body to <paramref name="file" />; false offline or on an error status (nothing is left behind).</summary>
    public static async Task<bool> ToFileAsync(Cloud cloud, string url, string file,
        IReadOnlyDictionary<string, string>? headers = null)
    {
        using var response = await cloud.GetAsync(cloud.Map(url), headers);
        if (response is not { IsSuccessStatusCode: true }) return false;

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await using (var output = File.Create(file))
        {
            await response.Content.CopyToAsync(output);
        }

        return true;
    }
}
