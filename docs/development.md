# Development

How to run, configure and test Wane locally.

Contents:
- Run locally (requirements, database, application, migrations)
- Add a project (class libraries, test projects, executables)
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

The key that signs the login tokens is also a secret, and it is required: the application does not start without it. It needs at least 32 characters. This command, written for fish, generates a random one (64 characters) and stores it in user secrets:

```
dotnet user-secrets set "Token:SigningKey" (openssl rand -base64 48) --project src/Wane.Host
```

In bash or zsh, write the generator as `$(openssl rand -base64 48)`. The token lifetimes (`Token:AccessTokenMinutes` and `Token:RefreshTokenDays`) are not secret, so they are in `appsettings.json`. To check that the key is set, without printing the other secrets:

```
dotnet user-secrets list --project src/Wane.Host | grep Token
```

### Set the first login

An instance has one login, created at the first start (see `authentication.md`). Wane reads two settings for it:

- `WANE_USERNAME`: required when no login exists. 3 to 14 characters, only letters and digits. If it is missing, the application stops at startup with a message that names it.
- `WANE_PASSWORD`: optional. 8 to 128 characters. If it is missing, Wane generates one and prints it once in the log.

The settings are only read when no login exists. After the first start the login is in the database, and they are ignored.

For local development, store them in user secrets on the Host project, next to the database password:

```
dotnet user-secrets set "WANE_USERNAME" "<username>" --project src/Wane.Host
dotnet user-secrets set "WANE_PASSWORD" "<password>" --project src/Wane.Host
```

Or set them for a single run:

```
env WANE_USERNAME=<username> WANE_PASSWORD=<password> dotnet run --project src/Wane.Host
```

Remove a setting from the user secrets, for example to test the generated password:

```
dotnet user-secrets remove "WANE_PASSWORD" --project src/Wane.Host
```

The same command with `"WANE_USERNAME"` removes the username. A variable that is set in the shell is not removed this way, and it wins over the user secrets.

A `.env` file is not used for this when the application runs with `dotnet run`: only Docker Compose reads `deploy/.env`. When the Host runs in a container, set the same names in `deploy/.env` and pass them to the Host service as environment variables, and add them to `deploy/.env.example` with placeholder values.

### Run the application

```
dotnet build
dotnet run --project src/Wane.Host
```

The application needs the database to be running, the database password and the signing key in user secrets, and, on the first start, the login settings (see the sections above). It stops at startup with a message if one is missing.

### Run the tests

```
dotnet test
```

This runs every test project of the solution. To run one project, give its path, and to run a single test, filter by name:

```
dotnet test tests/Wane.Domain.Tests
dotnet test --filter "FullyQualifiedName~SetValidUsername"
```

The unit tests need neither the database nor any setting: they use no secrets and no running containers. The integration tests need Docker, and start their own PostgreSQL container, so they need no setting and do not touch the development database (see Testing, below).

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

## Add a project

Every command runs from the repository root. The solution file is `Wane.slnx`. Projects target `net10.0` with nullable reference types and implicit usings enabled, which the templates already set. After any of the steps below, run `dotnet build` and `dotnet test`.

The steps are the same for every kind of project:
1. Create it with `dotnet new`, with the name (`-n`) and the folder (`-o`).
2. Add it to the solution, in the `src` or `tests` solution folder.
3. Add the project references it needs.
4. Add the packages it needs.

Names follow `Wane.<Name>`. Source projects go in `src/`, and test projects in `tests/` with the suffix `.Tests`.

### Add a test project

The test frameworks are decided in Testing, below: xUnit for every test project. The template name is `xunit`. To see the templates installed on this machine:

```
dotnet new list xunit
```

Domain tests (`tests/Wane.Domain.Tests`), which need only Domain:

```
dotnet new xunit -n Wane.Domain.Tests -o tests/Wane.Domain.Tests
dotnet sln Wane.slnx add tests/Wane.Domain.Tests --solution-folder tests
dotnet add tests/Wane.Domain.Tests reference src/Wane.Domain
```

Application tests (`tests/Wane.Application.Tests`), which test the services with fake repositories:

```
dotnet new xunit -n Wane.Application.Tests -o tests/Wane.Application.Tests
dotnet sln Wane.slnx add tests/Wane.Application.Tests --solution-folder tests
dotnet add tests/Wane.Application.Tests reference src/Wane.Application src/Wane.Domain
```

