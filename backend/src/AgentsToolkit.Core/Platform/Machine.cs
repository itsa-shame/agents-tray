using System.Collections.Frozen;

namespace AgentsToolkit.Core.Platform;

/// <summary>
///     The machine as the app and the CLI see it: the user's folders, which processes are theirs to scan, where the
///     user's own environment variables live, what a URL or a program path really points to. Core reads the machine
///     through <see cref="Current" /> wherever environment variables cannot redirect it (Windows' known folders, the
///     registry, URLs written into the code, absolute program paths). It is this machine in every build; a test build
///     (AGENTS_TOOLKIT_TEST_ENGINE) started with <see cref="SandboxVariable" /> reads the sandbox file it names instead
///     (<see cref="SandboxFile" />, docs/testing/harness).
/// </summary>
/// <param name="Home">The user's home folder (<see cref="Host.HomeDirectory()" />).</param>
/// <param name="LocalAppData">Windows' local application data; on macOS and Linux what .NET reports for it.</param>
/// <param name="AppData">Windows' roaming application data.</param>
/// <param name="ProgramFiles">Windows' program files.</param>
public sealed record Machine(string Home, string LocalAppData, string AppData, string ProgramFiles)
{
    /// <summary>The machine this process reads, loaded once.</summary>
    public static Machine Current => Loaded.Value;

    /// <summary>Where requests to the internet go instead; null for the internet itself.</summary>
    public UrlRewrite? Urls { get; init; }

    /// <summary>
    ///     The root of the system-wide folders the app looks into on macOS and Linux (<c>/usr/local/bin</c>,
    ///     <c>/opt/homebrew</c>, <c>/var/lib/dpkg</c>): <c>/</c>, or a sandbox's own folder, so a real agent or package
    ///     manager installed there stays out of a test.
    /// </summary>
    public string SystemRoot { get; init; } = "/";

    /// <summary>Programs started under another path (an absolute tool path such as /usr/bin/osascript), by full path.</summary>
    public IReadOnlyDictionary<string, string> Programs { get; init; } = FrozenDictionary<string, string>.Empty;

    /// <summary>A JSON file that keeps the user's own environment variables, instead of the registry or a shell profile.</summary>
    public string? UserEnvironmentFile { get; init; }

    /// <summary>When set, only processes that carry this variable with this value are the user's agents.</summary>
    public ProcessScope? Processes { get; init; }

    /// <summary>
    ///     Whether the Windows registry is read and written for the user's environment and installs' versions (false in a
    ///     sandbox).
    /// </summary>
    public bool ReadsRegistry { get; init; } = true;

    /// <summary>The variable that names a test build's sandbox file; processes started from the app inherit it.</summary>
    public const string SandboxVariable = "AGENTS_TOOLKIT_SANDBOX";

    private static readonly Lazy<Machine> Loaded = new(Load);

    /// <summary>This machine: the known folders as .NET reports them, HOME on macOS and Linux.</summary>
    public static Machine Real()
    {
        return new Machine(
            Host.HomeDirectory(Host.Current, Environment.GetEnvironmentVariable("HOME"),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
    }

    /// <summary>The address a request really goes to.</summary>
    public Uri Url(Uri uri)
    {
        return Urls?.Rewrite(uri) ?? uri;
    }

    /// <summary>The address a URL written into a command (an install script) really is.</summary>
    public string Url(string url)
    {
        return Urls is null ? url : Url(new Uri(url)).OriginalString;
    }

    /// <summary>The program to start for <paramref name="fileName" />.</summary>
    public string Program(string fileName)
    {
        return Programs.TryGetValue(fileName, out var mapped) ? mapped : fileName;
    }

    private static Machine Load()
    {
#if AGENTS_TOOLKIT_TEST_ENGINE
        if (Environment.GetEnvironmentVariable(SandboxVariable) is { Length: > 0 } sandbox)
            return SandboxFile.Load(sandbox);
#endif
        return Real();
    }
}
