# /verify — full local verification

What CI will run, in the order that fails fastest.

```bash
# 1. Backend
dotnet build Skoruba.Duende.IdentityServer.Admin.sln --configuration Release

# 2. Tests (215 at last count: 208 inherited + 7 isolation)
dotnet test tests/Skoruba.Duende.IdentityServer.Admin.UnitTests/Skoruba.Duende.IdentityServer.Admin.UnitTests.csproj

# 3. Tenant isolation specifically
dotnet test tests/Skoruba.Duende.IdentityServer.Admin.UnitTests \
  --filter "FullyQualifiedName~Tenancy"

# 4. Generated API client (rebuild if any controller changed)
cd src/Skoruba.Duende.IdentityServer.Admin.Api/TypescriptClient && npm run build && cd -

# 5. SPA
cd src/Skoruba.Duende.IdentityServer.Admin.UI.Client
npx tsc --noEmit && npx vite build
```

## Notes
- The private `ForgeFusion.Core` NuGet feed is unreachable without auth; the
  `NU1900` warnings it produces are noise. If a **restore** fails on it, add
  `--source https://api.nuget.org/v3/index.json`.
- Any Debug build of `Admin.Api` regenerates `TypescriptClient/src/client.ts` via
  NSwag. A diff there after a controller change is expected, not accidental.
- `appsettings.json` in `Admin.Api` must end up with `"ProviderType": "SqlServer"`.
  The PostgreSQL migration flow flips it temporarily; confirm it was restored.
