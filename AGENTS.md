# Alzheimer — instructions for coding agents

This file applies to the **entire repository**. Read it before changing code. Do not treat this project as generic Cabo/Cambio.

## Mandatory first step — start from development

**Every new implementation task must originate from the latest remote `development` branch.** This includes features, bug fixes, refactoring, tests, documentation, build tooling and CI changes. Do not start a development task from `main`, `release`, an old feature branch or a stale local checkout, even if the repository's default branch or current environment is `main`.

Before editing anything, read the [coding agent guide](docs/CODING_AGENT_GUIDE.md) from `development`, inspect the current checkout and fetch the latest remote refs. Use a new short-lived task branch based on `origin/development`. If using a GitHub connector instead of a local checkout, resolve the current `development` commit explicitly and create the task branch from that commit. Preserve existing uncommitted changes and never force-reset or delete unrelated work.

## Source of truth

1. **Canonical gameplay rules:** `docs/Alzheimer_Card_Game_Rules_v1.1.md` (read in full before gameplay changes).
2. Explicit later decisions from the project owner supersede that document; update the rulebook and tests in the same change if a rule changes.
3. Existing implementation and tests describe **what exists**, not necessarily what the rules require.
4. If there is a genuinely unspecified behavior, mark it as a question or TODO; do not silently invent game rules.

## Git workflow (owner decision 2026-12-19)

- `development` is the integration branch for ongoing work. Start every new task on a fresh branch from the latest `origin/development`; use `feature/<name>`, `fix/<name>`, or another descriptive task prefix (see [branching workflow](docs/BRANCHING_WORKFLOW.md)).
- Keep work off the three permanent branches directly. Open task PRs against `development`, not `main` or `release`. Validate the code and merge a completed task into development after its required checks succeed.
- `release` is the staging/release-candidate branch. Promote via a PR from `development` to `release` only when the owner requests a release. Run staging validation and fix blockers in task branches from development.
- `main` is the Play Store-ready production branch. Only promote a reviewed, validated `release` to `main` when the owner requests production promotion. Do not equate merging with publishing; signing, uploading, rollout and deployment are separate actions.
- Use merge commits for long-lived branch promotions; do not squash/rebase/force-push the permanent branches. Never delete them. No direct pushes or out-of-order promotions (except the explicitly owner-authorized initial baseline).
- A Codex/agent working on the repo must read these rules before selecting a branch. If the task is development work, do not ask for routine branch-selection clarification; use development as the base.

## Repository map

- `core/Alzheimer.Core/`: pure .NET 10 rules engine with deterministic setup and private peeks, J/Q/K abilities, rank-only reactions, executable final turns, round scoring, draw-exhaustion handling, and match progression through cumulative score 100.
- `server/Alzheimer.Server/`: ASP.NET Core 10 / SignalR authoritative multiplayer server; in-memory rooms with one core engine per active match, versioned commands, serialized actions, private/public projections, and server-controlled deadlines. Unity connectivity and one Editor/Android scored LAN round are verified; see the validation record for remaining live cases.
- `tests/Alzheimer.SmokeTests/`: executable basic checks. Existing tests do **not** prove gameplay is finished.
- `client/Alzheimer.Client/`: Unity 6 editor project for an Android landscape client (owner decision 2026-12-03), uGUI presentation and Android build script.
- `unity/StarterCardTable.cs`: older reference demo; do not duplicate it into the client unless justified.
- `docs/`: authoritative rulebook and implementation roadmap.

## Working procedure

