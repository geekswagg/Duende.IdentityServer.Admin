# Multitenancy and white-labelling

This fork adds two things to the upstream admin UI: a configuration-driven
branding layer, and organization/project multitenancy over the IdentityServer
configuration store.

## The model

```
Organization  (tenant, e.g. "acme")
  ├── Members            users + a role: Owner > Admin > Member
  ├── Invitations        offered to an e-mail address, redeemed once
  └── Projects           (e.g. "production", "staging")
        └── owns  Clients, ApiResources, ApiScopes, IdentityResources
```

A **project** is the unit of isolation. Identity providers, signing keys, users,
roles and audit logs remain deployment-wide and are administered by platform
operators.

Users are a single pool. One person has one account and joins organizations
through membership rows, the way GitHub or Vercel work.

## How isolation is enforced

Ownership is a `ProjectId` column added to the four Duende configuration tables
as an EF **shadow property**. Those entities come from a NuGet package and
cannot carry the field themselves, and a real indexed column is something global
query filters can key on — unlike a join table, which every repository would
have to remember to join.

Three mechanisms work together, in
[`IdentityServerConfigurationDbContext`](../src/Skoruba.Duende.IdentityServer.Admin.EntityFramework.Shared/DbContexts/IdentityServerConfigurationDbContext.cs):

1. **Global query filters** on `Client`, `ApiResource`, `ApiScope` and
   `IdentityResource`, plus **matching filters on all seventeen child entities**
   (secrets, claims, redirect URIs, properties…). The child filters are not
   cosmetic: those tables are exposed as their own `DbSet`s and repositories look
   several of them up by primary key alone — `GetClientSecretAsync(id)` is the
   clearest case — so without them a caller in one project could read another
   project's client secret by guessing an integer.
2. **Stamping on save**: inserts inherit the current project, and updates are
   pinned back to it, so a tampered payload cannot move a client to another
   project.
3. **Route-level resolution** (`TenantResolutionFilter`), which refuses the
   request before the action runs when the caller is not a member.

### Unscoped by default

The filters engage only once something explicitly enters a project. This is
deliberate: the IdentityServer runtime shares this DbContext, and its token and
discovery endpoints must keep seeing every client. Migrations, seeding, and
platform operators who have not entered a project also run unfiltered.

`ITenantContext.IsScoped` is the switch. It is set per request by the resolution
filter and by nothing else.

## Routing

```
/o/{org}/p/{project}/clients          admin UI
/api/o/{org}/p/{project}/Clients      admin API
/api/o/{org}/projects                 organization-level
/api/organizations                    portal
```

Server-side, `TenantRouteConvention` **replaces** the route of any controller
marked `[ProjectScoped]` or `[OrganizationScoped]`. It does not add a second
route: leaving the unprefixed one in place would expose an unscoped, unfiltered
entry point to the same actions.

In the SPA the project screens are mounted under a router `basename` that
carries the tenant, which is why the existing pages and their `navigate("/clients")`
calls did not have to change. Switching project is a full document navigation —
required because the basename is fixed when the router is created, and useful
because it also drops any query cache from the previous project.

## Authorization

| Action | Required role |
| --- | --- |
| View organization, projects, members | Member |
| Create/update/delete projects | Admin |
| Update organization | Admin |
| Invite Member or Admin | Admin |
| Invite Owner, change roles, remove members | Owner |
| Delete organization | Owner |

Rules that are enforced rather than merely suggested:

- An organization can never lose its last owner.
- A project that still owns applications or resources cannot be deleted; the
  request is refused instead of cascading, because those clients may be issuing
  tokens to live traffic.
- Creating an organization writes the creator's Owner membership in the same
  `SaveChanges`, so an organization cannot exist that nobody can administer.
- An unknown organization and one the caller is not a member of both answer
  **404**. Answering 403 for the second would let anyone enumerate tenants.
- Invitation tokens are 256 bits of cryptographic randomness, stored only as a
  SHA-256 hash and returned exactly once. Redemption also checks that the
  signed-in user's e-mail matches the invited address, so a forwarded link
  cannot move access to someone else.

