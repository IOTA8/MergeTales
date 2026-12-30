# Contributing to MergeTales

Thanks for helping build a free merge-2 framework for Unity 6.

## Ground rules

- One reviewed pull request at a time against `main`. Prefer squash merges.
- PR titles use [Conventional Commits](https://www.conventionalcommits.org/): `feat:`, `fix:`, `docs:`, `test:`, `perf:`, `chore:`.
- Prefer PRs under ~400 changed lines.
- A person reviews every AI-written change, including tests and licenses.
- Do not copy code from paid kits or packages with incompatible licenses.
- Never commit private-game content (commercial art, story, economy tuning, keys). See [docs/upstream-policy.md](docs/upstream-policy.md).

## Setup

Step-by-step for macOS (Apple silicon) and Windows: **[docs/dev-setup.md](docs/dev-setup.md)**.

1. Install **Unity 6.6 `6000.6.10f1`** (Apple silicon is the team’s development editor).
2. Clone this repository and open the project at the repo root.
3. Confirm Package Manager shows **MergeTales** (`com.iota8.mergetales`) as an embedded package.

Architecture (assemblies, layers, command/event flow, determinism): **[docs/architecture.md](docs/architecture.md)** (pre-release; subject to change).

## Tests

- EditMode and PlayMode tests live under `Packages/com.iota8.mergetales/Tests/`.
- Run them from the Unity Test Runner or the command line — see [docs/dev-setup.md](docs/dev-setup.md).
- New Core logic needs EditMode coverage. Public API changes need XML docs and a changelog line under `[Unreleased]`.
- Fast headless Core tests (no Unity license) live in `Tools/HeadlessTests/`. Run with `dotnet test Tools/HeadlessTests/MergeTales.HeadlessTests.sln`. CI job name: `headless core tests`.
- Shared Core fixtures live in `Packages/com.iota8.mergetales/Tests/EditMode/TestSupport/` and are linked into the headless test project.
- Core purity / determinism guards: `python3 Tools/check-core-purity.py` (add `--self-test` to verify the guards).

### CI Unity license (maintainers)

CI uses Unity Personal via `UNITY_EMAIL` + `UNITY_PASSWORD` only. Do **not** pass a Hub `.ulf` as `UNITY_LICENSE` into the workflow on Unity 6 — that selects game-ci’s file activation path and fails with `TimeStamp validation failed` ([details and renewal steps](docs/ci-unity-license.md)). Renew the Personal seat before it expires (~monthly) and keep the password secret up to date.

## Coding standards (summary)

- C# 9 / .NET Standard 2.1; Allman braces; 4 spaces; UTF-8; LF.
- `MergeTales.Core` must stay pure C# (`noEngineReferences: true`, no `UnityEngine` usings).
- Prefer `sealed` classes; `readonly struct` for commands, events, and coordinates.
- No singletons or static mutable state in runtime assemblies.
- Full contributor rules: [docs/architecture.md](docs/architecture.md) and [`.editorconfig`](.editorconfig).

## Pull request checklist

Use the repository PR template. In short: tests, docs/changelog, API notes, performance awareness, asset licenses, and the private-content check.

## Code of conduct

Participation is governed by [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).
