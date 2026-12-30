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

Shared EditMode fixtures under `Packages/.../Tests/EditMode/TestSupport/` (and
selected pure-C# Core tests) are **linked** into the headless test project so
both runners share one source. New Core production files still compile via the
library glob; new shared tests need a `Compile Include` link (or live under
`TestSupport/`, which is already globbed).

## Run locally

Requires a .NET 8 SDK (or newer) on `PATH`.

```bash
dotnet test Tools/HeadlessTests/MergeTales.HeadlessTests.sln
```

## CI

The `headless core tests` job in `.github/workflows/ci.yml` restores, builds,
and runs this solution on every PR and push to `main`. It needs no Unity
license and runs on fork PRs.
