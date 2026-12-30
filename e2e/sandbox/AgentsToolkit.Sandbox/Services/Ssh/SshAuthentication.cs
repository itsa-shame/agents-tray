using AgentsToolkit.Sandbox.Services.Ssh.Models;
using AgentsToolkit.Sandbox.Storage.Servers;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Services.Ssh;

/// <summary>
///     A login on a fake server, as sshd and the client settle it: a key whose public half the account accepts (the
///     service user's <c>~/.ssh/authorized_keys</c> in the fake home, a setup login's keys in the scenario), else a password
///     asked through <c>SSH_ASKPASS</c> (the tray's CLI, which asks the backend; never without <c>BatchMode=no</c>), up to
///     <c>NumberOfPasswordPrompts</c> times; an expired password ends the login as OpenSSH does without a terminal.
/// </summary>
public sealed class SshAuthentication(FakeServer server, ServerScenario scenario, ServerState state, Func<string, string?> askpass)
{
    public LoginResult Login(SshSettings settings)
    {
        var serviceUser = settings.User == ServerScenario.ServiceUser;
        var login = serviceUser ? null : scenario.LoginOf(settings.User);
        var exists = serviceUser ? state.ServiceUser : login is not null;
        var methods = serviceUser ? "publickey" : "publickey,password";

        if (exists && settings.Pubkey && KeyAccepted(settings.Identities, serviceUser ? AuthorizedKeys() : login!.Keys))
            return LoginResult.By("publickey");

        var errors = new List<string>();
        if ((settings.Password || settings.KbdInteractive) && !settings.BatchMode)
        {
            for (var attempt = 0; attempt < settings.PasswordPrompts; attempt++)
            {
                var typed = askpass($"{settings.User}@{settings.HostName}'s password: ");
                if (typed is null) break;

                if (exists && login?.Password is { } password && typed == password)
                    return login.PasswordExpired
                        ? LoginResult.Refused(SshMessages.Expired, 1)
                        : LoginResult.By("password");

                if (attempt + 1 < settings.PasswordPrompts) errors.Add(SshMessages.TryAgain);
            }
        }

        errors.Add(SshMessages.Denied(settings.User, settings.HostName, methods));
        return LoginResult.Refused(errors, SshMessages.Failure);
    }

    /// <summary>Whether one of the identities' public halves (<c>&lt;file&gt;.pub</c>) is among the accepted keys.</summary>
    private static bool KeyAccepted(IEnumerable<string> identities, IReadOnlyList<string> accepted)
    {
        var keys = accepted.Select(KeyOf).Where(key => key is not null).ToHashSet();
        return identities.Select(file => file + ".pub").Where(File.Exists)
            .Select(file => KeyOf(File.ReadAllText(file))).Any(key => key is not null && keys.Contains(key));
    }

    /// <summary>A key line's type and blob, the comment left out.</summary>
    private static string? KeyOf(string line)
    {
        var fields = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return fields.Length >= 2 ? fields[0] + " " + fields[1] : null;
    }

    private IReadOnlyList<string> AuthorizedKeys()
    {
        var file = Path.Combine(server.Home, ".ssh", "authorized_keys");
        return File.Exists(file) ? File.ReadAllLines(file) : [];
    }
}
