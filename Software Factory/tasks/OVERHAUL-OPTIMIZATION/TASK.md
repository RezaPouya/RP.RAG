# Task: RP.RAG Overhaul and Optimization

- **ID:** OVERHAUL-OPTIMIZATION
- **Status:** APPROVED_FOR_HUMAN_REVIEW
- **Owner:** Repository maintainer

## Request

Review and improve the current RP.RAG implementation, keep the repository buildable after the Software Factory migration, and switch the default online generation and agent provider to GapGPT DeepSeek with the `deepseek-v4.1-flash` model.

## Context

- The baseline build failed because `RP.Rag.Application.csproj` embedded runtime rules from a removed root `Rules/` directory.
- The canonical runtime rules are under `Software Factory/Rules/`.
- The Web host previously defaulted to Ollama generation and OpenAI-compatible agent settings.
- GapGPT documents the OpenAI-compatible base URL `https://api.gapgpt.ir/v1`.
- The requested model identifier is `deepseek-v4.1-flash`.
- Embedding generation remains on Ollama; this phase does not change vector storage or dimensions.

## Constraints

- Preserve catalog grounding, conversation memory boundaries, tool authorization, and guardrail behavior.
- Keep the embedded resource logical names unchanged.
- Keep API keys out of tracked files.
- Do not change schemas, migrations, retrieval scoring, or consequential shopping behavior.
- Do not claim a live provider call when no API key is available.

## Acceptance criteria

- [x] The solution builds successfully after the rules path migration.
- [x] Factory `check` and task `validate` accept the repository and task metadata.
- [x] Web generation and agent defaults point to GapGPT with `deepseek-v4.1-flash`.
- [x] Tracked configuration contains blank credentials and documents environment-variable overrides.
- [x] Factory instructions, context maps, and task manifests point to the canonical rules directory.
- [x] Run the existing test project and record the result.
- [x] Review the final diff and confirm no unrelated changes or secrets.

## Validation

- Baseline: `dotnet build RP.RAG.slnx --nologo` failed with `CS1566` because `D:\RP.RAG\Rules\guardrails.md` did not exist.
- After changes: `dotnet build RP.RAG.slnx --nologo` succeeded with 0 warnings and 0 errors.
- `dotnet test RP.RAG.slnx --no-build --nologo` completed but reported no discovered tests in `RP.Rag.Tests`; the test project currently contains no test source files.
- `GET https://api.gapgpt.ir/v1/models` was reachable and returned `401` without a key, confirming the endpoint responds but not that the account can access `deepseek-v4.1-flash`.
- `python -B "Software Factory/scripts/factory.py" check` printed `Factory structure: OK`.
- `python -B "Software Factory/scripts/factory.py" validate OVERHAUL-OPTIMIZATION` reported basic structure valid.
- `python -B "Software Factory/scripts/factory.py" context OVERHAUL-OPTIMIZATION` generated the task context for 23 paths (byte count grows with each manifest edit, so only the path count is treated as stable).
- `dotnet run --project src/RP.Rag.Web --no-build --urls http://127.0.0.1:5199` started the host successfully; `GET /login` returned `200`. Options validation for `DeepSeek`, `Generation:Provider`, and `OpenAiCompatible` passed at startup. PostgreSQL, Elasticsearch, and Ollama were not running locally, so the migration, warmup, and distillation workers logged failures while the host kept serving requests.
- A live GapGPT call was attempted with a locally stored `DeepSeek:ApiKey` user secret: `POST https://api.gapgpt.ir/v1/chat/completions` with `deepseek-v4.1-flash` returned `401`. No valid GapGPT credential is available in this environment, so end-to-end online generation was not confirmed.
- Local key storage moved to `src/RP.Rag.Web/appsettings.Development.json`; the file is listed in `.gitignore` and untracked with `git rm --cached`, while the tracked `appsettings.json` keeps blank placeholders.

## Evidence

- Specification: `Software Factory/specs/OVERHAUL-OPTIMIZATION/SPEC.md`
- Decisions: `Software Factory/DECISION-LOG.md`
