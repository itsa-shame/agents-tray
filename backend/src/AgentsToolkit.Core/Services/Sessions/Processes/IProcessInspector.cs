namespace AgentsToolkit.Core.Services.Sessions.Processes;

/// <summary>
///     What .NET does not tell about another process of the same user: its working folder, its
///     arguments, its parent and its environment. Every answer is null when the process is gone or not readable.
/// </summary>
public interface IProcessInspector
{
    string? WorkingDirectory(int pid);

    /// <summary>The arguments after the program itself (argv[1..]).</summary>
    IReadOnlyList<string>? Arguments(int pid);

    int? ParentId(int pid);

    /// <summary>
    ///     The asked environment variables the process has (keyed by the asked spelling; values are never
    ///     logged), or null when its environment cannot be read. It is the environment the process started with.
    /// </summary>
    IReadOnlyDictionary<string, string>? Variables(int pid, IReadOnlyCollection<string> names);
}