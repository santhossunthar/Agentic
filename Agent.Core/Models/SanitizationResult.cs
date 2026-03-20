namespace Agent.Core.Models;

public sealed record SanitizationResult(
    string SanitizedText,
    int RedactionCount,
    int TruncatedChars,
    bool StructuredFilterApplied,
    IReadOnlyList<string> AppliedRules);
