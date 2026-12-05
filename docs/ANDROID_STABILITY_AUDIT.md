# Android stability audit — 2026-12-05

Status: stabilization slices implemented; broad production acceptance remains open. This is not a claim that
all production acceptance criteria have been met or that the APK is crash-free.
Unity remains 6000.6.10f1 (40e81493c67d), Newtonsoft package 3.2.2, Input System
1.20.1, uGUI 2.6.0. No gameplay rules, server, web source, scenes or existing
asset GUIDs were changed. The checkout was clean at the start.

## Architecture and boundaries

Android uses a persistent NetworkManager with a custom SignalR JSON transport,
private per-connection projections and uGUI screens. The ASP.NET hub serializes
room actions through LobbyStore and delegates rules to AlzheimerRoundEngine.
The Next.js client uses the official SignalR JavaScript client and Zustand.
The v1.1 rulebook, including the owner's fresh-match restart decision, remains
authoritative; the web client is a behavioral reference, not a rules authority.

Public broadcasts, private broadcasts and invocation completions can interleave.
A private projection includes its complete public projection. Android now commits
that pair before UI notifications. A newer public-only projection disables
actions until the matching or newer private projection arrives. Stale/duplicate
private updates cannot render an older public table. Motion has a separate
sequence gate. A full private snapshot safely bridges sequence gaps; incomplete
synchronization lasting 15 seconds retires the connection.

There is no protocol match GUID, versioned lobby roster or explicit snapshot
fetch API. Room player IDs, connection generation, local room epoch and monotonic
room update sequence provide the existing identity boundary. Adding protocol
identity/version fields or genuine reconnection remains separate shared work.
The server deliberately abandons an active room when any player disconnects.
Android now retires its session on application pause rather than pretending it
can restore that room. Brief focus changes alone do not imply disconnection.

## Issue register

Paths below are relative to `client/Alzheimer.Client/Assets/` unless specified.
"Confirmed" means source-level defect; it does not imply a native crash was
observed. No native crash was reproduced during the baseline.

