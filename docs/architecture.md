# Architecture overview

> **Pre-release.** MergeTales is pre-alpha. This overview describes the **planned** architecture for the public framework. Names, assemblies, and flows may change before a tagged release. Prefer linking to code under `Packages/com.iota8.mergetales/` over treating this page as an API contract.

MergeTales is a free, MIT-licensed Unity 6 framework for **merge-2** games: a persistent board where the player merges two identical items into the next tier, taps generators that spend energy to spawn items, and completes orders for currencies. It also plans a **story and decoration** meta layer so games built on MergeTales can ship renovation-style progression alongside the board loop.

This document is for contributors. For local setup and tests, see [dev-setup.md](dev-setup.md). For public vs private content rules, see [upstream-policy.md](upstream-policy.md).

## Goals (summary)

1. Complete merge-2 loop: board, chains, drag-merge, generators, energy, orders, currencies, inventory, sell, undo.
2. Story and decoration as first-class, data-driven layers (phased; see Decisions).
3. Deterministic, engine-free core so EditMode tests, replays, and a balancing simulator stay reliable.
4. Designer workflow without code: ScriptableObjects, CSV/JSON import, visual editors, content validator.
5. Versioned saves with migrations and pluggable storage.
6. Mobile-friendly presentation (steady frame rate, zero managed allocations per frame during play as a target).
7. Extensibility via interfaces (storage, content, analytics, ads, purchases, time) without forced SDKs.
8. Contributor-friendly layout, CI tests, docs, and samples.

### Non-goals

- No bundled backend, accounts, LiveOps dashboard, ads, IAP, or analytics SDK. Hooks and optional adapters only.
- No merge-3 / merge-5 rules in the first major line (the merge-rule interface leaves room later).
- No 3D board, networking, multiplayer, or anti-cheat.

## Design principles

| # | Principle | Consequence |
|---|---|---|
| P1 | **Core is pure C#** | `MergeTales.Core` sets `noEngineReferences: true`. No `UnityEngine` types, `MonoBehaviour`, or `ScriptableObject`. |
| P2 | **Commands in, events out** | State changes go through commands executed by a session facade (`GameSession`, planned). Views never mutate domain state directly. |
| P3 | **Determinism** | Seeded PRNG (PCG32) stored in state; `IClock` injected; no `DateTime.Now`, no `UnityEngine.Random`, no unordered iteration where order affects results. |
| P4 | **Definitions vs state** | Immutable content definitions stay separate from mutable runtime state that is saved. |
| P5 | **Stable string ids** | Content is referenced by ids such as `coffee_03`, never by list index or asset GUID. |
| P6 | **Optional means optional** | Addressables, Localization, VContainer, cloud and analytics integrations are separate assemblies gated by `versionDefines` when they ship. |
| P7 | **No singletons, no hidden globals** | The session owns services. Allowed process-wide static mutable state is limited to diagnostics logging and an optional bootstrap override hook, both set once at startup. |
| P8 | **Editor never leaks into runtime** | Runtime assemblies never reference editor assemblies. |
| P9 | **Fail loudly in development, safely in production** | Invalid commands return typed failures; invalid content fails validation in the editor and is reported, not crashed on, at runtime. |
| P10 | **Zero allocation in hot paths** | Struct events, pooled views, cached lists; no LINQ in per-frame code. |
| P11 | **Generic public content** | Public samples use neutral placeholder themes and economy numbers. |

## Package layout

The UPM package lives at [`Packages/com.iota8.mergetales/`](../Packages/com.iota8.mergetales/). The repository root is the Unity development project (pinned editor version in [`ProjectSettings/ProjectVersion.txt`](../ProjectSettings/ProjectVersion.txt)).

