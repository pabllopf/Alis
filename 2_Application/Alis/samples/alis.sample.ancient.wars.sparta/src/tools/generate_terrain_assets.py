#!/usr/bin/env python3
"""Generates pre-rendered 8x8-tile terrain chunks per distinct map layout.

Reads every Assets/Data/mission_*.json, deduplicates identical tile grids and writes
Assets/Sprites/terrain/chunk_<mapId>_r<row>_c<col>.bmp (256x256, partial edge chunks
transparent outside the map bounds). Usage: python3 tools/generate_terrain_assets.py
"""
import glob
import json
import os
import random
import sys

TOOLS = os.path.dirname(os.path.abspath(__file__))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)
import generate_assets as base

ROOT = os.path.normpath(os.path.join(TOOLS, ".."))
DATA = os.path.join(ROOT, "Assets", "Data")
OUT = os.path.join(ROOT, "Assets", "Sprites", "terrain")
TILE = 32
CHUNK = 8


def generate_layout(map_id, tiles):
    height = len(tiles)
    width = len(tiles[0])
    cols = (width + CHUNK - 1) // CHUNK
    rows = (height + CHUNK - 1) // CHUNK
    for cr in range(rows):
        for cc in range(cols):
            img = base.Img(CHUNK * TILE, CHUNK * TILE)
            rng = random.Random(1000 + cr * 37 + cc * 101)
            for ty in range(CHUNK):
                for tx in range(CHUNK):
                    gx, gy = cc * CHUNK + tx, cr * CHUNK + ty
                    if 0 <= gx < width and 0 <= gy < height:
                        base.draw_tile(img, tiles[gy][gx], tx * TILE, ty * TILE, gx, gy, rng)
            for ty in range(CHUNK):
                for tx in range(CHUNK):
                    gx, gy = cc * CHUNK + tx, cr * CHUNK + ty
                    if 0 <= gx < width and 0 <= gy < height and tiles[gy][gx] != "#" and gy > 0 and tiles[gy - 1][gx] == "#":
                        for i in range(5):
                            img.rect(tx * TILE + i, ty * TILE, TILE - i * 2, 1, (0, 0, 0, 70))
                        img.rect(tx * TILE, ty * TILE + 4, TILE, 2, (0, 0, 0, 35))
            img.save_bmp(os.path.join(OUT, f"chunk_{map_id}_r{cr}_c{cc}.bmp"))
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
        layouts.append((map_id, tiles))
    for map_id, tiles in layouts:
        cols, rows = generate_layout(map_id, tiles)
        print(f"  terrain {map_id}: {cols}x{rows} chunks ({len(tiles[0])}x{len(tiles)} tiles)")
    print("terrain layouts generated:", len(layouts))


if __name__ == "__main__":
    main()
