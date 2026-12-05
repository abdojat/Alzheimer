# Android behavioral parity and test matrix

Updated 2026-12-05. Rules: `Alzheimer_Card_Game_Rules_v1.1.md`. Web reference:
gameConnection.ts, gameStore.ts, RoundTable, ActionBar, PlayerSeat, RoundResults
and protocol.ts. Implementation status and verification status are distinct.

| Phase / interaction | Expected / web behavior | Android behavior after fixes | Regression evidence / remaining check |
| --- | --- | --- | --- |
| Initial deal / two-card peek | Private two-position peek; physical backs remain hidden | Existing peek UI retained; request reveal tied to accepted command | Existing peek/privacy tests; complete device flow pending |
| AwaitingDraw | Local active player must draw | Pile enabled only with coherent state and room/transport | Shared CanDraw predicate, wire fixture |
| FinalPhase draw | Mandatory draw, skip caller, no reactions | FinalPhase included in same predicate | Actual draw-pile onClick through WebSocket completion passed |
| AwaitingDrawResolution / draw view | View private draw, keep/replace/discard | Automatic temporary draw view; authoritative resolution options retained | Existing draw view test; fixture discard passed |
| Replacement | Selected local slot, resulting hand face down | Current slot and resolution revalidated before send | Existing engine tests; UI live replacement pending |
| Activate J/Q/K | Only projected available ability, 30s | AvailableDrawResolutions and active turn checked | Ability UI tests; device timeout pending |
| Jack | Reveal one own card on resolution | Correlated accepted sequence consumes reveal request | Ability/reveal tests; unrelated-update permutations pending |
| Queen | Discard own card; dual-rank reaction targets | Existing target UI and authoritative ranks retained | Queen UI/engine tests; real APK dual-rank throw pending |
| King | Own/opponent slot, blind swap and unknown incoming cards | Revalidates current player/index/rank/deadline; existing opaque motion and notices | King presentation/privacy tests; mixed-client live pending |
| Ability expiration | Server discards without effect | Server deadline remains authority; local UI uses monotonic server-date anchor | UI expired-controls test; skew/delay device tests pending |
| Post-resolution decision | Call or End Turn only per projection | CanCallAlzheimer/CanEndTurn checked immediately | Fixture End Turn; engine call tests |
| Manual call | Exactly post-resolution; final turns | Existing flow retained, no pre-draw call | Real Unity UI ordinary turn and peer call through production engine passed; physical APK call pending |
| Automatic empty hand | Immediate reaction suppression, all other subsequent turns | Follows server projections | Engine/server assertions; device UI pending |
| Reaction throws | Rank-only, multiple throws, any player | Existing drag/select retained, window/Done/index revalidated | Drag test and core/server checks |
| Incorrect throw | Return/reveal same card, immediate unknown penalty or +10 | Event-specific reveal waits for coherent private sequence | Both event/private arrival orders, duplicate suppression and opponent-index exclusion passed |
| Reaction Done | Irreversible until next window | Current window ID and Done projection guards | Existing reaction controls tests |
| Reaction expiry | No stale interaction, server advances | Local controls expire against anchored clock | UI expiry and +/-6 hour server-anchor fixtures passed; physical skew/delayed snapshot recovery pending |
| Draw depletion | Resolve last draw and applicable reaction, then score | Renders authoritative phase/results | Core/server checks; actual APK exhaustion pending |
| Final-turn resolution | Ordinary draw/resolution/abilities, no call/reaction | Existing projection options and FinalPhase draw fix | Both controlled wire fixture and actual Unity UI/production-engine scored round passed; physical APK final turn pending |
| Round scoring | Reveal once; base/round/total; caller doubling | Existing results and ranked rows retained | Existing results tests, core/server scoring assertions |
| Continuing round | Same host, fresh deal/knowledge | Server projections reset presentation | Existing results/new-round tests |
| Match completed / tied winners | All declared winners, no turn prompts | Existing match results and reopen action retained | Existing winner/restart UI tests |
| Fresh match restart | Host only; same room/settings; scores reset | Explicit Starting operation prevents duplicate requests | Existing UI/server restart tests |
| Settings / language | Local reduced motion/sound/vibration; English/Arabic | Existing design retained; diagnostics export added | Font/localization/settings tests; Arabic heading clipping reproduced/fixed; complete RTL/device review pending |
| Room codes / names | Six digits as string; localized digit entry | Existing Arabic/Persian conversion and leading zeroes retained | Existing menu tests; emoji/mixed-name keyboard device tests pending |
| Create/Join | Exclusive operation, valid connection | Network operation gate and response epoch | Live Unity hub create passed; all join failure combinations pending |
| Start while guest join completes | Early updates cannot precede established local identity | Hold latest early projections during join/create, apply after membership | Implemented; dedicated race fixture pending |
| Leave | Clear hidden state, bounded operation, new lobby usable | Clear locally before navigation; failure disconnects | Cleanup and navigation tests; lost ACK pending |
| RoomUpdated | Current room only, retain stable local ID | Reject unrelated/retired membership broadcasts | No server roster revision; out-of-order same-room rosters unresolved |
| RoomClosed | Zero-argument event clears entire session/UI | Correct frame dispatch, pending cancellation, hidden state cleared | Serialized ProcessFrame regression passed |
| Connection loss / clean Close / server shutdown | No session resume under MVP | Typed state; room retirement on transport shutdown | Real connect test; complete clean/unclean shutdown fault matrix pending |
| Background / resume | Hide private info, validate session before interaction | Pause deliberately disconnects; resume requires a fresh room | Implemented; physical menu Home/resume exercised; active-match background matrix pending |
| Public/private arrival orders | No stale actions or identity exposure | Private embeds public; both orders converge; old private cannot regress UI | All six public/private/response orders, duplicate/stale snapshots passed; multi-sequence races remain open |
| Rejected command with new state | Apply snapshots then show error | Correlated newer state applied even if rejected | Real completion in UI wire fixture passed |
| Duplicate/late response | Cannot clear a newer pending command | Active command ID + epoch + generation checks | Stale rejection regression passed |
| Invocation timeout / lost ACK | Outcome unknown; never unsafe retry | Retire connection/session instead of resubmitting | Implemented; injected timeout pending |
| Unknown protocol / malformed JSON | Fail safely, disable actions if stream unusable | Validate event payload and version; bounded parser preserved | Existing fragmented UTF8/multiple-frame tests; malformed permutations pending |
| Scene transitions | One manager/UI/EventSystem, bounded subscriptions | Actual singleton retained; duplicate objects disabled immediately | 100 full menu/table/menu cycles (200 transitions) and inactive-singleton regression passed |
| Disable/enable / duplicate initialize | No duplicate UI/subscriptions | Screens initialize once and resubscribe on enable | Ten menu disable/enable cycles, idempotent initialization and rejected-start retry passed |
| Gesture revision / pointer ownership | One operation; cancel stale drag/long press | Owner pointer and render revision guards, pause/disable cancellation | Existing reaction-drag test passed; multitouch/modal device matrix pending |
| Animation / reduced motion | Authority independent of presentation | Existing opaque bounded motion retained, subscriber failures isolated | Existing motion/reduced-motion tests; profiler pending |
| Work queue / low memory | Bound optional work, recover instead of stale authority | 2048 queue cap, 128/frame, overflow retirement; optional resource unload | Preventive implementation; actual Android burst/memory tests pending |
| Android development/release | IL2CPP ARM64, SDK26+, preserved resources/DTOs | Separate build flags, symbol output, HTTPS release, configurable URL | Fresh build verification recorded in audit |
| Android CI | Test failure/missing results fail job | Manual licensed Windows runner workflow, artifacts | Not executed remotely |

