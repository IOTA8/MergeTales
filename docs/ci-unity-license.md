# Unity CI licensing (Personal)

MergeTales CI uses [game-ci/unity-test-runner](https://game.ci/docs/github/test-runner/) on GitHub Actions with a **Unity Personal** account.

## Required secrets

| Secret | Required | Purpose |
|---|---|---|
| `UNITY_EMAIL` | Yes | Unity ID email |
| `UNITY_PASSWORD` | Yes | Unity ID password |
| `UNITY_LICENSE` | No (do not pass into the workflow) | Hub-exported `.ulf` — **not used** by this workflow on Unity 6 |

Configure secrets under **Settings → Secrets and variables → Actions**.

## Why we do not pass `UNITY_LICENSE`

On Unity 6, game-ci CLI (observed with `v0.1.86`) auto-selects **Licensing method: file** whenever `UNITY_LICENSE` is set. That path runs:

```text
unity-editor -manualLicenseFile UnityLicenseFile.ulf
```

For a Personal `.ulf` created by Unity Hub on another machine, Unity’s licensing client then fails before tests start:

```text
[Licensing::Module] Loading manual activation license file UnityLicenseFile.ulf.
[Licensing::Client] Error: Code 400 while processing request (status: TimeStamp validation failed)
```

This is a known Personal / Unity 6 issue ([game-ci/unity-test-runner#336](https://github.com/game-ci/unity-test-runner/issues/336)). game-ci’s file→personal fallback only runs when the log contains `Machine bindings don't match`, so a TimeStamp failure never falls through.

This is **not** fixed by regenerating a fresh `.ulf` alone, and it is **not** explained by the `.ulf` `UpdateDate` being one day ahead of activation (that field is normally the next refresh check). The failure is the file/manual activation path rejecting a Hub Personal seat on an ephemeral CI machine.

### What works instead

Pass only `UNITY_EMAIL` and `UNITY_PASSWORD`. game-ci then selects **Licensing method: personal**, which activates via:

```text
Unity.Licensing.Client --activate-all --include-personal --username … --password …
```

and returns the seat when the job finishes.

You may keep a `UNITY_LICENSE` repository secret for other tools or as a backup serial source; this workflow intentionally does not inject it.

## Seat / Hub hygiene

1. Prefer a dedicated Unity ID for CI so local Hub use does not fight CI for seats.
2. After copying anything from Hub for debugging, **sign out of Unity Hub** on the Mac so the Personal seat is released (Hub 3.7+ has no Return action for Personal).
3. The matrix uses `max-parallel: 2` because Unity accepts roughly **10 licensing logins per minute** per account; every activate and every return counts as one.

## Personal license expiry and renewal

Unity Personal seats expire and must be renewed (the seat used for MergeTales CI was issued around **29 Dec 2026** and expires around **28 Jan 2027** — check your own `.ulf` `StopDate` or Hub UI for the exact date).

### Renewal checklist (Harnish)

1. Open **Unity Hub** on the Mac → Preferences / Manage licenses → ensure you are signed in with the **same** Unity ID stored in `UNITY_EMAIL`.
2. If Hub shows the license as expired or missing, choose **Add** → **Get a free personal license** and complete activation so Hub writes a new seat.
3. Confirm the editor (`6000.6.10f1`) opens a project under that account.
4. Update GitHub secrets if anything changed:
   - Password change → update `UNITY_PASSWORD`.
   - New Unity ID → update `UNITY_EMAIL` and `UNITY_PASSWORD`.
   - Do **not** need to refresh `UNITY_LICENSE` for this workflow (it is unused).
5. Sign out of Hub (or leave Hub signed out) if CI will run soon, so the seat is free.
6. Re-run the **CI** workflow on `main` (or open a PR) and confirm EditMode/PlayMode jobs on both `6000.0.40f1` and `6000.6.10f1` activate with `Licensing method: personal` and finish green.
7. Calendar reminder ~1 week before `StopDate` to renew again.

If activation fails with HTTP 401 while several jobs run, lower concurrency or wait a minute and re-run; that is usually the login rate limit, not a bad password.