1. Inspect the relevant code, exact Unity `ProjectVersion.txt`, package manifest, README and applicable instructions before editing.
2. State the smallest coherent milestone and acceptance criteria; implement **one milestone at a time**. Prefer a working vertical slice over a broad scaffold.
3. Preserve existing code, scenes, Unity `.meta` files and stable GUID references. Use Unity Editor APIs for scene/asset generation, not handwritten serialized scene YAML.
4. Separate deterministic pure game rules from server authority and from Unity presentation. The server calls `AlzheimerRoundEngine`; avoid duplicating rule decisions in Hub methods or Unity MonoBehaviours.
5. Add or update automated tests for each rule or regression fixed. Run `dotnet run --project tests/Alzheimer.SmokeTests` from repository root; run Unity validation/builds where the Editor is available.
6. Do not claim any test, Android build, physical-device check or multiplayer scenario passed unless it was actually executed successfully. Report exact commands and remaining blockers.
7. Do not add a large dependency, change Unity versions, reset project settings, rewrite the app, or delete existing assets without a clear reason. Follow the branch workflow above.
8. Keep README and `docs/DEVELOPMENT_ROADMAP.md` current when an implementation milestone is completed.

## Essential game invariants (summary only)

- 2–10 players; host chooses 1–4 combined 54-card decks (52 + 2 Jokers per deck); host starts every round and play is clockwise.
- Four face-down cards per player at deal; owners initially peek at two. A player's knowledge is private and **separate from the card's physical face-down state**.
- Every normal turn requires drawing and viewing a card. Keep/replace, discard, or (for a drawn J/Q/K) activate a 30-second ability. Newly placed hand cards stay face down.
- Jack peeks own card; Queen discards one own card; King blind-swaps any own card with any opponent card. Received card becomes unknown. Ability cards discarded on resolution; failed/expired ability has no effect.
- **Voluntary Alzheimer call only after fully resolving the drawn card and before the reaction window.** Not before draw, not during ability or reaction windows; one caller only.
- Reaction phase lasts up to 30 seconds; all players can throw any number of cards matching **rank only**, not suit. Done is irreversible within that window. Queen exception: both Queen rank and ability-discarded card rank stay valid for the entire window, and the Queen-discarded card becomes the final pile top.
- Incorrect throw returns the card and reveals it to the thrower, then requires an immediate unknown penalty card; if draw pile empty, add +10 score points. Window continues if depleted by penalty.
- Zero-card hand auto-calls; suppress reaction throwing immediately; when triggered outside that player's turn, each other player must get a subsequent turn. The caller takes no further turns.
- Drawing the last card: resolve it; offer voluntary call if eligible; if no call, reaction window still occurs before depletion ends round. When no caller and draw pile exhausted, double **everyone's** base round score.
- Caller uniquely lowest => double all other players; otherwise (including tie) double caller. Penalties count before doubling. Accumulate scores until anyone reaches >=100; lowest cumulative score wins; tied lowest players share the win.
- Final turns use the ordinary mandatory-draw/resolution/ability flow, skip the caller, suppress calls/reactions, and proceed clockwise once per eligible player. Round completion reveals hands and scores once; a continuing match resets cards/knowledge and starts the next round with the same host.
- Full edge cases and exact timing: read the canonical rulebook.

## Server and privacy constraints

- The **server** owns the deck, actual card identities, authority for timers/actions, turn order, caller identity, scoring and round lifecycle.
- Do not send hidden identities to a client who is not entitled to know them. Prefer per-recipient state projections and explicit, temporary reveal messages.
- Assign unique physical card IDs across multiple decks; store hand positions and each player's knowledge explicitly. King swaps invalidate received-card knowledge.
- Use serialized per-room action processing / locking; define server-authoritative UTC deadlines and atomic invalid-throw penalties. Never trust client-supplied card values, scores or clocks.
- Treat room passwords, player names, reconnect tokens and eventual authentication as untrusted inputs. Keep guest lobby features clearly distinguished from production security.
- Gameplay connections map to stable room player IDs; never trust a client-supplied acting-player ID. Public and per-player projections must stay separate. Unexpected disconnects pause active matches during the server's 90-second recovery window. Expiry or an explicit departure ends the match.

## Unity P0 verification status

The owner reports that an Android build was successfully installed and launched on a physical phone. This confirmation is distinct from Unity automated test results, which remain unverified; do not claim automated scene-navigation, touch-input, or Unity test validation passed unless it is run. See `docs/DEVELOPMENT_ROADMAP.md` for the remaining P0 checks and evidence.
