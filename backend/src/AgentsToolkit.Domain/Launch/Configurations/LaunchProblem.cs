namespace AgentsToolkit.Domain.Launch.Configurations;

/// <summary>A problem and where it is: the name, the flag at <see cref="Index" />, or the variable at it.</summary>
public sealed record LaunchProblem(LaunchProblemKind Kind, int Index, string Subject);