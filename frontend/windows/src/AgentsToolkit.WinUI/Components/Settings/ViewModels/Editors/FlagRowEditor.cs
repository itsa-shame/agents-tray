using System.Windows.Input;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Configurations;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Controls;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>
///     A flag of the configuration being edited, kept across refreshes so typing never rebuilds it: a known flag shows its
///     name, its help and the editor its kind takes (none for a switch, a select for choices, a text box for a value); an
///     "other" flag has its name in a text box too. Every edit reports to the page, which drafts the configuration.
/// </summary>
public sealed class FlagRowEditor : ObservableObject
{
    private readonly Action _changed;
    private string _flag;
    private bool _isSelected;
    private string _value;

    public FlagRowEditor(FlagSpec? spec, string flag, string? value, string help, string dangerText, Action changed,
        Action<FlagRowEditor> select)
    {
        Spec = spec;
        _flag = flag;
        _value = value ?? "";
        Help = help;
        DangerText = spec?.Dangerous == true ? dangerText : "";
        _changed = changed;
        Choices = spec?.Choices.Select(choice => new SelectOption(choice, choice)).ToList() ?? [];
        ChooseValueCommand = new RelayCommand<string>(choice => Value = choice);
        SelectCommand = new RelayCommand(() => select(this));
    }

    public FlagSpec? Spec { get; }

    public bool IsCustom => Spec is null;

    public bool IsKnown => !IsCustom;

    public bool IsSwitch => Spec?.Kind == FlagKind.Switch;

    public bool IsChoice => Spec?.Kind == FlagKind.Choice;

    public bool IsText => !IsSwitch && !IsChoice;

    public bool IsDangerous => DangerText.Length > 0;

    public string Help { get; }

    public string DangerText { get; }

    public string Tip => IsDangerous ? $"{Help} ({DangerText})" : Help;

    public IReadOnlyList<SelectOption> Choices { get; }

    public object? SelectedChoice => Choices.Any(choice => Equals(choice.Value, _value)) ? _value : null;

    public string Flag
    {
        get => _flag;
        set
        {
            if (Set(ref _flag, (value ?? "").Trim())) _changed();
        }
    }

    public string Value
    {
        get => _value;
        set
        {
            if (Set(ref _value, value ?? ""))
            {
                Raise(nameof(SelectedChoice));
                _changed();
            }
        }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    public ICommand ChooseValueCommand { get; }

    public ICommand SelectCommand { get; }

    public LaunchArgument ToArgument()
    {
        return new LaunchArgument(_flag, IsSwitch || _value.Length == 0 ? null : _value);
    }
}