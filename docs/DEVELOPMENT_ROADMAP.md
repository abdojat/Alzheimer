# Alzheimer — implementation roadmap and verified status

## Accounts and friends development preview — 2026-12-19

- Added optional username/password accounts, friends, private and table chat,
  expiring lobby invitations and in-app notification badges to the server,
  browser and Unity source. Kept guest play and independent seat recovery.
  Create and join broadcasts now omit private reconnect tokens.
- [Database setup and feature checks](FRIENDS_AND_CHAT.md) cover the single
  server configuration for hosted PostgreSQL or local SQLite. The server
  creates the social tables at startup. Public deployment,
  background push after app closure, account lifecycle and moderation tools
  remain separate work.
- Added SignalR and Playwright coverage and Unity panel checks. The Unity
  Editor, ARM64 build and real mixed Android/web device checks remain pending.

## Git branching workflow — 2026-12-19

At the owner's request, Google Play release engineering PR #3 was merged into main
as the initial baseline; it did not publish an app. The three permanent branches
start at the same baseline including these workflow rules: development (tasks),
release (staging), and main (production-ready). Future features and fixes branch
from development and merge back into it. Promote development to release, then
release to main only when the owner requests the corresponding promotion. See
[the branching workflow](BRANCHING_WORKFLOW.md). Hosted CI now covers the three
long-lived branches; Unity validation remains manually dispatched on trusted
code. The initial baseline is an explicit exception to the usual production
gate: actual signed AAB, installation, 16 KB and Play acceptance remain pending.

## P4A — Google Play release engineering (v1.6.2)

Implemented on the release-engineering branch and merged by owner request on
2026-12-19, without modifying gameplay or the published v1.6.2 APK/tag:

- Separate Play build profile: proposed permanent package
  `com.abdojat.alzheimer`, version name 1.6.2, explicit first version code 10,
  API 36 target, API 26 minimum, ARM64 IL2CPP, HTTPS and AAB output.
- Existing Development/Release APK commands retain their current package,
  version code 9, debug signature, server and build modes.
- Play builds require a local clean checkout, an external keystore, a matching
  public certificate and masked password prompts; process-scoped signing
  inputs are cleared and Play output is staged until its signature verifies.
  This is not a guarantee of zero credentials in Unity/Gradle private intermediates:
  the owner must use an access-controlled disposable checkout.
- Explicit artifact allowlist for the existing manually dispatched licensed
  runner; no production signing secrets are allowed on that runner.
- Android/browser soak fixture accepts the Play package without changing its
  default legacy package or foreground safety check.

Executed in the cloud checkout substitute (no Unity, PowerShell or .NET installed):
`python scripts/test-play-bundle-verifier.py` passed all nine disposable Java
signature fixtures. `node --check scripts/android-browser-soak.cjs` passed.
The fixtures are synthetic archives, not player builds.

