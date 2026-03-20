namespace Agent.Core.Models;

public sealed record AssistantRequestContext(string SessionId, string UserId)
{
    public static AssistantRequestContext Default { get; } = new("default-session", "default-user");
}
