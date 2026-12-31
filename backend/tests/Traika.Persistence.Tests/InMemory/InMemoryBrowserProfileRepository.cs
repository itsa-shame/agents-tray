using Traika.Domain.Config.Browsers;
using Traika.Persistence.Repositories.Settings;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryBrowserProfileRepository()
    : InMemoryRepository<SubscriptionBrowser, string>(entry => entry.Key), IBrowserProfileRepository;
