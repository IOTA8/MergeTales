# Local development setup

This guide covers contributing to MergeTales on **macOS (Apple silicon)** and **Windows**. For architecture and assembly layout, see [architecture.md](architecture.md). For PR rules, see [CONTRIBUTING.md](../CONTRIBUTING.md).

> **Pre-release.** The package on `main` is pre-alpha. Asmdefs and placeholder types exist; most gameplay APIs are still planned.

## Requirements

| Item | Version / notes |
|---|---|
| Unity Hub | Latest stable |
| Unity Editor | **6000.6.10f1** for day-to-day work (matches [`ProjectSettings/ProjectVersion.txt`](../ProjectSettings/ProjectVersion.txt)) |
| Package minimum | **6000.0** (`Packages/com.iota8.mergetales/package.json`) |
| Git | No Git LFS required for the current tree (D13) |
| OS | macOS Apple silicon or Windows 10/11 x64 |

CI also runs tests on **6000.0.40f1**. You do not need that editor installed locally unless you are debugging a version-specific failure.

## 1. Install Unity 6000.6.10f1 via Hub

### macOS (Apple silicon)

1. Install [Unity Hub](https://unity.com/download).
2. Sign in with your Unity ID (Personal is enough for local work).
3. **Installs → Install Editor → Archive** (or “preferred releases”) and choose **6000.6.10f1**.
4. Select the **Apple silicon** editor build (not Intel).
5. Add modules you need for device builds later (Android / iOS). For EditMode/PlayMode in the editor, the default modules are enough.
6. Confirm Hub lists `6000.6.10f1` before opening the project.

### Windows

1. Install [Unity Hub](https://unity.com/download).
2. Sign in with your Unity ID.
3. Install editor **6000.6.10f1** (Windows x64).
4. Add Android / iOS (via Mac build host) modules only if you will make player builds.
5. Prefer installing under a short path without spaces if you run batch-mode tests from scripts.

If Hub does not show `6000.6.10f1`, use Unity’s download archive and “Open in Hub”, or match the exact changeset once the team publishes it in release notes.

## 2. Clone and open the project

```bash
git clone https://github.com/IOTA8/MergeTales.git
cd MergeTales
```

Open the **repository root** in Unity Hub → **Open** → select the folder that contains `Assets/`, `Packages/`, and `ProjectSettings/` (not the nested `Packages/com.iota8.mergetales/` folder alone).

On first open Unity will regenerate `Library/`. In **Window → Package Manager**, confirm **MergeTales** (`com.iota8.mergetales`) appears as an **embedded / local** package from `Packages/com.iota8.mergetales/`.

Active Input Handling must stay on the **Input System** package path (the project already pins this; CI checks `activeInputHandler: 1` in `ProjectSettings/ProjectSettings.asset`).

## 3. Run tests in the Test Runner

Tests ship inside the package:

- EditMode: `Packages/com.iota8.mergetales/Tests/EditMode/`
- PlayMode: `Packages/com.iota8.mergetales/Tests/PlayMode/`

In the Editor:

1. **Window → General → Test Runner**.
2. Open the **EditMode** tab → **Run All** (or run a single fixture).
3. Open the **PlayMode** tab → **Run All**.

EditMode covers pure rules and (later) save/migration tests. PlayMode covers scenes, input, and view binding. Prefer EditMode for Core logic; add PlayMode when you touch view, input, or scenes ([CONTRIBUTING.md](../CONTRIBUTING.md)).

## 4. Run tests from the command line

Use the same editor version as the project. Paths below assume a default Hub install; adjust if your Hub install location differs.

### macOS

```bash
UNITY="/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity"
PROJECT="$(pwd)"   # repo root

"$UNITY" -batchmode -nographics -projectPath "$PROJECT" \
  -runTests -testPlatform EditMode \
  -testResults "$PROJECT/TestResults-EditMode.xml" \
  -logFile "$PROJECT/unity-editmode.log" \
  -quit

"$UNITY" -batchmode -nographics -projectPath "$PROJECT" \
  -runTests -testPlatform PlayMode \
  -testResults "$PROJECT/TestResults-PlayMode.xml" \
  -logFile "$PROJECT/unity-playmode.log" \
  -quit
```

### Windows (PowerShell)

```powershell
$Unity = "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe"
$Project = (Get-Location).Path

& $Unity -batchmode -nographics -projectPath $Project `
  -runTests -testPlatform EditMode `
  -testResults "$Project\TestResults-EditMode.xml" `
  -logFile "$Project\unity-editmode.log" `
  -quit

& $Unity -batchmode -nographics -projectPath $Project `
  -runTests -testPlatform PlayMode `
  -testResults "$Project\TestResults-PlayMode.xml" `
  -logFile "$Project\unity-playmode.log" `
  -quit
```

Check the XML results and the log if the process exits non-zero. You need a valid local Unity license activated through Hub for batch mode.

## 5. What CI runs

Workflow: [`.github/workflows/ci.yml`](../.github/workflows/ci.yml).

| Check | What it does |
|---|---|
| **Validate sample content and repo hygiene** | `Tools/check-private-content.sh`, `Tools/check-licenses.py`, Core `noEngineReferences` / no wall-clock or `UnityEngine.Random` in Core, asmdef JSON via `Tools/check-asmdefs.py`, Input System project setting |
| **Check Unity license secrets** | Ensures `UNITY_EMAIL` + `UNITY_PASSWORD` are present for game-ci Personal activation ([ci-unity-license.md](ci-unity-license.md)) |
| **editmode tests (Unity 6000.0.40f1)** | game-ci EditMode |
| **playmode tests (Unity 6000.0.40f1)** | game-ci PlayMode |
| **editmode tests (Unity 6000.6.10f1)** | game-ci EditMode |
| **playmode tests (Unity 6000.6.10f1)** | game-ci PlayMode |

Unity test jobs run only when the license secrets are configured. Maintainers: do **not** pass a Hub `.ulf` as `UNITY_LICENSE` into this workflow on Unity 6 — see [ci-unity-license.md](ci-unity-license.md).

Run the hygiene scripts locally before pushing:

```bash
bash Tools/check-private-content.sh
python3 Tools/check-licenses.py
python3 Tools/check-asmdefs.py
```

## 6. Propose changes

1. Branch from up-to-date `main`.
2. Keep PRs focused (aim under ~400 changed lines).
3. Use [Conventional Commits](https://www.conventionalcommits.org/) in the PR title (`feat:`, `fix:`, `docs:`, `test:`, …).
4. Follow the checklist in [`.github/PULL_REQUEST_TEMPLATE.md`](../.github/PULL_REQUEST_TEMPLATE.md).
5. Never commit private-game content; see [upstream-policy.md](upstream-policy.md).

Full contribution rules: **[CONTRIBUTING.md](../CONTRIBUTING.md)**.
