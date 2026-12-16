# Quality Gates

Before implementation:
- Confirm the working tree and current branch; preserve unrelated changes.
- Confirm the task scope against the actual solution and source.
- Resolve required product and security behavior from the runtime policy and application code.

Before review:
- Check the task acceptance criteria against the resulting changes.
- Run only relevant checks that are authorized and available; report results accurately, including checks not run.
- Review for accidental changes to unrelated files, secrets, personal data, and runtime rule-source drift.
- Request human acceptance; do not mark it as granted on the owner's behalf.
