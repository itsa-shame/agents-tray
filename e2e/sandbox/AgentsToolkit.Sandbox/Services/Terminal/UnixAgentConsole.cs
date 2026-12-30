using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace AgentsToolkit.Sandbox.Services.Terminal;

/// <summary>macOS, Linux: the terminal on standard input, where the tray's runner gave the session one.</summary>
internal sealed partial class UnixAgentConsole : IAgentConsole
{
    private const int StandardInput = 0;
    private const int Now = 0;

    /// <summary>More than either system's <c>termios</c> takes (60 bytes on Linux, 72 on macOS); its fields are not read.</summary>
    private const int TermiosRoom = 256;

    private readonly byte[] _buffer = new byte[4096];
    private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();

    /// <summary>
    ///     The descriptor itself: Console's own stream edits lines on a terminal, shows what is typed and waits for an Enter.
    /// </summary>
    private readonly FileStream _input = new(new SafeFileHandle(StandardInput, false), FileAccess.Read, 0);

    private readonly Stream _output = Console.OpenStandardOutput();

    /// <summary>Null without a terminal: a session the tray types nothing into has none in the sandbox.</summary>
    /// <exception cref="IOException">The terminal does not take single keys.</exception>
    public static UnixAgentConsole? Open()
    {
        if (Console.IsInputRedirected) return null;

        // Not through stty: when a child that had the terminal ends, .NET puts its own settings back.
        var settings = new byte[TermiosRoom];
        if (GetSettings(StandardInput, settings) != 0) throw Failed();

        MakeRaw(settings);
        if (SetSettings(StandardInput, Now, settings) != 0) throw Failed();

        return new UnixAgentConsole();
    }

    public string Read()
    {
        var read = _input.Read(_buffer);
        var characters = new char[Encoding.UTF8.GetMaxCharCount(read)];
        return new string(characters, 0, _decoder.GetChars(_buffer, 0, read, characters, 0));
    }

    public void Write(string text)
    {
        _output.Write(Encoding.UTF8.GetBytes(text));
        _output.Flush();
    }

    private static IOException Failed()
    {
        var error = new Win32Exception(Marshal.GetLastPInvokeError());
        return new IOException(error.Message, error);
    }

    [LibraryImport("libc", EntryPoint = "tcgetattr", SetLastError = true)]
    private static partial int GetSettings(int descriptor, [In, Out] byte[] settings);

    [LibraryImport("libc", EntryPoint = "cfmakeraw")]
    private static partial void MakeRaw([In, Out] byte[] settings);

    [LibraryImport("libc", EntryPoint = "tcsetattr", SetLastError = true)]
    private static partial int SetSettings(int descriptor, int actions, [In] byte[] settings);
}
