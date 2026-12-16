# Context Map

Load the smallest context set that can safely complete the Task.

| Task profile / topic | Required context | Load when relevant |
|---|---|---|
| Every Task | `Software Factory/AGENTS.md`, `Software Factory/docs/FACTORY-CONTRACT.md`, `Software Factory/DECISION-LOG.md`, Task file | `Software Factory/context/project.md`, `Software Factory/context/repository-map.md` |
| Catalog/search behavior | Above | `Software Factory/context/domain.md`, relevant Application and Infrastructure code |
| Web UI | Above | `Software Factory/context/architecture.md`, nearby Blazor pages/components |
| Agent and prompt behavior | Above | `Software Factory/Rules/` files and `src/RP.Rag.Application/Conversations/PromptBuilder.cs` |
| Tests | Above | Existing tests under `tests/RP.Rag.Tests/` |
| Security or identity | Above | Relevant authorization and Identity code; never load secrets |
| Data or schema | Above | Relevant EF Core mappings and migrations; follow task authorization |

## Selection rules

- `Software Factory/tasks/<TASK-ID>/context.json` is the task-specific manifest; paths are relative to the repository root.
- Keep read paths narrow. The context builder enforces repository-root containment for reads.
- `write_paths` documents intended scope; it is not an authorization mechanism. Check task approval and review the diff.
- Do not load every context document for every Task.
- Inspect the actual solution and source before relying on this navigation map.
