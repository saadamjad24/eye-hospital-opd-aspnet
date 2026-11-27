# Eye OPD API — ASP.NET Core + SQL Server
An AI-assisted starter prototype for a personal learning portfolio. Not affiliated with any hospital. Not a finished application, and not compiled or integration-tested in the generation environment. Use synthetic records only. Do not expose to the internet: authentication, authorization, privacy controls, audit logging and production hardening are not implemented.

## Run locally
Install .NET 10 SDK and SQL Server Developer/Express. Use a new disposable database. From PowerShell in this folder:
```powershell
$env:ConnectionStrings__Opd = 'Server=localhost;Database=EyeOpdDemo;Integrated Security=True;TrustServerCertificate=True'
dotnet restore
dotnet run --urls http://localhost:5070
```
Adapt server/instance and credentials to your local SQL Server. For local development only, TrustServerCertificate bypasses certificate validation; use proper TLS for deployment. Do not commit secrets. Update dependencies to supported patched releases before deployment. The prototype uses EnsureCreated for a disposable database rather than migrations.

## Manual acceptance tests
Use `requests.http` in an HTTP client or Postman; replace IDs and slot date with actual values. A duplicate doctor/slot should return 409, unknown patient 404, invalid input 400. Verify persistence after restart and cancel/rebook. Record observed results (do not claim these tests passed before running them).

## Data model
Patient (1) -> (many) Appointment; Appointment has a unique index on Doctor + SlotUtc. The simple model uses doctor names, not a separate doctor entity.

## Extend for a portfolio
Add doctor table, patient edit/search, queue dashboard, authentication and roles, database migrations, unit/integration tests, React interface, Playwright tests, screenshots and ER diagram. Document what you personally implemented and what was AI-assisted.

## Reference
Microsoft Learn: https://learn.microsoft.com/en-us/aspnet/core/tutorials/first-web-api
