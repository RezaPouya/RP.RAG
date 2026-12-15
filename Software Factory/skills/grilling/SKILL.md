---
name: grilling
description: Interview the user to stress-test and clarify a plan, requirement, or design before implementation.
user-invocable: true
---

# Grilling

Use this skill when important product, behavior, scope, or design decisions are unresolved.

## Method

1. Build a decision tree from the request. Identify decisions and their dependencies.
2. Ask only questions whose prerequisites are already settled.
3. Ask a small, coherent round of questions; do not ask downstream questions that depend on unanswered choices.
4. For each question, provide a recommended answer and briefly explain why.
5. Wait for the user's answers. Update the decision tree and ask the next round.
6. Look up facts in the repository or available tools yourself. Do not ask the user to provide facts that can be inspected.
7. Stop when every material branch is resolved or explicitly deferred.

## Rules

- Do not implement while grilling.
- Do not silently decide for the user.
- Do not reopen settled decisions unless new evidence creates a real conflict.
- Do not turn every preference into a question; focus on decisions that affect scope, behavior, contracts, risk, or acceptance.
- If the user asks for a quick answer rather than an interview, answer directly and do not invoke this skill.

## Output

At the end, provide:
- settled decisions;
- unresolved questions (if any);
- assumptions explicitly accepted by the user;
- deferred topics;
- whether the request is ready for `to-spec`.

Wait for confirmation if the shared understanding is not yet clear.