| Area | Path | Role |
|---|---|---|
| Core | [`Runtime/Core/`](../Packages/com.iota8.mergetales/Runtime/Core/) | Pure C# rules and state |
| Data | [`Runtime/Data/`](../Packages/com.iota8.mergetales/Runtime/Data/) | Authoring assets → core definitions |
| Save | [`Runtime/Save/`](../Packages/com.iota8.mergetales/Runtime/Save/) | Persistence, migrations, storage |
| View | [`Runtime/View/`](../Packages/com.iota8.mergetales/Runtime/View/) | Board/UI/input/bootstrap |
| Editor | [`Editor/`](../Packages/com.iota8.mergetales/Editor/) | Tools, validator, later editors/simulator |
| Tests | [`Tests/`](../Packages/com.iota8.mergetales/Tests/) | EditMode and PlayMode |
| Samples | [`Samples~/`](../Packages/com.iota8.mergetales/Samples~/) | Optional sample content (not imported by default) |
| Package docs | [`Documentation~/`](../Packages/com.iota8.mergetales/Documentation~/) | MkDocs skeleton |

Week 0 on `main` has assembly definitions and placeholders only. Feature types below are **planned** unless you can see them in those folders on `main`.

## Assemblies and dependencies

### Assembly list (planned)

| Assembly | Folder | Engine refs | Depends on | First release (planned) |
|---|---|---|---|---|
| `MergeTales.Core` | `Runtime/Core` | none (`noEngineReferences`) | — | v0.1 |
| `MergeTales.Data` | `Runtime/Data` | yes | Core | v0.1 |
| `MergeTales.Save` | `Runtime/Save` | yes | Core, Newtonsoft.Json | v0.1 |
| `MergeTales.View` | `Runtime/View` | yes | Core, Data, Save, Input System, uGUI | v0.1 |
| `MergeTales.Inventory` | `Runtime/Inventory` | yes | Core, View | v0.2 (views only; rules in Core) |
| `MergeTales.Story` | `Runtime/Story` | yes | Core, Data, View | v0.2 |
| `MergeTales.Decoration` | `Runtime/Decoration` | yes | Core, Data, View | v0.2 |
| `MergeTales.Tutorial` | `Runtime/Tutorial` | yes | Core, View | v0.2 |
| `MergeTales.LiveOps` / `Analytics` / `Monetization` | under `Runtime/` | yes | Core (± View) | v0.5 |
| `MergeTales.Addressables` / `Localization` / `VContainer` | under `Runtime/` | yes | Core, View + optional package | v0.5 / on request |
| `MergeTales.Editor` | `Editor` | editor only | Core, Data, Save, View | v0.1+ |
| `MergeTales.Tests.*` | `Tests/` | editor / play | matching production assemblies | v0.1 |

Inventory, story, and decoration **rules** are planned to live in Core (`MergeTales.Core.Inventory`, `.Story`, `.Decoration`) so the simulator and EditMode tests can run without Unity. Optional feature assemblies hold **views and presenters** only. Core, Data, Save, View, and Editor must not depend on those optional view modules.

Newtonsoft JSON is a **declared package dependency** used by Save (and EditMode migration tests). Core must never reference it (D4).

### Dependency graph

Arrows point from a dependent assembly to the assembly it depends on. There are no cycles. No runtime assembly depends on `MergeTales.Editor`.

