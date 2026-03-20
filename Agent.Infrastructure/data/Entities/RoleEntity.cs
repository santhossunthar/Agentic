namespace Agent.Infrastructure.Data.Entities;

public sealed class RoleEntity
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public List<MessageEntity> Messages { get; set; } = [];
}
