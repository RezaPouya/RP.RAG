# Decision Log

This log contains factory integration decisions only. Application behavior policies are maintained in the copied reference files under `rules/` and in their runtime source files under root `Rules/`.

- **DEC-001 — Package isolation:** Factory tasks, specs, evidence, and generated context are stored under `Software Factory/` unless a task explicitly requires a repository change elsewhere.
- **DEC-002 — Runtime rule sources:** Keep root `Rules/guardrails.md`, `Rules/response-style.md`, and `Rules/procedures.md` in place while they are embedded and loaded by the application. Copies under this package are reference material; update runtime sources deliberately when behavior changes.
- **DEC-003 — Human acceptance:** The human owner gives final acceptance.
- **DEC-004 — Evidence integrity:** Do not claim checks or results that were not observed. Redact secrets and personal data from task artifacts.

