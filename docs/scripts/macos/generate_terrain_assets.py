#!/usr/bin/env python3
"""Generates pre-rendered 8x8-tile terrain chunks per distinct map layout.

Reads every Assets/Data/mission_*.json, deduplicates identical tile grids, enriches
the base tiles with shore/forest transitions and deterministic themed landmarks,
then writes Assets/Sprites/terrain/chunk_<mapId>_r<row>_c<col>.bmp (256x256, partial
edge chunks transparent outside the map bounds). Stale chunks from removed layouts
are deleted. Usage: python3 docs/scripts/macos/generate_terrain_assets.py
"""
import glob
import json
import math
import os
import random
import struct
import sys

TOOLS = os.path.dirname(os.path.abspath(__file__))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)
import generate_assets as base
import map_layouts

REPO_ROOT = os.path.normpath(os.path.join(TOOLS, "..", "..", ".."))
SAMPLE_ROOT = os.path.join(REPO_ROOT, "2_Application", "Alis", "samples", "alis.sample.ancient.wars.sparta")
ROOT = os.path.join(SAMPLE_ROOT, "src")
DATA = os.path.join(ROOT, "Assets", "Data")
OUT = os.path.join(ROOT, "Assets", "Sprites", "terrain")
TILE = 32
CHUNK = 8

MAP_THEMES = {
    "mountain_pass": "sparta",
    "sparta_coast": "sparta",
    "sparta_plain": "sparta",
    "sparta_islands": "sparta",
    "persian_heartlands": "persia",
    "persia_desert": "persia",
    "persia_coast": "persia",
    "persia_plain": "persia",
    "nile_valley": "egypt",
    "egypt_desert": "egypt",
    "egypt_coast": "egypt",
    "egypt_islands": "egypt",
    "custom_waterway": "waterway",
    "custom_thirst": "thirst",
    "custom_six_roads": "six_roads",
    "custom_oasis": "oasis",
    "custom_archipelago": "archipelago",
    "custom_ancient_sign": "ancient_sign",
    "custom_over_the_river": "over_the_river",
    "custom_lake_of_war": "lake_of_war",
    "custom_eternal_enmity": "eternal_enmity",
    "custom_testing_grounds": "sparta",
    "special_hot_gates": "hot_gates",
    "special_royal_road": "royal_road",
    "special_nile_delta": "nile_delta",
}

THEME_DECOR = {
    "sparta": ["column", "shield", "banner", "bush", "wildflowers", "rubble", "brazier"],
    "persia": ["brazier", "banner", "mosaic", "bush", "urn", "milestone", "wildflowers"],
    "egypt": ["obelisk", "palm", "shrine", "urn", "bush", "wildflowers", "column"],
    "waterway": ["reeds", "driftwood", "milestone", "urn", "bush", "wildflowers"],
    "thirst": ["bones", "well", "urn", "dry_bush", "milestone", "rubble"],
    "six_roads": ["milestone", "urn", "column", "rubble", "mosaic", "bush", "wildflowers"],
    "oasis": ["palm", "reeds", "urn", "shrine", "bush", "wildflowers"],
    "archipelago": ["shell", "driftwood", "column", "shield", "bush", "wildflowers"],
    "ancient_sign": ["standing_stone", "column", "rubble", "brazier", "bush", "wildflowers"],
    "over_the_river": ["reeds", "driftwood", "urn", "milestone", "bush", "wildflowers"],
    "lake_of_war": ["shield", "reeds", "driftwood", "banner", "rubble", "bush"],
    "eternal_enmity": ["banner", "shield", "bones", "rubble", "column", "brazier"],
    "hot_gates": ["column", "shield", "banner", "brazier", "rubble", "wildflowers"],
    "royal_road": ["milestone", "brazier", "mosaic", "palm", "urn", "banner"],
    "nile_delta": ["obelisk", "palm", "shrine", "reeds", "urn", "bush"],
}

WATER_EDGE = {
    "sparta": ["reeds", "driftwood", "shell"],
    "persia": ["reeds", "shell", "driftwood"],
    "egypt": ["reeds", "shell", "driftwood"],
    "waterway": ["reeds", "driftwood", "urn"],
    "thirst": ["reeds", "urn"],
    "six_roads": ["reeds", "urn"],
    "oasis": ["reeds", "palm", "urn"],
    "archipelago": ["shell", "driftwood", "reeds"],
    "ancient_sign": ["reeds", "urn"],
    "over_the_river": ["reeds", "driftwood", "urn"],
    "lake_of_war": ["reeds", "driftwood", "shell"],
    "eternal_enmity": ["reeds", "bones"],
    "hot_gates": ["reeds", "shell"],
    "royal_road": ["reeds", "urn"],
    "nile_delta": ["reeds", "shell", "driftwood"],
}

BANNER_COLORS = {
    "sparta": (base.RED, base.RED_D, base.GOLD),
    "persia": (base.BLUE, base.BLUE_D, base.GOLD),
    "egypt": (base.GOLD, base.GOLD_D, base.BLUE),
    "hot_gates": (base.RED, base.RED_D, base.GOLD),
    "royal_road": (base.BLUE, base.BLUE_D, base.GOLD),
    "nile_delta": (base.GOLD, base.GOLD_D, base.BLUE),
}


def load_building_sizes():
    path = os.path.join(DATA, "gamedata.json")
    with open(path, encoding="utf-8") as fh:
        data = json.load(fh)
    return {b["id"]: (b.get("width", 1), b.get("height", 1)) for b in data["buildings"]}


BUILDING_SIZES = load_building_sizes()


def theme_for(map_id):
    if map_id in MAP_THEMES:
        return MAP_THEMES[map_id]
    if map_id.startswith("custom_"):
        return map_id[len("custom_"):]
    return "sparta"


def _rr(img, ox, oy, x, y, w, h, c):
    img.rect(ox + x, oy + y, w, h, c)


def _pp(img, ox, oy, x, y, c):
    img.set(ox + x, oy + y, c)


def _ll(img, ox, oy, x0, y0, x1, y1, c, w=1):
    img.line(ox + x0, oy + y0, ox + x1, oy + y1, c, w)


