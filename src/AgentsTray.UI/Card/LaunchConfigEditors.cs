using System.Windows.Input;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Launch;
using AgentsTray.UI.Controls;

namespace AgentsTray.UI.Card;

/// <summary>
///     A subscription of the agent and the configuration it starts with (a select; its options carry the
///     subscription's id).
/// </summary>
public sealed record SubscriptionConfigRow(
    string Id,
    string Name,
    IReadOnlyList<SelectOption> Options,
    object Selected,
    ICommand Choose)
{
    public bool Equals(SubscriptionConfigRow? other)
    {
        return other is not null && Id == other.Id && Name == other.Name && Equals(Selected, other.Selected) &&
               Options.SequenceEqual(other.Options);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Id, Name, Selected);
    }
}

/// <summary>
///     A variable the tray sets in the agent's process, shown read-only: what it is for, and that it lasts only the
///     session.
/// </summary>
public sealed record TrayVariableRow(string Name, string Value, string Help, string Tag);

/// <summary>
///     A row of the configurations table: the "none" row or a configuration, with the default's radio and the
///     selection.
/// </summary>
public sealed record LaunchConfigRow(
    string? Id,
    string Name,
    string Arguments,
    bool IsDefault,
    bool IsSelected,
    ICommand Choose,
    ICommand Select)
{
    public bool IsNone => Id is null;
}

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
        ChooseValueCommand = new Command<string>(choice => Value = choice);
        SelectCommand = new Command(() => select(this));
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

/// <summary>A variable of the configuration being edited: a known one shows its name and help, another one a name box too.</summary>
public sealed class EnvRowEditor : ObservableObject
{
    private readonly Action _changed;
    private bool _isSelected;
    private string _name;
    private string _value;

    public EnvRowEditor(bool isKnown, string name, string value, string help, Action changed,
        Action<EnvRowEditor> select)
    {
        IsKnown = isKnown;
        _name = name;
        _value = value;
        Help = help;
        _changed = changed;
        SelectCommand = new Command(() => select(this));
    }

    public bool IsKnown { get; }

    public bool IsCustom => !IsKnown;

    public string Help { get; }

    public string Name
    {
        get => _name;
        set
        {
            if (Set(ref _name, (value ?? "").Trim())) _changed();
        }
    }

    public string Value
    {
        get => _value;
        set
        {
            if (Set(ref _value, value ?? "")) _changed();
        }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    public ICommand SelectCommand { get; }

    public EnvVariable ToVariable()
    {
        return new EnvVariable(_name, _value);
    }
}