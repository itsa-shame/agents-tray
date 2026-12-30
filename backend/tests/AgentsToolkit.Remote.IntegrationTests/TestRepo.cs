using System.Diagnostics;
using System.Text;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A made-up repository for the folder tests (R6): text files in nested folders, a <c>.gitignore</c> (build output,
///     logs, <c>.env</c>), ignored build output and a <c>.env</c>, a script committed as executable; LF or CRLF in its
///     working tree; a neutral identity. Git runs here as the test's own (git must be on PATH).
/// </summary>
internal sealed class TestRepo(string folder)
{
    public string Folder { get; } = folder;

    public const string Ignore = "bin/\nobj/\n*.log\n.env\nnode_modules/\n";

    /// <param name="files">How many text files.</param>
    /// <param name="crlf">The working tree with CRLF (core.autocrlf=true), as Git for Windows checks out by default.</param>
    public static TestRepo Create(string folder, int files, bool crlf = false)
    {
        var repo = new TestRepo(folder);
        Directory.CreateDirectory(folder);
        repo.Git("init", "-q", "-b", "main");
        repo.Git("config", "user.name", "Test User");
        repo.Git("config", "user.email", "user@example.com");
        repo.Git("config", "core.autocrlf", crlf ? "true" : "false");
        var eol = crlf ? "\r\n" : "\n";
        for (var i = 0; i < files; i++)
        {
            var parts = new[] { $"pkg{i / 7 % 9}", $"mod{i / 3 % 5}", $"sub{i % 3}" }.Take(i % 4);
            repo.Write(Path.Combine(["src", .. parts, $"file{i:00000}.txt"]),
                string.Join(eol, Enumerable.Range(0, 5 + i % 20).Select(line => $"line {line} of file {i}")) + eol);
        }

        repo.Write(".gitignore", Ignore.Replace("\n", eol, StringComparison.Ordinal));
        repo.Write("README.md", "# Site" + eol + eol + "A made-up project." + eol);
        repo.Write("scripts/run.sh", "#!/bin/sh\necho run-ok\n");
        repo.Write("bin/app.dll", "build output here\n");
        repo.Write("debug.log", "a log line\n");
        repo.Write(".env", "TOKEN=made-up\n");
        // Tracked although a rule matches them: in an ignored folder, and by a rule's name.
        repo.Write("obj/kept/tracked.txt", "tracked under an ignored folder\n");
        repo.Write("logs/kept.log", "tracked although *.log\n");
        repo.Git("add", "-A");
        repo.Git("add", "-f", "obj/kept/tracked.txt", "logs/kept.log");
        repo.Git("update-index", "--chmod=+x", "scripts/run.sh");
        repo.Git("commit", "-q", "-m", "first");
        return repo;
    }

    public void Write(string relative, string text)
    {
        var path = Path.Combine(Folder, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, new UTF8Encoding(false));
    }

    public string Read(string relative)
    {
        return File.ReadAllText(Path.Combine(Folder, relative.Replace('/', Path.DirectorySeparatorChar)));
    }

    public bool Has(string relative)
    {
        var path = Path.Combine(Folder, relative.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(path) || Directory.Exists(path);
    }

    /// <summary>A commit of everything, with a message.</summary>
    public string Commit(string message)
    {
        Git("add", "-A");
        Git("commit", "-q", "-m", message);
        return Git("rev-parse", "HEAD").Trim();
    }

    /// <summary><c>git status --porcelain</c>'s lines.</summary>
    public IReadOnlyList<string> Status()
    {
        return Git("status", "--porcelain=v1", "-uall").Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Git's output; a failure throws with what it said.</summary>
    public string Git(params string[] arguments)
    {
        var info = new ProcessStartInfo("git")
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
            WorkingDirectory = Folder
        };
        info.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0
            ? output.Result.Replace("\r\n", "\n", StringComparison.Ordinal)
            : throw new InvalidOperationException($"git {string.Join(' ', arguments)}: {error}");
    }
}
