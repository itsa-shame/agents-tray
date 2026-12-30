using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using AgentsToolkit.Cli.Runner.Typing;
using Microsoft.Win32.SafeHandles;
using static AgentsToolkit.Cli.Runner.Windows.ConsoleNativeMethods;

namespace AgentsToolkit.Cli.Runner.Windows;

/// <summary>
///     The Windows runner's console. Its handles are opened for each use: an agent on the alternate screen has made
///     another buffer the active one, and the runner's own streams may be redirected.
/// </summary>
/// <remarks>Every member throws <see cref="Win32Exception" /> when the console cannot be reached.</remarks>
[SupportedOSPlatform("windows")]
internal sealed class WindowsConsole : IRunnerConsole
{
    public bool ReadsKeys
    {
        get
        {
            using var input = Open(ConsoleInput);
            Check(GetConsoleMode(input, out var mode));
            return (mode & (EnableLineInput | EnableEchoInput)) == 0;
        }
    }

    public bool InputRead
    {
        get
        {
            using var input = Open(ConsoleInput);
            Check(GetNumberOfConsoleInputEvents(input, out var waiting));
            return waiting == 0;
        }
    }

    public string Screen()
    {
        using var output = Open(ConsoleOutput);
        Check(GetConsoleScreenBufferInfo(output, out var info));
        var rows = new StringBuilder();
        var row = new char[info.Width];
        for (var y = info.WindowTop; y <= info.WindowBottom; y++)
        {
            Check(ReadConsoleOutputCharacter(output, MemoryMarshal.Cast<char, ushort>(row.AsSpan()), (uint)row.Length,
                (uint)(ushort)y << 16, out var read));
            rows.Append(row.AsSpan(0, (int)read).TrimEnd(' ')).Append('\n');
        }

        return rows.ToString();
    }

    /// <summary>In one call where the console takes it, so the user's own keys do not land inside the text.</summary>
    public void Write(string text)
    {
        Send(text.SelectMany(c => new[] { Key(c, true), Key(c, false) }).ToArray());
    }

    /// <summary>With its key code: an agent that reads key events (Codex) knows Enter by it, not by its character.</summary>
    public void PressEnter()
    {
        Send([Enter(true), Enter(false)]);
    }

    private static void Send(ReadOnlySpan<InputRecord> records)
    {
        using var input = Open(ConsoleInput);
        while (!records.IsEmpty)
        {
            Check(WriteConsoleInput(input, records, (uint)records.Length, out var written));
            if (written == 0) throw new Win32Exception("The console took no input.");

            records = records[(int)written..];
        }
    }

    private static InputRecord Key(char character, bool down)
    {
        return new InputRecord
            { EventType = KeyEvent, KeyDown = down ? 1 : 0, RepeatCount = 1, Character = character };
    }

    private static InputRecord Enter(bool down)
    {
        return Key('\r', down) with { VirtualKeyCode = EnterKey, VirtualScanCode = EnterScanCode };
    }

    private static SafeFileHandle Open(string name)
    {
        var handle = CreateFile(name, GenericReadWrite, ShareReadWrite, 0, OpenExisting, 0, 0);
        Check(!handle.IsInvalid);
        return handle;
    }

    private static void Check(bool done)
    {
        if (!done) throw new Win32Exception(Marshal.GetLastPInvokeError());
    }
}
