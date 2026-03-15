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

Settings are stored per user at:

`%APPDATA%\AgentMvp\settings.json`

## Security Notes

- API key is encrypted at rest using Windows DPAPI (CurrentUser scope).
- `settings.json` is ignored in git via `.gitignore`.
- Do not store secrets in source files.

## Development Notes

- Follow repository rules in `Rules.md`.
- Prefer interface-first design and dependency injection.
- Keep responsibilities separated across layers.
