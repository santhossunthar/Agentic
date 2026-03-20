# Agentic

Windows desktop assistant MVP built with .NET and WPF.

## Project Structure

- `Agent.Core`: contracts, models, controllers, and services (business layer).
- `Agent.Infrastructure`: external implementations (OpenAI client, desktop settings repository).
- `Agent.Desktop`: WPF UI (configuration + chat experience).

## Requirements

- Windows
- .NET SDK 10+

## Build

```powershell
cd F:\Projects\Agent
dotnet build .\AgentMvp.slnx -v minimal
```

## Run

```powershell
dotnet run --project .\Agent.Desktop\Agent.Desktop.csproj -v minimal
```

Or use the helper script:

```powershell
.\build-run.ps1
```

## Configuration

Configuration is managed from the Desktop UI only.

- Open the app.
- Enter:
  - OpenAI API key
  - Model
  - Endpoint
  - System prompt
- Click **Save Settings**.

## Azure CLI SOC Commands (MVP)

Use these commands in chat input to run read-only Azure CLI workflows:

- `/soc help`
- `/soc posture` (current account + subscriptions)
- `/soc activity` (activity log for last 24h)
- `/soc resources` (top resources snapshot)
- `/soc defender-alerts` (Defender alerts table)

Requirements:

- Azure CLI installed (`az` on PATH)
- Authenticated session (`az login`)

Settings are stored per user at:

`%APPDATA%\AgentMvp\settings.json`

Chat history is persisted in SQLite at:

`%APPDATA%\AgentMvp\agent.db`

## Security Notes

- API key is encrypted at rest using Windows DPAPI (CurrentUser scope).
- SOC guardrails sanitize prompts and CLI outputs before LLM analysis:
  - field allowlisting for structured logs
  - redaction of secrets/tokens/headers
  - tokenization for emails and IP addresses
  - size/line clamping to prevent oversharing
  - policy block for high-risk sensitive patterns
- SOC security audit records are written at:
  - `%APPDATA%\AgentMvp\audit\soc-security-audit.log`
- `settings.json` is ignored in git via `.gitignore`.
- Do not store secrets in source files.

## Development Notes

- Follow repository rules in `Rules.md`.
- Prefer interface-first design and dependency injection.
- Keep responsibilities separated across layers.