```mermaid
flowchart BT
    Core["MergeTales.Core<br/>(pure C#)"]
    Data["MergeTales.Data"]
    Save["MergeTales.Save"]
    View["MergeTales.View"]
    Inv["MergeTales.Inventory"]
    Story["MergeTales.Story"]
    Deco["MergeTales.Decoration"]
    Tut["MergeTales.Tutorial"]
    Live["MergeTales.LiveOps"]
    Ana["MergeTales.Analytics"]
    Mon["MergeTales.Monetization"]
    Addr["MergeTales.Addressables<br/>(optional)"]
    Loc["MergeTales.Localization<br/>(optional)"]
    VC["MergeTales.VContainer<br/>(optional)"]
    Editor["MergeTales.Editor"]
    EditTests["MergeTales.Tests.EditMode"]
    PlayTests["MergeTales.Tests.PlayMode"]
    PerfTests["MergeTales.Tests.Performance"]

    Data --> Core
    Save --> Core
    View --> Core
    View --> Data
    View --> Save
    Inv --> View
    Story --> Core
    Story --> Data
    Story --> View
    Deco --> Core
    Deco --> Data
    Deco --> View
    Tut --> Core
    Tut --> View
    Live --> Core
    Ana --> Core
    Mon --> Core
    Addr --> View
    Loc --> View
    VC --> View
    Editor --> Core
    Editor --> Data
    Editor --> Save
    Editor --> View
    EditTests --> Editor
    PlayTests --> Core
    PlayTests --> View
    PlayTests --> Story
    PlayTests --> Deco
    PlayTests --> Inv
    PlayTests --> Tut
    PerfTests --> Core
    PerfTests --> Save
    PerfTests --> View
```

Asmdefs already on `main` for Core, Data, Save, View, Editor, and the two test assemblies: see [`MergeTales.Core.asmdef`](../Packages/com.iota8.mergetales/Runtime/Core/MergeTales.Core.asmdef) and siblings. CI enforces Core’s `noEngineReferences` and bans `UnityEngine` / wall-clock / `UnityEngine.Random` under `Runtime/Core` (see [`.github/workflows/ci.yml`](../.github/workflows/ci.yml)).

Unity assembly references are **not transitive**: every asmdef must list each MergeTales assembly whose types it uses directly.

## Layers

| Layer | Assemblies | Responsibility | May depend on |
|---|---|---|---|
| **Core (domain)** | `MergeTales.Core` | Rules and state; commands mutate state and produce events | .NET Standard 2.1 only |
| **Data** | `MergeTales.Data` | ScriptableObjects, CSV/JSON import, validation → immutable definitions | Core, UnityEngine |
| **Persistence** | `MergeTales.Save` | Serialize state, migrate, store through adapters | Core, Newtonsoft.Json, UnityEngine (paths/logging) |
| **Presentation** | `MergeTales.View` + optional feature views | Render state, turn input into commands, animate events | Core, Data, Save; feature views also depend on View |
| **Integration** | LiveOps, Analytics, Monetization, Addressables, Localization, VContainer | Optional adapters | Core and/or View |
| **Editor** | `MergeTales.Editor` | Authoring tools, validation UI, later simulator | Core, Data, Save, View |
| **Samples / games** | `Samples~`, games built on MergeTales | Composition root: build session, bind views, supply content and adapters | Whatever they use |

```mermaid
flowchart TB
    subgraph GameLayer["Samples and games built on MergeTales"]
        Boot["Bootstrap / MergeTalesRunner"]
        GameAdapters["Game adapters"]
    end

    subgraph Presentation["Presentation"]
        Input["Input System"]
        BoardView["BoardView, HUD, pools"]
        FeatureViews["Story / Decoration / Inventory / Tutorial views"]
    end

    subgraph App["Application facade"]
        Session["GameSession"]
        Bus["EventBus"]
    end

    subgraph Domain["Core domain"]
        Board["Board + merge rules"]
        Services["Generators, energy, orders, wallet, inventory, story, decoration"]
        Rng["Pcg32Random"]
        Clock["IClock"]
    end

    subgraph DataLayer["Data"]
        SO["ScriptableObjects / CSV / JSON"]
        DB["ContentDatabase"]
    end

    subgraph Persist["Persistence"]
        SaveSvc["SaveService"]
        Storage["ISaveStorage"]
    end

    Boot --> Session
    Boot --> BoardView
    Input --> Session
    Session --> Bus
    Bus --> BoardView
    Bus --> FeatureViews
    Session --> Board
    Session --> Services
    Services --> Rng
    Services --> Clock
    SO --> DB
    DB --> Session
    Session --> SaveSvc
    SaveSvc --> Storage
    GameAdapters -.-> Bus
```

