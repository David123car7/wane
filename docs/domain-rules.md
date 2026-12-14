# Domain rules

The rules of the domain entities: what each field must satisfy and what an entity guarantees. Each rule is stated once here, with where it is enforced. For how validation is layered (DTO, entity, service), see `decisions/validation-and-mapping.md`. For the table and column mapping, see the entity configurations in `Wane.Infrastructure`.

## Where a rule is enforced

- **Entity:** rules about the entity's own fields. They hold wherever the data comes from. A violation throws the standard argument exceptions (`ArgumentException` and its subtypes).
- **Request DTO:** the same rules, so the client gets a 400 with a field error. A DTO reuses the definition from Domain, so the two cannot disagree.
- **Database:** length limits, required columns and unique indexes, as the last line of defence.
- **Service:** only rules that need stored data, such as a username already being taken.

`User` and `Profile` enforce their rules with a constructor and one method per change. The other entities keep plain setters until they have rules worth protecting.

## User

- **Username:** 3 to 30 characters, only letters (a-z, A-Z) and digits (0-9). Whitespace and any other character are rejected. Unique. The column allows up to 100 characters, so the limit can be raised without a migration.
- **Password:** stored only as a hash, never as plain text. The entity receives the hash, so it only checks that the value is not blank and has at most 256 characters, the size of the column. A rule about the plain text, such as a minimum length, is checked before hashing, in the request DTO or the service. The password has no character rule, so spaces are allowed in it.
- **Timestamps:** `CreatedAt` is set on creation and stays the same. `UpdatedAt` is empty on a new user and is set on every change, both in UTC.
- **Deletion:** a user with profiles cannot be deleted.

## Profile

- **Name:** required, unique, up to 100 characters.
- **Code:** optional, up to 4 characters.
- **Owner:** belongs to one user. A profile with playlists cannot be deleted.

## Track

- **Title:** required, unique, up to 100 characters.
- **Genre:** required, up to 100 characters.
- **Artist:** optional, up to 100 characters.
- **Year:** a 16-bit integer. No range is enforced yet.

## TrackFile

- **Storage key:** required, unique, up to 200 characters. Locates the file in storage.
- **Format:** required, up to 5 characters.
- **Owner:** belongs to one track.

## Playlist

- **Name:** required, up to 100 characters.
- **Owner:** belongs to one profile.

## PlaylistTrack

- Places one track in one playlist. Neither the playlist nor the track can be deleted while an entry references it.

## To Decide

- Whether usernames are case-sensitive (`Anna` and `anna` as two users) or compared without case. This also decides the database unique index.
- The valid range of `Track.Year`.
- Whether `Profile` and `Playlist` names get a minimum length or a character rule.
