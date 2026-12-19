# Architecture

How the code is structured: the Onion architecture and the decisions that follow from it. This document describes how the system is organised, how its parts relate to each other, and the reasoning behind the main structural decisions.

Decisions in this file:
- Onion architecture and the projects
- Application layer
- Repositories and the unit of work
- Ids
- Time

Each decision has a Decision, a Why and a To Decide section. Edit it in place when it changes.

## Background: Onion architecture

Onion Architecture is a way of organising an application into concentric layers, like the layers of an onion. It was introduced by Jeffrey Palermo in 2008 and is closely related to Clean Architecture and Hexagonal Architecture (ports and adapters). All of them share the same goal: keep the business logic at the centre of the application, independent of frameworks, databases and other technical details.

### The dependency rule

The main rule of the architecture is that **dependencies always point inward**. An inner layer knows nothing about the layers around it. Outer layers can depend on inner layers, but inner layers never depend on outer ones.

```
┌────────────────────────────────────────────────┐
│  Infrastructure / API (outer layer)            │
│  ┌──────────────────────────────────────────┐  │
│  │  Application (services, interfaces)      │  │
│  │  ┌────────────────────────────────────┐  │  │
│  │  │  Domain (entities, business rules) │  │  │
│  │  └────────────────────────────────────┘  │  │
│  └──────────────────────────────────────────┘  │
└────────────────────────────────────────────────┘

          Dependencies point inward  →  →  →
```

When an inner layer needs something from the outside, such as saving data or storing a file, it defines an **interface** and the outer layer provides the implementation. This is the Dependency Inversion Principle (the "D" in SOLID). The implementations are connected to the interfaces at application startup using dependency injection.

### The layers

**1. Domain (the core)**
The centre of the application. It contains the entities, value objects and business rules that describe the problem the system solves. It has no dependencies on any other layer or external library, so it can be understood and tested on its own.

**2. Application**
Surrounds the domain and contains the application's use cases. It holds the services that coordinate the work, the data transfer objects (DTOs), and the interfaces that describe what the application needs from the outside world (for example, access to data, file storage or caching). It depends only on the Domain layer.

**3. Infrastructure**
The outer layer that deals with technical details. It implements the interfaces defined in the Application layer: database access, file storage, caching, external tools and any other integration. This layer can be changed or replaced without affecting the layers inside it.

**4. Presentation / API**
The entry point of the system. It receives requests from clients, calls the Application layer and returns responses. It also contains the composition root, the place where dependency injection connects the interfaces to their implementations.

### Comparison with traditional layered architecture

In a traditional layered architecture (controller, service and repository), each layer depends on the one below it. The business logic therefore ends up depending on the data access layer and, indirectly, on the database technology.

In Onion Architecture the direction is inverted. The business logic sits in the centre and the data access layer depends on it, by implementing interfaces that the business logic defines. The familiar controller, service and repository concepts still exist, but they are arranged around the domain and not stacked on top of the database.

### Benefits

- **Independence from technology:** the core logic does not depend on a specific database, framework or external service, so these can be replaced with little effort.
- **Testability:** the Domain and Application layers can be tested without a database or other infrastructure, by replacing the interfaces with test doubles.
- **Maintainability:** each layer has a clear responsibility, which keeps the code organised and makes changes easier to isolate.
- **Flexibility:** different implementations of the same interface can be used in different environments, for example a lightweight setup for local development and a more scalable one for performance testing.

## Onion architecture and the projects

### Decision

Wane uses Onion Architecture. Dependencies point inward only:

```
Host -> Api, Application, Infrastructure
Api -> Application -> Domain
Infrastructure -> Application, Domain
```

- `src/Wane.Domain`: entities, value objects and business rules. No dependencies.
- `src/Wane.Application`: use cases, DTOs, and the interfaces for what it needs from outside (data, storage, cache).
- `src/Wane.Infrastructure`: implements those interfaces (EF Core, storage, cache and so on).
- `src/Wane.Api`: the HTTP layer (controllers, exception handler). A class library, not an executable. It does not reference Infrastructure.
- `src/Wane.Host`: the executable and composition root. It loads the configuration, wires each layer through its registration method (for example `AddInfrastructure`) and runs the web server.

Rules:
- Domain never references another project. Application never references Infrastructure. Api never references Infrastructure.
- Only Host references every layer.
- Define an interface in Application first, then implement it in Infrastructure.
- No raw SQL: use EF Core. Keep mapping in Fluent API configurations, not attributes on Domain entities.

### Why

The business logic stays at the centre, independent of the database, framework and external services. The inner layers can be tested without infrastructure, and technical details can be replaced without touching them.

A separate Host keeps Api as pure HTTP presentation: the compiler stops it from reaching Infrastructure. It also gives one place to wire everything, which a second executable (for example a transcoding worker) can reuse through the same registration methods.

### To Decide

- Whether architecture tests should enforce the dependency rule.

## Application layer

### Decision

`Wane.Application` is organized by feature, with a `Common` folder for what is shared across features:

```
Wane.Application/
├── Common/
│   ├── Abstractions/    IUnitOfWork
│   └── Exceptions/      NotFound, Conflict, Unauthorized
├── Profiles/
│   ├── Abstractions/    IProfileRepository, and the other interfaces the feature needs from outside
│   ├── Dtos/            request and response DTOs, and their mapping extension methods
│   └── ProfileService
├── Playlists/           same shape
├── Tracks/              same shape
└── DependencyInjection  AddApplication, called by Wane.Host
```

