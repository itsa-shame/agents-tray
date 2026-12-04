namespace AgentsTray.Core.Services.Launch.Models;

/// <summary>
///     A process to start. Arguments are passed one by one (ProcessStartInfo.ArgumentList quotes them);
///     an environment value of null removes the variable.
/// </summary>
public sealed record ProcessStartSpec(
    string FileName,
    IReadOnlyList<string> Arguments,
    IReadOnlyDictionary<string, string?> Environment,
    string? WorkingDirectory)
{
    public static readonly IReadOnlyDictionary<string, string?> NoEnvironment = new Dictionary<string, string?>();

    public static ProcessStartSpec Of(string fileName, params string[] arguments)
    {
        return new ProcessStartSpec(fileName, arguments, NoEnvironment, null);
    }
}