| ID | Severity / class | File and affected method | Reproduction / root cause | Implemented change | Regression / verification |
| --- | --- | --- | --- | --- | --- |
| A01 | Critical, confirmed soft lock | UI/GameTableScreen.cs draw click, RenderActions | FinalPhase on local turn; handler allowed only AwaitingDraw | One CanDraw predicate for button and click; coherence, membership, transport, draw count, match and pending guards | Controlled wire test plus LiveFinalTurnTests actual table against the production hub/engine through scoring; passed |
| A02 | High, confirmed lifecycle | Networking/NetworkManager.cs ProcessServerInvocation | Serialized RoomClosed arguments=[] was rejected before target dispatch | Dispatch argument-free event separately; payload validation per known target | SerializedRoomClosedTraversesFrameAndQueuedDispatch; passed |
| A03 | High, confirmed desynchronization | NetworkManager.InvokeCommandAsync | Rejected response with newer state returned before applying snapshots | Apply response state before rejection; correlate command, epoch and generation | Real serialized completion in FinalTurnTransportTests plus newer/stale response unit fixture; passed |
| A04 | High, confirmed inconsistent rendering | ApplyPrivateState, GameTableScreen | Public advances while old private view renders actions | Coherent pair promotion; disable actions on mismatch; discard older private projections | Both public/private orders, all six public/private/response permutations and duplicate/stale snapshots; passed |
| A05 | High, confirmed stale controls | HandleConnectionEnded, HandleConnectionStatus | Clean socket Close produces no English 'Connection lost:' prefix | Typed ConnectionState events; clear membership, snapshots, pending requests and UI on every shutdown | Real connection creation, real hub RoomClosed, and clean server WebSocket Close fixture passed; other interruption cases pending |
| A06 | High, preventive race fix | ConnectAsync finally, CleanupConnection | Old finally could reset new connecting flag; cleanup could cancel new pending tasks | Generation-gated flags; pending failure under connection resource lock; captured token before awaits | Pending cancellation, suspension and old-generation callback tests passed; exhaustive race stress pending |
| A07 | High, preventive timeout bounds | SendFrameAsync, ReceiveAsync | Gate/send and CloseOutputAsync could wait indefinitely | 10s send/gate, 3s serialized close, 30s socket connect, existing 10s negotiate/handshake and 30s invocation | Compile and transport tests; dropped-ACK timeout fault suite pending |
| A08 | High, confirmed pending risk | GameTableScreen.SubmitCommand | UI render exception before network submission leaves permanent pending flag | Submit before optional rendering; correlated terminal notifications isolated from presentation subscribers | Wire UI test passed; injected renderer-exception case pending |
| A09 | High, preventive unknown outcome | InvokeCommandAsync | Timeout cannot prove server rejected action | No automatic command retry; retire transport/session | Source path implemented; deliberate lost-ACK run pending |
| A10 | High, confirmed stale leave state | LeaveRoom, LeaveTable | Navigation immediately retained prior active-match state | Retire local room before navigation; bounded leave invocation; disconnect on failure | Room cleanup and 100 full menu/table/menu round trips (200 transitions) passed; delayed leave ACK matrix pending |
| A11 | High, preventive lobby correlation | InvokeLobbyAsync, BeginLobbyOperation | Duplicate Create/Join/Start; late response after leave | Explicit lobby-operation state and epoch guard; early game snapshots retained until local identity established | Real production-hub create passed; join/start interleaving fixture pending |
| A12 | High, preventive lifecycle | NetworkManager.OnApplicationPause | Socket and private UI could survive unsupported suspended session | Explicit session retirement on pause, no reconnect fiction; menu retries fresh connection | Simulated suspension passed; physical menu Home/resume attempted, system SwipeUpClean recorded; active-match device tests pending |
| A13 | High, confirmed allocation risk | ValidatePublicView, ApplyPrivateState, PlayerSeatView.Reconcile | Malformed counts/null slots could allocate arbitrarily or throw in rendering | Bound players 2–10, pile/hand cards 216, unique IDs, enums and private slot/index/count validation | Negative counts, null/duplicate players and unknown phase/rank/suit tests passed; remaining malformed payload permutations open |
| A14 | Medium, confirmed singleton risk | UI/SceneBootstrap.cs EnsureManagers | Arbitrary FindObjects order could destroy persistent Instance | Preserve actual Instance, immediately deactivate duplicate managers/event systems | 100 full menu/table/menu round trips (200 transitions), plus inactive-singleton regression, passed |
| A15 | Medium, confirmed subscription risk | GameTableScreen, MainMenuScreen, CardInteractionController | Disable unsubscribed without restoring; repeated Initialize retained listeners | Idempotent initialization, OnEnable subscription restoration, explicit card-controller unsubscribe | Scene transitions and ten menu disable/enable cycles with bounded listeners passed; Android-specific retry resume needs device acceptance |
| A16 | Medium, preventive touch | CardMagnifierGesture | Different pointer could dismiss/steal another gesture | Pointer ownership, revision cancellation, pause/disable cleanup | Existing drag/drop revision tests updated to issue PointerDown; passed |
| A17 | Medium, confirmed private reveal timing | GameTableScreen.HandlePrivateState | Unrelated private update consumed pending Jack/initial reveal request | Consume only correlated accepted response; older acknowledgment requires matching current physical card IDs | Initial peek through real UI/engine and late-ack unchanged/moved-card fixtures passed; full multi-command Jack permutations pending |
| A18 | Medium, confirmed missing reveal | NetworkManager, AlzheimerProtocolV1, GameTableScreen | Incorrect reaction makes card known but did not trigger temporary reveal | Match event sequence to entitled private state; support events in invocation response and either broadcast order; reveal only event index | Dedicated incorrect-throw reveal tests passed in both public/private arrival orders, with duplicate and opponent-event suppression |
| A19 | Medium, preventive clock handling | ServerUtcNow, GameTableScreen timers | Phone wall clock changes alter countdowns/reveal duration | Negotiation HTTP Date anchor, monotonic Stopwatch elapsed thereafter | Editor fixtures at +/-6 hours passed. HTTP Date has second precision and latency uncertainty; physical clock adjustment not run |
| A20 | Medium, preventive queue bound | NetworkManager.Update / RunOnMainThread | Unlimited queued work and drain could grow memory/stall a frame | 2048 queued actions maximum, 128 per frame; overflow retires session rather than silently continuing with missing state | Compile; burst/performance measurements pending |
| A21 | Medium, build reliability | Editor/BuildAndroid.cs, build-android.ps1 | Every APK used development/debug flags | Explicit development/release, HTTPS release endpoint validation, build-time resource URL, native symbols and existing freshness marker/hash checks | Fresh builds pending below; production signing must be supplied externally |
| A22 | Medium, observability | Networking/ClientDiagnostics.cs | No bounded session diagnostic export | 256-entry/4096-character JSONL ring; commit/build/device metadata, phases, sequences, scenes and outcomes; managed failure type/stack persistence; settings export | Bounded structured export regression passed; no raw DTOs, names, URLs, credentials or card identities logged |
| A23 | Low, preventive compatibility | SafeArea.Apply, GameTheme.FontFor | Zero-sized window divides by zero; Arabic font missing | Guard zero dimensions; Arabic falls back to body/built-in font | Existing font/layout tests; full missing-resource fixture pending |
| A24 | Medium, CI gap | .github/workflows/android.yml | Existing CI omitted Unity/Android | Manual workflow for activated Windows unity-android runner; Play Mode XML gates, both APK modes and artifacts | Authored; not run on GitHub |
| A25 | Medium, confirmed late-reveal loss | NetworkManager.IsAcknowledgedCardCurrent, GameTableScreen.HandleCommandAccepted | Newer private snapshot can precede an accepted peek/Jack acknowledgment | Preserve acknowledgment projection; reveal only matching current physical IDs in the same round, without regressing state | Both unchanged/moved-card late-acknowledgment fixtures passed; older snapshots cannot regress sequence |
| A26 | Medium, confirmed retry lifecycle | MainMenuScreen retry coroutine | Disabling a menu stops its coroutine; Start does not rerun on re-enable | Own/start/stop retry coroutine explicitly; visible localized Connect retry; operation-aware lobby controls | Menu disable/enable and terminal-state regression passed; Android cold startup validation below |
| A27 | Medium, confirmed stuck Start | MainMenuScreen.HandleRejected | Start was disabled before submission but not restored on deterministic rejection | Recompute host readiness from current lobby on rejection | Rejected-start retry fixture passed |
| A28 | High, confirmed inactive singleton hazard | SceneBootstrap.EnsureManagers | Inactive unawakened components exist while Instance is null | Create/activate actual valid singleton, then deactivate and remove duplicates | Inactive-manager regression passed; actual active singleton retained |
| A29 | High, confirmed rendering regression | GameTableScreen.RenderHand | A command completion between newer public/private updates could redraw older hand positions | Refuse hand rendering from an obsolete embedded public projection | Cross-sequence acknowledgment-gap regression passed |
| A30 | High, build provenance | build-android.ps1 | Fresh APK timestamp alone cannot detect C# edits after compilation begins | Hash runtime/Editor C# before/after build and reject changes; embed commit plus dirty marker | Two overlapping source edits were correctly rejected; final builds below |

