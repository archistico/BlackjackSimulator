#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

find "$ROOT" -type d \( -name bin -o -name obj -o -name TestResults \) -prune -print -exec rm -rf {} +

rm -rf "$ROOT/.validation-report-m8" "$ROOT/.validation-probability-m12_4"
rm -f \
  "$ROOT/.validation-session-m9.json" \
  "$ROOT/.validation-session-m10.json" \
  "$ROOT/.validation-assessment-m11.json" \
  "$ROOT/.validation-assessment-m11.csv" \
  "$ROOT/.validation-assessment-m11_riepilogo.csv"

echo "Clean completed."
