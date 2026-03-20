using Agent.Core.Data;
using Agent.Core.Models;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Agent.Core.Services;

public sealed partial class LogSanitizationService : ILogSanitizationService
{
    private static readonly string[] AllowedLogFields =
    [
        "time", "timestamp", "createdtime", "level", "severity", "category",
        "eventid", "operationname", "resourceid", "resourcegroup", "subscriptionid",
        "status", "message", "description", "type", "name", "location", "id", "source"
    ];

    private static readonly Regex[] HighSignalRedactionPatterns =
    [
        JwtRegex(),
        OpenAiKeyRegex(),
        BearerTokenRegex(),
        AuthorizationHeaderRegex(),
        CredentialPairRegex(),
        ConnectionStringSecretRegex(),
        SasTokenRegex()
    ];

    private static readonly Regex EmailRegexValue = EmailRegex();
    private static readonly Regex Ipv4RegexValue = Ipv4Regex();

    public SanitizationResult SanitizeForLlm(string input, LogSanitizationMode mode)
    {
        var raw = input ?? string.Empty;
        var maxChars = mode == LogSanitizationMode.UserPrompt ? Constants.SocMaxPromptChars : Constants.SocMaxCommandOutputChars;

        var appliedRules = new List<string>();
        var structuredFilterApplied = false;
        var redactionCount = 0;

        var normalized = NormalizeLineBoundaries(raw);
        if (TryFilterStructuredContent(normalized, out var filteredStructured))
        {
            normalized = filteredStructured;
            structuredFilterApplied = true;
            appliedRules.Add(Constants.SocRuleStructuredFieldFilter);
        }

        normalized = TruncateByLines(normalized, Constants.SocMaxLines, out var droppedLines);
        if (droppedLines > 0)
        {
            appliedRules.Add(Constants.SocRuleLineClamp);
        }

        normalized = TruncateByChars(normalized, maxChars, out var truncatedChars);
        if (truncatedChars > 0)
        {
            appliedRules.Add(Constants.SocRuleCharClamp);
        }

        foreach (var pattern in HighSignalRedactionPatterns)
        {
            normalized = pattern.Replace(normalized, _ =>
            {
                redactionCount++;
                return Constants.SocRedactedToken;
            });
        }

        var emailMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        normalized = EmailRegexValue.Replace(normalized, match =>
        {
            if (!emailMap.TryGetValue(match.Value, out var token))
            {
                token = $"[EMAIL_{emailMap.Count + 1}]";
                emailMap[match.Value] = token;
            }

            redactionCount++;
            return token;
        });

        var ipMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        normalized = Ipv4RegexValue.Replace(normalized, match =>
        {
            if (!ipMap.TryGetValue(match.Value, out var token))
            {
                token = $"[IP_{ipMap.Count + 1}]";
                ipMap[match.Value] = token;
            }

            redactionCount++;
            return token;
        });

        if (emailMap.Count > 0)
        {
            appliedRules.Add(Constants.SocRuleEmailTokenization);
        }

        if (ipMap.Count > 0)
        {
            appliedRules.Add(Constants.SocRuleIpTokenization);
        }

        if (redactionCount > 0)
        {
            appliedRules.Add(Constants.SocRuleSensitiveRedaction);
        }

        return new SanitizationResult(
            normalized,
            redactionCount,
            truncatedChars,
            structuredFilterApplied,
            appliedRules.Distinct(StringComparer.Ordinal).ToArray());
    }

    private static string NormalizeLineBoundaries(string input)
    {
        return input.Replace("\r\n", "\n").Replace('\r', '\n');
    }

    private static string TruncateByChars(string input, int maxChars, out int truncatedChars)
    {
        if (input.Length <= maxChars)
        {
            truncatedChars = 0;
            return input;
        }

        truncatedChars = input.Length - maxChars;
        return input[..maxChars];
    }

    private static string TruncateByLines(string input, int maxLines, out int droppedLines)
    {
        var lines = input.Split('\n');
        if (lines.Length <= maxLines)
        {
            droppedLines = 0;
            return input;
        }

        droppedLines = lines.Length - maxLines;
        return string.Join('\n', lines.Take(maxLines));
    }

    private static bool TryFilterStructuredContent(string input, out string filtered)
    {
        filtered = input;
        var trimmed = input.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return false;
        }

        if (!(trimmed.StartsWith('{') || trimmed.StartsWith('[')))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(trimmed);
            var normalized = FilterElement(doc.RootElement, 0);
            filtered = JsonSerializer.Serialize(normalized);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static object? FilterElement(JsonElement element, int depth)
    {
        if (depth > Constants.SocMaxJsonDepth)
        {
            return Constants.SocRedactedToken;
        }

        return element.ValueKind switch
        {
            JsonValueKind.Object => FilterObject(element, depth + 1),
            JsonValueKind.Array => FilterArray(element, depth + 1),
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
    }

    private static Dictionary<string, object?> FilterObject(JsonElement element, int depth)
    {
        var obj = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in element.EnumerateObject())
        {
            if (!AllowedLogFields.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            obj[property.Name] = FilterElement(property.Value, depth);
        }

        return obj;
    }

    private static List<object?> FilterArray(JsonElement element, int depth)
    {
        var list = new List<object?>();
        var count = 0;
        foreach (var item in element.EnumerateArray())
        {
            if (count >= Constants.SocMaxJsonArrayItems)
            {
                break;
            }

            list.Add(FilterElement(item, depth));
            count++;
        }

        return list;
    }

    [GeneratedRegex(@"(?i)\beyJ[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,}\b")]
    private static partial Regex JwtRegex();

    [GeneratedRegex(@"\bsk-[A-Za-z0-9]{20,}\b")]
    private static partial Regex OpenAiKeyRegex();

    [GeneratedRegex(@"(?i)\bBearer\s+[A-Za-z0-9\-._~+/]+=*\b")]
    private static partial Regex BearerTokenRegex();

    [GeneratedRegex(@"(?im)^Authorization\s*:\s*.+$")]
    private static partial Regex AuthorizationHeaderRegex();

    [GeneratedRegex(@"(?i)\b(api[_-]?key|client[_-]?secret|password|token)\s*[:=]\s*[""']?[^""'\s,;]+")]
    private static partial Regex CredentialPairRegex();

    [GeneratedRegex(@"(?i)\b(AccountKey|SharedAccessKey|SharedSecret)\s*=\s*[^;\s]+")]
    private static partial Regex ConnectionStringSecretRegex();

    [GeneratedRegex(@"(?i)\b(sig=)[^&\s]+")]
    private static partial Regex SasTokenRegex();

    [GeneratedRegex(@"\b[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}\b")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"\b(?:\d{1,3}\.){3}\d{1,3}\b")]
    private static partial Regex Ipv4Regex();
}
