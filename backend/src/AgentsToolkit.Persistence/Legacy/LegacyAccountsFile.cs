using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Persistence.Legacy;

/// <summary>
///     accounts.json, the subscriptions file of the versions before the database: read once by
///     <see cref="JsonImport" />. The main accounts always exist. An entry without "agent" is a Claude subscription, as
///     every entry was before Codex had subscriptions.
/// </summary>
internal sealed class LegacyAccountsFile(string path)
{
    public AccountsState Load(DateTimeOffset now)
    {
        if (!File.Exists(path)) return AccountsState.Initial(now);

        // IO errors propagate on purpose: importing "no accounts" would lose them.
        var text = SharedFile.ReadAllText(path);
        FileModel? model;
        try
        {
            model = JsonSerializer.Deserialize<FileModel>(text, JsonOptions.Compact);
        }
        catch (JsonException)
        {
            KeepAside();
            return AccountsState.Initial(now);
        }

        return model is null ? AccountsState.Initial(now) : ToState(model, now);
    }

    /// <summary>
    ///     Claude's main account first, then the entries in file order; the main Codex and Antigravity accounts
    ///     where the file has them, else last. Bad and repeated entries are dropped; a Claude subscription saved
    ///     under an id that is now reserved (a subscription named "Codex") gets a new one.
    /// </summary>
    private static AccountsState ToState(FileModel model, DateTimeOffset now)
    {
        var entries = model.Accounts ?? [];
        var storedMain = entries.FirstOrDefault(entry =>
            entry is { IsMain: true, Id: AccountsState.MainId } && AgentOf(entry) == AgentKind.Claude);
        var accounts = new List<Account>
        {
            Account.Main(storedMain?.CreatedAt ?? now) with
            {
                Name = ValidName(storedMain?.Name) ?? Account.DefaultMainName
            }
        };
        var fileIds = entries.Select(entry => entry.Id).OfType<string>().ToList();
        var moved = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (FromEntry(entry, accounts, fileIds, now) is not { } account) continue;

            if (account.Id != entry.Id) moved[entry.Id!] = account.Id;

            accounts.Add(account);
        }

        foreach (var agent in new[] { AgentKind.Codex, AgentKind.Antigravity }.Where(agent =>
                     !accounts.Any(a => a.IsMain && a.Agent == agent))) accounts.Add(Account.MainOf(agent, now));

        var claudeDefault = model.DefaultAccountId is { } id && moved.TryGetValue(id, out var movedId)
            ? movedId
            : model.DefaultAccountId;
        return new AccountsState(accounts, DefaultOf(accounts, AgentKind.Claude, claudeDefault))
        {
            DefaultCodexAccountId = DefaultOf(accounts, AgentKind.Codex, model.DefaultCodexAccountId),
            DefaultAntigravityAccountId = DefaultOf(accounts, AgentKind.Antigravity, model.DefaultAntigravityAccountId)
        };
    }

    /// <summary>The saved default when it names an account of that agent, else the agent's main one.</summary>
    private static string DefaultOf(IReadOnlyList<Account> accounts, AgentKind agent, string? saved)
    {
        return accounts.Any(a => a.Agent == agent && a.Id == saved) ? saved! : AccountsState.MainIdOf(agent);
    }

    /// <param name="accounts">The accounts taken so far (a repeated id is dropped).</param>
    /// <param name="fileIds">Every id in the file, so a new id never takes one of them.</param>
    private static Account? FromEntry(AccountModel entry, IReadOnlyList<Account> accounts,
        IReadOnlyList<string> fileIds, DateTimeOffset now)
    {
        var agent = AgentOf(entry);
        var name = ValidName(entry.Name);
        if (name is null || !Ids.IsAccountId(entry.Id) || accounts.Any(account => account.Id == entry.Id)) return null;

        var created = entry.CreatedAt ?? now;
        return agent switch
        {
            // accounts.json kept a Claude subscription as a setup token: it becomes one with a folder of its own, signed
            // in there later; the token is not kept. An entry without a token was a broken one.
            AgentKind.Claude when !entry.IsMain && !string.IsNullOrWhiteSpace(entry.ProtectedToken) =>
                new Account(ClaudeId(entry.Id!, accounts, fileIds), name, false, created),
            AgentKind.Claude => null,
            { } folders when AgentKinds.HasFolders(folders) && entry.IsMain &&
                             entry.Id == AccountsState.MainIdOf(folders) =>
                Account.MainOf(folders, created) with { Name = name },
            { } folders when AgentKinds.HasFolders(folders) && !entry.IsMain &&
                             !AccountsState.ReservedIds.Contains(entry.Id!) =>
                new Account(entry.Id!, name, false, created) { Agent = folders },
            _ => null
        };
    }

    private static string ClaudeId(string id, IReadOnlyList<Account> accounts, IReadOnlyList<string> fileIds)
    {
        return AccountsState.ReservedIds.Contains(id)
            ? Ids.AccountIdFor(id, accounts.Select(a => a.Id).Concat(fileIds).Concat(AccountsState.ReservedIds))
            : id;
    }

    /// <summary>No "agent" (files from before Codex subscriptions) is Claude; an agent without subscriptions is null.</summary>
    private static AgentKind? AgentOf(AccountModel entry)
    {
        return entry.Agent is null ? AgentKind.Claude :
            AgentKinds.Parse(entry.Agent) is { } agent && AgentKinds.HasSubscriptions(agent) ? agent : null;
    }

    private static string? ValidName(string? name)
    {
        var trimmed = name?.Trim();
        return trimmed is { Length: > 0 and <= Account.MaxNameLength } ? trimmed : null;
    }

    private void KeepAside()
    {
        try
        {
            File.Move(path, $"{path}.corrupt-{DateTime.UtcNow:yyyyMMddHHmmss}", false);
        }
        catch (IOException)
        {
            // The corrupt file stays where it is; the import renames it with the rest.
        }
    }

    private sealed record FileModel(
        string? DefaultAccountId,
        List<AccountModel>? Accounts,
        string? DefaultCodexAccountId = null,
        string? DefaultAntigravityAccountId = null);

    private sealed record AccountModel(
        string? Id,
        string? Name,
        bool IsMain,
        string? ProtectedToken,
        DateTimeOffset? CreatedAt,
        string? Agent = null);
}