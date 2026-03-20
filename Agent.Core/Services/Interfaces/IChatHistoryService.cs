using Agent.Core.Models;

namespace Agent.Core.Services;

public interface IChatHistoryService
{
    Task<IReadOnlyList<ChatSessionRecord>> LoadByUserAsync(string userId, CancellationToken cancellationToken = default);
    Task SaveAsync(ChatSessionRecord session, CancellationToken cancellationToken = default);
}
