# Domain

What the domain entities are and what they guarantee, and how profiles work.

Contents:
- Entity rules
- Profiles

Profiles is a decision, with a Decision, a Why and a To Decide section. Edit it in place when it changes. The login and the tokens are in `authentication.md`.

## Entity rules

The rules of the domain entities: what each field must satisfy and what an entity guarantees. Each rule is stated once here, with where it is enforced. For how validation is layered (DTO, entity, service), see Validation and mapping in `api.md`. For the table and column mapping, see the entity configurations in `Wane.Infrastructure`.

### Where a rule is enforced

- **Entity:** rules about the entity's own fields. They hold wherever the data comes from. A violation throws the standard argument exceptions (`ArgumentException` and its subtypes).
- **Request DTO:** the same rules, so the client gets a 400 with a field error. A DTO reuses the definition from Domain, so the two cannot disagree.
- **Database:** length limits, required columns and unique indexes, as the last line of defence.
- **Service:** only rules that need stored data, such as a username already being taken.

`User` and `Profile` enforce their rules with a constructor and one method per change. The other entities keep plain setters until they have rules worth protecting.

### User

- **Username:** 3 to 14 characters, only letters (a-z, A-Z) and digits (0-9). Whitespace and any other character are rejected. Unique. The column has the same limit as the entity (`UsernameMaxLength`), so the database rejects what the entity would reject, and raising the limit needs a migration.
- **Password:** stored only as a hash, never as plain text. The entity receives the hash, so it only checks that the value is not blank and has at most 256 characters, the size of the column (`PasswordHashMaxLength`). The plain password is checked before hashing, with `User.ValidatePassword`, which the service calls on create and on edit: it must not be blank and must have 8 to 128 characters (`PasswordMinLength` and `PasswordMaxLength`). The maximum is there because the cost of hashing grows with the input. The request DTO will use the same constants, so the numbers live in one place. The password has no character rule, so spaces are allowed in it.
- **Single login:** an instance has at most one user. Creating a second one is refused with a conflict. See `authentication.md` for how this is enforced.
- **Timestamps:** `CreatedAt` is set on creation and stays the same. `UpdatedAt` is empty on a new user and is set on every change, both in UTC. The entity never reads the clock: the service passes the current time to the constructor and to `SetUsername` and `SetPassword` (see Time in `architecture.md`). The other entities have a required `CreatedAt` that the caller sets in the same way.
- **Deletion:** a user with profiles cannot be deleted.

### Profile

- **Name:** required, unique, 3 to 15 characters. The column has the same limit as the entity (`NameMaxLength`), so raising the limit needs a migration.
- **Code:** optional. When set, exactly 4 characters, each a digit 0-9. Stored as text, so leading zeros are kept (`0042`).
- **Owner:** belongs to one user.
- **Deletion:** deleting a profile also deletes its playlists. To implement with the playlists: the foreign key from `Playlist` to `Profile` is `Restrict` today and must become cascade, with a migration, and the entries of the deleted playlists go with them. The tracks themselves are not deleted, because they belong to the shared library.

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
- Whether `Playlist` names get a minimum length or a character rule, and whether `Profile` names get a character rule.

## Profiles

### Decision

Wane is self-hosted: one deployment is one instance with a single login (see `authentication.md`). Anyone who logs in can see all profiles, create profiles and manage the library.

A profile is a listener with a name and its own playlists, favourites and listening history. All profiles share the instance library. Profiles have no password. There is no public registration and no account types. "Artist" is metadata on tracks and albums, not an account.

The login can have many profiles. A client works inside one profile at a time: it enters a profile, and while inside it reaches that profile's playlists and can create new ones in it. Playlists are private to their profile: a profile sees and changes only its own playlists, and other profiles cannot reach them. Leaving the profile returns the client to the profile list. A profile can be guarded by an optional code. The guard is a soft lock between the listeners of one instance, not a security boundary, because the login already gives access to every profile.

Entering a profile is stateless. The profile id is part of the route (`/api/profiles/{profileId}/playlists`). `EnterProfile` only verifies the code: it answers success or 403, so the client knows when to ask again. The client keeps the profile id, and the code if the profile has one, and sends the code in the `X-Profile-Code` header on every profile request, `EnterProfile` included. A header is used because most profile requests (GET, DELETE) have no body, and the query string would leak the code into logs. One filter reads the header and checks it against the profile in the route, so controllers and services never handle the code. The server checks the code on every request, because a check only in `EnterProfile` could be skipped by sending the profile id directly. Leaving a profile is only the client forgetting the id and the code. The profile list exposes `hasCode` so the client knows when to ask for a code, and never returns the code itself. The code is stored in plain text and compared with a normal string comparison, because with only 10,000 possible codes and no rate limiting a timing attack gains nothing over guessing. There is no rate limiting on wrong codes. Users should not reuse a real PIN or password as a profile code.

### Why

Wane is deployed by individuals for their own music, so public accounts, artist uploaders and account types don't fit.

The codes only separate friends or family members who share one instance, so the cheapest design that does that is enough. A profile token (JWT) would add a second token type with its own expiry for a soft lock. Hashing a code of a few digits protects little, because it can be brute-forced in milliseconds, and a slow hash would cost time on every request. A leaked database already exposes the login hash and all the data, so a plain-text code adds almost nothing. Rate limiting is left out for the same reason: the code is not a security boundary.

### To Decide

- Who can add music: only the instance login, or also profiles.
- Default storage for a home setup (local filesystem, with S3/MinIO optional).
- Update the proposal wording about user accounts and artists uploading.
