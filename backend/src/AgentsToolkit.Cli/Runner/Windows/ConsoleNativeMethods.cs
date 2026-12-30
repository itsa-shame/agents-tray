using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace AgentsToolkit.Cli.Runner.Windows;

/// <summary>The Win32 calls that write to the runner's console input and read its screen.</summary>
[SupportedOSPlatform("windows")]
internal static partial class ConsoleNativeMethods
{
    public const string ConsoleInput = "CONIN$";
    public const string ConsoleOutput = "CONOUT$";
    public const uint GenericReadWrite = 0xC0000000;
    public const uint ShareReadWrite = 0x3;
    public const uint OpenExisting = 3;
    public const uint EnableLineInput = 0x0002;
    public const uint EnableEchoInput = 0x0004;
    public const ushort KeyEvent = 0x0001;

    /// <summary>VK_RETURN and its key on the keyboard.</summary>
    public const ushort EnterKey = 0x0D;

    public const ushort EnterScanCode = 0x1C;

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true,
        StringMarshalling = StringMarshalling.Utf16)]
    public static partial SafeFileHandle CreateFile(string name, uint access, uint share, nint security,
        uint disposition, uint flags, nint template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetConsoleMode(SafeFileHandle console, out uint mode);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetNumberOfConsoleInputEvents(SafeFileHandle input, out uint count);

    [LibraryImport("kernel32.dll", EntryPoint = "WriteConsoleInputW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool WriteConsoleInput(SafeFileHandle input, ReadOnlySpan<InputRecord> records, uint count,
        out uint written);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetConsoleScreenBufferInfo(SafeFileHandle output, out ScreenBufferInfo info);

    /// <param name="from">The first cell, a COORD: the column in the low word, the row in the high one.</param>
    [LibraryImport("kernel32.dll", EntryPoint = "ReadConsoleOutputCharacterW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool ReadConsoleOutputCharacter(SafeFileHandle output, Span<ushort> characters, uint length,
        uint from, out uint read);

    /// <summary>INPUT_RECORD with a KEY_EVENT_RECORD, its only use here.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct InputRecord
    {
        public ushort EventType;
        public int KeyDown;
        public ushort RepeatCount;
        public ushort VirtualKeyCode;
        public ushort VirtualScanCode;
        public ushort Character;
        public uint ControlKeyState;
    }

    /// <summary>CONSOLE_SCREEN_BUFFER_INFO.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ScreenBufferInfo
    {
        public short Width;
        public short Height;
        public short CursorColumn;
        public short CursorRow;
        public ushort Attributes;
        public short WindowLeft;
        public short WindowTop;
        public short WindowRight;
        public short WindowBottom;
        public short LargestWidth;
        public short LargestHeight;
    }
}
