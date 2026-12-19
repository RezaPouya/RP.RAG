# Task: Follow-up product continuity, prompt copy/re-run, and chat deletion UX

- **ID:** FOLLOWUP-CONTEXT-UX
- **Status:** APPROVED_FOR_HUMAN_REVIEW
- **Owner:** Repository maintainer

## Request

Fix the multi-turn bug where a follow-up like "add all of these to my bookmarks, then add best pair to cart for me" lost the products recommended in the previous answer and refused to act. Also add copy and re-run for conversation prompts, and modernize the delete-chat button.

## Context

- `AskService` retrieves products for the current question only; the previous assistant answer's stored `ProductIds` were never re-supplied to the prompt, so `[1]..[n]` collided with the new retrieval's numbering.
- `ConversationMemoryService.GetMemoryAsync` already returns recent messages with `ProductIds`.
- `PromptBuilder.BuildUserPrompt` builds `<working_memory>`, `<user_memory>`, `<shopping_state>`, `<context>`, and `<question>`.
- `Chat.razor` renders message meta and has per-message delete; it had no copy/re-run or delete-chat action.
- `Conversations.razor` used a plain text-link delete button.

## Constraints

- Preserve catalog grounding, memory boundaries, tool authorization, and guardrail behavior.
- `<previous_turn_products>` is application-fetched catalog data; reference numbers must be clearly separate from the current `<context>`.
- Keep embedded rule resource logical names unchanged.
- Do not store secrets in traces, memory, or tracked configuration.

## Acceptance criteria

- [x] `AskService` loads the most recent earlier assistant answer's product IDs and passes them to `PromptBuilder`.
- [x] `PromptBuilder` emits `<previous_turn_products>` with original refs, Product IDs, category, price, stock, and annotates working-memory assistant messages with their ref→ID mapping.
- [x] System prompt, guardrails, and procedures tell the model to resolve follow-up references with `<previous_turn_products>` and use its Product IDs with shopping tools.
- [x] Chat user messages have Copy and Re-run actions; assistant messages have Copy.
- [x] Chat header has a two-step Delete chat action; conversation cards use a styled icon delete button with confirmation.
- [x] Solution builds and tests pass.

## Validation

- `dotnet test tests/RP.Rag.Tests/RP.Rag.Tests.csproj` passed 6 tests (including new `AskService_injects_previous_turn_products_into_prompt` and `PromptBuilder_includes_previous_turn_products_with_original_refs`).
- `dotnet build src/RP.Rag.Web/RP.Rag.Web.csproj -p:OutputPath=<temp>` succeeded with 0 warnings and 0 errors (the debug output folder was locked by the user's running Visual Studio session).
