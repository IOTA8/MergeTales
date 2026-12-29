# Security Policy

## Supported versions

MergeTales is pre-alpha. Security fixes land on `main` and ship in the next tagged release when releases begin.

| Version | Supported |
|---|---|
| `main` / `0.0.x` | Yes (best effort) |
| untagged forks | No |

## Reporting a vulnerability

Please **do not** open a public GitHub issue for security reports.

Email **security@iota8.dev** (or open a private GitHub security advisory on this repository if that is enabled) with:

- A description of the issue and its impact
- Steps to reproduce, or a proof of concept if available
- Affected versions or commits if known

We aim to acknowledge reports within a few business days. Please give us reasonable time to investigate and fix before any public disclosure.

## Scope

In scope: the public `com.iota8.mergetales` package, CI workflows, and documentation that could expose credentials or unsafe patterns.

Out of scope: the private commercial game repository, third-party Unity packages, and issues that require local misconfiguration.
