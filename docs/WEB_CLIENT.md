# Alzheimer browser client

`web/` is an independent Next.js application. It connects directly to the existing
ASP.NET Core `/hubs/lobby` SignalR hub. The C# engine owns all rules, cards, turns,
matching, deadlines and scores. Unity and the canonical rulebook are unchanged.

## Local setup

Install Node.js 22.12+ with npm and .NET 10 SDK. Executed locally with Node 25.8.1
and npm 11.11.0 on Windows.

From the repository root:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ALZHEIMER_ALLOWED_ORIGINS = 'http://localhost:3000'
dotnet run --project server/Alzheimer.Server --no-launch-profile --urls http://localhost:5050
```

In a second terminal:

```powershell
Copy-Item .env.example .env
# Edit .env: NEXT_PUBLIC_ALZHEIMER_SERVER_URL=http://localhost:5050
cd web
npm ci
npm run dev
```

Open `http://localhost:3000/en` in two independent browser contexts. `/ar` is
Arabic. Create a room, share the six-digit numeric code, join and let the host start.
Guest names need 1–24 characters. No account is required.

The local `.env` file lives in the repository root and is ignored by Git.
`web/next.config.ts` loads it automatically. Deployment environment variables
and any existing `web/.env*` values take precedence; keep local settings in the
root file to avoid conflicting values. Restart the dev server after editing it.

The public server URL is an origin, without `/hubs/lobby`, paths, queries,
fragments or credentials. HTTPS pages require an HTTPS server. Next embeds
`NEXT_PUBLIC_` variables at build time: rebuild after changing the URL.

## Reference and pinned dependencies

Inspected actual MessagingSystem `master` commit
`404f3af082abc9b23b9c5eaf7259ce58e1998fe1`: package/lockfile, Next/TS config,
CSS, App Router, UI, providers, i18n, stores and hooks. That checkout was not
modified. No messaging, authentication or custom WebSocket protocol was copied.

| Runtime dependency | Version |
| --- | --- |
| next | 16.5.0 |
| react / react-dom | 19.1.0 |
| @microsoft/signalr | 10.0.0 |
| @radix-ui/react-dialog | 1.1.15 |
| @tanstack/react-query | 5.100.5 |
| framer-motion | 12.38.0 |
| zustand | 5.0.12 |
| lucide-react | 0.545.0 |
| next-intl | 4.16.3 |
| next-themes | 0.4.6 |
| clsx | 2.1.1 |
| tailwind-merge | 3.5.0 |
| class-variance-authority | 0.7.1 |

Tools: TypeScript 5.9.3, Tailwind CSS/PostCSS plugin 4.2.4, Vitest 4.1.12,
jsdom 28.1.0, Testing Library React 16.3.2 and Playwright 1.58.2. PostCSS is
overridden to 8.5.34. All exact versions are in `web/package.json` and the npm lock.

The reference Next 16.2.4, latest 16.2 patch and next-intl 4.9.1 retained reported
npm audit advisories. Compatible newer minors were selected while preserving the
architecture and React 19.1. The final install audited with zero vulnerabilities.

## Pages, components and gameplay

Changed files are grouped as follows:

| Paths | Purpose |
| --- | --- |
| `web/package*.json`, `tsconfig.json`, `next.config.ts`, `postcss.config.mjs`, `.env.example`, `AGENTS.md` | Reproducible project/tooling and version-matched Next guidance |
| `web/src/app`, `components`, `config/i18n`, `locales`, `index.css`, `proxy.ts` | Pages, reusable UI, table, locales and responsive styling |
| `web/src/types`, `services`, `store`, `hooks`, `lib` | Typed protocol, SignalR lifecycle, projection/preference state and presentation helpers |
| `web/public/images/alzheimer.png` | Byte-for-byte copy of the existing official artwork |
| `web/src/tests`, `web/e2e`, `vitest.config.ts`, `playwright.config.ts` | Unit/component and real-server browser regression coverage |
| `server/Alzheimer.Server/BrowserOrigins.cs`, `Program.cs` | Configured HTTP CORS and WebSocket Origin checks |
| `tests/Alzheimer.Server.IntegrationTests/Program.cs`, `tests/Alzheimer.Web.TestServer` | Origin regressions and deterministic browser test host |
| `.github/workflows/web.yml`, `.gitignore`, `.dockerignore`, `README.md`, `docs/DEVELOPMENT_ROADMAP.md`, this guide | CI, artifact/build isolation and documentation |

