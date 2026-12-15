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

Hashing uses the framework's `PasswordHasher`, with no custom cryptography. Wane does not handle HTTPS itself and must run behind a reverse proxy with HTTPS.

A login gives two tokens, both returned in the JSON body of the response, so any client can use them:
- **Access token:** a JWT, valid for 15 minutes, validated by the ASP.NET Core JWT bearer middleware. The client sends it on every request.
- **Refresh token:** valid for 30 days, used to get a new pair of tokens when the access token expires.

There are three routes: login (username and password), refresh (a refresh token) and logout (revokes a refresh token). A failed login gives the same 401 message whether the username or the password is wrong, so the response does not say which one it was.

The refresh token has these rules:
- It is an opaque random value of 32 bytes from the cryptographic generator, not a JWT.
- Only its SHA-256 hash is stored, in a `refresh_tokens` table, with the user, the creation and expiry times and whether it was revoked. The token itself is shown once and never stored.
- It rotates. Each refresh revokes the token that was used and issues a new one. If a revoked token is used again, it may have been stolen, so all the refresh tokens of the user are revoked.
- Changing the password revokes all the refresh tokens of the user.
- A user can have several at once, one for each device that is signed in.

The key that signs the access tokens comes from configuration, like the database password: user secrets in development, an environment variable in Docker. It is required, and must have at least 32 characters. If it is missing or shorter, the application stops at startup with a message that names the setting. The token settings (the key and the two lifetimes) are an options class defined in Application, bound and validated at startup in Infrastructure, because the code that issues tokens and the Api both need them.

The login and refresh routes are protected by ASP.NET Core's built-in rate limiter, per client address. There is no account lockout.

### Why

Env variables only would leave a plaintext password in configuration and make it impossible to change from the app. A first-run setup screen would let whoever reaches the server first claim it. Using env variables or a generated password only on the first start avoids both.

The single login is enforced in the database too because a check in the service only looks before it acts, so it cannot stop two simultaneous creates. Only the database sees every write. A hidden column with a unique index keeps the rule in the entity configuration, with no raw SQL and no change to the `User` entity. The alternative, a unique index over a constant expression written by hand in a migration, is shorter but lives only in the migration file, which the model does not know about, and ties the rule to PostgreSQL syntax.

Startup fails when the username is missing because the login can only be created at first start, with no public registration, so an instance that starts without one would be unusable and nothing in the app could fix it. Stopping early with a clear message is easier to debug than a server that runs and rejects everyone.

A short access token limits the damage of one that leaks: it stops working in 15 minutes. The refresh token keeps the owner signed in without a long-lived access token. A single long-lived token would be simpler, but a stolen one would stay valid for weeks and could not be revoked.

The refresh token is a random value and only its hash is stored, so a copy of the database does not give usable tokens. A high-entropy value does not need a slow hash like a password does, so SHA-256 is enough and allows a direct lookup. Rotation, with the revocation of all tokens when a revoked one is reused, turns a stolen token into something that is noticed and cut off, instead of a silent second session.

The signing key is in configuration, and not in the database, so a copy of the database does not give the key, and the operator controls when it changes. Generating it on every start would log everyone out at each restart. Failing at startup, as for the username, is better than running with a key that is missing or weak.

The rate limiter slows down guessing without touching the database. Account lockout is not used because the instance has a single login, so anyone could lock the owner out on purpose by failing on purpose.

The tokens are in the response body because there is no web client yet. A cookie only helps browsers.

### Possible change: refresh token in a cookie

When a web client exists, the refresh token could be set as an `HttpOnly` cookie instead of being returned in the body.
- Pros: scripts in the page cannot read it, which limits the damage of an injected script.
- Cons: it needs cookie settings (`Secure`, `SameSite`) and protection against cross-site requests on the refresh route, and it is no help to clients that are not browsers.

### To Decide

- How streaming players that cannot send an `Authorization` header authenticate.
- The numbers of the rate limit (attempts and window), and how Wane sees the client address behind a reverse proxy. Without forwarded headers and a list of trusted proxies, every client has the address of the proxy and shares one limit.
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
