using System.Globalization;
using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Configurations;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The launch configurations page, like an IDE's run configurations: a select picks the agent, a table lists its
///     configurations ("without configuration" first; the radio is the one "New agent" uses; + − ⧉ ✎), and the selected
///     one is edited in its sheet (docs/settings-sheets/PLAN.md): its name, its flags (the agent's known flags from a
///     select, "other flag…" for any other; − ↑ ↓) and its environment variables, with the command line it adds and its
///     problems. Everything is drafted like the other pages; the sheet's Cancel takes the draft back. The row editors
///     live across refreshes and are rebuilt only when the configuration shown differs from them (another one selected,
///     Cancel, a change from elsewhere), so typing never loses the caret.
/// </summary>
public sealed partial class SettingsViewModel
{
    private const string OtherOption = "\u0001other";
    private const string EmptyOption = "\u0001empty";
    private const string InheritOption = "\u0001inherit";
    private const char ChoiceSeparator = '\u0002';
    private ICommand? _addConfig;
    private ICommand? _editConfig;
    private ICommand? _editConfigRow;
    private ICommand? _addFlag;
    private ICommand? _addVariable;
    private ICommand? _chooseConfig;
    private ICommand? _chooseLaunchAgent;
    private ICommand? _chooseSubscriptionConfig;
    private string _configName = "";
    private string _configPreview = "";
    private string _configProblems = "";
    private IReadOnlyList<LaunchConfigRow> _configRows = [];
    private ICommand? _copyConfig;
    private string? _editorFor;

    /// <summary>
    ///     While the editors are filled from a configuration: what their controls echo back is not an edit. GTK's entry
    ///     reports a programmatic text change as a deletion and an insertion; taken as edits, the name bounced between
    ///     the entry and the view model for ever (the settings window hung on Linux at a click on a configuration).
    /// </summary>
    private bool _fillingEditors;
    private IReadOnlyList<SelectOption> _envOptions = [];
    private IReadOnlyList<EnvRowEditor> _envRows = [];
    private IReadOnlyList<SelectOption> _flagOptions = [];
    private IReadOnlyList<FlagRowEditor> _flagRows = [];

    private AgentKind? _launchAgent;
    private IReadOnlyList<SelectOption> _launchAgents = [];
    private ICommand? _moveFlagDown;
    private ICommand? _moveFlagUp;
    private ICommand? _removeConfig;
    private ICommand? _removeFlag;
    private ICommand? _removeVariable;
    private ICommand? _selectConfig;
    private string? _selectedConfigId;
    private IReadOnlyList<SubscriptionConfigRow> _subscriptionConfigRows = [];
    private IReadOnlyList<TrayVariableRow> _trayVariableRows = [];

    /// <summary>The agent's subscriptions, each with the configuration it starts with.</summary>
    public IReadOnlyList<SubscriptionConfigRow> SubscriptionConfigRows
    {
        get => _subscriptionConfigRows;
        private set => SetList(ref _subscriptionConfigRows, value);
    }

    public bool HasSubscriptionConfigRows => SubscriptionConfigRows.Count > 0;

    /// <summary>The variables the tray itself sets for the agent, read-only.</summary>
    public IReadOnlyList<TrayVariableRow> TrayVariableRows
    {
        get => _trayVariableRows;
        private set => SetList(ref _trayVariableRows, value);
    }

    /// <summary>"+": a new configuration in its sheet, empty until another start is picked there.</summary>
    public ICommand AddConfigCommand => _addConfig ??= new RelayCommand(() =>
    {
        var snapshot = KeepConfigs();
        AddConfigFrom(EmptyOption);
        OpenConfigSheet(snapshot, EmptyOption);
    });

    /// <summary>✎: the selected configuration in its sheet.</summary>
    public ICommand EditConfigCommand => _editConfig ??= new RelayCommand(() => EditConfig(_selectedConfigId));

    public bool CanEditConfig => SelectedConfig is not null;

    /// <summary>A subscription's select: its id and its choice joined; the agent's default clears its own choice.</summary>
    private ICommand ChooseSubscriptionConfigCommand => _chooseSubscriptionConfig ??= new RelayCommand<string>(value =>
    {
        var at = value.IndexOf(ChoiceSeparator);
        if (at <= 0) return;

        var choice = value[(at + 1)..];
        ChangeLaunch(ShownAgentConfigs.WithSubscription(value[..at], choice == InheritOption ? null : choice));
    });

