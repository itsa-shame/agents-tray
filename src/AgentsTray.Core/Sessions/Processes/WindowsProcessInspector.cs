using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace AgentsTray.Core.Sessions.Processes;

/// <summary>
/// Reads another process's current directory and command line from its PEB (the documented layout
/// of a 64-bit process: PEB.ProcessParameters at 0x20, CurrentDirectory.DosPath at 0x38 and
/// CommandLine at 0x70 of RTL_USER_PROCESS_PARAMETERS). Needs only the query-limited and VM-read
/// rights, which a user has on their own processes. 32-bit (WOW64) targets are skipped.
/// </summary>
public sealed class WindowsProcessInspector : IProcessInspector
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint ProcessVmRead = 0x0010;
    private const int ProcessBasicInformationClass = 0;
    private const int ProcessParametersOffset = 0x20;
    private const int CurrentDirectoryOffset = 0x38;
    private const int CommandLineOffset = 0x70;

    public string? WorkingDirectory(int pid) => ReadParameterString(pid, CurrentDirectoryOffset);

    public IReadOnlyList<string>? Arguments(int pid)
    {
        var commandLine = ReadParameterString(pid, CommandLineOffset);
        return commandLine is null ? null : WindowsCommandLine.Split(commandLine).Skip(1).ToList();
    }

    public int? ParentId(int pid)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        using var handle = Open(pid, ProcessQueryLimitedInformation);
        if (handle is null || !TryBasicInformation(handle, out var info))
        {
            return null;
        }

        var parent = info.InheritedFromUniqueProcessId.ToInt64();
        return parent is > 0 and <= int.MaxValue ? (int)parent : null;
    }

    private static string? ReadParameterString(int pid, int offset)
    {
        if (!OperatingSystem.IsWindows() || !Environment.Is64BitProcess)
        {
            return null;
        }

        using var handle = Open(pid, ProcessQueryLimitedInformation | ProcessVmRead);
        if (handle is null || IsWow64(handle) || !TryBasicInformation(handle, out var info) || info.PebBaseAddress == IntPtr.Zero)
        {
            return null;
        }

        var parameters = ReadPointer(handle, info.PebBaseAddress + ProcessParametersOffset);
        if (parameters == IntPtr.Zero)
        {
            return null;
        }

        // UNICODE_STRING on x64: USHORT Length, USHORT MaximumLength, 4 bytes padding, PWSTR Buffer.
        var header = Read(handle, parameters + offset, 16);
        if (header is null)
        {
            return null;
        }

        var length = BitConverter.ToUInt16(header, 0);
        var buffer = new IntPtr(BitConverter.ToInt64(header, 8));
        if (length == 0 || buffer == IntPtr.Zero)
        {
            return null;
        }

        var text = Read(handle, buffer, length);
        return text is null ? null : Encoding.Unicode.GetString(text);
    }

    private static SafeProcessHandle? Open(int pid, uint access)
    {
        var handle = OpenProcess(access, false, pid);
        if (handle.IsInvalid)
        {
            handle.Dispose();
            return null;
        }

        return handle;
    }

    private static bool TryBasicInformation(SafeProcessHandle handle, out ProcessBasicInformation info)
    {
        info = default;
        try
        {
            return NtQueryInformationProcess(handle, ProcessBasicInformationClass, ref info, Marshal.SizeOf<ProcessBasicInformation>(), out _) == 0;
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    private static bool IsWow64(SafeProcessHandle handle) => IsWow64Process(handle, out var wow64) && wow64;

    private static IntPtr ReadPointer(SafeProcessHandle handle, IntPtr address)
    {
        var bytes = Read(handle, address, IntPtr.Size);
        return bytes is null ? IntPtr.Zero : new IntPtr(BitConverter.ToInt64(bytes, 0));
    }

    private static byte[]? Read(SafeProcessHandle handle, IntPtr address, int size)
    {
        var buffer = new byte[size];
        return ReadProcessMemory(handle, address, buffer, size, out var read) && read == size ? buffer : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessBasicInformation
    {
        public IntPtr ExitStatus;
        public IntPtr PebBaseAddress;
        public IntPtr AffinityMask;
        public IntPtr BasePriority;
        public IntPtr UniqueProcessId;
        public IntPtr InheritedFromUniqueProcessId;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWow64Process(SafeProcessHandle process, [MarshalAs(UnmanagedType.Bool)] out bool wow64Process);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadProcessMemory(SafeProcessHandle process, IntPtr baseAddress, byte[] buffer, nint size, out nint bytesRead);

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(
        SafeProcessHandle process, int informationClass, ref ProcessBasicInformation information, int length, out int returnLength);
}

/// <summary>Splits a Windows command line the way CommandLineToArgvW and the C runtime do.</summary>
public static class WindowsCommandLine
{
    public static IReadOnlyList<string> Split(string commandLine)
    {
        var arguments = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        var hasToken = false;
        var i = 0;
        // argv[0] ends at the first space outside quotes; backslashes are literal in it.
        while (i < commandLine.Length && (inQuotes || !char.IsWhiteSpace(commandLine[i])))
        {
            if (commandLine[i] == '"')
            {
                inQuotes = !inQuotes;
            }
            else
            {
                current.Append(commandLine[i]);
            }

            hasToken = true;
            i++;
        }

        Flush(arguments, current, ref hasToken);
        inQuotes = false;
        while (i < commandLine.Length)
        {
            var c = commandLine[i];
            if (char.IsWhiteSpace(c) && !inQuotes)
            {
                Flush(arguments, current, ref hasToken);
                i++;
                continue;
            }

            hasToken = true;
            if (c == '\\')
            {
                var slashes = 0;
                while (i < commandLine.Length && commandLine[i] == '\\')
                {
                    slashes++;
                    i++;
                }

                if (i < commandLine.Length && commandLine[i] == '"')
                {
                    current.Append('\\', slashes / 2);
                    if (slashes % 2 == 1)
                    {
                        current.Append('"');
                        i++;
                    }
                }
                else
                {
                    current.Append('\\', slashes);
                }

                continue;
            }

            if (c == '"')
            {
                if (inQuotes && i + 1 < commandLine.Length && commandLine[i + 1] == '"')
                {
                    current.Append('"');
                    i += 2;
                    continue;
                }

                inQuotes = !inQuotes;
                i++;
                continue;
            }

            current.Append(c);
            i++;
        }

        Flush(arguments, current, ref hasToken);
        return arguments;
    }

    private static void Flush(List<string> arguments, StringBuilder current, ref bool hasToken)
    {
        if (hasToken)
        {
            arguments.Add(current.ToString());
        }

        current.Clear();
        hasToken = false;
    }
}
