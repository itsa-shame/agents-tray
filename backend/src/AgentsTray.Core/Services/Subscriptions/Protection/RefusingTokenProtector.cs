using AgentsTray.Core.Platform;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Services.Subscriptions.Protection;

/// <summary>
///     Token protection while OpenSSL is missing (<see cref="OpenSsl" />): every call is refused with a
///     <see cref="MissingLibraryException" />, where AES-GCM would abort the process.
/// </summary>
public sealed class RefusingTokenProtector(string reason) : ITokenProtector
{
    public string Protect(string token)
    {
        throw new MissingLibraryException(reason);
    }

    public string Unprotect(string protectedToken)
    {
        throw new MissingLibraryException(reason);
    }
}