    public IReadOnlyList<SelectOption> LaunchAgentOptions
    {
        get => _launchAgents;
        private set => SetList(ref _launchAgents, value);
    }

    public object SelectedLaunchAgent => ShownLaunchAgent;

    public IReadOnlyList<LaunchConfigRow> ConfigRows
    {
        get => _configRows;
        private set => SetList(ref _configRows, value);
    }

    public IReadOnlyList<FlagRowEditor> FlagRows
    {
        get => _flagRows;
        private set => SetList(ref _flagRows, value);
    }

    public IReadOnlyList<EnvRowEditor> EnvRows
    {
        get => _envRows;
        private set => SetList(ref _envRows, value);
    }

    public IReadOnlyList<SelectOption> FlagOptions
    {
        get => _flagOptions;
        private set => SetList(ref _flagOptions, value);
    }

    public IReadOnlyList<SelectOption> EnvOptions
    {
        get => _envOptions;
        private set => SetList(ref _envOptions, value);
    }

    public bool HasConfigEditor => SelectedConfig is not null;

    public bool HasFlagRows => FlagRows.Count > 0;

    public bool HasEnvRows => EnvRows.Count > 0;

    public bool CanRemoveConfig => SelectedConfig is not null;

    public bool CanRemoveFlag => FlagRows.Any(row => row.IsSelected);

    public bool CanRemoveVariable => EnvRows.Any(row => row.IsSelected);

    public string ConfigPreview
    {
        get => _configPreview;
        private set => Set(ref _configPreview, value);
    }

    public string ConfigProblems
    {
        get => _configProblems;
        private set => Set(ref _configProblems, value);
    }

    public bool HasConfigProblems => ConfigProblems.Length > 0;

    /// <summary>The selected configuration's name; each change is drafted.</summary>
    public string ConfigName
    {
        get => _configName;
        set
        {
            // An echo of the entry while the editors are filled is not an edit (see _fillingEditors).
            if (_fillingEditors) return;

            if (Set(ref _configName, value ?? "")) PushEditors();
        }
    }

    public ICommand ChooseLaunchAgentCommand => _chooseLaunchAgent ??= new RelayCommand<AgentKind>(agent =>
    {
        _launchAgent = agent;
        _selectedConfigId = null;
        UpdateConfigurations();
    });

    public ICommand RemoveConfigCommand => _removeConfig ??= new RelayCommand(() =>
    {
        if (SelectedConfig is { } config)
        {
            _selectedConfigId = null;
            ChangeLaunch(ShownAgentConfigs.Remove(config.Id));
        }
    });

    public ICommand CopyConfigCommand => _copyConfig ??= new RelayCommand(() =>
    {
        if (SelectedConfig is not { } config) return;

        var configs = ShownAgentConfigs;
        var name = UniqueName(n => $"{config.Name} ({n})", configs);
        var copy = config with { Id = LaunchConfigs.NewId(name, configs.Items.Select(item => item.Id)), Name = name };
        _selectedConfigId = copy.Id;
        ChangeLaunch(configs.Add(copy));
    });

    /// <summary>The "Add flag…" select: a known flag, or an empty "other" one.</summary>
    public ICommand AddFlagCommand => _addFlag ??= new RelayCommand<string>(choice =>
    {
        if (SelectedConfig is null) return;

        var spec = choice == OtherOption ? null : KnownFlags.Find(ShownLaunchAgent, choice);
        var row = FlagEditor(spec, spec?.Flag ?? "--", null);
        FlagRows = [.. FlagRows, row];
        SelectFlagRow(row);
        PushEditors();
    });

    public ICommand RemoveFlagCommand => _removeFlag ??= new RelayCommand(() =>
    {
        FlagRows = FlagRows.Where(row => !row.IsSelected).ToList();
        PushEditors();
    });

    public ICommand MoveFlagUpCommand => _moveFlagUp ??= new RelayCommand(() => MoveFlag(-1));

    public ICommand MoveFlagDownCommand => _moveFlagDown ??= new RelayCommand(() => MoveFlag(1));

