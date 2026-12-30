using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;

/// <summary>
///     A subscription's sheet (docs/settings-sheets/PLAN.md), opened by ✎ or a double click on its row: its name (where
///     its agent has subscriptions of its own) and, for one of this computer, its browser profile and its switch of the
///     common memory. Save renames it and sets the switch at once; the profile is drafted like the rest of the page, and
///     Cancel takes back a profile picked here.
/// </summary>
public sealed class SubscriptionSheetViewModel : SheetViewModel
{
    public AccountRow Tile { get; }

    /// <summary>The name as typed.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (Set(ref _name, value ?? "")) RaiseFrame();
        }
    }

    /// <summary>The agent has subscriptions of its own: the name can change (Claude's and every main one's can).</summary>
    public bool CanRename => AgentKinds.HasSubscriptions(Tile.Agent);

    /// <summary>This computer's subscription: a browser runs where the user sits, and the common memory is here.</summary>
    public bool IsLocal => Tile.IsLocal;

    public bool ConnectMemory
    {
        get => _connectMemory;
        private set
        {
            if (Set(ref _connectMemory, value)) Raise(nameof(MemoryHelp));
        }
    }

    public string MemoryHelp => _memoryHelp(ConnectMemory);

    /// <summary>Why the rename or the switch was refused; null otherwise.</summary>
    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    public ICommand ToggleMemoryCommand { get; }

    public override string Id => "subscription";

    public override string Title => Texts.Fill(T.SubscriptionSheetTitle, Tile.Name, AgentKinds.DisplayName(Tile.Agent));

    public override string? PrimaryText => T.SaveButton;

    public override string PrimaryId => "subscription-save";

    public override bool CanPrimary => !_saving && (!CanRename || Name.Trim().Length > 0);

    private readonly Action _cancel;
    private readonly Func<bool, string> _memoryHelp;
    private readonly Func<string?, bool?, Task<string?>> _save;
    private bool _connectMemory;
    private string? _error;
    private string _name;
    private bool _saved;
    private bool _saving;

    /// <param name="save">Saves a new name and a new switch (null: unchanged); the refusal in words, or null.</param>
    /// <param name="cancel">Takes back the browser profile picked in the sheet.</param>
    /// <param name="memoryHelp">The switch's help for the switch as ticked.</param>
    public SubscriptionSheetViewModel(AccountRow tile, Texts texts, Func<string?, bool?, Task<string?>> save,
        Action cancel, Func<bool, string> memoryHelp) : base(texts)
    {
        Tile = tile;
        _name = tile.Name;
        _connectMemory = tile.SharedMemory;
        _save = save;
        _cancel = cancel;
        _memoryHelp = memoryHelp;
        ToggleMemoryCommand = new RelayCommand(() => ConnectMemory = !ConnectMemory);
    }

    protected override void Primary()
    {
        _ = SaveAsync();
    }

    protected override void OnClosing()
    {
        if (!_saved) _cancel();
    }

    /// <summary>What changed is saved; a refusal keeps the sheet open with the reason.</summary>
    private async Task SaveAsync()
    {
        var name = CanRename && Name.Trim() != Tile.Name ? Name.Trim() : null;
        bool? memory = IsLocal && ConnectMemory != Tile.SharedMemory ? ConnectMemory : null;
        _saving = true;
        Error = null;
        RaiseFrame();
        try
        {
            Error = await _save(name, memory);
        }
        finally
        {
            _saving = false;
            RaiseFrame();
        }

        if (Error is not null) return;

        _saved = true;
        Close();
    }
}
