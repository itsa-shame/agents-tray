using System.Text;
using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.Ssh;
using AgentsToolkit.Sandbox.Services.Ssh.Models;
using AgentsToolkit.Sandbox.Storage.Servers;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Sandbox.Tests.Services;

/// <summary>
///     A scratch sandbox with one fake server (<c>&lt;root&gt;/s/1</c>, scenario from the test), a local home, and an
///     ssh run against it with in-memory streams: what the stand-in printed and its exit code.
/// </summary>
public sealed class FakeServerFixture : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "at-sbx-" + Guid.NewGuid().ToString("N")[..8]);

    public string Home => Path.Combine(Root, "home");

    public string ServersFolder => Path.Combine(Root, FakeServers.Folder);

    public FakeServer Server { get; }

    /// <summary>This tray install's id as the tests' records name it.</summary>
    public const string Owner = "0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f0f";

    /// <summary>What the askpass helper answers (null: none is set).</summary>
    public string? Password { get; set; }

    public FakeServerFixture(JsonObject? scenario = null)
    {
        Directory.CreateDirectory(Home);
        Server = new FakeServer(Path.Combine(ServersFolder, "1"));
        Directory.CreateDirectory(Server.Root);
        Write(scenario ?? new JsonObject());
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, true);
        }
        catch (IOException)
        {
            // A process of a test still holds a file: the temp folder is cleaned later.
        }
    }

    /// <summary>The scenario written (address 203.0.113.10, port 22 unless given).</summary>
    public void Write(JsonObject scenario)
    {
        scenario["address"] ??= "203.0.113.10";
        File.WriteAllText(Server.ScenarioFile, scenario.ToJsonString());
    }

    public SshContext Context => new(Home, ServersFolder, Owner, _ => Password);

    public async Task<SshResult> SshAsync(IReadOnlyList<string> args, byte[]? input = null)
    {
        var output = new MemoryStream();
        var errors = new MemoryStream();
        var code = await new SshClient(new MemoryStream(input ?? []), output, errors, Context, NullLogger.Instance).RunAsync(args);
        return new SshResult(code, Encoding.UTF8.GetString(output.ToArray()), Encoding.UTF8.GetString(errors.ToArray()));
    }
}

/// <summary>An ssh run's exit code and what it printed on stdout and stderr.</summary>
public sealed record SshResult(int Code, string Output, string Errors)
{
    public IReadOnlyList<string> Lines => Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}
