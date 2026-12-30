using Microsoft.EntityFrameworkCore.Design;

namespace AgentsToolkit.Persistence;

/// <summary>
///     The context <c>dotnet ef</c> builds migrations with: Core is its own startup project, so the tool needs no app.
///     The file is a scratch name in the temp folder; adding a migration never opens it.
/// </summary>
internal sealed class AppDbContextDesignFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        return new AppDbContext(AppDatabase.OptionsFor(Path.Combine(Path.GetTempPath(), "agents-toolkit-design.db")));
    }
}
