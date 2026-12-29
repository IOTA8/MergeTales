#!/usr/bin/env python3
"""Validate MergeTales .asmdef JSON and catch duplicate Unity test references.

Unity injects UnityEngine.TestRunner and UnityEditor.TestRunner when
optionalUnityReferences includes "TestAssemblies". Listing those assemblies
again under references makes Unity 6 abort with:

  Assembly has duplicate references: UnityEngine.TestRunner,UnityEditor.TestRunner
"""

from __future__ import annotations

import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PACKAGE = ROOT / "Packages" / "com.iota8.mergetales"
TEST_RUNNER_ASSEMBLIES = frozenset(
    {
        "UnityEngine.TestRunner",
        "UnityEditor.TestRunner",
    }
)


def main() -> int:
    if not PACKAGE.is_dir():
        print(f"ERROR: package folder missing: {PACKAGE}", file=sys.stderr)
        return 1

    failures = 0
    asmdefs = sorted(PACKAGE.rglob("*.asmdef"))
    if not asmdefs:
        print("ERROR: no .asmdef files found", file=sys.stderr)
        return 1

    for path in asmdefs:
        rel = path.relative_to(ROOT).as_posix()
        try:
            data = json.loads(path.read_text(encoding="utf-8"))
        except json.JSONDecodeError as exc:
            print(f"ERROR: invalid JSON in {rel}: {exc}", file=sys.stderr)
            failures += 1
            continue

        references = data.get("references") or []
        if not isinstance(references, list):
            print(f"ERROR: {rel}: references must be an array", file=sys.stderr)
            failures += 1
            continue

        seen: set[str] = set()
        for ref in references:
            if not isinstance(ref, str):
                print(f"ERROR: {rel}: non-string reference {ref!r}", file=sys.stderr)
                failures += 1
                continue
            if ref in seen:
                print(f"ERROR: {rel}: duplicate reference {ref!r}", file=sys.stderr)
                failures += 1
            seen.add(ref)

        optional = data.get("optionalUnityReferences") or []
        if "TestAssemblies" in optional:
            overlap = sorted(TEST_RUNNER_ASSEMBLIES.intersection(references))
            if overlap:
                print(
                    f"ERROR: {rel}: references {overlap} while optionalUnityReferences "
                    f"includes TestAssemblies (Unity injects those automatically)",
                    file=sys.stderr,
                )
                failures += 1

        print(f"ok {rel}")

    if failures:
        print(f"Asmdef check failed with {failures} error(s).", file=sys.stderr)
        return 1

    print(f"Checked {len(asmdefs)} asmdef(s).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
