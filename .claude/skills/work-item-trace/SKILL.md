---
name: work-item-trace
description: >
  Enforce CMMI-aligned end-to-end traceability between Centauri Identity code and
  Azure DevOps work items (org comwenga, project 000, repo centauri.identity). Use
  when starting a feature or fix (ensure a Requirement + Task exist before coding),
  when opening or merging a PR (link branch/commits/PR/build), when closing work,
  or when auditing traceability gaps. Triggers on "tie this to a work item",
  "create a requirement", "link the PR to the story", "trace this change",
  "audit work-item coverage", "no PR without a work item".
---

# Work-item ↔ code traceability (CMMI)

Every change is traceable from need → code → build → deployment. Project `000`
runs the **CMMI** process: `Epic → Feature → Requirement → Task`, states
`Proposed → Active → Resolved → Closed`. The **Requirement** is CMMI's "user
story" — it carries the acceptance criteria; `Task` is the implementation work.

The engine is `.claude/skills/work-item-trace/ado_trace.py` (reads the PAT from
`~/.ado_pat`). It encodes the project/repo ids and the `vstfs://` artifact-link
recipes so you never hand-build URIs.

## Ground rules (the hard gate)

- **No code without a Requirement + Task.** Before writing code, ensure the chain
  exists: `Epic` (capability) → `Feature` (increment) → `Requirement` (need +
  acceptance criteria) → `Task` (the work). Create missing levels — never leave a
  Feature childless or a commit storyless.
- **Branch name embeds the Requirement:** `<type>/<reqId>-<slug>`, e.g.
  `feat/4102-invitation-email-delivery`. The type matches Conventional Commits.
- **Every commit references its Task:** put `#<taskId>` in the message — ADO Repos
  then auto-links the commit. `.githooks/commit-msg` blocks commits without one.
- **Every PR references its Requirement:** `Resolves #<reqId>` in the description
  (see `.azuredevops/pull_request_template.md`). `scripts/check_pr_traceability.py`
  fails a PR build that links no Requirement.
- **Closing is earned:** a Requirement or Task goes `Closed` only when its PR is
  merged, the build is green and linked, and (for Requirements) it is deployed.
- **Area/iteration:** new items default to `000\Centauri Identity`. Override with
  `--area` / `--iter`.

## The engine

```bash
T=".claude/skills/work-item-trace/ado_trace.py"

# 1) Audit — read-only gap report.
python $T audit [--area "000\Centauri Identity"] [--prs 8]

# 2) Ensure the chain under an existing Feature (creates Requirement [+ Task]).
python $T ensure --feature <featureId> \
  --req  "As an organization owner, I can invite a colleague by e-mail" \
  --ac   "Invite creates a hashed token; link redeemable once; only by the invited address" \
  --task "Add OrganizationInvitation entity, service and members-screen UI"

# 3) Link code artifacts (repo key is always `identity` in this repo).
python $T link --wi <id> --pr identity:516 \
               --branch identity:feat/4102-invitation-email \
               --commit identity:<sha> --build <buildId>

# 4) Drive the CMMI state machine.
python $T state --wi <id> --to Active   --comment "branch created"
python $T state --wi <id> --to Resolved --reason "Fixed" --comment "PR !516 merged"
python $T state --wi <id> --to Closed   --reason "Verified" --comment "deployed to staging"
```

## Definition of Ready, estimation and tags

Items are **allocated to sprints at planning**, not pre-assigned — new items land
on the team backlog iteration. "Ready" is **warn-only**; `audit` reports the gaps.

- **Requirement** — acceptance criteria (`--ac`), a **Size** in story points
  (`--size`), and **tags** (`--tags`).
- **Task** — a self-contained description so a delegate needs no wider context:
  `--context` (why), `--scope` (what + files), `--done` (verification); an
  **Original Estimate in hours** (`--estimate`); and **tags**. A created Task
  always gets a description: when `--context/--scope/--done` are omitted, the
  engine synthesizes one from the Task title and parent Requirement and prints a
  "refine before planning" note, so no Task lands blank.
- **Estimation:** Requirements and Features in **story points** (`Size`); Tasks in
  **hours** (`Original Estimate`).
- **Tags for this repo:** domain (`tenancy`, `branding`, `identity`, `sts`,
  `admin-api`, `spa`, `ef-migrations`, `ci`, `docs`) · blocker (`gated:<reason>`) ·
  quality (`tech-debt`, `security`, `ux`, `spike`).

```bash
python $T ensure --feature 4100 \
  --req "As an operator, …" --ac "…" --size 5 --tags "tenancy; security" \
  --task "…" --context "why" --scope "what + files" --done "how to verify" --estimate 6
```

## Lifecycle

| Event | Task | Requirement |
|---|---|---|
| Branch created | `Active` | `Active` |
| PR raised | `Resolved` | — |
| PR merged | `Closed` | `Resolved` |
| Deployed to staging | — | `Closed` |
| Defect found | open a Bug, link it | reopen if needed |

## Definition of Done (per Requirement)

- Acceptance criteria met; child Tasks `Closed`.
- PR merged and linked; commits reference their Task.
- Build green and linked (*Integrated in build*).
- **Tenant isolation covered** where the change touches configuration data — see
  `.claude/rules/tenancy.md`. A Requirement that adds a tenant-owned entity is not
  Done without a test asserting the cross-project read fails.
- Deployed to the target environment.
- State `Closed` with a reason.

## Backfill (retro-tracing shipped work)

For already-merged work with no work items: create the Feature/Requirement/Task,
`link` the merged PR and build, then `state --to Closed`. Drive from `audit`'s
"merged PRs with no linked work item" list. The `work-item-tracer` agent does this
autonomously for a batch.

**This repo starts with a backfill debt:** PR !516 (the multitenancy and branding
work) was merged with no work items, because the ADO project was created after the
code. Run the tracer against it before treating the audit as clean.

## CMMI alignment

This implements bidirectional requirements traceability (CMMI **RD/REQM**) and
configuration-item traceability (**CM**): each Requirement traces forward to code,
build, deployment and test, and each code artifact traces back to a Requirement.
The commit-msg hook and the CI gate are the enforcement controls; `audit` is the
periodic appraisal evidence.

## Done criteria (for this skill's runs)

- The work has a `Requirement` (with acceptance criteria) and a `Task`, correctly
  parented under a Feature.
- Branch, commits, PR and build are linked; `audit` shows no gap for those items.
- States reflect reality; closing is backed by merged-PR and build links.
