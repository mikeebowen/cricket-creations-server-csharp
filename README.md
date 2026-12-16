# cricket-creations-server-csharp
A server for a portfolio website written with C#/.Net

## Unit tests

The `CricketCreations.Tests` project uses xUnit and Moq. From the repository root:

```powershell
dotnet test CricketCreations.Tests\CricketCreations.Tests.csproj --configuration Release
```

These tests cover login and refresh-token rejection, successful login token
persistence, invalid password-reset codes, authenticated user IDs during updates,
Base64 validation, missing blog posts, and pagination boundaries. They mock
repositories and token generation; no database, application startup, or secrets
are required.

Use Release configuration to avoid the web project's Debug-only frontend
dependency installation target. These unit tests do not validate authentication
middleware, database queries, or migrations.

## Azure startup

The App Service runtime stack must be .NET 10, with `JWT_SECRET` and
`DB_CONNECTION_STRING` configured as environment variables in the deployed slot.
The SQL database must be reachable because startup applies EF Core migrations.

Seed values in `CricketCreationsDatabase/CricketCreationsContext.cs` must remain
deterministic and consistent with the migration snapshot. Random salts, generated
password hashes, or `DateTime.Now` in `HasData` cause EF Core to throw
`PendingModelChangesWarning` during startup, aborting the process (exit code 134).
For intentional model or seed changes, generate and review a migration instead of
suppressing this warning.
