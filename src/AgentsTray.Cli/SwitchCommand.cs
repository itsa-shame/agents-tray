using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.IO;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Logging;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Versions;

namespace AgentsTray.Cli;

/// <summary>
/// Runs in the terminal the versions page opens: moves one install of an agent to another version with the install
/// method's own command (shown before it runs, so its questions and progress are the user's to see), or, for the
/// Antigravity CLI's script install, downloads the build, checks its hash and swaps the binary. The install is looked
/// up again by a fresh scan, so only a real install of the agent can be the target. Waits for Enter at the end.
/// </summary>
internal static class SwitchCommand
{
    public static async Task<int> RunAsync(string[] args, AppPaths paths, FileLog log)
    {
        if (!TryParse(args, out var agent, out var path, out var version, out var error))
        {
            return Finish(error, 2, log);
        }

        using var http = new HttpText();
        var versions = new AgentVersions(paths, () => new AccountStore(paths.AccountsFile).Load(DateTimeOffset.UtcNow).Accounts, http);
        var install = versions.Scanner.Scan(agent).Find(path);
        if (install is null)
        {
            return Finish($"{AgentKinds.DisplayName(agent)} is not installed at {path}.", 1, log);
        }

        Console.WriteLine($"Agents tray: {AgentKinds.DisplayName(agent)} ({install.Method}) {install.Version ?? "?"} -> {version}");
        Console.WriteLine(install.Executable);
        Console.WriteLine();
        Console.CancelKeyPress += (_, e) => e.Cancel = true;

        int code;
        try
        {
            code = SwitchPlans.For(install, version, versions.Os, tool => versions.FindTool(tool, install.Executable)) switch
            {
                SwitchPlan.Run run => RunVisible(run),
                SwitchPlan.ReplaceAgy => await ReplaceAgyAsync(versions, install, version),
                SwitchPlan.Unsupported unsupported => Report(unsupported),
                _ => 1,
            };
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or HttpRequestException or InvalidDataException
            or TaskCanceledException or ArgumentException or Win32Exception)
        {
            log.Error($"switch: {AgentKinds.Code(agent)} {install.Method} -> {version}", failure);
            return Finish(failure.Message, 1, log);
        }

        var now = versions.Scanner.Scan(agent).Find(path)?.Version;
        Console.WriteLine();
        Console.WriteLine(now == version ? $"Done: {AgentKinds.DisplayName(agent)} {now}." : $"The install reports {now ?? "no version"} now.");
        if (install.Updates == UpdateOwner.Agent && !versions.Freeze.State(agent).IsFrozen)
        {
            Console.WriteLine("Its updates are not frozen: it may update itself again. Freeze them on the tray's versions page.");
        }

        log.Info($"switch: {AgentKinds.Code(agent)} {install.Method} {install.Version} -> {version}: exit {code}, now {now}");
        return Finish(null, code, log);
    }

    /// <summary>The method's command in this terminal, without the agent-session variables an app may have inherited.</summary>
    private static int RunVisible(SwitchPlan.Run run)
    {
        Console.WriteLine("> " + run.Display);
        var info = new ProcessStartInfo(run.Spec.FileName) { UseShellExecute = false, WorkingDirectory = run.Spec.WorkingDirectory ?? "" };
        foreach (var argument in run.Spec.Arguments)
        {
            info.ArgumentList.Add(argument);
        }

        ProcessEnvironment.Remove(info, ClaudeCommand.VariablesToDrop(Host.Current, info.Environment.Keys.ToList()));
        using var process = Process.Start(info) ?? throw new Win32Exception($"{run.Spec.FileName} did not start.");
        process.WaitForExit();
        return process.ExitCode;
    }

