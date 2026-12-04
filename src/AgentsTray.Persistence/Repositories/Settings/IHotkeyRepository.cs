using AgentsTray.Domain.Config;

namespace AgentsTray.Persistence.Repositories.Settings;

/// <summary>The global shortcuts, one per action.</summary>
public interface IHotkeyRepository : IRepository<HotkeyBinding, HotkeyAction>;
