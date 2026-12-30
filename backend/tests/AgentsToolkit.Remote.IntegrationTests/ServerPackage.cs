using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using AgentsToolkit.Core.Services.ServerSetup.Archives;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     The Linux server part (the backend and the CLI, self-contained linux-x64, no IDE plugins: what
///     scripts/package-linux-server.sh packs), published once for the process from this checkout (every fixture of
///     every class shares that publication: two at once would collide in the projects' obj folders), so its build is the one
///     the local side checks the hello against; and its archive, as setup sends it (executables 0755, owner 0).
///     <see cref="ServerArchives.Variable" /> names a folder of archives to use instead (the product reads the same
///     variable); the x64 one is unpacked for the tests that install it by hand.
/// </summary>
public sealed class ServerPackage : IAsyncLifetime
{
    /// <summary>The published server part, unpacked: agents-toolkit-cli, agents-toolkit-server.</summary>
    public string Folder => _published?.Folder ?? "";

    /// <summary>The folder of the archives (the backend's <c>server/</c>).</summary>
    public string Archives => _published?.Archives ?? "";

    /// <summary>A folder's and an executable's mode: 0755.</summary>
    private const UnixFileMode Dir = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                                     UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead |
                                     UnixFileMode.OtherExecute;

    private static readonly TimeSpan PublishTimeout = TimeSpan.FromMinutes(10);

    private static readonly string[] Executables = ["agents-toolkit-cli", "agents-toolkit-server", "createdump"];

    private static readonly Lock Gate = new();

    /// <summary>The one publication of the process; its scratch folder goes when the process ends.</summary>
    private static Task<Published>? _shared;

    private Published? _published;

    public async Task InitializeAsync()
    {
        Task<Published> shared;
        lock (Gate)
        {
            shared = _shared ??= PublishOnceAsync();
        }

        _published = await shared;
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    private static async Task<Published> PublishOnceAsync()
    {
        var scratch = Path.Combine(Path.GetTempPath(), "att-server-" + Guid.NewGuid().ToString("N")[..12]);
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try
            {
                if (Directory.Exists(scratch)) Directory.Delete(scratch, true);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // A file still in use at the exit: the system's temp cleanup takes the folder.
            }
        };
        var name = ServerArchives.NameOf(BackendBuild.Current.Split('+')[0], ServerArchitecture.X64);
        if (Environment.GetEnvironmentVariable(ServerArchives.Variable) is { Length: > 0 } given)
        {
            Directory.CreateDirectory(scratch);
            await using var gzip = new GZipStream(File.OpenRead(Path.Combine(given, name + ".tar.gz")),
                CompressionMode.Decompress);
            await TarFile.ExtractToDirectoryAsync(gzip, scratch, false);
            return new Published(Path.Combine(scratch, name), given);
        }

        var folder = Path.Combine(scratch, "stage", name);
        foreach (var project in new[] { "AgentsToolkit.Cli", "AgentsToolkit.ServerHost" })
            await PublishAsync(Path.Combine(Repository(), "backend", "src", project, project + ".csproj"), folder);
        var archives = Path.Combine(scratch, "server");
        Directory.CreateDirectory(archives);
        await PackAsync(folder, name, Path.Combine(archives, name + ".tar.gz"));
        return new Published(folder, archives);
    }

    /// <summary>The folder as <c>&lt;name&gt;/…</c> in a gzipped tar: directories 0755, executables 0755, the rest 0644, owner 0.</summary>
    private static async Task PackAsync(string folder, string name, string archive)
    {
        await using var file = File.Create(archive);
        await using var gzip = new GZipStream(file, CompressionLevel.Optimal);
        await using var tar = new TarWriter(gzip, TarEntryFormat.Gnu);
        await tar.WriteEntryAsync(Entry(TarEntryType.Directory, name + "/", Dir));
        foreach (var path in Directory.EnumerateFileSystemEntries(folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = name + "/" + Path.GetRelativePath(folder, path).Replace('\\', '/');
            if (Directory.Exists(path))
            {
                await tar.WriteEntryAsync(Entry(TarEntryType.Directory, relative + "/", Dir));
                continue;
            }

            var entry = Entry(TarEntryType.RegularFile, relative,
                Executables.Contains(Path.GetFileName(path)) ? Dir : UnixFileMode.UserRead | UnixFileMode.UserWrite |
                                                                     UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            await using var data = File.OpenRead(path);
            entry.DataStream = data;
            await tar.WriteEntryAsync(entry);
        }
    }

    private static GnuTarEntry Entry(TarEntryType type, string name, UnixFileMode mode)
    {
        return new GnuTarEntry(type, name) { Mode = mode, Uid = 0, Gid = 0, UserName = "root", GroupName = "root" };
    }

    private static async Task PublishAsync(string project, string output)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in new[]
                 {
                     "publish", project, "-c", "Release", "-r", "linux-x64", "--self-contained", "true",
                     "-p:IdePlugins=false", "-o", output, "--nologo", "-v", "quiet"
                 })
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet publish did not start.");
        var said = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync().WaitAsync(PublishTimeout);
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"dotnet publish {project} failed ({process.ExitCode}): {await said}{await errors}");
    }

    /// <summary>What one publication made: the unpacked server part and the folder of its archives.</summary>
    private sealed record Published(string Folder, string Archives);

    /// <summary>The checkout this test was built from: the folder above it that holds common/Directory.Build.props.</summary>
    internal static string Repository()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
            if (File.Exists(Path.Combine(folder.FullName, "common", "Directory.Build.props")))
                return folder.FullName;

        throw new InvalidOperationException("The checkout above the test's folder was not found.");
    }
}