| A31 | Medium, confirmed Arabic clipping | MainMenuScreen, GameTableScreen, RoundTableLayout | Arabic font line metrics exceeded fixed heading/settings boxes and generated zero glyph vertices | Bounded best-fit sizing within existing layout | Arabic CanvasScaler glyph regression passed; final phone check recorded below |
| A32 | Medium, confirmed late incorrect-reaction reveal loss | NetworkManager, GameTableScreen | Rejection acknowledgment arrives after a newer snapshot; generic modal covers returned-card reveal; unrelated snapshots clear it | Correlate acknowledgment/event to unchanged physical card; preserve original reveal deadline; expected wrong-throw feedback avoids modal | Unchanged/moved-card, unrelated-snapshot/deadline and popup regressions passed |
| A33 | High, malformed projection boundary | NetworkManager.ValidatePublicView / ValidateCard / Update | Individually bounded hands can exceed the physical deck; invalid identity may reach UI; queued DTO validation exception leaves stale session | Aggregate count bounded by decks x54; require physical IDs; malformed queued projections retire session; isolate each status/lifecycle subscriber | Aggregate count, invalid decks and missing-ID validation regressions passed; complete malformed-wire permutations remain open |
| A34 | Low, observed lifecycle presentation defect, open | NetworkManager.HandleServerRoomClosed / MainMenuScreen.HandleRoomClosed | Disconnect/pause while no room is active can still display a generic active-match-ended notice | Not changed in this release; dismissing the notice restores normal controls | Observed on physical idle-menu screen-lock/resume; focused correction remains open |

