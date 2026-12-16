# Decision Log

This log contains Factory integration decisions only. Application behavior policies are maintained in `Software Factory/Rules/` and the implementation that embeds those files.

- **DEC-001 - Package isolation:** Factory tasks, specs, evidence, and generated context are stored under `Software Factory/` unless a task explicitly requires a repository change elsewhere.
- **DEC-002 - Runtime rule sources:** `Software Factory/Rules/` is the single canonical rules directory. `RP.Rag.Application.csproj` embeds `guardrails.md`, `response-style.md`, and `procedures.md` with the stable logical names `Rules.guardrails.md`, `Rules.response-style.md`, and `Rules.procedures.md`.
- **DEC-003 - Human acceptance:** The human owner gives final acceptance.
- **DEC-004 - Evidence integrity:** Do not claim checks or results that were not observed. Redact secrets and personal data from task artifacts.
- **DEC-005 - GapGPT provider:** The default online model provider for answer generation and agent tool calling is GapGPT's OpenAI-compatible API at `https://api.gapgpt.ir/v1`, using the configurable model `deepseek-v4.1-flash`. API keys are supplied outside tracked files.
- **DEC-006 - Local key storage:** The local GapGPT/DeepSeek API keys live in `src/RP.Rag.Web/appsettings.Development.json`, which is listed in `.gitignore` and is no longer tracked. The committed `appsettings.json` keeps blank placeholders and shared defaults, and `DeepSeek__ApiKey` / `OpenAiCompatible__ApiKey` remain supported for environments without the development file.
