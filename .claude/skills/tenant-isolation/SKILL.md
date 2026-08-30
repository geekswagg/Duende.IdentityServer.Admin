---
name: tenant-isolation
description: >
  Add or change tenant-scoped data in Centauri Identity without opening a
  cross-tenant leak. Use when adding an IdentityServer configuration entity, a
  repository method, a DbSet, or a controller that touches Clients, ApiResources,
  ApiScopes, IdentityResources or their children; when a query needs
  IgnoreQueryFilters or raw SQL; or when auditing whether isolation still holds.
  Triggers on "add a tenant-scoped entity", "why is this client not visible",
  "scope this controller to a project", "check for cross-tenant leaks",
  "IgnoreQueryFilters", "query filter warning".
---

# Working on tenant-scoped data

Read `.claude/rules/tenancy.md` first — it is the invariant. This skill is the
procedure for changing it safely.

## Before you start

Confirm which side of the line the data sits on:

| Tenant-owned (project-scoped) | Deployment-wide (platform-only) |
|---|---|
| Client, ApiResource, ApiScope, IdentityResource + children | IdentityProvider, signing Keys |
| Configuration issues for those resources | Users, Roles, audit logs, Serilog logs |
| | Configuration rules, persisted grants |

Getting this wrong in either direction is a bug: tenant data on a platform
endpoint leaks; platform data behind a tenant filter disappears from the
IdentityServer runtime.

## Adding a tenant-owned entity

Five steps. Skipping any one of them leaves a hole that compiles and passes the
existing tests.

**1. Register the type** in `IdentityServerConfigurationDbContext.ProjectOwnedTypes`.
That alone gives it the `ProjectId` shadow column, its index, and save-time
stamping.

**2. Add the owner query filter** in `ConfigureTenantOwnership`:

```csharp
modelBuilder.Entity<TNew>()
    .HasQueryFilter(x => !TenantFilterEnabled
        || EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == CurrentProjectId);
```

**3. Add a filter for every child entity** in `ConfigureDependentTenantFilters`,
keyed off the navigation to its principal:

```csharp
modelBuilder.Entity<TNewChild>()
    .HasQueryFilter(x => !TenantFilterEnabled
        || EF.Property<Guid?>(x.Parent, TenantConsts.ProjectIdColumn) == CurrentProjectId);
```

Find the children by looking for EF's
`PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning` at startup
or during `dotnet ef migrations add` — it names every dependent that is missing a
filter. Treat each warning as a finding, not noise.

**4. Generate migrations for both providers** — see
`.claude/skills/ef-migrations/SKILL.md`. Adding a shadow property changes the
`IdentityServerConfiguration` model for SQL Server *and* PostgreSQL.

**5. Add negative tests** to `TenantIsolationTests`:

```csharp
[Fact]
public async Task A_TNew_Cannot_Be_Read_By_Id_From_Another_Project()
```

Assert the read from another project returns **null**. Asserting only that the
happy path works proves nothing about isolation.

## Scoping a controller

```csharp
[Route("api/[controller]")]
[ApiController]
[ProjectScoped]                                       // or [OrganizationScoped]
[Authorize(Policy = AuthorizationConsts.TenantPolicy)]
```

`TenantRouteConvention` rewrites `api/[controller]` to
`api/o/{organizationSlug}/p/{projectSlug}/[controller]`. It **replaces** the route
rather than adding one, so no unscoped entry point survives.

Take ids from `ITenantContext`, never the body. If an action returns
deployment-wide data, give that action its own
`[Authorize(Policy = AuthorizationConsts.AdministrationPolicy)]`.

Changing a controller's route changes the generated TypeScript client — follow
`.claude/skills/api-client-regen/SKILL.md` afterwards or the SPA will 404.

## Diagnosing "my data disappeared"

Almost always the tenant filter is on when you did not expect it, or off when you
did.

1. Is `ITenantContext.IsScoped` true for this request? Only `TenantResolutionFilter`
   sets it, and only for `[ProjectScoped]`/`[OrganizationScoped]` controllers.
2. Does the row have the right `ProjectId`? Rows created before tenancy, or by an
   unscoped platform operator, have `NULL` and are invisible inside any project.
3. Is the IdentityServer runtime affected? It shares the DbContext and must run
   unscoped. If tokens stopped being issued after a tenancy change, a filter has
   become unconditional.

Inspect ownership directly:

```csharp
context.GetOwningProjectId(entity);            // read
context.SetOwningProjectId(entity, projectId); // platform-operator assignment only
```

## When you genuinely need to cross projects

`ProjectResourceRepository` is the sanctioned place. Its methods take explicit
project ids, use `IgnoreQueryFilters()`, and the **caller** is responsible for
authorization. Put new cross-project reads there rather than sprinkling
`IgnoreQueryFilters()` through ordinary repositories, so the audit surface stays
one file.

Raw SQL (`FromSql`, `ExecuteSql`, `SqlQuery`) bypasses query filters completely.
There is none in `src/` today. If you add some, filter on `ProjectId` by hand and
write the negative test.

## Verify

```bash
dotnet test tests/Skoruba.Duende.IdentityServer.Admin.UnitTests --filter "FullyQualifiedName~Tenancy"
dotnet build src/Skoruba.Duende.IdentityServer.Admin.Api/Skoruba.Duende.IdentityServer.Admin.Api.csproj
```

Then sweep for regressions:

```bash
grep -rn "IgnoreQueryFilters\|FromSql\|ExecuteSql" --include=*.cs src | grep -v ProjectResourceRepository
```

Anything that turns up is a finding. The `tenant-isolation-auditor` agent runs this
sweep plus the structural checks in one pass.
