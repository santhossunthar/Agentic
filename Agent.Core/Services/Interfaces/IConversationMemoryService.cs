using Agent.Core.Models;

namespace Agent.Core.Services;

public interface IConversationMemoryService
{
    string BuildPromptWithMemory(AssistantRequestContext context, string userMessage);
    void RecordTurn(AssistantRequestContext context, string userMessage, string assistantMessage);
}
