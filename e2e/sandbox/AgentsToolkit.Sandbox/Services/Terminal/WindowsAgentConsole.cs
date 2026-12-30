using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace AgentsToolkit.Sandbox.Services.Terminal;

/// <summary>
///     Windows: the console of the CLI that started the agent (a hidden one in the sandbox). The emulator is a program
///     without a console of its own, so it joins that one.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsAgentConsole : IAgentConsole
{
    private const uint GenericReadWrite = 0xC0000000;
    private const uint ShareReadWrite = 3;
    private const uint OpenExisting = 3;
    private const uint ParentProcess = 0xFFFFFFFF;
    private const uint VirtualTerminalInput = 0x0200;

    private readonly char[] _buffer = new char[4096];
    private readonly SafeFileHandle _input;
    private readonly SafeFileHandle _output;

    private WindowsAgentConsole(SafeFileHandle input, SafeFileHandle output)
    {
        _input = input;
        _output = output;
    }

    /// <summary>Null when the parent has no console.</summary>
    /// <exception cref="IOException">The console does not take single keys.</exception>
    public static WindowsAgentConsole? Open()
    {
        if (!AttachConsole(ParentProcess)) return null;

        var input = CreateFile("CONIN$", GenericReadWrite, ShareReadWrite, 0, OpenExisting, 0, 0);
        var output = CreateFile("CONOUT$", GenericReadWrite, ShareReadWrite, 0, OpenExisting, 0, 0);
        if (input.IsInvalid || output.IsInvalid || !SetConsoleMode(input, VirtualTerminalInput)) throw Failed();

        return new WindowsAgentConsole(input, output);
    }

    public string Read()
    {
        return ReadConsole(_input, _buffer, (uint)_buffer.Length, out var read, 0)
            ? new string(_buffer, 0, (int)read)
            : throw Failed();
    }

    public void Write(string text)
    {
        if (!WriteConsole(_output, text, (uint)text.Length, out _, 0)) throw Failed();
    }

    private static IOException Failed()
    {
        var error = new Win32Exception(Marshal.GetLastPInvokeError());
        return new IOException(error.Message, error);
    }

    [LibraryImport("kernel32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(uint process);

    [LibraryImport("kernel32", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint disposition,
        uint flags, nint template);

    [LibraryImport("kernel32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetConsoleMode(SafeFileHandle handle, uint mode);

    [LibraryImport("kernel32", EntryPoint = "ReadConsoleW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ReadConsole(SafeFileHandle input, [Out] char[] buffer, uint length, out uint read,
        nint control);

    [LibraryImport("kernel32", EntryPoint = "WriteConsoleW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WriteConsole(SafeFileHandle output, string text, uint length, out uint written,
        nint reserved);
}