def draw_decoration(img, ox, oy, kind, theme, rng):
    """Draws one small, tile-local procedural landmark without touching neighbours."""
    C = base
    r = rng
    if kind == "column":
        bx = r.randint(9, 13)
        _rr(img, ox, oy, bx - 2, 27, 16, 3, C.STONE_D)
        _rr(img, ox, oy, bx - 1, 26, 14, 2, C.STONE)
        _rr(img, ox, oy, bx + 2, 12, 6, 14, C.STONE)
        _rr(img, ox, oy, bx + 6, 12, 2, 14, C.STONE_D)
        _ll(img, ox, oy, bx + 4, 14, bx + 4, 25, C.STONE_D, 1)
        _rr(img, ox, oy, bx + 1, 10, 7, 3, C.STONE_L)
        _rr(img, ox, oy, bx + 3, 9, 3, 2, C.STONE_D)
        _rr(img, ox, oy, bx + 12, 24, 6, 4, C.STONE_D)
        _rr(img, ox, oy, bx + 13, 23, 4, 2, C.STONE_L)
    elif kind == "rubble":
        for i in range(4):
            bx, by = r.randint(7, 22), r.randint(20, 27)
            w, h = r.randint(4, 7), r.randint(3, 5)
            _rr(img, ox, oy, bx, by, w, h, C.STONE_D if i % 2 else C.STONE)
            _rr(img, ox, oy, bx, by, w, 1, C.STONE_L)
            _rr(img, ox, oy, bx, by + h - 1, w, 1, C.ROCK_C)
    elif kind == "shield":
        rim = C.GOLD if theme in ("sparta", "hot_gates") else C.BLUE
        face = C.RED if theme in ("sparta", "hot_gates") else (C.GOLD if theme in ("egypt", "nile_delta") else C.BLUE_D)
        _rr(img, ox, oy, 12, 14, 12, 13, rim)
        _rr(img, ox, oy, 13, 13, 10, 15, face)
        img.disc(ox + 18, oy + 20, 3.0, rim)
        img.disc(ox + 18, oy + 20, 1.6, C.GOLD)
        _ll(img, ox, oy, 25, 6, 21, 29, C.WOOD_L, 1)
        _rr(img, ox, oy, 23, 4, 3, 4, C.STONE_L)
    elif kind == "banner":
        cloth, dark, trim = BANNER_COLORS.get(theme, (C.RED, C.RED_D, C.GOLD))
        _ll(img, ox, oy, 12, 6, 12, 29, C.WOOD_D, 1)
        _rr(img, ox, oy, 13, 8, 12, 11, cloth)
        _rr(img, ox, oy, 13, 8, 12, 2, trim)
        _rr(img, ox, oy, 22, 10, 3, 9, dark)
        _rr(img, ox, oy, 16, 12, 4, 4, trim)
        _pp(img, ox, oy, 12, 5, C.GOLD)
    elif kind == "brazier":
        _ll(img, ox, oy, 16, 20, 12, 29, C.BRONZE_D, 1)
        _ll(img, ox, oy, 16, 20, 20, 29, C.BRONZE_D, 1)
        _ll(img, ox, oy, 16, 20, 16, 29, C.WOOD_D, 1)
        img.ellipse(ox + 16, oy + 19, 6, 3, C.BRONZE_D)
        img.ellipse(ox + 16, oy + 18, 5, 2, C.BRONZE)
        img.disc(ox + 16, oy + 14, 3.4, C.rgba("#d76a2a"))
        img.disc(ox + 16, oy + 13, 2.2, C.GOLD)
        _pp(img, ox, oy, 16, 10, C.CREAM)
    elif kind == "bush":
        for dx, dy, rad, col in ((-4, 1, 4.5, C.FOREST_B), (3, 0, 4.0, C.FOREST_A),
                                 (0, -3, 4.0, C.rgba("#557843")), (-1, 2, 3.4, C.FOREST_B)):
            img.disc(ox + 16 + dx, oy + 22 + dy, rad, col)
        _pp(img, ox, oy, 13, 18, C.rgba("#7ba05a"))
        _pp(img, ox, oy, 20, 20, C.rgba("#7ba05a"))
        if r.random() < 0.5:
            _pp(img, ox, oy, 15, 21, C.rgba("#d6c66b"))
            _pp(img, ox, oy, 19, 18, C.rgba("#d6c66b"))
    elif kind == "dry_bush":
        _ll(img, ox, oy, 16, 28, 16, 20, C.WOOD_D, 1)
        for dx, dy in ((-5, 18), (5, 17), (-3, 15), (4, 21), (0, 14)):
            _ll(img, ox, oy, 16, 23, 16 + dx, dy, C.rgba("#9b8454"), 1)
        _pp(img, ox, oy, 11, 18, C.SAND_B)
        _pp(img, ox, oy, 20, 17, C.SAND_B)
    elif kind == "reeds":
        for i in range(6):
            x = 9 + i * 3 + r.randint(-1, 1)
            top = 9 + r.randint(0, 7)
            _ll(img, ox, oy, x, 29, x + r.randint(-1, 1), top, C.FOREST_B if i % 2 else C.rgba("#6f8245"), 1)
            _rr(img, ox, oy, x, top - 2, 2, 3, C.WOOD_L if i % 3 == 0 else C.rgba("#8c8f58"))
    elif kind == "driftwood":
        _ll(img, ox, oy, 7, 26, 24, 21, C.WOOD_D, 2)
        _ll(img, ox, oy, 11, 22, 21, 28, C.WOOD, 2)
        _ll(img, ox, oy, 9, 27, 20, 24, C.WOOD_L, 1)
        _pp(img, ox, oy, 12, 23, C.STONE_L)
        _pp(img, ox, oy, 20, 22, C.STONE_L)
    elif kind == "shell":
        for cx, cy, col in ((11, 23, C.CREAM), (19, 25, C.rgba("#e5c9a8")), (22, 18, C.CREAM)):
            img.disc(ox + cx, oy + cy, 2.4, col)
            _pp(img, ox, oy, cx, cy, C.SAND_C)
            _pp(img, ox, oy, cx - 1, cy, C.STONE_L)
        _ll(img, ox, oy, 9, 16, 12, 16, C.SAND_B, 1)
    elif kind == "bones":
        img.disc(ox + 15, oy + 22, 4.0, C.CREAM)
        _rr(img, ox, oy, 12, 24, 6, 3, C.CREAM)
        _pp(img, ox, oy, 13, 21, C.BLACK)
        _pp(img, ox, oy, 17, 21, C.BLACK)
        _ll(img, ox, oy, 19, 26, 25, 23, C.CREAM, 1)
        _ll(img, ox, oy, 8, 21, 11, 19, C.CREAM, 1)
        _pp(img, ox, oy, 25, 23, C.STONE_L)
        _pp(img, ox, oy, 8, 21, C.STONE_L)
    elif kind == "urn":
        img.ellipse(ox + 16, oy + 22, 5, 6, C.rgba("#b5652f"))
        _rr(img, ox, oy, 14, 14, 4, 4, C.rgba("#b5652f"))
        _rr(img, ox, oy, 13, 13, 6, 2, C.rgba("#8a4a22"))
        _rr(img, ox, oy, 14, 22, 1, 5, C.rgba("#e0a46c"))
        _rr(img, ox, oy, 10, 21, 2, 1, C.WOOD_D)
        _rr(img, ox, oy, 21, 21, 2, 1, C.WOOD_D)
    elif kind == "well":
        img.ellipse(ox + 16, oy + 24, 8, 5, C.STONE_D)
        img.ellipse(ox + 16, oy + 23, 6, 3.5, C.STONE)
        img.ellipse(ox + 16, oy + 23, 4, 2.2, C.WATER_A)
        _pp(img, ox, oy, 15, 22, C.WATER_C)
        _ll(img, ox, oy, 10, 19, 10, 14, C.WOOD_D, 1)
        _ll(img, ox, oy, 22, 19, 22, 14, C.WOOD_D, 1)
        _ll(img, ox, oy, 10, 14, 22, 14, C.WOOD, 2)
    elif kind == "milestone":
        _rr(img, ox, oy, 12, 12, 8, 17, C.STONE)
        _rr(img, ox, oy, 12, 12, 2, 17, C.STONE_L)
        _rr(img, ox, oy, 18, 12, 2, 17, C.STONE_D)
        _rr(img, ox, oy, 11, 10, 10, 3, C.STONE_D)
        _rr(img, ox, oy, 11, 27, 10, 2, C.STONE_D)
        _ll(img, ox, oy, 14, 16, 18, 16, C.GOLD_D, 1)
        _ll(img, ox, oy, 14, 20, 18, 20, C.GOLD_D, 1)
        _ll(img, ox, oy, 16, 23, 16, 25, C.GOLD_D, 1)
    elif kind == "palm":
        _ll(img, ox, oy, 16, 29, 17, 15, C.WOOD, 2)
        _ll(img, ox, oy, 17, 15, 19, 13, C.WOOD_D, 1)
        for dx, dy in ((-9, 12), (8, 11), (-7, 7), (7, 6), (-3, 4), (3, 4), (0, 3)):
            _ll(img, ox, oy, 18, 13, 18 + dx, dy, C.FOREST_B if dx % 2 else C.rgba("#547a45"), 1)
        img.disc(ox + 18, oy + 13, 2.2, C.FOREST_A)
        _pp(img, ox, oy, 15, 25, C.WOOD_D)
        _pp(img, ox, oy, 16, 21, C.WOOD_D)
    elif kind == "obelisk":
        img.poly([(ox + 14, oy + 28), (ox + 16, oy + 10), (ox + 18, oy + 10), (ox + 19, oy + 28)], C.SAND_B)
        img.poly([(ox + 16, oy + 10), (ox + 17, oy + 7), (ox + 18, oy + 10)], C.GOLD)
        _ll(img, ox, oy, 17, 12, 17, 25, C.SAND_C, 1)
        for yy in (14, 18, 22):
            _pp(img, ox, oy, 15, yy, C.BLUE_D)
            _pp(img, ox, oy, 18, yy + 1, C.BLUE_D)
        _rr(img, ox, oy, 12, 28, 9, 2, C.STONE_D)
    elif kind == "standing_stone":
        _rr(img, ox, oy, 10, 12, 6, 17, C.ROCK_A)
        _rr(img, ox, oy, 11, 11, 4, 3, C.ROCK_B)
        _rr(img, ox, oy, 19, 15, 5, 14, C.ROCK_A)
        _rr(img, ox, oy, 20, 14, 3, 2, C.ROCK_B)
        _ll(img, ox, oy, 12, 16, 14, 18, C.GOLD_D, 1)
        _ll(img, ox, oy, 15, 20, 12, 23, C.GOLD_D, 1)
        _ll(img, ox, oy, 21, 19, 21, 24, C.ROCK_C, 1)
    elif kind == "mosaic":
        img.ellipse(ox + 16, oy + 22, 9, 5.5, C.STONE_D)
        img.ellipse(ox + 16, oy + 22, 7.5, 4.2, C.BLUE)
        for dx in (-4, 0, 4):
            _rr(img, ox, oy, 16 + dx - 1, 20, 2, 2, C.GOLD)
            _rr(img, ox, oy, 16 + dx - 1, 23, 2, 1, C.BLUE_L)
        _pp(img, ox, oy, 16, 21, C.CREAM)
    elif kind == "shrine":
        _rr(img, ox, oy, 8, 26, 17, 3, C.STONE_D)
        _rr(img, ox, oy, 10, 23, 13, 3, C.STONE)
        _rr(img, ox, oy, 12, 18, 9, 5, C.STONE_L)
        _rr(img, ox, oy, 11, 17, 11, 2, C.STONE_D)
        _rr(img, ox, oy, 14, 15, 5, 3, C.GOLD_D)
        _ll(img, ox, oy, 16, 15, 16, 12, C.BLUE, 1)
        _pp(img, ox, oy, 16, 11, C.GOLD)
    elif kind == "campfire":
        for dx, dy in ((-6, 24), (-3, 27), (3, 27), (6, 24), (5, 20), (-5, 20)):
            img.disc(ox + 16 + dx, oy + dy, 2.0, C.STONE_D)
        _ll(img, ox, oy, 11, 26, 21, 23, C.WOOD_D, 2)
        _ll(img, ox, oy, 11, 23, 21, 26, C.WOOD, 2)
        img.disc(ox + 16, oy + 21, 3.0, C.rgba("#d76a2a"))
        img.disc(ox + 16, oy + 20, 1.8, C.GOLD)
    elif kind == "wildflowers":
        for _ in range(7):
            fx, fy = r.randint(6, 25), r.randint(11, 27)
            col = (C.rgba("#d9c46a"), C.rgba("#d4534a"), C.rgba("#7c9fd6"), C.CREAM)[r.randint(0, 3)]
            _pp(img, ox, oy, fx, fy, col)
            _pp(img, ox, oy, fx + 1, fy, col)
            _pp(img, ox, oy, fx, fy + 1, C.FOREST_B)
    elif kind == "mushrooms":
        for _ in range(3):
            fx, fy = r.randint(8, 22), r.randint(18, 26)
            _rr(img, ox, oy, fx, fy, 2, 3, C.CREAM)
            _rr(img, ox, oy, fx - 1, fy - 1, 4, 2, C.rgba("#a4473a"))
            _pp(img, ox, oy, fx, fy - 1, C.CREAM)
    else:
        draw_decoration(img, ox, oy, "bush", theme, rng)


