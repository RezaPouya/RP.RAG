---
name: grill-with-docs
description: Clarify a plan through a structured interview and record agreed domain language and decisions in project documentation.
user-invocable: true
---

# Grill With Docs

Use this skill when work in a repository needs clarification plus a durable record of decisions.

This workflow combines structured clarification with lightweight documentation capture.

## Process

1. Read relevant project context, existing glossary/domain notes, the Decision Log, and nearby ADRs before asking questions.
2. Ask only questions whose prerequisites are settled, recommend an option, wait for answers before expanding the frontier, and inspect repository facts yourself.
3. Keep the interview focused on decisions that affect behavior, domain language, architecture, scope, risk, or acceptance criteria.
4. Reuse existing terms; avoid synonyms and duplicate definitions.
5. Record only stable, agreed terminology in the existing glossary location. Do not create a duplicate glossary.
6. Record consequential architectural decisions in the repository's established ADR location. If none exists, propose a location before creating one.
7. Keep unresolved assumptions open or deferred.
8. Summarize settled decisions and hand off to `to-spec`.

## Project guardrails

- `DECISION-LOG.md` records only explicit human-owner decisions for the Factory.
- Do not turn task-specific choices into permanent policy without the owner's decision.
- Verify project paths, permissions, schema rules, and conventions from the repository.
- Follow the Factory Contract and relevant application rules.
- Do not add external skills as dependencies.

## Completion output

Provide a short record of agreed terminology, decisions and locations, open items, and readiness for `to-spec`.