## Evidence and limits

Initial shared baseline executed successfully:

- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests`: 259 assertions.
- In `web`, `npm test -- --reporter=dot`: 44 tests across six files.
First post-change client compile: `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx --nologo` passed with zero errors and 25 existing Unity-serialization analyzer warnings for Newtonsoft DTOs.

Final executed Unity run: **99 passed, zero failed, one opt-in physical-device
round skipped** (100 total). `builds/validation/stability-final.xml` and
`builds/validation/stability-final-tests.log` contain evidence. Command:

```powershell
Unity.exe -batchmode -nographics -projectPath D:/Users/abdal/Desktop/Alzheimer/client/Alzheimer.Client -runTests -testPlatform PlayMode -testServerUrl http://localhost:18765 -testResults D:/Users/abdal/Desktop/Alzheimer/builds/validation/stability-final.xml -logFile D:/Users/abdal/Desktop/Alzheimer/builds/validation/stability-final-tests.log
```

The local server was launched with
`dotnet run --project server/Alzheimer.Server --no-launch-profile --urls http://localhost:18765`.
The controlled TCP/WebSocket fixture serves real negotiation, handshake and completion frames without computing scores. Separately, `LiveFinalTurnTests.ActualTableCompletesFinalTurnAgainstProductionEngine` clicks the Unity table controls against the real production hub/store/engine, receives real scores and verifies RoomClosed after the peer disconnects. Existing server integration tests also exercise complete rounds/matches and scoring.
The first fixture used an unimplemented Mono HttpListener WebSocket upgrade;
the replacement drains the negotiation body before closing its HTTP connection.
Neither fixture failure was an Android app crash. Earlier runs also exposed
an old malformed test projection and missing PointerDown in a gesture fixture;
these tests were corrected to represent valid input. Introducing the server-clock anchor also required expiration fixtures to use that clock instead of wall time; a fixture variable typo caused one compile failure and was corrected before the passing final run. These intermediate failures remain in the numbered validation logs.

An earlier development APK from this work was built, installed with `adb install -r` (Success), launched
with `am start` and connected to the hosted HTTPS server on Android 16/model
2502FRA65G. Screenshots are `builds/validation/android-stability-launch.png` and
`android-stability-connected.png`. Captured filtered logcat contained no matching
FATAL EXCEPTION, Fatal signal, ANR or managed Exception entries in this short run.
A later process disappearance was investigated with
`adb shell dumpsys activity exit-info com.yourstudio.alzheimer`: the OS reported
`reason=13 OTHER KILLS BY SYSTEM`, `description=SwipeUpClean`, not an app crash.
A subsequent launch succeeded. This does not establish active-match resilience.

