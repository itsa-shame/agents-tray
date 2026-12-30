using System.Globalization;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch.Configurations;
using AgentsToolkit.Domain.Launch.Telemetry;

namespace AgentsToolkit.WinUI.Resources;

/// <summary>The texts of the settings' launch configurations page and the descriptions of the agents' known flags.</summary>
public sealed partial class Texts
{
    public string SettingsConfigurations => Get();
    public string ConfigurationsField => Get();
    public string NoConfiguration => Get();
    public string AddConfiguration => Get();
    public string RemoveConfiguration => Get();
    public string CopyConfiguration => Get();
    public string EditConfiguration => Get();
    public string NewConfigurationTitle => Get();
    public string EditConfigurationTitle => Get();
    public string ConfigStepStart => Get();
    public string ConfigStepName => Get();
    public string ConfigStepFlags => Get();
    public string ConfigStepVariables => Get();
    public string ConfigStepCheck => Get();
    public string ConfigStartField => Get();
    public string ConfigAdd => Get();
    public string ConfigDone => Get();
    public string NewConfigurationName => Get();
    public string ConfigNameField => Get();
    public string ArgumentsField => Get();
    public string ColumnArguments => Get();
    public string AddFlag => Get();
    public string OtherFlag => Get();
    public string RemoveRow => Get();
    public string MoveUp => Get();
    public string MoveDown => Get();
    public string EnvironmentField => Get();
    public string AddVariable => Get();
    public string OtherVariable => Get();
    public string ConfigPreview => Get();
    public string ConfigurationsHelp => Get();
    public string DangerousFlag => Get();
    public string ProblemNameEmpty => Get();
    public string ProblemNameTaken => Get();
    public string ProblemFlagInvalid => Get();
    public string ProblemFlagReserved => Get();
    public string ProblemValueMissing => Get();
    public string ProblemValueNotTaken => Get();
    public string ProblemValueNotAChoice => Get();
    public string ProblemValueUnsafe => Get();
    public string ProblemVariableInvalid => Get();
    public string ProblemVariableReserved => Get();
    public string ProblemVariableUnsafe => Get();
    public string ConfigurationMenu => Get();
    public string EditConfigurations => Get();
    public string SearchWordsConfigurations => Get();
    public string AgentDefaultChoice => Get();
    public string AgentDefaultNone => Get();

    public string NewConfiguration => Get();
    public string EmptyConfiguration => Get();
    public string SubscriptionsConfigHelp => Get();
    public string TrayVariablesField => Get();
    public string SessionOnlyTag => Get();
    public string TrayVariablesHelp => Get();
    public string TrayVariableWhenOtherSubscription => Get();
    public string TrayVariableWhenAlways => Get();
    public string TrayVariableWhenFrozen => Get();
    public string TrayVariableWhenBrowserProfile => Get();
    public string ConfigurationTip => Get();
    public string ConfigColumnChosen => Get();
    public string SettingsTelemetry => Get();
    public string SearchWordsTelemetry => Get();
    public string TelemetryField => Get();
    public string TelemetryHelp => Get();
    public string TelemetryAntigravityNote => Get();

    /// <summary>What a telemetry switch turns off (<see cref="TelemetrySwitch.LabelKey" />).</summary>
    public string TelemetryLabel(TelemetrySwitch item)
    {
        return Get(item.LabelKey);
    }

    /// <summary>"Agent default (Plan)", or "Agent default (none)" while the agent has no default.</summary>
    public string AgentDefault(string? configName)
    {
        return configName is null
            ? AgentDefaultNone
            : string.Format(CultureInfo.InvariantCulture, AgentDefaultChoice, configName);
    }

    /// <summary>What a variable the tray sets is for, and when it sets it.</summary>
    public string TrayVariableHelp(TrayVariable variable)
    {
        return $"{Get(variable.HelpKey)} ({variable.When switch
        {
            TrayVariableWhen.OtherSubscription => TrayVariableWhenOtherSubscription,
            TrayVariableWhen.Frozen => TrayVariableWhenFrozen,
            TrayVariableWhen.BrowserProfile => TrayVariableWhenBrowserProfile,
            _ => TrayVariableWhenAlways
        }})";
    }

    /// <summary>What a known flag does, from the agent's own help.</summary>
    public string FlagHelp(AgentKind agent, FlagSpec flag)
    {
        return Get(flag.HelpKey(agent));
    }

    public string EnvHelp(EnvSpec variable)
    {
        return Get(variable.HelpKey);
    }

    /// <summary>A problem of a configuration, naming the flag or variable it is about.</summary>
    public string ProblemText(LaunchProblem problem)
    {
        return string.Format(CultureInfo.InvariantCulture, problem.Kind switch
        {
            LaunchProblemKind.NameEmpty => ProblemNameEmpty,
            LaunchProblemKind.NameTaken => ProblemNameTaken,
            LaunchProblemKind.FlagInvalid => ProblemFlagInvalid,
            LaunchProblemKind.FlagReserved => ProblemFlagReserved,
            LaunchProblemKind.ValueMissing => ProblemValueMissing,
            LaunchProblemKind.ValueNotTaken => ProblemValueNotTaken,
            LaunchProblemKind.ValueNotAChoice => ProblemValueNotAChoice,
            LaunchProblemKind.ValueUnsafe => ProblemValueUnsafe,
            LaunchProblemKind.VariableInvalid => ProblemVariableInvalid,
            LaunchProblemKind.VariableReserved => ProblemVariableReserved,
            _ => ProblemVariableUnsafe
        }, problem.Subject);
    }
}