# Domain

What the domain entities are and what they guarantee, and how accounts and profiles work.

Contents:
- Entity rules
- Login
- Profiles

Login and Profiles are decisions, with a Decision, a Why and a To Decide section. Edit them in place when they change.

## Entity rules

The rules of the domain entities: what each field must satisfy and what an entity guarantees. Each rule is stated once here, with where it is enforced. For how validation is layered (DTO, entity, service), see Validation and mapping in `api.md`. For the table and column mapping, see the entity configurations in `Wane.Infrastructure`.

### Where a rule is enforced

- **Entity:** rules about the entity's own fields. They hold wherever the data comes from. A violation throws the standard argument exceptions (`ArgumentException` and its subtypes).
- **Request DTO:** the same rules, so the client gets a 400 with a field error. A DTO reuses the definition from Domain, so the two cannot disagree.
- **Database:** length limits, required columns and unique indexes, as the last line of defence.
- **Service:** only rules that need stored data, such as a username already being taken.

`User` and `Profile` enforce their rules with a constructor and one method per change. The other entities keep plain setters until they have rules worth protecting.

### User

- **Username:** 3 to 14 characters, only letters (a-z, A-Z) and digits (0-9). Whitespace and any other character are rejected. Unique. The column allows up to 100 characters, so the limit can be raised without a migration.
- **Password:** stored only as a hash, never as plain text. The entity receives the hash, so it only checks that the value is not blank and has at most 256 characters, the size of the column (`PasswordHashMaxLength`). The plain password is checked before hashing, with `User.ValidatePassword`, which the service calls on create and on edit: it must not be blank and must have 8 to 128 characters (`PasswordMinLength` and `PasswordMaxLength`). The maximum is there because the cost of hashing grows with the input. The request DTO will use the same constants, so the numbers live in one place. The password has no character rule, so spaces are allowed in it.
- **Single login:** an instance has at most one user. Creating a second one is refused with a conflict. See Login, below, for how this is enforced.
- **Timestamps:** `CreatedAt` is set on creation and stays the same. `UpdatedAt` is empty on a new user and is set on every change, both in UTC.
- **Deletion:** a user with profiles cannot be deleted.

### Profile

- **Name:** required, unique, up to 100 characters.
- **Code:** optional, up to 4 characters.
- **Owner:** belongs to one user. A profile with playlists cannot be deleted.

### Track

- **Title:** required, unique, up to 100 characters.
- **Genre:** required, up to 100 characters.
- **Artist:** optional, up to 100 characters.
- **Year:** a 16-bit integer. No range is enforced yet.

### TrackFile

- **Storage key:** required, unique, up to 200 characters. Locates the file in storage.
- **Format:** required, up to 5 characters.
- **Owner:** belongs to one track.

### Playlist

- **Name:** required, up to 100 characters.
- **Owner:** belongs to one profile.

### PlaylistTrack

- Places one track in one playlist. Neither the playlist nor the track can be deleted while an entry references it.

### To Decide

- Whether usernames are case-sensitive (`Anna` and `anna` as two users) or compared without case. This also decides the database unique index.
- The valid range of `Track.Year`.
- Whether `Profile` and `Playlist` names get a minimum length or a character rule.

## Login

### Decision

An instance has one login: a username and password. On the first start, if no login exists, Wane creates it from the env variables `WANE_USERNAME` and `WANE_PASSWORD`. If no password is given, Wane generates one and prints it once in the logs.

The first-start code reads the two settings from the application's configuration, in one place in the Host. The names are flat keys, so the default providers supply them with no change to the configuration decision in `development.md`: from environment variables in Docker, and from user secrets in development. If no login exists and `WANE_USERNAME` is missing, startup fails with a message that names the variable. A password from the variables and a generated one go through the same password policy, so a generated password is always long enough to pass it.

The format of the username is a rule of the `User` entity, described in Entity rules, above.

The rule that only one login can exist is enforced twice:
- **The service.** Creating a user first checks whether any user exists, and throws a conflict if so. This gives a clear message in the normal case.
- **The database.** The `users` table has a hidden `SingleLogin` column, defined only in the entity configuration and not a property of `User`. The database gives it the same default value in every row, and a unique index on it allows only one row. The service check alone is not enough, because two requests (or two instances) can both see an empty table and both insert. The unit of work turns the unique violation of the second insert into the same conflict, so the client gets a 409 either way.

The password is stored hashed in the database. After the first start the database is the source of truth, the env variables are no longer used, and the password can be changed from the app.

After login, the API issues short-lived tokens validated by the ASP.NET Core JWT bearer middleware. Hashing uses the framework's `PasswordHasher`, with no custom cryptography. The login endpoint has rate limiting or lockout. Wane does not handle HTTPS itself and must run behind a reverse proxy with HTTPS.

### Why

Env variables only would leave a plaintext password in configuration and make it impossible to change from the app. A first-run setup screen would let whoever reaches the server first claim it. Using env variables or a generated password only on the first start avoids both.

The single login is enforced in the database too because a check in the service only looks before it acts, so it cannot stop two simultaneous creates. Only the database sees every write. A hidden column with a unique index keeps the rule in the entity configuration, with no raw SQL and no change to the `User` entity. The alternative, a unique index over a constant expression written by hand in a migration, is shorter but lives only in the migration file, which the model does not know about, and ties the rule to PostgreSQL syntax.

Startup fails when the username is missing because the login can only be created at first start, with no public registration, so an instance that starts without one would be unusable and nothing in the app could fix it. Stopping early with a clear message is easier to debug than a server that runs and rejects everyone.

### To Decide

- Token lifetime and whether refresh tokens are needed.
- Where the token signing key comes from (env variable, or generated on first start and stored).
- How streaming players that cannot send an `Authorization` header authenticate.
- Rate limit or lockout settings.
- Whether the login settings can also be read from files (a `_FILE` form such as `WANE_PASSWORD_FILE`), for Docker secrets. It is an option, not a planned feature. See Possible change: Docker secrets, in `development.md`.

## Profiles

### Decision

Wane is self-hosted: one deployment is one instance with a single login (see Login, above). Anyone who logs in can see all profiles, create profiles and manage the library.

A profile is a listener with a name and its own playlists, favourites and listening history. All profiles share the instance library. Profiles have no password. There is no public registration and no account types. "Artist" is metadata on tracks and albums, not an account.

### Why

Wane is deployed by individuals for their own music, so public accounts, artist uploaders and account types don't fit.

### To Decide

- Who can add music: only the instance login, or also profiles.
- Optional PIN per profile.
- Default storage for a home setup (local filesystem, with S3/MinIO optional).
- Update the proposal wording about user accounts and artists uploading.
