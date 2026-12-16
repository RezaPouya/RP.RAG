# RP.RAG Overhaul and Optimization - Phase 1

## Status
Approved for Work

## Problem Statement

The repository currently does not build because the Application project embeds runtime prompt rules from the removed root `Rules/` directory. At the same time, the default generation and agent configuration still points at Ollama, the direct DeepSeek endpoint, and OpenAI. The owner wants the application to use GapGPT's online OpenAI-compatible API with the `deepseek-v4.1-flash` model while keeping repository artifacts and Factory documentation internally consistent.

## Solution

Make `Software Factory/Rules/` the single canonical rule source and update all code, solution, and Factory references to it. Configure the Web host to select DeepSeek generation through GapGPT by default, and configure the agent adapter to use the same GapGPT endpoint and model. Keep credentials out of source control and support environment-variable overrides. Update the repository documentation and task evidence so the resulting state is buildable, testable, and reviewable.

## User Stories

- As a repository maintainer, I can build the solution after the Software Factory migration without recreating a root `Rules/` directory.
- As an application operator, I can select DeepSeek through GapGPT and know which endpoint and model are used.
- As an application operator, I can supply the GapGPT API key through configuration or environment variables without committing it.
- As a reviewer, I can validate the change through the Factory checks, .NET build, tests, and a small configuration audit.

## Functional Requirements

1. The Application project must embed the three runtime rule files from `Software Factory/Rules/` without changing their logical resource names.
2. The solution file and Factory tooling must reference the same canonical rules path.
3. The Web configuration must default `Generation:Provider` to `DeepSeek`.
4. The DeepSeek generation provider must default to `https://api.gapgpt.ir/v1` and model `deepseek-v4.1-flash`.
5. The OpenAI-compatible agent provider must default to the same GapGPT endpoint and model.
6. DeepSeek API keys must remain blank placeholders in tracked configuration and be overridable through environment variables or user secrets.
7. The DeepSeek answer generator must apply configured temperature and maximum token limits.
8. Missing DeepSeek credentials must produce a clear runtime error when generation is requested, without putting a key in the repository.
9. Factory documentation, task manifests, and project context must not reference a root-level `Rules/` directory.

## Business Rules

- Product grounding, memory boundaries, tool authorization, and guardrail behavior must remain unchanged.
- Embedding generation remains on Ollama; this phase changes only answer generation and the agent provider.
- A model name is configuration, not a product fact. Changing it must not change catalog retrieval behavior.
- No secret may be written to `appsettings.json`, task files, context files, logs, or evidence.

## Interfaces and Contracts

- `GenerationOptions.Provider`: `Ollama` or `DeepSeek`; invalid values must fail options validation.
- `DeepSeekOptions`: GapGPT-compatible base URL, API key, generation model, temperature, timeout, and max tokens.
- `OpenAiCompatibleOptions`: GapGPT-compatible base URL, API key, model, timeout, temperature, and max tokens.
- `PromptBuilder` resource identifiers remain `system-prompt.md`, `Rules.guardrails.md`, `Rules.response-style.md`, and `Rules.procedures.md`.

## Implementation Decisions

- Keep the existing provider-neutral `IAgentModel` and OpenAI-compatible adapter; GapGPT is configured as an OpenAI-compatible provider.
- Keep the existing keyed `IAnswerGenerator` split and DeepSeek resolver; do not introduce a second orchestration path.
- Use `DeepSeek__ApiKey` and `OpenAiCompatible__ApiKey` as the documented environment-variable overrides.
- Capitalize the canonical directory as `Software Factory/Rules/` to match `AGENTS.md`, the migration document, and cross-platform path expectations.

## Testing Decisions

- Run `python -B "Software Factory/scripts/factory.py" check`.
- Run `python -B "Software Factory/scripts/factory.py" validate OVERHAUL-OPTIMIZATION`.
- Run `dotnet build RP.RAG.slnx`.
- Run `dotnet test RP.RAG.slnx --no-build`.
- Inspect the tracked configuration to verify no secret value was added.
- If a local GapGPT API key is available, run a minimal online smoke test; otherwise record that the live provider call was not executed because no key was present.

## Acceptance Criteria

- [x] The solution builds successfully.
- [x] The existing test project runs successfully, or is truthfully reported as having no discovered tests.
- [x] Factory `check` and task `validate` succeed.
- [x] No tracked file references the removed root `Rules/` directory.
- [x] Web defaults point to GapGPT and `deepseek-v4.1-flash` for both generation and agent use.
- [x] No API key or credential is committed.

## Out of Scope

- Replacing Ollama embeddings or changing the vector dimensions.
- Changing database schemas, migrations, retrieval scoring, guardrail policy, or shopping behavior.
- Making a live online provider call without a user-supplied API key.

## Open Questions and Deferred Decisions

- Whether to unify the DeepSeek and OpenAI-compatible configuration sections into one shared provider object in a later phase.
- Whether to add automated provider-contract tests with a mock HTTP handler in a later phase.

## Risks and Dependencies

- GapGPT availability, account access, and model availability are external dependencies.
- The model identifier may change or may be account-specific; it must remain configurable.
- Changing the default provider makes missing credentials visible at request time, so deployment configuration must supply the key.

## Evidence Required

- Baseline build failure and its cause.
- Post-change build and test results.
- Factory validation output.
- A configuration diff showing GapGPT URL and model with blank credentials.
- A note on whether an online smoke test was possible.
