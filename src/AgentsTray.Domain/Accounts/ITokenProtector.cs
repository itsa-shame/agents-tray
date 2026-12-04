namespace AgentsTray.Domain.Accounts;

/// <summary>
///     Encrypts a subscription's token for storing and decrypts it for a launch; the implementations per OS (DPAPI, AES-GCM
///     with a key from the keychain or the Secret Service) are Core's.
/// </summary>
public interface ITokenProtector
{
    string Protect(string token);

    string Unprotect(string protectedToken);
}
