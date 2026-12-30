using System.Diagnostics;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Core.Services.Memory;
using AgentsToolkit.Core.Services.Memory.Servers;
using AgentsToolkit.Core.Services.Memory.Store;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Memory;

/// <summary>
///     The store's real build, when <c>AGENTS_TOOLKIT_TEST_MEMORY_ARCHIVES</c> names a folder that holds this system's
///     pinned archive under its release name: unpacked into a scratch folder, initialised, started, asked, stopped.
///     Nothing outside the scratch folder is written, and no agent is wired. Without the variable it does nothing.
/// </summary>
[Trait("Needs", "MemoryArchive")]
public sealed class RealMemoryStoreTests(ITestOutputHelper output)
{
    public const string ArchivesVariable = "AGENTS_TOOLKIT_TEST_MEMORY_ARCHIVES";

    [Fact]
    public async Task The_pinned_build_installs_starts_answers_and_stops_inside_its_own_folder()
    {
        if (Environment.GetEnvironmentVariable(ArchivesVariable) is not { Length: > 0 } archives)
        {
            output.WriteLine($"{ArchivesVariable} names no folder: nothing to do.");
            return;
        }

        using var temp = new TempDir();
        var archive = MemoryRelease.ForThisComputer()!;
        var files = new MemoryFiles(temp.Combine("memory"), archive);
        using var store = new MemoryStore(files.Root, archive, Host.Current, archives, NullLoggerFactory.Instance);

        await store.InstallAsync((_, _) => { }, CancellationToken.None);
        await store.StartAsync(CancellationToken.None);

        Assert.True(store.Installed);
        Assert.True(store.Running);
        var port = Assert.NotNull(store.Port);
        Assert.True(await MemoryHealth.AnswersAsync(port, CancellationToken.None));
        var config = await File.ReadAllTextAsync(files.ConfigFile);
        Assert.Equal(port, MemoryConfigFile.Port(config));
        Assert.Contains("embedding_provider = \"none\"", config);
        Assert.True(File.Exists(Path.Combine(files.DataDir, "auth-tokens", "default")));
        Assert.Empty(Directory.GetFileSystemEntries(files.HomeDir));
        Assert.False(Directory.Exists(Path.Combine(files.DataDir, "models")) &&
                     Directory.GetFiles(Path.Combine(files.DataDir, "models"), "*", SearchOption.AllDirectories).Length > 0);
        Assert.True(store.DataBytes() > 0);

        store.Stop();

        Assert.False(store.Running);
        Assert.Null(store.Port);
        Assert.False(await MemoryHealth.AnswersAsync(port, CancellationToken.None));

        await store.StartAsync(CancellationToken.None);
        Assert.Equal(port, store.Port);
        // A server's key makes a user in the store, which must start again with it.
        var key = new MemoryKeys(files, new ProcessCommandRunner(TimeSpan.FromSeconds(30))).Issue("build-box");
        Assert.StartsWith("aim_", key.Token);
        store.Stop();

        await store.StartAsync(CancellationToken.None);
        Assert.True(await MemoryHealth.AnswersAsync(port, CancellationToken.None));
        store.Stop();
        MakeDeletable(files.DataDir);
    }

    [Fact]
    public async Task Cleaning_removes_every_page_and_the_store_starts_empty_with_its_port_and_token()
    {
        if (Environment.GetEnvironmentVariable(ArchivesVariable) is not { Length: > 0 } archives)
        {
            output.WriteLine($"{ArchivesVariable} names no folder: nothing to do.");
            return;
        }

        using var temp = new TempDir();
        var archive = MemoryRelease.ForThisComputer()!;
        var files = new MemoryFiles(temp.Combine("memory"), archive);
        using var store = new MemoryStore(files.Root, archive, Host.Current, archives, NullLoggerFactory.Instance);
        await store.InstallAsync((_, _) => { }, CancellationToken.None);
        await store.StartAsync(CancellationToken.None);
        var port = Assert.NotNull(store.Port);
        var token = await File.ReadAllTextAsync(Path.Combine(files.DataDir, "auth-tokens", "default"));
        var wrote = new ProcessCommandRunner(TimeSpan.FromSeconds(30)).Run(new ProcessStartSpec(files.Executable,
        [
            "--data-dir", files.DataDir, "write-page", "--workspace", "default", "--project", "acme-site", "--path",
            "notes/site.md", "--kind", "fact", "--body", "-"
        ], MemoryVariables.For(files), files.Root), "Привет — the site deploys from the release branch.\n");
        Assert.True(wrote.Succeeded, wrote.Error);
        var page = Assert.Single(Directory.GetFiles(Path.Combine(files.DataDir, "wiki"), "site.md", SearchOption.AllDirectories));
        // The text reached the store as UTF-8.
        Assert.Contains("Привет — the site deploys", await File.ReadAllTextAsync(page));
        Directory.CreateDirectory(Path.Combine(files.DataDir, "hook-spool"));
        await File.WriteAllTextAsync(Path.Combine(files.DataDir, "hook-spool", "queued.json"), "{}");

        // An agent's open session keeps the store's bridge running, and the clean works all the same.
        using var bridge = Bridge(files);
        Assert.Contains("\"result\"", await AskAsync(bridge));

        // While it runs: the store is stopped by the clean itself.
        store.Clear();

        Assert.False(bridge.HasExited);
        Assert.False(store.Running);
        Assert.Empty(Directory.GetFiles(Path.Combine(files.DataDir, "wiki"), "*", SearchOption.AllDirectories));
        Assert.Empty(Directory.GetFiles(Path.Combine(files.DataDir, "db"), "*", SearchOption.AllDirectories));
        Assert.Empty(Directory.GetFiles(Path.Combine(files.DataDir, "hook-spool")));
        Assert.Equal(token, await File.ReadAllTextAsync(Path.Combine(files.DataDir, "auth-tokens", "default")));

        await store.StartAsync(CancellationToken.None);

        Assert.Equal(port, store.Port);
        Assert.True(await MemoryHealth.AnswersAsync(port, CancellationToken.None));
        Assert.Empty(Directory.GetFiles(Path.Combine(files.DataDir, "wiki"), "site.md", SearchOption.AllDirectories));
        bridge.Kill();
        await bridge.WaitForExitAsync();
        store.Stop();
        MakeDeletable(files.DataDir);
    }

    /// <summary>The store's stdio bridge as an agent's MCP entry runs it.</summary>
    private static Process Bridge(MemoryFiles files)
    {
        var info = new ProcessStartInfo(files.Executable, ["mcp-bridge", "--no-session-id", "--data-dir", files.DataDir])
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true
        };
        ProcessEnvironment.Apply(info, MemoryVariables.For(files));
        return Process.Start(info)!;
    }

    /// <summary>The bridge's answer to the client's first message.</summary>
    private static async Task<string> AskAsync(Process bridge)
    {
        await bridge.StandardInput.WriteLineAsync(
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"tests","version":"1"}}}""");
        await bridge.StandardInput.FlushAsync();
        return await bridge.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(20)) ?? "";
    }

    /// <summary>The wiki is a git repository, whose objects are read-only files: made writable so the scratch folder can go.</summary>
    private static void MakeDeletable(string folder)
    {
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
    }
}