- Each feature holds its own DTOs, the interfaces it needs from outside (in `Abstractions/`) and its service. Repository interfaces are per aggregate (see Repositories and the unit of work, below): Profile, Track and Playlist. `PlaylistTrack` and `TrackFile` are reached through their parents and have no repository of their own.
- Services are concrete classes, with no interface. A service gets an interface only when something needs one.
- `Common` holds the unit of work (see below) and the exceptions that the global handler in `Wane.Api` maps to HTTP (see Error handling in `api.md`).
- `AddApplication` registers the services and is called by `Wane.Host`, the same way as `AddInfrastructure`.
- Application references Domain only. It has no reference to EF Core or ASP.NET Core. The one exception is the dependency injection abstractions package, needed by `AddApplication`.
- Folders are created when their feature is built, not in advance.

### Why

Organizing by feature keeps everything about a feature in one place, so adding one touches one folder, not one folder per kind of file. Concrete services are enough because they are tested directly with fake repositories (see Testing in `development.md`) and the controllers can depend on the class itself. An interface would add a file per service with nothing to gain.

### To Decide

- When a service needs an interface (for example to fake it in controller tests).
- When a feature grows enough to split its service into several, or into separate commands and queries.

## Repositories and the unit of work

### Decision

Data access uses specific repositories per aggregate (for example `IPlaylistRepository`), declared in Application and implemented in Infrastructure with EF Core. No generic `IRepository<T>`. EF Core types such as `IQueryable` never cross the interface. Read methods can return DTOs or projections.

Repositories never save. Their methods only record changes: `Add` for new entities and `Remove` for deletions. There is no `Update` method. To change an existing entity, the service gets it from the repository, calls a method on the entity (see Validation and mapping in `api.md`), and saves. The entity is tracked by the `DbContext`, so EF Core finds the change and writes only the columns that changed. For this to work, reads used for updates must return the entity itself, tracked, not a projection or a no-tracking query. Reads that only produce DTOs can be untracked.

Saving goes through a small unit-of-work abstraction, declared in Application and implemented in Infrastructure on top of the same `DbContext` the repositories use. The Application service calls it once, at the end of the use case, after all the rules and checks have passed. EF Core writes everything in that single call as one transaction, so a use case that changes several things (for example a track and its file) either saves all of them or none.

The unit of work starts with a single save method. Explicit transactions (begin, commit, roll back) are added only when a use case needs more than one save, or mixes in work outside the database.

### Why

Application cannot reference Infrastructure, so it needs an abstraction for data. Specific repositories keep EF Core out of Application, make services easy to test with fakes, handle the read-heavy catalog with projections, and allow a caching decorator later for Redis.

The service owns the use case boundary. A repository cannot know whether its call is the whole operation or one step of a larger one, so it must not decide when to save. Because nothing is written until the single save, there is no state where one change was stored and the next failed. In tests, the fake unit of work can record whether save was called, which checks that a failed rule saves nothing.

Leaving out `Update` keeps the repository small and avoids marking every column as modified. The cost is a rule that is not visible in the code: a read that returns a tracked entity. Each update use case should have a test that checks the change is saved.

### To Decide

- When a use case needs explicit transactions, and how the unit of work exposes them.
- When to split read methods into separate query interfaces.
- Whether to add an explicit `Update` method that does nothing in the EF Core implementation, if the tracked-entity rule proves easy to break.

## Ids

### Decision

Entities use time-ordered GUIDs (version 7) as primary keys. They are generated in the entity constructor with `Guid.CreateVersion7()` and stored as `uuid` in PostgreSQL. The database does not generate ids, and callers do not set them.

### Why

The Domain layer does not depend on the database, so an entity gets its identity when it is created, with no database round trip. The id is also known before the row is saved, which helps the upload flow (storing the audio file under the track id first). Compared with random GUIDs, version 7 values increase over time, so PostgreSQL indexes behave almost like integer keys, with few page splits. Ids in URLs are not guessable.

Generating the id in the constructor means an entity never exists with an empty id, which fits the rule that entities refuse invalid state themselves (see Validation and mapping in `api.md`).

## Time

### Decision

The current time always comes from the server, never from the request. Application services get it from the built-in `TimeProvider`, registered in dependency injection as `TimeProvider.System` and injected where needed. Services never call `DateTime.UtcNow` directly. All times are UTC.

A service reads the time once, at the start of the use case, and uses that single value for every check and every change in it. When an entity needs the time (to create itself, to check expiry, to revoke), the service passes it in as a parameter. The Domain layer does not read the clock.

In tests, `FakeTimeProvider` (package `Microsoft.Extensions.Time.Testing`) replaces the system one, so a test sets the time and moves it forward.

### Why

A client controls what it sends and can have a wrong clock, so a time from the request cannot be trusted for decisions such as token expiry. The server clock is the only trusted one.

A direct call to `DateTime.UtcNow` makes time rules impossible to test without waiting, for example that a refresh token is valid for 30 days or that an access token expires after 15 minutes. `TimeProvider` is part of .NET, so it needs no custom abstraction. Reading the time once per use case avoids two checks in the same request seeing different times. Passing the time into entities keeps Domain free of the clock and its methods deterministic.

### To Decide

- Whether the default values on entities (`CreatedAt` and `UpdatedAt`) move to constructor parameters, so no entity reads the clock itself. Today several entities in `Wane.Domain` call `DateTime.UtcNow` directly.