    public ICommand AddVariableCommand => _addVariable ??= new RelayCommand<string>(choice =>
    {
        if (SelectedConfig is null) return;

        var known = choice != OtherOption;
        var row = EnvEditor(known ? choice : "", "");
        EnvRows = [.. EnvRows, row];
        SelectEnvRow(row);
        PushEditors();
    });

    public ICommand RemoveVariableCommand => _removeVariable ??= new RelayCommand(() =>
    {
        EnvRows = EnvRows.Where(row => !row.IsSelected).ToList();
        PushEditors();
    });

    /// <summary>The radio: the configuration "New agent" uses (null = none), drafted.</summary>
    private ICommand ChooseConfigCommand => _chooseConfig ??= new RelayCommand<string?>(id =>
    {
        _selectedConfigId = id;
        ChangeLaunch(ShownAgentConfigs.WithDefault(id));
    });

    private ICommand SelectConfigCommand => _selectConfig ??= new RelayCommand<string?>(id =>
    {
        _selectedConfigId = id;
        UpdateConfigurations();
    });

    /// <summary>A double click on a configuration's row: its sheet ("No configuration" has none).</summary>
    private ICommand EditConfigRowCommand => _editConfigRow ??= new RelayCommand<string?>(EditConfig);

    /// <summary>The agent the page shows: the chosen one, else the default agent, else the first one installed.</summary>
    private AgentKind ShownLaunchAgent
    {
        get
        {
            var agents = FoundOrAllAgents();
            if (_launchAgent is { } chosen && agents.Contains(chosen)) return chosen;

            return _config is { } config && agents.Contains(config.DefaultAgent)
                ? config.DefaultAgent
                : agents.FirstOrDefault(AgentKind.Claude);
        }
    }

    /// <summary>Every agent's configurations as the page shows them: the drafted ones, else the saved ones.</summary>
    private LaunchConfigs ShownLaunch => _draft.Launch ?? _config?.LaunchConfigs ?? LaunchConfigs.None;

    private AgentLaunchConfigs ShownAgentConfigs => ShownLaunch.For(ShownLaunchAgent);

    private LaunchConfig? SelectedConfig => ShownAgentConfigs.Find(_selectedConfigId);

    /// <summary>A new configuration from a start (empty, or a copy of one of the agent's presets), selected and drafted.</summary>
    private void AddConfigFrom(string choice)
    {
        var configs = ShownAgentConfigs;
        var preset = LaunchPresets.For(ShownLaunchAgent).FirstOrDefault(item => item.Id == choice);
        var name = preset is null
            ? UniqueName(n => string.Format(CultureInfo.InvariantCulture, T.NewConfigurationName, n), configs)
            : UniqueName(n => n == 1 ? preset.Name : $"{preset.Name} ({n})", configs, 1);
        var config = (preset ?? new LaunchConfig("", name, [], [])) with
        {
            Id = LaunchConfigs.NewId(preset?.Id ?? name, configs.Items.Select(item => item.Id)),
            Name = name
        };
        _selectedConfigId = config.Id;
        ChangeLaunch(configs.Add(config));
    }

    private void EditConfig(string? id)
    {
        if (ShownAgentConfigs.Find(id) is null) return;

        _selectedConfigId = id;
        var snapshot = KeepConfigs();
        UpdateConfigurations();
        OpenConfigSheet(snapshot, null);
    }

    /// <summary>What a configuration's sheet takes the page back to on Cancel: the drafted configurations and the selection.</summary>
    private (LaunchConfigs? Launch, string? Selected) KeepConfigs()
    {
        CloseSheet();
        return (_draft.Launch, _selectedConfigId);
    }

    /// <param name="start">A new configuration's start (it is drafted already); null for one that is edited.</param>
    private void OpenConfigSheet((LaunchConfigs? Launch, string? Selected) snapshot, string? start)
    {
        var agent = ShownLaunchAgent;
        OpenSheet(new ConfigurationSheetViewModel(T, start is null ? [] : StartOptions(agent), start,
            choice =>
            {
                RestoreConfigs(snapshot);
                AddConfigFrom(choice);
            },
            () => RestoreConfigs(snapshot),
            () => ConfigName));
    }

    private void RestoreConfigs((LaunchConfigs? Launch, string? Selected) snapshot)
    {
        _selectedConfigId = snapshot.Selected;
        if (_draft.Launch != snapshot.Launch)
            Change(draft => draft with { Launch = snapshot.Launch });
        else
            UpdateConfigurations();
    }

