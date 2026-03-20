namespace Agent.Infrastructure.Data.Entities;

public sealed class ChatEntity
{
    public string ChatId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CreatedUtc { get; set; } = string.Empty;
    public string UpdatedUtc { get; set; } = string.Empty;
    public UserEntity? User { get; set; }
    public List<MessageEntity> Messages { get; set; } = [];
}
