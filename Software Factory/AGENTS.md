# Software Factory Instructions

This file applies to everything under `Software Factory/`.

## Required reading

1. Read `docs/FACTORY-CONTRACT.md` and `DECISION-LOG.md`.
2. Read the active task under `tasks/<TASK-ID>/TASK.md` and its `context.json`.
3. Follow a skill under `skills/` only when its trigger applies.
4. Inspect the actual solution, project files, and nearby code before editing.

## Rules and layout

- Keep Factory artifacts under `Software Factory/`.
- `Software Factory/Rules/` is the only canonical location for runtime prompt rules.
- `RP.Rag.Application.csproj` embeds those files by explicit logical names:
  - `Rules.guardrails.md`
  - `Rules.response-style.md`
  - `Rules.procedures.md`
  Preserve those names when moving or updating the rules.
- Keep task scope and context manifests narrow and repository-relative.
- Never store API keys, credentials, personal data, or other secrets in Factory artifacts.
- Do not claim checks, approvals, or results that were not observed.
