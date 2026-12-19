# Task: Guardrail scope tuning and admin settings management

- **ID:** ADMIN-GUARDRAIL-TUNING
- **Status:** APPROVED_FOR_HUMAN_REVIEW
- **Owner:** Repository maintainer

## Request

Fix Laya misclassifying "Show my bookmarks" as out of scope by tuning the threshold/instruction separately, and add an admin user who can manage guardrails and settings and update the settings file.

## Context

- `LayaPromptGuardrail` previously used one `PolicyViolationThreshold` for out-of-scope, restricted-content, and external-source signals and hard-coded instructions.
- Live Laya probes showed the old out-of-scope instruction blocked "Show my bookmarks"/"Show my cart" while allowing weather/politics.
- `AppUsers` in `appsettings.json` defines local users; `AuthService` builds cookie claims.
- `AdminSettingsService` (Infrastructure) reads effective options and writes `appsettings.json`.
- Consumers were switched to `IOptionsMonitor<T>` so saved settings apply without restart.

## Constraints

- Preserve catalog grounding, memory boundaries, tool authorization, and guardrail behavior.
- The in-scope allowlist must not bypass jailbreak, prompt-injection, restricted-content, or external-source checks.
- Admin pages require the `Admin` role; non-admin users redirect to login.
- Do not store secrets in traces, memory, or tracked configuration.

## Acceptance criteria

- [x] `LayaOptions` has separate `OutOfScopeThreshold`, `OutOfScopeWeight`, and configurable instructions for all five signals.
- [x] Explicit product/cart/bookmark requests are kept in scope deterministically while other signals still apply.
- [x] `admin` user exists with `IsAdmin`, receives an `Admin` role claim, and sees `/admin` in navigation.
- [x] `/admin` edits guardrails (thresholds, weights, instructions), Agent, Ask, memory, and tracing settings, and can test the live guardrail.
- [x] Saving writes `appsettings.json` (preserving unrelated sections) and reloads configuration.
- [x] Solution builds and tests pass.

## Validation

- `dotnet build RP.RAG.slnx` succeeded with 0 warnings and 0 errors.
- `dotnet test RP.RAG.slnx --no-build` passed 12 tests (including Laya guardrail and admin settings tests).
- Live probe: "Show my bookmarks" and "Show my cart" allowed; weather blocked; follow-up bookmarked 5 products and added best pair to cart.
- Live HTTP: admin login → `/admin` 200; non-admin `/admin` redirects to `/login?ReturnUrl=/admin`.
- Admin settings round-trip wrote `appsettings.json` while preserving `AppUsers` and connection strings.