    /// <summary>A kept backup of the version, else its build (checked against its hash), in place of the script install's binary.</summary>
    private static async Task<int> ReplaceAgyAsync(AgentVersions versions, AgentInstall install, string version)
    {
        var staged = versions.Swap.Backup(version);
        if (staged is not null)
        {
            Console.WriteLine($"Using the copy of {version} kept by the tray.");
        }
        else
        {
            var build = await versions.Feeds.AgyBuildAsync(version, CancellationToken.None);
            if (build is null)
            {
                Console.WriteLine($"No download of the Antigravity CLI {version} is known for this system.");
                return 1;
            }

            staged = await DownloadAsync(versions.StagingDir, build);
        }

        try
        {
            Console.WriteLine($"Replacing {install.Executable}");
            versions.Swap.Install(install.Executable, install.Version, staged);
            return 0;
        }
        finally
        {
            if (staged.StartsWith(versions.StagingDir, StringComparison.OrdinalIgnoreCase))
            {
                SharedFile.TryDelete(staged);
            }
        }
    }

    private static async Task<string> DownloadAsync(string staging, AgyBuild build)
    {
        Directory.CreateDirectory(staging);
        var name = Path.GetFileName(new Uri(build.Url).AbsolutePath);
        var file = Path.Combine(staging, name);
        Console.WriteLine($"> download {build.Url}");
        var shown = -1L;
        await HttpText.DownloadAsync(new Uri(build.Url), file, (done, total) =>
        {
            // Every tenth of the size (every 25 MB when the size is not known).
            var step = total is > 0 ? done * 10 / total.Value : done / (25L * 1024 * 1024);
            if (step != shown)
            {
                shown = step;
                var megabytes = done / (1024 * 1024);
                Console.WriteLine(total is { } size ? $"  {megabytes} / {size / (1024 * 1024)} MB" : $"  {megabytes} MB");
            }
        }, CancellationToken.None);
        if (!AgyBinarySwap.HashMatches(file, build))
        {
            SharedFile.TryDelete(file);
            throw new InvalidDataException("The download does not match its published hash; nothing was replaced.");
        }

        Console.WriteLine($"  {build.HashKind} checked.");
        if (!name.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase))
        {
            return file;
        }

        var extracted = AgyBinarySwap.Extract(file, "antigravity", Path.Combine(staging, "extract"));
        SharedFile.TryDelete(file);
        return extracted;
    }

    private static int Report(SwitchPlan.Unsupported unsupported)
    {
        Console.WriteLine(unsupported.Reason switch
        {
            SwitchBlock.HomebrewKeepsNewest => "Homebrew keeps only the newest version of a cask; this install cannot go to another one.",
            SwitchBlock.SystemPackage => "This install belongs to the system's package manager; pick its version there.",
            SwitchBlock.ToolMissing => $"{unsupported.Tool} was not found on PATH.",
            _ => "The tray does not know how this install got here, so it cannot change its version.",
        });
        return 1;
    }

    private static bool TryParse(string[] args, out AgentKind agent, out string path, out string version, out string error)
    {
        agent = AgentKind.Claude;
        path = "";
        version = "";
        error = "";
        for (var i = 0; i < args.Length; i++)
        {
            var value = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--agent" when AgentKinds.Parse(value) is { } parsed:
                    agent = parsed;
                    i++;
                    break;
                case "--install" when value is not null && Path.IsPathFullyQualified(value):
                    path = value;
                    i++;
                    break;
                case "--to" when SemanticVersion.Parse(value) is { } parsed:
                    version = parsed.ToString();
                    i++;
                    break;
                default:
                    error = $"Unexpected argument: {args[i]}";
                    return false;
            }
        }

        if (path.Length == 0 || version.Length == 0)
        {
            error = "switch needs --install <path> and --to <version>.";
            return false;
        }

        return true;
    }

    private static int Finish(string? message, int code, FileLog log)
    {
        if (message is not null)
        {
            log.Error("switch: " + message);
            Console.Error.WriteLine("agents-tray: " + message);
        }

        Console.WriteLine("Press Enter to close this window.");
        Console.ReadLine();
        return code;
    }
}
