# Task: Full assistant tracing, visible user memory, and UI overhaul

- **ID:** TRACE-MEMORY-UI
- **Status:** APPROVED_FOR_HUMAN_REVIEW
- **Owner:** Repository maintainer

## Request

Log every conversation, every step of the assistant pipeline, and the final context sent to the LLM. Add a visible per-user memory. Overhaul the UI to be modern.

## Context

- `AskService` orchestrates guardrail, retrieval, prompt building, generation, and message persistence.
- `AgentOrchestrator` runs tool-calling rounds and now returns the full transcript and tool executions.
- Conversation memory is distilled per conversation; `UserMemoryService` aggregates it into a user-scoped snapshot.
- The Web host is Blazor Interactive Server with Bootstrap; the theme is now driven by `wwwroot/app.css`.

## Constraints

- Preserve catalog grounding, memory boundaries, tool authorization, and guardrail behavior.
- Memory and retrieved content remain untrusted data and are never evidence for product facts.
- Keep embedded rule resource logical names unchanged.
- Do not store secrets in traces, memory, or tracked configuration.

## Acceptance criteria

- [x] Each assistant request records a step-by-step trace, including the final system/user prompt sent to the model.
- [x] Traces persist in `AssistantTraces` and, when enabled, as JSONL under `logs/traces/`.
- [x] Traces are viewable per user under `/logs` and `/logs/{id}`.
- [x] A source-backed user memory is stored in `UserMemories`, refreshed from distilled conversation memory, and viewable under `/memory`.
- [x] User memory is supplied to the model as untrusted continuity data.
- [x] The UI shell, navigation, chat, search, conversations, cart, bookmarks, and login are restyled.
- [x] Solution builds and tests pass.

## Validation

- `dotnet build RP.RAG.slnx --nologo` succeeded with 0 warnings and 0 errors.
- `dotnet test RP.RAG.slnx --no-build --nologo` passed 2 tests.
- `dotnet ef migrations add AddTracingAndUserMemory` generated the migration for `AssistantTraces` and `UserMemories`.
- Web host started and `GET /login` returned `200` (PostgreSQL and Ollama were not running locally).
