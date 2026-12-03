# P3B-2 validation record — 2026-12-03

P3B-2 remains incomplete. Unity Editor compilation, existing Play Mode tests, single-client Unity SignalR connectivity, Android build/install/launch and one actual Editor-host/Android-guest scored LAN round are verified. Live special-ability/reaction edge cases and final usability acceptance remain pending. P4 has not started.

## Baseline and implementation

- Branch: `feat/p3b2-live-multiplayer-validation`; HEAD at task start: `c60b8ee`.
- Working tree was clean. `git merge-base --is-ancestor c60b8ee main` returned 0 (local main; no remote fetch performed).
- Reviewed repository/scoped instructions, full v1.1 rulebook, roadmap, README, Unity version/packages, table/menu/card UI, network transport/DTOs, Play Mode tests, server protocol, hub and room store.
- Existing P3B-2 controls and protocol remain implemented. Scenes, GUIDs, packages and rulebook were preserved. The owner's later landscape request intentionally changes orientation through Unity Editor APIs.
- Fixed `GameTableScreen.RenderHand`: deactivate retired card objects before deferred `Destroy`, so obsolete cards stop rendering/accepting input immediately. Extended the existing ten-card regression to assert retired objects are inactive and exactly ten current cards remain active.
- Fixed test assertions: action-label lookup now ignores inactive retired UI, and serialized `targetPlayerId` is asserted as a JSON null token rather than a missing token. These caused three initial test failures (including a null button lookup), not three proven gameplay-rule bugs.
- Added optional `-Interactive` to the existing Android script; its default batch path is unchanged. This avoids the batch headless entitlement failure while using the valid Personal license and existing ARM64 IL2CPP build method.

## Checks actually executed

| Command/check | Result |
|---|---|
| `dotnet run --project tests/Alzheimer.SmokeTests -c Release` | Pass: 1,869 assertions |
| `dotnet run --project tests/Alzheimer.Server.IntegrationTests -c Release` | Pass: 216 assertions using .NET SignalR clients |
| `dotnet build server/Alzheimer.Server -c Release` | Pass: 0 warnings, 0 errors |
| `dotnet build client/Alzheimer.Client/Alzheimer.Client.slnx -c Release` | Pass: 22 warnings (CS0649/UAC1001), 0 errors; generated C# solution only |
| `dotnet run --project server/Alzheimer.Server -- --urls http://0.0.0.0:5050` | New instance failed: address already in use; existing listener left running |
| `Invoke-RestMethod http://127.0.0.1:5050/health` | Existing listener returned `status=ok`, `service=Alzheimer.Server`, `phase=authoritative-multiplayer`; listener build provenance not established |
| Unity 6000.6.10f1 batch Play Mode with live-server environment variable | Blocked before compilation/tests by licensing; no results XML |
| Unity 6000.6.10f1 interactive `-runTests -testPlatform PlayMode` | Initial run: 17 pass / 4 fail. After fixes and a controlled server restart: 21/21 pass, no skips. Final regression run: 21/21 pass, no skips; Editor exit 0 |
| Bundled Android SDK `adb.exe devices -l` | Empty device list |
| `./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe' -Interactive` | Pass: development ARM64 IL2CPP APK, 62,399,416 bytes; Editor exit 0 |
| Bundled ADB `install -r builds/android/Alzheimer.apk` and `shell am start -n com.yourstudio.alzheimer/com.unity3d.player.UnityPlayerActivity` | Phone became available later; installation returned Success, launch displayed portrait main menu on model 2502FRA65G |
| `EditorHostAndAndroidGuestCompleteConfiguredLanRound` filtered interactive Test Runner run | Pass: 1/1, zero skips; actual Editor host + owner-operated Android guest completed round 1 through scoring and round 2 reset |
| Full suite after adding opt-in device harness | 22 discovered: 21 passed, zero failed, one intentional skip (device harness disabled); live single-client test passed |
| Current landscape suite (`builds/validation/landscape-current.xml`) | 23 discovered: 22 passed, zero failed, one intentional skip for the manually operated device harness; actual live single-client test passed; Editor exit 0 |
| Latest fewer-taps suite (`builds/validation/fewer-taps-ready.xml`) | 24 discovered: 23 passed, zero failed, one intentional skip for manual-device acceptance; actual live single-client test passed; Editor exit 0 |
| Latest fewer-taps Android build using `build-android.ps1 ... -Interactive` | Pass: development ARM64 IL2CPP APK, 57,866,341 bytes; Editor exit 0; `adb install -r` returned Success and UnityPlayerActivity launched on the phone |
| `dotnet run --project tests/Alzheimer.SmokeTests` | Pass: 1,869 assertions; final log `builds/validation/smoke-final.log` |
| Landscape Android build before the fewer-taps follow-up, using the same `build-android.ps1 ... -Interactive` command | Pass: development ARM64 IL2CPP APK, 57,866,700 bytes; Editor exit 0; generated C# solution build also passed (22 existing warnings, zero errors) |
| Pre-follow-up landscape APK install/launch and screenshot | `adb install -r` returned Success; `am start` launched UnityPlayerActivity; `landscape-phone-menu.png` shows landscape two-column menu on the physical phone |

