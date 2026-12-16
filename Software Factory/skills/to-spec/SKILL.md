---
name: to-spec
description: Synthesize the settled discussion and relevant repository facts into a local, implementation-ready Markdown specification.
user-invocable: true
---

# To Spec

Turn the current conversation and verified repository understanding into a specification. This is synthesis, not another interview.

## Local specification

- Write a local Markdown file at `Software Factory/specs/<TASK-ID>/SPEC.md`.
- Keep the specification in the repository under `Software Factory/specs/`.
- Do not implement the feature.
- If a material decision is unresolved, list it as an open question and stop short of marking the spec ready.

## Process

1. Reuse settled requirements, accepted decisions, and the project's existing domain vocabulary.
2. Inspect only repository areas that could change the spec's behavior, contract, integration, or feasibility.
3. Respect `DECISION-LOG.md`, `docs/FACTORY-CONTRACT.md`, and relevant ADRs.
4. Identify the highest useful test seams. Prefer existing seams and keep the number small. State proposed seams and ask for confirmation if they materially affect design.
5. Write the spec using the template below.
6. Separate confirmed decisions, constraints, assumptions, and open questions.
7. Do not include brittle implementation file paths unless a path itself is a contractual constraint.
8. Do not expand scope to fill gaps. Do not invent acceptance criteria that were not implied by the agreed outcome.

## Specification template

# <Feature / Task Name>

## Status
Draft | Ready for Owner Review | Approved for Work

## Problem Statement
Describe the user's problem and desired outcome.

## Solution
Describe the proposed behavior from the user's perspective.

## User Stories
List the relevant user stories. Keep them complete but not padded.

## Functional Requirements
Numbered, observable requirements.

## Business Rules
Rules, validations, state transitions, and domain constraints.

## Interfaces and Contracts
Relevant UI, Manager/DTO, API, integration, and data contracts.

## Implementation Decisions
Agreed architectural and technical decisions. Do not turn suggestions into decisions.

## Testing Decisions
External behavior to verify, modules/seams involved, relevant existing test patterns, and negative cases.

## Acceptance Criteria
Use clear, testable Given/When/Then or checklist criteria.

## Out of Scope
Explicit exclusions.

## Open Questions and Deferred Decisions
Only unresolved matters that materially affect the work.

## Risks and Dependencies
Known risks and prerequisite Tasks.

## Evidence Required
Baseline, after-state, tests, build, diff/scope checks.

## Final check

Before marking the spec ready:
- verify it agrees with the current Decision Log;
- verify all open questions are visible;
- verify scope and acceptance criteria are testable;
- verify no unapproved dependency or project-scope assumption slipped in.

The Human Owner, not this skill, approves the Task for implementation.

