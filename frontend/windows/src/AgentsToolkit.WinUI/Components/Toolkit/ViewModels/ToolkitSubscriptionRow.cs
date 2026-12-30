using System.Windows.Input;
using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>A subscription's check box on the Toolkit page: connected to the toolkit or not, with what the last pass found.</summary>
public sealed class ToolkitSubscriptionRow
{
    public string? MachineId { get; }

    public string AccountId { get; }

    /// <summary>"Work (Codex)", with the server's name for a server's.</summary>
    public string Text { get; }

    public bool IsChecked { get; }

    /// <summary>Why the last pass left it out, or what it could not write; null when all went well.</summary>
    public string? Note { get; }

    public bool HasNote => Note is not null;

    /// <summary><c>toolkit-subscription:&lt;machine&gt;/&lt;subscription&gt;</c> (docs/testing/harness/ui-ids.md).</summary>
    public string Id => $"toolkit-subscription:{MachineId ?? "local"}/{AccountId}";

    public ICommand ToggleCommand { get; }

    public ToolkitSubscriptionRow(string? machineId, string accountId, string text, bool connected, string? note,
        Action<ToolkitSubscriptionRow> toggle)
    {
        MachineId = machineId;
        AccountId = accountId;
        Text = text;
        IsChecked = connected;
        Note = note;
        ToggleCommand = new RelayCommand(() => toggle(this));
    }
}