def draw_transition(img, ox, oy, tiles, gx, gy, rng):
    """Adds soft shoreline, foam and forest-edge detail to a base tile."""
    C = base
    h, w = len(tiles), len(tiles[0])

    def at(x, y):
        if 0 <= x < w and 0 <= y < h:
            return tiles[y][x]
        return "#"

    ch = at(gx, gy)
    if ch == "~":
        if at(gx - 1, gy) != "~":
            _rr(img, ox, oy, 0, 0, 2, TILE, C.rgba("#6a9fb5"))
            for yy in range(3, TILE, 7):
                _pp(img, ox, oy, 1, yy, C.CREAM)
                _pp(img, ox, oy, 2, yy + 1, C.CREAM)
        if at(gx + 1, gy) != "~":
            _rr(img, ox, oy, TILE - 2, 0, 2, TILE, C.rgba("#6a9fb5"))
            for yy in range(5, TILE, 7):
                _pp(img, ox, oy, TILE - 3, yy, C.CREAM)
        if at(gx, gy - 1) != "~":
            _rr(img, ox, oy, 0, 0, TILE, 2, C.rgba("#6a9fb5"))
            for xx in range(4, TILE, 8):
                _pp(img, ox, oy, xx, 1, C.CREAM)
                _pp(img, ox, oy, xx + 1, 2, C.CREAM)
        if at(gx, gy + 1) != "~":
            _rr(img, ox, oy, 0, TILE - 2, TILE, 2, C.rgba("#6a9fb5"))
            for xx in range(2, TILE, 8):
                _pp(img, ox, oy, xx, TILE - 3, C.CREAM)
    elif ch in ".,":
        if at(gx - 1, gy) == "~":
            _rr(img, ox, oy, 0, 0, 3, TILE, C.SAND_B)
            for yy in range(2, TILE, 6):
                _pp(img, ox, oy, 1, yy, C.CREAM)
        if at(gx + 1, gy) == "~":
            _rr(img, ox, oy, TILE - 3, 0, 3, TILE, C.SAND_B)
            for yy in range(4, TILE, 6):
                _pp(img, ox, oy, TILE - 2, yy, C.CREAM)
        if at(gx, gy - 1) == "~":
            _rr(img, ox, oy, 0, 0, TILE, 3, C.SAND_B)
            for xx in range(3, TILE, 6):
                _pp(img, ox, oy, xx, 1, C.CREAM)
        if at(gx, gy + 1) == "~":
            _rr(img, ox, oy, 0, TILE - 3, TILE, 3, C.SAND_B)
            for xx in range(5, TILE, 6):
                _pp(img, ox, oy, xx, TILE - 2, C.CREAM)
    if ch == "f":
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if at(gx + dx, gy + dy) in "f":
                continue
            for _ in range(4):
                if dx == 1:
                    fx, fy = TILE - rng.randint(1, 4), rng.randint(1, TILE - 3)
                elif dx == -1:
                    fx, fy = rng.randint(0, 3), rng.randint(1, TILE - 3)
                elif dy == 1:
                    fx, fy = rng.randint(1, TILE - 3), TILE - rng.randint(1, 4)
                else:
                    fx, fy = rng.randint(1, TILE - 3), rng.randint(0, 3)
                _rr(img, ox, oy, fx, fy, 2, 1, C.FOREST_C)
        for _ in range(4):
            fx, fy = rng.randint(2, TILE - 3), rng.randint(2, TILE - 3)
            _pp(img, ox, oy, fx, fy, C.FOREST_B)
            _pp(img, ox, oy, fx + 1, fy, C.FOREST_C)



# ---------------------------------------------------------------------------
# Seamless pixel-art ground and neighbour-aware autotile overlays
# ---------------------------------------------------------------------------
_PAL_CACHE = {}
_GEOM_CACHE = {}
_OVERLAY_CACHE = {}


def _sh(c, f):
    return (max(0, min(255, int(c[0] * f))), max(0, min(255, int(c[1] * f))),
            max(0, min(255, int(c[2] * f))), 255)


def _pal(ch):
    pal = _PAL_CACHE.get(ch)
    if pal is not None:
        return pal
    C = base
    if ch == ".":
        b = C.GRASS_A
        pal = {"deep": _sh(b, 0.88), "dark": _sh(b, 0.925), "base": b,
               "soft": _sh(b, 1.035), "light": _sh(b, 1.075), "blade": _sh(b, 0.74),
               "outline": _sh(b, 0.64)}
    elif ch == ",":
        b = C.SAND_A
        pal = {"deep": _sh(b, 0.90), "dark": _sh(b, 0.95), "base": b,
               "soft": _sh(b, 1.035), "light": _sh(C.SAND_B, 0.99), "blade": _sh(C.SAND_C, 0.9),
               "outline": _sh(C.SAND_C, 0.72)}
    elif ch == "f":
        b = C.FOREST_A
        pal = {"deep": _sh(b, 0.86), "dark": _sh(b, 0.92), "base": b,
               "soft": _sh(b, 1.07), "light": _sh(b, 1.14), "blade": _sh(C.FOREST_C, 0.76),
               "outline": _sh(C.FOREST_C, 0.68)}
    else:
        b = C.ROCK_A
        pal = {"deep": _sh(b, 0.88), "dark": _sh(b, 0.93), "base": b,
               "soft": _sh(b, 1.045), "light": _sh(b, 1.085), "blade": _sh(b, 0.82),
               "hi": _sh(C.ROCK_B, 1.02), "outline": _sh(C.ROCK_C, 0.86),
               "cliff_light": C.ROCK_B, "cliff_mid": C.ROCK_A,
               "cliff_dark": _sh(C.ROCK_C, 0.92), "cliff_seam": _sh(C.ROCK_C, 0.74),
               "cliff_outline": _sh(C.ROCK_C, 0.64)}
    _PAL_CACHE[ch] = pal
    return pal


