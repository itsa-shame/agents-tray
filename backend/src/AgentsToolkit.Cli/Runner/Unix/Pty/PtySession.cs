using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using AgentsToolkit.Cli.Runner.Typing;
using static AgentsToolkit.Cli.Runner.Unix.Pty.PtyNativeMethods;

namespace AgentsToolkit.Cli.Runner.Unix.Pty;

/// <summary>
///     An agent on a pseudo terminal of the runner's own, between it and the terminal the run stands in: what the user
///     types and what the agent draws go through unchanged, the window's size follows, and the runner can type a prompt
///     and see the screen. Only a launch with a ticket runs so; every other agent has the terminal itself.
/// </summary>
[UnsupportedOSPlatform("windows")]
internal sealed class PtySession : IRunnerConsole, IDisposable
{
    private const int Input = 0;
    private const int Output = 1;
    private const int Now = 0;

    /// <summary>How long the last output of an ended agent may take: its terminal is open here, so no end is told.</summary>
    private static readonly TimeSpan DrainTime = TimeSpan.FromMilliseconds(150);

    /// <summary>The size of a run without a terminal around it (a test).</summary>
    private static readonly WindowSize DefaultSize = new() { Columns = 80, Rows = 24 };

    public bool ReadsKeys => !EditsLines(_agentEnd);

    public bool InputRead => Waiting(_agentEnd) == 0;

    /// <summary>The path of the agent's terminal.</summary>
    public string Terminal { get; }

    private readonly int _agentEnd;
    private readonly int _master;
    private readonly Lock _screenGate = new();
    private readonly ScreenModel _screen;
    private readonly byte[]? _settings;
    private readonly Lock _writeGate = new();
    private long _lastOutput = Stopwatch.GetTimestamp();
    private PosixSignalRegistration? _resized;
    private bool _disposed;

    private PtySession(int master, int agentEnd, string terminal, WindowSize size, byte[]? settings)
    {
        _master = master;
        _agentEnd = agentEnd;
        Terminal = terminal;
        _screen = new ScreenModel(size.Columns, size.Rows);
        _settings = settings;
    }

    /// <summary>A new pseudo terminal of the size of the one around; that one hands single keys through from now on.</summary>
    /// <exception cref="Win32Exception">The system gave none.</exception>
    public static PtySession Open()
    {
        var master = Check(OpenMaster());
        Check(grantpt(master));
        Check(unlockpt(master));
        var terminal = Marshal.PtrToStringUTF8(ptsname(master)) ?? throw new Win32Exception(Marshal.GetLastPInvokeError());
        var agentEnd = Check(OpenTerminal(terminal));
        var size = SizeOf(Output) ?? DefaultSize;
        Resize(master, size);
        var session = new PtySession(master, agentEnd, terminal, size, MakeRaw());
        session._resized = PosixSignalRegistration.Create(PosixSignal.SIGWINCH, _ => session.FollowSize());
        session.Pump(master, Output, session.Seen);
        session.Pump(Input, master, null);
        return session;
    }

    public string Screen()
    {
        lock (_screenGate)
        {
            return _screen.Text;
        }
    }

    public void Write(string text)
    {
        WriteAll(_master, Encoding.UTF8.GetBytes(text));
    }

    public void PressEnter()
    {
        Write("\r");
    }

    /// <summary>After the agent ended: waits until its last output is shown.</summary>
    public async Task DrainAsync()
    {
        while (Stopwatch.GetElapsedTime(Volatile.Read(ref _lastOutput)) < DrainTime)
            await Task.Delay(DrainTime / 5).ConfigureAwait(false);
    }

    /// <summary>The terminal around as it was. The pumps end with the process: one of them waits for a key.</summary>
    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;
        _resized?.Dispose();
        if (_settings is not null) tcsetattr(Input, Now, _settings);
    }

    /// <summary>The terminal around made to hand every key through; its settings before, null without a terminal.</summary>
    private static byte[]? MakeRaw()
    {
        var before = new byte[TermiosSize];
        if (tcgetattr(Input, before) != 0) return null;

        var raw = (byte[])before.Clone();
        cfmakeraw(raw);
        return tcsetattr(Input, Now, raw) == 0 ? before : null;
    }

    private void FollowSize()
    {
        if (SizeOf(Output) is not { } size) return;

        lock (_screenGate)
        {
            _screen.Resize(size.Columns, size.Rows);
        }

        Resize(_master, size);
    }

    private void Seen(ReadOnlySpan<byte> output)
    {
        Volatile.Write(ref _lastOutput, Stopwatch.GetTimestamp());
        lock (_screenGate)
        {
            _screen.Feed(output);
        }
    }

    private void Pump(int from, int to, ReadOnlySpanAction? seen)
    {
        new Thread(() =>
        {
            var buffer = new byte[16 * 1024];
            while (true)
            {
                var count = read(from, buffer, (nuint)buffer.Length);
                if (count < 0 && Marshal.GetLastPInvokeError() == Interrupted) continue;
                if (count <= 0) return;

                var data = buffer.AsSpan(0, (int)count);
                WriteAll(to, data);
                seen?.Invoke(data);
            }
        }) { IsBackground = true, Name = $"pty {from} to {to}" }.Start();
    }

    /// <summary>One writer at a time to the agent, so a key the user presses never lands inside a paste.</summary>
    private void WriteAll(int to, ReadOnlySpan<byte> data)
    {
        if (to != _master)
        {
            WriteTo(to, data);
            return;
        }

        lock (_writeGate)
        {
            WriteTo(to, data);
        }
    }

    private static void WriteTo(int file, ReadOnlySpan<byte> data)
    {
        while (!data.IsEmpty)
        {
            var written = write(file, in data[0], (nuint)data.Length);
            if (written < 0 && Marshal.GetLastPInvokeError() == Interrupted) continue;
            if (written <= 0) return;

            data = data[(int)written..];
        }
    }

    private static int Check(int result)
    {
        return result >= 0 ? result : throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    private delegate void ReadOnlySpanAction(ReadOnlySpan<byte> data);
}
