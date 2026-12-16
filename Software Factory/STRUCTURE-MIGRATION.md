# Repository structure migration — Software Factory v3

## Decisions applied

- `AGENTS.md` and `CLAUDE.md` are repository-root entrypoints.
- The only canonical runtime rules directory is `Software Factory/Rules/`.
- The old repository-root `Rules/` directory and duplicate `Software Factory/rules/` reference directory are not included.
- `RP.Rag.Application.csproj` embeds the four rule documents from `Software Factory/Rules/`.
- Embedded resource logical names remain `Rules.guardrails.md`, `Rules.response-style.md`, and `Rules.procedures.md`; `PromptBuilder` therefore continues loading the same resource identifiers.
- The three selected skills remain: `grill-with-docs`, `grilling`, and `to-spec`.

## Apply to your working repository

Review the diff before merging this package into your working tree. This archive was assembled from the supplied repository snapshot; it is not a live edit of your local Git checkout. Run the normal .NET build and relevant tests after applying it.
