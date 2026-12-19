# Accounts, friends and chat

This development feature uses the existing SignalR lobby connection. Web and
Unity players must use the same updated game server. Guest room codes and the
existing match recovery flow continue to work.

## Try it with two players

1. Open **Friends** from the menu, lobby or table. Create a different account
   on each client. Use 3–20 English or Arabic letters, digits or underscores and
   a password of 10–128 characters. English letters are case-insensitive.
2. Enter at least two characters of a friend's username and search. Select
   **Add friend**. The recipient can accept or decline. The sender can cancel.
3. Select an accepted friend to chat privately, including during a match.
   **Table chat** is a separate conversation for signed-in members of that
   room. Player display names in the guest lobby remain editable. Social
   actions always use the authenticated username.
4. Create or join a waiting room with an open seat. In **Friends**, select
   **Invite**. The recipient can choose **Join game** or **Decline**. Finish
   or leave any existing room before joining. Gameplay timers continue while
   the panel is open.
5. The Friends badge counts pending requests, newly accepted requests,
   invitations and unread messages. Open a conversation to clear its unread
   count. The browser can show optional system alerts while the page is open
   in the background on supported devices. Android uses in-app notices and
   badges. Delivery after the app or browser closes needs a push provider.

## Server database

### Hosted PostgreSQL on Neon and Render

The game server is the only service that needs database access. Web and
Android still use the same SignalR endpoint. A database plugin and a
persistent server disk are both optional.

1. Open the Alzheimer project in Neon and choose **Connect**. Select the
   intended branch and an empty database dedicated to the game. Use a
   database role that can create tables and indexes there. Leave connection
   pooling enabled. Copy the full `postgresql://` URL with its TLS options.
   The pooled hostname includes `-pooler`.
2. In Render, select the **game server** and open **Environment**. Add
   `DATABASE_URL` with that URL as its value, without quotes or a `psql`
   command. Keep it out of Git, logs, screenshots, browser variables and
   Android assets. **Save only** stages it for the next deployment.
3. When deploying a server version with this feature, check startup and
   `/health`. The server verifies the database certificate and initializes
   `accounts`, `friendships` and `messages` before announcing readiness.
   With a configured URL, a failed connection or invalid URL prevents startup.
4. Sign in with two test accounts, add a friend and send a message. After a
   server restart, sign back in and verify the friend and message remain.
   Keep one game server instance while rooms and sessions are local.

The server accepts a PostgreSQL URL with an optional port, URL-escaped
credentials and the Neon options `sslmode=require` or `verify-full` and
`channel_binding=require` or `prefer`. It uses Npgsql with certificate and
hostname verification. Set the variable in the server process environment.
The repository's root .env reader imports only the browser origin setting.

### Local SQLite and data migration

With `DATABASE_URL` absent, SQLite uses `data/social.sqlite3` relative to the
working directory. Override the file path with `ALZHEIMER_SOCIAL_DB` if
needed. SQLite requires persistent storage for the database, WAL and shared
memory files. A temporary filesystem can lose all accounts on redeploy.

Changing the URL or provider selects a different database. It does **not**
transfer existing users or chat history. If a database already has real
users, back it up and validate a separate migration before switching.
Test backups and restores before wider use.

### Retention

| Data | Lifetime |
| --- | --- |
| Accounts and password hashes, friendships, requests, acceptance and read status | Configured database |
| Direct messages | Latest 100 per pair, readable only during an accepted friendship. Removing the friend ends access. Re-adding restores retained history. |
| Table messages | Latest 50 in room memory, discarded with the room |
| Invitations | Up to 10 minutes, one recipient and one inviting seat, subject to current room capacity and match state |
| Account sessions | Memory only, expire after 12 hours or server restart. Sign out revokes the current token. Reloading the page or restarting the app requires sign-in. |
| Seat recovery | Independent of account sessions. Existing room and match rules apply. |

## Development and rollout checks

- Serve the game through HTTPS/WSS. Configure the web origin allowlist and
  point the web and Android builds at the same host. Use throwaway accounts
  for local tests. The database holds readable message text. Protect access
  to both the database and backups.
- The server uses ASP.NET Core Identity password hashing. It limits sign-in,
  search, request, chat and invitation attempts. Verify how the hosting proxy
  presents client addresses before wider testing.
- Run `dotnet run --project tests/Alzheimer.SmokeTests` and
  `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release`.
  Integration tests default to in-memory SQLite and ignore `DATABASE_URL`.
  To exercise the same checks against PostgreSQL, set
  `ALZHEIMER_TEST_DATABASE_URL` to an empty **local** TLS-enabled database
  named `alzheimer_test` with a trusted certificate. Use a new disposable
  database each run. Tests create records and leave them for inspection.
- Run the browser suite. The social test covers two signed-in sessions,
  including a phone-sized viewport.
- In Unity 6000.6.10f1 run Play Mode, including both cases of
  `FriendsCanOpenFromMenuOrTableAndClearsPasswordOnClose`. Build a development
  ARM64 APK on the licensed workstation. Test registration, Arabic input, the
  keyboard, notifications, invitation acceptance, private messages, table
  chat, reconnect and sign-out against another account in a browser. Repeat
  with the Android player hosting.
- Before a public rollout, plan account recovery, account deletion, blocking,
  reporting, moderation, retention controls and privacy disclosures. Closed-app
  push delivery would require separate client registration, permissions,
  server credentials and a delivery service. No push credentials are used here.
