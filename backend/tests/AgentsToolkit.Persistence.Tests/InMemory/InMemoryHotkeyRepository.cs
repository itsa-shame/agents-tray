using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Repositories.Settings;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryHotkeyRepository()
    : InMemoryRepository<HotkeyBinding, HotkeyAction>(binding => binding.Action), IHotkeyRepository;