Hosted CI on implementation commit `76569a8b7980`:
- [Play build preflight](https://github.com/abdojat/Alzheimer/actions/runs/50377419376):
  passed PowerShell parsing and 13 wrapper preflight checks, nine signature
  fixtures, and soak harness JavaScript syntax.
- [.NET CI](https://github.com/abdojat/Alzheimer/actions/runs/50377419202):
  Core and Server builds passed; all 1,869 smoke and 271 SignalR integration
  assertions passed.

The licensed Unity profile self-check and actual player builds remain pending.

Still pending: licensed Unity compile/profile self-check and Play Mode run, fresh
legacy APKs, owner-created upload key, first actual AAB + bundletool metadata and
16 KB native-library validation, Play Console package registration/App Signing,
internal install and update, physical recovery and 60-minute mixed-platform soak,
and privacy/production approval. Do not equate packaging with P4 completion.

See [Google Play release engineering](GOOGLE_PLAY_RELEASE.md) for exact commands
and the owner-only release gates.

## v1.6.2 reconnection fixes

- Unity discards snapshots, pending commands and callbacks from the old
  connection while keeping the resume credential. It uses bounded retries and
  restores authoritative state before accepting gameplay commands again.
- The server publishes a new sequence with public and per-player snapshots
  during recovery, so connected players receive the adjusted timers as well.
  Recovery expiry closes the room and removes its memberships.
- Browser recovery retries when the old transport still holds the seat and
  clears cached state when the recovery window expires.
- Core smoke, SignalR integration, browser type checking and browser unit tests
  passed, along with all nine browser end-to-end scenarios. SignalR coverage
  includes restoring the reaction deadline on both clients and removing
  memberships after the recovery window expires.
- Unity Play Mode passed locally during stable-release validation below. Verify
  backgrounding, force-stop/relaunch and mixed Android–browser recovery on a
  physical device.

## v1.6.2 stable release - 2026-12-18

The existing [v1.6.2 release](https://github.com/abdojat/Alzheimer/releases/tag/v1.6.2)
is promoted from prerelease to the latest stable release at the owner's request.
The existing source tag and Unity 6000.6.10f1 Release-mode APK are preserved.
The uploaded [ARM64 APK](https://github.com/abdojat/Alzheimer/releases/download/v1.6.2/Alzheimer-v1.6.2-android-arm64.apk)
is 35,023,835 bytes; its
[SHA-256 checksum](https://github.com/abdojat/Alzheimer/releases/download/v1.6.2/SHA256SUMS-v1.6.2.txt)
is `e7e90fc19639824ed2ae126ca10a10f49ae65101da478289df0d4edd3d53bfbe`.

- `aapt` confirmed package `com.yourstudio.alzheimer`, version 1.6.2/code 9,
  ARM64, minimum SDK 26, target SDK 36, Internet/Vibrate permissions and
  landscape orientation. Release manifest cleartext traffic is disabled.
- `apksigner verify` passed using APK Signature Scheme v2. The APK is signed
  with the Android Debug certificate; production signing and Play Store
  readiness are not established.
- The uploaded APK was downloaded and its size and SHA-256 matched the local
  build. This packaging run did not include Unity Play Mode, device installation
  or gameplay acceptance.

Stable-release validation repeated on 2026-12-18:

- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release`:
  271 assertions passed.
- In `web/`, `npm run typecheck` passed and `npm test -- --reporter=dot`
  passed all 46 tests.
- Local APK SHA-256 matches the digest recorded by GitHub for the uploaded asset.
- Unity 6000.6.10f1 batch Play Mode: **101 passed, zero failed, three skipped**.
  Command: `Unity.exe -batchmode -nographics -projectPath
  D:/Users/abdal/Desktop/Alzheimer/client/Alzheimer.Client -runTests
  -testPlatform PlayMode -testResults
  D:/Users/abdal/Desktop/Alzheimer/builds/validation/v1.6.2-stable.xml -logFile
  D:/Users/abdal/Desktop/Alzheimer/builds/validation/v1.6.2-stable-unity.log`.
  This local run does not establish physical-device recovery or completion of
  the separately queued licensed-runner workflow.
- GitHub .NET CI passed for the tagged source commit `caf48979ddb6`;
  browser CI passed for the merged PR head `b0948be09230`.

Stable release status does not establish physical-device recovery, longer soak
acceptance or production signing. Those checks remain open.

## v1.6.1 Android prerelease - 2026-12-09

The Arabic RTL/bidirectional rendering correction and the previously merged
`feature/new-typography` and `feature/v1.6.0-stability-reconnection` work are on
`main`. Source changes are in commit
[5fb81f15494c](https://github.com/abdojat/Alzheimer/commit/5fb81f15494c).
This is a prerelease, not a claim that reconnect or gameplay acceptance is
complete.

Validation and delivery:

- Core smoke: `dotnet run --project tests/Alzheimer.SmokeTests` passed all 1,869
  assertions.
- In `web/`, `npm run typecheck` passed, `npm test -- --reporter=dot` passed all
  44 tests, and `npm run test:e2e` passed all nine scenarios.
- Unity 6000.6.10f1 focused `ClientLanguageTests`: 5 passed, zero failed.
- Full Unity Play Mode: 103 tests, 99 passed, 1 failed, and 3 skipped. The
  existing failure is
  `SceneBootstrapPlayModeTests.SuspensionRetiresMembershipAndOldGenerationCallbacks`;
  it expected a null lobby after suspension but received a `LobbySnapshotV1`.
  This known stability issue remains unresolved; no reconnection code was
  changed for the RTL correction.
- `git diff --check` passed.
- Release build command:
  `client/Alzheimer.Client/build-android.ps1 -UnityExe "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -Interactive -BuildMode Release -ServerUrl "https://alzheimer-server.onrender.com"`.
  Unity produced a fresh ARM64 IL2CPP APK, 35,026,031 bytes, package
  `com.yourstudio.alzheimer`, version 1.6.1/code 8, min SDK 26 and target SDK 36.
  `aapt` confirmed ARM64, Internet/Vibrate permissions, landscape orientation
  and cleartext disabled; `apksigner verify` passed using APK Signature Scheme
  v2. This does not establish Play Store signing/readiness.
- APK SHA-256:
  `D076E6904CCB4F4A8E5BCB8C9EF27223AED267AB43CFE323567149EEE0B8CB45`.
  Installed successfully on the connected 2502FRA65G phone; Android reported
  version 1.6.1/code 8 and UnityPlayerActivity was resumed. The APK was copied to
  `D:/Users/abdal/Desktop/Alzheimer-v1.6.1-android-arm64.apk`, with a checksum
  file at `D:/Users/abdal/Desktop/Alzheimer-v1.6.1-SHA256SUMS.txt`.
- GitHub release target:
  [v1.6.1 prerelease](https://github.com/abdojat/Alzheimer/releases/tag/v1.6.1).

Still pending: all-green Unity Play Mode, physical Arabic layout/touch acceptance,
reconnection and process-termination acceptance, longer stability testing, and
production/Play Store signing. Phone installation verifies install and startup
only, not gameplay or visual acceptance.

## v1.6.0 stability and reconnection slice - 2026-12-09

The approved `feature/new-typography` branch and
`feature/v1.6.0-stability-reconnection` branch are merged into `main`. Initial
server, browser and Android reconnection source is implemented, but the complete
v1.6.0 acceptance milestone is not finished.

Implemented and automatically verified:

- Secure server-issued reconnect credentials with 32-byte random tokens, SHA-256
  server-side hashes, seven-day credential expiry, 90-second recovery grace,
  previous-token rotation and five-attempt-per-minute resume rate limiting.
- Active-match unexpected disconnects now preserve the room and engine, mark only
  the affected stable seat disconnected and pause gameplay deadlines.
- `ResumeSessionV1` restores the lobby, public snapshot, private snapshot,
  match identifier and stable seat after a successful reconnect.
- Core ability/reaction deadlines preserve their remaining duration by extending
  active deadlines by the authoritative pause duration when all participants return.
- Web session credentials use `sessionStorage`, bounded reconnection backoff,
  browser-refresh recovery and visibility recovery.
- Unity stores reconnect credentials in PlayerPrefs, preserves session state while
  suspended, and resumes by invoking `ResumeSessionV1` after a fresh transport.

Executed validation:

- Core smoke: 1,869 assertions passed.
- Server integration: 265 assertions passed, including unexpected disconnect,
  invalid credentials, successful recovery, concurrent resume rejection,
  private/public snapshots and match pausing.
- Web unit tests: 44 passed.
- Web typecheck: passed.
- Web production build: passed.
- Playwright: 8 of 9 passed in the full run; the old disconnect test was corrected
  and the targeted ordinary-turn game spec passed both scenarios afterward.
- Unity generated C# solution build: passed with zero errors.
- Core smoke and SignalR integration were rerun after merging: 1,869 and 265
  assertions passed, respectively. Web typecheck and all 44 unit tests passed.
- Unity 6000.6.10f1 Release build produced an ARM64 IL2CPP APK. The first build
  attempt stopped after an LLVM out-of-memory error; an incremental retry passed.
  `aapt` confirmed package `com.yourstudio.alzheimer`, version 1.6.0/code 7,
  min SDK 26 and ARM64; `apksigner verify` passed.
- The APK installed and launched on the connected 2502FRA65G Android phone.
  Package version 1.6.0/code 7 and the resumed Unity activity were confirmed.
  This is startup evidence only, not reconnect/recovery gameplay acceptance.
- APK SHA-256:
  `5e7ef7f243016f1ffd17c10622d1a2e4e85613e02c4089afe45df34da4e48df4`.
- Published as the [v1.6.0 GitHub prerelease](https://github.com/abdojat/Alzheimer/releases/tag/v1.6.0)
  with the ARM64 APK and SHA-256 checksum assets.

Pending rather than passed:

- Grace-period expiration integration and room cleanup scenarios.
- Browser refresh/Android process termination device acceptance.
- Full public/private UI reconnect overlays for English and Arabic.
- Android protected credential storage stronger than app-scoped PlayerPrefs.
- Command retry reconciliation, 60-minute mixed-platform soak and 60-minute
  Android device stability evidence.
- Deterministic poor-network fault matrix and real proxy measurements.
- All-green Unity Play Mode run and physical reconnection/process-termination
  acceptance.

In-memory reconnection survives disconnects and process restarts only while the
server process remains alive. It does not survive a complete server restart.

## Arabic RTL and bidirectional rendering correction - 2026-12-09

The Unity uGUI renderer previously reversed whole shaped strings and selectively
reversed Latin/digit runs. That manual reordering put paired punctuation and
numeric ranges in the wrong visual order. A shared display-only pipeline now
keeps source/localized strings in logical order, shapes Arabic contextually, then
resolves numeric and paired-bracket runs before visual reordering and mirroring.
It preserves the source through refreshes and locale switches. Arabic text aligns
to the right where appropriate; numeric/code inputs and Latin player names retain
their left-to-right content and intended alignment.

The web client continues to use browser-native RTL. Numeric ranges in the visual
regression fixture and player names use native `<bdi dir="ltr">`/`<bdi>` isolation;
the browser does not reverse text manually. Added missing Arabic connection and
reaction-waiting messages, including `Connected to server.` and `Reaction: --`.

Validation:

- Unity `ClientLanguageTests`: 5 passed, zero failed.
- Full Unity 6000.6.10f1 Play Mode run: 103 tests, 99 passed, 1 failed, and
  3 opt-in checks skipped. The failure was
  `SuspensionRetiresMembershipAndOldGenerationCallbacks` in the stability suite
  (expected a null lobby after suspension, received a `LobbySnapshotV1`); no
  reconnection or network code was changed for this RTL work.
- Unity off-screen Arabic menu and gameplay-table previews were exported and
  visually inspected at `../builds/design/unity-menu.png` and
  `../builds/design/unity-table.png`. The menu preview shows the Arabic
  `(1-4)`/`(2-10)` placeholders and RTL alignment; the table preview shows the
  localized reaction-waiting status. These are Editor previews, not device
  rendering or full-screen acceptance.
- Web typecheck passed; `npm test` passed all 44 tests; `npm run test:e2e`
  passed all 9 scenarios, including the Arabic visual regression.
- `dotnet run --project tests/Alzheimer.SmokeTests`: all 1,869 assertions passed.
- Unity produced the ARM64 development APK at
  `../builds/validation/Alzheimer-rtl-fix.apk` (package
  `com.yourstudio.alzheimer`, version 1.6.0/code 7, min SDK 26, target SDK 36).
  The first attempt hit the host paging-file limit; an incremental retry passed.
  `aapt` confirmed the package metadata and ARM64 ABI, `apksigner verify` passed,
  and SHA-256 is
  `58ae3784864d2664405d8bbe6a3c0387b66f438db06fc22953f218d9c4c47455`.

The APK was not installed on a phone. Visual verification used the Unity Editor
previews; this does not replace physical-device validation.

## Cross-platform typography refresh - 2026-12-07

Replaced the bundled display, body and Arabic fonts in the React web app and
Unity client with Fredoka, DM Sans and Playpen Sans Arabic. Web WOFF2 subsets and
static Unity TTF weights are bundled locally with their SIL Open Font Licenses.
Typography roles, script-aware font selection, Arabic shaping/bidi behavior,
Unity font caching/fallbacks and the dedicated card-symbol font are preserved.
No gameplay, networking, colors, scenes or card designs were changed.

Executed validation:

- In `web/`, `npm run typecheck`, `npm test` (44 tests), and `npm run build`
  passed.
- In `web/`, `npm run test:e2e`: all nine browser scenarios passed, including
  Arabic local typography/mobile settings, gameplay, lobby and layout coverage.
- Unity 6000.6.10f1 Play Mode Test Runner: 101 total, 98 passed, zero failed,
  three opt-in live-server/device tests skipped. Typography font selection and
  mixed Arabic/English coverage passed. Unity generated and imported metadata
  for all 11 bundled TTF assets.
- `dotnet run --project tests/Alzheimer.SmokeTests`: all 1,869 assertions passed.

An Android build, on-device rendering check and full manual visual review across
all screens were not performed for this typography change. The web E2E suite
passed, but it does not replace those checks.


## Release v1.4.0: numeric room codes - 2026-12-04

The owner requested numeric room codes, GitHub publication, installation on the
connected phone, and a new release. Room codes are now six ASCII digits generated
with cryptographic randomness, zero-padded and collision-checked under the existing
store lock. The server rejects malformed codes before joining. Codes remain strings
in protocol v1, preserving leading zeroes and all existing gameplay contracts.
Web and Unity entry fields use numeric keyboards and normalize Arabic/Persian
keyboard digits to ASCII; browser English/Arabic instructions now say six digits.
The web package version is 1.4.0; Unity build settings use 1.4.0 / Android code 4.

Validation and delivery:

- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release`:
  253 assertions passed, including numeric generation, uniqueness, malformed input,
  whitespace-preserving joins and a real SignalR numeric create/join response.
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- In `web/`, `npm run typecheck`, `npm test` (40 tests), and `npm run build` passed.
- In `web/`, `npm run test:e2e`: all nine browser scenarios passed, including
  real numeric room creation/joining and all existing gameplay/layout checks.
- Unity 6000.6.10f1 `-batchmode -nographics -projectPath client/Alzheimer.Client
  -runTests -testPlatform PlayMode -testResults <absolute builds/release-v1.4.0-unity.xml>
  -logFile <absolute builds/release-v1.4.0-unity.log>`: 50 passed, zero failed,
  two opt-in live/device skips. Added checks cover the numeric keyboard, character
  limit, letter/sign rejection, localized digits and leading-zero preservation.
- Live production verification after pushing `36ac523`: two independent SignalR
  clients created and joined numeric room `510317` on the configured HTTPS server;
  both clients disconnected afterward. This validates room creation/joining, not
  an on-device scored match.
- Unity `-batchmode -nographics -quit -projectPath client/Alzheimer.Client
  -executeMethod Alzheimer.Client.Editor.BuildAndroid.Build
  -output <absolute builds/Alzheimer-v1.4.0-android-arm64.apk>
  -logFile <absolute builds/release-v1.4.0-android.log>` succeeded. `aapt dump badging`
  confirmed version 1.4.0/code 4 and ARM64. Adaptive and six-density legacy icons
  were validated by the build hooks.
- `adb -s <connected device> install -r builds/Alzheimer-v1.4.0-android-arm64.apk`:
  Success on the connected 2502FRA65G phone. `dumpsys package` confirmed 1.4.0/code 4;
  `am start -n com.yourstudio.alzheimer/com.unity3d.player.UnityPlayerActivity`
  succeeded. The app retained a running process and was the focused/resumed activity.
  The phone screenshot was inspected; the redesigned menu rendered and reported
  a server connection. Sampled app-process launch logs contained no fatal exception.
  No automated gesture acceptance or full on-device scored round is claimed.
- GitHub release target: [v1.4.0](https://github.com/abdojat/Alzheimer/releases/tag/v1.4.0),
  with `Alzheimer-v1.4.0-android-arm64.apk` and `SHA256SUMS.txt`. APK SHA-256:
  `6b6624e73a9987113c387a76757daffb9bffbc7e74cab4c3af5ed8b49ecc39f5`.
  Source changes were committed separately for the visual redesign and numeric
  codes/versioning. This documentation-only validation record uses `[skip render]`
  to preserve the already verified live server revision without another deployment.


## Party-paper visual redesign - 2026-12-04

Completed the web/Android presentation milestone: shared orange/green/lime/vanilla
palette, local Lilita One and Nunito fonts, browser Baloo Bhaijaan 2 with RTL,
new vector party-card branding and regenerated Android launcher assets. Browser
landing, lobby, settings, table, dialogs and results use the new paper aesthetic.
Unity menus, runtime dialogs, player seats, cards, action sidebar, settings and
score rows use rounded reusable sprites, ink outlines and solid offset shadows.
Primary button states retain readable dark ink; disabled controls use muted colors.
Existing card motion and reduced-motion behavior remain. Unity dynamic labels and
inputs select the bundled Arabic font when their content changes script; this is
font coverage, not a new Unity localization or Arabic shaping implementation.

The card-frame visual review exposed opaque outline geometry covering card faces;
the frame now emits border geometry only. Existing privacy/gesture assertions
remain, with additional checks for rounded buttons, fonts, decorative raycast
behavior, Arabic dynamic labels and unobscured card frames. Browser theme checks
now validate the new colors and add mobile Arabic/reduced-motion settings coverage.
No rules, scoring, networking, authentication, Unity version or serialized scenes
were changed. All existing icon `.meta` GUIDs remain. See
[design details and reproduction](PARTY_PAPER_DESIGN.md).

Executed validation from the repository root unless noted:

- `dotnet run --project tests/Alzheimer.SmokeTests`: all 1,869 assertions passed.
- In `web/`, `npm run typecheck`, `npm test` (38 tests), and `npm run build` passed.
- In `web/`, final `npm run test:e2e`: all nine scenarios passed, including
  authoritative abilities/reaction dragging, ordinary turns/results, 2-10 seats,
  mobile/landscape hands, light/dark surfaces and Arabic/reduced-motion settings.
  A prior concurrent rerun hit a 5-second lobby navigation timeout while the
  Android build exhausted available memory; that run was stopped. The complete
  suite passed when run after the Android build, without changing its assertions.
- Unity 6000.6.10f1 `-batchmode -nographics -projectPath client/Alzheimer.Client
  -runTests -testPlatform PlayMode -testResults <absolute builds/party-playmode.xml>
  -logFile <absolute builds/party-unity.log>`: 50 passed, zero failed, two opt-in skips.
- Unity graphics-enabled `-batchmode -quit -projectPath client/Alzheimer.Client
  -executeMethod Alzheimer.Client.Editor.PartyDesignPreview.Export
  -logFile <absolute builds/party-preview.log>` passed and validated launcher slots.
  Exported 1920x1080 menu/table PNGs were inspected; these use temporary preview
  scenes and the disconnected state, not an actual Android or live multiplayer run.
- Unity 6000.6.10f1 `-batchmode -nographics -quit -projectPath
  client/Alzheimer.Client -executeMethod Alzheimer.Client.Editor.BuildAndroid.Build
  -output <absolute builds/Alzheimer-party-paper.apk>
  -logFile <absolute builds/party-android.log>`: Android ARM64 IL2CPP development
  build succeeded, including adaptive and six-density legacy launcher validation.
  APK size: 63,162,934 bytes. It was not installed on a physical phone.

The two opt-in Unity checks require `ALZHEIMER_TEST_SERVER_URL` or an owner-operated
Android round and its progress file. Physical phone touch/input, a mixed-device
round and on-device font/rendering acceptance were not run for this redesign.
Earlier device evidence below applies to earlier builds.



## Release v1.3.0 and phone installation - 2026-12-04

Web package and Android app version are now 1.3.0; Android version code is 3.
Built with Unity 6000.6.10f1 using the existing Android ARM64 IL2CPP development
build configuration. Command: Unity `-batchmode -nographics -quit -projectPath
client/Alzheimer.Client -executeMethod Alzheimer.Client.Editor.BuildAndroid.Build
-output <absolute artifacts/Alzheimer-v1.3.0-android-arm64.apk>
-logFile <absolute artifacts/release-v1.3.0-build.log>` completed successfully.
Web `npm run test` (38 tests) and `npm run build` passed again after versioning.
The theme validation below applies to this source; only version metadata changed.

Installed the versioned APK on the connected 2502FRA65G phone with
`adb -s <device> install -r artifacts/Alzheimer-v1.3.0-android-arm64.apk`:
Success. `adb shell dumpsys package com.yourstudio.alzheimer` confirmed version
1.3.0/code 3. `adb shell am start -n
com.yourstudio.alzheimer/com.unity3d.player.UnityPlayerActivity` succeeded;
the activity remained foreground with a running process. Captured and inspected
`artifacts/release-v1.3.0-phone.png`: the new navy/ice/gold landscape main menu
renders. The sampled app-process launch log contained no fatal exception.
The menu reports server connection retries; no live multiplayer or touch session
was performed. Source and versioned APK are prepared for GitHub release v1.3.0.


## Blue-retro colour theme - 2026-12-04

Replaced the browser and Unity runtime UI colours with reusable palette tokens
in `web/src/index.css` and `Assets/Scripts/UI/GameTheme.cs`. Covers menus,
settings, inputs, navigation, cards, card motion, table surfaces, player badges,
dialogs, results, deadlines, penalties and button interaction/disabled states.
Browser light/dark appearance remains available. Dark ink derived from penalty
red improves red-suit readability on cream cards. Disabled controls retain the
requested muted palette. Existing layouts, networking and game rules are intact.

The new vector emblem is used by browser branding/favicon and rendered to the
new Unity launcher source; original artwork is retained as an unused asset.
Regenerate with `cd web; node scripts/generate-theme-icon.mjs`, then Unity menu
`Alzheimer/Android/Configure Launcher Icons` (or execute
`Alzheimer.Client.Editor.AndroidLauncherIcons.Configure` in batch mode).
Existing adaptive icon asset GUIDs are preserved. Legacy fallback icons are
produced from the same new source by the existing Android build hook.

Executed validation:

- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- `cd web; npm run test`: 38 tests passed; `npm run typecheck` and
  `npm run build` passed.
- `cd web; npm run test:e2e`: all eight browser scenarios passed, including
  authoritative gameplay, J/Q/K/reactions, lobby and 2-10 player layouts.
- `cd web; npx playwright test e2e/theme.spec.ts`: both light/dark checks passed;
  checks enabled/hover/pressed/disabled colours and surface contrast >=4.5:1.
  Light/dark lobby and desktop table screenshots were inspected.
- Unity 6000.6.10f1 `-batchmode -nographics -projectPath client/Alzheimer.Client
  -runTests -testPlatform PlayMode -testResults <absolute artifacts/theme-unity-results.xml>
  -logFile <absolute artifacts/theme-unity.log>`: 49 passed, zero failed,
  two opt-in skips. Existing colour assertions were updated for the new palette.
- Unity `-executeMethod Alzheimer.Client.Editor.AndroidLauncherIcons.Configure`:
  completed successfully; launcher validation passed.
- Unity 6000.6.10f1 `-batchmode -nographics -quit -projectPath
  client/Alzheimer.Client -executeMethod Alzheimer.Client.Editor.BuildAndroid.Build
  -output <absolute artifacts/Alzheimer-blue-retro.apk>
  -logFile <absolute artifacts/theme-android-build.log>`: development Android
  build succeeded, including launcher/legacy fallback icon validation.

Colour audit: browser source colour literals occur only in the palette block;
Unity presentation colour literals are centralized, apart from neutral white
sprite alpha masks and the white base required for uGUI colour multiplication.
Old raster artwork and serialized scene camera values remain preserved;
runtime cameras are assigned the theme background before displaying the UI.
Physical-device appearance and touch acceptance have not been repeated.

## Browser hands without scrolling - 2026-12-04

Browser seat hands, mobile hand panels, King selection and results now shrink
cards to fit one row with gaps and no horizontal scrolling. Cards retain a
5:7 aspect ratio; reaction dragging retains its pointer handling.

Executed validation: `cd web; npx playwright test e2e/layout.spec.ts --grep
'hands stay'` passed the 12-card layout regression in all four hand contexts at
1280x800, 844x390 and 390x844. Checks cover a single row, separated cards,
visible first/last cards, no scroll overflow and portrait card proportions.
`dotnet run --project tests/Alzheimer.SmokeTests` passed all 1,869 assertions.
No deployment or physical-device check was performed for this change.

## Side-by-side hands - 2026-12-03

Browser hands now remain in a single row in seats, mobile hand panels, King
target dialogs and results. Overflow scrolls horizontally with gaps between
cards. Android opponent hands scale to keep cards separated, and results use
one horizontally scrollable row per player instead of groups of six.

Executed validation: `dotnet run --project tests/Alzheimer.SmokeTests` passed
1,869 assertions. Unity 6000.6.10f1 batch Play Mode checks passed 49 tests,
zero failed, two opt-in skips; results: `builds/side-by-side-tests.xml`.
Command: `Unity.exe -batchmode -nographics -projectPath client/Alzheimer.Client
-runTests -testPlatform PlayMode -testResults builds/side-by-side-tests.xml
-logFile builds/side-by-side-unity.log` (absolute paths used when executed).
The new Chromium layout regression passed at 1280x800, 844x390 and 390x844,
including 12-card hands. `cd web; npx playwright test e2e/layout.spec.ts
e2e/abilities.spec.ts` passed all three tests, including real 2–10-player rooms
and J/Q/K/reaction dragging.

Deployment follow-up (2026-12-04): source commit `34a40ce` pushed to GitHub
`main`. `./client/Alzheimer.Client/build-android.ps1 -UnityExe
'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'` completed
successfully and confirmed a fresh ARM64 IL2CPP development APK at
`builds/android/Alzheimer.apk`. Bundled SDK `adb -s wglvtw79cikbvojv install -r
builds/android/Alzheimer.apk` returned Success on the connected 2502FRA65G phone.
`adb shell am start -n com.yourstudio.alzheimer/com.unity3d.player.UnityPlayerActivity`
launched the app and `adb shell pidof com.yourstudio.alzheimer` returned PID 15821.
Physical touch and multiplayer layout acceptance were not repeated.

## Browser client - 2026-12-03

Branch `feat/web-nextjs-multiplayer-client` adds `web/` following the inspected
MessagingSystem frontend conventions. W1-W5 functionality includes the Next.js
foundation, real SignalR lobby, private round table, complete authoritative
gameplay controls, results, animations, preferences and English/Arabic UI.
The C# rules and Unity client are unchanged. Server changes are limited to
configured exact-origin CORS and hub WebSocket Origin checks.

W6 physical Android/browser scenarios and deployed HTTPS-origin connectivity
remain unverified. See [WEB_CLIENT.md](WEB_CLIENT.md) for implementation, exact
dependencies, setup, commands and the device/deployment acceptance checklist.
Historical Unity evidence below does not establish browser interoperability.

Executed browser-client validation: clean `npm ci`, `npm run typecheck`,
`npm test` (38 tests), `npm run build` (Next 16.5.0) and `npm audit`
(zero vulnerabilities). Five real-server Chromium tests cover lobby lifecycle,
J/Q/K and reaction dragging, ordinary turns through scoring and the next deal,
2-10-player rooms/viewports and Arabic. The server integration suite passed
236 assertions including HTTP CORS and WebSocket origin regressions. Core smoke
suite: 1,869 assertions; Release server build: zero warnings/errors. The new
GitHub Actions workflow is prepared but has not been run remotely. No fresh
Unity/Android validation or deployment was performed.



**Current redesign:** `feat/unity-round-table-animations`, milestones A?D committed.
Shared table/direct targeting/confirmed motion/polish are implemented; final
Android/live acceptance is in progress. Latest actual Unity run:
`roundtable-room-fix.xml`, 38 passed / zero failed / two intentional skips.
See [ROUND_TABLE_REDESIGN.md](ROUND_TABLE_REDESIGN.md). Historical status below
belongs to earlier UI revisions and does not establish redesigned device acceptance.

**Status updated:** 2026-12-03 on `feat/p3b2-live-multiplayer-validation`. Unity Editor/Play Mode, actual single-client SignalR connectivity, Android build/install/launch and one Editor-host/Android-guest scored LAN round are verified. The owner confirmed the landscape/card presentation on the phone and requested fewer taps. That follow-up has passing automated regression coverage; latest phone UX confirmation, live special-ability/reaction edge cases and final usability acceptance remain outstanding. See [the current evidence](P3B2_VALIDATION.md). P4 has not started.

## Already present (by code inspection)

- [x] Pure C# primitives: cards, 1–4 shuffled decks, player-count settings, rank/Queen-window matching, scoring rules.
- [x] No-NuGet executable smoke suite covering core rules, P1–P2C regressions, round reset, privacy, and deterministic match simulation (1,869 assertions in the P2C validation run).
- [x] ASP.NET Core 10 SignalR room create/join/leave and in-memory lobby state.
- [x] Unity 6 Android project with MainMenu/GameTable scene files, runtime-generated uGUI preview, Android build scripts, URP 2D assets.
- [x] P1 deterministic pure-C# round foundation for initial peeks, ordinary draw resolution, post-resolution decision and privacy-safe projections.
- [x] P2A Jack, Queen, and King abilities with injected-clock 30-second ability deadlines, private-safe projections, Queen reaction metadata, and deterministic timeout handling.
- [x] P2B rank-only multiplayer reactions with persistent Queen matching, per-player Done, authoritative 30-second deadlines, invalid-throw penalties, privacy-safe projections, and automatic reaction calls.
- [x] P2C executable final turns, exhaustion-aware round scoring, cumulative match completion, fresh round resets, structured score/reveal projections, and deterministic full-match simulation.
- [x] P3A authoritative SignalR gameplay with stable room-player mapping, per-room engine serialization, private/public projections, deadline processing, disconnect cleanup, and a real two-client full-match integration scenario.
- [x] Lightweight .NET 10 GitHub Actions workflow for core/server builds plus smoke/game-engine and SignalR integration tests; Unity/Android builds are excluded.
- [~] P3B-1 Unity networking/lobby/basic gameplay source is implemented; Editor tests and one-device Android launch are verified, while two-Unity-client behavior is not verified.
- [x] Owner-confirmed Android build installed and launched on a physical phone (reported 2026-11-25; not independently reproduced in this work session).

## P0 — stabilize the Unity prototype

1. [x] Inspected Unity project version (`6000.6.10f1`), input settings, package manifest, scene bootstrap and scene generator.
2. [x] Declared `com.unity.inputsystem` 1.20.1, referenced its assembly, retained `activeInputHandler: 1`, and configured `InputSystemUIInputModule` for mouse and touch through the default UI actions.
3. [x] Replaced runtime `DestroyImmediate()` calls with lifecycle-safe `Destroy()` or object reuse/deactivation. The bootstrap reconciles one EventSystem, one runtime UI canvas, and one set of persistent managers.
4. [x] Added static-state and `sceneLoaded` reset handling for Enter/Exit Play Mode and disabled domain reload. Added repeated-transition Play Mode tests.
5. [x] Editor compilation and all 12 Play Mode tests passed, including repeated scene transitions. The installed app rendered correctly in portrait on the connected device; detailed manual touch-input validation remains outstanding.
6. [x] An Android ARM64 IL2CPP development APK was built, installed, launched, and confirmed as the foreground activity on a physical phone on 2026-11-26.

**P0 acceptance:** Unity automated tests and repeated navigation passed, and the prior Android build/install/launch is recorded below. Detailed manual touch-input checks remain unverified.

## P1 — deterministic server-authoritative round engine

1. [x] Add explicit internal match/round/player/turn state, phases, ordered seats, unique physical IDs, per-slot private knowledge, caller and cumulative-score ledger to pure `core`.
2. [x] Implement deterministic round setup, four-card deal, exactly two owner-only peeks, mandatory draw, discard/replace, post-resolution call/end decision, and invalid-action rejection.
3. [x] Provide public and per-player projections; keep hidden identities out of public DTOs and transition events.
4. [x] Inject seeded randomness, physical ID generation, and a UTC clock; add deterministic multi-turn, privacy, rejection, card conservation, configuration, call timing and last-draw tests to the no-dependency smoke runner.
5. [x] Validate with the P1 commands listed below; retain the existing .NET smoke checks.

**P1 acceptance:** met for the implemented slice. Rounds can be deterministically initialized for 2–10 players and 1–4 decks, and ordinary turns can be drawn/resolved without Unity while private projections keep hidden identities private. P1 does not constitute a complete or playable match.

### P1 API and operational boundary

- Each authoritative room will create one `AlzheimerRoundEngine` and submit trusted player IDs with `ProcessAction`. Client-supplied ranks, scores, identities, or timestamps are not accepted as commands.
- Project `GetPublicView()` to all room members and `GetPlayerView(playerId)` only to that player. Never serialize or broadcast internal state.
- The engine runs synchronous transitions but does not synchronize concurrent access. The server must serialize each room's commands through a per-room lock, actor, or queue before accepting multiplayer actions.
- `CompleteReactionWindow()` remains a trusted progression hook and refuses to close an early window; it closes only after the authoritative deadline. All players marking Done closes the window immediately.
- `IGameClock` supplies transition timestamps plus P2A ability and P2B reaction deadlines. `ProcessTimeouts()` expires due ability/reaction windows, and each action checks for elapsed deadlines before validation.
- `ThrowReactionCard` and `MarkReactionDone` carry the active reaction-window ID and a unique command ID. The engine rejects stale/replayed commands, validates actual server-owned card ranks, and is intentionally synchronous; a future server must serialize each room's commands.
- The P3A server uses this contract. The Unity P3B-1 client now submits commands but remains unverified against the live hub.

## P2A — special-card abilities and .NET CI

1. [x] Activate J/Q/K only for a special card drawn during the active player's normal turn; preserve keep/discard alternatives.
2. [x] Resolve Jack peeks privately, Queen discards with retained two-rank reaction metadata and final-top restoration, and blind King swaps with received-card knowledge invalidation.
3. [x] Enforce exact 30-second ability deadlines using the injected UTC game clock, including deterministic expiry before accepting a late resolution.
4. [x] Add deterministic ability/privacy/conservation tests and a .NET-only GitHub Actions workflow.

**P2A acceptance:** implemented in the pure C# engine. At that milestone the API was disconnected from SignalR; P3A now consumes its actions. The no-target choice policy is tested directly; P2C executes final turns through the ordinary draw/resolution/ability flow.

## P2B — reaction gameplay (complete)

1. [x] Implement repeated multiplayer reaction throws, rank-only matching against the current top, and persistent Queen dual-rank matching; restore the Queen-selected card as final top.
2. [x] Add irreversible per-player Done, unique command IDs, stale-window rejection, and injected-clock 30-second deadlines with exact boundary handling.
3. [x] Apply private knowledge reveals and immediate unknown-card penalties for invalid throws; record +10 when the draw pile is empty and keep penalty depletion inside the ongoing window.
4. [x] Automatically register a first empty-hand reaction caller, stop reactions immediately, preserve active-seat context, and record subsequent-turn player order for P2C execution.
5. [x] Cover matching/nonmatching/suit-only attempts, multiple throws, unknown-card guesses, Queen exception/final top, Done/deadlines, penalties/depletion, privacy, command replays, automatic calls, and card conservation with deterministic smoke scenarios.

**P2B acceptance:** complete in the pure C# engine. Actions are synchronous and are now serialized per room by P3A; no persistence or Unity work is included. P2C consumes `RequiredFinalTurnPlayerIds`; `RoundPenaltyPoints` feed round scoring.

## P2C — final turns, round scoring, and match progression (complete)

1. [x] Execute voluntary and automatic-call final turns from a pending queue; skip the caller, preserve active-turn accounting after reaction calls, and reuse normal draw/resolution/ability commands without reactions or further calls.
2. [x] Resolve last-card draws and penalty depletion at their specified boundaries; retain reaction windows after penalty depletion and apply +10 penalties when no card remains.
3. [x] Apply caller/no-caller scoring and doubling after adding hand values and penalties; accumulate scores and complete the match at cumulative >=100 with all tied-lowest winners.
4. [x] Reset round-only cards, penalties, caller, and knowledge; preserve player identity/seating/host/cumulative scores; reshuffle with deterministic randomness, deal four cards, require fresh peeks, and use globally advancing reaction-window IDs.
5. [x] Expose structured round scores/reason/cumulative scores/winners/final-turn queues and reveal hands only after round scoring.
6. [x] Add deterministic 2–10 player voluntary-call scenarios, four-player automatic-call ordering, final abilities/timeouts, depletion/penalty cases, score-rule variants, reset checks, idempotency checks, and a complete multi-round match simulation.

**P2C acceptance:** complete for the pure C# engine. No new rule ambiguity was found; edge timing follows rulebook v1.1. P2C did not itself implement SignalR/Unity integration; P3A now provides server gameplay, while Unity remains out of scope.

## P3A — authoritative multiplayer server (implemented)

1. [x] Keep one authoritative `AlzheimerRoundEngine` per active room; preserve lobby methods/settings/seating, host-only match start, and reject active-match joins/duplicate starts.
2. [x] Define fixed `GameplayCommandV1` payloads and versioned responses/events; derive the actor from connection membership, allowlist command-to-core mappings, reject duplicate IDs and stale reaction windows, and expose monotonic state sequences.
3. [x] Deliver public engine projections to the room and private projections only to mapped player connections; no internal game state or opponents' pending/hidden cards are sent.
4. [x] Serialize player actions, timeouts, start, join, and leave operations per room. A single hosted deadline worker checks core UTC deadlines every 100 ms through the same room gate; it holds no per-room timer callbacks.
5. [x] Define disconnect MVP: any active-match disconnect abandons and removes the entire room; remaining players receive `RoomClosed`. No reconnect, room-code rejoin, or identity recovery is supported. Empty lobby rooms are removed immediately.
6. [x] Add an in-process Kestrel SignalR test with independent clients. It validates lobby/start authorization, private peek serialization, Jack and King privacy, duplicate/stale/unauthorized commands, concurrent throws, server-driven reaction and ability expiry, room isolation/disconnection, a complete scored round, and match completion.
7. [x] Add the integration runner to `.github/workflows/dotnet.yml`; GitHub Actions status remains unverified until the workflow runs remotely.

**P3A acceptance:** the local server integration runner passed with two gameplay clients completing actual core-scored rounds through match completion and observing authorized public/private state. This does not claim Unity transport, production authentication, reconnect support, or a successful remote CI run.

## P3B — Unity multiplayer client (source in progress; acceptance not met)
1. [~] Implement a custom version-1 SignalR JSON WebSocket transport using HTTP negotiation, the server connection token, handshake acknowledgement, record-separator framing, serialized sends, invocation IDs/completions, pings/close handling, cancellation, and main-thread event dispatch. Client command enums and projection enums are explicitly numeric to match the server's default `System.Text.Json` enum encoding. This source is not proven Unity/Android-compatible; `link.xml` preserves protocol DTOs for Newtonsoft reflection under IL2CPP.
2. [~] Implement lobby Create/Join/Leave, stable `LocalPlayerId` mapping, roster identity labels, and host-only Start UI.
3. [~] Implement server-backed initial peeks, draw/view, discard/replace, J/Q/K ability resolution, call/end turn, reaction Done, and monotonic public/private state application. Hand cards render face down; only authorized known cards and the private draw can be temporarily revealed. Action buttons use a touch-scrollable vertical layout.
4. [x] Preserve P3A disconnect behavior: active-match disconnection abandons the room. No reconnect support is added.
5. [x] Add and run Unity tests for numeric protocol serialization, frame splitting, duplicate completion, pending-call cleanup, main-thread dispatch, stale sequences, temporary reveals, action layout, and repeated-scene subscription bounds. All 12 passed on 2026-11-26.
6. [x] Resolve `com.unity.nuget.newtonsoft-json` using Unity Package Manager and record it in generated `packages-lock.json`.
7. [~] Editor compilation, Play Mode tests, Android ARM64 IL2CPP build/install/launch and one Editor/Android normal scored LAN round are verified. Full live special-ability/reaction/privacy acceptance remains open.

### P3B-2 progress — Unity mobile gameplay interface (2026-12-03)

- [x] Add Unity DTOs for Queen's persistent reaction targets, round-completion reason, base/adjusted/cumulative scores, authorized revealed hands, and completed-round final-turn queues.
- [x] Render reaction throws using the selected hand index, a fresh command ID, and the current reaction-window ID. Keep rank matching and penalties server-authoritative; render the normal target rank or both Queen ranks and lock Done/deadline controls.
- [x] Render Jack/Queen own-card selection and King own/opponent positions, temporary private reveals, authoritative ability/reaction countdowns, current player counts/penalties, and final-turn queues.
- [x] Render authorized completed-round hands, caller, reason, base/adjusted/cumulative scores, and match winner IDs; retain the result through the next-round projection.
- [x] Add UI/protocol regression tests for throw payloads, Queen ranks, Done/deadline locking, J/Q/K selection, ability timeout display, result visibility/ties, pending-command locking, ten-card scrolling, and ten-player/penalty display.
- [x] Run the 21 existing Play Mode tests in Unity 6000.6.10f1, including repeated scene navigation and the live single-client transport test (2026-12-03; actual XML captured).
- [ ] Complete physical portrait/safe-area and touch-interaction acceptance.
- [x] Complete one Editor-host + owner-operated Android-guest LAN round through voluntary call, final turn, scoring and round reset (2026-12-03; harness 1/1 passed, phone score screenshot matched).
- [ ] Complete live J/Q/K, reaction-throw/penalty/depletion/automatic-call cases and exhaustive private-card disclosure checks. One normal LAN round does not establish this coverage.
- [x] Owner confirmed the landscape layout/card styling on the phone ("worked like a charm"); further UX work was requested.
- [ ] Confirm the subsequent fewer-taps draw/resolution flow on the phone. Automated regression is passing.

Validation recorded for the preceding DTO-only change on 2026-12-02:

- Unity 6000.6.10f1 batch Play Mode run — passed, 13/13 tests, including `RoundAndQueenProjectionsSerializeWithServerFieldNamesAndEnumValues`.
- `dotnet run --project tests/Alzheimer.SmokeTests -c Release` — passed, 1,869 assertions.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release` — passed, 216 assertions.
- `dotnet build server/Alzheimer.Server -c Release` — passed, 0 warnings and 0 errors.
- Unity-to-server LAN play, Android build/device testing, and two-Unity-client play were not run. P3B-2 remains in progress.

Validation performed for the current UI source on 2026-12-03:

- `dotnet run --project tests/Alzheimer.SmokeTests -c Release` — passed, 1,869 assertions.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release` — passed, 216 assertions. This validates the .NET SignalR server/clients, not Unity.
- `dotnet build server/Alzheimer.Server -c Release` — passed, 0 warnings and 0 errors.
- `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx -c Release` — generated client, test, and editor C# assemblies compiled with 0 errors. The fresh compile reported existing UAC1001 protocol-DTO serialization analyzer warnings; this is not Unity Editor compilation.
- Started `dotnet run --project server/Alzheimer.Server -- --urls http://0.0.0.0:5050`; `GET /health` returned status `ok`.
- Unity batch Play Mode was attempted with Unity 6000.6.10f1. The invocation returned exit code 0 but produced neither the requested log nor test-results XML, so no Unity test or Editor compilation pass is claimed. The added `UnitySignalRClientConnectsAndCreatesRoomAgainstConfiguredServer` Play Mode test was not executed.
- No Android IL2CPP build/device check, LAN play with Unity, physical touch check, or two-Unity-client round was performed.
- `Assets/test1.unity` was confirmed as an unused default camera/light scene: it is not in EditorBuildSettings and has no references; the scene and its `.meta` were removed.

Manual LAN follow-up:

1. In a licensed Unity 6000.6.10f1 Editor, run the Play Mode suite. For the one-client transport check, set `ALZHEIMER_TEST_SERVER_URL=http://127.0.0.1:5050` before starting the test run; this test only connects and creates a room.
2. Start the server with `dotnet run --project server/Alzheimer.Server -- --urls http://0.0.0.0:5050`, allow TCP 5050 through the PC firewall, and verify `/health`.
3. Use a PC LAN IPv4 address (not `localhost`) in the Unity Editor host and Android guest server fields. Keep HTTP cleartext enabled only for development builds; use HTTPS/WSS for release.
4. Host creates the room; phone joins; verify host-only start and private peeks; play normal draw/discard/replace, Jack/Queen/King, reaction throws (including wrong-throw card/penalty state), Done/deadlines, Alzheimer/final turns, and round scores/winners. Confirm the other client never receives private identities before authorized round completion.
5. Repeat with the existing low-memory ARM64 IL2CPP workflow only after Editor compilation and Play Mode tests pass. No device networking or APK validation is established by the current results.

## P4 — release readiness

- Authentication / guest identity; reconnect and timeout policy; persistence; abusive-client protections; sound, animation, accessibility, localization; Android release signing and store requirements; Unity build validation.
- Do not treat this as implemented until verified.

## Known technical findings

- `SceneBootstrap.cs` deduplicates runtime UI/EventSystem and uses `InputSystemUIInputModule`; its Play Mode coverage passes.
- `manifest.json` and the generated package lock declare `com.unity.inputsystem` and `com.unity.nuget.newtonsoft-json`.
- `NetworkManager` has current passing live single-client Unity transport coverage; the latest P3B-2 source compiled in Editor and built to an ARM64 IL2CPP APK.
- MainMenu Create/Join/Start and normal GameTable play were exercised with an Editor host and owner-operated Android guest through one scored LAN round. Full live edge-case coverage remains pending.
- `GameTableScreen` keeps hand values hidden by default and offers temporary reveals using only the local private projection; temporary reveal behavior is covered by passing Play Mode tests.
- Android now requests Internet permission. Generated Gradle manifests enable cleartext only for development builds; release builds leave it disabled. HTTPS/WSS is required for release deployments.
- `.github/workflows/dotnet.yml` now restores/builds the .NET projects and runs both the core smoke suite and SignalR integration executable on pushes and pull requests targeting `main`; it intentionally has no Unity or Android build.

### P3B-1 validation attempt (2026-11-26)

- `dotnet run --project tests/Alzheimer.SmokeTests -c Release` — passed; 1,869 assertions.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release` — passed; 216 assertions, including two independent .NET SignalR clients completing a match. This does not exercise the Unity transport.
- `dotnet build server/Alzheimer.Server -c Release` — passed; 0 warnings, 0 errors.
- Unity 6000.6.10f1 batch Editor compile attempt — blocked before project/package compilation; Unity Licensing reported “No valid Unity Editor license found” and exited with code 198.
- Unity Package Manager did not resolve Newtonsoft; `Packages/packages-lock.json` remains unchanged rather than being hand-edited. Unity tests, Android build, LAN server test, and two physical Unity clients were not run.
- Do not infer successful C# compilation, Android permissions in a built APK, IL2CPP/AOT compatibility, device networking, or P3B-1 completion from these source changes or the .NET server tests.

### Mobile launch fix validation (2026-11-26)

- Fixed the blocking `GameTableScreen` compile ambiguity and explicit Newtonsoft/test assembly references exposed by licensed Editor compilation.
- Unity 6000.6.10f1 batch compilation exited successfully.
- Unity Play Mode tests passed: 12/12.
- `dotnet run --project tests/Alzheimer.SmokeTests -c Release` passed: 1,869 assertions.
- `client/Alzheimer.Client/build-android.ps1` completed an ARM64 IL2CPP development build after being changed to wait for the Unity process reliably.
- The APK was installed with `adb install -r`, launched on device `2502FRA65G`, remained the foreground `UnityPlayerActivity`, rendered the main menu in portrait, and emitted no fatal Android exception during the launch check.
- Live server connection, touch interaction, and two-client gameplay remain unverified.

### Main consolidation (2026-12-03)

- Merged `feat/p3b2-live-multiplayer-validation` into `main` without conflicts in commit `67a1e25`, preserving all feature commits. No gameplay rules changed.
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release --artifacts-path "$env:TEMP/Alzheimer-merge-dotnet"`: 216 assertions passed. Separate artifacts avoided a file lock from an already-running server; the initial ordinary Release attempt encountered that lock.
- `dotnet build server/Alzheimer.Server -c Release --artifacts-path "$env:TEMP/Alzheimer-merge-dotnet"`: passed, zero warnings/errors.
- `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx -c Release`: passed, 22 existing DTO compiler/serialization warnings, zero errors.
- Unity 6000.6.10f1 launched with `-batchmode -nographics -projectPath D:/Users/abdal/Desktop/Alzheimer/client/Alzheimer.Client -runTests -testPlatform PlayMode -testResults <TEMP>/Alzheimer-main-merge-tests.xml -logFile <TEMP>/Alzheimer-main-merge-unity.log`: 22 passed, zero failed, two skipped (live transport URL unset and opt-in manual-device harness). Actual XML was inspected. Automatic approval review rejected a follow-up command configuring the live-server environment variable; that rerun was not executed.
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`: passed; generated `builds/android/Alzheimer.apk`, ARM64 IL2CPP development build. APK remains a local ignored build artifact.
- `/health` on the existing local server returned `status: ok`. Device install/touch/gameplay and remaining live multiplayer edge cases were not repeated; existing pending acceptance items remain open.

## Update policy

Latest P3B-2 validation follow-up (2026-12-03): actual interactive Unity Test Runner
results for the fewer-taps landscape UI now show 23 passed, zero failed and one intentional skip for
the manual-device harness, including a passing live single-client test. This supersedes the current-source unverified Editor/test
statements above. Fixed deferred hand-card deactivation and test assertions that
selected retired UI or confused JSON null with a missing token. Batch headless
licensing failed; the Personal license works in interactive mode. See
[P3B2_VALIDATION.md](P3B2_VALIDATION.md) for final evidence and remaining acceptance
steps. A fresh development ARM64 IL2CPP APK built, installed and launched on
2502FRA65G. ADB touch injection is denied by the phone; manual gameplay remains
required. The opt-in Editor/Android round harness passed separately (1/1) with
owner-operated phone input: host 29→58, guest caller 17→17, then round 2 reset.
The owner requested landscape and traditional card artwork after confirming that
flow worked. Current presentation uses a 1920x1080 canvas, side-by-side table/actions,
rounded rank/suit faces and opaque patterned backs. Full live special-ability,
reaction-edge-case, privacy and final usability acceptance remain pending. P4 has
not started.

When completing a milestone, link its commit/PR, add the validation command/results and keep unchecked items unchecked until verified. Rules remain authoritative in `docs/Alzheimer_Card_Game_Rules_v1.1.md` unless the owner explicitly approves a new version.

### P2A validation run (2026-11-25)

- `dotnet run --project tests/Alzheimer.SmokeTests` — passed; 842 assertions, no warnings.
- `dotnet build core/Alzheimer.Core` — passed; 0 warnings, 0 errors.
- `dotnet build server/Alzheimer.Server` — passed; 0 warnings, 0 errors.
- CI workflow was added but cannot be reported as a successful GitHub Actions run until pushed and executed by GitHub.
- Unity Editor tests and Android build were not run for this core-only change. The Android install/launch result above is owner-reported, not independently re-tested here.

### P2B validation run (2026-11-25)

- `dotnet run --project tests/Alzheimer.SmokeTests` — passed; 897 assertions, including the P1 and P2A regression scenarios.
- `dotnet build core/Alzheimer.Core` — passed; 0 warnings, 0 errors.
- `dotnet build server/Alzheimer.Server` — passed; 0 warnings, 0 errors.
- Unity, SignalR gameplay, persistence, and multiplayer transport tests were not run; they are outside P2B and are not implemented.

### P2C validation run (2026-11-25)

- `dotnet run --project tests/Alzheimer.SmokeTests` — passed; 1,869 assertions, including existing P1/P2A/P2B regressions and P2C scenarios.
- `dotnet build core/Alzheimer.Core -c Release` — passed; 0 warnings, 0 errors.
- `dotnet build server/Alzheimer.Server -c Release` — passed; 0 warnings, 0 errors.
- The deterministic full-match test completed through two exhausted rounds to match end. Seed 1901: round 1 P1 43→86 (cumulative 86), P2 24→48; round 2 P1 26→52 (cumulative 138), P2 54→108 (cumulative 156); P1 won. Round resets preserved host/player identity while using new card IDs and resetting private knowledge.
- Unity Editor/tests, Android APK build, SignalR gameplay, persistence, and two-client multiplayer were not run; they are outside P2C. The Android device confirmation remains owner-reported only.
- No unresolved rule ambiguity was found in the implemented P2C paths; the canonical v1.1 rulebook was unchanged.

### P3A validation run (2026-11-25)

- Confirmed `feat/p3a-multiplayer-server` is checked out, clean at task start, and based on `main`; P2C commit `bca1993` is an ancestor of `main`.
- `dotnet run --project tests/Alzheimer.SmokeTests -c Release` — passed; 1,869 assertions.
- `dotnet build core/Alzheimer.Core -c Release --no-restore` and `dotnet build server/Alzheimer.Server -c Release --no-restore` — passed; both with 0 warnings and 0 errors.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release --no-restore` — passed; 214 assertions over five independent SignalR client connections, including full two-player match completion.
- The integration scenario uses a controllable core clock and seeded deck; ability and reaction deadlines were advanced without waiting 30 real seconds. It inspected the serialized public/private SignalR event objects for hidden card IDs.
- Final `git diff --check` passed. GitHub Actions has not run. Unity/Android builds, Unity transport, production authentication, and reconnect were not run.

### Main consolidation validation (2026-11-27)

All four feature branches were already ancestors of `main`; fast-forward merge checks confirmed no missing branch commits. The outstanding Unity compilation, package-lock, test-reference, and build-process fixes are consolidated on `main` with this validation record.

- `dotnet run --project tests/Alzheimer.SmokeTests` passed: 1,869 assertions.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release` passed: 216 assertions.
- `dotnet build server/Alzheimer.Server -c Release` passed: 0 warnings, 0 errors; includes the core build.
- Unity 6000.6.10f1 batch `-runTests -testPlatform PlayMode` passed: 12/12; results and log were written to the local temporary directory as `Alzheimer-merge-playmode.xml` and `Alzheimer-merge-playmode.log`.
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'` passed, producing `builds/android/Alzheimer.apk` (ARM64 IL2CPP development build).
- Device installation/launch was not repeated during consolidation. Live Unity-to-server connectivity, two-client gameplay, and detailed touch-input checks remain unverified.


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


Room-fix APK built and installed successfully (57,910,895 bytes; SHA256
`2617B7D6B72C4410AB52C7284D5CDB0000E3B03DC353E5E9A8E195C950D21354`).
Preserved build log: builds/validation/roundtable-room-build.log. Live Leave Room
and scored-round retest is pending owner operation; no full-round pass claimed.


Owner-requested redeployment of the room fix: bundled ADB install returned Success
again and standalone `am start` launched the latest APK. Actual scored-round and
special-ability acceptance remain open; see ROUND_TABLE_REDESIGN.md for the full record.


### Pile touch and reaction drag milestone (2026-12-03)

Owner-requested presentation change: hand cards use more seat height and slightly
more overlap for larger faces; central pile cards are 126x176 (previously 112x156).
Tap the draw pile on your mandatory-draw turn. During an open reaction, drag a
local hand card onto the discard pile. The opaque preview follows the pointer;
outside drops, refreshed snapshots, Done, deadlines and pending submissions cancel
without changing the hand. The existing throw button remains available. Commands,
matching and penalties remain server-authoritative; no rule changes.

Executed validation:
- `dotnet run --project tests/Alzheimer.SmokeTests`: all 1,869 assertions passed.
- `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx -c Release`: passed,
  zero errors and 25 existing protocol DTO warnings before the final test adjustment.
- Unity 6000.6.10f1 `-batchmode -nographics -projectPath
  D:/Users/abdal/Desktop/Alzheimer/client/Alzheimer.Client -runTests
  -testPlatform PlayMode -testResults
  D:/Users/abdal/Desktop/Alzheimer/builds/validation/pile-gestures-final.xml
  -logFile D:/Users/abdal/Desktop/Alzheimer/builds/validation/pile-gestures-final.log`:
  inspected XML, 39 passed / zero failed / two intentional live/manual skips.
  Covers drag/drop submission, outside drops, unavailable interaction and snapshot
  invalidation; pending-command regression now checks the draw pile button.
  First run failed the obsolete Draw action-button lookup; corrected before rerun.
- `git diff --check`: passed.

No Android build, install or physical touch test was run for this change. Phone
acceptance and existing multiplayer edge-case checks remain open.

### Owner-requested phone redeployment (2026-12-03)

- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- Unity 6000.6.10f1 batch Play Mode rerun: 39 passed, zero failed, two opt-in
  skips; inspected `builds/validation/phone-redeploy-tests.xml` (log alongside).
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`:
  fresh ARM64 IL2CPP development APK succeeded, including wrapper freshness check.
- Bundled ADB `install -r builds/android/Alzheimer.apk`: Success on phone
  2502FRA65G; `am start` launched UnityPlayerActivity, confirmed foreground by
  `dumpsys activity activities`. Unity Editor opened for manual testing.
- Existing server on port 5050 returned health status `ok`. Physical gestures
  and multiplayer scored-round acceptance were not exercised in this rerun.


### v1.1.0 spacing and main consolidation (2026-12-03)

Owner requested extra card spacing, consolidation of all work onto main, removal
of merged branches, and a new release. Ordinary hands of up to four cards now
reserve 10 canvas units between cards; larger hands retain bounded overlap.
Added regression coverage for two-, three- and four-card hands at three seat sizes.
Includes the previously uncommitted pile-touch/reaction-drag milestone above.

Executed validation:
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release`: 219 assertions passed.
- Unity 6000.6.10f1 batch Play Mode with `-runTests -testPlatform PlayMode`:
  inspected builds/validation/release-spacing.xml: 42 passed, zero failed,
  two opt-in live/manual skips (log alongside).
- `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx -c Release`:
  zero errors, 25 existing protocol serialization warnings.
- `dotnet build server/Alzheimer.Server -c Release`: zero warnings/errors.
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe
  'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`:
  fresh ARM64 IL2CPP development APK succeeded, including freshness check.
- `git diff --check`: passed.

Release APK: builds/android/Alzheimer.apk. No physical-device install, touch
acceptance or live multiplayer device session was performed for this release.
Remaining live checks in ROUND_TABLE_REDESIGN.md remain open.


### Android launcher icon (2026-12-03)

Official source: `Assets/Art/Icons/AlzheimerAppIcon.png`, copied byte-for-byte
from the supplied `icon.png` (source preserved). `AndroidLauncherIcons.Configure`
uses Unity Editor APIs to import it as a texture and assign the generated
1024px adaptive background/foreground layers to every Android Player Settings
slot. The artwork fills the central 72/108 adaptive viewport using uniform scaling.
Card hands and center cards stay central; launcher masks may trim peripheral
corners. The background extends the sampled wooden rim without a white frame.
The owner requested removing the padding after rejecting green and white surrounds.

Unity 6000.6.10f1 removed legacy/round Player Settings slots. The supported
`IPostGenerateGradleAndroidProject` callback supplies legacy `app_icon.png`
resources at ldpi/mdpi/hdpi/xhdpi/xxhdpi/xxxhdpi (36/48/72/96/144/192px).
Adaptive layers use 81/108/162/216/324/432px. Android uses its own adaptive
launcher mask for round icons; there is no separate round setting in this version.
The Android build entry point validates every adaptive assignment before building.
Use menu Alzheimer > Android > Configure Launcher Icons to regenerate and
Validate Launcher Icons to check saved assignments.

Executed checks:
- Unity 6000.6.10f1 `-batchmode -nographics -quit -projectPath
  D:/Users/abdal/Desktop/Alzheimer/client/Alzheimer.Client -executeMethod
  Alzheimer.Client.Editor.AndroidLauncherIcons.Configure -logFile
  D:/Users/abdal/Desktop/Alzheimer/builds/validation/android-icons.log`: exit 0,
  all six two-layer assignments validated. Initial compile caught removed legacy
  APIs; those calls were removed before the successful validation/build.
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe
  'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`: final fresh
  ARM64 IL2CPP development build passed. Log: builds/validation/android-icons-build.log.
- Inspected actual APK PNG dimensions: all six legacy resources and twelve
  adaptive layer resources present. Exported adaptive XML references the correct
  background/foreground. `aapt dump badging` confirms unchanged package
  `com.yourstudio.alzheimer`, min SDK 26 and arm64-v8a.
- APK: builds/android/Alzheimer.apk, SHA256
  `1C25D300BA31DC766E5ED56B83E18B7F6FB2561857C2DB7A3F0B051FBE009431`.
- Bundled ADB `install -r builds/android/Alzheimer.apk`: Success on phone model
  2502FRA65G, connection serial wglvtw79cikbvojv. Captured/visually inspected
  builds/validation/android-icon-home.png: new icon visible on home screen.
  Owner confirmed the icon appears everywhere, including the app drawer; phone denies ADB input injection.
- `git diff --check`: passed. Unity Play Mode/gameplay tests were not rerun.

Scenes, networking, game rules, UI layout and package identifier were unchanged.
Existing assets and GUIDs were preserved. No push or merge performed.

Final appearance revision: owner confirmed icon visibility everywhere but rejected
the green surround. Regenerated the background in white, rebuilt successfully
and reinstalled with ADB (Success). Final SHA256 is recorded above.

Final padding removal: enlarged artwork from 42% to 72/108 of the adaptive
canvas and replaced white padding with sampled wood. Unity configuration and
ARM64 development build passed; ADB reinstall returned Success. The original
PNG is unchanged; Android launcher masks can trim peripheral corners.

### v1.2.0 minor release (2026-12-03)

Owner requested pushing the pending launcher icon work and publishing a minor
release. Release tag: `v1.2.0`. Android version is now `1.2.0`, version code `2`,
set by the Android build entry point and saved in Player Settings.

Fresh executed validation:
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release`:
  219 assertions passed.
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe
  'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`: fresh ARM64
  IL2CPP development APK succeeded, including icon validation and freshness check.
  Preserved log: `builds/validation/release-v1.2.0-build.log`.
- Unity 6000.6.10f1 `-batchmode -nographics -projectPath
  D:/Users/abdal/Desktop/Alzheimer/client/Alzheimer.Client -runTests
  -testPlatform PlayMode -testResults
  D:/Users/abdal/Desktop/Alzheimer/builds/validation/release-v1.2.0.xml
  -logFile D:/Users/abdal/Desktop/Alzheimer/builds/validation/release-v1.2.0-tests.log`:
  inspected XML: 42 passed, zero failed, two opt-in skips.
- `aapt dump badging builds/android/Alzheimer.apk`: versionName `1.2.0`,
  versionCode `2`, unchanged package `com.yourstudio.alzheimer`, min SDK 26,
  native code `arm64-v8a`.
- `git diff --check`: passed.

Release APK: `builds/android/Alzheimer.apk`, SHA256
`6F3256DC4D5788C65CE3BCFECF4C5B7CA2F10D41E4E545BB8369E74E9CBCA0C4`.
This release build was not installed or tested on a physical phone. Earlier icon
installation evidence above refers to the previous build. Physical touch and
remaining live multiplayer acceptance checks remain open.

Mobile server address (2026-12-03): the Unity menu displays the fixed address
`https://alzheimer-server.onrender.com` in a read-only, disabled field. Connect
uses the constant directly and ignores previous saved server addresses.
Added a Play Mode regression check with an old LAN address saved in PlayerPrefs.
Validation executed:
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- Unity 6000.6.10f1 batch Play Mode (`-runTests -testPlatform PlayMode`):
  43 passed, zero failed, two opt-in skips; results in
  `builds/validation/fixed-server-tests.xml`, log alongside it.
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`:
  fresh Android APK succeeded at `builds/android/Alzheimer.apk`.
No fresh phone installation or live Render connection verification performed.

Root web configuration (2026-12-03): local browser server configuration now lives in repository-root .env.local, loaded by web/next.config.ts. Root .env.example is tracked; local values remain ignored. Deployment and web-local environment variables retain precedence. No gameplay or Unity changes.
Validation for root configuration: npm run test (38 passed), npm run build (passed), dotnet run --project tests/Alzheimer.SmokeTests (passed), and dotnet run --project tests/Alzheimer.Server.IntegrationTests (236 assertions passed). Verified the root environment URL is embedded in the generated browser JavaScript. No fresh Unity or device validation for this web-only change.
Shared root environment configuration (2026-12-03): renamed the local file to .env for both web URL and server CORS. Server reads ALZHEIMER_ALLOWED_ORIGINS from the root file as a fallback to hosting/command-line settings, with unchanged origin validation. Root .env.example documents both keys; Docker excludes local env files. Added integration coverage for file discovery, quotes, precedence and validation.
Validation: dotnet run --project tests/Alzheimer.SmokeTests passed 1,869 assertions; dotnet run --project tests/Alzheimer.Server.IntegrationTests passed 242 assertions; npm run build passed. Verified root .env web URL in browser bundle and live Production-mode server CORS preflight for the file-configured localhost origin. No Unity/device run.

Mobile connection and presentation update (2026-12-03): supersedes the visible
read-only server field above. Android connects automatically on menu entry and
retries failed/lost connections every five seconds when no attempt is in progress.
The address is hidden on all platforms; Editor retains a development Connect
button. Android Create/Join remain disabled until connected. This does not resume
abandoned matches. Player names are saved on Create/Join. Seat width cap increases
from 270 to 295 units and local seat scale from 1.10 to 1.18, preserving card gaps
and bounded hand layout. Menu, table action and settings buttons now share bright
edges, drop shadows, and distinct normal/highlighted/pressed/disabled colors.
Updated the saved-address regression test to verify the hidden URL and button
feedback configuration.
Validation executed:
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- Unity 6000.6.10f1 `-batchmode -nographics -projectPath
  D:/Users/abdal/Desktop/Alzheimer/client/Alzheimer.Client -runTests
  -testPlatform PlayMode -testResults
  D:/Users/abdal/Desktop/Alzheimer/builds/validation/mobile-polish.xml
  -logFile D:/Users/abdal/Desktop/Alzheimer/builds/validation/mobile-polish.log`:
  43 passed, zero failed, two opt-in skips.
Phone launch, automatic hosted connection/retry and touch/visual acceptance remain
pending; Play Mode tests run in Editor and do not exercise Android-only startup.
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe
  'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`: succeeded,
  fresh ARM64 IL2CPP development APK at `builds/android/Alzheimer.apk`.
- `git diff --check`: passed.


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


### Mobile results table and visible hands (2026-12-03)

Mobile results now show Player/Base/Round/Total columns and named face-up hands
from LastCompletedRound. The wider results overlay retains caller, final-turn
order, winners and dismissal. Revealed hands use rows of six cards.

Local hand cards share the draw pile's 126x176 canvas-unit size and use the
available table width. Larger hands scale proportionally with positive gaps,
keeping every slot visible without overlap or horizontal scrolling. Browser
hands wrap with gaps instead of horizontal scrolling; local cards share the
responsive pile dimensions. No gameplay or protocol changes.

Executed validation:
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- Unity 6000.6.10f1 batch Play Mode (`-runTests -testPlatform PlayMode`):
  48 passed, zero failed, two opt-in skips. Results/log:
  `builds/validation/mobile-results-visible.xml` and `.log`.
  Tests cover score columns, revealed cards, ordinary local card size and
  nonoverlapping bounded large hands. An initial test counted inactive rows
  awaiting destruction; corrected to count active rows.
- In `web/`: `npm run test`: 38 passed; `npm run build`: passed.

Fresh phone visual/touch and mixed-client gameplay checks remain pending.
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`:
  fresh Android ARM64 development APK succeeded (63,505,500 bytes), including
  wrapper freshness check. Output: `builds/android/Alzheimer.apk`; preserved log:
  `builds/validation/mobile-results-build.log`. No fresh phone installation.
- `git diff --check`: passed.

Owner-requested phone deployment: bundled ADB `install -r builds/android/Alzheimer.apk`
returned Success on model 2502FRA65G; `am start` launched UnityPlayerActivity.
This records installation and launch only; visual/touch gameplay acceptance
was not performed by the agent.


### Web match-end and King feedback (2026-12-04)

Completed browser presentation milestone: server-confirmed match completion shows
who reached >=100, all lowest-score winners (including ties), sorted totals and a
leave-room action. The finished table stops prompting for turns; results remain
reopenable. Existing server scoring and room lifecycle are unchanged.

King swaps retain public source/destination player names and numbered positions
until the next round, notify the target through a dismissible dialog, and move
two face-down backs between exact rendered slots over 1.8 seconds (formerly .45).
Ordinary snapshots do not interrupt the motion. Reduced-animation users retain
the position notice. No hidden identities are added to public presentation.

Executed validation:
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- In `web/`, `npm run test`: 43 tests passed, including match ties/exit,
  King popup/privacy and slower motion persistence.
- In `web/`, `npm run build`: passed.
- In `web/`, `npx playwright test e2e/abilities.spec.ts`: passed (one real
  two-browser hub test covering J/Q/K, target popup, public swap positions,
  face-down motion and reaction drag). An initial run failed an ambiguous test
  status selector; narrowed to the swap notice before the passing rerun.

No Unity/Android build or physical-device validation was performed for this web-only change.

Completed-match restart: the host can start a fresh match in the same room, retaining players and deck settings while resetting scores, hands and private knowledge. Active matches cannot be restarted. Fresh validation: dotnet run --project tests/Alzheimer.SmokeTests passed 1,869 assertions; dotnet run --project tests/Alzheimer.Server.IntegrationTests passed 259 assertions, including host-only and concurrent restart checks; npm run test in web passed 43 tests.

Web King-swap notification timeout (2026-12-04): target popup and public notice clear after five seconds. Validation: web npm test -- --reporter=dot (44 passed), npm run typecheck passed; dotnet run --project tests/Alzheimer.SmokeTests (1,869 passed).

Android language support in progress (2026-12-04): menu and table settings now
include a saved English/Arabic selector, defaulting to the device language.
Shared runtime typography translates catalog labels and shapes Arabic letters.
Core smoke validation: `dotnet run --project tests/Alzheimer.SmokeTests` passed
1,869 assertions. Dynamic status/error/result translation coverage and full
Arabic bidirectional layout/device acceptance remain open. New localization
Unity tests have been added but have not yet been executed.

Android language validation and installation (2026-12-04): Unity 6000.6.10f1
batch Play Mode (`-runTests -testPlatform PlayMode`) passed 51 tests with zero
failures and two opt-in skips, including ClientLanguageTests. Evidence:
`builds/validation/language.xml` and `language.log`.
Fresh APK build command:
`./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`.
Build succeeded; bundled ADB `install -r builds/android/Alzheimer.apk` returned
Success on the connected phone, then `shell am start -n
com.yourstudio.alzheimer/com.unity3d.player.UnityPlayerActivity` succeeded.
Installation/launch does not establish visual Arabic or touch acceptance.
Dynamic-message coverage and complete bidirectional layout remain pending.

### Mobile language placement and translation fixes (2026-12-04)

Menu language selector now uses a compact 280x64 button anchored in the
upper-left corner, away from decorative cards and room controls. Added missing
Arabic labels, lobby validation, phase instructions, settings ON/OFF states and
anchored dynamic-message translations for turns, room summaries, countdowns,
reaction ranks and results. Captured player names and leading room-code zeroes
are preserved. No gameplay changes.

Executed validation:
- dotnet run --project tests/Alzheimer.SmokeTests: 1,869 assertions passed.
- Unity 6000.6.10f1 -batchmode -nographics -projectPath client/Alzheimer.Client -runTests -testPlatform PlayMode -testResults builds/validation/language-fixes.xml -logFile builds/validation/language-fixes.log: 52 passed, zero failed, two opt-in skips.
- Initial Unity runs caught an editing encoding error in MainMenuScreen.cs;
  restored the original UTF-8 source and reapplied the placement change before
  the successful run.
- No fresh Android build, installation or physical-phone visual/touch check.

Full bidirectional layout and translation of arbitrary server diagnostic text
remain outside this fix; existing language support acceptance remains open.

### Android/web parity (2026-12-05)

Owner request: bring Android appearance, behavior and functionality closer to the
current web app. Comparison found the shared party-paper palette, card artwork,
lobby commands, gameplay actions and presentation settings already present.

First milestone implemented: the recent web match-end and King feedback
experience. Acceptance criteria: sorted score rows with every server-declared
winner highlighted; clear completion/100-point messaging; host-only restart through
the existing authoritative StartMatchV1 endpoint; results can be hidden/reopened;
no turn prompts after match completion; fresh-match presentation state resets.
King swaps show public names and numbered positions for five seconds, notify the
target, and animate face-down cards between rendered slots for 1.8 seconds.
State-only transitions do not cancel the swap. Reduced-motion mode retains notices.
No rule, server, protocol, scene or asset GUID changes.

Second small milestone: main-menu access to the existing settings and the
same English/Arabic quick-start guide used on the web landing page. Enlarged the
settings panel so its existing controls fit within the panel's landscape bounds.

Validation executed:
- `dotnet run --project tests/Alzheimer.SmokeTests`: 1,869 assertions passed.
- `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx`: passed with 25
  existing protocol serialization warnings, zero errors. Log:
  `builds/validation/web-parity-compile-debug.log`.
- Unity 6000.6.10f1 batch Play Mode: **54 passed, zero failed, two intentional
  live/manual skips**, including ranked results, tied-winner highlights,
  host/guest restart controls, results reopening, King notice privacy/expiry,
  state-update motion persistence, and menu settings/help.
  Command: `Unity.exe -batchmode -nographics -projectPath
  D:/Users/abdal/Desktop/Alzheimer/client/Alzheimer.Client -runTests
  -testPlatform PlayMode -testResults
  D:/Users/abdal/Desktop/Alzheimer/builds/validation/web-parity.xml -logFile
  D:/Users/abdal/Desktop/Alzheimer/builds/validation/web-parity-retry.log`.
- `./client/Alzheimer.Client/build-android.ps1 -UnityExe
  'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`: succeeded,
  including wrapper freshness check. ARM64 IL2CPP development APK:
  `builds/android/Alzheimer.apk` (63,360,229 bytes).
  Logs: `builds/validation/web-parity-build.log` and
  `builds/validation/web-parity-build-unity.log`.
- `Unity.exe -batchmode -quit -projectPath
  D:/Users/abdal/Desktop/Alzheimer/client/Alzheimer.Client -executeMethod
  Alzheimer.Client.Editor.PartyDesignPreview.Export -logFile
  D:/Users/abdal/Desktop/Alzheimer/builds/validation/web-parity-preview.log`:
  succeeded. Inspected `builds/design/unity-menu.png` and `unity-table.png`.
  The menu preview exposed an Editor-only Connect/help spacing issue; moved
  Connect lower and rebuilt the APK. These static previews do not validate live
  gameplay or physical touch.
- `git diff --check`: passed.

Initial batch and interactive Unity launches/build failed with exit 198 and
missing Editor license entitlements. The owner refreshed the license; the retry
then ran the tests and built the APK successfully. Initial Release compilation
also failed because the generated Editor project referenced the missing Debug DLL;
normal Debug compilation succeeded. Generated project files were not edited.

Remaining acceptance: inspect English and Arabic menu/settings/results and swap
feedback on a landscape phone, and complete a mixed web/Android match including
host restart. No fresh installation or physical-phone check. Full web equivalence
is not claimed: the browser's theme switch, complete RTL layout and separate
responsive landing/lobby layouts still differ from the native landscape presentation.

### Release v1.5.0 (2026-12-05)

Published the Android/web parity changes with clear commit and release notes.
Android and web package metadata use 1.5.0; Android version code is 5.
No dependencies were upgraded. The ARM64 APK remains a development build.

Validation: the parity milestone above passed 1,869 core assertions and 54 Unity
Play Mode tests (zero failures, two intentional live/manual skips). The release
version-only update was rebuilt using:
`./client/Alzheimer.Client/build-android.ps1 -UnityExe
'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe'`.
Freshness verification succeeded. `aapt dump badging builds/android/Alzheimer.apk`
confirmed `versionName='1.5.0'` and `versionCode='5'`.
Logs: `builds/validation/v1.5.0-build.log` and `v1.5.0-build-unity.log`.

Release assets: `Alzheimer-v1.5.0-android-arm64.apk` (44,303,043 bytes) and
`SHA256SUMS.txt`. A byte-identical APK was copied to
`D:/Users/abdal/Desktop/Alzheimer-v1.5.0-android-arm64.apk`; SHA-256 comparison passed.
No new physical-phone installation or gameplay validation was performed.
### Android stabilization ? 2026-12-05

Implemented coherent public/private projections, correlated commands and lobby
operations, final-turn draw eligibility, zero-argument RoomClosed handling,
bounded transport/queue operations, explicit suspension/session retirement,
singleton/subscription/gesture cleanup, private reveal acknowledgment handling,
Arabic glyph sizing and bounded diagnostic export. Rules, shared backend, web
source, scenes and asset GUIDs are unchanged.

Unity Play Mode: **99 passed, zero failed, one opt-in device skip**. This includes
actual Unity table controls through real production-engine final-turn scoring,
100 full menu/table/menu cycles, snapshot/response permutations, late reveals,
clock fixtures and malformed projection bounds. Core smoke:1,869 assertions;
server integration:259; web unit:44; browser end-to-end:9; web production build passed.

The owner enabled OEM USB input security. Physical Android gameplay against a
wire peer and then the deployed browser UI completed scored rounds, including
Android final turns and RoomClosed cleanup. Android development diagnostics were
exported by touch and retrieved. Arabic heading clipping was reproduced and fixed.
Development/release build modes, symbols/checksums, build provenance and a manual
licensed Windows CI workflow were added. Remote CI and production signing remain open.

Final APK, focused device and soak results, exact commands and remaining acceptance
are maintained in [ANDROID_STABILITY_AUDIT.md](ANDROID_STABILITY_AUDIT.md)
and [ANDROID_TEST_MATRIX.md](ANDROID_TEST_MATRIX.md). Comprehensive production
acceptance remains open; focused checks do not prove an APK is crash-free.

Android v1.5.1 release packaging: version 1.5.1/code 6. Both stabilization APK modes
built; the release APK is repackaged with the new patch version. The owner stopped
the physical deployed-browser soak after 12 min 22 s: 19 scored rounds, 10 matches,
12 native final draws, Jack/Queen, penalties and server ability expirations.
No matching fatal/ANR/managed-error entries were found in captured app logcat.
The 60-minute criterion and broader acceptance remain open. See the audit for
exact hashes and build provenance. An idle-menu disconnect notice is a known
minor presentation defect. Publication was explicitly authorized by the owner.
