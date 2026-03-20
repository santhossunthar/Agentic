# Rules

## 1. Architecture Baseline
1. This repository is a Windows desktop MVP built with `.NET` and `WPF`.
2. Keep `Agent.Desktop` as UI shell only.
3. Keep `Agent.Core` as business/domain layer only.
4. Keep `Agent.Infrastructure` as external adapter layer only.
5. Do not introduce cross-layer shortcuts that bypass `Core` abstractions.

## 2. Dependency Direction
1. `Agent.Desktop` may reference `Agent.Core` and `Agent.Infrastructure`.
2. `Agent.Infrastructure` may reference `Agent.Core`.
3. `Agent.Core` must not reference `Agent.Infrastructure` or `Agent.Desktop`.
4. All external integrations must enter `Core` through interfaces.

## 3. Composition Root Rule
1. Wire concrete dependencies in a single composition root (`Agent.Desktop/App.xaml.cs`).
2. Do not instantiate infrastructure dependencies inside services/controllers.
3. Constructor inject all dependencies.
4. Keep object graph setup explicit and readable.

## 4. Layered Responsibility Contract
1. `MainWindow` and other UI code
- Handle events, view state, and rendering only.
- No HTTP payload construction, JSON protocol parsing, or file persistence logic.

2. `Controllers`
- Map UI use-cases to service calls.
- Keep thin orchestration logic only.

3. `Services`
- Own business/application behavior.
- Depend on repository/client interfaces, not concrete adapters.

4. `Repositories`
- Own persistence and serialization behavior only.
- No UI logic or provider orchestration.

5. `Clients` (for external APIs)
- Own provider-specific HTTP contracts and response parsing.
- Return clean domain-oriented outputs to services.

6. `Models`
- Domain data only; transport-agnostic.

## 5. Security Baseline
1. Never commit secrets to source control.
2. Persist API keys encrypted at rest (DPAPI `CurrentUser` scope for desktop).
3. Keep decrypted secrets in memory only as long as needed.
4. Validate endpoint/model settings before making requests.
5. Avoid logging raw API keys, auth headers, or sensitive payloads.

## 6. Settings and Persistence Rules
1. Settings are user-scoped and stored under `%APPDATA%\AgentMvp\settings.json`.
2. Preserve backward compatibility for settings schema changes.
3. Add explicit schema version when evolving payload format.
4. Treat missing/corrupt settings files as recoverable; fallback to defaults.

## 7. API Client and Networking Rules
1. Use `HttpClient` reuse patterns; do not create one per request.
2. Every outbound call must support `CancellationToken`.
3. Use explicit timeouts and surface non-success responses clearly.
4. Parse provider payloads defensively and handle missing fields safely.
5. Keep provider-specific request/response shape isolated in infrastructure clients.

## 8. Error Handling and UX Contract
1. Never swallow exceptions silently.
2. Return actionable error messages to UI-safe boundaries.
3. UI must always restore enabled state after failures.
4. Distinguish validation errors from transport/provider failures.

## 9. SOLID Enforcement
1. `S` - Single Responsibility
- One clear reason to change per class/file.

2. `O` - Open/Closed
- Add new providers/repositories via new interface implementations.
- Avoid modifying stable orchestration paths for each new integration.

3. `L` - Liskov Substitution
- Implementations must honor interface contracts for behavior and error semantics.

4. `I` - Interface Segregation
- Prefer focused interfaces over broad multi-purpose contracts.

5. `D` - Dependency Inversion
- High-level code depends on interfaces; low-level adapters implement them.

## 10. Interface-First Convention
1. Define contracts before concrete implementations.
2. Keep interfaces in each layer's `Interfaces` folder.
3. Use `I` prefix for interface names.
4. Keep one primary contract per file; file name matches type name.
5. Update all usages/imports in the same change when moving/replacing contracts.

## 11. Naming and Namespace Conventions
1. Use explicit, intention-revealing names.
2. Keep class names aligned with responsibilities (`AssistantService`, `DesktopSettingsRepository`, etc.).
3. Avoid vague suffixes like `Helper`, `Manager`, `Common` unless scope is precise.
4. Keep namespaces aligned to project + layer folder structure.
5. Preserve current project convention where interface files can use parent layer namespace.

## 12. Code Style and Commenting
1. Keep methods small and readable.
2. Prefer immutability where practical.
3. Add comments only for non-obvious tradeoffs, safety constraints, or complex parsing.
4. Remove dead code and unused placeholders when no longer needed.

## 13. Testing and Verification
1. Any business or parsing change should include automated test coverage when test projects exist.
2. At minimum, manually validate critical flows:
- settings load/save
- encrypted API key round-trip
- chat request success/failure behavior
3. Do not merge behavior changes without build verification.

## 14. Change Management
1. Keep commits focused by concern (UI, core logic, infrastructure, docs).
2. Document behavioral changes in `README.md` when user-visible behavior changes.
3. For breaking settings or contract changes, include migration notes.
4. Prefer additive changes over invasive rewrites unless required.

## 15. Appearance and Theming
1. All UI components must support `Light`, `Dark`, and `System` appearance modes.
2. Persist appearance mode in user settings and apply it on startup.
3. `System` mode must follow Windows OS theme preference.
4. New components must use shared theme resource tokens (brushes/styles) instead of hardcoded color values.
5. Hover/selected/disabled states must remain accessible in all themes.