    /// <summary>A new configuration's starts: an empty one, or a copy of one of the agent's presets with its flags.</summary>
    private IReadOnlyList<SelectOption> StartOptions(AgentKind agent)
    {
        return
        [
            new SelectOption(EmptyOption, T.EmptyConfiguration),
            .. LaunchPresets.For(agent).Select(preset => new SelectOption(preset.Id,
                $"{preset.Name}  ·  {string.Join(' ', LaunchConfigRules.Arguments(agent, preset))}"))
        ];
    }

    private void ChangeLaunch(AgentLaunchConfigs configs)
    {
        var agent = ShownLaunchAgent;
        Change(draft => draft with
        {
            Launch = (draft.Launch ?? _config?.LaunchConfigs ?? LaunchConfigs.None).With(agent, configs)
        });
    }

    /// <summary>The editors' state drafted as the selected configuration.</summary>
    private void PushEditors()
    {
        if (_fillingEditors) return;

        if (SelectedConfig is { } config && FromEditors(config) is var edited && edited != config)
            ChangeLaunch(ShownAgentConfigs.Replace(edited));
        else
            UpdateConfigurations();
    }

    private LaunchConfig FromEditors(LaunchConfig config)
    {
        return config with
        {
            Name = _configName,
            Arguments = FlagRows.Select(row => row.ToArgument()).ToList(),
            Environment = EnvRows.Select(row => row.ToVariable()).ToList()
        };
    }

