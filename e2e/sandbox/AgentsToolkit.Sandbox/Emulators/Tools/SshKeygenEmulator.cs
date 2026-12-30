using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using AgentsToolkit.Sandbox.Helpers;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     Plays OpenSSH's <c>ssh-keygen -q -t ed25519 -N "" -C &lt;comment&gt; -f &lt;file&gt;</c> (the tray's new key for a
///     server): a pair in OpenSSH's file layout — a made-up private key file (0600; the fake servers never read it) and
///     the public line <c>ssh-ed25519 &lt;blob&gt; &lt;comment&gt;</c> whose blob is a well-formed key of random bytes, so the
///     tray reads its type and fingerprint and a fake server accepts it once authorized. Refuses to overwrite a file and
///     any other use.
/// </summary>
public sealed class SshKeygenEmulator(EmulatorContext context) : IEmulator
{
    public const string Name = "ssh-keygen";

    private const string Type = "ssh-ed25519";

    private readonly ILogger _logger = context.Logs.CreateLogger<SshKeygenEmulator>();

    public Task<int> RunAsync()
    {
        var args = context.Args;
        var file = Arguments.ValueAfter(args, "-f");
        if (Arguments.ValueAfter(args, "-t") != "ed25519" || file is null)
        {
            _logger.LogError("ssh-keygen (emulated): only -t ed25519 -f <file> is played");
            return Task.FromResult(1);
        }

        if (File.Exists(file) || File.Exists(file + ".pub"))
        {
            _logger.LogError("{File} already exists.", file);
            return Task.FromResult(1);
        }

        var comment = Arguments.ValueAfter(args, "-C") ?? "user@host";
        var line = PublicLine(RandomNumberGenerator.GetBytes(32), comment);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        File.WriteAllText(file, "-----BEGIN OPENSSH PRIVATE KEY-----\nsandbox-emulator: a made-up key\n-----END OPENSSH PRIVATE KEY-----\n");
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        File.WriteAllText(file + ".pub", line + "\n");
        _logger.LogDebug("ssh-keygen: made {File}", file);
        return Task.FromResult(0);
    }

    /// <summary>An ed25519 public key line: the blob is the type and the 32 key bytes as SSH strings.</summary>
    public static string PublicLine(byte[] key, string comment)
    {
        var type = Encoding.ASCII.GetBytes(Type);
        var blob = new byte[4 + type.Length + 4 + key.Length];
        BinaryPrimitives.WriteUInt32BigEndian(blob, (uint)type.Length);
        type.CopyTo(blob, 4);
        BinaryPrimitives.WriteUInt32BigEndian(blob.AsSpan(4 + type.Length), (uint)key.Length);
        key.CopyTo(blob, 8 + type.Length);
        return $"{Type} {Convert.ToBase64String(blob)} {comment}";
    }
}
