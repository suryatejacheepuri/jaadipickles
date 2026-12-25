#!/usr/bin/env bash
# Commits distinct placeholder photography per slug (Picsum seeds). Re-run to refresh files.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")" && pwd)"

fetch() {
  local out="$1"
  local seed="$2"
  local w="${3:-800}"
  local h="${4:-800}"
  curl -fsSL "https://picsum.photos/seed/${seed}/${w}/${h}" -o "$out"
}

PRODUCTS=(
  avakaya-mango-pickle sweet-mango-pickle tender-mango-thokku andhra-lemon-pickle
  nimmakaya-lemon-pickle garlic-pickle-extra-hot mixed-vegetable-pickle gongura-pickle
  chicken-pickle-andhra chettinad-chicken-podi rice-flour-murukku butter-murukku
  kara-boondi-mixture ribbon-pakoda idli-gunpowder-podi curry-leaf-podi sambar-powder
  rasam-powder besan-laddu coconut-burfi carrot-halwa-jar wheat-halwa pulihora-mix
  lemon-rice-mix appalam-papad rice-papad tomato-pickle
)

CATEGORIES=(
  pickles snacks podis sweets traditional-foods andhra-flavours tamil-heritage
  mango-pickles lemon-pickles garlic-pickles mixed-pickles murukku mixture
  gunpowder-podi sambar-podi laddu halwa rice-mixes papad
)

mkdir -p "$ROOT/products" "$ROOT/categories" "$ROOT/banners"

for slug in "${PRODUCTS[@]}"; do
  fetch "$ROOT/products/${slug}.jpg" "jaadi-product-${slug}" 800 800
done

for slug in "${CATEGORIES[@]}"; do
  fetch "$ROOT/categories/${slug}.jpg" "jaadi-category-${slug}" 960 640
done

fetch "$ROOT/banners/hero-1.jpg" "jaadi-hero-1" 1600 900
fetch "$ROOT/banners/hero-2.jpg" "jaadi-hero-2" 1600 900
fetch "$ROOT/banners/hero-3.jpg" "jaadi-hero-3" 1600 900
fetch "$ROOT/banners/promo-1.jpg" "jaadi-promo-1" 1200 675
fetch "$ROOT/banners/promo-2.jpg" "jaadi-promo-2" 1200 675

fetch "$ROOT/brand-story.jpg" "jaadi-brand-story" 960 720
fetch "$ROOT/fallback.jpg" "jaadi-fallback" 800 800

echo "Catalog assets written under $ROOT"