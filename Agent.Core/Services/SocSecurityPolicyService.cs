using Agent.Core.Models;
using System.Text.RegularExpressions;

namespace Agent.Core.Services;

public sealed partial class SocSecurityPolicyService : ISocSecurityPolicyService
{
    private static readonly (Regex Pattern, string Reason)[] BlockingPatterns =
    [
        (PrivateKeyBlockRegex(), "Private key material detected."),
        (AccountKeyRegex(), "Storage account key or secret-like pattern detected."),
        (PasswordDumpRegex(), "Password-like credential pattern detected.")
    ];

    public SocPolicyDecision Evaluate(string text)
    {
        var payload = text ?? string.Empty;
        foreach (var (pattern, reason) in BlockingPatterns)
        {
            if (pattern.IsMatch(payload))
            {
                return new SocPolicyDecision(false, reason);
            }
        }

        return new SocPolicyDecision(true);
    }

    [GeneratedRegex(@"(?i)-----BEGIN\s+PRIVATE\s+KEY-----")]
    private static partial Regex PrivateKeyBlockRegex();

    [GeneratedRegex(@"(?i)\b(accountkey|sharedaccesssignature|client_secret)\b")]
    private static partial Regex AccountKeyRegex();

    [GeneratedRegex(@"(?i)\b(password|pwd)\s*[:=]\s*[^;\s]+")]
    private static partial Regex PasswordDumpRegex();
}
