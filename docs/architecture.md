# Architecture

This document describes the current architecture of TwilightImperiumUltimate and aligns to the repository architecture template structure.

For folder-by-folder structure, see `docs/project-structure.md`.
For setup and build commands, see `docs/build-and-test.md`.

---

## 1. Solution summary

TwilightImperiumUltimate is a .NET 8 multi-project solution.

### Purpose

The application provides rules/reference browsing and game support capabilities for Twilight Imperium communities, including async statistics, draft/map/slice generation workflows, and TIGL ranking/leaderboard features.

### Primary users

- Players and community members browsing rules and statistics.
- League/organized-play participants using TIGL ranking and leaderboard views.
- Administrators/maintainers managing integrations and operational workflows.

### Main capabilities

- Rules/reference browsing and game support pages.
- Community and AsyncTI4 statistics features.
- Draft/map/slice generation workflows.
- TIGL ranking, leaderboard, and related admin flows.

---

## 2. Technology stack

| Area | Current implementation |
|---|---|
| Runtime | .NET 8 |
| Language | C# |
| Frontend | Blazor WebAssembly |
| UI markup | Razor, HTML |
| Styling | CSS, scoped `.razor.css` |
| Backend/API | ASP.NET Core Web API |
| Shared contracts | `TwilightImperiumUltimate.Contracts` project |
| Authentication | ASP.NET Core Identity API endpoints + bearer tokens |
| Authorization | ASP.NET Core authorization middleware/policies |
| Data storage | SQL Server (EF Core) |
| Background processing | Quartz.NET scheduled jobs + hosted services |
| Logging | Serilog (API request logging + browser console sink in Web) |
| UI libraries | Radzen Blazor components |
| Validation | FluentValidation + Blazilla |
| Mapping/mediator | AutoMapper + MediatR |
| Testing | xUnit + FluentAssertions + Moq + Bogus + coverlet |
| Package management | NuGet |
| IDEs | Visual Studio Code, Visual Studio |

---

## 3. Architectural style

The solution follows a layered architecture across Web client, API, application modules, and persistence.

Current runtime topology:

```text
Browser (Blazor WASM)
  -> TwilightImperiumUltimate.Web
    -> ITwilightImperiumApiHttpClient
      -> HTTPS API calls (Bearer token and optional x-api-key)
        -> TwilightImperiumUltimate.API controllers / identity endpoints
          -> Business layer
            -> DataAccess / Draft / Tigl services
              -> SQL Server and external integrations (Discord, SMTP, Async data sources)
```

  Async community statistics are published through a persisted aggregate snapshot. The hourly `AsyncGameDataJob` imports source data first and explicitly triggers `AsyncStatisticsSnapshotJob` only after successful batch commits; the snapshot job also has a configurable post-sync cron trigger and a startup trigger that only builds when no snapshot exists. It builds all categories from one scoped source projection/profile load, serializes only already-masked public DTOs, and atomically publishes one JSON row while retaining only the newest two rows. Summary endpoints read the published row through a bounded, single-flight `IMemoryCache`, use versioned `IDistributedCache` keys, return the existing DTO shapes, and expose the snapshot version through `ETag` and `Last-Modified`. A failed or cancelled refresh never unpublishes the previous successful row.

  `AddDistributedMemoryCache` is process-local and is suitable only for development. A horizontally scaled deployment must register a shared Redis or SQL Server `IDistributedCache` provider in the API host and keep the versioned key namespace shared between instances. This repository intentionally does not select a provider package or connection string because that is deployment-specific; the snapshot reader consumes the standard abstraction and remains compatible with either provider.

Design principles:

- Keep components focused on rendering and interaction.
- Move non-trivial behavior into services.
- Keep contracts strongly typed and implementation-agnostic.
- Keep persistence concerns in `TwilightImperiumUltimate.DataAccess`.
- Keep composition centralized in executable project startup and DI extensions.

---

## 4. Project roles

### `TwilightImperiumUltimate.Web`

