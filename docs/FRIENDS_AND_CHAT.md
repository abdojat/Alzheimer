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

The backend uses Microsoft.Data.Sqlite and initializes the schema on first use.
Local development defaults to `data/social.sqlite3` relative to the server
process working directory. No SQL import, database login or client key is
needed. The test servers use independent in-memory databases.

For the current single-process server, provision a private writable persistent
directory on the host. For example, mount a disk at `/var/data` and set this
**server environment variable** in the hosting dashboard.

```sh
ALZHEIMER_SOCIAL_DB=/var/data/social.sqlite3
```

Set the actual process environment. The repository's custom root .env reader
only imports the browser origin setting into the server. Keep database paths
and credentials out of browser variables and Android assets. The directory
must also hold SQLite's WAL and shared-memory files. Arrange regular SQLite
online backups and a restore test. Do not copy just the main file during
writes. Before allowing real users, verify that signing in and reading a
previous message works after a server redeploy. An ephemeral filesystem can
lose all accounts. Keep one server instance while rooms and sessions are local.

| Data | Lifetime |
| --- | --- |
| Accounts and password hashes, friendships, requests, acceptance and read status | Persistent SQLite database |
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
- Run the existing smoke, integration and browser suites. The new integration
  scenario uses three independent connections. The browser test covers two
  signed-in sessions, including a phone-sized viewport.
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
