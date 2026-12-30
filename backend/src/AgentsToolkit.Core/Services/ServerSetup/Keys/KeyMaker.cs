using System.Globalization;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.ServerSetup.Keys;

/// <summary>
///     A new ed25519 key pair for the tray's logins (docs/remote-agents/PLAN.md, Setting a machine up, step 1), made by
///     the system's <c>ssh-keygen</c> in the user's key folder under a name no file has
///     (<c>id_ed25519_agents_toolkit</c>, then <c>_2</c>, <c>_3</c>…): nothing there is ever overwritten.
/// </summary>
/// <param name="keygen">The system's ssh-keygen; null when there is none.</param>
public sealed class KeyMaker(PublicKeys keys, ICommandRunner commands, Func<string?> keygen)
{
    public const string BaseName = "id_ed25519_agents_toolkit";

    public const string Comment = "agents-toolkit";

    private const int MaxTries = 100;

    /// <exception cref="IOException">No free name, no ssh-keygen, or it did not make the pair.</exception>
    public PublicKeyFile Create()
    {
        var program = keygen() ?? throw new IOException("No ssh-keygen was found on this computer (OpenSSH's client).");
        EnsureFolder(keys.Folder);
        var file = FreeName(keys.Folder);
        var result = commands.Run(ProcessStartSpec.Of(program, "-q", "-t", "ed25519", "-N", "", "-C", Comment, "-f", file));
        if (!result.Succeeded || !File.Exists(file + ".pub"))
            throw new IOException($"ssh-keygen did not make the key ({result.ExitCode}): {result.Error.Trim()}");

        return PublicKeys.Read(file + ".pub") ?? throw new IOException($"{file}.pub does not read as a public key.");
    }

    /// <summary>The first name of the series for which neither the key nor its <c>.pub</c> exists.</summary>
    public static string FreeName(string folder)
    {
        for (var n = 1; n <= MaxTries; n++)
        {
            var name = n == 1 ? BaseName : $"{BaseName}_{n.ToString(CultureInfo.InvariantCulture)}";
            var file = Path.Combine(folder, name);
            if (!File.Exists(file) && !File.Exists(file + ".pub")) return file;
        }

        throw new IOException($"No free name for a new key in {folder}.");
    }

    /// <summary>A missing folder made 0700, as ssh wants it; one that exists is left as the user keeps it.</summary>
    private static void EnsureFolder(string folder)
    {
        if (Directory.Exists(folder)) return;

        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(folder);
        else Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
}
