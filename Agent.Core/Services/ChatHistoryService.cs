using Agent.Core.Models;
using Agent.Core.Repositories;

namespace Agent.Core.Services;

public sealed class ChatHistoryService(IChatHistoryRepository chatHistoryRepository) : IChatHistoryService
{
    public Task<IReadOnlyList<ChatSessionRecord>> LoadByUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        return chatHistoryRepository.LoadByUserAsync(userId, cancellationToken);
    }

    public Task SaveAsync(ChatSessionRecord session, CancellationToken cancellationToken = default)
    {
        return chatHistoryRepository.SaveAsync(session, cancellationToken);
    }
}
