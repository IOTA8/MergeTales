# Headless Core tests

Plain .NET (no Unity) smoke and unit tests for `MergeTales.Core`.

## Why `Tools/HeadlessTests/` (not `Tests~/`)

Unity only imports under `Assets/` and embedded packages under `Packages/`.
Repo-root `Tools/` is already outside that import graph, so the SDK projects
never get `.meta` files or asmdefs. A `Tests~` folder under the package would
also work (UPM ignores `~` suffixes), but keeping headless tooling next to the
other CI scripts in `Tools/` makes the non-Unity path obvious for contributors
and fork CI.

## Layout

| Project | Role |
|---|---|
| `MergeTales.Core.Headless` | `netstandard2.1` library that **globs** every `*.cs` under `Packages/com.iota8.mergetales/Runtime/Core/**` |
| `MergeTales.Core.Headless.Tests` | NUnit tests on a current .NET SDK (`net8.0`) |

New Core source files are compiled automatically; Core PRs do not need to touch
these projects.

## Run locally

Requires a .NET 8 SDK (or newer) on `PATH`.

```bash
dotnet test Tools/HeadlessTests/MergeTales.HeadlessTests.sln
```

## CI

The `headless core tests` job in `.github/workflows/ci.yml` restores, builds,
and runs this solution on every PR and push to `main`. It needs no Unity
license and runs on fork PRs.