The initial touch/key injection attempt was rejected by the OEM with
`SecurityException` / `INJECT_EVENTS`. The owner subsequently enabled USB debugging
security settings. Actual ADB touch gameplay then succeeded; this blocker is resolved.
No security permission bypass was attempted.

`dumpsys meminfo` samples reported TOTAL PSS 392270 KB at launch and 435772 KB
after resume. These are uncontrolled samples of one development build, not
proof of a leak or a performance improvement. A later idle sample found no
process after the device cleared the app. These early samples did not measure Unity CPU frame time or GC. Sustained-device results are recorded below.

Both initial APK modes built with native symbol ZIPs. The initial non-development
manifest omitted debuggable and cleartext flags; final release explicitly disables cleartext traffic and retains INTERNET/VIBRATE,
SDK26 minimum, SDK36 target, ARM64 and version 1.5.0/code 5. `apksigner verify
--print-certs` confirmed the machine's Android Debug certificate: this is a
non-development test build, not production distribution signing. No signing
keys or passwords were added. Final rebuilt hashes/results follow below.

Open acceptance includes exhaustive fault injection, cross-generation and multi-sequence command/snapshot
permutations, Android/Android scored matches, complete phase coverage on
device, ten seats/four decks, Android CPU/GC profiling,
clock skew, native crash symbols investigation, notification/network-switch and
low-memory scenarios. Do not infer these passed from Editor tests or APK launch.


## Final automated verification

- `./client/Alzheimer.Client/test-unity.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe' -TestServerUrl http://localhost:18765 -ValidationName stability-final`: **99 passed / 0 failed / 1 manual-device skip**. The wrapper rejects failed, empty or stale XML results.
- Final `dotnet run --project tests/Alzheimer.SmokeTests`: **1,869 assertions passed** (`builds/validation/stability-smoke.log`).
- Final `dotnet run --project tests/Alzheimer.Server.IntegrationTests`: **259 assertions passed** (`builds/validation/stability-server.log`).
- In `web`, `npm test -- --reporter=dot`: **44 passed**; `npm run test:e2e`: **9 passed**; `npm run build`: **passed**. Web source and shared backend were unchanged.
- Release HTTP endpoint rejection was executed: `build-android.ps1 -BuildMode Release -ServerUrl http://localhost:18765` refused the URL before launching Unity.
- `git diff --check`: final result recorded with APK evidence below.

The build wrapper now records source hashes and refuses success if runtime or
Editor C# changes while Unity compiles. Existing APK timestamp and build-marker
checks remain, with separate output names and SHA-256 sidecars per build mode.
The Editor remains pinned to 6000.6.10f1; bundled NDK is r27c
(27.2.12479018), JDK Temurin 17.0.21+9, SDK/build-tools 36.0.0, Gradle 9.3.1.
No SDK, Unity or package upgrades were performed. Builds use available local
caches; a deliberately empty-cache build was not performed.

Diagnostics include version/device/OS, Git commit with a dirty marker and Unity build GUID, connection generation/state, room epoch, game phase, public/private sequences, command IDs/outcomes/unknown outcomes, scene loads, managed failure types/stacks and memory pressure. The 256-entry ring limits each metadata entry to 4096 characters, uses explicit JTokens for IL2CPP, and saves managed-failure history with a one-second throttle. Settings exports the JSONL file; it can be retrieved with `adb pull /sdcard/Android/data/com.yourstudio.alzheimer/files/android-diagnostics.jsonl`. Native crashes still require logcat/OS exit information and symbols. Detailed scene timing and measured frame/GC counters remain open; development-player export was driven by touch and pulled from the phone; final release export acceptance is recorded below.
APK signing is still the local Android Debug certificate; production signing
and remote CI execution remain open. This is a substantial stabilization slice,
not completion of every row in the owner's comprehensive acceptance request.

## Executed physical multiplayer evidence