Blazor WebAssembly frontend.

Responsibilities:

- Pages, routing, reusable UI components, and component-scoped styling.
- Client-side auth state handling and local storage integration.
- Typed API calls through `ITwilightImperiumApiHttpClient`.

Should not contain:

- Server persistence implementation details.
- Database or infrastructure code that belongs to API/server libraries.

### `TwilightImperiumUltimate.Contracts`

Shared transport contracts.

Responsibilities:

- DTOs, enums, options, and API contracts shared between client/server boundaries.

Should not contain:

- Blazor UI concerns.
- Server infrastructure implementation.

### `TwilightImperiumUltimate.API`

ASP.NET Core API backend and server composition root.

Responsibilities:

- Controllers and Identity endpoints.
- AuthN/AuthZ middleware and policies.
- Integration orchestration (Discord, SMTP, jobs/hosted services).

### Domain/application libraries

- `TwilightImperiumUltimate.Business`: application/business orchestration and DI composition for domain services.
- `TwilightImperiumUltimate.DataAccess`: EF Core DbContext, repositories, persistence schemas/configurations.
- `TwilightImperiumUltimate.Core`: core entities, interfaces, constraints, formatting primitives.
- `TwilightImperiumUltimate.Draft`, `TwilightImperiumUltimate.Tigl`: feature/domain modules.

### Tests

- `TwilightImperiumUltimate.Tests`: unit/integration-style automated tests focused currently on TIGL and data-centric behavior.

---

## 5. Main application areas

| Area | Typical location | Responsibility |
|---|---|---|
| Pages and routing | `src/TwilightImperiumUltimate.Web/Pages` | Routable UI pages |
| Reusable components | `src/TwilightImperiumUltimate.Web/Components` | Shared visual/interaction units |
| Client services | `src/TwilightImperiumUltimate.Web/Services` | API access and client state behavior |
| API endpoints | `src/TwilightImperiumUltimate.API/Controllers` | HTTP endpoint surface |
| Server services/workflows | `src/TwilightImperiumUltimate.API/Services` + module libraries | Domain workflows and integrations |
| Persistence | `src/TwilightImperiumUltimate.DataAccess` | EF Core and SQL persistence |
| Contracts | `src/TwilightImperiumUltimate.Contracts` | Shared DTOs/contracts |
| Jobs/background | `src/TwilightImperiumUltimate.API/Jobs` | Scheduled/background processing |

---

## 6. Dependency rules

### Allowed dependencies

Current project references:

```text
Web -> Contracts
API -> Business, Contracts
Business -> DataAccess, Draft, Tigl
DataAccess -> Core
Core -> Contracts
Draft -> Core, DataAccess
Tigl -> Core, DataAccess, Contracts
Tests -> DataAccess, Tigl
```

### Avoided dependencies

Avoided dependencies:

```text
Contracts -> implementation projects
Web -> server internals (non-contract libraries)
UI -> direct persistence/infrastructure concerns
```

### Package rules

- Do not add new packages without documenting why the package is needed.
- Prefer built-in .NET and Blazor features where practical.
- Keep package/version updates consistent with solution-level dependency management.

---

## 7. Blazor component architecture

### Component responsibilities

Current component model:

- Components/pages focus on rendering and user interaction.
- Non-trivial behavior is delegated to client services.
- Shared UI is implemented through reusable components and scoped CSS.
- Code-behind files are preferred for complex pages/components.

Components should not contain server-only persistence or infrastructure behavior.

### Recommended component data flow

Recommended flow:

```text
Page/parent component
  -> passes parameters
Child component
  -> emits callback or triggers action
Client service
  -> calls typed API client
State update and UI re-render
```

### Component conventions

- Use reusable components instead of repeated markup blocks.
- Prefer code-behind for non-trivial page/component logic.
- Prefer scoped CSS (`.razor.css`) for component-specific styling.
- Keep UI state handling explicit (loading, empty, error, success).

---

