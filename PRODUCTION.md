# HealthNexus production configuration

## Database migrations

Deploy migrations explicitly before application startup:

```powershell
dotnet ef database update --project HealthNexus.Infrastructure --startup-project HealthNexus.Web.csproj
```

Startup migration is disabled by default. For controlled environments only, set
`Database__ApplyMigrationsOnStartup=true`. Startup migration is not a substitute for
tested, reviewed, rollback-aware migration deployment.

## Required configuration

- `ConnectionStrings__DefaultConnection`: SQL Server connection string.
- Use environment variables or a managed secret store; do not commit credentials.

## Health endpoints

- `/health/live`: process liveness.
- `/health/ready`: database readiness.

## Privacy protection

Application responses use no-store caching and restrictive security headers. Audit and
operational logs must not contain passwords, tokens, diagnoses, medical notes, or full
patient data. Access to health data remains constrained by Application and Web
authorization rules.