Device: Xiaomi 2502FRA65G, Android 16/API36, USB serial wglvtw79cikbvojv,
2400x1080 landscape. Hosted server: `https://alzheimer-server.onrender.com`;
deployed web client: `https://alzheimer-web-hdnk.onrender.com/en`. The hosted
revision was not exposed by health, so no remote commit provenance is asserted.

An intermediate development APK (SHA-256
`0204E032DBC7406C9BFC58F2EA63E741265DB7AAF5C9C13236F5D142F167005F`)
was installed and used for room 077670. A SignalR peer and actual native touches
completed initial peeks, draw/discard/end/reaction Done, then the native final
turn through real scoring: Android16, peer40, next round2. Screenshots:
`android-final-phase.png`, `android-final-draw.png`, `android-round-scored.png`.
Peer shutdown produced RoomClosed, hidden private cards and disabled controls
(`android-room-closed.png`). Touch-exported diagnostics contained 56 structured
records, embedded commit/dirty metadata and no physicalCardId/knownCard/token
fields (`android-device-diagnostics.jsonl`). This peer was a wire client.

A separate intermediate non-development APK (SHA-256
`88527D29D0EA3FB62C1C7D11D94EEF2535F9F42A5CA21B9B7ADDC8A43C9D8E48`)
was installed for room 093021 with the actual deployed browser UI. Both clients
performed peeks and normal turns; browser called and Android completed its final
turn. Both UIs showed browser base21/round21/total21 and Android
base23/round46/total46, followed by round2. Screenshots:
`android-release-draw.png`, `android-release-scored.png`, `browser-round-scored.png`.
These are earlier build hashes, not the final artifacts below.

The phone reproduced missing Arabic menu/table headings on the intermediate APK.
The final source fixes font metric clipping; full Arabic/RTL and keyboard/touch
acceptance remains broader than the focused heading check.

## Stabilization APK verification before version-only release packaging

Both modes completed the source-hash/freshness build gate using:

```powershell
./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe' -BuildMode Development
./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe' -BuildMode Release
```

| Artifact | SHA-256 | Executed device check |
| --- | --- | --- |
| builds/android/Alzheimer.apk | 8AB14C514AC68BF29F417DDEF60F16A28D324C8B22A3A0443F3780C05B7BCB50 | Installed successfully, launched, hosted connection, Arabic headings/settings volume visible, six-record structured diagnostic export |
| builds/android/Alzheimer-release.apk | 54A5C67CB90FB9CC81B514111BEC9F5A49572CD8EE3BB4DFD19D36D7C135684F | Installed successfully, launched; actual native/deployed-browser UI short run passed:122.58s, four scored rounds, one completed match, restart, Jack, two incorrect throws, two native calls and two native final draws |

SHA-256 sidecars and both native IL2CPP symbol ZIPs accompany these APKs.
Build logs: `builds/validation/stability-development-build.log` and
`stability-release-build.log`. Development launch/settings images:
`android-final-development-launch.png` and `android-final-development-settings.png`.
Fresh development export:`android-final-development-diagnostics.jsonl`.

`aapt dump badging` and `aapt dump xmltree` on this release confirmed package
com.yourstudio.alzheimer, version 1.5.0/code 5, ARM64, minimum26/target36,
INTERNET/VIBRATE, no debuggable flag and explicit usesCleartextTraffic=false.
Results:`stability-release-badging.txt`, `stability-release-manifest.txt`.
`apksigner verify --print-certs` succeeded with Android Debug certificate.

Soak fixture preparation exposed two harness failures, preserved as separate
run summaries: an instant ADB tap missed the match restart (two scored rounds,
one match, stopped after 94.06 s), and a lobby Start click preceded the native
roster update (no gameplay started, browser navigation timeout). The fixture
now used 120 ms stationary presses, bounded lobby-start retries and bounded
result-dismiss/restart attempts. The corrected two-minute run passed before
starting the 60-minute run. A subsequent 263.73-second attempt stopped at initial
peeking after five scored rounds/two matches; the driver was extended with
bounded control retries and native failure screenshots. The last run used 250 ms
presses, below the 450 ms card-magnifier threshold. These interruptions are not classified as app
crashes; the first initial-peek stall lacks a pre-teardown native screenshot,
so its cause remains uncertain. A misleading room-closed notice after disconnecting an idle menu was
also observed and remains a minor lifecycle presentation defect; dismissal
restores normal controls. Full acceptance remains open.

