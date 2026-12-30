using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.ServerSetup.Steps;

/// <summary>
///     One step, one ssh call (docs/remote-agents/measurements/s1b-s6.md, design f): the command is the fixed wrapper
///     with the script's byte count and SHA-256; stdin is a password line (empty when there is none) and then the
///     script's bytes. The wrapper reads exactly that, checks the hash and runs the script as root (directly for a root
///     login, by <c>sudo -n</c>, or with the line fed to <c>sudo -k -S -p ''</c> only) or, in user mode, as the login
///     itself. The password is in no command line, file or environment.
/// </summary>
public static class RootWrapper
{
    /// <summary>The wrapper's exit codes of its own (anything else is the script's).</summary>
    public const int NoTempFolder = 90;

    public const int NoPasswordLine = 91;

    public const int Damaged = 92;

    public const int NoSudo = 93;

    public const int SudoNeedsPassword = 94;

    /// <summary>The wrapper's elevation marks (<c>agents-toolkit-elevation: …</c>).</summary>
    public const string ElevatedRoot = "root";

    public const string ElevatedNoPassword = "sudo-nopasswd";

    public const string ElevatedPassword = "sudo-password";

    private const string ArgumentZero = "agents-toolkit-wrapper";

    /// <summary>The ssh command: the wrapper as one <c>sh -c</c> argument, with the script's size, hash and mode.</summary>
    /// <param name="script">The script's bytes (UTF-8, LF), exactly as stdin carries them after the password line.</param>
    /// <param name="asRoot">Root (elevated as the login allows); false: the login itself (the probe, the service user).</param>
    public static RemoteCommand Command(byte[] script, bool asRoot)
    {
        return new RemoteCommand("exec sh -c " + ShellQuote.Posix(ScriptSource.Text("wrapper")) + " " + ArgumentZero +
                                 " " + script.Length.ToString(CultureInfo.InvariantCulture) + " " + Sha256(script) +
                                 (asRoot ? " root" : " user"));
    }

    /// <summary>stdin: the password line (empty for none), then the script.</summary>
    /// <exception cref="ArgumentException">A password with a line break: it could not be one line.</exception>
    public static byte[] Payload(string? password, byte[] script)
    {
        if (password is not null && password.AsSpan().IndexOfAny('\n', '\r') >= 0)
            throw new ArgumentException("A password cannot hold a line break.", nameof(password));

        var line = Encoding.UTF8.GetBytes((password ?? "") + "\n");
        var payload = new byte[line.Length + script.Length];
        line.CopyTo(payload, 0);
        script.CopyTo(payload, line.Length);
        Array.Clear(line);
        return payload;
    }

    /// <summary>A script's bytes as the wrapper checks them: UTF-8 without a byte-order mark.</summary>
    public static byte[] Bytes(string script)
    {
        return new UTF8Encoding(false).GetBytes(script.ReplaceLineEndings("\n"));
    }

    public static string Sha256(byte[] data)
    {
        return Convert.ToHexStringLower(SHA256.HashData(data));
    }
}
