# cricket-creations-server-csharp
A server for a portfolio website written with C#/.Net

## Unit tests

The `CricketCreations.Tests` project uses xUnit and Moq. From the repository root:

```powershell
dotnet test CricketCreations.Tests\CricketCreations.Tests.csproj --configuration Release
```

Tests cover controller response contracts and failure paths, service mappings,
authentication and token handling, validation, sitemap XML, startup registrations,
and isolated image-file persistence. Repository dependencies are mocked. Tests
that exercise JWT generation use test-only configuration; file-handling tests
use disposable temporary directories. No database or application secrets are
required, and startup migrations are not run.

Use Release configuration to avoid the web project's Debug-only frontend
dependency installation target. These unit tests do not validate authentication
middleware, database queries, or migrations.

## Code coverage

Run the same 90% line-coverage check used by CI:

```powershell
dotnet test CricketCreations.Tests\CricketCreations.Tests.csproj --configuration Release -p:CollectCoverage=true
```

Coverlet measures only the `CricketCreations` .NET assembly. It explicitly excludes
`clientapp` and every file below it. The test, repository, and database assemblies
are not included in the percentage; no other application source is excluded.
The coverage command does not build or test the frontend.

The command fails if total line coverage is below 90%. It writes a Cobertura
report to `CricketCreations.Tests/TestResults/coverage/coverage.cobertura.xml`.
Run the whole test project for this check: filtering to a subset of tests measures
only that run and can fail the threshold.

The `.NET code coverage` workflow checks pull requests and supports manual runs.
The deployment workflow calls the same coverage workflow before its build job,
so coverage failures block deployment. CI uploads the report as the
`dotnet-code-coverage` artifact, including when a below-threshold result fails
the check. To require the PR check before merging, configure it as a required
status check in GitHub branch protection or a ruleset.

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
