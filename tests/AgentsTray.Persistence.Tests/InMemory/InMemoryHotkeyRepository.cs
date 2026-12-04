using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Repositories.Settings;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryHotkeyRepository()
    : InMemoryRepository<HotkeyBinding, HotkeyAction>(binding => binding.Action), IHotkeyRepository;
