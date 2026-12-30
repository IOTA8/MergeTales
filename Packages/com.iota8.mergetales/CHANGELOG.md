# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Core generators (`GeneratorDefinition`, `GeneratorService`, `TapGeneratorCommand`) with weighted drop tables, charges/recharge via `IClock`, nearest, row-major or random open-cell spawn (skips locked; D8), and `ItemSpawnedEvent` / energy spend on success only. `GeneratorKind.Auto` is reserved for a later release and is rejected by `ContentDatabase` until then.
- Core energy (`EnergyConfig`, `EnergyState`, `EnergyService`, `SpendEnergyCommand`) with integer-only regen via `IClock`, offline remainder, backward-clock safety, and `GameSession.Tick` integration.
- Core `DropCommand` resolution (move, merge, max-tier swap per D3, locked/webbed rejections per D8) with adjacent unlock on merge.
- Core command/session skeleton (`ICommand`, `CommandResult`, `EventBus`, `GameSession`) with zero-alloc event publish after warm-up.
- Core clock and PRNG (`IClock`, `ManualClock`, `SystemClock`, `IRandom`, `Pcg32Random`) with savable state and pinned output vectors.
- Core board state (`BoardState`, `Cell`, `ItemInstance`) with place / move / remove / swap, monotonic instance ids, and locked / webbed data fields (D8).
- Core content model (`ContentId`, `CellCoord`, `ItemDefinition`, `MergeChain`, `ContentDatabase`) with stable string ids, tier / next-tier lookup, and duplicate-id validation.
- Week-0 package skeleton: Core, Data, Save, View, Editor and test assemblies with placeholder types.
- Headless Core test harness under `Tools/HeadlessTests/` (netstandard2.1 + NUnit, no Unity) and CI job `headless core tests`.
- `Tools/check-core-purity.py` guards: no Unity refs in Core, no direct time/RNG reads outside `SystemClock`, `noEngineReferences: true`.

### Fixed

- Test asmdefs no longer list `UnityEngine.TestRunner` / `UnityEditor.TestRunner` beside `optionalUnityReferences: ["TestAssemblies"]`. Unity 6 treats that as a duplicate-reference compiler error.
- `com.unity.inputsystem` raised from `1.11.0` to `1.20.1` so Unity `6000.6` can compile Input System editor code (`TreeView` APIs are obsolete as errors in that editor). `1.20.1` is the version Unity lists for `6000.6` and is available on `6000.0`.
- Development `ProjectSettings.asset` now uses the Unity 6 key `activeInputHandler: 1` so PlayMode tests do not hit Input System initialization errors.
