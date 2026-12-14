# Development

How to run, configure and test Wane locally.

Contents:
- Run locally (requirements, database, application, migrations)
- Configuration
- Testing

Configuration and Testing are decisions, with a Decision, a Why and a To Decide section. Edit them in place when they change. For the structure of the code, see `architecture.md`.

## Run locally

### Requirements

- .NET 10 SDK
- Docker (for PostgreSQL)
- The `dotnet-ef` tool, pinned to the EF Core version used by the project:

```
dotnet tool install --global dotnet-ef --version 10.0.14
```

### Run the database

PostgreSQL runs in Docker Compose. Copy the example environment file and fill in the values:

```
cp deploy/.env.example deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

`deploy/.env` is not committed. The values in it are used by Docker Compose only.

### Configure the application

The application reads its configuration from `appsettings.json`, `appsettings.Development.json`, user secrets and environment variables (see Configuration, below). The database password is never stored in a JSON file. For local development, store it in user secrets on the Host project, using the same password as in `deploy/.env`:

```
dotnet user-secrets set "Database:Password" "<password>" --project src/Wane.Host
```

### Run the application

```
dotnet build
dotnet run --project src/Wane.Host
```

### Database migrations

The schema is managed with EF Core migrations. The migrations live in `Wane.Infrastructure`, and `Wane.Host` is the startup project, because it provides the configuration.

`dotnet ef` does not read the launch profiles and would run as Production, so the commands set the environment to Development.

Create a migration after changing an entity or its configuration (replace `<Name>`):

```
env ASPNETCORE_ENVIRONMENT=Development dotnet ef migrations add <Name> \
  --project src/Wane.Infrastructure \
  --startup-project src/Wane.Host \
  --output-dir Persistence/Migrations
```

Apply the pending migrations to the database:

```
env ASPNETCORE_ENVIRONMENT=Development dotnet ef database update \
  --project src/Wane.Infrastructure \
  --startup-project src/Wane.Host
```

Always read the generated migration before applying it. To undo the last migration, if it has not been applied yet:

```
dotnet ef migrations remove \
  --project src/Wane.Infrastructure \
  --startup-project src/Wane.Host
```

## Configuration

### Decision

Configuration is loaded once, by the host (`Wane.Host`), with the default ASP.NET Core providers and their default order: `appsettings.json`, `appsettings.{Environment}.json`, user secrets (Development only), environment variables, command-line arguments. No providers are added or reordered by hand.

Settings are read with the options pattern. Each concern has its own section (for example `Database`) bound to a typed options class. Each layer registers its own options in its own registration method (for example `AddInfrastructure`), which the Host calls and passes `IConfiguration` to. Options that only Infrastructure needs live in Infrastructure. Options that Application logic depends on live in Application. Domain has no configuration. Options are validated at startup, so a missing value stops the app with a clear message.

Where values live:
- `appsettings.json` and `appsettings.Development.json` are committed and hold only non-secret settings. Values that must be supplied per environment (database host, name, username) are empty in `appsettings.json`.
- Secrets (the database password, later the token signing key) are never in JSON files. In development they are stored with user secrets on the Host project. In deployment they are environment variables.
- Docker Compose reads `deploy/.env` and passes the values to the containers as environment variables (`Database__Password`, `Database__Host`, and so on). The `.env` file is not committed. `deploy/.env.example` is committed and lists every variable with placeholder values.

### Why

The default providers already give the right precedence for this setup: environment variables override the JSON files, so Docker can configure the app without changing any file. The options pattern replaces string keys scattered around the code with typed settings, keeps Application free of `IConfiguration`, and lets startup validation catch missing values early. The same `deploy/.env` drives Postgres and the API, so the password is written in one place. Each self-hosted instance keeps its own `.env`, which fits how Wane is deployed.

### Possible change: Docker secrets

Environment variables are visible with `docker inspect`. Secrets could instead be mounted as files and read with a `_FILE` convention (the Postgres image supports `POSTGRES_PASSWORD_FILE`; the API would need a small step or the key-per-file provider). The Login decision in `domain.md` already commits to the `_FILE` form for the login password.
- Pros: the value does not appear as an environment variable.
- Cons: extra code in the API and a slightly more complex Compose file.

### To Decide

- Whether to add `_FILE` / Docker secrets support, and for which secrets.
- Where the token signing key comes from (see Login in `domain.md`).
- Whether the database settings stay as separate parts (host, port, name, username, password) or become one connection string.
- Where shared options such as the token settings live, since both Api and the code that issues tokens need them.
- Whether `POSTGRES_DB` moves into `.env`, so the database name is defined in one place.

## Testing

### Decision

- Framework: xUnit. Assertions: xUnit's built-in ones (Shouldly is an option).
- Domain: plain unit tests of entities and invariants, no database.
- Application: unit tests of services with fake repositories, no database.
- Infrastructure: repository tests against a real PostgreSQL, started with Testcontainers.
- Api: integration tests of the full request flow (auth, validation, error mapping, status codes) with `WebApplicationFactory` against the same Testcontainers database.
- Test projects live in `tests/`: `Wane.Domain.Tests`, `Wane.Application.Tests` and `Wane.IntegrationTests` (repositories and API together).
- Tests run in CI on every pull request with `dotnet build` and `dotnet test`. The workflow is added once there are tests to run.

### Why

The Onion architecture lets the inner layers be tested without infrastructure. A real PostgreSQL is used for the layers that touch data, because stand-ins behave differently (constraints, GUID handling, SQL translation) and tests can pass while production fails. With specific repositories, simple in-memory fakes are easy to write and reuse.

### Possible change: other tools

- NUnit or MSTest instead of xUnit. There is no strong reason to switch, xUnit has the best ecosystem around ASP.NET Core.
- EF Core in-memory provider or SQLite instead of PostgreSQL. Faster and with no Docker needed, but they do not behave like PostgreSQL.
- A mocking library such as NSubstitute instead of, or alongside, hand-written fakes.
- FluentAssertions instead of the built-in assertions. Recent versions need a commercial license.
- Splitting `Wane.IntegrationTests` into one project per layer if it grows.

### To Decide

- Fakes only, or also a mocking library.
- Whether the CI test job becomes a required check in the ruleset.
- Whether architecture tests enforce the dependency rule (see Onion architecture and the projects in `architecture.md`).