Integration tests (`tests/Wane.IntegrationTests`), which cover the repositories and the API against a real PostgreSQL started with Testcontainers:

```
dotnet new xunit -n Wane.IntegrationTests -o tests/Wane.IntegrationTests
dotnet sln Wane.slnx add tests/Wane.IntegrationTests --solution-folder tests
dotnet add tests/Wane.IntegrationTests reference src/Wane.Host src/Wane.Infrastructure
dotnet add tests/Wane.IntegrationTests package Microsoft.AspNetCore.Mvc.Testing
dotnet add tests/Wane.IntegrationTests package Testcontainers.PostgreSql
```

Notes:
- A new test project contains a sample `UnitTest1.cs`. Delete it.
- `WebApplicationFactory` needs the Host's entry point to be visible to the test project. The Host's `Program.cs` ends with a `public partial class Program;` declaration for this.
- Run the tests with `dotnet test`, for the whole solution, or `dotnet test tests/Wane.Domain.Tests` for one project. To run a single test, filter by name: `dotnet test --filter "FullyQualifiedName~SetValidUsername"`.

### Add a source project

A class library, for a new layer or a shared piece. Example for a library called `Wane.Example`:

```
dotnet new classlib -n Wane.Example -o src/Wane.Example
dotnet sln Wane.slnx add src/Wane.Example --solution-folder src
dotnet add src/Wane.Example reference src/Wane.Domain
```

Delete the sample `Class1.cs` that the template creates. The projects an existing project may reference follow the dependency rule in Onion architecture and the projects (see `architecture.md`):

```
Host -> Api, Application, Infrastructure
Api -> Application -> Domain
Infrastructure -> Application, Domain
```

Domain references nothing. Never add a reference that points outward, such as Application to Infrastructure, because the compiler would then allow code that breaks the architecture.

### Add an executable

A project that runs, such as a second host (a transcoding worker is the example in the architecture decision). It references the layers it needs and wires them through their registration methods, like `Wane.Host` does.

```
dotnet new web -n Wane.Example -o src/Wane.Example          # a web application
dotnet new worker -n Wane.Example -o src/Wane.Example       # a background worker
dotnet sln Wane.slnx add src/Wane.Example --solution-folder src
dotnet add src/Wane.Example reference src/Wane.Application src/Wane.Infrastructure
dotnet run --project src/Wane.Example
```

### Packages and references

```
dotnet add <project> package <PackageName> --version <version>   # add a package
dotnet remove <project> package <PackageName>                    # remove a package
dotnet add <project> reference <other project>                   # add a project reference
dotnet remove <project> reference <other project>                # remove a project reference
dotnet list <project> package                                    # list the packages
dotnet list <project> reference                                  # list the project references
dotnet list package --vulnerable                                 # check for known vulnerabilities
dotnet sln Wane.slnx list                                        # list the projects in the solution
dotnet sln Wane.slnx remove <project>                            # remove a project from the solution
```

Keep the Microsoft packages of a project on the same patch version (for example all `10.0.16`). A mix makes NuGet report a package downgrade (`NU1605`) as an error. Before adding a package, check that the version has no known vulnerability with `dotnet list package --vulnerable`.

## Configuration

### Decision

Configuration is loaded once, by the host (`Wane.Host`), with the default ASP.NET Core providers and their default order: `appsettings.json`, `appsettings.{Environment}.json`, user secrets (Development only), environment variables, command-line arguments. No providers are added or reordered by hand.

Settings are read with the options pattern. Each concern has its own section (for example `Database`) bound to a typed options class. Each layer registers its own options in its own registration method (for example `AddInfrastructure`), which the Host calls and passes `IConfiguration` to. Options that only Infrastructure needs live in Infrastructure. Options that Application logic depends on live in Application. Domain has no configuration. Options are validated at startup, so a missing value stops the app with a clear message.

Where values live:
- `appsettings.json` and `appsettings.Development.json` are committed and hold only non-secret settings. Values that must be supplied per environment (database host, name, username) are empty in `appsettings.json`.
- Secrets (the database password and the token signing key) are never in JSON files. In development they are stored with user secrets on the Host project. In deployment they are environment variables.
- Docker Compose reads `deploy/.env` and passes the values to the containers as environment variables (`Database__Password`, `Database__Host`, and so on). The `.env` file is not committed. `deploy/.env.example` is committed and lists every variable with placeholder values.

### Why

