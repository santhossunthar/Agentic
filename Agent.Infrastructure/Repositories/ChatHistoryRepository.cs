using Agent.Core.Models;
using Agent.Core.Repositories;
using Agent.Infrastructure.Data;
using Agent.Infrastructure.Data.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Agent.Infrastructure.Repositories;

public sealed class ChatHistoryRepository : IChatHistoryRepository
{
    private static readonly Lock InitLock = new();
    private static bool _initialized;
    private static readonly string[] RequiredTables = ["users", "roles", "chats", "messages"];

    private readonly string _dbPath;
    private readonly string _connectionString;

    public ChatHistoryRepository()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Constants.SettingsFolderName);
        Directory.CreateDirectory(folder);
        _dbPath = Path.Combine(folder, Constants.DatabaseFileName);
        _connectionString = $"Data Source={_dbPath}";
    }

    public async Task<IReadOnlyList<ChatSessionRecord>> LoadByUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        await using var db = CreateDbContext();
        var chats = await db.Chats
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.UpdatedUtc)
            .Include(x => x.Messages.OrderBy(m => m.SequenceNo))
                .ThenInclude(x => x.Role)
            .ToListAsync(cancellationToken);

        return chats.Select(ToRecord).ToList();
    }

    public async Task SaveAsync(ChatSessionRecord session, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        await using var db = CreateDbContext();
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        await EnsureUserAsync(db, session.UserId, cancellationToken);

        var chat = await db.Chats.FirstOrDefaultAsync(x => x.ChatId == session.SessionId, cancellationToken);
        var createdAt = chat is null ? session.CreatedAt : ParseUtc(chat.CreatedUtc);

        if (chat is null)
        {
            chat = new ChatEntity { ChatId = session.SessionId, UserId = session.UserId };
            db.Chats.Add(chat);
        }

        chat.Title = session.Title;
        chat.CreatedUtc = FormatUtc(createdAt);
        chat.UpdatedUtc = FormatUtc(session.UpdatedAt == default ? DateTimeOffset.UtcNow : session.UpdatedAt);

        var existingMessages = await db.Messages.Where(x => x.ChatId == session.SessionId).ToListAsync(cancellationToken);
        if (existingMessages.Count > 0)
        {
            db.Messages.RemoveRange(existingMessages);
        }

        var roleMap = await db.Roles.AsNoTracking().ToDictionaryAsync(
            x => x.RoleName,
            x => x.RoleId,
            StringComparer.OrdinalIgnoreCase,
            cancellationToken);

        for (var i = 0; i < session.Messages.Count; i++)
        {
            var message = session.Messages[i];
            var roleId = ResolveRoleId(roleMap, message.Role);
            db.Messages.Add(new MessageEntity
            {
                MessageId = Guid.NewGuid().ToString("N"),
                ChatId = session.SessionId,
                RoleId = roleId,
                SequenceNo = i + 1,
                Content = message.Content,
                CreatedUtc = FormatUtc(message.Timestamp)
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    private static ChatSessionRecord ToRecord(ChatEntity entity)
    {
        return new ChatSessionRecord
        {
            SessionId = entity.ChatId,
            UserId = entity.UserId,
            Title = entity.Title,
            CreatedAt = ParseUtc(entity.CreatedUtc),
            UpdatedAt = ParseUtc(entity.UpdatedUtc),
            Messages = entity.Messages
                .OrderBy(x => x.SequenceNo)
                .Select(x => new ChatMessage(
                    x.Role?.RoleName ?? "assistant",
                    x.Content,
                    ParseUtc(x.CreatedUtc)))
                .ToList()
        };
    }

    private static int ResolveRoleId(Dictionary<string, int> roleMap, string role)
    {
        if (roleMap.TryGetValue(role, out var id))
        {
            return id;
        }

        return roleMap.TryGetValue("assistant", out var fallbackId) ? fallbackId : 3;
    }

    private static string FormatUtc(DateTimeOffset timestamp)
    {
        var utc = timestamp == default ? DateTimeOffset.UtcNow : timestamp.ToUniversalTime();
        return utc.ToString("O", CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset ParseUtc(string timestamp)
    {
        return DateTimeOffset.TryParse(timestamp, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed
            : DateTimeOffset.UtcNow;
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized)
        {
            return;
        }

        lock (InitLock)
        {
            if (_initialized)
            {
                return;
            }

            InitializeSchema();
            _initialized = true;
        }

        await Task.CompletedTask;
    }

    private void InitializeSchema()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        if (HasAllRequiredTables(conn))
        {
            return;
        }

        var script = LoadSchemaScript();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = script;
        cmd.ExecuteNonQuery();
    }

    private static bool HasAllRequiredTables(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table';";
        using var reader = cmd.ExecuteReader();
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.Read())
        {
            if (!reader.IsDBNull(0))
            {
                existing.Add(reader.GetString(0));
            }
        }

        return RequiredTables.All(existing.Contains);
    }

    private static string LoadSchemaScript()
    {
        var path = Path.Combine(AppContext.BaseDirectory, Constants.SchemaScriptRelativePath);
        if (File.Exists(path))
        {
            return File.ReadAllText(path);
        }

        var rootPath = FindSchemaFromRoot();
        if (rootPath is not null)
        {
            return File.ReadAllText(rootPath);
        }

        throw new InvalidOperationException("Database schema file migrations/db.sql was not found.");
    }

    private static string? FindSchemaFromRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "migrations", "db.sql");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        return null;
    }

    private AgentDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AgentDbContext>()
            .UseSqlite(_connectionString)
            .Options;
        return new AgentDbContext(options);
    }

    private static async Task EnsureUserAsync(AgentDbContext db, string userId, CancellationToken cancellationToken)
    {
        var existing = await db.Users.AnyAsync(x => x.UserId == userId, cancellationToken);
        if (existing)
        {
            return;
        }

        db.Users.Add(new UserEntity
        {
            UserId = userId,
            DisplayName = userId,
            CreatedUtc = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)
        });
    }
}
