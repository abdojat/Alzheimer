# Alzheimer — mandatory coding agent guide

Applies to Codex and every other coding agent working on this repository.
Read the root [AGENTS.md](../AGENTS.md) and applicable directory-specific
instructions before making changes.

## 1. Always begin with development

The only starting point for a new implementation task is the latest
`origin/development` commit. Do not use the GitHub default branch (`main`),
`release`, a previous feature branch, or a stale local `development` branch.
This rule applies to **all** code, feature, fix, testing, documentation,
build, CI and refactoring tasks.

Before editing files:

```bash
git status --short --branch
git fetch origin --prune
git switch -c feature/example-task origin/development
git rev-parse HEAD
git rev-parse origin/development
```

Replace `feature/example-task` with a descriptive, unique task name.
The two commit hashes must match at creation. Use `fix/`, `docs/`,
`chore/`, `test/` or `refactor/` for the appropriate task type. If
the checkout contains changes belonging to the owner or another task,
preserve them: use a clean worktree or separate checkout instead of
resetting, stashing or discarding them without permission.

When using GitHub tools rather than a local Git checkout, explicitly
resolve the current remote `development` SHA, create the task branch
at that SHA, and scope every write to that task branch. Do not rely on
the default branch implicit in a tool call. For a resumed existing task,
verify its identity and PR target; do not overwrite unrelated changes.

## 2. Implement and integrate

1. Read the relevant source, gameplay rules and test instructions.
2. Implement the smallest coherent change and update applicable tests and docs.
3. Run relevant validation; distinguish executed checks from pending tests.
4. Commit to the task branch and open a PR **targeting development**.
5. Merge the reviewed, validated task into `development` when the task
   is complete and the owner's instructions authorize integration.
6. Delete the completed short-lived branch when safe and possible. If the
   available GitHub connection cannot delete branches, report that limitation
   and provide the exact cleanup command. Never delete unmerged work.

Do not commit directly to `development`, `release` or `main`.
Do not automatically promote completed tasks to a release or production.

## 3. Long-lived branches and release authorization

| Branch | Role | Incoming PR source |
| --- | --- | --- |
| `development` | Integration of completed tasks | Short-lived task branches |
| `release` | Validated release candidate / staging | `development` |
| `main` | Production / Play Store-ready source | `release` |

Promote `development` to `release` only when explicitly requested by
the owner. Promote `release` to `main` only when the owner authorizes
production promotion and the required release checks have passed.
Use merge commits for long-lived promotions to preserve ancestry.
Never delete or force-push any of the three permanent branches.
A merge is not a Play Store upload, release, or server deployment.

## 4. Final task report

Report the task branch and PR, commits made, the tests actually executed,
any remaining limitations, and whether the task was merged into development.
Do not claim Unity, native Android or physical-device validation solely
from hosted .NET or browser CI results.

See the [branching workflow](BRANCHING_WORKFLOW.md), [roadmap](DEVELOPMENT_ROADMAP.md)
and [Google Play release guide](GOOGLE_PLAY_RELEASE.md) for staging and
production requirements.
