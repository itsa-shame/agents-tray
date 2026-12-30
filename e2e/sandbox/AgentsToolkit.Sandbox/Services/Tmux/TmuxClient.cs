using System.Text;

namespace AgentsToolkit.Sandbox.Services.Tmux;

/// <summary>
///     A terminal attached to a session of the tmux stand-in: the session's screen so far, then what it prints as it
///     comes; what the terminal types goes into the session. It ends with 0 when the session ends or is detached (as
///     tmux's client does), or when its connection is cut (the caller says so). Its presence is a file in the session's
///     <c>.clients</c> folder while it is attached, so a test sees who looks at a session.
/// </summary>
public sealed class TmuxClient(TmuxStore store, string name)
{
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(100);

    /// <summary>Whether the client left because the session ended (true) or was detached (false); a cut throws.</summary>
    /// <exception cref="OperationCanceledException"><paramref name="cut" /> fired.</exception>
    public async Task<bool> RunAsync(Stream output, Stream? input, CancellationToken cut)
    {
        var clients = Path.Combine(store.Folder, name + ".clients");
        Directory.CreateDirectory(clients);
        var mark = Path.Combine(clients, Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        File.WriteAllText(mark, DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
        var detachedBefore = DetachMark();
        if (input is not null) _ = Task.Run(() => TypeAsync(input, cut), cut);
        try
        {
            long offset = 0;
            while (true)
            {
                cut.ThrowIfCancellationRequested();
                offset = await ShowAsync(output, offset, cut);
                if (store.Find(name) is null)
                {
                    await ShowAsync(output, offset, cut);
                    return true;
                }

                if (DetachMark() != detachedBefore)
                {
                    await output.WriteAsync(Encoding.UTF8.GetBytes($"\r\n[detached (from session {name})]\r\n"), cut);
                    await output.FlushAsync(cut);
                    return false;
                }

                await Task.Delay(Poll, cut);
            }
        }
        finally
        {
            File.Delete(mark);
        }
    }

    private async Task<long> ShowAsync(Stream output, long offset, CancellationToken cut)
    {
        var file = store.ScreenFile(name);
        if (!File.Exists(file)) return offset;

        await using var screen = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (screen.Length <= offset) return offset;

        screen.Seek(offset, SeekOrigin.Begin);
        await screen.CopyToAsync(output, cut);
        await output.FlushAsync(cut);
        return screen.Length;
    }

    private string? DetachMark()
    {
        var file = store.DetachFile(name);
        return File.Exists(file) ? File.ReadAllText(file) : null;
    }

    /// <summary>The terminal's keys into the session, until its input ends (a terminal stand-in types nothing).</summary>
    private async Task TypeAsync(Stream input, CancellationToken cut)
    {
        var buffer = new byte[1024];
        try
        {
            while (await input.ReadAsync(buffer, cut) is var count and > 0)
                store.Type(name, Encoding.UTF8.GetString(buffer, 0, count));
        }
        catch (Exception error) when (error is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // The terminal closed.
        }
    }
}
