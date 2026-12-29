# MergeTales

Free, MIT-licensed Unity 6 merge-2 game framework with story and decoration layers.

**Status:** pre-alpha. Public APIs are not stable. Do not ship production games against untagged `main` commits.

## Install

Unity Package Manager → **Add package from git URL**:

```
https://github.com/IOTA8/MergeTales.git?path=/Packages/com.iota8.mergetales
```

Pin a tag when one exists:

```
https://github.com/IOTA8/MergeTales.git?path=/Packages/com.iota8.mergetales#v0.0.1
```

The package lives at `Packages/com.iota8.mergetales/`. This repository root is a Unity 6 development project pinned to **6000.6.10f1**; the package declares a minimum of **6000.0**.

## Docs

- [Architecture overview](docs/architecture.md) — principles, assemblies, layers, command/event flow, determinism (pre-release; subject to change)
- [Dev setup](docs/dev-setup.md) — Unity install, opening the project, EditMode/PlayMode tests, CI
- [Upstream policy](docs/upstream-policy.md) — public vs private content
- [CI Unity license](docs/ci-unity-license.md) — Personal seat activation for game-ci

## License

MIT — see [LICENSE](LICENSE). Copyright Harnish Patel / IOTA8.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md), [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md), and [SECURITY.md](SECURITY.md).
