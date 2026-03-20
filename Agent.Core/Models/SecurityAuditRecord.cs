namespace Agent.Core.Models;

public sealed record SecurityAuditRecord(
    string EventType,
    DateTimeOffset Timestamp,
    string QueryPreview,
    string Command,
    int RedactionCount,
    int TruncatedChars,
    bool StructuredFilterApplied,
    bool Allowed,
    string? Reason);
