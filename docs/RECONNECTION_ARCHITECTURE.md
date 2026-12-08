# Reconnection Architecture

## Stable identity

Rooms keep a stable `PlayerId`, clockwise seat position and connection generation.
SignalR connection IDs are transport identities only. Reconnect credentials are
bound to room code and stable player ID and are not included in public room snapshots.

## Credential lifecycle

- 32 random bytes are Base64url encoded and returned once to the owning client.
- Only the SHA-256 token hash is retained by the server.
- Credentials expire after seven days.
- A successful resume rotates the credential and retains the previous credential
  hash briefly for lost-response recovery.
- Resume attempts are limited to five per room/player minute.
- `AlreadyConnected` prevents concurrent resume takeover.

## Disconnect lifecycle

Unexpected SignalR disconnection:

1. Removes only the transport connection mapping.
2. Marks the stable seat disconnected.
3. Retains the engine, cards, knowledge, scores and match ID.
4. Pauses gameplay and deadlines.
5. Starts a 90-second recovery grace period.

The active room remains until every participant reconnects or the recovery deadline
expires. Intentional `LeaveRoom` retains its separate room-removal behavior.

## Resume lifecycle

`ResumeSessionV1` validates protocol version, room/player/token binding, grace
deadline and rate limit. Success:

- Invalidates the obsolete connection mapping.
- Assigns a new connection generation.
- Issues a rotated credential.
- Returns lobby, public and authorized private snapshots.
- Extends active ability/reaction deadlines by the pause duration.
- Resumes only after all required seats are connected.

## Client lifecycle

Web stores the credential in session-scoped storage and retries with bounded
exponential backoff and jitter-free bounded intervals. Unity stores its credential
through PlayerPrefs and reconnects after pause/focus/resume. Both clients require
the full authoritative snapshot before resuming gameplay interactions.
