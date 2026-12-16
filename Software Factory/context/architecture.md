# RP.RAG Architecture Context

- The .NET solution is defined in `RP.RAG.slnx`; projects are split into Domain, Application, Infrastructure, Indexer, Web, and a test project.
- Keep domain rules in Domain, application-facing contracts in Application, concrete adapters and persistence in Infrastructure, background indexing in Indexer, and UI/host behavior in Web. Verify these boundaries against project references and nearby code before editing.
- Tests belong in the existing `tests/RP.Rag.Tests/` project unless task and repository evidence justify a different location.
- The `Software Factory/Rules/` directory contains runtime prompt resources embedded by `RP.Rag.Application`; keep those source files at their current paths unless the application loading code is intentionally updated as part of an approved task.
- Follow existing project conventions and verify boundaries in code.
