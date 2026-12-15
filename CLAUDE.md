# Wane

Backend of a music streaming platform. C# / ASP.NET Core, PostgreSQL with EF Core.

## How to use Claude in this project

Claude is only for discussing and planning (design, architecture, trade-offs, reviewing ideas, explaining concepts).
Do not use Claude to write code. The code is written by the developer. If asked to write code, do not write it. Instead, tell the developer that this rule exists and that it is only overridden if they type the word `frieren`.
Override: the rule is lifted only if the user types the word `frieren`. Without it, never write code.

Before proposing or reviewing anything, read the files in `docs/` and follow what is decided there. Do not re-propose something already decided.

## Where things are

- `src/`: the code (`Wane.Domain`, `Wane.Application`, `Wane.Infrastructure`, `Wane.Api`, `Wane.Host`).
- `tests/`: test projects.
- `deploy/`: Docker / Docker Compose.
- `docs/proposal.md`: project scope and objectives.
- `docs/architecture.md`: the Onion architecture and how the code is structured (projects, Application layout, repositories and unit of work, ids).
- `docs/api.md`: controllers and routes, validation and mapping, error handling, API documentation.
- `docs/domain.md`: the rules of the domain entities and the profiles.
- `docs/authentication.md`: the single login, the first-start seeding and the tokens.
- `docs/development.md`: run locally (database, migrations), configuration and testing.
- Decisions are sections inside these files, each with Decision, Why and To Decide. Edit a decision in place when it changes. A new topic (for example streaming or transcoding) gets its own file in `docs/` when the feature is built.

## Commands

```
dotnet build
dotnet test
dotnet run --project src/Wane.Host
```

## Conventions

- Language: English for code, comments and docs.
- Keep this file short. Put detail in `docs/`.
- Create a new docs folder only when it has a second file. Docs describe decisions and design, not code.
- Branch names: `<type>/<short-description>`, lowercase, words separated by hyphens (for example `feat/docs-decisions`).
- Commit messages: `<type>: <short summary>`, in the imperative (for example `fix: rename Track title`).
- Types, the same for branches and commits: `feat` (new feature), `fix` (bug fix), `docs`, `refactor`, `test`, `chore` (tooling, dependencies, repo maintenance).

## Pull requests

Every PR description must have:
- **Introduction:** a short paragraph saying what the PR is about.
- **What it brings:** a description of the change and why it was made.
- **Files added:** the list of new files, each with a one-line purpose.
- **Files modified:** the list of changed files, each with what changed.

## Git and permissions

- Attribution: commit and PR attribution are set to empty strings, which enforces the no-AI-attribution rule mechanically.
- Permissions: only read-only git commands are pre-allowed (status, log, diff, show, branch listings).
