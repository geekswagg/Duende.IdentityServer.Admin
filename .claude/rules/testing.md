# Testing rules

## Framework

- **xUnit** (`[Fact]`, `[Theory]`), **FluentAssertions** for assertions, **Moq**
  for external dependencies, **EF Core InMemory** for repository tests.
- Suites live under `tests/`. The one that matters most is
  `Skoruba.Duende.IdentityServer.Admin.UnitTests`.

## Repository tests

The established pattern builds the context through DI rather than `new`-ing it, so
the DbContext resolves the same way it does at run time:

```csharp
var services = new ServiceCollection();
services.AddSingleton(new ConfigurationStoreOptions());
services.AddSingleton(new OperationalStoreOptions());
services.AddDbContext<IdentityServerConfigurationDbContext>(b =>
    b.UseInMemoryDatabase(Guid.NewGuid().ToString()));
```

A fresh database name per test keeps them isolated. Use a **named, shared**
database only when a test needs several contexts over the same data — which is
exactly what the tenancy tests need.

## Tenancy tests: assert the negative

This is the rule that matters. Tenant isolation is enforced by EF query filters,
and a filter that stops applying looks identical to one that works — until it
leaks. So the test has to assert that the **other tenant's data is invisible**, not
that your own is visible.

```csharp
// Not this — proves nothing about isolation
var mine = await repositoryInA.GetClientAsync(myClientId);
mine.Should().NotBeNull();

// This
var theirs = await repositoryInA.GetClientAsync(clientIdFromProjectB);
theirs.Should().BeNull();
```

`TenantIsolationTests` covers, and must keep covering:

- a project cannot list another project's clients
- `GetClientAsync(id)` across projects returns null
- `GetClientSecretAsync(id)` across projects returns null — the child-table path
- an **unscoped** context still sees everything (the IdentityServer runtime path;
  if this breaks, token issuance breaks)
- an update cannot move a resource into another project
- ApiResources, ApiScopes and IdentityResources are filtered too

Adding a tenant-owned entity without a matching negative test is incomplete work,
even when the filters look right. The test is the control.

To drive scope in a test:

```csharp
var tenant = new TenantContext();
tenant.SetProject(orgId, "org", projectId, "project", null);
// register as ITenantContext before resolving the DbContext
```

## Naming

`Method_Scenario_Expected`, or a readable sentence for behavioural tests:
`A_Client_Secret_Cannot_Be_Read_By_Id_From_Another_Project`. Favour the sentence
where the test documents an invariant — it is what someone reads in a failure
report.

## What not to do

- Do not assert only that a method was called. Assert the outcome.
- Do not share state between tests via a fixed InMemory database name.
- Do not use `IgnoreQueryFilters()` in a test to "make the data show up" — that
  disables the thing under test.
- Do not add a test that passes with the filters removed. If it would, it is not
  testing isolation.

## Running

```bash
dotnet test tests/Skoruba.Duende.IdentityServer.Admin.UnitTests/Skoruba.Duende.IdentityServer.Admin.UnitTests.csproj
dotnet test tests/Skoruba.Duende.IdentityServer.Admin.UnitTests --filter "FullyQualifiedName~Tenancy"
```

If restore fails on the private `ForgeFusion.Core` feed, add
`--source https://api.nuget.org/v3/index.json`. The `NU1900` warnings from that
feed are noise.
