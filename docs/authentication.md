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

There are three routes, all `POST`, and each one takes its input as JSON in the request body, never in the URL:
- `POST /auth/login`: a username and a password. It returns the two tokens.
- `POST /auth/refresh`: a refresh token. It returns a new pair of tokens.
- `POST /auth/logout`: a refresh token, which it revokes.

All three are anonymous (`[AllowAnonymous]`). Login has no token yet. Refresh is called when the access token has already expired. Logout is anonymous too, because the refresh token it carries is the proof of ownership, and an expired access token must not stop a device from signing out. The health route is anonymous as well.

Every other endpoint needs a valid access token. This is set once, as the fallback authorization policy in the Host: it requires an authenticated user, and it applies to every endpoint that has no authorization attribute of its own. A route is open only if it is marked `[AllowAnonymous]`. A new endpoint without any attribute is protected.

The responses of these routes carry tokens, so they are never cached: `AuthController` has `[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]`, which makes every action in it send `Cache-Control: no-store`. A new action added to this controller gets the header without extra work.

A failed login gives the same 401 message whether the username or the password is wrong, so the response does not say which one it was.

The refresh token has these rules:
- It is an opaque random value of 32 bytes from the cryptographic generator, not a JWT.
- Only its SHA-256 hash is stored, in a `refresh_tokens` table, with the creation and expiry times and whether it was revoked. The token itself is shown once and never stored. The table has no user, because the instance has a single login.
- Several can be valid at once, one for each device that is signed in.
- Changing the password revokes all the refresh tokens.

A password change does not revoke access tokens. They are stateless and are checked only by signature and expiry, so one issued before the change stays valid until it expires, at most 15 minutes later. Because the refresh tokens are revoked, it cannot be renewed.

#### Refresh token rotation

A refresh token is used once. Every refresh issues a new refresh token and invalidates the one that was presented, so each device has exactly one valid refresh token at a time. This must be implemented, together with the reuse detection below. Rotation without reuse detection protects nothing.

- **Rotation.** A refresh request with a valid token revokes that token, and returns a new access token and a new refresh token. The new token gets a new 30 day expiry.
- **Reuse detection.** If a token that is already revoked is presented again, someone has probably copied it: the owner and the thief now hold the same token, and only one of them can have used it first. Wane revokes all the refresh tokens, which includes the newest one that is still valid, and answers 401. Everyone, the owner on every device and the thief, must log in again.
- **Expired token.** A token past its expiry is refused with a 401 and does not count as reuse, since it is what normally happens when a device is not used for a long time.
- **Simultaneous requests.** Two refresh requests with the same token can both read it as active before either one saves, and both would then rotate it, which leaves one device with two valid tokens. The `RefreshToken` table has a concurrency token (on PostgreSQL, the `xmin` system column, mapped as a row version). EF Core includes its old value in the `WHERE` clause of the update, so only the first save changes the row. The second save changes no row, EF Core throws a `DbUpdateConcurrencyException`, and the whole save is rolled back, including the new token it was about to insert. The service catches that exception and answers 401 with the same message as for an invalid refresh token.
- **Reuse racing with a refresh (a known limit).** The revoke-all that follows a reuse can conflict with a refresh that rotates one of the same tokens at the same moment. The conflict is caught like the one above and the answer is still 401, but the revoke-all is rolled back as a whole. The token issued by the other refresh was created after the list of active tokens was read, so it stays valid. Wane accepts this limit.
- **Logout** revokes the refresh token that is presented, which ends the session of that device.

For example: the owner logs in and gets token A. Later A is refreshed and the owner gets token B, so A is revoked. If a thief who copied A now presents it, A is already revoked, so every refresh token is revoked, B included, and both the thief and the owner are logged out. If instead the thief used the copy of A before the owner, the thief gets B, and when the owner presents A afterwards, the same happens. The theft is detected whichever of them comes first.

### Why

A short access token limits the damage of one that leaks: it stops working in 15 minutes. The refresh token keeps the owner signed in without a long-lived access token. A single long-lived token would be simpler, but a stolen one would stay valid for weeks and could not be revoked.

The refresh token is a random value and only its hash is stored, so a copy of the database does not give usable tokens. A high-entropy value does not need a slow hash like a password does, so SHA-256 is enough and allows a direct lookup. Rotation, with the revocation of all the tokens when a revoked one is reused, turns a stolen token into something that is noticed and cut off, instead of a silent second session. Without rotation, a copied refresh token would work for the full 30 days, and nothing on the server could tell the thief from the owner.

Reuse revokes all the tokens, with no user id and no token family, because the instance has a single login and a personal instance has few devices. The table stays small and the rule is one query. The cost is that a theft on one device also signs out the others, which is an acceptable price here. A password change revokes all the tokens for the same reason: the credentials themselves are in doubt.

