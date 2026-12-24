# Cricket Creations server

An ASP.NET Core backend for a portfolio website and blog. It provides APIs for
blog posts, editable pages, tags, user authentication, and image uploads, plus an
XML sitemap. The application can also serve the Vue frontend, which lives in a
separate Git submodule.

## Technology and project layout

The backend targets .NET 10 and uses Entity Framework Core with SQL Server,
JWT bearer authentication, AutoMapper, RockLib.Logging, and SendGrid for
password-reset email.

| Project or directory | Responsibility |
| --- | --- |
| [CricketCreations](./CricketCreations) | ASP.NET Core host, controllers, API models, services, and AutoMapper profiles. |
| [CricketCreationsRepository](./CricketCreationsRepository) | Data access, repository interfaces, and DTOs. |
| [CricketCreationsDatabase](./CricketCreationsDatabase) | EF Core context, database entities, seed data, and migrations. |
| [CricketCreations.Tests](./CricketCreations.Tests) | xUnit tests using Moq and Coverlet. |
| [CricketCreations/clientapp](https://github.com/mikeebowen/cricket-creations-client) | Vue frontend maintained in a separate repository. |

Requests generally flow from controllers through services to repositories and the
EF Core context. API models, repository DTOs, and database entities are separate
types. Dependency registration and the HTTP pipeline are configured in
[Startup.cs](./CricketCreations/Startup.cs).

## Prerequisites

- .NET 10 SDK for backend development, builds, and tests.
- A disposable local SQL Server database for running the application. SQL Server
  integration tests are optional and require an isolated SQL Server instance.
- Git, including submodule support if working with the frontend.
- Node.js and npm only for frontend development or publishing the complete app.
  The deployment workflow currently uses Node.js 18.x; consult the
  [frontend repository](https://github.com/mikeebowen/cricket-creations-client)
  for its setup and compatibility requirements.

Commands below use PowerShell and assume the repository root unless stated
otherwise.

## Getting started

### 1. Clone and build the backend

```powershell
git clone https://github.com/mikeebowen/cricket-creations-server-csharp.git
Set-Location cricket-creations-server-csharp
dotnet build CricketCreations.sln --configuration Release
```

The build restores NuGet dependencies automatically. Release builds and backend
tests do not require initializing or building `clientapp`. Debug builds can run
`npm install --legacy-peer-deps` when frontend dependencies are missing, so use
Release for backend-only work.

### 2. Configure a local environment

The application reads the settings below directly from environment variables.
Putting them only in `appsettings.json` or .NET user secrets does not satisfy
those direct lookups.

| Variable | Required for | Description |
| --- | --- | --- |
| `DB_CONNECTION_STRING` | Application startup | SQL Server connection string. Startup applies migrations to this database. |
| `JWT_SECRET` | Application startup and authentication | A strong, randomly generated signing secret, at least 32 ASCII bytes for HS256. Keep it stable for the intended token lifetime. |
| `TOKEN_EXPIRATION_IN_MINUTES` | Issuing access tokens | A positive numeric access-token lifetime in minutes, for example `15`. |
| `ASPNETCORE_ENVIRONMENT` | Environment-specific behavior | Use `Development` locally. Production enables HTTPS redirection. |
| `EMAIL_API_KEY` | Sending password-reset email | SendGrid API key. |
| `ADMIN_EMAIL` | Sending password-reset email | Sender email address configured with SendGrid. |
| `ADMIN_NAME` | Sending password-reset email | Sender display name. |
| `SITE_BASE` | Password-reset links | Frontend base URL used in reset emails, such as `http://localhost:8080`. |

For a local SQL Server instance using Windows authentication:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:DB_CONNECTION_STRING = "Server=localhost;Database=CricketCreationsLocal;Integrated Security=True;TrustServerCertificate=True"
$env:JWT_SECRET = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$env:TOKEN_EXPIRATION_IN_MINUTES = "15"
```

Adjust the connection string for your own local SQL Server instance and
authentication method. These assignments affect only the current shell and its
child processes. The example generates a new signing key each time it runs,
invalidating access tokens signed with the previous key.

Never commit real secrets or connection strings. Supply deployment values through
the hosting environment's secret/configuration settings.

> **Database safety:** starting the application runs EF Core migrations
> automatically. Use an isolated development database, not production or a shared
> database. The database account needs the permissions required by those migrations.

### 3. Run the API

Run from the web project directory so relative static-file, upload, and log paths
resolve beneath that project:

```powershell
Set-Location CricketCreations
dotnet run --configuration Release --no-launch-profile --urls http://localhost:5000
```

In another terminal, try a public API route:

```powershell
Invoke-RestMethod "http://localhost:5000/api/blogpost?page=1&count=10"
```

The API requires a reachable, configured database even when the frontend is not
initialized. Browser navigation to SPA routes additionally requires frontend
assets; an API-only build is not a complete website build.

### 4. Optional: initialize the frontend

From the repository root:

```powershell
git submodule update --init --recursive
```

Follow the frontend repository's instructions for its development server. The
backend does not currently start the Vue development server automatically.
Keep frontend changes and submodule revision updates intentional.

## API overview

Protected actions use an `Authorization: Bearer <access-token>` header. The table
summarizes the principal routes; request models and exact response behavior are
defined in the [controllers](./CricketCreations/Controllers) and
[API models](./CricketCreations/Models).

| Method | Route | Purpose |
| --- | --- | --- |
| `GET` | `/api/blogpost?page=1&count=10[&userId=42]` | Paginated blog posts; authenticated requests use the owner's listing path. |
| `GET` | `/api/blogpost/{id}` | A published, non-deleted blog post. |
| `POST`, `PATCH` | `/api/blogpost` | Create or update a post; bearer authentication required. |
| `DELETE` | `/api/blogpost/{id}` | Delete a post; bearer authentication required. |
| `GET` | `/api/page` or `/api/page/{id}` | Read pages. |
| `GET` | `/api/page/include-unpublished` | Authenticated user's page listing, including unpublished pages. |
| `POST`, `PATCH` | `/api/page` | Create or update a page; bearer authentication required. |
| `DELETE` | `/api/page/{id}` | Delete a page; bearer authentication required. |
| `GET` | `/api/tag?page=1&count=10[&userId=42]` or `/api/tag/{id}` | Read tags. |
| `GET` | `/api/tag/blogposts?page=1&count=10&tagName=dotnet` | Blog posts associated with a tag. |
| `POST`, `PATCH` | `/api/tag` | Create or update a tag using the authenticated user's ID. |
| `DELETE` | `/api/tag/{id}` | Delete a tag; bearer authentication required. |
| `GET`, `PATCH` | `/api/user/{id}` (`GET`) or `/api/user` (`PATCH`) | Read a user or update the authenticated user; bearer authentication required. |
| `POST` | `/api/user/authenticate` | Sign in with `userName` and `password`. |
| `POST` | `/api/user/refresh` | Exchange `id` and `refreshToken` for replacement tokens. |
| `POST` | `/api/user/password` | Update the authenticated user's password. |
| `DELETE` | `/api/user/logout` | Clear the authenticated user's refresh token. |
| `POST` | `/api/user/set-reset-code` | Request a password-reset code using `emailAddress`. |
| `POST` | `/api/user/validate-reset-code/{id}` | Validate a `resetCode` and return authentication details. After five failed attempts within a 15-minute window, further attempts return `429` with a `Retry-After` header until the window expires. |
| `POST` | `/api/image` | Upload a multipart form field named `file`; bearer authentication required. |
| Route | `/sitemap.xml` | XML sitemap of static routes and published, non-deleted pages and posts. |

Content endpoints commonly return a `ResponseBody<T>` envelope containing `type`,
`data`, and `meta.total`, with `id` where applicable. Authentication, image,
creation, and error responses are not all wrapped in that envelope; do not assume
one universal response shape.

Public user registration is commented out. The parameterless user `GET` and
user `DELETE /api/user/{id}` actions are placeholders, not user-management
features. There is no Swagger/OpenAPI UI configured.

## Tests

Run the backend tests:

```powershell
dotnet test CricketCreations.Tests\CricketCreations.Tests.csproj --configuration Release
```

Run only the blog-post controller tests:

```powershell
dotnet test CricketCreations.Tests\CricketCreations.Tests.csproj --configuration Release --filter "FullyQualifiedName~BlogPostController"
```

Most tests use mocked repository dependencies and require no database or application
secrets. The reset-code SQL Server integration tests are skipped unless
`CRICKET_TEST_SQL_SERVER` is set to an isolated SQL Server instance's data source.
They use Windows authentication, create and migrate a uniquely named disposable
database per test, and delete it afterwards. The test account must have database
creation and deletion permissions. Never point them at production or shared servers.

```powershell
$env:CRICKET_TEST_SQL_SERVER = '(localdb)\YourIsolatedInstance'
dotnet test CricketCreations.Tests\CricketCreations.Tests.csproj --configuration Release --filter "FullyQualifiedName~ResetCodeSqlServerTests"
```

These tests do not establish end-to-end authorization, general SQL Server query or
constraint behavior, or frontend behavior.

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

The [.NET code coverage workflow](./.github/workflows/code-coverage.yml) checks
pull requests and supports manual runs. It also runs the SQL Server integration
tests on an isolated Windows LocalDB instance and fails if they are skipped.
The deployment workflow waits for both jobs before building, so coverage or SQL
test failures block deployment. CI uploads the coverage report as the
`dotnet-code-coverage` artifact, including when a below-threshold result fails
the check.

The repository's `Required .NET tests` ruleset requires the GitHub Actions
`Tests and coverage` check to pass before a pull request can merge into the
default branch (`main`). Failing tests or coverage below 90% block that check.
The SQL Server integration job is a separate check; make it required in GitHub
settings if SQL test failures must also block pull request merges.
The existing administrator and other configured bypass permissions are retained.
The workflow must be pushed to GitHub for the required check to run; changes to
repository rulesets are managed in GitHub settings, not by committing this file.

## Database changes

Entities, migrations, and the model snapshot live in
[CricketCreationsDatabase](./CricketCreationsDatabase). Generate and review an EF
Core migration for intentional schema or seed changes, including its deployment
impact. Use tooling compatible with the project's EF Core 10 dependencies; the
web project's existing local tool manifest still pins `dotnet-ef` 6.0.2.

Seed values in
[CricketCreationsContext.cs](./CricketCreationsDatabase/CricketCreationsContext.cs)
must remain deterministic and consistent with the migration snapshot. Random
salts, generated password hashes, or `DateTime.Now` inside `HasData` can trigger
`PendingModelChangesWarning` during startup and abort the process. Do not suppress
that warning to bypass a model/snapshot mismatch.

## Publishing and Azure deployment

Publishing the web project installs and builds the frontend through its MSBuild
publish target. Unlike backend builds/tests, it requires the initialized
submodule, Node.js, and npm:

```powershell
git submodule update --init --recursive
dotnet publish CricketCreations\CricketCreations.csproj --configuration Release --output .\artifacts\publish
```

The publish target runs `npm install --legacy-peer-deps` and `npm run build`, then
copies frontend output into the published `wwwroot`.

The [Azure deployment workflow](./.github/workflows/azure-webapps-dotnet-core.yml)
runs only when a GitHub release is published, deploying the release's tagged
commit. Published prereleases also trigger deployment; draft releases, branch
pushes, tag pushes alone, and manual workflow dispatch do not. It gates on
coverage, builds the solution, initializes the frontend, publishes the web app,
and deploys to Azure App Service using the `AZURE_WEBAPP_PUBLISH_PROFILE` GitHub
secret. Update the workflow's app name and deployment settings for another host.

The App Service runtime stack must be .NET 10. Set the environment variables
listed above in the deployed slot, including `TOKEN_EXPIRATION_IN_MINUTES`.
SQL Server must be reachable and migration permissions available before startup.

Uploaded images are written beneath the process working directory's
`wwwroot/Images`; rolling logs are written beneath `logs`. Ensure those paths are
writable, and plan persistent storage and backups for uploads before relying on
them across deployments or scaled-out instances.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| Application fails at startup | Verify `JWT_SECRET`, the SQL connection string, database reachability, and migration permissions. |
| Token issuance fails | Set a sufficiently long `JWT_SECRET` and a valid positive `TOKEN_EXPIRATION_IN_MINUTES`. |
| EF reports pending model changes | Check deterministic seeds and generate/review a migration; do not suppress the warning. |
| Debug build unexpectedly installs npm dependencies | Use Release for backend-only work, or initialize and configure the frontend. |
| API works but browser routes fail | Initialize/build the frontend or run its development server separately. |
| Password-reset email fails | Check SendGrid credentials, the configured sender, and `SITE_BASE`. |
| Uploads or logging fail | Check the process working directory and write permissions. |

## Contributing and license

Follow the [Copilot/contributor guidance](./.github/copilot-instructions.md) for
architecture, C# conventions, verification, and review priorities. Keep changes
focused, add regression tests for changed behavior, and run the Release build,
tests, and coverage gate before submitting a pull request.

This project is distributed under the [MIT License](./LICENSE).
