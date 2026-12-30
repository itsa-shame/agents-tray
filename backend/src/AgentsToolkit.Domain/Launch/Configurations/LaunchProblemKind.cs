namespace AgentsToolkit.Domain.Launch.Configurations;

/// <summary>What is wrong with a part of a configuration.</summary>
public enum LaunchProblemKind
{
    NameEmpty,
    NameTaken,
    FlagInvalid,
    FlagReserved,
    ValueMissing,
    ValueNotTaken,
    ValueNotAChoice,
    ValueUnsafe,
    VariableInvalid,
    VariableReserved,
    VariableUnsafe
}