Unity invocation from repository root:

```powershell
$env:ALZHEIMER_TEST_SERVER_URL = 'http://127.0.0.1:5050'
& 'C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe' -batchmode -nographics -projectPath D:\Users\abdal\Desktop\Alzheimer\client\Alzheimer.Client -runTests -testPlatform PlayMode -testResults D:\Users\abdal\Desktop\Alzheimer\builds\validation\playmode.xml -logFile D:\Users\abdal\Desktop\Alzheimer\builds\validation\playmode.log | Out-Default
```

The PowerShell invocation returned 1. The actual Editor log reports `com.unity.editor.headless` missing, `No valid Unity Editor license found. Please activate your license.`, and application return code 198. This distinguishes wrapper status from the Editor's reported status. Local evidence: `builds/validation/playmode.log` (ignored build output). No test/assertion count can be reported for that batch attempt.

The owner confirmed a Personal license. Removing `-batchmode -nographics` allowed the interactive Editor to compile and execute Test Runner successfully. No license change was needed. Desktop UI inspection was unavailable because the computer-use skill requires `node_repl`, which this session does not expose; interactive command-line Test Runner was available. An initial Start-Process tool invocation was policy-blocked; direct invocation produced the diagnostic log.

Final successful command (same environment variable as above):

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe' -projectPath D:\Users\abdal\Desktop\Alzheimer\client\Alzheimer.Client -runTests -testPlatform PlayMode -testResults D:\Users\abdal\Desktop\Alzheimer\builds\validation\playmode-final.xml -logFile D:\Users\abdal\Desktop\Alzheimer\builds\validation\playmode-final.log | Out-Default
```

The initial live test failed to connect; the pre-existing server listener was subsequently found absent. Started a controlled server with `dotnet run --project server/Alzheimer.Server --no-build -- --urls http://0.0.0.0:5050`, verified health again, and the actual Unity transport test passed in both subsequent runs. No client transport root-cause bug is inferred from that initial failure. XML reports 21 tests and zero failures/skips; its `asserts=0` field is not treated as an assertion count.

## Verification boundaries