    /// <summary>Rebuilds the table, the pickers, the preview and the problems; the editors only when they no longer match.</summary>
    private void UpdateConfigurations()
    {
        var agent = ShownLaunchAgent;
        var configs = ShownAgentConfigs;
        var selected = SelectedConfig;
        LaunchAgentOptions = FoundOrAllAgents().Select(kind => new SelectOption(kind, AgentKinds.DisplayName(kind)))
            .ToList();
        ConfigRows =
        [
            new LaunchConfigRow(null, T.NoConfiguration, "", configs.DefaultId is null, _selectedConfigId is null,
                ChooseConfigCommand, SelectConfigCommand, EditConfigRowCommand),
            .. configs.Items.Select(item => new LaunchConfigRow(item.Id, item.Name,
                string.Join(' ', LaunchConfigRules.Arguments(agent, item)),
                item.Id == configs.DefaultId, item.Id == _selectedConfigId, ChooseConfigCommand, SelectConfigCommand,
                EditConfigRowCommand))
        ];

        if (selected is null)
        {
            _editorFor = null;
            FlagRows = [];
            EnvRows = [];
            ConfigPreview = "";
            ConfigProblems = "";
        }
        else
        {
            if (_editorFor != selected.Id || FromEditors(selected) != selected) RebuildEditors(agent, selected);

            ConfigPreview = string.Format(CultureInfo.InvariantCulture, T.ConfigPreview,
                LaunchConfigRules.Preview(agent, selected));
            ConfigProblems = string.Join(Environment.NewLine,
                LaunchConfigRules.Check(agent, selected, configs.Items).Select(T.ProblemText));
        }

        SubscriptionConfigRows = SubscriptionRows(agent, configs);
        TrayVariableRows = TrayVariables.For(agent, Path.Combine(DataFolder, "codex", "<subscription>"))
            .Select(variable =>
                new TrayVariableRow(variable.Name, variable.Value, T.TrayVariableHelp(variable), T.SessionOnlyTag))
            .ToList();

        var usedFlags = FlagRows.Select(row => row.Flag).ToHashSet(StringComparer.Ordinal);
        FlagOptions =
        [
            .. KnownFlags.For(agent).Where(spec => !usedFlags.Contains(spec.Flag))
                .Select(spec => new SelectOption(spec.Flag, $"{spec.Flag}  ·  {T.FlagHelp(agent, spec)}")),
            new SelectOption(OtherOption, T.OtherFlag)
        ];
        var usedNames = EnvRows.Select(row => row.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        EnvOptions =
        [
            .. KnownFlags.EnvironmentFor(agent).Where(spec => !usedNames.Contains(spec.Name))
                .Select(spec => new SelectOption(spec.Name, $"{spec.Name}  ·  {T.EnvHelp(spec)}")),
            new SelectOption(OtherOption, T.OtherVariable)
        ];
        UpdateTelemetry();
        RaiseConfigurations();
        (Sheet as ConfigurationSheetViewModel)?.Refresh();
    }

    /// <summary>Each subscription of the agent with a select: the agent's default (named), none, or one of its configurations.</summary>
    private IReadOnlyList<SubscriptionConfigRow> SubscriptionRows(AgentKind agent, AgentLaunchConfigs configs)
    {
        var defaultText = T.AgentDefault(configs.Default?.Name);
        // This computer's configurations: a server's subscriptions choose among the server's own (decision 4).
        return _tiles.Where(tile => tile.Agent == agent && tile.IsLocal).Select(tile =>
        {
            string Value(string choice)
            {
                return tile.Id + ChoiceSeparator + choice;
            }

            IReadOnlyList<SelectOption> options =
            [
                new(Value(InheritOption), defaultText),
                new(Value(AgentLaunchConfigs.NoneChoice), T.NoConfiguration),
                .. configs.Items.Select(item => new SelectOption(Value(item.Id), item.Name))
            ];
            return new SubscriptionConfigRow(tile.Id, tile.Name, options,
                Value(configs.ChoiceOf(tile.Id) ?? InheritOption), ChooseSubscriptionConfigCommand);
        }).ToList();
    }

    private void RebuildEditors(AgentKind agent, LaunchConfig config)
    {
        _fillingEditors = true;
        try
        {
            _editorFor = config.Id;
            _configName = config.Name;
            Raise(nameof(ConfigName));
            FlagRows = config.Arguments.Select(argument =>
                FlagEditor(KnownFlags.Find(agent, argument.Flag), argument.Flag, argument.Value)).ToList();
            EnvRows = config.Environment.Select(variable => EnvEditor(variable.Name, variable.Value)).ToList();
        }
        finally
        {
            // The entry may have echoed a step on the way (""): the editors hold the configuration as it is.
            _configName = config.Name;
            _fillingEditors = false;
        }
    }

    private FlagRowEditor FlagEditor(FlagSpec? spec, string flag, string? value)
    {
        return new FlagRowEditor(spec, flag, value, spec is null ? "" : T.FlagHelp(ShownLaunchAgent, spec),
            T.DangerousFlag,
            PushEditors, SelectFlagRow);
    }

    private EnvRowEditor EnvEditor(string name, string value)
    {
        var spec = KnownFlags.EnvironmentFor(ShownLaunchAgent).FirstOrDefault(known => known.Name == name);
        return new EnvRowEditor(spec is not null, name, value, spec is null ? "" : T.EnvHelp(spec), PushEditors,
            SelectEnvRow);
    }

    private void SelectFlagRow(FlagRowEditor selected)
    {
        foreach (var row in FlagRows) row.IsSelected = ReferenceEquals(row, selected);

        RaiseConfigurations();
    }

    private void SelectEnvRow(EnvRowEditor selected)
    {
        foreach (var row in EnvRows) row.IsSelected = ReferenceEquals(row, selected);

        RaiseConfigurations();
    }

    private void MoveFlag(int step)
    {
        var rows = FlagRows.ToList();
        var at = rows.FindIndex(row => row.IsSelected);
        if (at < 0 || at + step < 0 || at + step >= rows.Count) return;

        (rows[at], rows[at + step]) = (rows[at + step], rows[at]);
        FlagRows = rows;
        PushEditors();
    }

    private static string UniqueName(Func<int, string> name, AgentLaunchConfigs configs, int? start = null)
    {
        var taken = configs.Items.Select(item => item.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var n = start ?? configs.Items.Count + 1;
        while (taken.Contains(name(n))) n++;

        return name(n);
    }

    private void RaiseConfigurations()
    {
        Raise(nameof(SelectedLaunchAgent));
        Raise(nameof(HasConfigEditor));
        Raise(nameof(HasFlagRows));
        Raise(nameof(HasEnvRows));
        Raise(nameof(CanRemoveConfig));
        Raise(nameof(CanEditConfig));
        Raise(nameof(CanRemoveFlag));
        Raise(nameof(CanRemoveVariable));
        Raise(nameof(HasConfigProblems));
        Raise(nameof(HasSubscriptionConfigRows));
    }
}