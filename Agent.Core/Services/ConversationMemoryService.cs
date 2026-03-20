using Agent.Core.Data;
using Agent.Core.Models;
using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;

namespace Agent.Core.Services;

public sealed class ConversationMemoryService : IConversationMemoryService
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "is", "are", "and", "or", "a", "an", "to", "for", "of", "in", "on", "with", "can", "you",
        "please", "get", "show", "me", "what", "how", "why", "when", "where", "this", "that", "these", "those"
    };

    private readonly ConcurrentDictionary<string, SessionMemory> _sessionMemories = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, IntentProfile> _intentProfiles = new(StringComparer.Ordinal);
    private readonly object _profilesLock = new();

    public string BuildPromptWithMemory(AssistantRequestContext context, string userMessage)
    {
        var sessionMemory = _sessionMemories.GetOrAdd(context.SessionId, _ => new SessionMemory());
        var shortTermTurns = sessionMemory.GetRecentTurns(Constants.MemoryShortTermTurnPairs * 2);
        var profileHints = FindProfileHints(userMessage, Constants.MemoryProfileHintsLimit);

        if (shortTermTurns.Count == 0 && profileHints.Count == 0)
        {
            return userMessage;
        }

        var sb = new StringBuilder();
        sb.AppendLine("Use the memory context below only if relevant to the current request.");

        if (shortTermTurns.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Current chat context:");
            foreach (var turn in shortTermTurns)
            {
                sb.AppendLine($"{turn.Role}: {Clamp(turn.Content, Constants.MemoryPromptLineChars)}");
            }
        }

        if (profileHints.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Cross-chat user patterns:");
            foreach (var hint in profileHints)
            {
                sb.AppendLine($"- Frequent intent '{hint.IntentKey}' seen {hint.Count} times. Example: {Clamp(hint.ExampleQuestion, 120)}");
            }
        }

        sb.AppendLine();
        sb.AppendLine("Current user request:");
        sb.AppendLine(userMessage);
        return sb.ToString().TrimEnd();
    }

    public void RecordTurn(AssistantRequestContext context, string userMessage, string assistantMessage)
    {
        var sessionMemory = _sessionMemories.GetOrAdd(context.SessionId, _ => new SessionMemory());
        sessionMemory.AddTurn(new MemoryTurn("user", userMessage, DateTimeOffset.UtcNow), Constants.MemoryMaxSessionTurns);
        sessionMemory.AddTurn(new MemoryTurn("assistant", assistantMessage, DateTimeOffset.UtcNow), Constants.MemoryMaxSessionTurns);

        var intentKey = BuildIntentKey(userMessage);
        if (string.IsNullOrWhiteSpace(intentKey))
        {
            return;
        }

        lock (_profilesLock)
        {
            var profile = _intentProfiles.GetOrAdd(intentKey, key => new IntentProfile
            {
                IntentKey = key,
                Count = 0,
                ExampleQuestion = userMessage,
                ExampleAnswer = assistantMessage,
                LastSeen = DateTimeOffset.UtcNow
            });

            profile.Count++;
            profile.LastSeen = DateTimeOffset.UtcNow;
            profile.ExampleQuestion = userMessage;
            profile.ExampleAnswer = Clamp(assistantMessage, 240);

            if (_intentProfiles.Count > Constants.MemoryMaxIntentProfiles)
            {
                TrimOldProfiles();
            }
        }
    }

    private List<IntentProfile> FindProfileHints(string userMessage, int limit)
    {
        var currentTokens = Tokenize(userMessage);
        if (currentTokens.Count == 0)
        {
            return [];
        }

        lock (_profilesLock)
        {
            return _intentProfiles.Values
                .Select(profile => new
                {
                    Profile = profile,
                    Score = ComputeTokenOverlapScore(currentTokens, Tokenize(profile.IntentKey))
                })
                .Where(item => item.Score >= Constants.MemorySimilarityThreshold)
                .OrderByDescending(item => item.Score)
                .ThenByDescending(item => item.Profile.Count)
                .Take(limit)
                .Select(item => item.Profile.Clone())
                .ToList();
        }
    }

    private void TrimOldProfiles()
    {
        var toRemove = _intentProfiles.Values
            .OrderBy(profile => profile.LastSeen)
            .Take(Math.Max(1, _intentProfiles.Count - Constants.MemoryMaxIntentProfiles))
            .Select(profile => profile.IntentKey)
            .ToArray();

        foreach (var key in toRemove)
        {
            _intentProfiles.TryRemove(key, out _);
        }
    }

    private static string BuildIntentKey(string userMessage)
    {
        var tokens = Tokenize(userMessage)
            .Where(token => token.Length >= 3)
            .Take(Constants.MemoryIntentKeyTokenLimit)
            .ToArray();

        return tokens.Length == 0 ? string.Empty : string.Join(' ', tokens);
    }

    private static HashSet<string> Tokenize(string text)
    {
        var normalized = Regex.Replace(text.ToLowerInvariant(), @"[^a-z0-9\s]", " ");
        var tokens = normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(token => !StopWords.Contains(token))
            .ToHashSet(StringComparer.Ordinal);

        return tokens;
    }

    private static double ComputeTokenOverlapScore(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var intersection = a.Count(token => b.Contains(token));
        var union = a.Count + b.Count - intersection;
        return union == 0 ? 0 : (double)intersection / union;
    }

    private static string Clamp(string value, int maxChars)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Length <= maxChars ? value : value[..maxChars];
    }

    private sealed class SessionMemory
    {
        private readonly object _lock = new();
        private readonly LinkedList<MemoryTurn> _turns = [];

        public void AddTurn(MemoryTurn turn, int maxTurns)
        {
            lock (_lock)
            {
                _turns.AddLast(turn);
                while (_turns.Count > maxTurns)
                {
                    _turns.RemoveFirst();
                }
            }
        }

        public List<MemoryTurn> GetRecentTurns(int count)
        {
            lock (_lock)
            {
                return _turns.Reverse().Take(count).Reverse().ToList();
            }
        }
    }

    private sealed record MemoryTurn(string Role, string Content, DateTimeOffset Timestamp);

    private sealed class IntentProfile
    {
        public string IntentKey { get; set; } = string.Empty;
        public int Count { get; set; }
        public string ExampleQuestion { get; set; } = string.Empty;
        public string ExampleAnswer { get; set; } = string.Empty;
        public DateTimeOffset LastSeen { get; set; }

        public IntentProfile Clone()
        {
            return new IntentProfile
            {
                IntentKey = IntentKey,
                Count = Count,
                ExampleQuestion = ExampleQuestion,
                ExampleAnswer = ExampleAnswer,
                LastSeen = LastSeen
            };
        }
    }
}
