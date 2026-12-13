# Campus Insights API

ASP.NET Core 9 minimal API, Dapper over SQL Server (hand-written parameterized SQL only). Route root `/api/v1`.

## One-time setup (secrets never go in git)

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Database=CampusInsights;Integrated Security=true;TrustServerCertificate=true" --project server/CampusInsights.Api
dotnet user-secrets set "Jwt:SigningKey" "<at least 32 random characters>" --project server/CampusInsights.Api
```

Provision the database first (`db/README.md`). Demo sign-ins and the shared demo password are in `docs/demo-accounts.md`.

## Run and test

```powershell
dotnet run --project server/CampusInsights.Api        # https://localhost:7143, Swagger at /swagger in every environment
dotnet test server/CampusInsights.sln                 # no database needed
```

Optional live-database tests (set `CI_TEST_CONNECTION` to a connection string for a provisioned test database; without it they are skipped).

## Layout

`Auth/` sign-in, tokens, permissions · `Contracts/` DTOs (public GUIDs only) · `Data/` Dapper stores · `Domain/` errors, clock · `Endpoints/` route groups · `Metrics/` metric registry, status model, OCC calculator, occupancy store and service (Phase 3a; endpoints come in 3b) · `Services/` framework-free rules.
Scope is applied in SQL through `app.fnAllowedProperty`; an out-of-scope id returns 404.
