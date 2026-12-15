# RP.RAG Software Factory

A task workflow tailored to the RP.RAG .NET solution. Tasks, specifications, and generated context stay under `Software Factory/`; context manifest read paths point to files relative to the repository root.

## Included workflows

- `grilling` for unresolved requirements.
- `grill-with-docs` to clarify and record durable project decisions.
- `to-spec` to produce a local specification.

Tasks are local Markdown artifacts scoped to the existing RP.RAG repository.

## Quick start

1. Read `Software Factory/AGENTS.md`, `Software Factory/docs/FACTORY-CONTRACT.md`, and `Software Factory/DECISION-LOG.md`.
2. Create `Software Factory/tasks/<TASK-ID>/TASK.md` and its `context.json` manifest.
3. Clarify unresolved requirements, then write `Software Factory/specs/<TASK-ID>/SPEC.md`.
4. Check the package with `python "Software Factory/scripts/factory.py" check`.
5. Build or validate task context with `python "Software Factory/scripts/factory.py" context <TASK-ID>` or `validate <TASK-ID>`.

The canonical prompt rules remain in root `Rules/`, embedded by `RP.Rag.Application.csproj` and loaded by `PromptBuilder`. `Software Factory/rules/` holds reference copies and should be synchronized when those rules change.
