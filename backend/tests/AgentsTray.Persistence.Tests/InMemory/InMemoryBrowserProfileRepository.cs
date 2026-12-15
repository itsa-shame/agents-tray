using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Persistence.Repositories.Settings;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryBrowserProfileRepository()
    : InMemoryRepository<SubscriptionBrowser, string>(entry => entry.Key), IBrowserProfileRepository;
