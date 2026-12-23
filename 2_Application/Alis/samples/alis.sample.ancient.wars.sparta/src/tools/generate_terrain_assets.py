#!/usr/bin/env python3
"""Generates pre-rendered 8x8-tile terrain chunks per distinct map layout.

Reads every Assets/Data/mission_*.json, deduplicates identical tile grids, enriches
the base tiles with shore/forest transitions and deterministic themed landmarks,
then writes Assets/Sprites/terrain/chunk_<mapId>_r<row>_c<col>.bmp (256x256, partial
edge chunks transparent outside the map bounds). Stale chunks from removed layouts
are deleted. Usage: python3 tools/generate_terrain_assets.py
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

ROOT = os.path.normpath(os.path.join(TOOLS, ".."))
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
    for cr in range(rows):
        for cc in range(cols):
            img = base.Img(CHUNK * TILE, CHUNK * TILE)
            rng = random.Random(1000 + cr * 37 + cc * 101)
            for ty in range(CHUNK):
                for tx in range(CHUNK):
                    gx, gy = cc * CHUNK + tx, cr * CHUNK + ty
                    if 0 <= gx < width and 0 <= gy < height:
                        base.draw_tile(img, tiles[gy][gx], tx * TILE, ty * TILE, gx, gy, rng)
                        draw_transition(img, tx * TILE, ty * TILE, tiles, gx, gy, rng)
                        if (gx, gy) in decor_at:
                            draw_decoration(img, tx * TILE, ty * TILE, decor_at[(gx, gy)], theme, rng)
            for ty in range(CHUNK):
                for tx in range(CHUNK):
                    gx, gy = cc * CHUNK + tx, cr * CHUNK + ty
                    if 0 <= gx < width and 0 <= gy < height and tiles[gy][gx] != "#" and gy > 0 and tiles[gy - 1][gx] == "#":
                        for i in range(5):
                            blend_dark_rect(img, tx * TILE + i, ty * TILE, TILE - i * 2, 1, 70 / 255.0)
                        blend_dark_rect(img, tx * TILE, ty * TILE + 4, TILE, 2, 35 / 255.0)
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
