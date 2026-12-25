#!/usr/bin/env python3
"""Download one committed, food-matched Pexels photo per catalog slug (see product_pexels.json)."""
from __future__ import annotations

import json
import urllib.request
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent
BRAND = ROOT.parent / "brand"
MANIFEST = ROOT / "product_pexels.json"
UA = "JaadiPicklesCatalog/1.0 (+https://github.com/suryatejacheepuri/jaadipickles)"

# Unique Pexels photo ID per product — each depicts the named food (not generic spice boards).
PRODUCT_PEXELS: dict[str, int] = {
    "avakaya-mango-pickle": 38521742,
    "sweet-mango-pickle": 11584813,
    "tender-mango-thokku": 38521741,
    "andhra-lemon-pickle": 32026596,
    "nimmakaya-lemon-pickle": 7494444,
    "garlic-pickle-extra-hot": 38826528,
    "mixed-vegetable-pickle": 28645471,
    "gongura-pickle": 9025060,
    "tomato-pickle": 28996268,
    "chettinad-chicken-podi": 33694443,
    "rice-flour-murukku": 9832636,
    "butter-murukku": 12865863,
    "kara-boondi-mixture": 7936011,
    "ribbon-pakoda": 33104648,
    "idli-gunpowder-podi": 32830296,
    "curry-leaf-podi": 32144901,
    "sambar-powder": 7925765,
    "rasam-powder": 36598383,
    "besan-laddu": 18488312,
    "coconut-burfi": 34153206,
    "carrot-halwa-jar": 35782620,
    "wheat-halwa": 39572208,
    "pulihora-mix": 4595312,
    "lemon-rice-mix": 38973005,
    "appalam-papad": 39900587,
    "rice-papad": 34347890,
}

CATEGORY_PEXELS: dict[str, int] = {
    "pickles": 38521742,
    "mango-pickles": 11584813,
    "lemon-pickles": 7494444,
    "garlic-pickles": 38826528,
    "mixed-pickles": 14363801,
    "andhra-flavours": 38521741,
    "snacks": 9832636,
    "murukku": 12865863,
    "mixture": 7936011,
    "podis": 32830296,
    "gunpowder-podi": 7925765,
    "sambar-podi": 33694443,
    "tamil-heritage": 34159107,
    "sweets": 40000006,
    "laddu": 7133661,
    "halwa": 35782620,
    "traditional-foods": 4595312,
    "rice-mixes": 38973005,
    "papad": 39900587,
}

BANNER_PEXELS: dict[str, int] = {
    "hero-1": 38521742,
    "hero-2": 9832636,
    "hero-3": 40000006,
    "promo-1": 7936011,
    "promo-2": 38521742,
}


def pexels_url(photo_id: int, w: int, h: int) -> str:
    return (
        f"https://images.pexels.com/photos/{photo_id}/pexels-photo-{photo_id}.jpeg"
        f"?auto=compress&cs=tinysrgb&w={w}&h={h}&fit=crop"
    )


UNSPLASH_PRODUCTS: dict[str, str] = {
    # Spiced Andhra chicken pickle (when Pexels lacks a direct match).
    "chicken-pickle-andhra": "photo-1604908176997-125f25cc6f3d",
}


def fetch_unsplash(photo_id: str, out: Path, w: int, h: int) -> None:
    url = f"https://images.unsplash.com/{photo_id}?auto=format&fit=crop&w={w}&h={h}&q=85"
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    out.parent.mkdir(parents=True, exist_ok=True)
    with urllib.request.urlopen(req, timeout=120) as resp:
        out.write_bytes(resp.read())


def fetch_pexels(photo_id: int, out: Path, w: int, h: int) -> None:
    req = urllib.request.Request(pexels_url(photo_id, w, h), headers={"User-Agent": UA})
    out.parent.mkdir(parents=True, exist_ok=True)
    with urllib.request.urlopen(req, timeout=120) as resp:
        out.write_bytes(resp.read())


def resize_cover(source: Path, out: Path, w: int, h: int) -> None:
    im = Image.open(source)
    scale = max(w / im.width, h / im.height)
    resized = im.resize((int(im.width * scale), int(im.height * scale)), Image.Resampling.LANCZOS)
    x = (resized.width - w) // 2
    y = (resized.height - h) // 2
    resized.crop((x, y, x + w, y + h)).save(out, format="JPEG", quality=88, optimize=True)


def main() -> None:
    manifest = {
        "license": "Pexels / Unsplash (see entries)",
        "products_pexels": PRODUCT_PEXELS,
        "products_unsplash": UNSPLASH_PRODUCTS,
        "categories": CATEGORY_PEXELS,
        "banners": BANNER_PEXELS,
    }
    MANIFEST.write_text(json.dumps(manifest, indent=2), encoding="utf-8")

    cache = ROOT / ".cache"
    cache.mkdir(exist_ok=True)

    product_slugs = sorted(set(PRODUCT_PEXELS) | set(UNSPLASH_PRODUCTS))
    for slug in product_slugs:
        out = ROOT / "products" / f"{slug}.jpg"
        if slug in UNSPLASH_PRODUCTS:
            tmp = cache / f"unsplash-{slug}.jpg"
            if not tmp.exists():
                fetch_unsplash(UNSPLASH_PRODUCTS[slug], tmp, 1000, 1000)
            resize_cover(tmp, out, 800, 800)
            continue
        pid = PRODUCT_PEXELS[slug]
        tmp = cache / f"product-{pid}.jpg"
        if not tmp.exists():
            fetch_pexels(pid, tmp, 1000, 1000)
        resize_cover(tmp, out, 800, 800)

    for slug, pid in CATEGORY_PEXELS.items():
        tmp = cache / f"cat-{pid}.jpg"
        if not tmp.exists():
            fetch_pexels(pid, tmp, 1200, 800)
        out = ROOT / "categories" / f"{slug}.jpg"
        resize_cover(tmp, out, 960, 640)

    for name, pid in BANNER_PEXELS.items():
        tmp = cache / f"banner-{pid}.jpg"
        if not tmp.exists():
            fetch_pexels(pid, tmp, 1800, 1200)
        out = ROOT / "banners" / f"{name}.jpg"
        size = (1600, 900) if name.startswith("hero") else (1200, 675)
        resize_cover(tmp, out, *size)

    import shutil

    shutil.copy(BRAND / "kitchen-jars-1200.jpg", ROOT / "brand-story.jpg")
    shutil.copy(BRAND / "kitchen-jars-800.jpg", ROOT / "fallback.jpg")
    print(f"Wrote {len(product_slugs)} product photos under {ROOT / 'products'}")


if __name__ == "__main__":
    main()