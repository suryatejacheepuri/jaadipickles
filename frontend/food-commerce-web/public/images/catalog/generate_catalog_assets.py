#!/usr/bin/env python3
"""Build committed food imagery per catalog slug from brand photos + licensed Unsplash."""
from __future__ import annotations

import hashlib
import urllib.request
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent
BRAND = ROOT.parent / "brand"

UNSPLASH = {
    "snacks": "photo-1627308595229-7830a5c91f9f",
    "sweets": "photo-1488477181946-6428a0291777",
    "chicken": "photo-1604908176997-125f25cc6f3d",
    "papad_spread": "photo-1596797038530-2c107229654b",
    "murukku_alt": "photo-1625938135892-c64dec8cd763",
}


def slug_idx(slug: str, mod: int) -> int:
    digest = hashlib.sha256(slug.encode()).hexdigest()
    return int(digest[:8], 16) % mod


def crop_brand(source: Path, slug: str, out: Path, size: int = 800) -> None:
    im = Image.open(source)
    w, h = im.size
    side = min(size, w, h)
    x = (slug_idx(slug, max(1, w - side)) + side // 4) % max(1, w - side)
    y = (slug_idx(slug, max(1, h - side)) * 3) % max(1, h - side)
    tile = im.crop((x, y, x + side, y + side)).resize((size, size), Image.Resampling.LANCZOS)
    out.parent.mkdir(parents=True, exist_ok=True)
    tile.save(out, format="JPEG", quality=88, optimize=True)


def crop_brand_rect(source: Path, slug: str, out: Path, tw: int, th: int) -> None:
    im = Image.open(source)
    w, h = im.size
    cw, ch = min(tw, w), min(th, h)
    x = slug_idx(slug, max(1, w - cw)) % max(1, w - cw)
    y = slug_idx(slug, max(1, h - ch)) % max(1, h - ch)
    tile = im.crop((x, y, x + cw, y + ch)).resize((tw, th), Image.Resampling.LANCZOS)
    out.parent.mkdir(parents=True, exist_ok=True)
    tile.save(out, format="JPEG", quality=88, optimize=True)


def fetch_unsplash(photo_id: str, out: Path, w: int, h: int) -> None:
    url = f"https://images.unsplash.com/{photo_id}?auto=format&fit=crop&w={w}&h={h}&q=85"
    out.parent.mkdir(parents=True, exist_ok=True)
    with urllib.request.urlopen(url, timeout=90) as resp:
        out.write_bytes(resp.read())


def resize_cover(source: Path, out: Path, w: int, h: int) -> None:
    im = Image.open(source)
    scale = max(w / im.width, h / im.height)
    resized = im.resize((int(im.width * scale), int(im.height * scale)), Image.Resampling.LANCZOS)
    x = (resized.width - w) // 2
    y = (resized.height - h) // 2
    resized.crop((x, y, x + w, y + h)).save(out, format="JPEG", quality=88, optimize=True)


def unsplash_crop(slug: str, photo_key: str, out: Path, size: int = 800) -> None:
    cache = ROOT / ".cache" / f"{UNSPLASH[photo_key]}.jpg"
    if not cache.exists():
        fetch_unsplash(UNSPLASH[photo_key], cache, 1200, 1200)
    crop_brand(cache, slug, out, size)


PRODUCT_SOURCE: dict[str, str] = {
    "avakaya-mango-pickle": "pickle",
    "sweet-mango-pickle": "pickle",
    "tender-mango-thokku": "pickle",
    "andhra-lemon-pickle": "pickle",
    "nimmakaya-lemon-pickle": "pickle",
    "garlic-pickle-extra-hot": "pickle",
    "mixed-vegetable-pickle": "pickle",
    "gongura-pickle": "pickle",
    "tomato-pickle": "pickle",
    "chicken-pickle-andhra": "chicken",
    "chettinad-chicken-podi": "podi",
    "idli-gunpowder-podi": "podi",
    "curry-leaf-podi": "podi",
    "sambar-powder": "podi",
    "rasam-powder": "podi",
    "rice-flour-murukku": "snacks",
    "butter-murukku": "snacks",
    "kara-boondi-mixture": "snacks",
    "ribbon-pakoda": "snacks",
    "besan-laddu": "sweets",
    "coconut-burfi": "sweets",
    "carrot-halwa-jar": "sweets",
    "wheat-halwa": "sweets",
    "pulihora-mix": "rice",
    "lemon-rice-mix": "rice",
    "appalam-papad": "papad",
    "rice-papad": "papad",
}

CATEGORY_SOURCE: dict[str, str] = {
    "pickles": "pickle",
    "mango-pickles": "pickle",
    "lemon-pickles": "pickle",
    "garlic-pickles": "pickle",
    "mixed-pickles": "pickle",
    "andhra-flavours": "pickle",
    "snacks": "snacks",
    "murukku": "snacks",
    "mixture": "snacks",
    "podis": "podi",
    "gunpowder-podi": "podi",
    "sambar-podi": "podi",
    "tamil-heritage": "podi",
    "sweets": "sweets",
    "laddu": "sweets",
    "halwa": "sweets",
    "traditional-foods": "rice",
    "rice-mixes": "rice",
    "papad": "papad",
}

KITCHEN = BRAND / "kitchen-jars-1600.jpg"
SPOONS = BRAND / "spice-spoons-1200.jpg"


def write_product(slug: str) -> None:
    out = ROOT / "products" / f"{slug}.jpg"
    kind = PRODUCT_SOURCE[slug]
    if kind == "pickle":
        crop_brand(KITCHEN, slug, out)
    elif kind == "podi":
        crop_brand(SPOONS, slug, out)
    elif kind == "snacks":
        unsplash_crop(slug, "snacks", out)
    elif kind == "sweets":
        unsplash_crop(slug, "sweets", out)
    elif kind == "chicken":
        fetch_unsplash(UNSPLASH["chicken"], out, 800, 800)
    elif kind == "rice":
        crop_brand(KITCHEN, slug, out)
    elif kind == "papad":
        unsplash_crop(slug, "papad_spread", out)
    else:
        crop_brand(KITCHEN, slug, out)


def write_category(slug: str) -> None:
    out = ROOT / "categories" / f"{slug}.jpg"
    kind = CATEGORY_SOURCE[slug]
    if kind == "pickle":
        crop_brand_rect(KITCHEN, slug, out, 960, 640)
    elif kind == "podi":
        crop_brand_rect(SPOONS, slug, out, 960, 640)
    elif kind == "snacks":
        cache = ROOT / ".cache" / f"{UNSPLASH['snacks']}.jpg"
        if not cache.exists():
            fetch_unsplash(UNSPLASH["snacks"], cache, 1400, 1400)
        crop_brand_rect(cache, slug, out, 960, 640)
    elif kind == "sweets":
        cache = ROOT / ".cache" / f"{UNSPLASH['sweets']}.jpg"
        if not cache.exists():
            fetch_unsplash(UNSPLASH["sweets"], cache, 1400, 1400)
        crop_brand_rect(cache, slug, out, 960, 640)
    elif kind == "rice":
        crop_brand_rect(KITCHEN, slug, out, 960, 640)
    elif kind == "papad":
        cache = ROOT / ".cache" / f"{UNSPLASH['papad_spread']}.jpg"
        if not cache.exists():
            fetch_unsplash(UNSPLASH["papad_spread"], cache, 1400, 1400)
        crop_brand_rect(cache, slug, out, 960, 640)


def main() -> None:
    for slug in PRODUCT_SOURCE:
        write_product(slug)
    for slug in CATEGORY_SOURCE:
        write_category(slug)

    resize_cover(KITCHEN, ROOT / "banners" / "hero-1.jpg", 1600, 900)
    snacks_cache = ROOT / ".cache" / f"{UNSPLASH['snacks']}.jpg"
    if not snacks_cache.exists():
        fetch_unsplash(UNSPLASH["snacks"], snacks_cache, 1600, 1600)
    resize_cover(snacks_cache, ROOT / "banners" / "hero-2.jpg", 1600, 900)
    sweets_cache = ROOT / ".cache" / f"{UNSPLASH['sweets']}.jpg"
    if not sweets_cache.exists():
        fetch_unsplash(UNSPLASH["sweets"], sweets_cache, 1600, 1600)
    resize_cover(sweets_cache, ROOT / "banners" / "hero-3.jpg", 1600, 900)
    resize_cover(SPOONS, ROOT / "banners" / "promo-1.jpg", 1200, 675)
    crop_brand_rect(KITCHEN, "promo-new-arrivals", ROOT / "banners" / "promo-2.jpg", 1200, 675)

    shutil_copy = __import__("shutil").copy
    shutil_copy(BRAND / "kitchen-jars-1200.jpg", ROOT / "brand-story.jpg")
    shutil_copy(BRAND / "kitchen-jars-800.jpg", ROOT / "fallback.jpg")
    print(f"Wrote food catalog assets under {ROOT}")


if __name__ == "__main__":
    main()