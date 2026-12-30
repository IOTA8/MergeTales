#!/usr/bin/env bash
# Decide whether a failed game-ci Unity step should be retried as an activation
# rate-limit (not a real test / compile failure).
#
# Usage:
#   Tools/ci-unity-activation-retry.sh <artifacts-dir>
#
# Exit 0 → caller should wait and retry activation.
# Exit 1 → do not retry (real failure or nothing to do).
#
# Retries when:
#   - files under the artifacts dir mention Unity personal login rate-limit
#     (same-user retry count / code 143.002), an activation 401, or the
#     unclassified personal-activation error, OR
#   - no NUnit/Unity test XML was produced (activation usually dies before tests).
# Never retries when test result XML exists: that means Unity started with a
# license and the failure is a compile/test outcome.
#
# Only the artifacts directory is scanned (not the whole checkout), so this
# script's own comments and docs cannot false-trigger a retry.

set -euo pipefail

ARTIFACTS_DIR="${1:-}"
if [[ -z "${ARTIFACTS_DIR}" ]]; then
  echo "usage: $0 <artifacts-dir>" >&2
  exit 2
fi

RATE_LIMIT_RE='maximum same user attempt retry count|"code"[[:space:]]*:[[:space:]]*"143\.002"|Unclassified error occured while trying to activate license|Requesting activation \(personal license'

has_test_xml=0
if [[ -d "${ARTIFACTS_DIR}" ]] && find "${ARTIFACTS_DIR}" -type f \( -name '*.xml' -o -name '*results*.xml' \) 2>/dev/null | grep -q .; then
  has_test_xml=1
fi

found_rate_limit=0
if [[ -d "${ARTIFACTS_DIR}" ]] && grep -RqlE "${RATE_LIMIT_RE}" "${ARTIFACTS_DIR}" 2>/dev/null; then
  found_rate_limit=1
fi

if [[ "${has_test_xml}" -eq 1 ]]; then
  echo "Test result XML found under ${ARTIFACTS_DIR}; treating as a real Unity run failure (no activation retry)."
  exit 1
fi

if [[ "${found_rate_limit}" -eq 1 ]]; then
  echo "Detected Unity personal activation rate-limit / 401 markers; activation retry is appropriate."
  exit 0
fi

echo "No test XML under ${ARTIFACTS_DIR}; treating as a likely activation / license failure (retry)."
exit 0
