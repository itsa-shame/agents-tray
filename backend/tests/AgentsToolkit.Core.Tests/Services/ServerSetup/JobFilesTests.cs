using System.Diagnostics;
using AgentsToolkit.Core.Services.ServerSetup.Steps;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

/// <summary>
///     The jobs' files as lib.sh keeps them, run by the system's sh on scratch folders (macOS and Linux; the scripts run on
///     Linux servers): what a finished clean removes late (at_job_tidy) never takes a newer run's files or folder, and a
///     job's files are written into a folder made again when a clean has just taken it away.
/// </summary>
public sealed class JobFilesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "at-jobs-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    [Fact]
    public void A_finished_clean_removes_its_own_and_older_jobs_files_and_keeps_a_newer_runs()
    {
        if (OperatingSystem.IsWindows()) return;

        var output = Run("""
            job "$jobs/packages" 0123456789abcdef 'done 0' 202601010000
            job "$jobs/clean" fedcba9876543210 'done 0' 202601010100
            job "$jobs/update" 1111222233334444 running ''
            at_job_tidy "$jobs/clean" fedcba9876543210
            ls "$jobs" | tr '\n' ' '
            """);

        Assert.Equal("update.log update.sh update.status update.token", output.Trim());
    }

    [Fact]
    public void A_clean_whose_name_another_run_has_taken_leaves_that_runs_files()
    {
        if (OperatingSystem.IsWindows()) return;

        var output = Run("""
            job "$jobs/clean" aaaabbbbccccdddd starting ''
            at_job_tidy "$jobs/clean" fedcba9876543210
            ls "$jobs" | tr '\n' ' '
            """);

        Assert.Equal("clean.log clean.sh clean.status clean.token", output.Trim());
    }

    [Fact]
    public void With_nothing_else_left_the_folders_and_the_lock_go()
    {
        if (OperatingSystem.IsWindows()) return;

        var output = Run("""
            job "$jobs/clean" fedcba9876543210 'done 0' 202601010100
            : > "$AT_JOBS_LOCK"
            at_job_tidy "$jobs/clean" fedcba9876543210
            [ -e "$root/run" ] && echo run-left
            [ -e "$AT_JOBS_LOCK" ] && echo lock-left
            echo checked
            """);

        Assert.Equal("checked", output.Trim());
    }

    [Fact]
    public void A_jobs_files_are_written_into_a_folder_made_again()
    {
        if (OperatingSystem.IsWindows()) return;

        var output = Run("""
            rmdir "$jobs" "$root/run"
            at_job_locked at_job_files "$jobs/update" 1111222233334444 && cat "$jobs/update.status" "$jobs/update.token"
            """);

        Assert.Equal("starting\n1111222233334444", output.Trim());
    }

    /// <summary>lib.sh, the scratch folders (<c>$jobs</c> = <c>&lt;root&gt;/run/jobs</c>) and a helper writing a job's files, then the lines.</summary>
    private string Run(string lines)
    {
        Directory.CreateDirectory(_root);
        var script = Path.Combine(_root, "test.sh");
        File.WriteAllText(script, string.Join("\n",
            ScriptSource.Text("lib"),
            $"root='{_root}'",
            "jobs=\"$root/run/jobs\"",
            "AT_JOBS_LOCK=\"$root/lock/agents-toolkit-remote.lock\"",
            "mkdir -p \"$jobs\" \"$root/lock\"",
            // job <base> <token> <status> <touch -t time of its token and status, or empty: now>
            "job() { : > \"$1.sh\"; : > \"$1.log\"; echo \"$2\" > \"$1.token\"; echo \"$3\" > \"$1.status\";",
            "  [ -n \"$4\" ] && touch -t \"$4\" \"$1.token\" \"$1.status\"; return 0; }",
            lines.ReplaceLineEndings("\n"), ""));
        var start = new ProcessStartInfo("/bin/sh", [script])
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
        };
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        var errors = process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(TimeSpan.FromSeconds(30)), "sh did not end");
        Assert.True(process.ExitCode == 0, errors);
        return output;
    }
}
