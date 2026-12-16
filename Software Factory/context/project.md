# RP.RAG Project Context

- Repository: RP.RAG, a .NET solution (`RP.RAG.slnx`).
- The solution has Domain, Application, Infrastructure, Indexer, and Web projects under `src/`; automated tests are in `tests/RP.Rag.Tests/`.
- Factory scope: work within this repository; establish actual project and file boundaries by inspecting the solution and relevant code.
- Task intake and decisions are local Markdown artifacts under this package.
- Product-specific answers must follow root `Software Factory/Software Factory/Software Factory/Rules/guardrails.md`, `Software Factory/Software Factory/Software Factory/Rules/procedures.md`, and `Software Factory/Software Factory/Software Factory/Rules/response-style.md`.
- Keep the `Software Factory/Rules/` files in place: `RP.Rag.Application.csproj` embeds them and `PromptBuilder` loads them at runtime.