## 8. State management

### Current approach

Current state approach:

- Local component state for page/component-level interactions.
- Scoped services for shared client state where needed.
- Browser local storage for persisted auth payload/state.

### State management rules

Rules:

- Keep state local unless shared behavior requires a service.
- Persist only what must survive browser refresh.
- Do not store sensitive credentials in insecure client storage.

### Example state flow

```text
User action
  -> Component event handler
    -> Client state/API service
      -> State update
        -> Component re-render
```

---

## 9. API communication

### Recommended pattern

Current communication pattern:

```text
Blazor component/page
  -> ITwilightImperiumApiHttpClient
    -> HTTP(S) API call (Bearer token, optional x-api-key)
      -> API controller/identity endpoint
        -> business/domain services
          -> persistence/external integrations
```

### API rules

Rules:

- Keep route/path constants centralized where practical.
- Keep request/response contracts strongly typed.
- Handle loading, empty, success, and error states explicitly in the UI.

---

## 10. Validation and error handling

### Validation rules

Current approach:

- Client-side validation via FluentValidation + Blazilla.
- Server-side validation at API/service trust boundaries.

### Error handling rules

Rules:

- Do not expose stack traces/internal exception details to end users.
- Keep user-facing messages clear and actionable.
- Log technical details on the server with sufficient request context.

### UI states to consider

- Loading state.
- Empty state.
- Validation error state.
- Permission denied state.
- Network/API error state.
- Success state.

---

## 11. Authentication and authorization

### Authentication

Summary:

- API uses Identity API endpoints with bearer token authentication.
- `POST /register` requires `userName`, `email` and `password`. Deploy Web and API together. Identity creates a unique-email account and adds `User` in one transaction before SMTP. A 200 also covers an already registered email; 202 means the account was saved but confirmation needs a retry. A 409 means the public username is taken. The anonymous precheck and rename routes are retired; role changes require `Admin`.
- `POST /login` still uses the `email` JSON field, accepting either email or username. Email confirmation and lockout remain enforced. The shared account request limit is 15 per minute per remote IP for registration, login, resend, forgot and reset. Behind a proxy, configure trusted forwarded headers so clients do not share the proxy's limit.
- Before rollout, check existing normalized email addresses for duplicates and verify the seeded `User` role. No historical account is automatically renamed or granted privileges. Users whose old username is their email can sign in by email after confirmation.
- Web uses a custom `AuthenticationStateProvider` and local storage-backed auth state.

#### Local account email check

1. Use an isolated development database and start the API and Web in Development. Set API `Frontend:Url` to the actual Web origin (default `https://localhost:7299/`, not the API port). Use API **Manage User Secrets** or environment variables for `Smtp:Host`, `Smtp:Port`, `Smtp:Username`, `Smtp:Password`, `Smtp:Sender`, `Smtp:SenderEmail` and `Smtp:EnableSsl`. Use implicit TLS (`true`, typically 465) or required STARTTLS (`false`, typically 587). Never put credentials in Web or commit them.
2. Use a test mailbox you control or an authenticated TLS mail capture server. Register with a distinct username. Verify the centered green success message, inbox reminder and countdown from 10 to 1 before the redirect to Login. Check the username and role, verify login is blocked before confirmation, then open the email on the machine running Web. No public tunnel is needed. Test both login identifiers after confirmation.
   Verify valid and invalid confirmation links show a centered green success or red failure message respectively. Both results count down from 5 to 1 before redirecting to Login. Navigating away should cancel the redirect.
   Check autofill across Login, Registration, resend and password recovery (white text on black). Log In stays disabled without changing its label while pending. Verify failed login feedback still appears above the form.
