# Agents

## Purpose
Define the agent architecture for this Windows desktop assistant MVP with clear boundaries across UI, domain logic, and infrastructure.

## Core Architecture
1. Desktop Shell (`Agent.Desktop`, `WPF`, `.NET`)
- App entrypoint and composition root.
- Owns UI state and user interactions.
- Delegates all assistant business behavior through core controller contracts.

2. Core Domain (`Agent.Core`)
- Contains models, controller contracts/implementations, service contracts/implementations, repository contracts, and shared abstractions.
- Defines business behavior independent of UI and external providers.
- Must not depend on infrastructure concrete types.

3. Infrastructure Adapters (`Agent.Infrastructure`)
- Implements persistence and external API clients.
- Current adapters:
  - `DesktopSettingsRepository` (DPAPI-protected local settings persistence)
  - `OpenAiAgentClient` (Responses API client via `HttpClient`)
- Depends on `Agent.Core` abstractions and satisfies its interfaces.

## Agent Types In This Repo
1. `DesktopAgent`
- Captures user intent in `MainWindow` and maps UI actions to controller calls.

2. `AssistantControllerAgent`
- Coordinates settings and chat actions through `ISettingsService` and `IAssistantService`.

3. `SettingsAgent`
- Loads and saves `AgentSettings` through repository abstraction.
- Ensures persistence concerns stay outside UI and core business services.

4. `InferenceAgent`
- Sends model requests through `IAgentClient`.
- Returns assistant text output to the service/controller/UI chain.

5. `StorageAgent`
- Persists local config under `%APPDATA%\AgentMvp\settings.json`.
- Encrypts API key using Windows DPAPI (`CurrentUser` scope).

## Runtime Flow (Current MVP)
1. User loads `Agent.Desktop`.
2. `App.xaml.cs` composes concrete dependencies and builds `MainWindow`.
3. UI actions call `IAssistantController`.
4. Controller delegates to core services.
5. Services call repository/client abstractions.
6. Infrastructure implementations perform side effects (file IO, HTTP).
7. Response is returned to UI and rendered as chat messages/status updates.

## Repo Layout (Current)
- `Agent.Desktop`
  - `App.xaml.cs` (composition root)
  - `MainWindow.xaml(.cs)` (WPF view + event handlers)
- `Agent.Core`
  - `Controllers` and `Controllers/Interfaces`
  - `Services` and `Services/Interfaces`
  - `Repositories/Interfaces`
  - `Models`
  - `Shared/Interfaces`
- `Agent.Infrastructure`
  - `Repositories` and `Repositories/Interfaces`
  - `libs` and `libs/Interfaces`

## Layered Design Contract
1. `UI` (`Agent.Desktop`)
- Handles interaction, binding, and display state.
- Must not contain HTTP request building, persistence logic, or provider-specific protocol parsing.

2. `Controllers` (`Agent.Core.Controllers`)
- Map UI requests to service calls.
- Keep orchestration thin and deterministic.

3. `Services` (`Agent.Core.Services`)
- Own business rules and application-level behavior.
- Depend on abstractions only (`ISettingsRepository`, `IAgentClient`, etc.).

4. `Repositories/Clients` (interfaces in `Agent.Core`, implementations in `Agent.Infrastructure`)
- Repositories: local persistence behavior.
- Clients: external model/provider communication behavior.

5. `Models` (`Agent.Core.Models`)
- Transport-agnostic domain data contracts (for example `AgentSettings`, `ChatMessage`).
- Avoid embedding UI or transport framework concerns.
