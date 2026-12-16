# RP.RAG Repository Instructions

This file is the repository-wide instruction entrypoint for coding agents.

## Before changing code

1. Read `Software Factory/docs/FACTORY-CONTRACT.md` and `Software Factory/DECISION-LOG.md`.
2. Read only the Context Map entries relevant to the current Task.
3. Follow a selected skill under `Software Factory/skills/` only when its trigger applies.
4. Verify actual project structure in the available solution/project files and inspect nearby code before editing.

## Repository conventions

- Keep Factory artifacts under `Software Factory/`.
- The canonical assistant runtime prompt rules are stored in `Software Factory/Rules/`.
- `src/RP.Rag.Application/RP.Rag.Application.csproj` embeds these rules, and `PromptBuilder` loads them by their explicit logical resource names. Preserve those names when changing paths.
- Keep domain rules in Domain, application contracts and orchestration in Application, concrete adapters and persistence in Infrastructure, background indexing in Indexer, and UI/host behavior in Web. Verify boundaries against project references.
- Preserve catalog grounding, memory boundaries, tool authorization, and security behavior specified by the runtime rules.

Detailed Factory workflow and task conventions are documented under `Software Factory/docs/`.
