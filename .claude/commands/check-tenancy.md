# /check-tenancy — tenant isolation sweep

Fast local check that tenant isolation still holds. The rule being checked is
`.claude/rules/tenancy.md`; for a full review spawn the `tenant-isolation-auditor`
agent.

```bash
# 1. Negative isolation tests — these are the control
dotnet test tests/Skoruba.Duende.IdentityServer.Admin.UnitTests \
  --filter "FullyQualifiedName~Tenancy"

# 2. Filter bypasses outside the one sanctioned place
grep -rn "IgnoreQueryFilters\|FromSql\|ExecuteSql\|SqlQuery" --include=*.cs src \
  | grep -v ProjectResourceRepository

# 3. Scoped controllers must carry both the attribute and the tenant policy
grep -rln "ProjectScoped\|OrganizationScoped" --include=*.cs \
  src/Skoruba.Duende.IdentityServer.Admin.UI.Api/Controllers

# 4. Anything still on the old global admin policy that touches config data
grep -rn "AdministrationPolicy" --include=*.cs \
  src/Skoruba.Duende.IdentityServer.Admin.UI.Api/Controllers

# 5. SPA: double-inserted or missing tenant slugs
grep -rn "currentOrganizationSlug().*currentOrganizationSlug()" \
  src/Skoruba.Duende.IdentityServer.Admin.UI.Client/src/services/
```

## What counts as a finding
- Any `IgnoreQueryFilters` or raw SQL outside `ProjectResourceRepository`.
- A tenant-owned entity whose **child** tables have no query filter — those are
  readable by primary key across tenants.
- A `[ProjectScoped]` controller action that reads an organization or project id
  from the request body instead of `ITenantContext`.
- A new tenant-owned entity with no **negative** test in `TenantIsolationTests`.

A clean result is a real result. Report "filters complete, isolation tests pass,
no bypasses" rather than inventing hardening notes.
