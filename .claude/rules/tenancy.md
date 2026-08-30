# Tenancy rules

This is the invariant the product is built on. A break here is a cross-tenant data
leak, and the failure mode is silent: a filter that stops applying looks exactly
like one that works, right up until one customer reads another customer's client
secret.

Read this before touching anything under
`Skoruba.Duende.IdentityServer.Admin.EntityFramework*`, the `UI.Api` controllers,
or the SPA service layer.

## The model

```
Organization  ──<  Project  ──<  { Client, ApiResource, ApiScope, IdentityResource }
             └──<  OrganizationMembership (Owner > Admin > Member)
             └──<  OrganizationInvitation
```

A **project** is the unit of isolation. Identity providers, signing keys, users,
roles, audit logs and configuration rules are **deployment-wide** and belong to
platform operators.

## How isolation actually works

Ownership is a `ProjectId` **shadow property** on the four Duende configuration
entities, configured in `IdentityServerConfigurationDbContext`. Those entities ship
in a NuGet package and cannot carry the field themselves.

Three mechanisms, all in that DbContext:

1. **Global query filters** on the four owners *and* on all 17 child entities.
2. **`StampOwningProject()`** on save — inserts inherit the current project,
   updates are pinned back to it.
3. **`TenantResolutionFilter`** (UI.Api) — refuses the request before the action
   runs when the caller is not a member.

`ITenantContext.IsScoped` is the switch. It is set per request by the resolution
filter and by nothing else.

## Rules

### 1. Filters are off by default, and that is deliberate

The IdentityServer **runtime shares this DbContext**. Its token and discovery
endpoints must see every client regardless of tenant. Never make the filter
unconditional, and never make `ITenantContext` non-optional in the DbContext
constructor — design-time tooling, migrations, seeding and the unit tests all
construct it without one.

### 2. A new tenant-owned entity needs five things, not one

Adding an entity to `ProjectOwnedTypes` is necessary but not sufficient:

- add it to the `ProjectOwnedTypes` array (gets the shadow column, index, stamping)
- add its **owner query filter** in `ConfigureTenantOwnership`
- add a **matching filter for every child entity** in `ConfigureDependentTenantFilters`
- generate migrations for **both** providers (see `.claude/skills/ef-migrations`)
- add a test to `TenantIsolationTests` asserting the cross-project read returns null

### 3. Child entities need their own filters — this is not optional

Child tables (`ClientSecret`, `ClientClaim`, `ApiScopeProperty`, …) are exposed as
their own `DbSet`s, and several repository methods look them up **by primary key
alone**:

```csharp
// ClientRepository.GetClientSecretAsync — no reference to the owning client
return DbContext.ClientSecrets.Where(x => x.Id == clientSecretId)...
```

With only owner-level filters, a caller in project A reads project B's client
secret by guessing an integer. Every child filter keys off its principal:

```csharp
modelBuilder.Entity<ClientSecret>()
    .HasQueryFilter(x => !TenantFilterEnabled
        || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);
```

If EF logs `PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning`
for an entity, that entity is missing its filter.

### 4. `IgnoreQueryFilters()` is a red flag

It appears legitimately in exactly one place: `ProjectResourceRepository`, whose
whole job is to count and clear resources **across** projects. Every method there
takes explicit project ids and the caller is responsible for having authorized
them.

Anywhere else, `IgnoreQueryFilters()` is a bug. Same for raw SQL — `FromSql`,
`ExecuteSql`, `SqlQuery` bypass query filters entirely. There is currently **no
raw SQL in `src/`**; keep it that way, and if you must add some, filter on
`ProjectId` by hand and add an isolation test.

### 5. Controllers: the route is the authority, never the payload

A tenant-scoped controller is marked `[ProjectScoped]` or `[OrganizationScoped]`
and uses `AuthorizationConsts.TenantPolicy`. `TenantRouteConvention` **replaces**
its route — it never adds a second one, because an unprefixed route would be an
unscoped, unfiltered entry point to the same actions.

Take the organization and project from `ITenantContext`, which the resolution
filter populated from the route. Never from the request body:

```csharp
project.OrganizationId = OrganizationId;   // from ITenantContext — overwrite the payload
```

### 6. 404, not 403, for tenants you cannot see

An unknown organization and one the caller is not a member of return the **same**
404. Returning 403 for the second lets anyone enumerate which organizations exist
on the deployment. `TenantAccessDeniedException` (→ 403) is only for a caller who
*is* a member but holds too low a role.

### 7. Deployment-wide data stays platform-only

If a new endpoint returns data that the tenant filters do **not** narrow — user
counts, role lists, signing keys, audit logs across tenants — it keeps
`AuthorizationConsts.AdministrationPolicy`, even on a controller that is otherwise
tenant-scoped. `DashboardController.GetDashboardIdentity` is the worked example:
the controller is `[ProjectScoped]`, but that one action carries its own
`[Authorize(Policy = AdministrationPolicy)]` because it reports deployment-wide
user and role totals.

### 8. Platform operators bypass membership, not the filters

`AdministrationRole` from `AdminApiConfiguration` is the platform-operator role.
Operators skip the membership check but still work inside a project once they
enter one. UI role flags (`canManageProjects`, `canManageOrganization`) decide what
is worth rendering; **the server remains the authority**.

## Tests are the control, not the comment

`tests/…UnitTests/Tenancy/TenantIsolationTests.cs` asserts the **negative** cases:

- a project cannot see another project's clients
- `GetClientAsync(id)` across projects returns null
- `GetClientSecretAsync(id)` across projects returns null
- an unscoped context still sees everything (the IdentityServer runtime path)
- an update cannot move a resource into another project

A change that touches tenancy and adds no negative test is not reviewable. Run:

```bash
dotnet test tests/Skoruba.Duende.IdentityServer.Admin.UnitTests --filter "FullyQualifiedName~Tenancy"
```

## Known gap

Rows that predate tenancy have `ProjectId = NULL` — visible to platform operators
and the runtime, invisible inside any project. There is no backfill tooling. Do not
assume a populated database is safe to cut over.
