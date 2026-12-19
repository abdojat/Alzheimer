## Development and release workflow

The project uses three permanent branches: `development` (ongoing work), `release` (staging), and `main` (Play Store-ready production). New features and fixes are developed on task branches from `development` and merged back into it. Promote by pull request from `development` to `release`, then from `release` to `main` once the owner approves. See [the branching workflow](docs/BRANCHING_WORKFLOW.md) and [coding agent guide](docs/CODING_AGENT_GUIDE.md). Merging does not publish to Google Play; the [Play release guide](docs/GOOGLE_PLAY_RELEASE.md) documents the separate manual signing and upload steps.

## Development preview of accounts and friends

Web and Unity now have a **Friends** panel for optional sign-in, username
search, friend requests, private messages, table chat and invitations. Guest
play remains available. Set `DATABASE_URL` on the game server for hosted
PostgreSQL (including Neon). Local development defaults to SQLite.
Both clients use the same server and need no database credentials.
See [setup, retention and validation](docs/FRIENDS_AND_CHAT.md).

## Release history

Stable release v1.6.2 (2026-12-18) updates active-match recovery. Unity retires snapshots and callbacks from
the old connection while preserving the resume credential. The server sends
updated timers and a fresh state sequence to all players when a seat reconnects.
Download the [Android ARM64 APK and SHA-256 checksum](https://github.com/abdojat/Alzheimer/releases/tag/v1.6.2).
The release-mode APK uses Android's debug signing certificate and is not
Play Store-ready. See the [roadmap and validation status](docs/DEVELOPMENT_ROADMAP.md#v162-reconnection-fixes).

v1.6.1 prerelease (2026-12-09): Arabic RTL/bidirectional rendering fixes and
the merged v1.6.0 reconnection work are included. Android version 1.6.1/code 8
was built and installed/launched on the connected phone. Download the
[ARM64 APK and checksum](https://github.com/abdojat/Alzheimer/releases/tag/v1.6.1).
The Unity suite still has one unrelated stability-test failure; physical Arabic
layout, reconnection and process-termination acceptance remain open. See the
[roadmap and validation status](docs/DEVELOPMENT_ROADMAP.md).

v1.6.0 prerelease (2026-12-09): reconnect support is merged into `main`;
Android version 1.6.0/code 7 was built, installed and launched on the connected
phone. Download the [ARM64 APK and checksum](https://github.com/abdojat/Alzheimer/releases/tag/v1.6.0).
Physical reconnection, process-termination and longer stability acceptance remain
open; see the [roadmap and validation status](docs/DEVELOPMENT_ROADMAP.md).

Release v1.5.0 (2026-12-05): Android now includes web-style ranked results,
winner highlights, host rematches, King-swap feedback, menu settings and bilingual
quick-start help. Android version code 5. Download the ARM64 development APK and
checksum from [GitHub Releases](https://github.com/abdojat/Alzheimer/releases/tag/v1.5.0).
See the [validation record](docs/DEVELOPMENT_ROADMAP.md#release-v150-2026-12-05).

Android/web parity update (2026-12-05): Android source now includes sorted results,
highlighted winners, reopenable results, host match restart, five-second King-swap
notifications and 1.8-second face-down swap motion. The menu exposes settings and
the web's English/Arabic quick-start guide. Core smoke checks and generated Debug
C# compilation passed. After refreshing the Unity license, Play Mode passed
54 tests with zero failures and two opt-in skips; a fresh ARM64 development APK
was built at `builds/android/Alzheimer.apk`. Full device parity is not yet verified.
See [validation and remaining gaps](docs/DEVELOPMENT_ROADMAP.md#androidweb-parity-2026-12-05).

Web match-end and King feedback (2026-12-04): final results explain the 100-point
threshold, highlight all winners, sort totals and offer leaving the room. King
swaps show public card-position labels, a target-player popup and slower face-down
motion between exact slots. See the roadmap for validation.

Release v1.4.0: the party-card redesign now includes six-digit numeric room
codes on web and Android. Codes keep leading zeroes, use numeric keyboards,
and accept Arabic/Persian keyboard digits. Android version code is 4.
See [release validation](docs/DEVELOPMENT_ROADMAP.md).

Party-paper redesign (2026-12-04): web and Android now share the orange,
deep-green, lime and vanilla identity, locally bundled Fredoka, DM Sans and
Playpen Sans Arabic fonts, tactile pill buttons, paper panels and new card
artwork. Unity runtime screens use reusable nine-sliced rounded sprites; scene
and asset GUID references are preserved. See [the design system](docs/PARTY_PAPER_DESIGN.md) and
[latest validation](docs/DEVELOPMENT_ROADMAP.md).

Release v1.3.0 (2026-12-04): blue-retro styling across web and Android,
matching launcher artwork and reusable theme tokens. Android version code 3.
The versioned ARM64 development APK was installed and launched on the connected
phone; main-menu appearance was inspected. See the roadmap for validation.

Blue-retro theme (2026-12-04): browser and Android UI now share the navy,
blue, ice and cream palette, with semantic penalty, success and reward colours.
Reusable tokens live in `web/src/index.css` and Unity `GameTheme.cs`.
Layouts and gameplay remain unchanged. See the roadmap for validation evidence.

Mobile results and visible hands (2026-12-03): round results now show a score
table and face-up cards for each player. Local Android cards match the 126x176
draw-pile size when they fit; wider hands scale down with gaps so every card
stays visible without overlap or horizontal scrolling. Browser hands stay in one
row with gaps and shrink to fit without scrolling (updated 2026-12-04); local
cards use pile width when space permits. Android opponent hands scale to avoid overlap, and revealed results
use one horizontally scrollable row per player. See the roadmap for validation.

Browser client (2026-12-03): `web/` adds the independent Next.js multiplayer game,
English/Arabic lobby and round table, authoritative J/Q/K/reaction/call controls,
private reveals, results and configurable browser CORS. See
[web setup, validation and Android acceptance](docs/WEB_CLIENT.md).
No deployment or fresh mixed Android/browser device pass is claimed.

Release v1.2.0 (2026-12-03): adds the official Android launcher artwork,
adaptive icons at all six densities, legacy fallbacks, and build-time icon validation.
Android app version is 1.2.0 (version code 2). See the roadmap for validation.

Release v1.1.0 (2026-12-03): ordinary hands now have 10-unit gaps between cards.
Includes the round table, card animations, tap-to-draw and reaction dragging.
Fresh validation: 1,869 core assertions, 219 SignalR assertions, and Unity Play Mode
42 passed / zero failed / two opt-in skips. Fresh Android ARM64 development APK
built successfully. Physical touch acceptance remains open.

# Alzheimer — Development Starter

Table interaction update (2026-12-03): slightly larger cards, tap the draw pile
to draw, and drag local hand cards onto the discard pile during reactions.
Unity Play Mode: 39 passed, zero failed, two opt-in skips. Android build and
physical-phone gesture acceptance remain pending for this update.


The UI work is consolidated on `main`: shared 2?10 player
round table, direct King targeting, magnifier, confirmed card motion, results
overlay and local feedback/accessibility settings. Unity currently passes 38 tests
with zero failures and two intentional live/manual skips. Device acceptance is
in progress; see [round-table implementation and validation](docs/ROUND_TABLE_REDESIGN.md).

Main consolidation (2026-12-03): merged the P3B-2 landscape/client validation branch.
Fresh checks passed: 1,869 core assertions, 216 SignalR integration assertions,
server build, generated client C# build, Unity Play Mode (22 passed, 0 failed,
2 opt-in skips), and the Android ARM64 IL2CPP development build. Device gameplay
was not repeated. See the roadmap consolidation record for commands and limits.

A starter implementation for the customized Alzheimer multiplayer card game. Includes:

- The confirmed v1.1 rulebook under `docs/`.
- A pure C# rules library with deterministic P1/P2A/P2B/P2C gameplay, final turns, exhaustion-aware scoring, and match progression.
- A no-NuGet-dependency smoke test console app covering utility, rules, regression, privacy, and deterministic full-match scenarios.
- An ASP.NET Core 10 + SignalR authoritative multiplayer server with per-room game engines, versioned gameplay commands, private/public projections, serialized actions, and server-controlled deadlines.
- A Unity 6 Android client with P3B-1 SignalR JSON/WebSocket, lobby, and basic gameplay source. Earlier Editor/Play Mode and single-device Android checks are recorded in the roadmap; they do not validate the current P3B-2 UI changes.
- P3B-2 implements reaction throws, Queen matching targets, J/Q/K selection, authoritative countdowns, final-turn queues and round results. Editor/Play Mode, Android and one real two-client round have verification evidence below; full live edge-case acceptance remains open.

Latest evidence (2026-12-03): Unity Play Mode and live single-client networking
passed; a fresh development APK installed/launched, and the owner-operated phone
and Editor host completed a scored LAN round. The owner subsequently requested
landscape play and traditional card faces; final presentation/device evidence and
remaining live edge cases are tracked in [the validation record](docs/P3B2_VALIDATION.md).

## Requirements

P3B-2 validation follow-up (2026-12-03): current landscape Unity 6000.6.10f1
interactive Test Runner discovered 24 tests: 23 passed, zero failed and one
intentional skip for the opt-in manual-device round harness. The live single-client
SignalR test passed. The device harness passed separately (1/1) with an Editor host
and owner-operated Android guest before the landscape refresh. Batch mode failed
its headless licensing check despite a working interactive Personal license.
ADB touch injection is blocked, so phone gameplay requires manual operation.
New draws now reveal privately for five seconds automatically, with resolution
actions first and optional re-reveal controls below them. Repeated snapshots do
not extend the reveal; keeping a card still requires selecting its hand slot.
See [the validation record](docs/P3B2_VALIDATION.md)
for fixes, exact commands, Android results and pending two-client acceptance.

- Unity Hub + Unity **6000.6.10f1** (Unity 6.6), with Android Build Support, Android SDK & NDK Tools, and OpenJDK selected.
- .NET **10 SDK** and a C# editor (VS Code with C# Dev Kit, Visual Studio, or Rider).
- Git.

## Run the .NET tests (macOS/Windows/Linux)

From the repository root:

```bash
dotnet run --project tests/Alzheimer.SmokeTests
```

The runner reports the exact number of passing assertions. Coverage includes deck/player configurations, deterministic setup and IDs, private peeks, mandatory draw, discard/replace, call timing, final-turn sequencing for 2–10 players, final-turn abilities/timeouts, rank-only reaction chains, persistent Queen matching, Done/deadlines, wrong-throw penalties and depletion, scoring/doubling, privacy-safe projections, round reset, and a complete deterministic match simulation.

## P1–P2C round engine API

`AlzheimerRoundEngine.StartNewRound(...)` creates a match in round 1, in `WaitingForInitialPeeks`. Supply the clockwise player list, host ID, `RoomSettings`, an optional seeded `Random`, optional physical-card-ID factory, and optional `IGameClock`. The engine rotates the supplied clockwise order so the host is first, deals four unknown cards to each player, and keeps the remaining cards in its private draw pile. The same engine retains cumulative scores and starts later rounds automatically.

Submit validated actions with `ProcessAction(playerId, action)`. Initial peeks are submitted as `PeekInitialCards(firstIndex, secondIndex)` by each player. Once all have peeked, the active player must `DrawCard`, then resolve the private draw by:

- `DiscardDrawnCard`, or
- `ReplaceHandCard(handIndex)` to keep the drawn card, or
- for a drawn Jack, Queen, or King only, `ActivateDrawnAbility` followed by the matching completion command: `ResolveJackAbility(handIndex)`, `ResolveQueenAbility(handIndex)`, or `ResolveKingAbility(targetPlayerId, ownHandIndex, targetHandIndex)`.

The active player's `PlayerGameView.AvailableDrawResolutions` lists only currently valid discard/replace/ability choices; `DrawResolutionRules.GetAvailableOptions(...)` omits activation when no legal target exists. An ability activation opens `AwaitingAbilityResolution` with a server-clock deadline exactly 30 seconds from activation. `AbilityDeadlineUtc` is visible only in the active player's projection; no action accepts a client-supplied time or deadline. The server must call `ProcessTimeouts()` when due, and every `ProcessAction` also processes an elapsed ability deadline before validating the submitted action. At or after the deadline, an ability completion is rejected; the drawn ability card is discarded without effect and the engine advances to `AwaitingPostResolutionDecision`.

After Jack resolution, the selected own card is known only to its owner. Queen removes the selected own card and discards it with the Queen; `PublicGameView.QueenReactionTargets` preserves the Queen rank, selected-card rank, and selected face-up card for P2B. The Queen-selected card is restored as the discard top when `CompleteReactionWindow()` closes that phase. If Queen empties its user's hand, the engine records the automatic Alzheimer call and skips the reaction phase. King swaps the selected slots without exposing either identity and makes each received card unknown to its new owner. Ability events contain no card identity; public and private projections remain separate.

All three used or expired ability cards are discarded face up. J/Q/K cards discarded without activation or kept with `ReplaceHandCard` have no ability effect. `CallAlzheimer` and `EndTurn` remain valid only after resolution. Results carry structured event types and error codes, not private card values. Obtain client-safe state from `GetPublicView()` and `GetPlayerView(playerId)`; only the latter includes that player's known cards and their pending draw.

The following executable-style example runs ordinary turns for two players:

```csharp
using Alzheimer.Core;

var nextId = 0;
var engine = AlzheimerRoundEngine.StartNewRound(
    new[]
    {
        new PlayerDefinition("host", "Host"),
        new PlayerDefinition("guest", "Guest")
    },
    "host",
    new RoomSettings(maxPlayers: 2, deckCount: 1),
    new Random(7),
    () => new Guid(++nextId, 0, 0, new byte[8]));

void Apply(string playerId, GameAction action)
{
    var result = engine.ProcessAction(playerId, action);
    if (!result.Accepted)
        throw new InvalidOperationException($"Action rejected: {result.ErrorCode}");
}

Apply("host", new PeekInitialCards(0, 1));
Apply("guest", new PeekInitialCards(0, 1));
Apply("host", new DrawCard());
var hostDraw = engine.GetPlayerView("host").PendingDrawnCard;
if (hostDraw is null)
    throw new InvalidOperationException("The host did not receive a private draw.");
Apply("host", new ReplaceHandCard(0));
Apply("host", new EndTurn());
var hostReactionWindow = engine.GetPublicView().ReactionWindowId!.Value;
Apply("host", new MarkReactionDone(hostReactionWindow, Guid.NewGuid()));
Apply("guest", new MarkReactionDone(hostReactionWindow, Guid.NewGuid()));

Apply("guest", new DrawCard());
var guestDraw = engine.GetPlayerView("guest").PendingDrawnCard;
if (guestDraw is null)
    throw new InvalidOperationException("The guest did not receive a private draw.");
Apply("guest", new DiscardDrawnCard());
Apply("guest", new EndTurn());
var guestReactionWindow = engine.GetPublicView().ReactionWindowId!.Value;
Apply("host", new MarkReactionDone(guestReactionWindow, Guid.NewGuid()));
Apply("guest", new MarkReactionDone(guestReactionWindow, Guid.NewGuid()));
```

`EndTurn` opens a 30-second reaction window using the injected authoritative UTC clock. `PublicGameView` exposes the window ID, deadline, and Done players; all players may submit `ThrowReactionCard(handIndex, reactionWindowId, commandId)` repeatedly, or mark themselves Done once with `MarkReactionDone(reactionWindowId, commandId)`. A unique command ID prevents replay, and the window ID rejects stale submissions. Throws use server-owned card ranks, match rank only against the ordinary current top, and never activate abilities. A wrong attempt leaves that card in place, privately reveals it to its owner, and immediately adds an unknown penalty card, or records +10 round-penalty points when the draw pile is empty.

Queen's two matching ranks persist for the full reaction window, and its selected card is restored to the pile top when the window closes. A successful throw that empties a hand records the automatic caller, closes reactions immediately, and preserves the active seat plus the required subsequent-turn order; Queen-empty-hand calls still cancel the upcoming window. `CompleteReactionWindow()` is a trusted progression hook that refuses to close an early window; the engine also processes due deadlines through `ProcessTimeouts()` and before accepting actions. The engine is synchronous and not thread-safe; the server serializes actions and timeout transitions through a per-room gate.

After a voluntary or automatic call, `FinalPhase` identifies the next eligible player who must draw. `RequiredFinalTurnPlayerIds` records the complete clockwise schedule and `PendingFinalTurnPlayerIds` advances as turns are completed. Final turns reuse mandatory draw, keep/discard/replace and J/Q/K ability processing; `CallAlzheimer` is disabled and `EndTurn` advances directly without a reaction window. The caller is skipped. When a reaction throw causes the call, the active player's in-progress turn is not counted as their subsequent turn.

The last normal draw resolves before the call/end decision; an uncalled last-card turn still opens its reaction window. A final-card penalty does not close an active reaction window, and each later undrawn penalty adds 10 points. On completion, `RoundScorer` sums hand values and penalties before applying the caller-specific or no-caller depletion doubling. `PublicGameView.LastCompletedRound` contains base/adjusted/cumulative scores, reason, caller, required/pending final-turn IDs, and the end-of-round hand reveal; hand identities remain private before scoring. If no cumulative score reaches 100, a fresh shuffled deck and private-knowledge reset start the next round with the same host/seating. At or above 100, `MatchCompleted` and `WinnerPlayerIds` expose the lowest cumulative-score winner(s).

The core remains the only rules engine; SignalR invokes it through an authoritative per-room server coordinator. The client renders only its server-authorized projections. Historical P3B-1 Editor and device checks do not establish P3B-2 Unity compilation, Play Mode, Android, or live multiplayer validation.

## GitHub Actions CI

`.github/workflows/dotnet.yml` restores the .NET projects, builds `Alzheimer.Core` and `Alzheimer.Server`, and runs the smoke/game-engine and SignalR integration test executables on pushes to and pull requests targeting `development`, `release`, or `main`. Unity Editor and Android builds are intentionally excluded to keep CI lightweight.

## Run the authoritative multiplayer server

```bash
dotnet run --project server/Alzheimer.Server -- --urls http://localhost:5050
```

Open `http://localhost:5050/health` and expect a JSON response with `status` set to `ok`.

SignalR hub route: `http://localhost:5050/hubs/lobby`.

Lobby methods:

- `CreateRoom(int deckCount, int maxPlayers, string playerName)` -> lobby snapshot and joins its group; 1–4 decks, 2–10 player capacity.
- `JoinRoom(string code, string playerName)` -> joins a room, returns a lobby snapshot.
- `LeaveRoom()` -> leaves current room.

Gameplay methods:

- `StartMatchV1()` -> host-only start response. Requires at least two connected players; duplicate starts and joins during an active match are rejected.
- `SubmitGameplayCommandV1(GameplayCommandV1)` -> version-1, explicitly allowlisted core action. Actor identity comes from the current SignalR connection's room membership, not the payload.

`GameplayCommandV1` contains `ProtocolVersion`, unique `CommandId`, `Action`, and only the action-specific fields (`FirstHandIndex`, `SecondHandIndex`, `HandIndex`, `TargetPlayerId`, `TargetHandIndex`, `ReactionWindowId`). Supported actions are initial peek, draw, discard, replace, ability activate/resolve (Jack/Queen/King), call Alzheimer, end turn, reaction throw, and reaction Done. It has no client-supplied card rank, score, deck state, deadline, or acting player ID. Responses carry accepted/error status, events, public view, and only the caller's private view.

Server-to-client events:

- `RoomUpdated` and `RoomClosed` retain lobby behavior.
- `MatchStartedV1` and `GameStateUpdatedV1` deliver `GamePublicUpdateV1` to the room group.
- `GamePrivateStateUpdatedV1` delivers `GamePrivateUpdateV1` directly to its entitled connection only.
- Public and private updates carry a monotonically increasing `Sequence`; clients should ignore stale lower-sequence updates. The public projection reveals hands only when the core's round-completion projection permits it.

Each active room owns one `AlzheimerRoundEngine`; its `SemaphoreSlim` serializes start, commands, timeout processing, and room lifecycle mutations. The deadline service checks engine-owned UTC deadlines every 100 ms and runs due transitions through that same gate. There are no independent per-room timer callbacks to retain after room cleanup. Network sends happen after the room gate is released.

Player IDs are random stable seat identities for the lifetime of a room and are distinct from SignalR connection IDs. This MVP has no authentication or reconnection: a disconnect during an active match abandons/removes the whole room, sends `RoomClosed` to remaining members, and revokes their ability to issue commands. Joining by the old room code does not restore access. Lobby rooms remain in-memory; no persistence or production identity security is provided.

Typical two-client session: host calls `CreateRoom`, guest calls `JoinRoom`, host calls `StartMatchV1`, both submit `PeekInitialCards`, and the active player submits `DrawCard` followed by a supported resolution and `EndTurn`. Each room member can then submit `ThrowReactionCard` or `MarkReactionDone` using the active reaction-window ID. The server drives the next turn or timeout.

CreateRoom and JoinRoom return the caller's stable `LocalPlayerId` in `LobbySnapshot` for P3B identity mapping. RoomUpdated broadcasts omit this caller-specific field. Player names are not used to identify the local seat.

## P3B local network setup

For a phone and Windows PC on the same Wi-Fi network:

```powershell
dotnet run --project server/Alzheimer.Server -- --urls http://0.0.0.0:5050
```

Find the PC IPv4 address with `ipconfig`, configure that address in the Unity server URL field, and enter `http://<PC-IP>:5050`. Do not use `localhost` on Android. The Android development build processor enables cleartext HTTP only for development builds; release builds keep Android cleartext disabled and should use HTTPS/WSS. The app requests Internet permission. Allow port 5050 through Windows Firewall for local-network testing if it is blocked.

Run the reproducible two-game-client SignalR full-match scenario (the runner also creates helper clients for lifecycle and multi-room checks):

```bash
dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release
```

It starts an in-process Kestrel server, connects independent .NET SignalR clients, and validates private serialized projections, gameplay actions, concurrency, deadlines, room isolation/disconnection, a complete scored round, and match completion without real-time timer waits. The same runner is included in `.github/workflows/dotnet.yml`; GitHub CI must run after push before its status can be claimed.

> P3B-1 source now includes negotiation and SignalR JSON WebSocket transport, lobby and server-command UI, sequence-checked public/private projections, and timed authorized card reveals. On 2026-11-26 the project compiled in Unity 6000.6.10f1, all 12 Play Mode tests passed, and an ARM64 IL2CPP development APK was built, installed, and launched on one physical phone. Live server connectivity, touch interaction, and two simultaneous Unity clients remain unverified; the server's .NET integration test is not proof of Unity transport compatibility.

## P3B-2 UI status (2026-12-03)

Implemented in source:

- Select and throw a hand card during an open reaction window with a fresh command ID and the current server reaction-window ID. Done is irreversible in the UI, expired windows lock the controls, and the display shows the ordinary rank or both public Queen ranks without validating matches locally.
- Render Jack/Queen own-card targets and King's own/opponent positions, with authorized temporary private reveals and server-provided deadlines.
- Show current player counts/scores/penalties, draw and discard tops, final-turn queues, and the server's completed-round caller, revealed hands, base/adjusted/cumulative scores, and match winners. Completed-round results remain visible through the next-round projection.
- Keep large hands in a horizontal touch-scroll area and lock action controls while a command is pending; only that command's accepted response re-enables them.

Validation performed for this update:

- `dotnet run --project tests/Alzheimer.SmokeTests -c Release` — passed, 1,869 assertions.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release` — passed, 216 assertions.
- `dotnet build server/Alzheimer.Server -c Release` — passed, 0 warnings and 0 errors.
- `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx -c Release` — generated Unity client/test/editor C# assemblies compiled, 0 errors. This is not a Unity Editor build or Play Mode test; the first fresh compile reported existing Unity serialization analyzer warnings in protocol DTOs.
- The server was started on `http://0.0.0.0:5050`; `GET /health` returned `{"status":"ok","service":"Alzheimer.Server","phase":"authoritative-multiplayer"}`.
- A Unity batch Play Mode invocation produced neither the requested log nor test-results XML, so it is **not counted as a pass**. The Unity Play Mode suite and its optional live SignalR test remain unverified.
- No Android build/device run or two-real-Unity-client match was performed. P3B-2 is not complete and is not ready to merge.

For a licensed Unity Editor, the new live transport test can be enabled by setting `ALZHEIMER_TEST_SERVER_URL` to the server URL before running the Play Mode suite. It validates one Unity client's connect/create-room flow only; it is not the two-client round acceptance test.

## Create the Unity application

The generated Unity project is at `client/Alzheimer.Client`.

1. Open Unity Hub and choose **Open** -> `D:\Users\abdal\Desktop\Alzheimer\client\Alzheimer.Client`.
2. Use Unity **6000.6.10f1**. Let Package Manager restore packages.
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.
4. Enter your name, choose **CONNECT**, then create a room or join with its code. The mobile server address is fixed to `https://alzheimer-server.onrender.com` and cannot be edited; saved server addresses are ignored.
5. Once two players are present, the host chooses **START MATCH**; both clients enter GameTable automatically. Select two hand cards and confirm the initial peek. During a turn, **DRAW CARD** automatically shows the private draw for five seconds; discard it, keep it in a selected hand slot, or activate an available ability. Then choose **END TURN** or **CALL ALZHEIMER**. See the validation record for checks already completed and live cases still pending.

The UI uses uGUI, a 1920×1080 Scale With Screen Size canvas, safe-area handling, and landscape layout (owner decision 2026-12-03). The table and hand occupy the left side, with actions on the right. Cards have rounded ivory faces, red/black suit symbols, corner ranks, number pips and patterned opaque backs. Hand identities remain hidden except during short authorized reveals. The starter script remains outside the Unity project for reference; the runtime UI is implemented in `Assets/Scripts/UI/`.

## Android build

1. In Unity Hub, open the project and install Android Build Support with SDK/NDK and JDK if prompted.
2. Install Android 8.0/API 26 or newer SDK support.
3. Enable USB debugging on the phone and accept the computer authorization prompt.
4. In Unity use **File -> Build Profiles**, select Android, switch platform, then build.
5. Automated build from Windows PowerShell:

```powershell
cd D:\Users\abdal\Desktop\Alzheimer\client\Alzheimer.Client
.\build-android.ps1
```

If the Unity executable is not auto-detected:

```powershell
.\build-android.ps1 -UnityExe "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe"
```

If batch startup fails its headless entitlement check while the interactive Editor
accepts your Personal license, append `-Interactive` to use that license path.

The development IL2CPP/ARM64 APK is written to `D:\Users\abdal\Desktop\Alzheimer\builds\android\Alzheimer.apk`.

To install over USB:

```powershell
adb install -r D:\Users\abdal\Desktop\Alzheimer\builds\android\Alzheimer.apk
```

Generated `Library`, `Temp`, `Logs`, build folders, APK/AAB files, and caches are excluded by `.gitignore`.

### Google Play bundle (local release signing)

The new `Play` profile builds a separately packaged, upload-key-signed Android App Bundle without changing either legacy APK workflow. The initial proposed Play identity is `com.abdojat.alzheimer`, version 1.6.2/code 10; check package availability before registering it in Play Console. The existing APK package and v1.6.2 GitHub release are unchanged. See [Google Play release engineering](docs/GOOGLE_PLAY_RELEASE.md) for private key creation, build commands, verification, internal testing and remaining release gates. This is implementation, not evidence that Unity has built or Play has accepted an AAB.

## Suggested repository layout after importing Unity

```text
Alzheimer/
├── client/Alzheimer.Client/          # actual Unity project, created with Unity Hub
├── core/Alzheimer.Core/             # pure rules library
├── server/Alzheimer.Server/         # multiplayer server
├── tests/Alzheimer.SmokeTests/      # initial test runner
├── docs/Alzheimer_Card_Game_Rules_v1.1.md
└── README.md
```

## Roadmap

The current implementation status and P1/P2A/P2B/P2C acceptance boundaries are tracked in [docs/DEVELOPMENT_ROADMAP.md](docs/DEVELOPMENT_ROADMAP.md). P1 provides deterministic ordinary turns; P2A adds abilities; P2B adds deterministic reactions; P2C completes final turns, exhaustion/scoring, match progression, and round reset. Unity connectivity and production concerns follow in P3/P4.

## Key implementation rules

- Only server holds actual hidden card identities. Never send other players' card identities to the clients.
- Track **knowledge per player/card-position**, not just a `faceUp` Boolean. A card replacing a hand card is face down even when its owner knows what it is. Receiving a card via King makes it unknown.
- Assign a stable ID to every physical card so 4 decks can have identical rank/suit copies.
- Use a per-room lock/serialized action queue for simultaneous throws. No player has priority by game rule, but the server must decide an order deterministically.
- Server-side absolute UTC deadlines govern ability/reaction timers; clients only display them. The core engine enforces both P2A ability and P2B reaction deadlines.
- Persist a match state transition/event log before adding real-money or ranked play. Do not rely on Unity physics/network sync for this card game.
- Confirm all special edge cases against `docs/Alzheimer_Card_Game_Rules_v1.1.md`. P1–P2C are implemented in the pure C# engine; server gameplay/networking is implemented and integration-tested; live Unity multiplayer validation remains outstanding.


### Round-table redesign ? Milestone A (2026-12-03)

Branch: `feat/unity-round-table-animations`. Spatial oval table and reusable
`RoundTableLayout`, `PlayerSeatView`, and `SeatLayoutCalculator` now render all
public hand positions around a uniformly spaced ellipse. The local stable player
ID rotates presentation to the bottom without changing authoritative order.
Cards remain upright and hidden; local temporary reveals reuse the existing
private projection. Variable hands overlap within their seat and impose no rule limit.

Actual checks: Unity 6000.6.10f1 interactive Play Mode, 34 passed / 0 failed /
2 intentional skips (live URL unset; manual-device harness), evidence
`builds/validation/roundtable-a2.xml`. Smoke: 1,869 assertions; SignalR integration:
216 assertions; server Release build: zero warnings/errors. Integration/build used
`--artifacts-path D:/Users/abdal/Desktop/Alzheimer/builds/roundtable-dotnet`.
First Unity run exposed ten-seat overlap and a roster-less old fixture; both fixed
before the passing run. Android/device acceptance, direct King targeting,
magnifier, animation and polish remain subsequent milestones. No rule changes.


Round-table Milestone B: King targets are selected by tapping own then opponent
cards and confirming; Cancel clears both. Public updates invalidate the target,
confirmation checks indices/deadline/pending state, and the original v1 command
is retained. Background taps clear uncommitted selection. A 450 ms long press
shows an opaque magnifier with player/position only and suppresses accidental tap;
release, exit and state changes dismiss it. The side controls remain phase-specific.
Unity interactive Play Mode: 34 passed, zero failed, two intentional live/manual
skips (`builds/validation/roundtable-b.xml`). Phone detected via bundled ADB;
redesigned APK and live retest still pending.


Round-table Milestone C: bounded pooled card motion (48 visuals maximum) now
consumes confirmed public transitions, coalescing obsolete sequences with no input
or timer delay. Deal staggers 12 ms per card; movement 230?320 ms; King opposing
curves 460 ms; authorized local face presentation 250 ms. Discard faces come only
from the public pile; swaps and penalty cards stay opaque. Call/round banners and
reduced-motion skipping are available. An optional protocol-v1 `presentation`
field supplies accepted action endpoints because legacy ability events omit
King targets. It contains action/player IDs/indices only; no core/rulebook changes.
Unity 6000.6.10f1 Play Mode: 36 passed / zero failed / two intentional skips
(`builds/validation/roundtable-c2.xml`). SignalR integration: 217 assertions,
including public King endpoint metadata and existing serialized privacy checks.
IL2CPP linker preserves the added DTOs. Device motion/UX acceptance remains open.


Round-table Milestone D: results moved to a separate dismissible scroll overlay;
local seats are larger, turn outlines pulse with a textual TURN indicator, and
hand reflow takes 180 ms. Local settings control reduced motion, sound, clamped
volume and opt-in vibration. Ten original synthesized WAVs have redistribution
permission in `Assets/Resources/TableAudio/LICENSE.txt`; Unity's built-in audio
module is enabled (package lock generated by Editor). Android vibration is 12 ms,
rate limited and guarded for unsupported platforms; build processing adds VIBRATE.
Unity interactive Play Mode: 37 passed / zero failed / two intentional skips
(`builds/validation/roundtable-d5.xml`). Endpoint regression uses 0.001 canvas-unit
RectTransform tolerance after explicit destination snapping. An intermediate
reflow compile error was corrected before this pass. Android and live validation
are still pending; audio/haptic feel and device performance are not established.


Round-table Android acceptance progress: fresh ARM64 IL2CPP development build
passed after enabling the built-in Android JNI module for haptics. APK 57,910,563
bytes, SHA256 `A981967FC1954618EB8C2254FF2632021163BD65BA02982C0430910FC29A594D`.
Freshness and explicit Unity success marker verified; bundled ADB install returned
Success and Android 16 phone 2502FRA65G launched the landscape app. Main-menu
screenshot was inspected. This is not yet a redesigned scored multiplayer pass.
The build wrapper now rejects stale APKs when interactive Unity exits 0 despite
player compile failure. Full Editor retest: roundtable-e.xml, 37 pass / 0 fail /
2 intentional live/manual skips. See docs/ROUND_TABLE_REDESIGN.md for evidence.


Live acceptance exposed a lobby UX/state regression: the menu had no Leave Room,
while old public/private sequence counters survived leaving. The fix adds an
explicit Leave Room action and pending/membership locking, fully clears closed
room state and ignores retired-room messages. Unity full suite:
`roundtable-room-fix.xml`, 38 passed / 0 failed / 2 intentional skips. SignalR
integration: 219 assertions, including leaving and joining another lobby on the
same connection and removal of an empty departed lobby. Fresh room-fix APK build
is in progress. Actual redesigned scoring remains unverified: manual attempts
reached peeks/Android turn but did not produce completed-round XML.


The room-fix APK also built and installed successfully: 57,910,895 bytes,
SHA256 `2617B7D6B72C4410AB52C7284D5CDB0000E3B03DC353E5E9A8E195C950D21354`.
Live Leave Room/scored-round retest is pending owner operation. Nothing pushed or merged.


Owner-requested redeployment of the room fix: bundled ADB install returned Success
again and standalone `am start` launched the latest APK. Actual scored-round and
special-ability acceptance remain open; see ROUND_TABLE_REDESIGN.md for the full record.

Android launcher icon setup (2026-12-03): official artwork is
`Assets/Art/Icons/AlzheimerAppIcon.png`. Unity Player Settings now assign both
adaptive layers at all six densities; the Android build callback generates legacy
fallback resources because Unity 6000.6 removed the old legacy/round settings.
The fresh ARM64 development APK built and installed successfully; the new icon
was visually verified on the phone home screen; the owner confirmed app-drawer visibility.
See the Android launcher icon record in [the roadmap](docs/DEVELOPMENT_ROADMAP.md)
for commands, resources, safe-area sizing and evidence.

Web server URL: edit the repository-root .env (copy .env.example for a fresh checkout), then restart the web dev server or rebuild. See docs/WEB_CLIENT.md.
Server CORS: edit ALZHEIMER_ALLOWED_ORIGINS in the same root .env (comma-separated browser origins), then restart the server. Hosting settings take precedence.

Mobile menu update (2026-12-03): Android automatically connects to the fixed
hosted server and retries every five seconds while the menu is open. The server
address is hidden; Create/Join wait for a connection. Editor retains Connect for
development. Hand cards are slightly larger, with raised, outlined action buttons
and distinct pressed/disabled colors. See the roadmap for validation.


Mobile readability and information popups (2026-12-03): clickable menu, action
and settings buttons now use yellow with dark labels; the disabled tint is
unchanged. Local hand seat scale increases from 1.18 to 1.38 (about 17% larger
cards with the same spacing and bounded overlap). Important input errors,
rejected actions, room closure, lost table connection and Alzheimer calls open
an opaque information dialog. Tap outside to dismiss; taps inside are consumed.
Caller notices are deduplicated per round and use public information only.
No gameplay rules changed.
Validation: `dotnet run --project tests/Alzheimer.SmokeTests` passed 1,869
assertions. Unity 6000.6.10f1 batch Play Mode (`-runTests -testPlatform PlayMode`)
passed 44 tests, zero failures, two opt-in skips; evidence:
`builds/validation/mobile-yellow-popups.xml` and accompanying log.
Standalone `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx -c Release`
failed because Unity's generated Temp assembly-attributes source was missing;
Unity compilation and Play Mode completed successfully.
Physical-phone appearance and touch acceptance remain pending.


Mobile UI update (2026-12-03): active buttons are yellow with dark labels;
disabled tint is unchanged. Local hand scale increases from 1.18 to 1.38.
Important errors, room closure, connection loss and Alzheimer calls open dialogs
that close on an outside tap and consume inside taps. Caller notices appear
once per caller per round. Gameplay rules are unchanged.
Validation: `dotnet run --project tests/Alzheimer.SmokeTests` passed 1,869 assertions.
Unity 6000.6.10f1 batch Play Mode (`-runTests -testPlatform PlayMode`) passed
44 tests, zero failures, two opt-in skips (builds/validation/mobile-yellow-popups.xml).
Standalone `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx -c Release`
failed on a missing generated Temp assembly-attributes file; Unity compilation
and Play Mode succeeded. Physical-phone appearance and touch checks are pending.
Android build: `./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'` succeeded with the fresh APK check; output `builds/android/Alzheimer.apk`. No phone installation performed.

Web King-swap feedback now dismisses automatically after five seconds (2026-12-04).

Android now has a saved English/Arabic selector on the main menu and in table
settings. Arabic label support is in progress; dynamic messages and physical
phone layout validation remain pending. See docs/DEVELOPMENT_ROADMAP.md.
Android language validation (2026-12-04): Unity Play Mode passed 51 tests, zero
failures, two skips. A fresh APK built, installed and launched on the connected
phone. Arabic visual/touch acceptance remains pending.

Mobile language fixes (2026-12-04): moved the language selector to the upper-left
menu corner, clear of decorative cards and room controls. Added Arabic control,
validation, turn, countdown, result and settings-toggle translations.
Validation: core smoke 1,869 assertions; Unity Play Mode 52 passed, zero failed,
two opt-in skips. See docs/DEVELOPMENT_ROADMAP.md. No fresh APK/device check.
# Android stabilization (2026-12-05)

Android now accepts FinalPhase draw-pile clicks, dispatches argument-free
RoomClosed events, applies rejected-command snapshots, and gates gameplay on
coherent public/private projections. Connection loss and suspension retire the
unsupported session; commands and lobby operations have correlation guards.
Development and non-development release APK modes are explicit.

See [the issue register and executed evidence](docs/ANDROID_STABILITY_AUDIT.md)
and [the parity/acceptance matrix](docs/ANDROID_TEST_MATRIX.md). Full production
stability acceptance, including the device multiplayer soak, remains open.

Android v1.5.1 (version code 6) packages the stabilization fixes. Unity regressions:
99 passed, 0 failed, 1 opt-in skip. Both APK modes built. The owner-stopped phone/
deployed-browser run completed 19 scored rounds and 10 matches in 12 min 22 s;
60-minute and broader production acceptance remain open. See the audit for
artifact hashes, precise device evidence and remaining limits.
