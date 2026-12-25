#!/usr/bin/env bash
# Regenerate committed food imagery (brand crops + licensed Unsplash). See generate_catalog_assets.py.
set -euo pipefail
DIR="$(cd "$(dirname "$0")" && pwd)"
exec python3 "$DIR/generate_catalog_assets.py"