- `/{locale}`: actual Alzheimer artwork, Play Now, rules, language and theme.
- `/{locale}/lobby`: name, create/join/leave, decks/capacity, roster, host start.
- `/{locale}/game`: clockwise 2–10 seats, local player always at the bottom.
- `/{locale}/settings`: sound/volume, reduced animations, optional vibration.

`components/game` contains RoundTable, PlayerSeat, PlayingCard, DrawPile,
DiscardPile, ActionBar, GameTimer, CardMagnifier, KingSwapDialog and RoundResults.
Radix dialogs provide keyboard focus handling. English/Arabic JSON catalogs cover
controls, errors, timers, results and settings. RTL never reverses table geometry.

Implemented: private two-card initial peeks; mandatory draw and private preview;
discard/replace; timed Jack/Queen/King abilities; direct blind King selection and
confirmation; repeated reaction throws or pointer drags, wrong-throw feedback,
penalties, irreversible Done and Queen dual ranks; voluntary/automatic calls;
ordinary final turns; public scored hands/results, next deals and match winners.
No matching or scoring rules are duplicated in TypeScript.

Authorized hand reveals last five seconds. Remembered cards otherwise remain
face down, including replacements. Repeated snapshots do not restart reveals;
Queen index shifts cannot reveal other remembered cards. King acceptance clears
reveals and received knowledge. Magnification accepts only an already-visible
authorized card. No hidden game state is stored in localStorage. Only preferences
and display name persist. Sound is synthesized locally without external assets.

Framer Motion provides deal/draw/discard/replace/flip/reaction/return/penalty,
ability/swap, active-seat, call and result feedback. Movements use opaque backs
and accepted public metadata. Rapid updates cancel obsolete motions. Pointer
gestures cancel on new snapshots, outside drops, Done or expiration. Local and
OS reduced-motion preferences are respected. Large hands scroll within seats;
crowded phone tables suggest landscape. Crowded portrait layouts also provide a
larger local-hand tray. During King targeting, an opponent's name opens an enlarged
face-down card picker; direct selection on the table remains available.

## SignalR lifecycle and privacy

`services/gameConnection.ts` owns one application-lifetime official SignalR
connection. Components do not create/dispose it in effects, avoiding Strict Mode
duplication and ordinary route re-render disposal. HTTPS automatically uses WSS.
There is no Next API proxy or replacement backend.

| Method | Positional arguments |
| --- | --- |
| CreateRoom | deckCount, maxPlayers, playerName |
| JoinRoom | code, playerName |
| LeaveRoom | none |
| StartMatchV1 | none |
| SubmitGameplayCommandV1 | versioned command object |

Events are RoomUpdated, RoomClosed, MatchStartedV1, GameStateUpdatedV1 and
GamePrivateStateUpdatedV1. Protocol enums remain numeric and are tested against
C# source. Commands carry version 1, fresh UUIDs and current reaction-window IDs;
only positions/target player IDs are sent, never acting-player IDs or card values.

Local identity comes from create/join responses, independently of room broadcasts.
The Zustand game store has separate public/private projections and sequences,
rejects stale/retired-room state and tolerates broadcasts before invocation
completion. Controls wait for synchronized projections. Commands are serialized;
card positions and scores are never optimistic. React Query serves `/api/config`,
not the live state stream.

There is no automatic reconnect or room resumption. A lost active connection
abandons the entire room. Private/session state is cleared and the UI explains
that a new room is needed. In-app navigation retains the connection; page refresh
or tab closure does not retain an active match.

## CORS and WebSocket Origin checks

Edit `ALZHEIMER_ALLOWED_ORIGINS` in the repository-root `.env` and restart the
server. Both `dotnet run --project server/Alzheimer.Server` and startup from the
repository root read this file. Plain or single/double-quoted values are supported;
put comments on separate lines. Existing hosting environment or command-line
settings take precedence, including an explicitly empty value.

For Render, set the same variable in the service environment after the actual
frontend domain is known (local `.env` files are excluded from Git and Docker):

```text
ALZHEIMER_ALLOWED_ORIGINS=https://YOUR-FRONTEND.vercel.app,http://localhost:3000
```

This comma-separated list accepts exact HTTP(S) origins, rejects credentials,
paths, queries, fragments and wildcards, and permits HTTP only on loopback.
Development adds localhost:3000; production adds no default origin. Duplicate
entries and whitespace are normalized. Preview domains must be listed individually.