- **Automatically verified:** core/server tests, generated solution compilation, Unity Editor compilation/package loading and all 21 current Play Mode tests, including actual Unity negotiation/handshake/create-room/stable local ID/one-seat roster and disconnect execution. Loopback health returned `ok`.
- **Device observation:** fresh APK installed and launched; captured portrait main menu. This is device launch evidence, not touch/gameplay acceptance.
- **Owner-operated device verification:** LAN connect/join, initial peeks, turn progression, draw/view/discard, voluntary call, host final turn, round result and new-round projection worked in order. Owner confirmed the sequence and reported the interface was not user friendly. Host base 29 doubled to 58; guest caller base 17 stayed 17. Phone screenshot matched the Editor's received score projection; round 2 started with fresh hidden hands while round 1 results remained visible. Evidence: `builds/validation/android-round.xml` (1/1 pass), `android-round.json`, `android-round-results.png`. Phone Android version: 16.
- **Still unverified:** live J/Q/K abilities, reaction-throw/penalty/depletion/concurrency edge cases, automatic calls, exhaustive wire-level private-card checks across two Unity clients, match completion/tied winners, full safe-area/touch coverage and final usability acceptance. Fixture and .NET tests do not replace those live checks.
- The phone initially was absent, then appeared in ADB. Wi-Fi route is `192.168.137.0/24`, with phone `192.168.137.163` and PC hotspot `192.168.137.1`. ADB input tap/text/key injection failed with `SecurityException: INJECT_EVENTS permission`; manual phone operation is required. No security setting was changed.
- APK SHA256: `8702BC658608F214419016F2CEB5745E21F4A218989E9DED18F1A9354C12B6F6`. Build log: `client/Alzheimer.Client/build-android.log`; launch screenshot: `builds/validation/android-menu.png`. Both are local ignored evidence.
- Remaining live-client cases: Jack/Queen/King including expiration and privacy, Queen dual ranks/empty-hand call, reaction chains/unknown throws/penalties/depletion/concurrency/Done, automatic calls, match completion/tied winners. The successful normal round established voluntary call/final-turn scoring and new-round reset, not all these cases.

## Owner execution steps

The normal-round steps below were successfully executed before the landscape refresh. Repeat the visual/touch checks for the new presentation and use the remaining-case list above for outstanding acceptance.

1. Open the project with **6000.6.10f1**. The owner's Personal license was accepted in interactive mode without repair; use that mode if batch headless licensing fails. Launch the Editor from a process with `ALZHEIMER_TEST_SERVER_URL=http://127.0.0.1:5050`; setting it after the Editor has started does not update that process. If Hub is already running, its child Editor may inherit Hub's older environment; launch the Editor executable directly from the configured PowerShell instead.
2. Run the command above or **Window > General > Test Runner > PlayMode > Run All** in the configured interactive Editor. Export the actual results. Require all 21 discovered tests to pass, including `UnitySignalRClientConnectsAndCreatesRoomAgainstConfiguredServer` (not skipped); inspect failures before building Android. The optional test checks one transport's connect/create identity/roster flow and disconnects; it does not establish a full round or server cleanup assertions.
3. Identify the existing port-5050 listener before starting another server. Run the server command above when the port is free. Verify `/health` from both PC loopback and phone browser using the PC's current LAN IPv4. The observed Ethernet address was `192.168.116.14`; recheck with `ipconfig`. The Wi-Fi interface had a link-local address during this run; do not assume it provides a usable phone LAN route. Resolve network/firewall access as needed.
4. After successful Editor tests, run `./client/Alzheimer.Client/build-android.ps1 -UnityExe 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Unity.exe' -Interactive` once, with other Editors closed. Preserve the log and confirm a fresh ARM64 IL2CPP development `builds/android/Alzheimer.apk`. Omit `-Interactive` on machines whose batch licensing works.
5. Connect a USB-debugging phone and authorize it; verify `adb devices -l`, then `adb install -r builds/android/Alzheimer.apk`. Launch the app and check portrait/safe areas, scrolling and touch. Record phone model, Android version, build commit and launch result.
6. Editor host and Android guest enter the same `http://<PC-LAN-IP>:5050`. Connect separately; host creates; guest joins using its code. Record equal two-seat rosters, distinct stable local IDs, host-only Start, automatic scene transitions, four hidden cards each, and two private initial peeks each. Never record hidden card values or credentials in shared logs.
7. Host draws/views and resolves; both observe public updates while only host sees the private draw. Open reactions, throw/Done as appropriate, then verify the guest can draw on the next turn. Continue a full round through a call, all required final turns, authorized completed-hand revelation and scores on both screens. Record command rejection/timeout and stale-ack behavior rather than treating submission as success.
8. Exercise each pending gameplay case above over additional rounds as necessary; ordinary random play does not guarantee every ability/edge case. Compare both screens, check temporary reveals hide again, confirm King received-card knowledge resets, and verify no opponent private identity arrives before authorized round revelation. Record expected versus observed outcomes and evidence for each case. Separately verify new round and eventual match winners; ties/depletion need targeted reproducible scenarios.
9. Repeat menu/table navigation and verify touch/safe areas. Preserve Test Runner XML, build log and sanitized session evidence. Only mark P3B-2 complete after two actual Unity clients finish a correctly scored full round and required acceptance cases have evidence. Merge and P4 planning remain blocked by that acceptance gate; nothing was pushed or merged.