### Invitation flow

An Owner or Admin invites an address from the members screen. The response
carries the raw token once; the UI renders it as a ready-to-send link to
`/invitations/accept?token=...` and cannot show it again.

The accept page does **not** redeem on load. It shows which account is about to
redeem the invitation and waits for an explicit click, because the invitation is
bound to the address it was sent to and the user may need to sign in as someone
else first. It also stops link scanners and prefetchers from silently consuming
a single-use token.

Every failure — unknown, expired, revoked, already used, wrong account — returns
the same message, so a probe cannot tell them apart.

There is no e-mail delivery yet; the inviter sends the link themselves.

### Platform operators

The existing `AdministrationRole` from `AdminApiConfiguration` is reused as the
platform-operator role, so operators keep full access after tenancy is switched
on. They bypass membership checks but still work inside a project when they
enter one.

Tenant-facing controllers use the new `TenantPolicy` (authenticated + the admin
API scope) rather than requiring that role — membership decides what they can
reach, per request.

## Branding

`BrandingConfiguration` is bound from the `Branding` section of
`appsettings.json` and served anonymously from `GET /api/branding`, because the
shell needs it before sign-in.

```json
{
  "Branding": {
    "ProductName": "Contoso Identity",
    "ShortName": "Contoso",
    "CompanyName": "Contoso Ltd",
    "LogoUrl": "/logo.svg",
    "FaviconUrl": "/favicon.svg",
    "PrimaryColor": "#0b5fff",
    "SupportEmail": "support@contoso.com",
    "DocsUrl": "", "TermsUrl": "", "PrivacyUrl": "",
    "ShowPoweredBy": false
  }
}
```

This drives the sidebar name, logo, footer, browser tab title and favicon in the
admin UI, and the title, favicon, header logo, footer and accent colour in the
STS sign-in, consent and account screens.

`PrimaryColor` is applied as the `--brand-primary` custom property in both apps,
so a deployment can re-tint without a Tailwind rebuild.

Every field has a neutral default and falls back individually, so a partially
filled section still renders. The STS goes further and binds the section only
when it is present: a host without a `Branding` section keeps a null and its
views fall back to the older `AdminConfiguration.PageTitle` / `FaviconUri` /
`HomePageLogoUri`, leaving an unbranded deployment completely unaffected.

Namespaces and assembly names are still `Skoruba.*`. Only user-visible surfaces
are branded, which keeps merges from upstream possible; the mechanical rename is
a separate step.

## Database

Four migrations, for SQL Server and PostgreSQL:

| Context | Migration | Change |
| --- | --- | --- |
| `AdminConfigurationDbContext` | `Tenancy` | Organizations, Projects, OrganizationMemberships, OrganizationInvitations |
| `IdentityServerConfigurationDbContext` | `TenantOwnership` | nullable indexed `ProjectId` on Clients, ApiResources, ApiScopes, IdentityResources |

`ProjectId` is nullable and has no foreign key to `Projects`: that table lives in
a different DbContext which may point at another database. Existing rows migrate
with `ProjectId = NULL`, meaning unassigned — visible to platform operators and
to the IdentityServer runtime, and invisible inside any project until assigned.

Add migrations with the usual script:

```bash
pwsh build/add-migrations.ps1 -migration MyChange
```

## Verifying isolation

`TenantIsolationTests` asserts the negative cases, not just the happy path — a
filter that silently stops applying looks exactly like one that works, until
someone reads another tenant's data.

```bash
dotnet test tests/Skoruba.Duende.IdentityServer.Admin.UnitTests --filter "FullyQualifiedName~Tenancy"
```

## Regenerating the API client

The SPA now consumes the fork's own copy of the TypeScript client
(`package.json` points at `file:../Skoruba.Duende.IdentityServer.Admin.Api/TypescriptClient`)
rather than the published `@skoruba/...` package, which does not know about the
tenant routes. NSwag regenerates it on every Debug build of the Admin API; after
changing a controller:

```bash
cd src/Skoruba.Duende.IdentityServer.Admin.Api/TypescriptClient && npm run build
```
