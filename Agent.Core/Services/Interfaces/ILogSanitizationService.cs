using Agent.Core.Models;

namespace Agent.Core.Services;

public interface ILogSanitizationService
{
    SanitizationResult SanitizeForLlm(string input, LogSanitizationMode mode);
}
