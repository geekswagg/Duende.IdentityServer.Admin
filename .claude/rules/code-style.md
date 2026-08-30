# Code style

The house style is **the surrounding file**. This is a fork of an upstream project
with settled conventions; match them rather than importing your own. Where upstream
is inconsistent, follow the nearest neighbour in the same project.

## C#

**Namespaces stay `Skoruba.*`.** The white-label is a branding layer, not a rename.
Keeping the namespaces means upstream merges from `skoruba/main` remain possible.
The mechanical rename is a separate, deliberate step — do not start it piecemeal.

- File-scoped namespaces in newer files (`EntityFramework.Admin*`), block-scoped in
  older ones. Match the file.
- Primary constructors where the surrounding project already uses them
  (`ConfigurationRulesRepository<TDbContext>(TDbContext dbContext)`); explicit
  constructors elsewhere. Do not convert existing code either way.
- Repositories are generic over the DbContext:
  `ClientRepository<TDbContext> where TDbContext : DbContext, IAdminConfigurationDbContext`.
  New ones follow suit so they can be registered against any host's context.
- Services take their dependencies through the constructor and are registered in
  `AdminServicesExtensions`. A service that is not registered there does not exist.
- Async all the way down; suffix with `Async`. Return `Task<T>` directly when there
  is nothing to await after the call.
- `ArgumentNullException.ThrowIfNull(x)` for public entry points.

## Comments

Write the **why**, never the what. The reader can see that a filter is being added;
they cannot see that it exists because child tables are reachable by primary key.

```csharp
// No foreign key to Projects: that table lives in AdminConfigurationDbContext
// and may be pointed at a different database.
```

Avoid comments that restate the next line, changelog comments ("added X"), and
commented-out code. XML doc comments on public interfaces and on anything whose
contract is not obvious from the signature — especially the tenancy types, where
the default-off behaviour is genuinely surprising.

## Errors and exceptions

- `UserFriendlyViewException` → 400, for validation the caller can fix.
- `UserFriendlyErrorPageException` → 400, for "this thing does not exist".
- `TenantAccessDeniedException` → 403, for a member whose role is too low.
- Return **404** — not 403 — for a tenant the caller cannot see. Distinguishing the
  two lets anyone enumerate organizations.

All three are mapped in `ControllerExceptionFilterAttribute`. Add the mapping there
rather than catching in controllers.

## Controllers

```csharp
[Route("api/[controller]")]
[ApiController]
[ProjectScoped]                                        // if tenant-scoped
[TypeFilter(typeof(ControllerExceptionFilterAttribute))]
[Produces("application/json", "application/problem+json")]
[Authorize(Policy = AuthorizationConsts.TenantPolicy)]
```

Route templates stay `api/[controller]` in source — `TenantRouteConvention`
rewrites them. Never hand-write the tenant segments into a route.

Any controller change regenerates the TypeScript client; see
`.claude/skills/api-client-regen/SKILL.md`.

## TypeScript / React

- Function components, hooks for data access, TanStack Query for server state.
- Services in `src/services/*.ts` wrap the **generated** client. Never call `fetch`
  against the API directly — the generated client is the contract.
- Query keys go in `QueryKeys.ts`. A new query without a key there will not
  invalidate correctly.
- Tailwind + shadcn/ui primitives from `components/ui`. Use the existing `Page`,
  `Card`, `Button`, `Input` wrappers rather than raw markup.
- User-facing strings go through `t("Key", "English default")`. The default is what
  ships until the key is translated, so write it properly.
- Never edit `TypescriptClient/src/client.ts` — it is regenerated on every Debug
  build of the Admin API and your edit will vanish.

## Configuration

- New configuration is a bound options class in `Shared.Configuration`, with a
  `SectionName` const and neutral defaults on every property.
- Defaults must be safe for a deployment that has not configured anything.
  `BrandingConfiguration` is the model: every field has a fallback, and consumers
  fall back per field rather than wholesale.

## Commits

Conventional Commits, plus the ADO Task reference the hook requires:

```
fix(tenancy): filter ApiScopeProperty by owning project   #4102
```

Types in use: `feat`, `fix`, `refactor`, `test`, `docs`, `chore`, `build`.
Branches: `<type>/<requirementId>-<slug>`.

## What will get a change sent back

- A tenancy change with no negative test.
- A migration for one provider but not the other.
- `IgnoreQueryFilters` outside `ProjectResourceRepository`.
- A controller reading tenant ids from the request body.
- Hand-edited generated code.
- A commit with no work-item reference (the hook blocks it before review).
