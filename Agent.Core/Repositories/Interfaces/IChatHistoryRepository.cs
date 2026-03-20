using Agent.Core.Models;

namespace Agent.Core.Repositories;

public interface IChatHistoryRepository
{
    Task<IReadOnlyList<ChatSessionRecord>> LoadByUserAsync(string userId, CancellationToken cancellationToken = default);
    Task SaveAsync(ChatSessionRecord session, CancellationToken cancellationToken = default);
}
