# Authentication

How an instance is protected: the single login, how it is created at the first start, and the tokens a client uses after logging in.

Contents:
- The login
- Tokens
- Signing key and rate limiting

Each one is a decision, with a Decision, a Why and a To Decide section. Edit them in place when they change. The rules of the `User` entity (username format, password policy) are in `domain.md`. How to set the first login is in `development.md`.

## The login

### Decision

An instance has one login: a username and password. On the first start, if no login exists, Wane creates it from the env variables `WANE_USERNAME` and `WANE_PASSWORD`. If no password is given, Wane generates one and prints it once in the logs.

The first-start code reads the two settings from the application's configuration, in one place in the Host. The names are flat keys, so the default providers supply them with no change to the configuration decision in `development.md`: from environment variables in Docker, and from user secrets in development. If no login exists and `WANE_USERNAME` is missing, startup fails with a message that names the variable. A password from the variables and a generated one go through the same password policy, so a generated password is always long enough to pass it.

The format of the username is a rule of the `User` entity, described in Entity rules in `domain.md`.

The rule that only one login can exist is enforced twice:
- **The service.** Creating a user first checks whether any user exists, and throws a conflict if so. This gives a clear message in the normal case.
- **The database.** The `users` table has a hidden `SingleLogin` column, defined only in the entity configuration and not a property of `User`. The database gives it the same default value in every row, and a unique index on it allows only one row. The service check alone is not enough, because two requests (or two instances) can both see an empty table and both insert. The unit of work turns the unique violation of the second insert into the same conflict, so the client gets a 409 either way.

The password is stored hashed in the database. After the first start the database is the source of truth, the env variables are no longer used, and the password can be changed from the app.

Hashing uses the framework's `PasswordHasher`, with no custom cryptography. Wane does not handle HTTPS itself and must run behind a reverse proxy with HTTPS.

### Why

Env variables only would leave a plaintext password in configuration and make it impossible to change from the app. A first-run setup screen would let whoever reaches the server first claim it. Using env variables or a generated password only on the first start avoids both.

The single login is enforced in the database too because a check in the service only looks before it acts, so it cannot stop two simultaneous creates. Only the database sees every write. A hidden column with a unique index keeps the rule in the entity configuration, with no raw SQL and no change to the `User` entity. The alternative, a unique index over a constant expression written by hand in a migration, is shorter but lives only in the migration file, which the model does not know about, and ties the rule to PostgreSQL syntax.

Startup fails when the username is missing because the login can only be created at first start, with no public registration, so an instance that starts without one would be unusable and nothing in the app could fix it. Stopping early with a clear message is easier to debug than a server that runs and rejects everyone.

### To Decide

- Whether the login settings can also be read from files (a `_FILE` form such as `WANE_PASSWORD_FILE`), for Docker secrets. It is an option, not a planned feature. See Possible change: Docker secrets, in `development.md`.

## Tokens

### Decision

A login gives two tokens, both returned in the JSON body of the response, so any client can use them:
- **Access token:** a JWT, valid for 15 minutes, validated by the ASP.NET Core JWT bearer middleware. The client sends it on every request.
- **Refresh token:** valid for 30 days, used to get a new pair of tokens when the access token expires.

There are three routes: login (username and password), refresh (a refresh token) and logout (revokes a refresh token). A failed login gives the same 401 message whether the username or the password is wrong, so the response does not say which one it was.

The refresh token has these rules:
- It is an opaque random value of 32 bytes from the cryptographic generator, not a JWT.
- Only its SHA-256 hash is stored, in a `refresh_tokens` table, with the creation and expiry times and whether it was revoked. The token itself is shown once and never stored. The table has no user, because the instance has a single login.
- Several can be valid at once, one for each device that is signed in.
- Changing the password revokes all the refresh tokens.

#### Refresh token rotation

A refresh token is used once. Every refresh issues a new refresh token and invalidates the one that was presented, so each device has exactly one valid refresh token at a time. This must be implemented, together with the reuse detection below. Rotation without reuse detection protects nothing.

