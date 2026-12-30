using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     The access step: the server's name in the tray, the public key the agents' account gets (one of the user's
///     <c>~/.ssh/*.pub</c>, or a new pair made there), the agents to install, and decision 22's note.
/// </summary>
public sealed partial class AddMachineViewModel
{
    public string Name
    {
        get => _name;
        set => Set(ref _name, value ?? "");
    }

    /// <summary>The user's public keys: "id_ed25519.pub · ssh-ed25519 · SHA256:…", the path as the value.</summary>
    public IReadOnlyList<SelectOption> KeyOptions
    {
        get => _keyOptions;
        private set
        {
            if (SetList(ref _keyOptions, value)) Raise(nameof(HasNoKeys));
        }
    }

    public bool HasNoKeys => KeyOptions.Count == 0 && _keysRead;

    /// <summary>The chosen <c>.pub</c> file's path; null before one is chosen.</summary>
    public string? SelectedKey
    {
        get => _selectedKey;
        private set
        {
            if (Set(ref _selectedKey, value)) Raise(nameof(CanCheck));
        }
    }

    public IReadOnlyList<AgentChoice> AgentChoices
    {
        get => _agentChoices;
        private set => SetList(ref _agentChoices, value);
    }

    public bool CanCheck => !IsBusy && SelectedKey is not null;

    /// <summary>Inside another flow: why its agent stays ticked ("Codex is installed for the new subscription"); else empty.</summary>
    public string RequiredAgentNote => _embedding is { } embedding
        ? Resources.Texts.Fill(T.AgentRequiredNote, AgentKinds.DisplayName(embedding.RequiredAgent))
        : "";

    public bool HasRequiredAgentNote => IsEmbedded;

    /// <summary>
    ///     The agents may run anything as root without a password (the setup's sudoers rule): off unless ticked. Packages
    ///     from the server's repositories they install either way, through the helper.
    /// </summary>
    public bool AgentsSudo
    {
        get => _agentsSudo;
        private set => Set(ref _agentsSudo, value);
    }

    public ICommand ToggleAgentsSudoCommand { get; }

    public ICommand ChooseKeyCommand { get; }
    public ICommand NewKeyCommand { get; }

    /// <summary>"Check the server": the name and key checked, then the probe with the setup login.</summary>
    public ICommand CheckCommand { get; }

    private readonly HashSet<AgentKind> _chosenAgents;
    private readonly ICommand _toggleAgent;
    private IReadOnlyList<AgentChoice> _agentChoices = [];
    private bool _agentsSudo;
    private IReadOnlyList<SelectOption> _keyOptions = [];
    private IReadOnlyList<PublicKeyFile> _keys = [];
    private bool _keysRead;
    private string _name = "";
    private string? _selectedKey;

    /// <summary>The agents chosen, in the order the tray lists agents.</summary>
    private IReadOnlyList<AgentKind> ChosenAgents => AgentKinds.All.Where(_chosenAgents.Contains).ToList();

    /// <summary>The access step opens: the name starts as the address; the keys are read once.</summary>
    private void EnterAccess()
    {
        if (Name.Trim().Length == 0) Name = Address.Trim();
        Step = AddMachineStep.Access;
        if (!_keysRead) _ = ReadKeysAsync();
    }

    private async Task ReadKeysAsync()
    {
        Busy(T.Checking);
        try
        {
            ShowKeys(await _actions.PublicKeysAsync(), null);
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

    private async Task CreateKeyAsync()
    {
        if (IsBusy) return;

        Busy(T.Checking);
        try
        {
            var created = await _actions.CreateKeyAsync();
            ShowKeys([.. _keys.Where(key => key.Path != created.Path), created], created.Path);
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

    /// <summary>The keys listed; the chosen one kept, else <paramref name="select" />, else an ed25519 one, else the first.</summary>
    private void ShowKeys(IReadOnlyList<PublicKeyFile> keys, string? select)
    {
        _keys = keys;
        _keysRead = true;
        KeyOptions = keys.Select(key => new SelectOption(key.Path, KeyText(key))).ToList();
        SelectedKey = select ?? (keys.Any(key => key.Path == SelectedKey)
            ? SelectedKey
            : keys.FirstOrDefault(key => key.Type == "ssh-ed25519")?.Path ?? keys.FirstOrDefault()?.Path);
        Raise(nameof(HasNoKeys));
    }

    private string KeyText(PublicKeyFile key)
    {
        var text = $"{Path.GetFileName(key.Path)} · {key.Type} · {key.Fingerprint}";
        return key.IdentityFile is null ? Resources.Texts.Fill(T.KeyInAgent, text) : text;
    }

    private void ToggleAgent(AgentKind agent)
    {
        if (agent == _embedding?.RequiredAgent) return;

        if (!_chosenAgents.Remove(agent)) _chosenAgents.Add(agent);
        ShowAgents();
    }

    private void ShowAgents()
    {
        AgentChoices = AgentKinds.All
            .Select(agent => new AgentChoice(agent, AgentKinds.DisplayName(agent), _chosenAgents.Contains(agent),
                _toggleAgent) { IsLocked = agent == _embedding?.RequiredAgent })
            .ToList();
        Raise(nameof(RequiredAgentNote));
    }
}
