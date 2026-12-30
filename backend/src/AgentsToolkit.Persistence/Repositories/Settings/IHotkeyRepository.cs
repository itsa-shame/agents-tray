using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Repositories.Settings;

/// <summary>The global shortcuts, one per action.</summary>
public interface IHotkeyRepository : IRepository<HotkeyBinding, HotkeyAction>;
