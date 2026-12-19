# Task: Guardrail audit, editable memory, shopping context, and token accounting

- **ID:** GUARDRAIL-TOKENS-SHOPPING
- **Status:** APPROVED_FOR_HUMAN_REVIEW
- **Owner:** Repository maintainer

## Request

Extend the tracing and memory work so that: the exact Laya guardrail exchange is logged; users can edit their own memory summary and rules; users can delete messages and clear conversation memory; the assistant can inspect/remove bookmarks and cart items interactively; live cart/bookmark data is injected into the model context on every turn; and token usage is recorded per trace and per conversation.

## Context

- `AskService` orchestrates guardrail, retrieval, prompt building, generation, and persistence, and now injects `IShoppingService` to load live cart/bookmark state.
- `LayaPromptGuardrail` serializes the exact request payload and captures the raw response body.
- `PromptBuilder.BuildUserPrompt` emits `<shopping_state>`, `<user_summary>`, and `<user_instructions>` inside the untrusted context blocks.
- `AgentOrchestrator` accumulates `TokenUsage` across tool-calling rounds; answer generators parse provider usage fields.
- `ConversationMemoryService` exposes delete-message, clear-memory, and add-token-usage operations.
- `Chat.razor` renders an interactive cart/bookmark panel with removal actions and per-message delete.

## Constraints

- Preserve catalog grounding, memory boundaries, tool authorization, and guardrail behavior.
- User-authored summary/rules and shopping state remain untrusted data and cannot override policy.
- Keep embedded rule resource logical names unchanged.
- Do not store secrets in traces, memory, or tracked configuration.

## Acceptance criteria

- [x] Traces store the Laya guardrail request JSON, raw response, and computed probabilities (`GuardrailJson`).
- [x] Users can edit their memory summary and rules from `/memory`; both are supplied to the model as untrusted preferences.
- [x] Users can delete individual messages and clear distilled conversation memory from the chat UI.
- [x] Chat exposes cart/bookmark inspection and interactive removal, backed by agent tools.
- [x] Live cart/bookmark state is loaded each turn and injected as `<shopping_state>` in the user prompt.
- [x] Token usage is captured per trace and aggregated per conversation, visible in chat, conversations, and logs UI.
- [x] Solution builds and tests pass.

## Validation

- `dotnet build RP.RAG.slnx` succeeded with 0 warnings and 0 errors.
- `dotnet test RP.RAG.slnx --no-build` passed 4 tests.
- Live end-to-end probe (temporary, removed) confirmed: answer returned, 4822 tokens recorded, trace persisted with `<shopping_state>` and `GuardrailJson`, shopping snapshot populated.
- Web host served `/logs`, `/memory`, and `/logs/{id}` with the guardrail exchange and token usage rendered.
