using System.Diagnostics;
using System.Security.Cryptography;
using AgentsToolkit.Core.Services.Remote.Ssh;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>A throwaway ed25519 key pair made for one test by the system's ssh-keygen, in the test's scratch folder.</summary>
/// <param name="PrivateKey">The private key's file.</param>
/// <param name="PublicKey">The public key's line, for authorized_keys.</param>
internal sealed record TestKey(string PrivateKey, string PublicKey)
{
    public static TestKey Create(string folder)
    {
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "id_ed25519");
        var keygen = SshExecutable.Find("ssh-keygen") ?? throw new InvalidOperationException("No ssh-keygen here.");
        var start = new ProcessStartInfo(keygen) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in new[] { "-q", "-t", "ed25519", "-N", "", "-C", "agents-toolkit-test", "-f", file })
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("ssh-keygen did not start.");
        if (!process.WaitForExit(30_000) || process.ExitCode != 0)
            throw new InvalidOperationException("ssh-keygen did not make the key.");

        return new TestKey(file, File.ReadAllText(file + ".pub").Trim());
    }

    /// <summary>A password for the test's password login, new each run.</summary>
    public static string NewPassword()
    {
        return "t-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(12));
    }
}
