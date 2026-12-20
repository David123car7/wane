# API

The HTTP side of Wane: controllers and routes, how input is validated and mapped, how errors become responses, and how the API is documented.

Decisions in this file:
- Controllers and routes
- Validation and mapping
- Error handling
- API documentation

Each decision has a Decision, a Why and a To Decide section. Edit it in place when it changes.

## Controllers and routes

### Decision

The API uses controllers, not Minimal APIs. They live in `src/Wane.Api/Controllers/`, one per resource, and stay thin: they call an Application service and return the result, with no business logic and no EF Core types.

Routes are plain and have no version: `/api/<resource>`, with the resource name in lowercase and plural (for example `/api/profiles`).

### Why

Controllers give structure and conventions out of the box (attribute routing, `[ApiController]` behaviour, filters). The performance difference with Minimal APIs is small and won't show in the benchmarks, since the bottlenecks are storage and the database.

Wane is self-hosted and has no external clients yet, so versioning would add a convention to maintain with nothing to protect. It can be added when the first breaking change appears.

### To Decide

- When API versioning is added, and which style (URL, header or query string).

## Validation and mapping

### Decision

**Validation** has two layers:
- Domain invariants: entities refuse invalid state themselves (for example an empty playlist name), wherever the data comes from. `User` and `Profile` do this with a constructor that generates the id and checks the rules, private setters, and one method per change (for example changing the password hash or renaming a profile). Each method checks its rule, sets the value and updates `UpdatedAt`. The other entities keep plain setters until they have rules worth protecting. Services call these methods and never set the properties directly. The rules themselves are in `domain.md`.
- Request validation: data annotations (`[Required]`, `[StringLength]` and similar) on the DTOs. With `[ApiController]` on the controllers, invalid input becomes a 400 response with field errors automatically.

Rules that depend on stored data (for example a duplicate profile name) are business checks in the services and throw the matching exception, as described in Error handling, below.

**Mapping** between entities and DTOs is written by hand, as extension methods next to the DTOs in Application. For reads, repositories can project straight to DTOs in the query, which removes much of the mapping.

### Why

It is the lowest-ceremony option that works with controllers out of the box, with no extra dependencies. The project is small, and explicit mapping is checked by the compiler, fast and easy to follow.

Methods on the entity put each rule in one place, so no service can store an invalid username or name by forgetting a check, and the rules are tested as plain domain unit tests with no database. `User` and `Profile` are the entities with real rules. For entities that only hold descriptive data, a method that just assigns a value would be ceremony.

### Possible change: FluentValidation

If data annotations become too limited, validators could be written with FluentValidation, one per DTO in Application.
- Pros: expressive rules, testable on their own, kept separate from the DTOs.
- Cons: an extra dependency, more files, and validators must be invoked explicitly.

### Possible change: a mapping library

If hand-written mapping becomes too repetitive, a library could be used.
- Mapperly: generates the mapping code at compile time, with no runtime reflection. It is the preferred candidate.
- Mapster: free and fast, and can also generate code at build time.
- AutoMapper: reflection-based with a lot of hidden behaviour, and recent versions need a commercial license.

### To Decide

- When hand-written mapping is repetitive enough to adopt a library.
- When data annotations stop being enough and FluentValidation is added.

## Error handling

### Decision

The Application layer reports failures by throwing specific exceptions (not found, conflict, concurrency, unauthorized and forbidden, mapped to 404, 409, 409, 401 and 403). The concurrency exception is thrown by the unit of work when another request changed a row after it was read. A service can catch it and answer differently, as the refresh does with a 401, and when it is not caught it is a 409. One global exception handler in `Wane.Api` catches them and converts each to the right HTTP status code with a `ProblemDetails` response. An `ArgumentException` (including `ArgumentOutOfRangeException`) thrown by an entity rule, such as a username with a space or a password that is too short, becomes a 400 `ProblemDetails`, as a safety net behind the data annotations. Its message holds the rule and the length, never the value. Other unexpected exceptions become a 500 `ProblemDetails`. Controllers stay thin and do not catch exceptions.

Validation errors are not exceptions from the services: invalid input is rejected with a 400 and field errors by data annotations and `[ApiController]` before the service runs (see Validation and mapping, above). Rules that depend on stored data, such as a duplicate profile name, are conflicts. The forbidden exception (403) is thrown only when the code of a profile is missing or wrong, because the single login has full access to everything else. It is not a 401, because clients treat a 401 as an expired or invalid login and would log the user out over a wrong code. A validation exception is not defined, because nothing needs field errors from inside a service.

### Why

It is the simplest option that keeps controllers thin: the happy path stays clean and there is a single place that maps errors to HTTP, using the built-in ASP.NET Core mechanism. It is a solo project with a modest number of failure cases, so a Result type would add more ceremony than it is worth for now.

### Possible change: Result type

If exceptions turn out to hide too much, services could return a Result type (a value or an error) instead of throwing for expected failures, and controllers would map it to HTTP through a helper.
- Pros: failures are explicit in the method signatures and nothing is thrown for expected cases.
- Cons: more boilerplate, a custom type or a library dependency, and a change that touches every service.
- A hybrid is also possible: Result for expected business failures, exceptions only for unexpected problems.

### To Decide

- When to add a forbidden or a validation exception, if a case appears.
- Whether to switch to a Result type, and when.

## API documentation

### Decision

The HTTP API is documented with Scalar. The OpenAPI document is generated by ASP.NET Core itself (`Microsoft.AspNetCore.OpenApi`) from the controllers and DTOs, and Scalar renders it as an interactive page where endpoints can be read and tried.

Nothing is written by hand: the document comes from the code. Descriptions come from the XML documentation comments on the controllers and DTOs, and validation rules come from the data annotations on the DTOs (see Validation and mapping, above).

The OpenAPI and Scalar setup is registered by `Wane.Host`, the composition root (see `architecture.md`). The controllers in `Wane.Api` stay free of documentation tooling.

- **Exposure:** the OpenAPI document and the Scalar page are served only in the Development environment. In any other environment the routes do not exist.
- **Routes:** the defaults, `/openapi/v1.json` for the document and `/scalar/v1` for the page.
- **Authentication:** the document declares an HTTP bearer (JWT) security scheme and requires it on the whole document, so the page has an authorize button where the access token from `POST /auth/login` is pasted, and "Try it" then sends it. Public endpoints ignore the header. The two documentation routes are `[AllowAnonymous]`, because the fallback policy (see `authentication.md`) would otherwise ask for a token before the page can load.
- **XML comments:** `GenerateDocumentationFile` is on for `Wane.Host`, `Wane.Api`, `Wane.Application` and `Wane.Domain`, so the descriptions on the controllers and DTOs reach the document, and a public member without a comment gives a build warning.

### Why

Scalar is a modern interface for the OpenAPI document, actively maintained, and easy to wire into ASP.NET Core. The built-in OpenAPI generation means no extra generator package, and the spec cannot drift from the code, because it is produced from it. A frontend or any other client gets a contract to work from, which is what `proposal.md` asks for.

### Possible change: Swagger UI

Swagger UI could render the same OpenAPI document instead of Scalar.
- Pros: the best known option, with the most examples online.
- Cons: a dated interface, and it would need an extra package.

Because the document is generated separately from the interface, switching later only changes the UI registration in the Host.

### To Decide

- API versioning and how it affects the generated documents (see Controllers and routes, above).