The default providers already give the right precedence for this setup: environment variables override the JSON files, so Docker can configure the app without changing any file. The options pattern replaces string keys scattered around the code with typed settings, keeps Application free of `IConfiguration`, and lets startup validation catch missing values early. The same `deploy/.env` drives Postgres and the API, so the password is written in one place. Each self-hosted instance keeps its own `.env`, which fits how Wane is deployed.

### Possible change: Docker secrets

Environment variables are visible with `docker inspect`. Secrets could instead be mounted as files and read with a `_FILE` convention (the Postgres image supports `POSTGRES_PASSWORD_FILE`; the API would need a small step or the key-per-file provider). The first-start login settings do not support it for now. It is an option for them too, listed in the To Decide of The login in `authentication.md`, not a planned feature.
- Pros: the value does not appear as an environment variable.
- Cons: extra code in the API and a slightly more complex Compose file.

### To Decide

- Whether to add `_FILE` / Docker secrets support, and for which secrets.
- Whether the database settings stay as separate parts (host, port, name, username, password) or become one connection string.
- Whether `POSTGRES_DB` moves into `.env`, so the database name is defined in one place.

## Testing

### Decision

- Framework: xUnit. Assertions: xUnit's built-in ones (Shouldly is an option).
- Domain: plain unit tests of entities and invariants, no database.
- Application: unit tests of services with fake repositories, no database.
- Infrastructure: repository tests against a real PostgreSQL, started with Testcontainers.
- Api: integration tests of the full request flow (auth, validation, error mapping, status codes) with `WebApplicationFactory` against the same Testcontainers database.
- Setup of the integration tests: `WaneApiFactory` starts one `postgres:17` container for the whole run, applies the EF Core migrations, and gives the application its settings (database, a signing key, and the first login). The test classes share it through one xUnit collection (`IntegrationCollection`), so they run one after the other, because they share one database.
- Isolation: Respawn deletes the rows of every table before each test (`WaneApiFactory.ResetDatabase`), except `__EFMigrationsHistory` and `users`. The `users` table is kept because the login is created only when the application starts. A test that changes the login must put it back before it ends.
- Docker must be running to run the integration tests.
- Test projects live in `tests/`: `Wane.Domain.Tests`, `Wane.Application.Tests` and `Wane.IntegrationTests` (repositories and API together).
- Tests run in CI on every pull request with `dotnet build` and `dotnet test`. The workflow is added once there are tests to run.

### Why

The Onion architecture lets the inner layers be tested without infrastructure. A real PostgreSQL is used for the layers that touch data, because stand-ins behave differently (constraints, GUID handling, SQL translation) and tests can pass while production fails. Some rules only exist in the database, such as the unique index of the single login and the concurrency token of the refresh tokens, so only a real PostgreSQL can test them. With specific repositories, simple in-memory fakes are easy to write and reuse.

One container for the whole run, and not one per test, because starting PostgreSQL takes seconds. Sharing it means the data must be cleaned between tests, and Respawn does it by deleting the rows in an order that respects the foreign keys, with no hand-written list of tables. Recreating the database for each test would be slower. The `users` table is skipped because the seeder runs only at startup, so deleting the login would break every test after it. The cost is that a test that changes the login has to restore it.

The integration tests found a real bug the first time they ran: a value that broke an entity rule gave a 500 instead of a 400 (see Error handling in `api.md`). The unit tests of the services could not see it, because the mapping to a status code lives in the API.

### Possible change: other tools

- NUnit or MSTest instead of xUnit. There is no strong reason to switch, xUnit has the best ecosystem around ASP.NET Core.
- EF Core in-memory provider or SQLite instead of PostgreSQL. Faster and with no Docker needed, but they do not behave like PostgreSQL.
- A mocking library such as NSubstitute instead of, or alongside, hand-written fakes.
- FluentAssertions instead of the built-in assertions. Recent versions need a commercial license.
- Splitting `Wane.IntegrationTests` into one project per layer if it grows.
- Recreating the database from a template for each test, instead of Respawn, if the tests ever need the `users` table to be empty.

### To Decide

- How to test the 404 of `PATCH /user` when no login exists. The reset keeps the `users` table, so such a test has to clear it and put the login back.
- Fakes only, or also a mocking library.
- Whether the CI test job becomes a required check in the ruleset.
- Whether architecture tests enforce the dependency rule (see Onion architecture and the projects in `architecture.md`).