def _thash(x, y, salt=0):
    n = (x * 374761393 + y * 668265263 + salt * 1442695041) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
    return (n ^ (n >> 16)) & 0xffffffff


def _value_noise(wx, wy, cell, seed):
    gx = wx / float(cell)
    gy = wy / float(cell)
    x0 = int(math.floor(gx))
    y0 = int(math.floor(gy))
    fx = gx - x0
    fy = gy - y0
    fx = fx * fx * (3.0 - 2.0 * fx)
    fy = fy * fy * (3.0 - 2.0 * fy)
    v00 = _thash(x0, y0, seed) / 4294967295.0
    v10 = _thash(x0 + 1, y0, seed) / 4294967295.0
    v01 = _thash(x0, y0 + 1, seed) / 4294967295.0
    v11 = _thash(x0 + 1, y0 + 1, seed) / 4294967295.0
    top = v00 + (v10 - v00) * fx
    bot = v01 + (v11 - v01) * fx
    return top + (bot - top) * fy


def _ground_params(ch):
    if ch == ".":
        return 15, 26, 5, 7
    if ch == ",":
        return 16, 31, 5, 11
    if ch == "f":
        return 17, 37, 5, 19
    return 14, 43, 4, 23


def _ground_noise(ch, sx, sy, seed):
    cell, salt, micro_cell, micro_salt = _ground_params(ch)
    if ch == "#":
        n = _value_noise(sx * 0.85, sy * 1.6, cell, seed + salt) * 0.58 + \
            _value_noise(sx, sy, micro_cell, seed + micro_salt) * 0.42
    else:
        n = _value_noise(sx, sy, cell, seed + salt) * 0.56 + \
            _value_noise(sx, sy, micro_cell, seed + micro_salt) * 0.44
    # Quantized ordered dither keeps the palette bands soft without looking noisy.
    bayer = (0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5)
    bx = int(sx) >> 1
    by = int(sy) >> 1
    n += (bayer[(by & 3) * 4 + (bx & 3)] / 15.0 - 0.5) * 0.06
    return n


def _ground_tone_index(n):
    if n < 0.27:
        return 0
    if n < 0.41:
        return 1
    if n < 0.69:
        return 2
    if n < 0.87:
        return 3
    return 4


def _ground_tone_at(ch, wx, wy, seed):
    bx = wx & ~1
    by = wy & ~1
    n = _ground_noise(ch, bx + 1, by + 1, seed)
    pal = _pal(ch)
    tones = (pal["deep"], pal["dark"], pal["base"], pal["soft"], pal["light"])
    return tones[_ground_tone_index(n)]


def _next_rand(state):
    state = (state * 1664525 + 1013904223) & 0xffffffff
    return state, state


