using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Repositories.Settings;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryGeneralSettingsRepository : IGeneralSettingsRepository
{
    private GeneralSettings? _settings;

    public GeneralSettings? Get()
    {
        return _settings;
    }

    public void Save(GeneralSettings settings)
    {
        _settings = settings;
    }

    public void CopyFrom(InMemoryGeneralSettingsRepository source)
    {
        _settings = source._settings;
    }
}