## Device evidence requirements

Record APK hash/build mode, device/OS, test date, server revision, participants,
commands, logcat excerpt, screenshots and observed outcome. Separate native
signals/FATAL EXCEPTION, ANR, managed exceptions, transport failures, server
rejections and soft locks. Installation and launch alone prove none of the
gameplay, multitouch, Arabic shaping or 60-minute multiplayer soak criteria.

The audit's issue register is the source for current execution results. Pending
rows remain acceptance work rather than implicit passes.

## Physical execution record (2026-12-05)

OEM INJECT_EVENTS restriction was resolved by the owner enabling USB debugging
security settings. Actual Android touch tests completed scored rounds against a
SignalR peer and the deployed browser UI, including mandatory final-turn draw,
discard/end, continuing round and RoomClosed private-state cleanup. The browser
and Android result tables agreed. Settings diagnostic export was touch-driven
and pulled successfully. These runs used intermediate build hashes; the audit
identifies them separately from final APKs and records the final device/soak run.

The tracked `scripts/android-browser-soak.cjs` fixture uses actual browser controls
and guarded ADB touches at 2400x1080. It stops before touching if the phone leaves
the app, records public sequence progress, scores and OS PSS/RSS/CPU samples,
and supports an operator `stop` file in its output directory. It does not collect
Unity CPU frame timings, GC allocation or object counts; those remain profiling work.

Owner-stopped sustained run: 742.01 s, 19 scored rounds, 10 matches, 12 native final
draws, 7 native calls, 12 incorrect throws, Jack/Queen resolutions, 3 ability
expirations and 2 reduced-motion changes. King and valid reaction throws did
not occur in this sample. The 60-minute requirement remains unverified. No matching
fatal/ANR/managed error entries were found in captured app-process logcat.
Idle-menu pause/disconnect can show a misleading generic room-closed notice;
it is dismissible and remains an open presentation defect (audit A34).
