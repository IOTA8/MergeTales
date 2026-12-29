# Upstream policy (public vs private)

MergeTales (`IOTA8/MergeTales`) is the public MIT framework. The team’s commercial game (`IOTA8/mergetales-game`) consumes the package and stays private.

## What may go public

- Core rules, generic features, and bug fixes
- Editor tools, importers, validators, simulators
- Save system and generic migrations
- Adapter interfaces (analytics, ads, IAP, cloud save)
- Generic sample themes, economy numbers, and placeholder story text
- Original or redistributable art/audio with credits

## What must stay private

- Commercial art, audio, fonts, characters, and final story text
- Game-specific economy tuning, drop tables, LiveOps calendars, and offers
- Backend URLs, API keys, analytics project ids, and other credentials
- Game-specific save extensions that are not useful as framework features

## Upstreaming flow

1. Prove a feature in the private game when needed.
2. Extract a generic version into a MergeTales PR with tests and docs.
3. Switch the private game to consume the framework version.
4. Record the upstream in the private repo’s upstream log.

## Enforcement

- PR template checkbox for private-content clearance
- `Tools/check-private-content.sh` in CI
- Reviewers check asset licenses and `CREDITS.md`
