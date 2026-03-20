using Agent.Core.Models;

namespace Agent.Core.Shared.Interfaces;

public interface IAzureCliClient
{
    Task<AzureCliCommandResult> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken = default);
}
