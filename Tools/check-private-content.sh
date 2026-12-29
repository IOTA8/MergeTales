#!/usr/bin/env bash
# Fails if the public repo contains known private-game markers.
# Maintain the marker list with the lead (architecture §13.4).

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

# Patterns that must never appear in the public MergeTales tree.
# Add private code names, asset roots, and secret-looking paths here.
MARKERS=(
  "mergetales-game/Assets/Game/Art"
  "mergetales-game/Assets/Game/Content"
  "MERGETALES_PRIVATE"
  "IOTA8_PRIVATE_GAME_SECRET"
)

EXCLUDE_DIRS=(
  .git
  Library
  Temp
  Obj
  Logs
  UserSettings
  node_modules
)

# Always allow this script and docs that intentionally name the private repo.
ALLOWLIST=(
  Tools/check-private-content.sh
  docs/upstream-policy.md
  CONTRIBUTING.md
  README.md
  .github/PULL_REQUEST_TEMPLATE.md
  .github/ISSUE_TEMPLATE/feature_request.yml
)

failures=0

is_allowlisted() {
  local file="$1"
  local allowed
  for allowed in "${ALLOWLIST[@]}"; do
    if [[ "$file" == "$allowed" ]]; then
      return 0
    fi
  done
  return 1
}

build_find_args() {
  local args=(-type f)
  local d
  for d in "${EXCLUDE_DIRS[@]}"; do
    args+=( ! -path "./$d/*" )
  done
  # Binary-ish extensions that are awkward for grep -I anyway.
  args+=(
    ! -name '*.png' ! -name '*.jpg' ! -name '*.jpeg' ! -name '*.gif'
    ! -name '*.wav' ! -name '*.mp3' ! -name '*.ogg' ! -name '*.fbx'
    ! -name '*.dll' ! -name '*.so' ! -name '*.a' ! -name '*.jar'
  )
  printf '%q ' "${args[@]}"
}

echo "Checking for private-content markers…"

while IFS= read -r -d '' file; do
  rel="${file#./}"
  if is_allowlisted "$rel"; then
    continue
  fi
  for marker in "${MARKERS[@]}"; do
    if grep -F -n -- "$marker" "$file" >/dev/null 2>&1; then
      echo "ERROR: private marker '$marker' found in $rel" >&2
      grep -F -n -- "$marker" "$file" >&2 || true
      failures=$((failures + 1))
    fi
  done
done < <(find . -type f \
  ! -path './.git/*' \
  ! -path './Library/*' \
  ! -path './Temp/*' \
  ! -path './Obj/*' \
  ! -path './Logs/*' \
  ! -path './UserSettings/*' \
  ! -path './node_modules/*' \
  ! -name '*.png' ! -name '*.jpg' ! -name '*.jpeg' ! -name '*.gif' \
  ! -name '*.wav' ! -name '*.mp3' ! -name '*.ogg' ! -name '*.fbx' \
  ! -name '*.dll' ! -name '*.so' ! -name '*.a' ! -name '*.jar' \
  -print0)

if [[ "$failures" -gt 0 ]]; then
  echo "Private-content check failed with $failures hit(s)." >&2
  exit 1
fi

echo "Private-content check passed."
