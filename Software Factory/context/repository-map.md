# Repository Map

This is a navigation aid, not an allowlist. Confirm actual paths in `RP.RAG.slnx` and inspect nearby conventions before editing.

- `src/RP.Rag.Domain/`: domain entities and concepts.
- `src/RP.Rag.Application/`: application contracts, models, prompt construction, search, and conversation abstractions.
- `src/RP.Rag.Infrastructure/`: persistence and concrete service/provider implementations.
- `src/RP.Rag.Indexer/`: indexing and data-seeding workers.
- `src/RP.Rag.Web/`: web host and Blazor UI.
- `tests/RP.Rag.Tests/`: automated test project.
- `Software Factory/Rules/`: runtime prompt rules embedded by the Application project.
- `Software Factory/`: factory instructions, tasks, specs, skills, and generated context.

Do not assume project names, test coverage, or writable boundaries without checking the repository.
