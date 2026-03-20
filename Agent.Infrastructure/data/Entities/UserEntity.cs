namespace Agent.Infrastructure.Data.Entities;

public sealed class UserEntity
{
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string CreatedUtc { get; set; } = string.Empty;
    public List<ChatEntity> Chats { get; set; } = [];
}