### Threading and update model (planned)

- All core logic runs on the **main thread**. Commands are synchronous.
- The bootstrap runner calls `session.Tick()` on a fixed cadence (default ~1 s unscaled) for energy regen, generator cooldowns, and timed effects. `Tick` reads `IClock`, so results do not depend on frame rate.
- Autosave debounce and pause/quit saves live in the composition root, not in Core.
- Save snapshot/serialize on the main thread; storage may write bytes on a background task where the platform allows (WebGL stays synchronous).

## Command → event flow

Every player or system action is planned as an `ICommand` (readonly struct). A session facade validates, applies, records undo information when enabled, publishes events, and marks the session dirty for autosave.

**Pipeline inside `Execute` (planned):**

1. **Guard** — reject re-entrant calls (handlers must not execute commands).
2. **Tick first** — apply time-based updates so energy and timers are current.
3. **Validate** — check preconditions without mutating; on failure return a typed reject and publish a rejection event.
4. **Snapshot for undo** — when the command is undoable (see D2).
5. **Apply** — mutate state through internal service APIs only.
6. **Cascade** — unlock adjacent locked cells, order readiness, story/tutorial/decoration side effects.
7. **Publish** — emit queued struct events in a deterministic order.
8. **Record** — replay entry (when enabled); mark dirty.

Views subscribe to the per-session event bus and enqueue UI work. Handlers must not call `Execute`. Invalid player actions never throw; they return `CommandResult` failures.

```mermaid
sequenceDiagram
    actor Player
    participant Input as Board input (View)
    participant Session as GameSession
    participant Board as BoardState
    participant Bus as EventBus
    participant View as BoardView

    Player->>Input: drag and release
    Input->>Session: Execute(DropCommand)
    Session->>Session: Tick()
    Session->>Board: validate and apply
    Session->>Bus: Publish(ItemMergedEvent / ItemMovedEvent / ...)
    Bus-->>View: animate pooled views
    Session-->>Input: CommandResult
```

Drop resolution (planned defaults): empty open cell → move; same mergeable non-max-tier items → merge; identical **max-tier** items → **swap** (D3); different movable items → swap; locked/blocked → reject. After a merge, adjacent locked cells can unlock (and related box-layer rules apply when boxed items ship — D8).

## Determinism

Same seed + same commands + same clock values must produce the same state. That underpins EditMode tests, replay verification, and the balancing simulator.

| Concern | Rule |
|---|---|
| Time | Core uses injected `IClock` only (`UtcNowUnixSeconds`). No `DateTime.Now` / `DateTime.UtcNow` / `UnityEngine.Time` in Core. |
| Random | Session PRNG via `IRandom` / PCG32; state is part of saved game state so reloads do not reroll. |
| Engine | `MergeTales.Core` has `noEngineReferences: true` and must never import `UnityEngine`. |
| Collections | Do not iterate unordered sets/dictionaries where order affects results unless you sort first. |
| Tick | `Tick` is a pure function of state and clock time (including auto generators driven by elapsed time, not “once per tick call”). |

Planned namespaces: `MergeTales.Core.Time` (`IClock`, `ManualClock`, `SystemClock`) and `MergeTales.Core.Random` (`IRandom`, `Pcg32Random`). Tests pin known PCG32 vectors and replay final-state hashes.

## Definitions vs runtime state

| | Definitions (content) | Runtime state (save) |
|---|---|---|
| Mutability | Immutable after load | Changes during play |
| Source | ScriptableObjects, CSV, JSON | Created by play; persisted by Save |
| Identity | Stable string content ids | Instance ids for items; string ids for content refs |
| Versioning | Content version for diagnostics | Integer schema version for migrations |
| In save? | No (referenced by id) | Yes |

If a save references a removed content id, loading runs **content reconciliation** (fallback or remove + log), separate from schema migration.

## Where code goes