3. Request a password reset, open the link on the same machine, enter the account email and a new password, and verify the new password works and the old password and reused reset link do not.
4. With SMTP unconfigured, register a different test account. Expect a saved-account warning. Retry via resend: expect a red error and no redirect. Restore SMTP and retry. Check sanitized API mail logs and the mailbox/spam folder; SMTP acceptance is not proof of delivery.
5. `POST /resendConfirmationEmail` checks Identity before sending. A 200 returns `success: true` with `alreadyConfirmed: true` (no email) or `false` (SMTP accepted). Both show a green message and redirect to Login after five seconds. Invalid or unmatched addresses (400), throttling (429) and mail failures (503) keep the form available. Deploy API and Web together. The public resend response reveals account existence and confirmation status even with rate limiting.
6. `POST /forgotPassword` returns 200 after SMTP acceptance (green message, Login redirect after five seconds), 404 for no account, 409 for an unconfirmed account, 429 when throttled and 503 on mail failure; errors keep the form available. This also reveals account existence and confirmation status. Deploy API and Web together.

### Authorization

- Authorization is enforced server-side with middleware/policies/endpoints.

Rules:

- Protect API endpoints on the server.
- Keep client-side checks as UX guidance, not as sole enforcement.
- Keep authorization concerns centralized in middleware/policies/endpoints.

Authenticated website users can link their Discord account from Account Info. The API requires
the current bearer-authenticated user to start the flow, stores a random one-time state value with
a ten-minute expiry, and resolves the Discord callback to the initiating website user. It looks up
existing Async and TIGL profiles by the verified Discord ID and stores the nullable profile IDs on
that website user. Every completed authorization also saves Discord's account `username` (not
the guild nickname or global display name) in the existing `DiscordId` form field. All three
values are refreshed together, including null IDs for profiles that no longer match. The link
button stays disabled during authorization navigation and the return page waits for user loading.
This account-linking flow does not create a TIGL player profile. The API uses
`IDistributedCache` for OAuth state; deployments with multiple API instances must configure a
shared cache so the callback can consume the state created by the initiating instance.

---

## 12. Styling architecture

### Styling approach

Current styling approach:

- Component-level styling through `.razor.css` scoped styles.
- Shared/global styles and static assets under Web `wwwroot`.
- UI composition built with reusable components and Radzen controls.

### CSS rules

Rules:

- Prefer scoped styles for component-specific behavior.
- Keep class naming semantic and avoid broad global selectors.
- Preserve responsive behavior in reusable layout components.

---

## 13. Accessibility

Accessibility expectations:

- Prefer semantic HTML in Blazor components.
- Ensure keyboard navigation for interactive controls.
- Provide labels for inputs and meaningful alt text for images.
- Preserve visible focus states and avoid color-only status indicators.

Note: an accessibility-specific test baseline is recommended for high-value user flows.

---

## 14. Testing architecture

### Test strategy

Current state:

- Existing automated tests are concentrated in `TwilightImperiumUltimate.Tests` with stronger focus on TIGL/data logic.

Recommended expansion path:

- Unit tests for additional business logic modules.
- API integration tests for endpoint and persistence contracts.
- Blazor component tests (bUnit) for high-value UI behavior.

### Recommended test ownership

| Code type | Recommended test type |
|---|---|
| Domain/business logic | Unit tests |
| API endpoint/persistence contracts | Integration tests |
| High-value Blazor UI behavior | Component tests (bUnit) |
| Critical end-user flows | End-to-end tests |

### Testing rules

- Follow existing repository test style and naming conventions.
- Add or update tests when behavior changes.
- Add regression tests for production bug fixes.
- Keep tests deterministic.

---

## 15. Logging, telemetry, and diagnostics

Current model:

- Serilog on API for request/application logging.
- Serilog browser console sink on Web.

Rules:

- Do not log secrets/tokens/sensitive personal data.
- Keep logs structured and sufficiently contextual for diagnosis.

---

## 16. Configuration

### Configuration sources

Current configuration sources include:

- API `appsettings.json` and environment-specific variants.
- Web `wwwroot/appsettings*.json` loaded during client startup.
- DI options binding in composition roots.

### Configuration rules

Rules:

- Keep secrets out of source control.
- Use environment variables, user secrets, or secret stores for sensitive values.

