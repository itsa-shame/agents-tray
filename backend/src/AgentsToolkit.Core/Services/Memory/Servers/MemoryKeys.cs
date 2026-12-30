using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Memory.Servers;

/// <summary>
///     The keys of the machines that reach this computer's store (docs/shared-memory/PLAN.md, decision 8): each server
///     is a user of the store with one key (<c>aim_…</c>), issued and revoked by the store's own program against the
///     running store, with the root token of the data folder. The root token never leaves this computer.
/// </summary>
/// <param name="runner">Runs the store's program to its end.</param>
public sealed class MemoryKeys(MemoryFiles files, ICommandRunner runner)
{
    /// <summary>What the store shows beside a machine's key.</summary>
    private const string Label = "agents-toolkit";

    /// <summary>The store's user of a machine: letters, digits and '-' of its id after a prefix that tells whose it is.</summary>
    public static string UserOf(string machineId)
    {
        var clean = new string(machineId.ToLowerInvariant()
            .Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        // Kept from the time the app was Agents Tray: the store knows the machines, and what they wrote, by these users.
        return "agents-tray-" + (clean.Length > 0 ? clean : "server");
    }

    /// <summary>A new key for the machine; its user is made when the store has none of that name.</summary>
    /// <exception cref="MemoryException">The store refused, or its answer is not the one this reads.</exception>
    public MemoryKey Issue(string machineId)
    {
        var user = UserOf(machineId);
        // An existing user is refused by the store, and that is fine: the key's own call tells whether the user is there.
        Run("user", "add-human", "--username", user, "--json");
        var added = Run("api-key", "add", "--username", user, "--label", Label, "--json");
        if (!added.Succeeded) throw Failed("issue a key", added);

        try
        {
            var answer = JsonNode.Parse(added.Output);
            var id = answer?["credential"]?["id"]?.GetValue<string>();
            var token = answer?["token"]?.GetValue<string>();
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(token))
                throw new MemoryException(MemoryProblem.Setup, "The store's answer to a new key names no id or no key.");

            return new MemoryKey(id, token);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            throw new MemoryException(MemoryProblem.Setup, "The store's answer to a new key is not the JSON this reads.",
                error);
        }
    }

    /// <summary>The key revoked: a machine that still holds it is refused from now on. Revoking twice is fine.</summary>
    /// <exception cref="MemoryException">The store refused.</exception>
    public void Revoke(string credentialId)
    {
        var revoked = Run("api-key", "revoke", credentialId, "--yes");
        if (!revoked.Succeeded) throw Failed("revoke a key", revoked);
    }

    private CommandResult Run(params string[] arguments)
    {
        return runner.Run(new ProcessStartSpec(files.Executable, ["--data-dir", files.DataDir, .. arguments],
            MemoryVariables.For(files), files.Root));
    }

    /// <summary>The store's last line of words, never its output whole: an answer may carry a key.</summary>
    private static MemoryException Failed(string what, CommandResult result)
    {
        var last = result.Error.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .LastOrDefault(line => !line.Contains("aim_", StringComparison.Ordinal));
        return new MemoryException(MemoryProblem.Setup,
            $"The store could not {what}: {last ?? $"exit code {result.ExitCode}"}");
    }
}
