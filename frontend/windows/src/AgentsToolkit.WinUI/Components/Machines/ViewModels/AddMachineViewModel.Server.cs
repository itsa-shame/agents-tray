using System.Globalization;
using System.Windows.Input;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     The first two steps: the server (address, port, login, how it signs in, a key file or "as in my SSH
///     configuration", the password box's label) checked as ssh would read it, then its host key read and shown, and
///     trusted once the user confirms it (a key that changed meanwhile is shown again, untrusted).
/// </summary>
public sealed partial class AddMachineViewModel
{
    public string Address
    {
        get => _address;
        set => Set(ref _address, value ?? "");
    }

    public string PortText
    {
        get => _portText;
        set => Set(ref _portText, value ?? "");
    }

    public string Login
    {
        get => _login;
        set => Set(ref _login, value ?? "");
    }

    public SetupAuth Auth
    {
        get => _auth;
        private set
        {
            if (!Set(ref _auth, value)) return;

            Raise(nameof(IsPasswordAuth));
            Raise(nameof(IsKeyFileAuth));
            Raise(nameof(IsSshConfigAuth));
            Raise(nameof(PasswordLabel));
        }
    }

    public bool IsPasswordAuth => Auth == SetupAuth.Password;
    public bool IsKeyFileAuth => Auth == SetupAuth.KeyFile;
    public bool IsSshConfigAuth => Auth == SetupAuth.SshConfig;

    /// <summary>The login's password, or a key login's sudo password (optional).</summary>
    public string PasswordLabel => IsPasswordAuth ? T.PasswordField : T.SudoPasswordField;

    public string KeyFile
    {
        get => _keyFile;
        set => Set(ref _keyFile, value ?? "");
    }

    /// <summary>"Enter the password again" after a probe used it (a retry, a step back).</summary>
    public bool PasswordAgain
    {
        get => _passwordAgain;
        private set => Set(ref _passwordAgain, value);
    }

    public ICommand ChooseAuthCommand { get; }
    public ICommand BrowseKeyCommand { get; }

    /// <summary>The server step's Next: the values checked, then the host key read.</summary>
    public ICommand NextCommand { get; }

    public string HostKeyType
    {
        get => _hostKeyType;
        private set => Set(ref _hostKeyType, value);
    }

    public string Fingerprint
    {
        get => _fingerprint;
        private set => Set(ref _fingerprint, value);
    }

    /// <summary>The tray's or the user's known hosts trust this key already: nothing to confirm.</summary>
    public bool HostKeyTrusted
    {
        get => _hostKeyTrusted;
        private set
        {
            if (Set(ref _hostKeyTrusted, value)) Raise(nameof(HostKeyUntrusted));
        }
    }

    public bool HostKeyUntrusted => !HostKeyTrusted;

    /// <summary>The server presented another key at the confirmation: compare again.</summary>
    public bool HostKeyMoved
    {
        get => _hostKeyMoved;
        private set => Set(ref _hostKeyMoved, value);
    }

    public ICommand TrustCommand { get; }

    private string _address = "";
    private SetupAuth _auth = SetupAuth.Password;
    private Action _clearPassword = () => { };
    private string _fingerprint = "";
    private bool _hostKeyMoved;
    private bool _hostKeyTrusted;
    private string _hostKeyType = "";
    private string _keyFile = "";
    private string _login = "";
    private bool _passwordAgain;
    private string _portText = "22";
    private Func<string> _readPassword = () => "";

    /// <summary>The address, port and login as checked; null (and the error shown) when one does not read.</summary>
    private (string Address, int Port, string User)? CheckedServer()
    {
        var address = Address.Trim();
        if (!SshEndpoint.IsAddress(address))
        {
            Error = T.AddressInvalid;
            return null;
        }

        if (!int.TryParse(PortText.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var port) ||
            !SshEndpoint.IsPort(port))
        {
            Error = T.PortInvalid;
            return null;
        }

        var user = Login.Trim();
        if (!SshEndpoint.IsUser(user))
        {
            Error = T.LoginInvalid;
            return null;
        }

        if (IsKeyFileAuth && KeyFile.Trim().Length == 0)
        {
            Error = T.KeyFileMissing;
            return null;
        }

        return (address, port, user);
    }

    private void ChooseAuth(SetupAuth auth)
    {
        Auth = auth;
    }

    private async Task BrowseKeyAsync()
    {
        if (await _actions.PickKeyFileAsync() is { } file) KeyFile = file;
    }

    /// <summary>Next on the server step: the host key as the server presents it now.</summary>
    private async Task ReadHostKeyAsync()
    {
        if (IsBusy || CheckedServer() is not { } server) return;

        // Another server, or another login: the session of an earlier probe is of no use any more.
        EndSession();
        Busy(T.ReadingHostKey);
        try
        {
            ShowOffer(await _actions.HostKeyAsync(server.Address, server.Port));
        }
        catch (BackendException error)
        {
            Error = T.FailFailed;
            ErrorDetail = error.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowOffer(HostKeyOffer offer)
    {
        if (offer.Failure is { } failure)
        {
            ShowFailure(failure);
            return;
        }

        HostKeyType = offer.KeyType ?? "";
        Fingerprint = offer.Fingerprint ?? "";
        HostKeyTrusted = offer.Trusted;
        HostKeyMoved = false;
        Step = AddMachineStep.HostKey;
    }

    /// <summary>"Trust and continue": trusted while the server still presents that key; else the new one is shown.</summary>
    private async Task TrustAsync()
    {
        if (IsBusy || CheckedServer() is not { } server) return;

        if (HostKeyTrusted)
        {
            EnterAccess();
            return;
        }

        Busy(T.ReadingHostKey);
        try
        {
            var offer = await _actions.TrustHostKeyAsync(server.Address, server.Port, Fingerprint);
            if (offer.Failure is { } failure)
                ShowFailure(failure);
            else if (offer.Trusted)
            {
                // Back from Access shows the key as trusted, with Next: it is not asked about again.
                HostKeyTrusted = true;
                EnterAccess();
            }
            else
            {
                HostKeyType = offer.KeyType ?? "";
                Fingerprint = offer.Fingerprint ?? "";
                HostKeyMoved = true;
            }
        }
        catch (BackendException error)
        {
            Error = T.FailFailed;
            ErrorDetail = error.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>The setup session of the last probe ends (its password forgotten in the backend).</summary>
    private void EndSession()
    {
        if (_session is not { } session) return;

        _session = null;
        _actions.EndSession(session);
    }
}
