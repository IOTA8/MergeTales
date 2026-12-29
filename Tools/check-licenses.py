#!/usr/bin/env python3
"""Verify that redistributable art/audio credits stay honest.

Week-0: there is no sample art yet. This script fails if media files exist
under the package Samples~ or Assets without a CREDITS.md row, and always
requires CREDITS.md to exist.
"""

from __future__ import annotations

import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CREDITS = ROOT / "CREDITS.md"
MEDIA_SUFFIXES = {
    ".png",
    ".jpg",
    ".jpeg",
    ".gif",
    ".tga",
    ".psd",
    ".wav",
    ".mp3",
    ".ogg",
    ".aiff",
    ".ttf",
    ".otf",
    ".fbx",
}
SCAN_ROOTS = [
    ROOT / "Packages" / "com.iota8.mergetales" / "Samples~",
    ROOT / "Assets",
]


def main() -> int:
    if not CREDITS.is_file():
        print("ERROR: CREDITS.md is missing at the repository root.", file=sys.stderr)
        return 1

    media_files: list[Path] = []
    for scan_root in SCAN_ROOTS:
        if not scan_root.exists():
            continue
        for path in scan_root.rglob("*"):
            if path.is_file() and path.suffix.lower() in MEDIA_SUFFIXES:
                media_files.append(path)

    if not media_files:
        print("No sample/dev media files found; CREDITS.md present. OK.")
        return 0

    credits_text = CREDITS.read_text(encoding="utf-8")
    missing = []
    for path in media_files:
        rel = path.relative_to(ROOT).as_posix()
        if rel not in credits_text and path.name not in credits_text:
            missing.append(rel)

    if missing:
        print("ERROR: media files are not listed in CREDITS.md:", file=sys.stderr)
        for rel in missing:
            print(f"  - {rel}", file=sys.stderr)
        return 1

    print(f"Checked {len(media_files)} media file(s); all listed in CREDITS.md.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
