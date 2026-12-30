using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace AgentsToolkit.Cli.Runner.Unix.Pty;

/// <summary>
///     libc's terminals on macOS and Linux. <c>ioctl</c> takes its last argument as a variadic one, which Apple silicon
///     passes on the stack: the six unused ones before it fill the registers there, so it lands where ioctl looks
///     (<see cref="Ioctl(int,nuint,ref WindowSize)" />). Linux on x64 and arm64 reads the third register.
/// </summary>
[UnsupportedOSPlatform("windows")]
internal static partial class PtyNativeMethods
{
    private const string Libc = "libc";

    /// <summary>struct termios is 60 bytes on Linux, 72 on macOS.</summary>
    public const int TermiosSize = 128;

    public const int Interrupted = 4;
    public const int SignalPipe = 13;

    private static readonly bool Mac = OperatingSystem.IsMacOS();
    private static readonly bool OnStack = Mac && RuntimeInformation.ProcessArchitecture == Architecture.Arm64;

    private static readonly int ReadWriteNoControl = Mac ? 0x2 | 0x20000 : 0x2 | 0x100;
    private static readonly nuint GetWindowSize = Mac ? 0x40087468u : 0x5413u;
    private static readonly nuint SetWindowSize = Mac ? 0x80087467u : 0x5414u;
    private static readonly nuint SetControllingTerminal = Mac ? 0x20007461u : 0x540Eu;
    private static readonly nuint BytesWaiting = Mac ? 0x4004667Fu : 0x541Bu;

    /// <summary>Where c_lflag stands and its ICANON bit: whether the terminal still edits lines itself.</summary>
    private static readonly (int Offset, uint LineEditing) LocalFlags = Mac ? (24, 0x100u) : (12, 0x2u);

    /// <summary>A new pseudo terminal's own end; it never becomes this process's terminal.</summary>
    public static int OpenMaster()
    {
        return posix_openpt(ReadWriteNoControl);
    }

    /// <summary>A terminal by its path, not taken as this process's own.</summary>
    public static int OpenTerminal(string path)
    {
        return open(path, ReadWriteNoControl);
    }

    public static WindowSize? SizeOf(int terminal)
    {
        var size = new WindowSize();
        return Ioctl(terminal, GetWindowSize, ref size) == 0 && size is { Columns: > 0, Rows: > 0 } ? size : null;
    }

    public static void Resize(int terminal, WindowSize size)
    {
        Ioctl(terminal, SetWindowSize, ref size);
    }

    /// <summary>Makes the terminal this session's own (its leader calls it).</summary>
    public static bool TakeTerminal(int terminal)
    {
        var none = new WindowSize();
        return Ioctl(terminal, SetControllingTerminal, ref none) == 0;
    }

    /// <summary>How much of what was typed its program has not read; 0 when that cannot be told.</summary>
    public static int Waiting(int terminal)
    {
        var count = new WindowSize();
        return Ioctl(terminal, BytesWaiting, ref count) == 0 ? count.Rows | (count.Columns << 16) : 0;
    }

    /// <summary>Whether the terminal hands over whole lines (as a shell's does) and not single keys.</summary>
    public static bool EditsLines(int terminal)
    {
        var settings = new byte[TermiosSize];
        return tcgetattr(terminal, settings) != 0 ||
               (BitConverter.ToUInt32(settings, LocalFlags.Offset) & LocalFlags.LineEditing) != 0;
    }

    private static int Ioctl(int terminal, nuint request, ref WindowSize argument)
    {
        return OnStack
            ? ioctl_stack(terminal, request, 0, 0, 0, 0, 0, 0, ref argument)
            : ioctl(terminal, request, ref argument);
    }

    [LibraryImport(Libc, SetLastError = true)]
    private static partial int posix_openpt(int flags);

    [LibraryImport(Libc, SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int open(string path, int flags);

    [LibraryImport(Libc, EntryPoint = "ioctl", SetLastError = true)]
    private static partial int ioctl(int terminal, nuint request, ref WindowSize argument);

    [LibraryImport(Libc, EntryPoint = "ioctl", SetLastError = true)]
    private static partial int ioctl_stack(int terminal, nuint request, nint r2, nint r3, nint r4, nint r5, nint r6,
        nint r7, ref WindowSize argument);

    [LibraryImport(Libc, SetLastError = true)]
    public static partial int grantpt(int master);

    [LibraryImport(Libc, SetLastError = true)]
    public static partial int unlockpt(int master);

    /// <summary>The path of the other end, in memory of libc's own.</summary>
    [LibraryImport(Libc, SetLastError = true)]
    public static partial nint ptsname(int master);

    [LibraryImport(Libc, SetLastError = true)]
    public static partial int tcgetattr(int terminal, [Out] byte[] settings);

    [LibraryImport(Libc, SetLastError = true)]
    public static partial int tcsetattr(int terminal, int when, byte[] settings);

    [LibraryImport(Libc)]
    public static partial void cfmakeraw([In, Out] byte[] settings);

    [LibraryImport(Libc, SetLastError = true)]
    public static partial nint read(int file, [Out] byte[] buffer, nuint count);

    [LibraryImport(Libc, SetLastError = true)]
    public static partial nint write(int file, in byte buffer, nuint count);

    [LibraryImport(Libc, SetLastError = true)]
    public static partial int close(int file);

    [LibraryImport(Libc, SetLastError = true)]
    public static partial int setsid();

    [LibraryImport(Libc, SetLastError = true)]
    public static partial int dup2(int from, int to);

    [LibraryImport(Libc)]
    public static partial nint signal(int signal, nint handler);

    /// <summary>Never returns when it succeeds; the arrays end with null.</summary>
    [LibraryImport(Libc, SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int execvp(string file, string?[] arguments);

    /// <summary>struct winsize.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WindowSize
    {
        public ushort Rows;
        public ushort Columns;
        public ushort Width;
        public ushort Height;
    }
}
