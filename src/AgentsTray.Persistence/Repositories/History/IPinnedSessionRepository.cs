using AgentsTray.Domain.Config;

namespace AgentsTray.Persistence.Repositories.History;

/// <summary>The sessions pinned to the top of Recent, by session id, the latest pin first.</summary>
public interface IPinnedSessionRepository : IOrderedRepository<PinnedSession, string>;
