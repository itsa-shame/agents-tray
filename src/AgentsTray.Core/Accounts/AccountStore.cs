using System.Text.Json;
using AgentsTray.Core.IO;

namespace AgentsTray.Core.Accounts;

/// <summary>accounts.json in the app's data folder. The main account always exists.</summary>
public sealed class AccountStore(string path)
{
    public AccountsState Load(DateTimeOffset now)
    {
        if (!File.Exists(path))
        {
            return AccountsState.Initial(now);
        }

        // IO errors propagate on purpose: answering "no accounts" here and saving later would wipe them.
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

    public void Save(AccountsState state)
    {
        var model = new FileModel(
            state.DefaultAccountId,
            state.Accounts.Select(a => new AccountModel(a.Id, a.Name, a.IsMain, a.ProtectedToken, a.CreatedAt)).ToList());
        SharedFile.WriteAllTextAtomic(path, JsonSerializer.Serialize(model, JsonOptions.Indented));
    }

    private static AccountsState ToState(FileModel model, DateTimeOffset now)
    {
        var entries = model.Accounts ?? [];
        var storedMain = entries.FirstOrDefault(entry => entry is { IsMain: true, Id: AccountsState.MainId });
        var main = Account.Main(storedMain?.CreatedAt ?? now) with { Name = ValidName(storedMain?.Name) ?? Account.DefaultMainName };
        var others = entries
            .Where(entry => !entry.IsMain && Ids.IsAccountId(entry.Id) && entry.Id != AccountsState.MainId
                && ValidName(entry.Name) is not null && !string.IsNullOrWhiteSpace(entry.ProtectedToken))
            .DistinctBy(entry => entry.Id)
            .Select(entry => new Account(entry.Id!, ValidName(entry.Name)!, false, entry.ProtectedToken, entry.CreatedAt ?? now));
        var accounts = new List<Account> { main };
        accounts.AddRange(others);
        var defaultId = accounts.Any(a => a.Id == model.DefaultAccountId) ? model.DefaultAccountId! : AccountsState.MainId;
        return new AccountsState(accounts, defaultId);
    }

    private static string? ValidName(string? name)
    {
        var trimmed = name?.Trim();
        return trimmed is { Length: > 0 and <= AccountOps.MaxNameLength } ? trimmed : null;
    }

    private void KeepAside()
    {
        try
        {
            File.Move(path, $"{path}.corrupt-{DateTime.UtcNow:yyyyMMddHHmmss}", overwrite: false);
        }
        catch (IOException)
        {
            // The corrupt file stays where it is; the next save replaces it.
        }
    }

    private sealed record FileModel(string? DefaultAccountId, List<AccountModel>? Accounts);

    private sealed record AccountModel(string? Id, string? Name, bool IsMain, string? ProtectedToken, DateTimeOffset? CreatedAt);
}