def _draw_ground_tile(img, ch, ox, oy, gx, gy, map_seed):
    """Draws one seamless 32x32 pixel-art ground tile before edge overlays."""
    pal = _pal(ch)
    tones = (pal["deep"], pal["dark"], pal["base"], pal["soft"], pal["light"])
    px = img.px
    for by in range(0, TILE, 2):
        wy = gy * TILE + by + 1
        rows = (px[oy + by], px[oy + by + 1])
        for bx in range(0, TILE, 2):
            wx = gx * TILE + bx + 1
            n = _ground_noise(ch, wx, wy, map_seed)
            c = tones[_ground_tone_index(n)]
            rows[0][ox + bx] = c
            rows[0][ox + bx + 1] = c
            rows[1][ox + bx] = c
            rows[1][ox + bx + 1] = c

    state = _thash(gx, gy, map_seed + 211) or 1
    if ch == ".":
        motes = 1 + (state % 2)
        for _ in range(motes):
            state, r = _next_rand(state)
            x = 3 + r % 26
            y = 6 + (r >> 8) % 21
            state, r = _next_rand(state)
            if r & 1:
                img.set(ox + x, oy + y, pal["blade"])
                img.set(ox + x, oy + y - 1, pal["dark"])
                img.set(ox + x, oy + y - 2, pal["soft"])
                img.set(ox + x - 1, oy + y - 1, pal["dark"])
                img.set(ox + x + 1, oy + y - 1, pal["dark"])
                img.set(ox + x + 2, oy + y - 2, pal["soft"])
            else:
                img.set(ox + x, oy + y, pal["blade"])
                img.set(ox + x, oy + y + 1, pal["blade"])
                img.set(ox + x, oy + y - 1, pal["dark"])
                img.set(ox + x - 1, oy + y, pal["dark"])
                img.set(ox + x + 1, oy + y, pal["soft"])
        if (state & 7) == 0:
            state, r = _next_rand(state)
            fx = 4 + r % 23
            fy = 7 + (r >> 8) % 19
            flower = ((224, 217, 168, 255), (217, 196, 106, 255), (185, 166, 201, 255))[(state >> 5) % 3]
            img.set(ox + fx, oy + fy + 1, pal["dark"])
            img.set(ox + fx, oy + fy, pal["soft"])
            img.set(ox + fx, oy + fy - 1, flower)
            img.set(ox + fx - 1, oy + fy - 1, flower)
            img.set(ox + fx + 1, oy + fy, flower)
            img.set(ox + fx, oy + fy - 2, _sh(flower, 1.12))
    elif ch == ",":
        for _ in range(2):
            state, r = _next_rand(state)
            y = 7 + r % 18
            x = 4 + (r >> 8) % 13
            length = 6 + (r >> 16) % 6
            for i in range(length):
                if (i * 5 + state) % 11 == 0:
                    continue
                yy = y + (1 if (i > length * 0.45 and i < length * 0.8) else 0)
                xx = x + i
                if yy >= TILE or xx >= TILE - 1:
                    break
                img.set(ox + xx, oy + yy, pal["light"] if i % 3 else pal["soft"])
                if i in (1, 2):
                    img.set(ox + xx, oy + yy - 1, pal["soft"])
                elif (i + state) % 5 == 0:
                    img.set(ox + xx, oy + yy + 1, pal["dark"])
        if (state & 7) == 0:
            state, r = _next_rand(state)
            sx = 5 + r % 20
            sy = 6 + (r >> 8) % 19
            sw = 2 + (r >> 16) % 2
            img.rect(ox + sx + 1, oy + sy + 2, sw, 1, pal["deep"])
            img.rect(ox + sx, oy + sy + 1, sw, 1, pal["dark"])
            img.set(ox + sx, oy + sy, pal["soft"])
            img.set(ox + sx + 1, oy + sy, pal["light"])
        elif (state & 31) == 5:
            state, r = _next_rand(state)
            x0 = 6 + r % 14
            y0 = 9 + (r >> 8) % 13
            for i in range(5):
                img.set(ox + x0 + i, oy + y0 + (1 if i in (2, 3) else 0), pal["dark"])
                if i in (1, 4):
                    img.set(ox + x0 + i, oy + y0 + 1 + (1 if i in (2, 3) else 0), pal["soft"])
    elif ch == "f":
        for k in range(3):
            state, r = _next_rand(state)
            x = 3 + r % 25
            y = 5 + (r >> 8) % 22
            c = pal["soft"] if k != 1 else pal["light"]
            img.set(ox + x, oy + y, c)
            img.set(ox + x + 1, oy + y, pal["soft"])
            img.set(ox + x, oy + y + 1, pal["dark"])
            if (r >> 16) & 1:
                img.set(ox + x + 1, oy + y + 1, pal["base"])
        if (state & 1) == 0:
            state, r = _next_rand(state)
            fx = 4 + r % 20
            fy = 8 + (r >> 8) % 16
            for i in range(5):
                img.set(ox + fx + i, oy + fy - (i // 2), pal["dark"])
                img.set(ox + fx + i + 1, oy + fy - (i // 2) - 1, pal["light"] if i % 2 == 0 else pal["soft"])
        if (state & 15) == 3:
            mx, my = ox + 10 + (state >> 5) % 12, oy + 22 + (state >> 11) % 4
            img.rect(mx, my, 2, 3, (216, 205, 174, 255))
            img.rect(mx - 1, my - 1, 4, 2, (164, 71, 58, 255))
            img.set(mx, my - 1, (232, 222, 196, 255))
    else:  # rock plateau details
        for k in range(2):
            state, r = _next_rand(state)
            x = 4 + r % 20
            y = 5 + (r >> 8) % 20
            length = 4 + (r >> 16) % 4
            dx = 1 if (r >> 24) & 1 else -1
            for i in range(length):
                xx = x + i * dx
                yy = y + i // 3
                img.set(ox + xx, oy + yy, pal["blade"])
                if i in (1, 2):
                    img.set(ox + xx, oy + yy - 1, pal["soft"])
        state, r = _next_rand(state)
        if r % 3 == 0:
            sx = 4 + (r >> 8) % 20
            sy = 6 + (r >> 16) % 20
            for i in range(6):
                img.set(ox + sx + i, oy + sy, pal["dark"] if i & 1 else pal["base"])
                img.set(ox + sx + i, oy + sy - 1, pal["light"] if i in (1, 4) else pal["soft"])
        if (state & 7) == 1:
            mx = 6 + (state >> 4) % 19
            my = 6 + (state >> 10) % 19
            moss = ((91, 104, 68, 255), (106, 119, 78, 255))
            img.set(ox + mx, oy + my, moss[0])
            img.set(ox + mx + 1, oy + my, moss[1])
            img.set(ox + mx, oy + my + 1, moss[0])
            img.set(ox + mx + 2, oy + my + 1, moss[0])


def _neighbor(tiles, gx, gy, dx, dy, default):
    h, w = len(tiles), len(tiles[0])
    nx, ny = gx + dx, gy + dy
    if nx < 0 or ny < 0 or nx >= w or ny >= h:
        return default
    return tiles[ny][nx]


_BITS = ((1, 0, -1), (2, 1, -1), (4, 1, 0), (8, 1, 1),
         (16, 0, 1), (32, -1, 1), (64, -1, 0), (128, -1, -1))


def _neighbor_mask(tiles, gx, gy, ch, predicate):
    mask = 0
    for bit, dx, dy in _BITS:
        if predicate(_neighbor(tiles, gx, gy, dx, dy, ch)):
            mask |= bit
    return mask


def _blend_pixel(img, x, y, color):
    r, g, b, a = color
    if a >= 250:
        img.px[y][x] = (r, g, b, 255)
        return
    dr, dg, db, _ = img.px[y][x]
    f = a / 255.0
    img.px[y][x] = (int(dr + (r - dr) * f), int(dg + (g - dg) * f), int(db + (b - db) * f), 255)


def _cardinal_distance(cx, cy, mask):
    d = 99.0
    if mask & 1:
        d = min(d, cy)
    if mask & 4:
        d = min(d, 32.0 - cx)
    if mask & 16:
        d = min(d, 32.0 - cy)
    if mask & 64:
        d = min(d, cx)
    return d


def _corner_local(px, py, name):
    cx = px + 0.5
    cy = py + 0.5
    if name == "NW":
        return cx, cy
    if name == "NE":
        return 32.0 - cx, cy
    if name == "SW":
        return cx, 32.0 - cy
    return 32.0 - cx, 32.0 - cy


def _corner_cuts(mask, radius_adj=8.0, radius_diag=5.0):
    cuts = []
    for a, b, name in ((1, 64, "NW"), (1, 4, "NE"), (16, 64, "SW"), (16, 4, "SE")):
        if mask & a and mask & b:
            cuts.append((name, radius_adj))
    for bit, a, b, name in ((128, 1, 64, "NW"), (2, 1, 4, "NE"),
                            (32, 16, 64, "SW"), (8, 16, 4, "SE")):
        if (mask & bit) and not (mask & a) and not (mask & b):
            if not any(n == name for n, _ in cuts):
                cuts.append((name, radius_diag))
    return tuple(cuts)


def _blend_field(mask):
    key = ("blend", mask)
    arr = _GEOM_CACHE.get(key)
    if arr is not None:
        return arr
    band = 3.1
    bulge = 4.8
    out = [0.0] * (TILE * TILE)
    pairs = ((1, 64, "NW"), (1, 4, "NE"), (16, 64, "SW"), (16, 4, "SE"))
    diags = ((128, 1, 64, "NW"), (2, 1, 4, "NE"), (32, 16, 64, "SW"), (8, 16, 4, "SE"))
    i = 0
    for py in range(TILE):
        cy = py + 0.5
        for px in range(TILE):
            cx = px + 0.5
            v = band - _cardinal_distance(cx, cy, mask)
            for a, b, name in pairs:
                if (mask & a) and (mask & b):
                    u, w = _corner_local(px, py, name)
                    if name in ("NW", "SW"):
                        u = max(0.0, u - band)
                    else:
                        u = max(0.0, (32.0 - band) - (px + 0.5)) if name in ("NE", "SE") else 0.0
                    if name in ("NW", "NE"):
                        w = max(0.0, w - band)
                    else:
                        w = max(0.0, (32.0 - band) - (py + 0.5))
                    dd = math.hypot(u, w)
                    if bulge - dd > v:
                        v = bulge - dd
            for bit, a, b, name in diags:
                if (mask & bit) and not (mask & a) and not (mask & b):
                    if name == "NW":
                        dd = math.hypot(cx, cy)
                    elif name == "NE":
                        dd = math.hypot(32.0 - cx, cy)
                    elif name == "SW":
                        dd = math.hypot(cx, 32.0 - cy)
                    else:
                        dd = math.hypot(32.0 - cx, 32.0 - cy)
                    if 4.6 - dd > v:
                        v = 4.6 - dd
            out[i] = v
            i += 1
    _GEOM_CACHE[key] = out
    return out


_CORNER_PAIRS = ((1, 64, "NW", -1, -1), (1, 4, "NE", 1, -1),
                 (16, 64, "SW", -1, 1), (16, 4, "SE", 1, 1))


def _apply_land_corners(img, ox, oy, tiles, gx, gy, ch, map_seed):
    own = _RANK[ch]
    if own <= 1:
        return
    radius = 7.0
    lower_pairs = []
    for _, _, name, dx, dy in _CORNER_PAIRS:
        # Resolve both adjacent cardinal neighbours explicitly.
        if name in ("NW", "SW"):
            n1 = _neighbor(tiles, gx, gy, -1, 0, ch)
        else:
            n1 = _neighbor(tiles, gx, gy, 1, 0, ch)
        if name in ("NW", "NE"):
            n2 = _neighbor(tiles, gx, gy, 0, -1, ch)
        else:
            n2 = _neighbor(tiles, gx, gy, 0, 1, ch)
        if _RANK.get(n1, 0) < own and _RANK.get(n2, 0) < own:
            diag = _neighbor(tiles, gx, gy, dx, dy, ch)
            cands = [n1, n2]
            if _RANK.get(diag, 0) < own and diag in ".,f":
                cands.append(diag)
            cands = [c for c in cands if c in ".,f" and _RANK.get(c, 0) < own]
            if not cands:
                continue
            fill = max(cands, key=lambda c: _RANK[c])
            lower_pairs.append((name, fill))
    if not lower_pairs:
        return
    px_rows = img.px
    for py in range(TILE):
        row = px_rows[oy + py]
        for px in range(TILE):
            for name, fill in lower_pairs:
                u, v = _corner_local(px, py, name)
                if u >= radius or v >= radius:
                    continue
                edge = math.hypot(u - radius, v - radius) - radius
                if edge <= -2.1:
                    continue
                wx = gx * TILE + px
                wy = gy * TILE + py
                wob = ((_thash(wx >> 1, wy >> 1, map_seed + 227) & 255) / 255.0 - 0.5) * 1.8
                e = edge + wob
                if e <= -1.9:
                    continue
                if e > 0.8:
                    paint = True
                elif e > -0.9:
                    paint = ((_thash(wx, wy, map_seed + 229) & 255) / 255.0) < 0.64
                else:
                    paint = ((_thash(wx, wy, map_seed + 229) & 255) / 255.0) < 0.26
                if paint:
                    row[ox + px] = _ground_tone_at(fill, wx, wy, map_seed)
                break


def _apply_land_blends(img, ox, oy, tiles, gx, gy, ch, map_seed):
    if ch == "f":
        return
    for nbr in ((".", "f") if ch == "," else ("f",)):
        mask = _neighbor_mask(tiles, gx, gy, ch, lambda n, nbr=nbr: n == nbr)
        if not mask:
            continue
        field = _blend_field(mask)
        pal = _pal(nbr)
        px_rows = img.px
        i = 0
        for py in range(TILE):
            row = px_rows[oy + py]
            for px in range(TILE):
                v = field[i]
                i += 1
                if v <= -3.3:
                    continue
                wx = gx * TILE + px
                wy = gy * TILE + py
                wob = ((_thash(wx >> 1, wy >> 1, map_seed + 53) & 255) / 255.0 - 0.5) * 1.8
                g = v + wob
                if g <= -2.0:
                    continue
                if g > 0.5:
                    pass
                elif g > -0.9:
                    if ((_thash(wx, wy, map_seed + 71) & 255) / 255.0) > 0.56:
                        continue
                else:
                    if ((_thash(wx, wy, map_seed + 71) & 255) / 255.0) > 0.2:
                        continue
                h = _thash(wx >> 1, wy >> 1, map_seed + 97) % 10
                if h < 7:
                    c = pal["base"]
                elif h < 9:
                    c = pal["soft"]
                else:
                    c = pal["dark"]
                row[ox + px] = c


def _apply_shore_on_land(img, ox, oy, tiles, gx, gy, ch, map_seed):
    wmask = _neighbor_mask(tiles, gx, gy, ch, lambda n: n == "~")
    if not wmask:
        return
    cuts = _OVERLAY_CACHE.get(("cuts", wmask))
    if cuts is None:
        cuts = _corner_cuts(wmask, 8.0, 5.0)
        _OVERLAY_CACHE[("cuts", wmask)] = cuts
    card = wmask & 0x55
    pal = _pal(ch)
    C = base
    wet_dark = (138, 120, 84, 255)
    wet_mid = (158, 139, 99, 255)
    px_rows = img.px
    for py in range(TILE):
        row = px_rows[oy + py]
        for px in range(TILE):
            wx = gx * TILE + px
            wy = gy * TILE + py
            cut_done = False
            for name, radius in cuts:
                u, v = _corner_local(px, py, name)
                if u < radius and v < radius and (u - radius) ** 2 + (v - radius) ** 2 > radius * radius:
                    dc = math.hypot(u - radius, v - radius)
                    edge = dc - radius
                    if edge <= 0.95:
                        c = (232, 241, 236, 255) if ((wx * 3 + wy * 5) % 9) < 5 else (176, 214, 220, 255)
                    elif edge <= 2.3:
                        c = (111, 165, 188, 255) if ((wx + wy) & 1) == 0 else (138, 190, 202, 255)
                    elif edge <= 3.9:
                        c = (70, 130, 155, 255) if ((wx + wy * 2) % 3) else (92, 156, 178, 255)
                    else:
                        c = C.WATER_A if ((wx + wy) % 5) else C.WATER_B
                    row[ox + px] = c
                    cut_done = True
                    break
            if cut_done or card == 0:
                continue
            cx = px + 0.5
            cy = py + 0.5
            d = _cardinal_distance(cx, cy, card)
            wob = ((_thash(wx >> 1, wy >> 1, map_seed + 131) & 255) / 255.0 - 0.5) * 1.9
            t = d + wob
            if ch == ",":
                if t <= 1.15:
                    row[ox + px] = wet_dark
                elif t <= 2.6:
                    if ((_thash(wx, wy, map_seed + 137) & 255) / 255.0) < 0.72:
                        row[ox + px] = wet_mid
                elif t <= 4.2:
                    if ((_thash(wx, wy, map_seed + 139) & 255) / 255.0) < 0.28:
                        row[ox + px] = wet_mid
            else:
                if t <= 1.25:
                    row[ox + px] = wet_dark
                elif t <= 2.6:
                    if ((_thash(wx, wy, map_seed + 137) & 255) / 255.0) < 0.82:
                        row[ox + px] = wet_mid if ((wx + wy) & 1) else C.SAND_C
                elif t <= 4.3:
                    if ((_thash(wx, wy, map_seed + 139) & 255) / 255.0) < 0.55:
                        row[ox + px] = C.SAND_A if ((wx >> 1) + wy) & 1 else C.SAND_C
                elif t <= 5.8:
                    if ((_thash(wx, wy, map_seed + 141) & 255) / 255.0) < 0.22:
                        row[ox + px] = C.SAND_C


def _water_field(lm):
    key = ("water", lm)
    arr = _GEOM_CACHE.get(key)
    if arr is not None:
        return arr
    land_cells = []
    for bit, dx, dy in _BITS:
        if lm & bit:
            land_cells.append((dx, dy))
    out = [-99.0] * (TILE * TILE)
    if land_cells:
        i = 0
        for py in range(TILE):
            cy = py + 0.5
            for px in range(TILE):
                cx = px + 0.5
                best = 99.0
                for dx, dy in land_cells:
                    if dx == 0:
                        ddx = 0.0
                    elif dx > 0:
                        ddx = 32.0 - cx
                    else:
                        ddx = cx
                    if dy == 0:
                        ddy = 0.0
                    elif dy > 0:
                        ddy = 32.0 - cy
                    else:
                        ddy = cy
                    dd = math.hypot(ddx, ddy)
                    if dd < best:
                        best = dd
                out[i] = 9.2 - best
                i += 1
    _GEOM_CACHE[key] = out
    return out


def _apply_water_shore(img, ox, oy, tiles, gx, gy, map_seed):
    lm = _neighbor_mask(tiles, gx, gy, "~", lambda n: n != "~")
    if not lm:
        return
    field = _water_field(lm)
    px_rows = img.px
    foam_a = (222, 236, 233)
    foam_b = (177, 212, 218)
    shallow_l = (117, 178, 195)
    shallow_m = (80, 143, 166)
    shallow_d = (60, 116, 141)
    i = 0
    for py in range(TILE):
        row = px_rows[oy + py]
        for px in range(TILE):
            v = field[i]
            i += 1
            if v <= -1.0:
                continue
            wx = gx * TILE + px
            wy = gy * TILE + py
            wob = ((_thash(wx >> 1, wy >> 1, map_seed + 157) & 255) / 255.0 - 0.5) * 2.2
            g = v + wob
            if g <= 0.1:
                continue
            h = _thash(wx, wy, map_seed + 163) & 255
            if g > 7.3:
                c = foam_a if h < 135 else foam_b
                _blend_pixel(img, ox + px, oy + py, (c[0], c[1], c[2], 225 if h < 135 else 185))
            elif g > 4.8:
                if h < 140:
                    c = shallow_l
                else:
                    c = (147, 201, 212)
                _blend_pixel(img, ox + px, oy + py, (c[0], c[1], c[2], 205))
            elif g > 1.8:
                if (h & 3) == 0:
                    c = shallow_m
                else:
                    c = shallow_l
                _blend_pixel(img, ox + px, oy + py, (c[0], c[1], c[2], 195))
            elif h < 45:
                _blend_pixel(img, ox + px, oy + py, (shallow_d[0], shallow_d[1], shallow_d[2], 145))


def _rock_edge_data(mask):
    key = ("rockedge", mask)
    data = _GEOM_CACHE.get(key)
    if data is not None:
        return data
    cuts = _corner_cuts(mask, 9.0, 5.0)
    shape = [True] * (TILE * TILE)
    for py in range(TILE):
        for px in range(TILE):
            for name, radius in cuts:
                u, v = _corner_local(px, py, name)
                if u < radius and v < radius and (u - radius) ** 2 + (v - radius) ** 2 > radius * radius:
                    shape[py * TILE + px] = False
                    break

    def outside(nx, ny):
        if nx < 0:
            return bool(mask & 64)
        if nx >= TILE:
            return bool(mask & 4)
        if ny < 0:
            return bool(mask & 1)
        if ny >= TILE:
            return bool(mask & 16)
        return not shape[ny * TILE + nx]

    level = [0] * (TILE * TILE)
    lit = [False] * (TILE * TILE)
    near_open = [False] * (TILE * TILE)
    for py in range(TILE):
        for px in range(TILE):
            idx = py * TILE + px
            if not shape[idx]:
                continue
            touches = False
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    if dx or dy:
                        if outside(px + dx, py + dy):
                            touches = True
                            break
                if touches:
                    break
            if touches:
                level[idx] = 1
    for py in range(TILE):
        for px in range(TILE):
            idx = py * TILE + px
            if not shape[idx]:
                continue
            lv = level[idx]
            if lv == 0:
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        if dx or dy:
                            nx, ny = px + dx, py + dy
                            if 0 <= nx < TILE and 0 <= ny < TILE and level[ny * TILE + nx] == 1:
                                lv = 2
                                break
                    if lv == 2:
                        break
            # Near-open info for rim lighting.
            best_lit = False
            for dy in (-2, -1, 0, 1, 2):
                for dx in (-2, -1, 0, 1, 2):
                    if dx == 0 and dy == 0:
                        continue
                    if outside(px + dx, py + dy):
                        near_open[idx] = True
                        if dy < 0 or dx < 0:
                            best_lit = True
            if lv:
                level[idx] = lv
            if best_lit:
                lit[idx] = True
    data = (tuple(shape), tuple(level), tuple(lit), tuple(near_open), cuts)
    _GEOM_CACHE[key] = data
    return data


def _open_kind_at_corner(tiles, gx, gy, px, py):
    left = px < 16
    top = py < 16
    dx = -1 if left else 1
    dy = -1 if top else 1
    cand = ((dx, dy), (dx, 0), (0, dy), (-dx, dy), (dx, -dy), (-dx, 0), (0, -dy))
    for ox2, oy2 in cand:
        n = _neighbor(tiles, gx, gy, ox2, oy2, "#")
        if n != "#":
            return n
    return "."


def _apply_rock_edges(img, ox, oy, tiles, gx, gy, ch, map_seed):
    mask = _neighbor_mask(tiles, gx, gy, ch, lambda n: n != "#")
    if not mask:
        return
    shape, level, lit, near_open, cuts = _rock_edge_data(mask)
    has_south = bool(mask & 16)
    pal = _pal("#")
    px_rows = img.px
    for py in range(TILE):
        row = px_rows[oy + py]
        for px in range(TILE):
            idx = py * TILE + px
            wx = gx * TILE + px
            wy = gy * TILE + py
            if not shape[idx]:
                kind = _open_kind_at_corner(tiles, gx, gy, px, py)
                if kind == "~":
                    c = base.WATER_A if ((wx + wy) % 5) else base.WATER_B
                else:
                    c = _ground_tone_at(kind, wx, wy, map_seed)
                    # Contact shadow where the rounded rock silhouette meets the ground.
                    contact = False
                    for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                        nx, ny = px + dx, py + dy
                        if 0 <= nx < TILE and 0 <= ny < TILE and shape[ny * TILE + nx]:
                            contact = True
                            break
                    if contact:
                        c = _sh(c, 0.74)
                row[ox + px] = c
                continue
            if has_south:
                col_hash = _thash(wx >> 1, gy, map_seed + 173) & 255
                top = 23 + (1 if col_hash % 5 == 0 else 0) - (1 if col_hash % 19 == 0 else 0)
                if py >= top:
                    if py <= top:
                        c = pal["hi"] if ((wx >> 1) + py) % 3 else pal["cliff_light"]
                    elif py <= top + 1:
                        c = pal["cliff_light"] if ((wx + py) & 1) else pal["soft"]
                    elif py >= 31:
                        c = pal["cliff_outline"]
                    elif py >= 30:
                        c = pal["cliff_seam"]
                    else:
                        seam = (_thash(wx >> 1, gy * 2, map_seed + 179) % 8) == 0
                        if seam:
                            c = pal["cliff_seam"] if py >= top + 3 else pal["cliff_dark"]
                        else:
                            grad = (py - top) / float(max(1, 31 - top))
                            if grad > 0.74:
                                c = pal["cliff_dark"] if ((wx >> 1) + py) & 1 else pal["cliff_mid"]
                            elif grad > 0.42:
                                c = pal["cliff_mid"] if ((wx >> 1) + py) & 1 else pal["soft"]
                            else:
                                c = pal["soft"] if ((wx + py) & 1) else pal["cliff_mid"]
                            if (_thash(wx >> 1, gy * 3, map_seed + 181) & 15) == 0:
                                c = pal["cliff_light"]
                    row[ox + px] = c
                    continue
            lv = level[idx]
            if lv == 1:
                row[ox + px] = pal["outline"]
            elif lv == 2:
                row[ox + px] = pal["hi"] if lit[idx] else pal["soft"]
            elif lv == 3 and near_open[idx]:
                row[ox + px] = pal["soft"] if lit[idx] else pal["base"]


def _apply_rock_shadows(img, ox, oy, tiles, gx, gy, ch, map_seed):
    rmask = _neighbor_mask(tiles, gx, gy, ch, lambda n: n == "#")
    if not rmask:
        return
    px_rows = img.px
    if rmask & 1:
        for px in range(TILE):
            wx = gx * TILE + px
            depth = 6 + (_thash(wx >> 1, gy, map_seed + 191) % 3) - 1
            for py in range(depth + 1):
                frac = 1.0 - py / float(depth + 1)
                alpha = int(105 * frac)
                if alpha <= 4:
                    continue
                h = _thash(wx, gy * TILE + py, map_seed + 193) & 255
                a = int(alpha * (0.65 + 0.55 * (h / 255.0)))
                _blend_pixel(img, ox + px, oy + py, (24, 21, 17, a))
    if rmask & 64:
        for py in range(TILE):
            wy = gy * TILE + py
            depth = 4 + (_thash(gx, wy >> 1, map_seed + 197) % 2)
            for px in range(depth + 1):
                frac = 1.0 - px / float(depth + 1)
                alpha = int(70 * frac)
                if alpha <= 4:
                    continue
                h = _thash(gx * TILE + px, wy, map_seed + 199) & 255
                a = int(alpha * (0.65 + 0.5 * (h / 255.0)))
                _blend_pixel(img, ox + px, oy + py, (24, 21, 17, a))
    if (rmask & 128) and not (rmask & 1) and not (rmask & 64):
        for py in range(7):
            for px in range(7):
                dist = math.hypot(px + 0.5, py + 0.5)
                if dist < 6.4:
                    a = int(70 * (1.0 - dist / 6.4))
                    if a > 4:
                        _blend_pixel(img, ox + px, oy + py, (24, 21, 17, a))
    # Scattered scree pebbles near the cliff base.
    if rmask & (1 | 2 | 128):
        state = _thash(gx, gy, map_seed + 223) or 1
        state, r = _next_rand(state)
        count = 1 + (r & 1)
        rock_stone = (141, 134, 121, 255)
        rock_hi = (174, 166, 150, 255)
        rock_dark = (89, 82, 70, 255)
        for k in range(count):
            state, r = _next_rand(state)
            sx = 3 + r % 24
            sy = 8 + (r >> 8) % 12
            w = 2 + (r >> 16) % 2
            img.set(ox + sx + 1, oy + sy + 2, rock_dark)
            img.set(ox + sx + w, oy + sy + 2, rock_dark)
            img.rect(ox + sx, oy + sy + 1, w, 1, rock_stone)
            img.set(ox + sx, oy + sy, rock_hi)
            img.set(ox + sx + 1, oy + sy, rock_stone)
            if (r >> 20) & 1:
                img.set(ox + sx + w + 1, oy + sy + 2, rock_stone)
                img.set(ox + sx + w + 1, oy + sy + 3, rock_dark)


def _draw_ground_tile_or_water(img, ch, ox, oy, gx, gy, map_seed):
    if ch == "~":
        return
    _draw_ground_tile(img, ch, ox, oy, gx, gy, map_seed)


def draw_ground_tile(img, ch, ox, oy, gx, gy, map_seed):
    """Draws a seamless 32x32 pixel-art ground tile (water keeps the legacy sea)."""
    if ch == "~":
        return
    _draw_ground_tile(img, ch, ox, oy, gx, gy, map_seed)


_RANK = {".": 2, ",": 1, "f": 3, "#": 4, "~": 0}


def draw_autotile_overlay(img, ox, oy, tiles, gx, gy, ch, map_seed):
    """Applies rounded corners, soft land blends, shorelines, cliffs and shadows."""
    if ch == "~":
        _apply_water_shore(img, ox, oy, tiles, gx, gy, map_seed)
        return
    if ch == "#":
        _apply_rock_edges(img, ox, oy, tiles, gx, gy, ch, map_seed)
        return
    _apply_land_corners(img, ox, oy, tiles, gx, gy, ch, map_seed)
    _apply_land_blends(img, ox, oy, tiles, gx, gy, ch, map_seed)
    _apply_shore_on_land(img, ox, oy, tiles, gx, gy, ch, map_seed)
    _apply_rock_shadows(img, ox, oy, tiles, gx, gy, ch, map_seed)


def advance_legacy_transition_rng(tiles, gx, gy, rng):
    """Consumes the same RNG calls as the legacy draw_transition without drawing it.

    Keeping the stream identical preserves the original sea wave placement and
    decoration choices while the new autotile renderer replaces the visible edges.
    """
    h, w = len(tiles), len(tiles[0])

    def at(x, y):
        if 0 <= x < w and 0 <= y < h:
            return tiles[y][x]
        return "#"

    if at(gx, gy) != "f":
        return
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        if at(gx + dx, gy + dy) in "f":
            continue
        for _ in range(4):
            if dx == 1:
                rng.randint(1, 4)
                rng.randint(1, TILE - 3)
            elif dx == -1:
                rng.randint(0, 3)
                rng.randint(1, TILE - 3)
            elif dy == 1:
                rng.randint(1, TILE - 3)
                rng.randint(1, 4)
            else:
                rng.randint(1, TILE - 3)
                rng.randint(0, 3)
    for _ in range(4):
        rng.randint(1, TILE - 3)
        rng.randint(1, TILE - 3)


def reserved_cells(mission):
    cells = set()
    for building in mission.get("initialBuildings", []):
        bw, bh = BUILDING_SIZES.get(building.get("def"), (2, 2))
        col, row = building["col"], building["row"]
        for y in range(row - 1, row + bh + 1):
            for x in range(col - 1, col + bw + 1):
                cells.add((x, y))
    for unit in mission.get("initialUnits", []):
        cx, cy = int(math.floor(unit["x"])), int(math.floor(unit["y"]))
        for y in range(cy - 1, cy + 2):
            for x in range(cx - 1, cx + 2):
                cells.add((x, y))
    for node in mission.get("nodes", []):
        col, row = node["col"], node["row"]
        for y in range(row - 1, row + 2):
            for x in range(col - 1, col + 2):
                cells.add((x, y))
    w = mission["map"]["width"]
    h = mission["map"]["height"]
    cells |= map_layouts.reserved_for_skirmish(w, h)
    if mission.get("id") == "testing_grounds":
        for y in range(8, 31):
            for x in range(8, 37):
                cells.add((x, y))
        for col, row in map_layouts.testing_anchor_cells(w, h):
            for y in range(row - 2, row + 7):
                for x in range(col - 2, col + 7):
                    cells.add((x, y))
        for y in range(h):
            for x in range(w):
                if x < 6 or y < 6 or x >= w - 6 or y >= h - 6:
                    cells.add((x, y))
    return cells


def place_decorations(tiles, map_id, mission):
    """Chooses deterministic decoration cells and draws each landmark into the image."""
    h, w = len(tiles), len(tiles[0])
    theme = theme_for(map_id)
    reserved = reserved_cells(mission)
    candidates = []
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if tiles[y][x] in ".,f" and (x, y) not in reserved:
                candidates.append((x, y))
    rng = random.Random(sum((i + 1) * ord(c) for i, c in enumerate(map_id)) + 911)
    rng.shuffle(candidates)
    target = max(12, min(20, len(candidates) // 80))
    placements = []
    for x, y in candidates:
        if len(placements) >= target:
            break
        if any(abs(px - x) < 4 and abs(py - y) < 4 for px, py in placements):
            continue
        placements.append((x, y))

    result = []
    previous = None
    for x, y in placements:
        near_water = any(0 <= x + dx < w and 0 <= y + dy < h and tiles[y + dy][x + dx] == "~"
                         for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        if near_water:
            kinds = WATER_EDGE.get(theme, ["reeds"])
        elif tiles[y][x] == "f" and rng.random() < 0.3:
            kinds = ["mushrooms", "bush", "wildflowers"]
        else:
            kinds = THEME_DECOR.get(theme, ["bush"])
        choice = kinds[rng.randrange(len(kinds))]
        if choice == previous and len(kinds) > 1:
            choice = kinds[(kinds.index(choice) + 1) % len(kinds)]
        previous = choice
        result.append((x, y, choice))
    return result


def blend_dark_rect(img, x, y, w, h, alpha):
    """Darkens opaque pixels in place so terrain chunks stay fully opaque for indexed BMP."""
    factor = max(0.0, min(1.0, 1.0 - alpha))
    for yy in range(max(0, y), min(img.h, y + h)):
        for xx in range(max(0, x), min(img.w, x + w)):
            r, g, b, a = img.px[yy][xx]
            if a == 255:
                img.px[yy][xx] = (int(r * factor), int(g * factor), int(b * factor), 255)


def save_indexed_bmp(img, path):
    """Writes an opaque terrain chunk as an 8-bit paletted BMP (<=256 colours, 4x smaller)."""
    palette = {}
    rows = []
    pad = (4 - (img.w % 4)) % 4
    for y in range(img.h - 1, -1, -1):
        row = bytearray()
        for x in range(img.w):
            r, g, b, a = img.px[y][x]
            if a != 255:
                img.save_bmp(path)
                return
            key = (r, g, b)
            idx = palette.get(key)
            if idx is None:
                idx = len(palette)
                if idx >= 256:
                    img.save_bmp(path)
                    return
                palette[key] = idx
            row.append(idx)
        rows.append(bytes(row) + b"\x00" * pad)
    pixels = b"".join(rows)
    palette_bytes = bytearray(1024)
    for (r, g, b), idx in palette.items():
        palette_bytes[idx * 4:idx * 4 + 4] = bytes((b, g, r, 0))
    offset = 54 + 1024
    out = bytearray()
    out += b"BM" + struct.pack("<IHHI", offset + len(pixels), 0, 0, offset)
    out += struct.pack("<IiiHHIIiiII", 40, img.w, img.h, 1, 8, 0, len(pixels), 2835, 2835, 256, 0)
    out += palette_bytes
    out += pixels
    with open(path, "wb") as fh:
        fh.write(out)


def generate_layout(map_id, tiles, mission, decor):
    height = len(tiles)
    width = len(tiles[0])
    cols = (width + CHUNK - 1) // CHUNK
    rows = (height + CHUNK - 1) // CHUNK
    decor_at = {(x, y): kind for x, y, kind in decor}
    theme = theme_for(map_id)
    map_seed = sum((i + 1) * ord(c) for i, c in enumerate(map_id)) + 911
    for cr in range(rows):
        for cc in range(cols):
            img = base.Img(CHUNK * TILE, CHUNK * TILE)
            rng = random.Random(1000 + cr * 37 + cc * 101)
            for ty in range(CHUNK):
                for tx in range(CHUNK):
                    gx, gy = cc * CHUNK + tx, cr * CHUNK + ty
                    if 0 <= gx < width and 0 <= gy < height:
                        ch = tiles[gy][gx]
                        base.draw_tile(img, ch, tx * TILE, ty * TILE, gx, gy, rng)
                        advance_legacy_transition_rng(tiles, gx, gy, rng)
                        draw_ground_tile(img, ch, tx * TILE, ty * TILE, gx, gy, map_seed)
                        draw_autotile_overlay(img, tx * TILE, ty * TILE, tiles, gx, gy, ch, map_seed)
                        if (gx, gy) in decor_at:
                            draw_decoration(img, tx * TILE, ty * TILE, decor_at[(gx, gy)], theme, rng)
            save_indexed_bmp(img, os.path.join(OUT, f"chunk_{map_id}_r{cr}_c{cc}.bmp"))
    return cols, rows


def main():
    os.makedirs(OUT, exist_ok=True)
    seen = {}
    layouts = []
    for path in sorted(glob.glob(os.path.join(DATA, "mission_*.json"))):
        mission = json.load(open(path, encoding="utf-8"))
        map_def = mission["map"]
        tiles = map_def["tiles"]
        map_id = map_def.get("mapId", "mountain_pass")
        signature = "|".join(tiles)
        if map_id in seen:
            if seen[map_id] != signature:
                print("warning: layout id", map_id, "has differing tile data in", os.path.basename(path))
            continue
        seen[map_id] = signature
        layouts.append((map_id, tiles, mission))
    expected = set()
    for map_id, tiles, mission in layouts:
        decor = place_decorations(tiles, map_id, mission)
        cols, rows = generate_layout(map_id, tiles, mission, decor)
        theme = theme_for(map_id)
        print(f"  terrain {map_id}: {cols}x{rows} chunks ({len(tiles[0])}x{len(tiles)} tiles, {len(decor)} {theme} decorations)")
        for cr in range(rows):
            for cc in range(cols):
                expected.add(f"chunk_{map_id}_r{cr}_c{cc}.bmp")
    removed = 0
    for path in glob.glob(os.path.join(OUT, "chunk_*.bmp")):
        if os.path.basename(path) not in expected:
            os.remove(path)
            removed += 1
    print("terrain layouts generated:", len(layouts), "chunks:", len(expected), "stale removed:", removed)


if __name__ == "__main__":
    main()
