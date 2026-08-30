---
name: api-client-regen
description: >
  Keep the generated TypeScript API client in step with the Admin API in Centauri
  Identity. Use after changing a controller route, action signature, or DTO, or
  when the SPA gets a 404 or a TypeScript error against the generated client.
  Triggers on "regenerate the API client", "nswag", "the SPA cannot find the
  endpoint", "client.ts is stale", "organizationSlug parameter", "added a
  controller".
---

# Regenerating the API client

The SPA does not call the API by hand. It calls a NSwag-generated TypeScript
client, and there is a build chain between a controller change and the SPA seeing
it. Miss a link and the symptom is a 404 or a type error a long way from the cause.

## The chain

```
UI.Api controller
   ↓  NSwag runs automatically on every Debug build of Admin.Api
TypescriptClient/src/client.ts          (generated — never hand-edit)
   ↓  npm run build   (tsc → dist/esm, dist/cjs, dist/types)
TypescriptClient/dist/
   ↓  file: dependency, symlinked into node_modules
UI.Client (SPA)
```

Two things about this are easy to get wrong:

**`client.ts` is generated on build.** The `NSwag` target in
`Skoruba.Duende.IdentityServer.Admin.Api.csproj` runs `BeforeTargets="AfterBuild"`
whenever `Configuration == Debug`. Any `dotnet build` of the Admin API rewrites it
— **including over uncommitted hand edits**. Never edit it; change the controller.

**The SPA uses this fork's client, not the published package.** `package.json`
points at `file:../Skoruba.Duende.IdentityServer.Admin.Api/TypescriptClient`. The
published `@skoruba/duende.identityserver.admin.api.client@3.0.0` knows nothing
about the tenant routes. If that dependency ever reverts to a version number, every
tenant-scoped call 404s.

## After changing a controller

```bash
# 1. Regenerate (any Debug build does it; this is the explicit form)
dotnet build src/Skoruba.Duende.IdentityServer.Admin.Api/Skoruba.Duende.IdentityServer.Admin.Api.csproj

# 2. Compile the client package
cd src/Skoruba.Duende.IdentityServer.Admin.Api/TypescriptClient
npm install          # first time only
npm run build

# 3. Type-check and build the SPA
cd ../../Skoruba.Duende.IdentityServer.Admin.UI.Client
npx tsc --noEmit
npx vite build
```

If the symlink is missing (`node_modules/@skoruba/...` is a real directory rather
than a link), re-run `npm install` in the SPA.

## Tenant route parameters

A controller marked `[ProjectScoped]` gets its route rewritten to
`api/o/{organizationSlug}/p/{projectSlug}/[controller]`, so NSwag generates two
extra **required** parameters — and their **position depends on the verb**:

```ts
get(searchText, page, pageSize, organizationSlug, projectSlug)   // trailing
post(organizationSlug, projectSlug, apiResourceApi)              // leading, body last
```

The generated code throws before building the URL if either is undefined, so there
is no way to fake it at the HTTP layer.

Service functions supply them from the address bar:

```ts
import { currentOrganizationSlug, currentProjectSlug } from "@/routing/TenantLocation";
```

This is safe because the tenant is fixed for a page load — switching project is a
full document navigation.

### Bulk-updating call sites

Newly scoped controllers mean every existing call needs the two arguments inserted
at the right index. There is a transform for this; write it as a script rather
than by hand, and make its "already migrated" check look for the **inserted
expression**, not the argument count — optional parameters are often omitted, so a
count comparison silently double-inserts:

```python
if ORG_EXPR in args or PROJECT_EXPR in args:
    continue            # already migrated
```

After any bulk edit, verify:

```bash
grep -n "currentOrganizationSlug().*currentOrganizationSlug()" src/.../services/*.ts   # must be empty
grep -n ", )" src/.../services/*.ts                                                     # trailing-comma artefacts
```

then re-run the transform — a correct one reports **0 changes** the second time.

## Which clients are tenant-scoped

Scoped: `ClientsClient`, `ApiResourcesClient`, `ApiScopesClient`,
`IdentityResourcesClient`, `ConfigurationIssuesClient`, `DashboardClient`.

Not scoped: `UsersClient`, `RolesClient`, `KeysClient`, `IdentityProvidersClient`,
`PersistedGrantsClient`, `LogsClient`, `ConfigurationRulesClient`, `InfoClient`,
`BrandingClient`.

Organization-level (`organizationSlug` only): `ProjectsClient`, `MembersClient`.
Unscoped tenancy: `OrganizationsClient`.

## Committing

`TypescriptClient/dist/` **is** checked in — it is the package's published output,
and the upstream repo tracks it. So a controller change legitimately produces a
diff in `src/client.ts` and in `dist/`. That is expected; do not gitignore it.
