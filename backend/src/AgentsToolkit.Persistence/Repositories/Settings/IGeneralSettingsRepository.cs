using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Repositories.Settings;

/// <summary>The plain settings: a single row, there or not.</summary>
public interface IGeneralSettingsRepository
{
    /// <summary>The settings; null before the first save. A value that is not valid reads as its default.</summary>
    GeneralSettings? Get();

    void Save(GeneralSettings settings);
}