---

## 17. Security rules

- Treat browser-hosted client state as user-visible and user-modifiable.
- Enforce authorization and trust-boundary validation on server endpoints.
- Keep sensitive configuration out of committed client appsettings.
- Review dependency and integration changes for security impact.

---

## 18. Performance rules

Blazor/Web:

- Minimize unnecessary re-renders.
- Avoid expensive calculations directly in markup.
- Keep initial data loads focused to avoid large startup payloads.

API/Server:

- Avoid over-fetching and chatty endpoint patterns.
- Keep scheduled/background jobs idempotent and resilient.
- Keep schedules configurable and comments synchronized with actual intervals.

---

## 19. Build, deployment, and environments

### Environments

| Environment | Purpose |
|---|---|
| Local | Developer machine |
| Development | Shared development/staging environment |
| Test/QA | Validation environment |
| Production | Live environment |

### Deployment flow

```text
Developer branch
  -> Pull request
    -> CI build and tests
      -> Merge to main
        -> Deployment pipeline
          -> Target environment
```

### Build validation

Build validation:

```bash
dotnet restore
dotnet build
dotnet test
```

Repository currently documents local setup/build commands in `docs/build-and-test.md`.
Environment-specific deployment details should be kept here as they are formalized.

---

## 20. Architecture decision records

Recommended location:

```text
docs/decisions/
```

Current status:

- No formal ADR index is currently maintained in this file.
- Add ADR links when major architecture decisions are accepted.

### Decision log

| Date | Decision | Reason | Link |
|---|---|---|---|
| TBD | Start ADR log for major architecture choices | Improve traceability of architectural changes | `docs/decisions/` |

---

## 21. Known constraints

- Must preserve current layer boundaries and contract independence.
- Must support .NET 8 Blazor WASM client + ASP.NET Core API split architecture.
- Must preserve SQL Server + EF Core persistence model.
- Must support current integrations (Discord, SMTP, Async-related jobs/services).

---

## 22. Known technical debt

| Area | Issue | Impact | Desired fix |
|---|---|---|---|
| Configuration security | Sensitive values are present in tracked Web appsettings files | Risk of secret leakage and environment drift | Move secrets to secure configuration sources |
| Test coverage breadth | Coverage appears concentrated on TIGL/data-centric logic | Higher regression risk in broader API/Web behavior | Expand API/UI-focused test coverage |
| Operational clarity | Job schedule comments can drift from configured intervals | Operational confusion and incorrect run expectations | Keep schedule comments synchronized with configuration |

---

## 23. Guidance for AI agents and Copilot

When making architecture-relevant changes:

1. Read `docs/solution-overview.md`, this architecture file, and `docs/project-structure.md` first.
2. Preserve dependency direction and contract isolation rules.
3. Check composition roots (`Program.cs`, DI extension classes) when behavior changes.
4. Update tests and documentation when architecture, flows, or boundaries change.
5. Do not introduce new dependencies without rationale.
6. Keep secrets out of client-side committed configuration.

---

## 24. Maintenance rules

This document should be updated when:

- Projects are added/removed/renamed.
- Dependency direction changes.
- Authentication/authorization flow changes.
- API communication/state management patterns change.
- New integrations/jobs/workers are added.

Architecture change confirmation checklist:

- [ ] Dependency direction still enforces layer boundaries.
- [ ] Contracts remain implementation-agnostic.
- [ ] Auth and authorization flow is documented and consistent with runtime wiring.
- [ ] Background jobs and schedules are documented.
- [ ] Sensitive configuration handling follows security policy.
- [ ] Test strategy reflects the real critical paths.

If this document conflicts with code behavior, prefer code behavior and update this file in the same change set.

---

## 25. Related documents

- `README.md`
- `docs/solution-overview.md`
- `docs/project-structure.md`
- `docs/build-and-test.md`
- `docs/coding-standards.md`
- `.github/copilot-instructions.md`