- **Rotation.** A refresh request with a valid token revokes that token, and returns a new access token and a new refresh token. The new token gets a new 30 day expiry.
- **Reuse detection.** If a token that is already revoked is presented again, someone has probably copied it: the owner and the thief now hold the same token, and only one of them can have used it first. Wane revokes all the refresh tokens, which includes the newest one that is still valid, and answers 401. Everyone, the owner on every device and the thief, must log in again.
- **Expired token.** A token past its expiry is refused with a 401 and does not count as reuse, since it is what normally happens when a device is not used for a long time.
- **Logout** revokes the refresh token that is presented, which ends the session of that device.

For example: the owner logs in and gets token A. Later A is refreshed and the owner gets token B, so A is revoked. If a thief who copied A now presents it, A is already revoked, so every refresh token is revoked, B included, and both the thief and the owner are logged out. If instead the thief used the copy of A before the owner, the thief gets B, and when the owner presents A afterwards, the same happens. The theft is detected whichever of them comes first.

### Why

A short access token limits the damage of one that leaks: it stops working in 15 minutes. The refresh token keeps the owner signed in without a long-lived access token. A single long-lived token would be simpler, but a stolen one would stay valid for weeks and could not be revoked.

The refresh token is a random value and only its hash is stored, so a copy of the database does not give usable tokens. A high-entropy value does not need a slow hash like a password does, so SHA-256 is enough and allows a direct lookup. Rotation, with the revocation of all the tokens when a revoked one is reused, turns a stolen token into something that is noticed and cut off, instead of a silent second session. Without rotation, a copied refresh token would work for the full 30 days, and nothing on the server could tell the thief from the owner.

Reuse revokes all the tokens, with no user id and no token family, because the instance has a single login and a personal instance has few devices. The table stays small and the rule is one query. The cost is that a theft on one device also signs out the others, which is an acceptable price here. A password change revokes all the tokens for the same reason: the credentials themselves are in doubt.

The tokens are in the response body because there is no web client yet. A cookie only helps browsers.

### Possible change: refresh token in a cookie

When a web client exists, the refresh token could be set as an `HttpOnly` cookie instead of being returned in the body.
- Pros: scripts in the page cannot read it, which limits the damage of an injected script.
- Cons: it needs cookie settings (`Secure`, `SameSite`) and protection against cross-site requests on the refresh route, and it is no help to clients that are not browsers.

### Possible change: token families

If signing out every device on reuse becomes a problem, each login can start a family, a random id that every token of that login carries and passes on to the token that replaces it. Reuse then revokes only the family, and the other devices stay signed in. It needs a family id column and a query by family. It is not planned.

### To Decide

- How streaming players that cannot send an `Authorization` header authenticate.
- Whether a token that was just rotated gets a short grace period (a few seconds), in which presenting it again is not treated as theft. Without it, a client that repeats a refresh request because the response was lost, or two requests that refresh at the same time, look like reuse and log the user out.

## Signing key and rate limiting

### Decision

The key that signs the access tokens comes from configuration, like the database password: user secrets in development, an environment variable in Docker. It is required, and must have at least 32 characters. If it is missing or shorter, the application stops at startup with a message that names the setting. The token settings (the key and the two lifetimes) are an options class defined in Application, bound and validated at startup in Infrastructure, because the code that issues tokens and the Api both need them.

The login and refresh routes are protected by ASP.NET Core's built-in rate limiter, per client address. There is no account lockout.

### Why

The signing key is in configuration, and not in the database, so a copy of the database does not give the key, and the operator controls when it changes. Generating it on every start would log everyone out at each restart. Failing at startup, as for the username, is better than running with a key that is missing or weak.

The rate limiter slows down guessing without touching the database. Account lockout is not used because the instance has a single login, so anyone could lock the owner out on purpose by failing on purpose.

### To Decide

- The numbers of the rate limit (attempts and window), and how Wane sees the client address behind a reverse proxy. Without forwarded headers and a list of trusted proxies, every client has the address of the proxy and shares one limit.