## Opt-in actual Editor + Android round harness

`EditorHostAndAndroidGuestCompleteConfiguredLanRound` uses the actual Unity NetworkManager, not a substituted .NET client. It connects an Editor host, creates a room, writes a public room code/instruction file, waits for a manually operated Android guest, starts the match, peeks/draws/discards/ends as host, marks reaction Done, waits for the Android turn and call, completes the host final turn and asserts receipt of two-player round scoring. Every host command awaits its matching acceptance; errors fail the test. It writes no hidden card identities. This is a narrow normal-turn/call/final-turn scenario, not special-ability or exhaustive privacy acceptance.

Example invocation (server running; use a new progress filename per run and no existing `.ack` file):

```powershell
$env:ALZHEIMER_ANDROID_ROUND_SERVER_URL = 'http://192.168.137.1:5050'
$env:ALZHEIMER_ANDROID_ROUND_PROGRESS_PATH = 'D:\Users\abdal\Desktop\Alzheimer\builds\validation\android-round.json'
& 'C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe' -projectPath D:\Users\abdal\Desktop\Alzheimer\client\Alzheimer.Client -runTests -testPlatform PlayMode -testFilter EditorHostAndAndroidGuestCompleteConfiguredLanRound -testResults D:\Users\abdal\Desktop\Alzheimer\builds\validation\android-round.xml -logFile D:\Users\abdal\Desktop\Alzheimer\builds\validation\android-round.log | Out-Default
```

Read the room code in the progress file, join from the phone, peek two cards, wait through the host turn/reactions, then draw/reveal/discard and call Alzheimer. The host automatically takes its final turn. Inspect phone and Editor scores before writing `<progressPath>.ack` (for the example, `android-round.json.ack`). Each manual stage has a bounded five-minute timeout. No arbitrary sleeps or public external servers are used. The test is skipped by default unless both dedicated environment variables are set. The preceding 21/21 suite result predates this additional opt-in test.

## Owner-requested landscape presentation milestone

After confirming the successful phone sequence, the owner requested improved overall visual design/readability, horizontal play and cards resembling actual playing cards. This supersedes earlier portrait presentation requirements; it does not change game rules.

- Landscape-only autorotation supports both horizontal directions. Both Android configuration entry points use Unity PlayerSettings APIs; existing scenes/GUIDs remain intact. Runtime CanvasScaler reference is 1920x1080.
- Fixed Unity orientation API ordering: enabling both landscape directions before disabling portrait prevents Unity from retaining portrait as the last allowed direction. Both Editor configuration paths share this guarded method. Saved ProjectSettings now confirms portrait flags 0/0 and landscape flags 1/1. An additional incremental APK build was necessary to include this correction; no costly rebuild is counted as a device pass by itself.
- Landscape menu has separate connection and table areas with persistent field captions. The table places the hand/piles on the left and a larger action panel on the right. Dark felt, ivory faces, gold primary actions, plain-language phase guidance and one-based selection labels replace the earlier diagnostic styling.
- `PlayingCardArtwork` in `CardView.cs` builds rounded card surfaces, mirrored rank/suit corners, red/black suits, number pips and patterned opaque backs using uGUI. No image dependency or asset GUID was added. Hidden artwork clears corner/pip identities; selection never reveals a card. Drawn artwork follows the existing temporary-reveal deadline, and discard artwork uses only the public top card.
- Card size fits the available hand viewport; large hands remain horizontally scrollable. Round-result height now follows actual wrapped text layout instead of a fixed character-count estimate.
- Added `LandscapeTableSeparatesHandAndActionsAndHidesCardArtwork` for canvas shape, nonoverlapping hand/actions, card height bounds, face styling and hidden/selected privacy behavior.
- Repeated live runs exposed a race in the original one-client test: the public `RoomUpdated` broadcast intentionally precedes caller-specific CreateRoom completion and omits local identity. The test now waits for the entitled response, then verifies matching stable local/roster IDs and host flag. This was a test synchronization bug, not a proven production transport bug.
- An attempted optional Editor screenshot helper did not compile because the project excludes Unity's ScreenCapture module; it was removed without adding a dependency. No pass is attributed to that failed attempt.
- Pre-follow-up landscape APK SHA256: `DD608AEBE8C8E31381A6517132590ED240AC64EA75114A70C94549D1B108297B`. Bundled SDK `aapt dump badging` confirms minimum SDK 26, Internet permission and only `arm64-v8a`; `aapt dump xmltree ... AndroidManifest.xml` confirms orientation attribute `0xb` and development cleartext enabled. `ProjectSettings.asset` changes were generated by the Editor APIs, not handwritten. The earlier APK hash/size above identifies the separately validated pre-refresh LAN round.

