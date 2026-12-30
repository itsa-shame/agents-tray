using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A program in a Windows pseudo console (ConPTY), as a terminal window would run it but without a window: its output
///     kept, typing written to it. What the local runner and its <c>ssh -t</c> need of a terminal (a console that ssh puts
///     into raw mode, a size, a pseudo terminal on the server), on a desktop nobody sees.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class PseudoConsole : IDisposable
{
    public int ProcessId { get; }

    /// <summary>Everything it wrote so far, escape sequences included.</summary>
    public string Output
    {
        get
        {
            lock (_output)
            {
                return _output.ToString();
            }
        }
    }

    /// <summary>What it wrote with the terminal's escape sequences taken out.</summary>
    public string Text => TerminalText.Plain(Output);

    private const int ExtendedStartupInfo = 0x00080000;
    private const int UnicodeEnvironment = 0x00000400;
    private const int UseStdHandles = 0x00000100;
    private static readonly IntPtr PseudoConsoleAttribute = 0x00020016;

    private readonly IntPtr _console;
    private readonly FileStream _input;
    private readonly StringBuilder _output = new();
    private readonly SafeProcessHandle _process;
    private readonly Task _reading;
    private bool _closed;

    private PseudoConsole(IntPtr console, SafeProcessHandle process, int processId, FileStream input, FileStream output)
    {
        _console = console;
        _process = process;
        ProcessId = processId;
        _input = input;
        _reading = Task.Run(() => Read(output));
    }

    public void Dispose()
    {
        Close();
        _process.Dispose();
    }

    /// <summary>Starts <paramref name="commandLine" /> in a new pseudo console of 120 × 40 in <paramref name="folder" />.</summary>
    /// <param name="environment">Variables set or (null) removed for it, over this process's own.</param>
    public static PseudoConsole Start(string commandLine, string folder, IReadOnlyDictionary<string, string?> environment)
    {
        if (!CreatePipe(out var inputRead, out var inputWrite, IntPtr.Zero, 0) ||
            !CreatePipe(out var outputRead, out var outputWrite, IntPtr.Zero, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        var result = CreatePseudoConsole(new Coord(120, 40), inputRead, outputWrite, 0, out var console);
        if (result != 0) throw new Win32Exception(result);

        // The console holds its own ends now.
        inputRead.Dispose();
        outputWrite.Dispose();
        var (process, id) = StartIn(console, commandLine, folder, environment);
        return new PseudoConsole(console, process, id, new FileStream(inputWrite, FileAccess.Write),
            new FileStream(outputRead, FileAccess.Read));
    }

    /// <summary>Types <paramref name="text" /> (a carriage return is Enter).</summary>
    public void Type(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        _input.Write(bytes);
        _input.Flush();
    }

    /// <summary>Waits until its output (plain text) holds <paramref name="text" />.</summary>
    public async Task<bool> WaitForAsync(string text, TimeSpan limit)
    {
        var until = DateTime.UtcNow + limit;
        while (DateTime.UtcNow < until)
        {
            if (Text.Contains(text, StringComparison.Ordinal)) return true;

            await Task.Delay(100);
        }

        return Text.Contains(text, StringComparison.Ordinal);
    }

    /// <summary>The program's exit code once it ended within <paramref name="limit" />; null while it still runs.</summary>
    public async Task<int?> ExitAsync(TimeSpan limit)
    {
        var until = DateTime.UtcNow + limit;
        while (DateTime.UtcNow < until)
        {
            if (WaitForSingleObject(_process, 0) == 0) return ExitCode();

            await Task.Delay(100);
        }

        return WaitForSingleObject(_process, 0) == 0 ? ExitCode() : null;
    }

    /// <summary>The console closed, as when its window closes: Windows ends the programs attached to it.</summary>
    public void Close()
    {
        if (_closed) return;

        _closed = true;
        ClosePseudoConsole(_console);
        _input.Dispose();
        _reading.Wait(TimeSpan.FromSeconds(5));
    }

    private int ExitCode()
    {
        return GetExitCodeProcess(_process, out var code) ? unchecked((int)code) : -1;
    }

    private void Read(FileStream output)
    {
        var decoder = Encoding.UTF8.GetDecoder();
        var bytes = new byte[8192];
        var chars = new char[8192];
        using (output)
        {
            int read;
            try
            {
                while ((read = output.Read(bytes, 0, bytes.Length)) > 0)
                {
                    var count = decoder.GetChars(bytes, 0, read, chars, 0);
                    lock (_output)
                    {
                        _output.Append(chars, 0, count);
                    }
                }
            }
            catch (IOException)
            {
                // The console closed: the output ends.
            }
        }
    }

    private static (SafeProcessHandle Process, int Id) StartIn(IntPtr console, string commandLine, string folder,
        IReadOnlyDictionary<string, string?> environment)
    {
        var size = IntPtr.Zero;
        InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref size);
        var list = Marshal.AllocHGlobal(size);
        var block = Marshal.StringToHGlobalUni(EnvironmentBlock(environment));
        try
        {
            if (!InitializeProcThreadAttributeList(list, 1, 0, ref size) ||
                !UpdateProcThreadAttribute(list, 0, PseudoConsoleAttribute, console, IntPtr.Size, IntPtr.Zero,
                    IntPtr.Zero))
                throw new Win32Exception(Marshal.GetLastWin32Error());

            var startup = new StartupInfoEx { AttributeList = list };
            startup.StartupInfo.Size = Marshal.SizeOf<StartupInfoEx>();
            // Standard handles of its own: none of this process's (redirected) ones reach it, only the console's.
            startup.StartupInfo.Flags = UseStdHandles;
            if (!CreateProcessW(null, new StringBuilder(commandLine), IntPtr.Zero, IntPtr.Zero, false,
                    ExtendedStartupInfo | UnicodeEnvironment, block, folder, ref startup, out var info))
                throw new Win32Exception(Marshal.GetLastWin32Error());

            CloseHandle(info.Thread);
            return (new SafeProcessHandle(info.Process, true), info.ProcessId);
        }
        finally
        {
            DeleteProcThreadAttributeList(list);
            Marshal.FreeHGlobal(list);
            Marshal.FreeHGlobal(block);
        }
    }

    private static string EnvironmentBlock(IReadOnlyDictionary<string, string?> changes)
    {
        var variables = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
            variables[(string)entry.Key] = (string?)entry.Value ?? "";
        foreach (var (name, value) in changes)
            if (value is null) variables.Remove(name);
            else variables[name] = value;

        var block = new StringBuilder();
        foreach (var (name, value) in variables) block.Append(name).Append('=').Append(value).Append('\0');
        return block.Append('\0').ToString();
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Coord(short x, short y)
    {
        public readonly short X = x;
        public readonly short Y = y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public int Size;
        public string? Reserved;
        public string? Desktop;
        public string? Title;
        public int X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags;
        public short ShowWindow, Reserved2;
        public IntPtr Reserved3, StdInput, StdOutput, StdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfoEx
    {
        public StartupInfo StartupInfo;
        public IntPtr AttributeList;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public IntPtr Process, Thread;
        public int ProcessId, ThreadId;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CreatePipe(out SafeFileHandle read, out SafeFileHandle write, IntPtr attributes, int size);

    [DllImport("kernel32.dll")]
    private static extern int CreatePseudoConsole(Coord size, SafeFileHandle input, SafeFileHandle output, uint flags,
        out IntPtr console);

    [DllImport("kernel32.dll")]
    private static extern void ClosePseudoConsole(IntPtr console);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool InitializeProcThreadAttributeList(IntPtr list, int count, int flags, ref IntPtr size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool UpdateProcThreadAttribute(IntPtr list, uint flags, IntPtr attribute, IntPtr value,
        IntPtr size, IntPtr previous, IntPtr returned);

    [DllImport("kernel32.dll")]
    private static extern void DeleteProcThreadAttributeList(IntPtr list);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateProcessW(string? application, StringBuilder commandLine, IntPtr processAttributes,
        IntPtr threadAttributes, bool inheritHandles, int flags, IntPtr environment, string folder,
        ref StartupInfoEx startup, out ProcessInformation information);

    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(SafeProcessHandle handle, out uint code);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
