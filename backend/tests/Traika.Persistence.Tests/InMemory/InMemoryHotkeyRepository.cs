using Traika.Domain.Config;
using Traika.Persistence.Repositories.Settings;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryHotkeyRepository()
    : InMemoryRepository<HotkeyBinding, HotkeyAction>(binding => binding.Action), IHotkeyRepository;
