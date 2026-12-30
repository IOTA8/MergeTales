#!/usr/bin/env python3
"""Guard MergeTales.Core purity and determinism (architecture P1 / P3).

Fails CI with a clear message when Runtime/Core:
  (a) references UnityEngine or UnityEditor (using or qualified name);
  (b) reads wall-clock / process time or uses System.Random directly,
      except inside the single file that defines SystemClock;
  (c) loses noEngineReferences: true on MergeTales.Core.asmdef.

Examples of violations this script catches (also exercised by --self-test):

  using UnityEngine;                    # (a)
  var go = UnityEngine.Object.Find...;  # (a)
  using UnityEditor;                    # (a)
  var t = DateTime.UtcNow;              # (b) outside SystemClock.cs
  var n = DateTimeOffset.Now;           # (b)
  var sw = Stopwatch.StartNew();        # (b)
  var tick = Environment.TickCount;     # (b)
  var rng = new System.Random();        # (b)
  "noEngineReferences": false           # (c) in MergeTales.Core.asmdef

Run:

  python3 Tools/check-core-purity.py
  python3 Tools/check-core-purity.py --self-test
"""

from __future__ import annotations

import argparse
import json
import re
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CORE_DIR = ROOT / "Packages" / "com.iota8.mergetales" / "Runtime" / "Core"
CORE_ASMDEF = CORE_DIR / "MergeTales.Core.asmdef"

# (a) Unity references in Core sources.
UNITY_USING = re.compile(
    r"^\s*using\s+Unity(Engine|Editor)(\.[A-Za-z0-9_.]+)?\s*;",
    re.MULTILINE,
)
UNITY_QUALIFIED = re.compile(r"\bUnity(Engine|Editor)\.")

# (b) Non-deterministic time / RNG APIs. SystemClock is the only allowed site
# for wall-clock reads (spec 6.9).
TIME_PATTERNS: list[tuple[str, re.Pattern[str]]] = [
    ("DateTime.Now", re.compile(r"\bDateTime\.Now\b")),
    ("DateTime.UtcNow", re.compile(r"\bDateTime\.UtcNow\b")),
    ("DateTimeOffset.Now", re.compile(r"\bDateTimeOffset\.Now\b")),
    ("DateTimeOffset.UtcNow", re.compile(r"\bDateTimeOffset\.UtcNow\b")),
    ("Stopwatch", re.compile(r"\bStopwatch\b")),
    ("Environment.TickCount", re.compile(r"\bEnvironment\.TickCount\b")),
    ("System.Random", re.compile(r"\bSystem\.Random\b")),
]

# Files whose stem is SystemClock (e.g. SystemClock.cs) may use time APIs.
SYSTEM_CLOCK_STEM = "SystemClock"


def _rel(path: Path) -> str:
    try:
        return path.relative_to(ROOT).as_posix()
    except ValueError:
        return path.as_posix()


def _is_system_clock_file(path: Path) -> bool:
    return path.stem == SYSTEM_CLOCK_STEM


def _strip_comments(source: str) -> str:
    """Remove // and /* */ comments so guards ignore documented examples."""
    without_block = re.sub(r"/\*.*?\*/", "", source, flags=re.DOTALL)
    lines: list[str] = []
    for line in without_block.splitlines():
        if "//" in line:
            line = line[: line.index("//")]
        lines.append(line)
    return "\n".join(lines)


def check_unity_references(core_dir: Path) -> list[str]:
    errors: list[str] = []
    for path in sorted(core_dir.rglob("*.cs")):
        text = _strip_comments(path.read_text(encoding="utf-8"))
        rel = _rel(path)
        for match in UNITY_USING.finditer(text):
            errors.append(
                f"{rel}: Unity reference forbidden in Core: "
                f"'using Unity{match.group(1)}...' "
                f"(MergeTales.Core must stay pure C# / noEngineReferences)"
            )
        for match in UNITY_QUALIFIED.finditer(text):
            # Skip if already reported as a using on the same idea — still report
            # qualified uses; they are distinct failure modes.
            snippet = match.group(0)
            errors.append(
                f"{rel}: Unity reference forbidden in Core: '{snippet}' "
                f"(MergeTales.Core must stay pure C# / noEngineReferences)"
            )
    return errors


def check_time_and_random(core_dir: Path) -> list[str]:
    errors: list[str] = []
    for path in sorted(core_dir.rglob("*.cs")):
        if _is_system_clock_file(path):
            continue
        text = _strip_comments(path.read_text(encoding="utf-8"))
        rel = _rel(path)
        for label, pattern in TIME_PATTERNS:
            if pattern.search(text):
                errors.append(
                    f"{rel}: direct '{label}' is forbidden in Core "
                    f"(inject IClock / IRandom; only {SYSTEM_CLOCK_STEM}.cs "
                    f"may read wall-clock time)"
                )
    return errors


def check_asmdef(asmdef_path: Path) -> list[str]:
    errors: list[str] = []
    rel = _rel(asmdef_path)
    if not asmdef_path.is_file():
        return [f"{rel}: missing MergeTales.Core.asmdef"]

    try:
        data = json.loads(asmdef_path.read_text(encoding="utf-8"))
    except json.JSONDecodeError as exc:
        return [f"{rel}: invalid JSON: {exc}"]

    if data.get("noEngineReferences") is not True:
        errors.append(
            f"{rel}: expected \"noEngineReferences\": true "
            f"(got {data.get('noEngineReferences')!r}); "
            f"MergeTales.Core must not reference the Unity engine"
        )
    return errors


