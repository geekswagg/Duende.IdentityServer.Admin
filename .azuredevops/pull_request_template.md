<!--
  CMMI traceability — the CI gate (Traceability gate) FAILS this PR unless it links
  at least one Requirement. Link it below ("Resolves #<reqId>") or via the Work
  Items section of the PR. No story yet? Create one first:
    python .claude/skills/work-item-trace/ado_trace.py ensure --feature <id> --req "..." --ac "..." --task "..."
-->

## What & why
<!-- One paragraph: the change and its motivation. -->

## Work items
Resolves #<requirementId>
Tasks: #<taskId>

## Definition of Done (CMMI)
- [ ] Linked to a **Requirement** with acceptance criteria
- [ ] Commits reference their **Task** (`#<id>`)
- [ ] Build green (linked: *Integrated in build*)
- [ ] Tests added/updated
- [ ] Docs updated if behaviour changed
- [ ] Deployment target noted

## Tenancy
<!-- Delete this section only if the change touches no configuration data, no
     repository, no UI.Api controller and no SPA service. See .claude/rules/tenancy.md. -->
- [ ] No new `IgnoreQueryFilters`, `FromSql` or `ExecuteSql` outside `ProjectResourceRepository`
- [ ] Any new tenant-owned entity has an owner filter **and** a filter on every child
- [ ] Migrations generated for **both** providers (SQL Server + PostgreSQL)
- [ ] A **negative** isolation test asserts the cross-project read returns null
- [ ] Tenant ids come from `ITenantContext` (the route), never the request body
- [ ] Any deployment-wide data added keeps `AdministrationPolicy`

## API surface
<!-- Delete if no controller route, action signature or DTO changed. -->
- [ ] Generated TS client regenerated and its package rebuilt (`.claude/skills/api-client-regen`)
- [ ] SPA type-checks and builds against it
