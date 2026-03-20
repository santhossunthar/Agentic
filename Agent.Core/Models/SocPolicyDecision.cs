namespace Agent.Core.Models;

public sealed record SocPolicyDecision(bool IsAllowed, string? Reason = null);
