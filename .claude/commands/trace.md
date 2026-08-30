# /trace — work-item traceability

Operate the CMMI traceability engine for this repo (ADO org `comwenga`, project
`000`, repo `centauri.identity`). Full model and conventions:
`.claude/skills/work-item-trace/SKILL.md`.

```bash
T=".claude/skills/work-item-trace/ado_trace.py"

python $T audit                      # gap report (read-only)
python $T audit --prs 20             # widen the merged-PR sweep

python $T ensure --feature <id> \
  --req "<user-facing need>" --ac "<acceptance criteria>" \
  --task "<implementation work>" --size 5 --estimate 6 --tags "tenancy; security"

python $T link  --wi <id> --pr identity:<prId> --branch identity:<branch> \
                --commit identity:<sha> --build <buildId>

python $T state --wi <id> --to Active|Resolved|Closed --reason "<r>" --comment "<c>"
```

## Before writing code
1. `audit` to see whether a Requirement already covers the work.
2. `ensure` the `Feature → Requirement → Task` chain if not.
3. Branch as `<type>/<reqId>-<slug>`.
4. Reference the Task in every commit: `#<taskId>` — `.githooks/commit-msg` enforces it.

## Before merging
- PR description carries `Resolves #<reqId>` (the CI gate fails without it).
- `link` the PR and build to the Requirement.
- `state` the Task to `Closed` and the Requirement to `Resolved`.

## Backfilling
For a batch of already-merged PRs, spawn the `work-item-tracer` agent — it creates
the chain, links the artifacts and closes what is earned, then reports. It never
touches product code.
