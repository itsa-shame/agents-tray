using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Entities.Settings;
using Microsoft.EntityFrameworkCore;

namespace AgentsToolkit.Persistence.Repositories.Settings;

/// <summary>general_settings, one row (<see cref="GeneralSettingsEntity.ToGeneralSettings" /> checks each value).</summary>
internal sealed class GeneralSettingsRepository(AppDbContext context) : IGeneralSettingsRepository
{
    public GeneralSettings? Get()
    {
        return StorageGuard.Run(() =>
            context.GeneralSettings.AsNoTracking()
                    .FirstOrDefault(entity => entity.Id == GeneralSettingsEntity.SingleId) is { } stored
                ? stored.ToGeneralSettings()
                : null);
    }

    public void Save(GeneralSettings settings)
    {
        StorageGuard.Run(() =>
        {
            var written = GeneralSettingsEntity.From(settings);
            if (context.GeneralSettings.Find(GeneralSettingsEntity.SingleId) is { } stored)
                context.Entry(stored).CurrentValues.SetValues(written);
            else
                context.GeneralSettings.Add(written);
        });
    }
}
