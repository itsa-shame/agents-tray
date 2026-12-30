using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Mapping;

namespace AgentsToolkit.Persistence.Tests;

/// <summary>Settings and subscriptions saved into a fresh database and read back, the way the app does it.</summary>
internal static class StoredSettings
{
    public static AppConfig RoundTrip(AppConfig config, AppConfig defaults)
    {
        using var db = new TestDatabase();
        db.Commit(work => AppConfigMapper.Write(work, config));
        return db.Read(work => AppConfigMapper.Read(work, defaults))!;
    }

    public static AccountsState RoundTrip(AccountsState state, DateTimeOffset now)
    {
        using var db = new TestDatabase();
        db.Commit(work => AccountsMapper.Write(work, state));
        return db.Read(work => AccountsMapper.Read(work, now))!;
    }
}
