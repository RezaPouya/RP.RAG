# RP.RAG Software Factory

Before acting:
1. Read `docs/FACTORY-CONTRACT.md`.
2. Read `DECISION-LOG.md`.
3. Read only the Context Map entries relevant to the current Task.
4. Follow a selected skill only when its trigger applies.

The solution contains `RP.Rag.Domain`, `RP.Rag.Application`, `RP.Rag.Infrastructure`, `RP.Rag.Indexer`, and `RP.Rag.Web` under `src/`, plus `RP.Rag.Tests` under `tests/`. Check `RP.RAG.slnx`, project references, and nearby code to establish the right layer for each change.

Keep task artifacts under `Software Factory/`. Context manifest paths are relative to the repository root, so use real paths such as `src/RP.Rag.Application/...`, `tests/RP.Rag.Tests/...`, and `Rules/...`.

The root `Rules/` files are runtime prompt sources embedded by `RP.Rag.Application.csproj` and loaded by `PromptBuilder`. The copies in `Software Factory/rules/` are reference copies; update both when an approved task changes assistant behavior. Preserve catalog grounding, memory boundaries, tool authorization, and security behavior specified by the runtime rules.

Detailed workflow: `docs/FACTORY-CONTRACT.md`.
