---
name: ef-migrations
description: >
  Add, review or roll back EF Core migrations in Centauri Identity, which carries
  seven DbContexts across two database providers (SQL Server and PostgreSQL). Use
  whenever a model change needs a migration, when a migration is missing for one
  provider, or when reviewing a migration before merge. Triggers on "add a
  migration", "update the database schema", "dotnet ef", "migration for
  PostgreSQL", "model snapshot", "the model has pending changes".
---

# EF Core migrations

Seven DbContexts, two providers. A migration added for one provider and not the
other is the most common way to break this repo, and it only surfaces at run time
on whichever provider was skipped.

## The layout

| DbContext | Migrations folder | Owns |
|---|---|---|
| `AdminIdentityDbContext` | `Migrations/Identity` | ASP.NET Identity |
| `AdminLogDbContext` | `Migrations/Logging` | Serilog sink |
| `AdminAuditLogDbContext` | `Migrations/AuditLogging` | audit trail |
| `IdentityServerConfigurationDbContext` | `Migrations/IdentityServerConfiguration` | Duende config **+ the `ProjectId` shadow column** |
| `IdentityServerPersistedGrantDbContext` | `Migrations/IdentityServerGrants` | grants, keys |
| `IdentityServerDataProtectionDbContext` | `Migrations/DataProtection` | DP keys |
| `AdminConfigurationDbContext` | `Migrations/AdminConfiguration` | configuration rules **+ the tenancy tables** |

Migration assemblies:
`src/Skoruba.Duende.IdentityServer.Admin.EntityFramework.SqlServer` and
`…EntityFramework.PostgreSQL`. The startup project is always
`src/Skoruba.Duende.IdentityServer.Admin.Api` — it owns the DI graph the design-time
factory needs.

**Tenancy lives in two contexts.** Organizations, Projects, memberships and
invitations are in `AdminConfigurationDbContext`; the `ProjectId` shadow column on
Clients/ApiResources/ApiScopes/IdentityResources is in
`IdentityServerConfigurationDbContext`. A tenancy change usually needs a migration
in **both**, for **both** providers — four in total.

## Adding a migration

The scripted path does every context for both providers:

```bash
pwsh build/add-migrations.ps1 -migration MyChange
```

Targeted — what you normally want, because it keeps the diff small:

```bash
cd src/Skoruba.Duende.IdentityServer.Admin.Api

# SQL Server (appsettings already has ProviderType = SqlServer)
dotnet ef migrations add MyChange -c AdminConfigurationDbContext \
  -o Migrations/AdminConfiguration \
  -p ../Skoruba.Duende.IdentityServer.Admin.EntityFramework.SqlServer/…SqlServer.csproj
```

For PostgreSQL the provider is read from `appsettings.json`, so it has to be
flipped and restored around the call:

```powershell
Copy-Item appsettings.json appsettings-backup.json
(Get-Content appsettings.json -Raw) -replace '"ProviderType".*', '"ProviderType": "PostgreSQL"' |
  Set-Content appsettings.json

dotnet ef migrations add MyChange -c AdminConfigurationDbContext `
  -o Migrations/AdminConfiguration `
  -p ..\Skoruba.Duende.IdentityServer.Admin.EntityFramework.PostgreSQL\…PostgreSQL.csproj

Remove-Item appsettings.json
Move-Item appsettings-backup.json appsettings.json
```

**Always confirm the restore.** A left-behind `ProviderType: PostgreSQL` sends the
next developer's SQL Server migration to the wrong provider:

```bash
grep -n "ProviderType" src/Skoruba.Duende.IdentityServer.Admin.Api/appsettings.json
```

## The warnings you will see, and which matter

`dotnet ef migrations add` against `IdentityServerConfigurationDbContext` prints a
long list of:

> Entity 'X' has a global query filter defined and is the required end of a
> relationship with the entity 'Y'.

For a **child of a tenant-owned entity that already has its own filter**, this is
expected and harmless. For a child that does **not** have a filter, it is a
finding — that table is readable across tenants by primary key. See
`.claude/rules/tenancy.md` §3.

## Reviewing a migration before merge

- Does it exist for **both** providers? `git status` should show a matched pair.
- Do the two model snapshots both update? A snapshot change with no migration, or
  the reverse, means the model and the migration chain have diverged.
- Is `Down()` real? A generated `Down()` that drops a column is fine; one that
  silently loses data needs a call-out in the PR.
- New tenant column: nullable, indexed, and **no** foreign key to `Projects` —
  that table lives in a different DbContext and possibly a different database.
- Any `HasData` seed change: does it collide with the `ConfigurationRuleSeedHelper`
  data already seeded into `AdminConfigurationDbContext`?

## Rolling back

```bash
pwsh build/rollback-migrations.ps1
# or, targeted
dotnet ef migrations remove -c <Context> -p <provider csproj>
```

Remove from **both** providers or the snapshots diverge.

## Applying

Migrations are applied at startup when `DatabaseMigrationsConfiguration` enables
it, and by `DbMigrationHelpers`. Nothing in this repo has been run against a live
database yet — treat the first apply as a real deployment step, not a formality,
and note that pre-tenancy rows arrive with `ProjectId = NULL` (invisible inside any
project until assigned).
