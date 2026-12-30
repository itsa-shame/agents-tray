using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Persistence.Repositories.Settings;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryBrowserProfileRepository()
    : InMemoryRepository<SubscriptionBrowser, string>(entry => entry.Key), IBrowserProfileRepository;