def run_checks(core_dir: Path, asmdef_path: Path) -> list[str]:
    errors: list[str] = []
    if not core_dir.is_dir():
        return [f"ERROR: Core folder missing: {core_dir}"]
    errors.extend(check_unity_references(core_dir))
    errors.extend(check_time_and_random(core_dir))
    errors.extend(check_asmdef(asmdef_path))
    return errors


def self_test() -> int:
    """Write temporary violation fixtures and assert each category is caught."""
    failures = 0

    with tempfile.TemporaryDirectory(prefix="mergetales-core-purity-") as tmp:
        root = Path(tmp)
        core = root / "Runtime" / "Core"
        core.mkdir(parents=True)

        # Clean baseline must pass.
        (core / "Clean.cs").write_text(
            "namespace MergeTales.Core { public static class Clean { } }\n",
            encoding="utf-8",
        )
        (core / "SystemClock.cs").write_text(
            "using System;\n"
            "namespace MergeTales.Core.Time {\n"
            "  public sealed class SystemClock {\n"
            "    public long UtcNowUnixSeconds => "
            "DateTimeOffset.UtcNow.ToUnixTimeSeconds();\n"
            "  }\n"
            "}\n",
            encoding="utf-8",
        )
        asmdef = core / "MergeTales.Core.asmdef"
        asmdef.write_text(
            '{\n  "name": "MergeTales.Core",\n'
            '  "noEngineReferences": true\n}\n',
            encoding="utf-8",
        )

        clean_errors = run_checks(core, asmdef)
        if clean_errors:
            print("SELF-TEST FAIL: clean fixture reported errors:", file=sys.stderr)
            for err in clean_errors:
                print(f"  {err}", file=sys.stderr)
            failures += 1
        else:
            print("ok self-test: clean Core fixture passes")

        cases: list[tuple[str, str, str]] = [
            (
                "unity-using",
                "BadUnityUsing.cs",
                "using UnityEngine;\nnamespace X { class Y { } }\n",
            ),
            (
                "unity-qualified",
                "BadUnityQualified.cs",
                "namespace X { class Y { object o = UnityEngine.Vector3.zero; } }\n",
            ),
            (
                "unity-editor",
                "BadUnityEditor.cs",
                "using UnityEditor;\nnamespace X { class Y { } }\n",
            ),
            (
                "datetime-utcnow",
                "BadTime.cs",
                "using System;\nnamespace X { class Y { "
                "static long T => DateTime.UtcNow.Ticks; } }\n",
            ),
            (
                "datetimeoffset-now",
                "BadOffset.cs",
                "using System;\nnamespace X { class Y { "
                "static long T => DateTimeOffset.Now.ToUnixTimeSeconds(); } }\n",
            ),
            (
                "stopwatch",
                "BadStopwatch.cs",
                "using System.Diagnostics;\nnamespace X { class Y { "
                "static void M() { var s = Stopwatch.StartNew(); } } }\n",
            ),
            (
                "tickcount",
                "BadTick.cs",
                "using System;\nnamespace X { class Y { "
                "static int T => Environment.TickCount; } }\n",
            ),
            (
                "system-random",
                "BadRandom.cs",
                "namespace X { class Y { "
                "static object R => new System.Random(); } }\n",
            ),
        ]

        for label, filename, body in cases:
            path = core / filename
            path.write_text(body, encoding="utf-8")
            errors = run_checks(core, asmdef)
            path.unlink()
            if not errors:
                print(
                    f"SELF-TEST FAIL: expected to catch '{label}' "
                    f"({filename}) but got no errors",
                    file=sys.stderr,
                )
                failures += 1
            else:
                print(f"ok self-test: catches {label} -> {errors[0]}")

        # (c) asmdef flag
        asmdef.write_text(
            '{\n  "name": "MergeTales.Core",\n'
            '  "noEngineReferences": false\n}\n',
            encoding="utf-8",
        )
        errors = run_checks(core, asmdef)
        if not any("noEngineReferences" in e for e in errors):
            print(
                "SELF-TEST FAIL: expected to catch noEngineReferences: false",
                file=sys.stderr,
            )
            failures += 1
        else:
            print(f"ok self-test: catches asmdef flag -> {errors[0]}")

        # SystemClock exemption: DateTimeOffset.UtcNow only in SystemClock.cs
        asmdef.write_text(
            '{\n  "name": "MergeTales.Core",\n'
            '  "noEngineReferences": true\n}\n',
            encoding="utf-8",
        )
        errors = run_checks(core, asmdef)
        if errors:
            print(
                "SELF-TEST FAIL: SystemClock.cs should be exempt from time guards:",
                file=sys.stderr,
            )
            for err in errors:
                print(f"  {err}", file=sys.stderr)
            failures += 1
        else:
            print("ok self-test: SystemClock.cs may use DateTimeOffset.UtcNow")

    if failures:
        print(f"Self-test failed ({failures}).", file=sys.stderr)
        return 1
    print("All self-tests passed.")
    return 0


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n", 1)[0])
    parser.add_argument(
        "--self-test",
        action="store_true",
        help="run fixture-based self-tests instead of checking the repo",
    )
    args = parser.parse_args(argv)

    if args.self_test:
        return self_test()

    errors = run_checks(CORE_DIR, CORE_ASMDEF)
    if errors:
        print("Core purity / determinism check failed:", file=sys.stderr)
        for err in errors:
            print(f"  {err}", file=sys.stderr)
        print(
            "\nSee Tools/check-core-purity.py --self-test for examples of "
            "what this guard rejects.",
            file=sys.stderr,
        )
        return 1

    cs_count = len(list(CORE_DIR.rglob("*.cs")))
    print(
        f"ok Core purity: checked {cs_count} .cs file(s) under "
        f"{_rel(CORE_DIR)} and {_rel(CORE_ASMDEF)}"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