| You are changing… | Put it in… |
|---|---|
| Merge rules, board/energy/orders/wallet, inventory/story/decoration **rules**, PRNG, clock, commands, events, session | `Runtime/Core/` |
| ScriptableObjects, CSV/JSON importers, content validation | `Runtime/Data/` |
| Save DTOs, migrations, `ISaveStorage` implementations | `Runtime/Save/` |
| Board/HUD views, input, pooling, tweens, bootstrap runner | `Runtime/View/` |
| Optional story/decoration/inventory/tutorial **UI** | Feature assemblies under `Runtime/` when they exist |
| Optional analytics/ads/IAP/Addressables/Localization adapters | Integration assemblies under `Runtime/` when they exist |
| Chain/board editors, validator UI, simulator UI | `Editor/` (never referenced by runtime) |
| Rule unit tests, migrations, golden saves, determinism | `Tests/EditMode/` |
| Input/scene/pause-save interaction tests | `Tests/PlayMode/` |
| Allocation / timing benchmarks | `Tests/Performance/` (planned) |
| Playable examples | `Samples~/` with neutral placeholder content |

Games built on MergeTales supply a composition root that constructs the session, binds views, and injects storage/content/clock adapters. Prefer registering game-specific commands through the planned public registration API instead of forking Core.

## Supported versions and platforms

| Item | Support |
|---|---|
| Unity | Minimum **6000.0** (`package.json`); team develops on **6000.6.10f1**; CI matrix runs **6000.0.40f1** and **6000.6.10f1** (D12) |
| Language | C# 9 / .NET Standard 2.1 |
| Backends | Mono (editor), IL2CPP (devices); Core must stay IL2CPP-safe |
| UI / input | uGUI + Input System (D1, D6) |
| Save JSON | `com.unity.nuget.newtonsoft-json` in Save only (D4) |
| Git LFS | Not required at the start (D13) |

## Decisions

Approved outcomes (Harnish, 30 Dec 2026 except D12):

| ID | Decision | Outcome |
|---|---|---|
| **D1** | Board rendering for samples | **uGUI** with a separate board canvas; world-space sprites also supported behind `IBoardView`. |
| **D2** | Undo | **Depth 1**, session-scoped, configurable up to N later; **never saved**. |
| **D3** | Max-tier identical drop | **Swap** (do not merge; do not reject by default). |
| **D4** | JSON serializer | **Newtonsoft** Unity package as a declared dependency; Save assembly only, never Core. |
| **D6** | Text | **TextMeshPro**. |
| **D7** | Order consumption | **Board first, then inventory** (configurable). |
| **D8** | Cell/item obstacles | **Locked and webbed in v0.1**; **boxed and bubbles in v0.2**. |
| **D12** | Unity versions | Develop on **6000.6.10f1**; package minimum **6000.0**; CI tests both **6000.0.40f1** and **6000.6.10f1**. |
| **D13** | Git LFS | **No LFS** initially; reconsider only if art exceeds ~50 MB. |

Still open (do not build features that depend on a choice): **D5** save obfuscation, **D9** RTL languages, **D10** OpenUPM packaging shape, **D11** VContainer adapter timing.

## Coding standards (contributor summary)

Full detail lives with the team’s coding guide; the practical bar for PRs:

- C# 9 / .NET Standard 2.1; Allman braces; 4 spaces; UTF-8; LF (see [`.editorconfig`](../.editorconfig)).
- `sealed` by default; `readonly struct` for commands, events, and coordinates.
- XML docs on every public member; default `internal` + `InternalsVisibleTo` for tests.
- No LINQ/closures/boxing in hot paths; no static mutable state beyond the P7 exceptions.
- Warnings as errors in CI.

## Related docs

- [Dev setup](dev-setup.md) — install Unity, open the project, run tests
- [Upstream policy](upstream-policy.md) — what may go in the public repo
- [CI Unity license](ci-unity-license.md) — Personal license activation for game-ci
- [CONTRIBUTING.md](../CONTRIBUTING.md) — PR expectations
