# Centauri Identity

White-labelled fork of [Skoruba Duende IdentityServer Admin](https://github.com/skoruba/Duende.IdentityServer.Admin),
extended with organization/project multitenancy.

- **Repo:** `centauri.identity` — Azure DevOps, org `comwenga`, project `000`
- **Work items:** CMMI (`Epic → Feature → Requirement → Task`), area
  `000\Centauri Identity`
- **Stack:** .NET 10, Duende IdentityServer 7.4.7, EF Core 10, React 18 +
  TypeScript + Tailwind + shadcn/ui

## The one thing to know

This product's invariant is **tenant isolation**, enforced by EF Core global query
filters on a `ProjectId` shadow column. The failure mode is silent — a filter that
stops applying looks exactly like one that works, until one customer reads
another's client secret.

**Read `.claude/rules/tenancy.md` before touching** the EntityFramework projects,
the `UI.Api` controllers, or the SPA service layer.

## Architecture

```
Organization  ──<  Project  ──<  { Client, ApiResource, ApiScope, IdentityResource }
             └──<  OrganizationMembership   (Owner > Admin > Member)
             └──<  OrganizationInvitation
```

A **project** is the unit of isolation. Identity providers, signing keys, users,
roles, audit logs and configuration rules are **deployment-wide** — platform
operators only.

Isolation has three mechanisms, all in `IdentityServerConfigurationDbContext`:

1. Global query filters on the four owner entities **and all 17 children**.
2. `StampOwningProject()` on save — inserts inherit the project, updates are pinned.
3. `TenantResolutionFilter` — refuses the request before the action when the caller
   is not a member.

Filters are **off until a project scope is entered**. This is deliberate: the
IdentityServer runtime shares the DbContext and must see every client to issue
tokens.

Routes: `/o/{org}/p/{project}/...` in the UI,
`api/o/{org}/p/{project}/[controller]` in the API. `TenantRouteConvention`
*replaces* a scoped controller's route rather than adding one, so no unfiltered
entry point survives.

## Projects that matter

| Project | Role |
|---|---|
| `…Admin.Api` | Admin API host. **Regenerates the TS client on every Debug build.** |
| `…Admin` | Admin UI host (serves the SPA) |
| `…STS.Identity` | IdentityServer + Razor sign-in/consent screens |
| `…Admin.UI.Api` | Controllers, DTOs, tenancy filters and route convention |
| `…Admin.BusinessLogic` | Services incl. `TenancyService` (the authorization rules) |
| `…Admin.EntityFramework.Shared` | The DbContexts, incl. the tenant query filters |
| `…Admin.EntityFramework.Admin.Storage` | Tenancy entities and `ITenantContext` |
| `…EntityFramework.SqlServer` / `.PostgreSQL` | Migrations — **both** need updating |
| `…Admin.UI.Client` | React SPA |
| `…Admin.Api/TypescriptClient` | NSwag-generated API client (a real npm package) |

Seven DbContexts across two providers. Tenancy spans two of them: the tenancy
tables are in `AdminConfigurationDbContext`, the `ProjectId` column is in
`IdentityServerConfigurationDbContext`.

## Build & run

```bash
dotnet build Skoruba.Duende.IdentityServer.Admin.sln --configuration Release
dotnet test  tests/Skoruba.Duende.IdentityServer.Admin.UnitTests/Skoruba.Duende.IdentityServer.Admin.UnitTests.csproj

# SPA
cd src/Skoruba.Duende.IdentityServer.Admin.UI.Client && npx tsc --noEmit && npx vite build
```

Or `/verify` for the full sequence in fail-fast order.

**Gotchas that have already cost time:**

- The private `ForgeFusion.Core` NuGet feed is unreachable without auth. Its
  `NU1900` warnings are noise; if a *restore* fails, add
  `--source https://api.nuget.org/v3/index.json`.
- Any Debug build of `Admin.Api` rewrites `TypescriptClient/src/client.ts`. It has
  overwritten uncommitted hand edits before. Change the controller, not the client.
- The SPA depends on the local client via `file:` — not the published
  `@skoruba/...` package, which knows nothing about tenant routes.
- The PostgreSQL migration flow flips `ProviderType` in `appsettings.json`. Confirm
  it is restored to `SqlServer` afterwards.
- Pass multi-line arguments to `az` from **bash**, not PowerShell — PowerShell
  truncates them at the first newline.

## Delivery process (CMMI)

Every change traces need → code → build → deployment.

1. **Before coding** — ensure a `Requirement` (with acceptance criteria) and a
   `Task` exist. `/trace`, or the `work-item-trace` skill.
2. **Branch** — `<type>/<requirementId>-<slug>`.
3. **Commit** — reference the Task: `#<taskId>`. `.githooks/commit-msg` blocks
   commits without one.
4. **PR** — `Resolves #<reqId>`. The pipeline's traceability gate fails a PR that
   links no Requirement.
5. **Close** — only when the PR is merged and the build is linked.

Enable the hooks once per clone:

```bash
git config core.hooksPath .githooks
```

The CI gate only bites if `main` has a **Build Validation branch policy** — Azure
Repos ignores the YAML `pr:` trigger.

## Claude tooling in this repo

| Asset | Use it for |
|---|---|
| `.claude/rules/tenancy.md` | **The invariant.** Read before touching data access. |
| `.claude/rules/testing.md` | Test conventions; why isolation tests assert the negative |
| `.claude/rules/code-style.md` | House style, error mapping, commit format |
| `.claude/skills/work-item-trace` | CMMI traceability engine (audit / ensure / link / state) |
| `.claude/skills/tenant-isolation` | Procedure for adding tenant-scoped data safely |
| `.claude/skills/ef-migrations` | Dual-provider, seven-context migration workflow |
| `.claude/skills/api-client-regen` | The controller → NSwag → npm → SPA chain |
| `.claude/agents/work-item-tracer` | Autonomous traceability audit and backfill |
| `.claude/agents/tenant-isolation-auditor` | Read-only cross-tenant leak sweep |
| `/trace`, `/check-tenancy`, `/verify` | Everyday commands |

## Known gaps

- **No e-mail delivery for invitations** — the inviter sends the link manually.
- **No backfill tooling** for pre-tenancy rows. They migrate with
  `ProjectId = NULL`: visible to platform operators and the runtime, invisible
  inside any project. A populated database is not safe to cut over yet.
- **Nav still shows platform-only pages** (Users, Roles, Keys, Identity Providers,
  Persisted Grants, Audit Logs, Configuration Rules) to tenant members, who get 403.
- **Organization settings and project edit/delete screens** are not built; the APIs
  exist and are authorized.
- **PR !516 has no work items** — it was merged before the ADO project existed.
  Backfill debt for the `work-item-tracer` agent.
- Nothing has been run against a live database.

Full design notes: `docs/Multitenancy.md`.
