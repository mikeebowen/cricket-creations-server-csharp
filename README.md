# Cricket Creations server

An ASP.NET Core backend for a portfolio website and blog. It provides APIs for
blog posts, editable pages, tags, user authentication, and image uploads, plus an
XML sitemap. The Vue frontend lives in a separate repository and runs on its
own web server, which proxies backend requests.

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
| [cricket-creations-client](https://github.com/mikeebowen/cricket-creations-client) | Independently checked-out Vue frontend. |

Requests generally flow from controllers through services to repositories and the
EF Core context. API models, repository DTOs, and database entities are separate
types. Dependency registration and the HTTP pipeline are configured in
[Startup.cs](./CricketCreations/Startup.cs).

## Prerequisites

- .NET 10 SDK for backend development, builds, and tests.
- A disposable local SQL Server database for running the application. SQL Server
  integration tests are optional and require an isolated SQL Server instance.
- Git.
- Node.js and npm for building or developing the frontend. Consult the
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

The build restores NuGet dependencies automatically. Backend builds, tests, and
publishing do not require Node.js or a frontend checkout.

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
| `PUBLIC_SITE_ORIGIN` | API behind the Container Apps frontend proxy | Optional canonical HTTPS origin, for example `https://example.com`. See the Container Apps notes below before enabling it. |
| `TRUSTED_PROXY_ADDRESSES` | API behind trusted proxies | Comma-separated IP addresses or CIDR networks of the API's verified immediate proxies. Configure together with `PUBLIC_SITE_ORIGIN`. |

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

Run from the web project directory so relative upload and log paths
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
initialized. It does not serve the SPA; run the frontend server separately.

### 4. Build and serve the frontend

Clone the frontend repository separately. In a second terminal:

```powershell
git clone https://github.com/mikeebowen/cricket-creations-client.git
Set-Location cricket-creations-client
npm ci --legacy-peer-deps
npm run serve
```

Open `http://localhost:8080`. The Vue development server proxies `/api`,
`/Images/`, and `/sitemap.xml` to `http://localhost:5000`, preserving the
browser's host. Client-side routes fall back to `index.html`. Set `SITE_BASE`
to `http://localhost:8080` for locally generated password-reset links.
See the frontend README for build instructions. This development server is not
a production web server.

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

Publish the backend independently:

```powershell
dotnet publish CricketCreations\CricketCreations.csproj --configuration Release --output .\artifacts\publish
```

Build the frontend separately and deploy its `dist` directory to a separate web
server. Configure that server to return `index.html` for SPA routes and proxy
`/api`, `/Images/`, and `/sitemap.xml` to the backend. Preserve the public
frontend `Host` header so image URLs and sitemap links point to the frontend.
The backend's production HTTPS redirection requires an HTTPS upstream: terminate
TLS at the frontend server, proxy to the backend over HTTPS, and validate the
backend certificate. If the backend host requires a particular `Host` header,
configure it to accept the public frontend host before using this proxy setup.
Set `SITE_BASE` to the public frontend HTTPS origin for password-reset links.
The Vue development proxy is a local HTTP configuration, not a production TLS
configuration.

**Deployment transition:** provision and verify the separate frontend and its
proxy before deploying the API-only backend. Otherwise the existing site will no
longer serve frontend pages after deployment. The backend preserves uploaded
images under `/Images/`; it no longer serves SPA assets or route fallbacks.

The [Azure deployment workflow](./.github/workflows/azure-webapps-dotnet-core.yml)
runs only when a GitHub release is published, deploying the release's tagged
commit. Published prereleases also trigger deployment; draft releases, branch
pushes, tag pushes alone, and manual workflow dispatch do not. It gates on
coverage, builds and publishes the API, and deploys it to Azure App Service using
the `AZURE_WEBAPP_PUBLISH_PROFILE` GitHub secret. It does not build or deploy the
frontend. Update the workflow's app name and deployment settings for another host.

The App Service runtime stack must be .NET 10. Set the environment variables
listed above in the deployed slot, including `TOKEN_EXPIRATION_IN_MINUTES`.
SQL Server must be reachable and migration permissions available before startup.

Uploaded images are written beneath the process working directory's
`wwwroot/Images`; rolling logs are written beneath `logs`. Ensure those paths are
writable, and plan persistent storage and backups for uploads before relying on
them across deployments or scaled-out instances.

### Preparing for Azure Container Apps

The proposed topology is one Container Apps environment with a public frontend
app and an **internal-ingress-only** API app. The frontend image serves the Vue
build and proxies `/api`, `/Images/`, and `/sitemap.xml` to the API's internal
FQDN over HTTPS. Both apps can share the existing resource group; the existing
Azure SQL Database remains a separate resource. Kubernetes and a third repository
are not required. Container Apps infrastructure as code and deployment workflows
have not yet been created.

Build the API image from the backend repository root:

```powershell
docker build -t cricket-backend-local .
```

The image listens on port `8080`, runs as the .NET image's non-root user, and
uses `/app` as its working directory. Configure the API's Container Apps target
port as `8080` and its ingress as **internal**. The frontend image and its
required proxy settings are described in the frontend README.

Set `PUBLIC_SITE_ORIGIN` to the canonical apex HTTPS origin, without a path,
query, fragment, or credentials. It supplies the fixed host for generated links,
regardless of request headers, and sets the HTTPS redirect port. Set
`TRUSTED_PROXY_ADDRESSES` to a comma-separated list of the verified **immediate
proxy** IP addresses or CIDR networks reaching the API (for example
`192.0.2.10,2001:db8:1234::/64`; these are illustrative, not Azure addresses).
The API processes only the last `X-Forwarded-Proto` value from those peers,
before HTTPS redirection. It does not trust forwarded host or client-IP headers.
Both settings are required together; an unset or invalid proxy list causes
startup to fail. Do not enable `ASPNETCORE_FORWARDEDHEADERS_ENABLED`: its unrestricted
proxy configuration conflicts with this explicit trust configuration.

The frontend strips incoming `Forwarded`, `X-Forwarded-For`,
`X-Forwarded-Host`, and `X-Forwarded-Proto` headers and uses HTTPS to the API's
internal Container Apps ingress, which sets its own `X-Forwarded-Proto`. Verify
the actual API-side ingress peer addresses and the exclusivity of any trusted
network in the deployed environment before configuring them; do not guess an
Azure subnet or trust a network containing untrusted clients. Review the list
when networking changes. Keep API ingress **internal** and enforce HTTPS at the
public frontend ingress; the API-side forwarded scheme represents the
frontend-to-API hop, not independently the original browser connection. Do not
expose the API through an environment-level public route. Without either setting, existing request-scheme and host behavior is
unchanged, except that unrestricted automatic forwarded-header handling is
rejected.

Set `SITE_BASE` separately to the appropriate public origin for password-reset
emails. For staging, use a staging origin and do not send real users test emails.

Before deploying:

1. Copy the Azure SQL database for isolated testing, restrict access, and
   sanitize sensitive data and email addresses. Startup **automatically applies
   EF migrations**, including when starting a new replica or revision. Review
   migrations and rehearse them against the copy before connecting to production.
   The production SQL account needs appropriate migration permissions; coordinate
   schema compatibility and backups with the running App Service.
2. Verify SQL networking and firewall rules for the Container Apps environment;
   resource-group membership alone does not grant network access. Store
   `DB_CONNECTION_STRING`, `JWT_SECRET`, and `EMAIL_API_KEY` as Container Apps
   secrets or Key Vault references, never in images or source control. Configure
   the other variables in the table above. Keep the production JWT secret stable
   if existing sessions should survive the transition.
3. The current editor embeds its images in database content, but the API also
   retains a file-upload endpoint. Check the existing App Service's
   `wwwroot/Images`, stored content for `/Images/` references, and any external
   API consumers before deciding whether files must be copied. If that endpoint
   must remain durable, mount persistent shared storage at `/app/wwwroot/Images`,
   verify write permissions for the non-root user, back it up, and migrate any
   existing files. Container filesystems are ephemeral; no persistent mount is
   configured by the Dockerfile. Existing rolling logs under `/app/logs` are
   also ephemeral and are not automatically collected by Container Apps.
4. The password-reset queue is in memory. Restarts, scaling, and scale-to-zero
   can lose queued work; one minimum replica reduces idle shutdown but does not
   provide durability. Decide whether this is acceptable or replace it with a
   durable queue before relying on reset emails.
5. Test the public frontend and internal API together on the staging domain:
   client-side routes, sitemap URLs, login, reset email, content, and any image
   uploads. Use synthetic data, not the live database. Verify container logs,
   health probes, restart behavior, and backups.
6. Plan apex and `www` domain bindings, TLS certificates and Namecheap DNS
   records using the [Container Apps custom-domain instructions](https://learn.microsoft.com/en-us/azure/container-apps/custom-domains-managed-certificates).
   Test certificate validation and renewal; managed-certificate requirements can
   affect when DNS must change. The apex commonly uses an A record and `www` a
   CNAME plus domain-verification TXT records. Do not assume one IP change is
   sufficient for both names.
7. Before cutover, back up production, review schema compatibility with both
   app versions, and switch the tested API configuration from the isolated copy
   to production deliberately. The copy does not stay synchronized. Test using
   the production database only under an agreed change window; coordinate writes
   and rollback. Keep the old App Service until DNS, TLS, content and monitoring
   are verified, and ensure the old application can still use the migrated
   schema before counting on it as a rollback.

The frontend currently uses Vue 2, which is end-of-life, and its locked
dependencies report security advisories during image builds. Assess and address
the applicable production risks separately before exposing the new deployment.

#### Checking for file-based images

In the existing App Service, use the portal's **Advanced Tools** (Kudu) to
inspect the application's working directory and its `wwwroot/Images` folder.
The deployment layout can vary; do not delete or move files during inspection.
If the directory is absent, also check any configured mounts or older deployment
locations. Ask known API consumers whether they call `POST /api/image`.

To check the known content columns without returning their contents, an
authorized operator can run this read-only query on the isolated database copy:

```sql
SELECT 'Page.Content' AS Location, COUNT(*) AS MatchingRows
FROM dbo.Page
WHERE Content COLLATE Latin1_General_100_CI_AS LIKE N'%/images/%'
UNION ALL
SELECT 'BlogPost.Content', COUNT(*)
FROM dbo.BlogPost
WHERE Content COLLATE Latin1_General_100_CI_AS LIKE N'%/images/%'
UNION ALL
SELECT 'BlogPost.Image', COUNT(*)
FROM dbo.BlogPost
WHERE Image COLLATE Latin1_General_100_CI_AS LIKE N'%/images/%'
UNION ALL
SELECT 'User.Avatar', COUNT(*)
FROM dbo.[User]
WHERE Avatar COLLATE Latin1_General_100_CI_AS LIKE N'%/images/%';
```

Zero counts do not prove the upload endpoint is unused: external references,
different URL formats, and files created after the copy can be missed. Repeat
the relevant checks at cutover and retain backups.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| Application fails at startup | Verify `JWT_SECRET`, the SQL connection string, database reachability, and migration permissions. |
| Token issuance fails | Set a sufficiently long `JWT_SECRET` and a valid positive `TOKEN_EXPIRATION_IN_MINUTES`. |
| EF reports pending model changes | Check deterministic seeds and generate/review a migration; do not suppress the warning. |
| API works but browser routes fail | Build the frontend and check the separate server's SPA fallback and proxy configuration. |
| Password-reset email fails | Check SendGrid credentials, the configured sender, and `SITE_BASE`. |
| Uploads or logging fail | Check the process working directory and write permissions. |

## Contributing and license

Follow the [Copilot/contributor guidance](./.github/copilot-instructions.md) for
architecture, C# conventions, verification, and review priorities. Keep changes
focused, add regression tests for changed behavior, and run the Release build,
tests, and coverage gate before submitting a pull request.

This project is distributed under the [MIT License](./LICENSE).