## Owner-stopped sustained device run

Command: `node scripts/android-browser-soak.cjs 131238 60`.
The owner explicitly stopped the test after **742.01 seconds (12 min 22 s)**.
Summary: `builds/validation/android-browser-soak/2026-12-05T15-33-27-241Z/summary.json`.
The requested 60-minute criterion was **not completed**. This run used the
non-development 1.5.0/code 5 APK with SHA-256
`54A5C67CB90FB9CC81B514111BEC9F5A49572CD8EE3BB4DFD19D36D7C135684F`.
Subsequent v1.5.1 packaging changes only version metadata and the build-script constants.

Observed through actual browser controls and native ADB presses:

- 19 scored rounds, 10 completed matches with restarts.
- 2 Jack and 1 Queen resolutions; 6 ability windows, 3 server expirations.
- 12 incorrect throws, 7 native calls, 12 native final draws and 2 reduced-motion changes.
- No King resolution or valid reaction throw occurred in this random sample.
- 12 OS memory samples: TOTAL PSS 328981-338571 KB (321.3-330.6 MiB), first 333004 KB,
  last 332637 KB. Process ID remained 20714. This short bounded sample does not prove
  absence of a leak. OS CPU readings were saved; Unity CPU frame time, GC allocation
  and object counts were not measured.
- App-process logcat: `builds/validation/stability-release-soak-logcat.txt`.
  Scan found zero matching FATAL EXCEPTION, Fatal signal, ANR in, Unhandled Exception,
  NullReferenceException, InvalidOperationException or E Unity entries in this capture.
  This is a bounded log observation, not a crash-free guarantee.

On stop, the browser closed and the native client received RoomClosed; the phone
could leave the table. The test-local server and logcat capture were stopped.
Original Android stay-awake setting 0 is restored after device checks. Remaining
acceptance includes 60 minutes, more devices, Android/Android, ten players/four decks,
complete phase/gesture/network-interruption and Arabic/RTL matrices, and Unity profiling.

## Published v1.5.1 artifact

The owner explicitly authorized stopping the soak, pushing changes, publishing a
new GitHub release and saving the new release APK to the Desktop.
The release was rebuilt with version **1.5.1 / Android code 6** using the release
command above. Runtime C# did not change after the device runs; only version
metadata and the build-script version constants changed for this package.
The final v1.5.1 APK was inspected, but no additional phone test or 60-minute
soak is claimed for its version-only repackaging.

- APK: `builds/android/Alzheimer-v1.5.1-android-arm64.apk`.
- Desktop copy: `D:/Users/abdal/Desktop/Alzheimer-v1.5.1-android-arm64.apk`.
- SHA-256: `8E4852D515F199E66772CECB72C10246A028AF90AA3BFA7BDD12527ACF0CAC5F`.
- Checksum: `Alzheimer-v1.5.1-SHA256SUMS.txt`, alongside APK on Desktop and in builds/android.
- Build log: `builds/validation/v1.5.1-release-build.log`.
- Symbols: `builds/android/Alzheimer-release-1.5.1-v6-IL2CPP.symbols.zip`.
- `aapt dump badging` confirmed 1.5.1/code 6, ARM64, minimum SDK 26 and target SDK 36.
- Desktop and build copies have identical SHA-256. Build freshness/source-hash checks passed.
- Runtime provenance embeds pre-publication checkout HEAD with `-dirty`; it is not
  represented as a clean release-commit build. Native symbols match the packaged APK.
- Production signing and remote Unity CI execution remain open. No server deployment
  command was issued.