## Fewer-taps UX follow-up

The owner confirmed that the landscape/card presentation "worked like a charm" and selected fewer taps to draw/resolve as the next improvement. A subsequent landscape LAN session reached actual phone gameplay and card rendering, but its Editor exited without test XML or scoring completion; it is not counted as another automated full-round pass. Evidence screenshots: `landscape-phone-table.png` and `landscape-phone-current.png`.

- Newly received private draws display automatically for five seconds. Discard, keep-in-selected-slot and available ability actions appear immediately; optional reveals follow primary actions. End Turn precedes Call Alzheimer, and Hide Round Results is available before lengthy score details.
- Manual re-reveal now rerenders resolution controls immediately. Previously, viewing the draw did not itself refresh those controls, which could require an unrelated card selection to make them appear.
- Repeated snapshots do not restart an automatic reveal; expiry clears both text and suit/rank artwork. Hand cards never auto-reveal as a side effect of drawing or selection. Existing server command acknowledgements and phase/call rules remain unchanged.
- Selected-card outlines no longer inherit the translucent frame alpha, and spectator guidance says who is playing instead of instructing an inactive player to draw/resolve.
- Regression `NewPrivateDrawAutomaticallyRevealsAndOffersResolutionWithoutExtraTap` covers immediate visibility/actions, disabled Keep until slot selection, primary-before-optional action order, unchanged deadlines on duplicate snapshots, expiry, manual re-reveal and hand privacy.
- After the resumed session, interactive Unity startup briefly failed with a missing UI entitlement (198). The owner reopened Hub/refreshed the Personal license; the subsequent actual Test Runner run passed 23 tests with zero failures and one intentional skip. No pass is attributed to the failed startup.
- Latest fewer-taps APK SHA256: `C3917DF5AA27ABE287CA0D9A36A442F3258A7AA2FC5E7574871DADCA1C5F9B58`. APK inspection reconfirmed minimum API 26, ARM64-only native code, Internet permission, landscape orientation attribute `0xb` and development cleartext enabled. Earlier hashes above identify earlier builds and their separate device evidence.

## Changed-file inventory

- `AGENTS.md`
- `.github/copilot-instructions.md`
- `.github/instructions/unity-client.instructions.md`
- `README.md`
- `docs/DEVELOPMENT_ROADMAP.md`
- `docs/P3B2_VALIDATION.md`
- `client/Alzheimer.Client/build-android.ps1`
- `client/Alzheimer.Client/Assets/Editor/BuildAndroid.cs`
- `client/Alzheimer.Client/Assets/Editor/SceneGenerator.cs`
- `client/Alzheimer.Client/Assets/Scripts/UI/SceneBootstrap.cs`
- `client/Alzheimer.Client/Assets/Scripts/UI/MainMenuScreen.cs`
- `client/Alzheimer.Client/Assets/Scripts/UI/GameTableScreen.cs`
- `client/Alzheimer.Client/Assets/Scripts/UI/CardView.cs`
- `client/Alzheimer.Client/Assets/Tests/SceneBootstrapPlayModeTests.cs`
- `client/Alzheimer.Client/ProjectSettings/ProjectSettings.asset` (Unity Editor API-generated orientation update)