Access tokens are not revoked on a password change because that would need a check against the database on every authenticated request, for example comparing the issue time of the token with the time of the last password change. That check would be paid by every request, including the audio streaming that comes later, and it would end the stateless validation that the short lifetime is meant to allow. The risk it removes is small: a leaked access token works for at most 15 minutes and cannot be renewed once the password is changed. If the window becomes a concern, a shorter access token lifetime is the cheapest fix, and the check on the issue time is the stricter one.

The simultaneous refresh race is closed in the database with a concurrency token, and not in the service, because a check in the service only looks before it acts and cannot stop two requests that overlap. This is optimistic concurrency: it takes no lock, and the conflict is found at save time. It fits here because two requests with the same refresh token are rare, and refusing the second one is the correct result, since only one of them may succeed. A row lock (`SELECT ... FOR UPDATE`) or a conditional `UPDATE ... WHERE RevokedAt IS NULL` would also work, but the first holds a lock for the whole request and needs raw SQL, and the second bypasses the unit of work, which is the only place that saves.

The race between a reuse and a refresh is accepted, not closed. For the revoke-all to miss a token, the reuse request and a refresh with a still-active token must overlap within a few milliseconds, which needs the owner and a thief to act at the same moment. A retry is not simple: after a failed save the context still tracks the stale rows, so a clean retry needs a new context. The single `UPDATE ... WHERE RevokedAt IS NULL` would close it, but it bypasses the unit of work, for the reason given above. The cost of the limit is that the token that escaped stays valid and can keep rotating until a later reuse or a password change revokes all the tokens. If this becomes a concern, those two are the options: the single `UPDATE`, or a retry in a new scope.

The tokens are in the response body because there is no web client yet. A cookie only helps browsers.

The routes are `POST` and the secrets are in the body because a URL is written to server logs, proxy logs and browser history, and is sent in the `Referer` header. A body is not. A `GET` is also expected to be safe and cacheable, and a login creates a refresh token, so it has a side effect.

The no-store header is on the controller and not global because the responses with tokens must never be kept by a browser or a proxy, while the audio streaming that comes later needs caching, range requests and ETags. A global no-store would work against it. It is on the whole controller and not on login and refresh alone, so a new action that returns tokens cannot forget it. Health and logout get the header too, which costs nothing.

The fallback policy makes protection the default, so a forgotten attribute leaves an endpoint closed and not open. The alternative, `[Authorize]` on each controller, fails the other way: a new controller that forgets it is public. With a single login and full access there are no roles, so one rule for the whole API is enough.

Logout is anonymous because the access token lives only 15 minutes. If logout needed it, a client with an expired access token would have to refresh first, which creates a new refresh token just to revoke it. The refresh token is a secret that only the owner holds, so presenting it is enough. The price is that anyone who has the refresh token can end that session, but they could also use it to refresh, so nothing more is exposed.

### Possible change: refresh token in a cookie

When a web client exists, the refresh token could be set as an `HttpOnly` cookie instead of being returned in the body.
- Pros: scripts in the page cannot read it, which limits the damage of an injected script.
- Cons: it needs cookie settings (`Secure`, `SameSite`) and protection against cross-site requests on the refresh route, and it is no help to clients that are not browsers.

### Possible change: token families

If signing out every device on reuse becomes a problem, each login can start a family, a random id that every token of that login carries and passes on to the token that replaces it. Reuse then revokes only the family, and the other devices stay signed in. It needs a family id column and a query by family. It is not planned.

### To Decide

- How streaming players that cannot send an `Authorization` header authenticate.
- Whether a token that was just rotated gets a short grace period (a few seconds), in which presenting it again is not treated as theft. Without it, a client that repeats a refresh request because the response was lost looks like reuse and logs the user out. Two requests that refresh at the same time are handled by the concurrency token, which refuses the second one with a 401, so a grace period would also decide whether that second request is refused or answered.

## Signing key and rate limiting

### Decision

The key that signs the access tokens comes from configuration, like the database password: user secrets in development, an environment variable in Docker. It is required, and must have at least 32 characters. If it is missing or shorter, the application stops at startup with a message that names the setting. The token settings (the key and the two lifetimes) are an options class defined in Application, bound and validated at startup in Infrastructure, because the code that issues tokens and the Api both need them.

The login and refresh routes are protected by ASP.NET Core's built-in rate limiter, per client address. There is no account lockout.

### Why

The signing key is in configuration, and not in the database, so a copy of the database does not give the key, and the operator controls when it changes. Generating it on every start would log everyone out at each restart. Failing at startup, as for the username, is better than running with a key that is missing or weak.

The rate limiter slows down guessing without touching the database. Account lockout is not used because the instance has a single login, so anyone could lock the owner out on purpose by failing on purpose.

### To Decide

- The numbers of the rate limit (attempts and window), and how Wane sees the client address behind a reverse proxy. Without forwarded headers and a list of trusted proxies, every client has the address of the proxy and shares one limit.
