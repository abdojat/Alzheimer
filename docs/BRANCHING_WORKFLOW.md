# Alzheimer — branching and release workflow

Owner decision: 2026-12-19. The three permanent branches start at the same
source baseline after the Google Play preparation merge. This is a workflow
designation, not a claim that the initial baseline is already Play-validated.

| Branch | Purpose | Allowed incoming PR |
| --- | --- | --- |
| `development` | Active integration of completed tasks | Short-lived task branch from development |
| `release` | Staging / release candidate | `development` |
| `main` | Production / Play Store-ready source | `release` |

```text
feature/... ──┐
fix/... ──────┼──> development ──> release ──> main
docs/... ─────┘        integration    staging    production
```

## Day-to-day tasks

1. Update remote references and start a task from current `development`.
   Examples: `feature/new-game-mode`, `fix/reconnect-timeout`,
   `docs/setup-guide`. Allowed task prefixes: feature, feat, fix, bugfix,
   chore, docs, test, refactor.
2. Keep the task branch focused; commit changes and tests.
3. Open a PR with base `development`. Verify relevant automated tests and
   actual Unity or device behavior when required. Merge completed, validated
   tasks into development; delete the short-lived branch when no longer
   needed. Never delete the three permanent branches.

```bash
git fetch origin
git switch -c feature/example origin/development
# Implement and test, then commit changes.
git push -u origin feature/example
# Open a pull request targeting development (not main).
```

## Release staging

When the owner requests a release, open a PR from `development` to
`release`. Keep release stable while the candidate is tested; development
may continue independently. Validate .NET, browser, Unity, Android packaging,
device multiplayer, reconnect behavior, versioning and any changed features.
For Play staging use the [Google Play release guide](GOOGLE_PLAY_RELEASE.md)
on the trusted local signing workstation. Do not store signing secrets in
Git or on hosted/shared runners.

If a staging bug is found, make a fix branch from development, merge the
verified fix into development, then explicitly promote a new release candidate.
Review the complete candidate diff before promotion; avoid unintentionally
including unfinished work. Exceptional isolated hotfix or rollback routes
require an explicit owner decision and reconciliation back into development.

## Production promotion

When the candidate is approved by the owner and ready to publish, open a PR
from `release` to `main`. Check the tested candidate and relevant release
gates (actual signed AAB, manifest, native 16 KB/device compatibility, Play
policy, testing and store setup). Only merge after these gates pass. Use the
already tested AAB when promoting the same artifact in Play Console. The
git merge does not publish anything to Google Play.

Use normal merge commits for both long-lived branch promotions, preserving
ancestry; do not squash/rebase/force-push a permanent branch. Direct commits
to these branches are not part of the normal workflow. The owner controls
release and production promotion, publishing, tagging and deployment. Existing
external services configured to auto-deploy a tracked branch are separate;
check their settings before promoting if a deployment would be undesirable.

## Validation and guardrails

- .NET and Play no-secret preflight run on pushes to and PRs targeting all
  three permanent branches. Browser CI runs for relevant changes on the same
  branches.
- The Branch promotion policy check flags PRs with the wrong source or target.
  It is an advisory CI check unless required by repository branch rules.
- The licensed self-hosted Unity workflow remains manually dispatched only on
  trusted, reviewed code. No production signing secrets belong on that runner.
- Recommended GitHub rules: require PRs and relevant CI checks, disallow
  force-pushes/deletion on the three permanent branches, require a merge commit
  for long-lived promotions, and enforce the Branch promotion policy check.
  Do not assume rules exist until verified in GitHub settings.
- Prior tags and published APK releases are not changed by branch promotions.

Coding agents must follow [AGENTS.md](../AGENTS.md) and the [mandatory coding agent guide](CODING_AGENT_GUIDE.md).
