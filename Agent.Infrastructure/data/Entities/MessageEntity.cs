namespace Agent.Infrastructure.Data.Entities;

public sealed class MessageEntity
{
    public string MessageId { get; set; } = string.Empty;
    public string ChatId { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public int SequenceNo { get; set; }
    public string Content { get; set; } = string.Empty;
    public string CreatedUtc { get; set; } = string.Empty;
    public ChatEntity? Chat { get; set; }
    public RoleEntity? Role { get; set; }
}
