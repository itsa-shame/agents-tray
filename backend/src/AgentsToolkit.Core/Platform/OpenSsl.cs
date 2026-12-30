using System.Runtime.InteropServices;

namespace AgentsToolkit.Core.Platform;

/// <summary>
///     Whether .NET's cryptography can work here. On Linux it is OpenSSL (libssl, loaded at the first encryption, hash
///     or HTTPS call), and without it the process aborts there, with nothing in its log: a slim Debian has none
///     (docs/remote-agents/PLAN.md, S7). Windows and macOS bring their own.
/// </summary>
public static class OpenSsl
{
    /// <summary>What a part that needs OpenSSL answers while it is missing.</summary>
    public const string MissingMessage =
        "OpenSSL (libssl) is not installed on this machine, so subscription tokens cannot be protected and nothing " +
        "can be downloaded; install it (Debian, Ubuntu: apt install libssl3, or libssl3t64).";

    /// <summary>The names .NET's OpenSSL layer tries, the newest first.</summary>
    private static readonly string[] Libraries =
        ["libssl.so.3", "libssl.so.1.1", "libssl.so.1.0.2", "libssl.so.1.0.0", "libssl.so.10", "libssl.so"];

    public static bool IsAvailable(HostOs os)
    {
        return os != HostOs.Linux || Libraries.Any(Loads);
    }

    private static bool Loads(string library)
    {
        if (!NativeLibrary.TryLoad(library, out var handle)) return false;

        NativeLibrary.Free(handle);
        return true;
    }
}
