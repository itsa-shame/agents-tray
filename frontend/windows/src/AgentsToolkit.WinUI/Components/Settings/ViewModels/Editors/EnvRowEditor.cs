using System.Windows.Input;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;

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
        SelectCommand = new RelayCommand(() => select(this));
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