using Agent.Core.Models;
using Agent.Core.Shared.Interfaces;
using System.Diagnostics;
using System.Text;

namespace Agent.Infrastructure.Libs;

public sealed class AzureCliClient : IAzureCliClient
{
    public async Task<AzureCliCommandResult> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken = default)
    {
        var azExecutable = ResolveAzureCliExecutable();
        var psi = new ProcessStartInfo
        {
            FileName = azExecutable.FileName,
            Arguments = azExecutable.BuildArguments(arguments),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = psi };

        try
        {
            if (!process.Start())
            {
                return new AzureCliCommandResult { ExitCode = 1, StandardError = "Failed to start Azure CLI process." };
            }
        }
        catch (Exception ex)
        {
            return new AzureCliCommandResult
            {
                ExitCode = 1,
                StandardError = $"Unable to start Azure CLI. Ensure 'az' is installed and on PATH. Details: {ex.Message}"
            };
        }

        var stdOutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stdErrTask = process.StandardError.ReadToEndAsync(cancellationToken);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw;
        }

        return new AzureCliCommandResult
        {
            ExitCode = process.ExitCode,
            StandardOutput = await stdOutTask,
            StandardError = await stdErrTask
        };
    }

    private static AzureCliExecutable ResolveAzureCliExecutable()
    {
        var discovered = TryResolveFromWhere();
        if (!string.IsNullOrWhiteSpace(discovered))
        {
            return BuildExecutable(discovered);
        }

        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("AZURE_CLI_PATH"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft SDKs", "Azure", "CLI2", "wbin", "az.cmd"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft SDKs", "Azure", "CLI2", "wbin", "az.cmd"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Microsoft SDKs", "Azure", "CLI2", "wbin", "az.cmd")
        };

        foreach (var path in candidates)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                return BuildExecutable(path);
            }
        }

        return BuildExecutable("az");
    }

    private static string? TryResolveFromWhere()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "where.exe",
                Arguments = "az",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = psi };
            if (!process.Start())
            {
                return null;
            }

            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            var entries = output
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim())
                .Where(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path))
                .ToList();

            if (entries.Count == 0)
            {
                return null;
            }

            var preferred = entries.FirstOrDefault(path =>
                path.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".bat", StringComparison.OrdinalIgnoreCase));

            return preferred ?? entries[0];
        }
        catch
        {
            return null;
        }
    }

    private static AzureCliExecutable BuildExecutable(string discoveredPath)
    {
        if (!Path.HasExtension(discoveredPath))
        {
            var cmdCandidate = discoveredPath + ".cmd";
            var exeCandidate = discoveredPath + ".exe";

            if (File.Exists(cmdCandidate))
            {
                discoveredPath = cmdCandidate;
            }
            else if (File.Exists(exeCandidate))
            {
                discoveredPath = exeCandidate;
            }
        }

        if (discoveredPath.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) ||
            discoveredPath.EndsWith(".bat", StringComparison.OrdinalIgnoreCase))
        {
            return new AzureCliExecutable(
                "cmd.exe",
                args => $"/d /s /c \"\"{discoveredPath}\" {JoinArguments(args)}\"");
        }

        return new AzureCliExecutable(discoveredPath, JoinArguments);
    }

    private static string JoinArguments(IReadOnlyList<string> args)
    {
        if (args.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        for (var i = 0; i < args.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(' ');
            }

            sb.Append(QuoteArgument(args[i]));
        }

        return sb.ToString();
    }

    private static string QuoteArgument(string arg)
    {
        if (string.IsNullOrEmpty(arg))
        {
            return "\"\"";
        }

        if (!arg.Any(ch => char.IsWhiteSpace(ch) || ch is '"' or '\\'))
        {
            return arg;
        }

        return "\"" + arg.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }

    private sealed record AzureCliExecutable(string FileName, Func<IReadOnlyList<string>, string> BuildArguments);
}
