using Traika.Domain.Config;

namespace Traika.Persistence.Repositories.Settings;

/// <summary>The global shortcuts, one per action.</summary>
public interface IHotkeyRepository : IRepository<HotkeyBinding, HotkeyAction>;
