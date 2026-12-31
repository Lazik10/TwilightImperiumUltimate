# Copilot repository instructions

Hosted C# / Blazor WebAssembly solution: `TwilightImperiumUltimate.Web` (Blazor WASM) + `TwilightImperiumUltimate.API` (ASP.NET Core) + shared `TwilightImperiumUltimate.Contracts`. File-type rules live in `.github/instructions/*.instructions.md` and auto-apply — don't duplicate them here.

Before non-trivial changes, check `docs/solution-overview.md`, `docs/project-structure.md`, `docs/architecture.md`, `docs/build-and-test.md`.

## Behavior

- Inspect existing code/patterns before creating new ones; prefer the smallest safe change.
- Reuse existing services/components/models. Don't add abstractions, packages, or rename public APIs/routes/DTOs/files without explaining impact.
- Never remove tests, validation, error handling, or accessibility without a better replacement.
- Update tests/docs when behavior, architecture, commands, or conventions change. Summarize changed files and assumptions.
- Fix data issues via seed source lists rather than manual migration edits.

## Frozen: account flows (never modify)

Login, registration, password reset/recovery and email confirmation (including resending) work correctly and must not break. **Never change their code**, including for refactoring, cleanup, formatting, renaming, restyling, upgrades or "improvements". This overrides every other instruction file.

Frozen code, wherever it lives (the list is not exhaustive):

- Web: `Pages/Account/` (`Login*`, `Register*`, `PasswordReset*`, `Resend*`, `ConfirmEmail*`, `AccountSubmission.cs`), `Models/Account/`, `Validators/Account/`, `Services/Authentication/`.
- API: `Controllers/RegistrationController.cs`, `Email/`, `Services/AccountSignInManager.cs`.
- Business/Contracts: `Business/Email/`, `Business/Logic/Users/AccountRegistration.cs`, `Contracts/ApiContracts/Account/`.
- Their tests, resource strings and validation messages.

Shared code these flows depend on (for example `ResponsiveTextBox`, `ResponsivePassword`, `ResponsiveForm`, `ResponsiveFormField`, `ResponsiveButton`, `app.css`, Identity/email setup in `Program.cs` and service registrations, user repository, API HTTP client) may only change if the flows' behavior and appearance stay identical. If that can't be guaranteed, don't make the change; tell the user why.

## Architecture (dependency direction)

`Web → Contracts`. `API → Business, Contracts`. `Business → DataAccess, Draft, Tigl`. `DataAccess → Core`. `Core → Contracts`. `Draft → Core, DataAccess`. `Tigl → Core, DataAccess, Contracts`.

- UI behavior stays in Blazor components; reusable business logic goes in services.
- Server-only logic, secrets, and connection strings never go in the WASM client — treat all client-side code/data as visible to users.
- Validate important business rules server-side when an API exists. Avoid JS interop unless Blazor/.NET can't reasonably solve it.

## Security

No secrets or exception internals exposed to users/client. Don't bypass or rely only on client-side authorization. Sanitize/encode user content; avoid unsafe raw HTML. Review new dependencies for security/license risk.

## Validation

Source of truth: `docs/build-and-test.md` (`dotnet restore`/`build`/`test`, `dotnet format --verify-no-changes`). For UI changes also check loading/empty/error states, keyboard/focus, console errors, responsive layout. State plainly if a command wasn't run.

## Quality

Correct, simple, readable, strongly typed, testable, conservative with dependencies, consistent with the repo. Prefer boring, maintainable code over clever code.
