#!/usr/bin/env bash
# Mirrors the Azure Static Web Apps GitHub Actions build (see azure-static-web-apps-*.yml).
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
WEB="$ROOT/frontend/food-commerce-web"
OUT_REL="dist/food-commerce-web/browser"

cd "$WEB"
npm ci
npm run build

OUT="$WEB/$OUT_REL"
cp staticwebapp.config.json "$OUT/"
if [[ ! -f "$OUT/index.html" && -f "$OUT/index.csr.html" ]]; then
  cp "$OUT/index.csr.html" "$OUT/index.html"
fi

if [[ ! -f "$OUT/index.html" ]]; then
  echo "error: missing $OUT_REL/index.html (and no index.csr.html to promote)" >&2
  exit 1
fi
if [[ ! -f "$OUT/staticwebapp.config.json" ]]; then
  echo "error: missing $OUT_REL/staticwebapp.config.json" >&2
  exit 1
fi

echo "SWA deploy artifacts ready at $OUT_REL"