`BrowserOrigins.cs` applies credentialed CORS to all endpoints, including hub
negotiation, OPTIONS and `/api/config`, with GET/POST/DELETE/OPTIONS and requested
headers. Disallowed HTTP origins receive no allow-origin header. Hub WebSocket
upgrades with an unlisted Origin receive 403. Native clients without Origin keep
working. Origin checks are not authentication; non-browser clients can spoof them.

The backend change must be deployed through the existing deployment process before
cross-origin production browser play. The working Render service was not changed
or deployed automatically.

## Verification

Run in `web`:

```text
npm ci
npm run typecheck
npm test
npm run build
npx playwright install chromium
npm run test:e2e
npm audit
```

From the repository root:

```text
dotnet run --project tests/Alzheimer.SmokeTests -c Release
dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release
dotnet build server/Alzheimer.Server -c Release
```

Playwright owns ports 3100 and 5067. It starts Next and a test-only Kestrel host
using the production hub, store, deadlines and core engine, with a reproducible
J/Q/K deal. No transport or game commands are mocked in browser tests. Never
deploy `tests/Alzheimer.Web.TestServer` as the production server.

Executed on 2026-12-03: 38 frontend unit/component tests; five Chromium integration
tests (real lobby, ordinary scored round and next deal, J/Q/K and reaction drag,
real 2–10-player rooms/viewports, Arabic); 1,869 core assertions; 236 SignalR
assertions including allowed/disallowed HTTP and WebSocket origins; server build
with zero warnings/errors. Final clean-install/build evidence is recorded in the
roadmap. Screenshot/trace artifacts are ignored under `web/test-results/`.

## Separate frontend deployment

No deployment was performed. For Vercel, import the Alzheimer repository with
root `web`, install `npm ci`, build `npm run build`, and set the public server
URL to the existing HTTPS Render origin. Add the exact resulting HTTPS frontend
origin to Render's allowlist. Use a Next.js runtime host, not a static-only host.
For a Node host, build in `web` and run `npm start` behind its HTTPS proxy.
Standalone output is also available; manual packaging must include `public/`
and `.next/static/` alongside the standalone server. The root `.dockerignore`
excludes `web` from the independent existing .NET Docker build context.

From the deployed frontend, verify the actual negotiate POST, correct CORS
headers and WebSocket 101/SignalR handshake (or successful negotiated fallback),
then create/join and play from two clients. An unlisted origin must fail CORS
and WebSocket upgrade. After inactivity, allow time for Render to wake up.
`/health` alone does not establish browser connectivity. Deployed-origin
negotiate/WebSocket acceptance has not been run here.

## Android/browser manual acceptance — unverified

Point both platforms at the same server origin. Record APK/browser versions,
server revision, frontend origin, room code, stable player IDs, screenshots and
logs. Use a fresh room for each scenario.

| Scenario | Required steps/evidence |
| --- | --- |
| A: browser host | Browser creates, Android joins by code, browser starts; both peek and finish draw/discard/replace turns. Compare active player, counts and discard. |
| B: Android host | Android creates, browser joins, Android starts. Check browser's local ID and bottom seat; act from both platforms. |
| C: King both ways | Use a drawn King from each platform. Confirm exact own/opponent positions, hidden crossing cards and unknown incoming cards on both clients. |
| D: shared reactions | Both make correct and incorrect throws in the same window. Compare counts/discard/penalties; verify irreversible Done, deadlines and Queen dual targets. |
| E: scores/next round | Call after resolving a draw, complete final turns; compare base/adjusted/cumulative scores and revealed hands. Receive next deal with same host; verify match winners/ties when reached. |
| Disconnect | Close either client mid-match. Room must close for everyone; no resumption or stale reveals in a new room. |

Also check real phone touch with 8–10 seats, drag gestures, King selection,
portrait/landscape, RTL, reduced motion, sound and vibration. Chromium screenshots
do not establish physical-device usability.

## Limits and next milestone

W1–W5 functionality is implemented. W6 remains open for recorded Android/browser
interoperability and deployed-origin acceptance. No fresh Unity suite, Android
build, install or physical-device gameplay was performed in this work.
The bundled ADB `devices -l` check returned no connected devices in this session.

Rooms remain in memory on a single server instance. Guests have no production
authentication, no persistent match database exists, and reconnect is unsupported.
Countdowns display server UTC deadlines against the browser clock; clock skew may
affect the display, while the server always decides expiration. Browsers may
suppress optional audio/vibration until interaction or when unsupported.

Next: execute the A–E mixed-platform checklist, then explicitly authorize frontend
and backend CORS deployment and verify real HTTPS-origin connectivity. Accounts,
persistence and reconnect remain future work.
