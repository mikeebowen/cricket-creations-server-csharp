# Copilot instructions

## Scope and architecture

- Keep changes focused on the request. Preserve existing behavior unless a change
  is explicitly required, and update directly related documentation.
- Keep HTTP handling and request validation in `CricketCreations/Controllers`,
  business logic in `CricketCreations/Services`, persistence in
  `CricketCreationsRepository`, and EF Core entities and migrations in
  `CricketCreationsDatabase`.
- Keep API models, repository DTOs, and database entities distinct. Reuse existing
  AutoMapper profiles and conversion helpers rather than duplicating mappings.
- Use constructor injection and existing interfaces. Register new dependencies in
  `CricketCreations/Startup.cs` with lifetimes compatible with their dependencies;
  never capture a scoped DbContext in a singleton.
- Treat `CricketCreations/clientapp` as a separate Git submodule. Do not modify or
  update its revision unless the task requires frontend changes.

## C# standards

- Follow `.editorconfig` and the surrounding file's style: four-space indentation,
  braces on separate lines, block-scoped namespaces, PascalCase public members,
  camelCase parameters and locals, and underscore-prefixed private fields.
- Prefer clear, small methods and existing helpers over new abstractions. Avoid
  unrelated formatting, renames, dependency upgrades, or language modernization.
- Preserve type safety. Handle missing values explicitly rather than hiding them
  with casts, null-forgiving operators, or success-shaped fallback values.
- Use asynchronous APIs for database and other I/O work. Await tasks rather than
  blocking with `.Result` or `.Wait()`; pass cancellation tokens where supported.
  Do not rename existing async methods solely to add an `Async` suffix.
- Keep EF queries server-side until materialization. Apply filters, ordering, and
  pagination before loading results; avoid unbounded reads and N+1 queries.
- Preserve routes, HTTP status codes, validation behavior, and `ResponseBody<T>`
  envelopes unless the task intentionally changes the API contract.
- Use the existing `ILoggerService` error-response pattern at controller
  boundaries. Do not swallow exceptions or expose stack traces, credentials,
  tokens, or connection strings in responses or logs.
- Keep secrets out of source and fixtures. Use environment configuration for
  `JWT_SECRET` and `DB_CONNECTION_STRING`.
- Generate and review EF migrations for intentional schema or seed changes.
  Keep `HasData` values deterministic and consistent with the model snapshot;
  never suppress pending-model-change warnings to bypass a mismatch. Startup
  applies migrations, so review their deployment impact.
- Add comments only to explain non-obvious intent or constraints.

## Testing expectations

- For code changes, build from the repository root with
  `dotnet build CricketCreations.sln --configuration Release`, matching CI.
  Use the SDK configured by the repository and deployment workflow.
- Unit tests live in `CricketCreations.Tests` and use xUnit with Moq. Run them with
  `dotnet test CricketCreations.Tests/CricketCreations.Tests.csproj --configuration Release`.
  Do not describe a successful build or an empty test run as passing behavioral tests.
- Run the CI coverage gate with the same command plus `-p:CollectCoverage=true`.
  It requires 90% total line coverage for the `CricketCreations` .NET assembly
  only and excludes `clientapp` recursively. Do not exclude additional application
  code to satisfy the threshold. Coverage failures block deployment.
- When introducing or fixing behavior, add focused regression tests in an
  appropriate test project; reuse the framework if one exists by then. If adding
  test infrastructure is outside scope, explicitly report the gap and provide
  reproducible manual validation steps and results.
- Cover relevant success, invalid-input, not-found, authorization, ownership,
  pagination-boundary, and persistence-failure cases. Assert observable outcomes
  and response shapes, not private implementation details.
- Use isolated test data and a disposable database for integration tests. Never
  run tests or startup migrations against production or shared databases.
  SQL Server-specific query and constraint behavior requires a compatible
  relational test database, not just EF's in-memory provider.
- Run the smallest relevant test set first, then broader checks when warranted.
  Report commands, outcomes, and any unverified behavior or environment blockers.
  Documentation-only changes do not require a build or test run.

## Review priorities

1. **Correctness and compatibility:** changed behavior, edge cases, null handling,
   API response contracts, and regressions at directly affected call sites.
2. **Security:** authentication and resource ownership on reads and writes,
   unpublished/deleted content visibility, input validation, password/token
   handling, and accidental disclosure of secrets or sensitive user data.
3. **Data integrity and deployment:** EF mappings, relationships, constraints,
   deterministic seeds, migration safety, and startup/configuration failures.
4. **Reliability and performance:** async correctness, dependency lifetimes,
   exception reporting, bounded queries, and unnecessary database round trips.
5. **Verification and maintainability:** meaningful regression coverage, accurate
   validation claims, consistency with existing patterns, and minimal scope.

Prioritize actionable bugs over style preferences. Explain each finding's impact
and location; distinguish verified issues from assumptions and unrelated debt.
