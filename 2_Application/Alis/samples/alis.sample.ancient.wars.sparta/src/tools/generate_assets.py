#!/usr/bin/env python3
"""Generates the mission data and every BMP asset used by the Alis Sample RTS.

The script is deterministic: running it again produces identical files.
Usage: python3 tools/generate_assets.py  (from the sample directory)
"""
import json
import math
import os
import random
import struct

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
ASSETS = os.path.join(ROOT, "Assets")
TILE = 32
MAP_W, MAP_H = 48, 40
CHUNK = 8

# ---------------------------------------------------------------------------
# Tiny RGBA image toolkit
# ---------------------------------------------------------------------------

class Img:
    def __init__(self, w, h, fill=(0, 0, 0, 0)):
        self.w = w
        self.h = h
        self.px = [[fill for _ in range(w)] for _ in range(h)]

    def set(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y][x] = c

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.px[y][x]
        return (0, 0, 0, 0)

    def rect(self, x, y, w, h, c):
        for yy in range(int(y), int(y + h)):
            for xx in range(int(x), int(x + w)):
                self.set(xx, yy, c)

    def disc(self, cx, cy, r, c):
        r2 = r * r
        for yy in range(int(cy - r) - 1, int(cy + r) + 2):
            for xx in range(int(cx - r) - 1, int(cx + r) + 2):
                if (xx - cx) ** 2 + (yy - cy) ** 2 <= r2:
                    self.set(xx, yy, c)

    def ellipse(self, cx, cy, rx, ry, c):
        for yy in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for xx in range(int(cx - rx) - 1, int(cx + rx) + 2):
                if ((xx - cx) / max(rx, 0.001)) ** 2 + ((yy - cy) / max(ry, 0.001)) ** 2 <= 1.0:
                    self.set(xx, yy, c)

    def line(self, x0, y0, x1, y1, c, width=1):
        x0, y0, x1, y1 = int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))
        dx, dy = abs(x1 - x0), abs(y1 - y0)
        sx = 1 if x0 < x1 else -1
        sy = 1 if y0 < y1 else -1
        err = dx - dy
        while True:
            for oy in range(width):
                for ox in range(width):
                    self.set(x0 + ox, y0 + oy, c)
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 > -dy:
                err -= dy
                x0 += sx
            if e2 < dx:
                err += dx
                y0 += sy

    def poly(self, pts, c):
        ys = [p[1] for p in pts]
        for y in range(int(min(ys)), int(max(ys)) + 1):
            xs = []
            for i in range(len(pts)):
                x1, y1 = pts[i]
                x2, y2 = pts[(i + 1) % len(pts)]
                if y1 == y2:
                    continue
                if (y1 <= y < y2) or (y2 <= y < y1):
                    xs.append(x1 + (y - y1) * (x2 - x1) / (y2 - y1))
            xs.sort()
            for i in range(0, len(xs) - 1, 2):
                for x in range(int(math.floor(xs[i])), int(math.ceil(xs[i + 1])) + 1):
                    self.set(x, y, c)

    def save_bmp(self, path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        row_size = self.w * 4
        pixel_size = row_size * self.h
        out = bytearray()
        out += b"BM" + struct.pack("<IHHI", 54 + pixel_size, 0, 0, 54)
        out += struct.pack("<IiiHHIIiiII", 40, self.w, self.h, 1, 32, 0, pixel_size, 2835, 2835, 0, 0)
        for y in range(self.h - 1, -1, -1):  # bottom-up rows
            for x in range(self.w):
                r, g, b, a = self.px[y][x]
                out += bytes((b, g, r, a))
        with open(path, "wb") as f:
            f.write(out)


def rgba(hex_color, a=255):
    h = hex_color.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def shade(c, factor):
    return (max(0, min(255, int(c[0] * factor))), max(0, min(255, int(c[1] * factor))),
            max(0, min(255, int(c[2] * factor))), c[3])


# Palette
GRASS_A = rgba("#5d8a3c")
GRASS_B = rgba("#6b9846")
GRASS_C = rgba("#4f7a34")
SAND_A = rgba("#c9b07a")
SAND_B = rgba("#d6c08c")
SAND_C = rgba("#b89f6c")
WATER_A = rgba("#2f6f9f")
WATER_B = rgba("#3f82b4")
WATER_C = rgba("#6aa6cf")
ROCK_A = rgba("#6e6a63")
ROCK_B = rgba("#8a857c")
ROCK_C = rgba("#4e4b47")
FOREST_A = rgba("#3f6a33")
FOREST_B = rgba("#4b7a3b")
FOREST_C = rgba("#35592b")
OUTLINE = rgba("#1d1a16")
STONE = rgba("#b9b2a1")
STONE_D = rgba("#8d8779")
STONE_L = rgba("#d8d2c2")
WOOD = rgba("#8b5a2b")
WOOD_D = rgba("#5f3c1c")
WOOD_L = rgba("#b07a42")
RED = rgba("#b23a2f")
RED_D = rgba("#7d2620")
RED_L = rgba("#d4534a")
BLUE = rgba("#2f5fa8")
BLUE_D = rgba("#1f3f73")
BLUE_L = rgba("#4f83cf")
GOLD = rgba("#e0b23a")
GOLD_D = rgba("#a67c1f")
BRONZE = rgba("#b08d57")
BRONZE_D = rgba("#7c6138")
SKIN = rgba("#e0b18c")
SKIN_D = rgba("#b98763")
CREAM = rgba("#efe6d0")
BLACK = rgba("#1b1b1b")
GREEN_FIELD = rgba("#7fa84a")

# ---------------------------------------------------------------------------
# Map layout
# ---------------------------------------------------------------------------


def top_bound(x):
    if x < 13:
        return 9
    if x <= 34:
        return 11 + int(round(2 * math.sin((x - 13) * 0.42)))
    return 8


def bottom_bound(x):
    if x < 13:
        return 36
    if x <= 34:
        t = 11 + int(round(2 * math.sin((x - 13) * 0.42)))
        return t + 9 + int(round(2 * math.sin((x - 13) * 0.55 + 1.0)))
    return 36


def in_ellipse(x, y, cx, cy, rx, ry):
    return ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0


def build_map():
    tiles = [["." for _ in range(MAP_W)] for _ in range(MAP_H)]
    for x in range(MAP_W):
        t, b = top_bound(x), bottom_bound(x)
        for y in range(MAP_H):
            if y < t:
                tiles[y][x] = "#"
            elif y >= b:
                tiles[y][x] = "~"
            else:
                tiles[y][x] = "."
    # Player valley dirt ground around the acropolis
    for y in range(MAP_H):
        for x in range(MAP_W):
            if tiles[y][x] == "." and in_ellipse(x, y, 5.5, 15.5, 6.5, 5.5):
                tiles[y][x] = ","
    # Enemy camp dirt ground
    for y in range(MAP_H):
        for x in range(MAP_W):
            if tiles[y][x] == "." and in_ellipse(x, y, 41.0, 18.0, 8.5, 8.0):
                tiles[y][x] = ","
    # Winding road through the pass from valley to enemy camp
    for x in range(9, 40):
        if x < 13:
            cy = 18
        elif x <= 34:
            cy = (top_bound(x) + bottom_bound(x)) // 2
        else:
            cy = 18
        for dy in (-1, 0):
            yy = cy + dy
            if 0 <= yy < MAP_H and tiles[yy][x] == ".":
                tiles[yy][x] = ","
    # Shoreline sand next to water
    for y in range(MAP_H):
        for x in range(MAP_W):
            if tiles[y][x] == "." and y + 1 < MAP_H and tiles[y + 1][x] == "~":
                tiles[y][x] = ","
    # Forest floor patches
    forests = [(7.0, 22.0, 3.4, 3.2), (11.0, 27.5, 2.0, 2.2), (19.5, 13.5, 1.8, 1.4),
               (27.0, 24.5, 1.8, 1.5), (44.0, 26.5, 2.6, 2.4), (45.0, 10.5, 2.2, 1.8)]
    for y in range(MAP_H):
        for x in range(MAP_W):
            if tiles[y][x] in ". ,".replace(" ", ""):
                for cx, cy, rx, ry in forests:
                    if in_ellipse(x + 0.5, y + 0.5, cx, cy, rx, ry):
                        tiles[y][x] = "f"
                        break
    return tiles, forests


def build_nodes(tiles, forests):
    nodes = []
    rng = random.Random(7)
    for y in range(MAP_H):
        for x in range(MAP_W):
            if tiles[y][x] != "f":
                continue
            # keep road strip and building areas clear
            near_road = False
            for d in range(-2, 3):
                for e in range(-2, 3):
                    nx, ny = x + d, y + e
                    if 0 <= nx < MAP_W and 0 <= ny < MAP_H and tiles[ny][nx] == "," and abs(d) + abs(e) <= 2:
                        near_road = True
            if near_road and (x + y) % 2 == 0:
                continue
            if (x * 7 + y * 13 + rng.randint(0, 2)) % 4 == 0:
                nodes.append({"kind": "wood", "col": x, "row": y, "amount": 70})
    gold = [(2, 27), (5, 30), (8, 32)]
    for gx, gy in gold:
        nodes.append({"kind": "gold", "col": gx, "row": gy, "amount": 999999})
    # clear any tile under a gold deposit (it must be plain ground)
    for gx, gy in gold:
        tiles[gy][gx] = ","
    # hunting grounds (animals yield food) on open ground far from the camps
    for hx, hy in ((12, 20), (24, 12), (28, 16), (36, 34), (38, 30)):
        if tiles[hy][hx] == ".":
            nodes.append({"kind": "hunt", "col": hx, "row": hy, "amount": 50})
    return nodes


def tile_value(ch, x, y, rng):
    if ch == "#":
        base = ROCK_A if (x + y) % 2 == 0 else ROCK_C
        if rng.random() < 0.18:
            base = ROCK_B
        return base
    if ch == "~":
        base = WATER_A if (x + y) % 2 == 0 else WATER_B
        return base
    if ch == ",":
        return SAND_A if rng.random() < 0.6 else SAND_B
    if ch == "f":
        return FOREST_A if rng.random() < 0.5 else FOREST_B
    return GRASS_A if rng.random() < 0.55 else GRASS_B


def draw_tile(img, ch, ox, oy, gx, gy, rng):
    # base fill with 4x4 sub-cell noise
    for sy in range(0, TILE, 4):
        for sx in range(0, TILE, 4):
            if ch == "#":
                c = ROCK_A if rng.random() < 0.55 else (ROCK_C if rng.random() < 0.7 else ROCK_B)
            elif ch == "~":
                c = WATER_A if rng.random() < 0.6 else WATER_B
            elif ch == ",":
                c = SAND_A if rng.random() < 0.6 else SAND_B
            elif ch == "f":
                c = FOREST_A if rng.random() < 0.5 else FOREST_B
            else:
                r = rng.random()
                c = GRASS_A if r < 0.5 else (GRASS_B if r < 0.85 else GRASS_C)
            img.rect(ox + sx, oy + sy, 4, 4, c)
    # per tile details
    if ch == ".":
        for _ in range(4):
            x = ox + rng.randint(1, TILE - 2)
            y = oy + rng.randint(1, TILE - 2)
            img.set(x, y, GRASS_C)
            img.set(x, y - 1, GRASS_B)
        if gx % 5 == 2 and gy % 4 == 1:
            fx, fy = ox + 12, oy + 14
            img.set(fx, fy, rgba("#e8d36a")); img.set(fx + 1, fy, rgba("#e8d36a")); img.set(fx, fy - 1, rgba("#f2e48a"))
    elif ch == ",":
        for _ in range(6):
            img.set(ox + rng.randint(0, TILE - 1), oy + rng.randint(0, TILE - 1), SAND_C)
        if gx % 6 == 0 and gy % 5 == 3:
            px, py = ox + 8, oy + 20
            img.rect(px, py, 5, 3, STONE_D); img.rect(px + 1, py - 1, 3, 2, STONE)
    elif ch == "~":
        for _ in range(3):
            wx = ox + rng.randint(2, 24)
            wy = oy + rng.randint(2, 28)
            img.rect(wx, wy, 5, 1, WATER_B)
            img.set(wx + 2, wy, WATER_C)
        if (gx + gy) % 3 == 0:
            img.rect(ox + 10, oy + 12, 8, 1, WATER_C)
    elif ch == "#":
        for _ in range(3):
            rx = ox + rng.randint(2, 22)
            ry = oy + rng.randint(2, 22)
            img.rect(rx, ry, 6, 4, ROCK_B if rng.random() < 0.5 else ROCK_C)
        # dark seam on the edge facing the corridor (bottom of rock region)
        img.rect(ox, oy + TILE - 3, TILE, 3, ROCK_C)
        img.rect(ox, oy + TILE - 1, TILE, 1, rgba("#3a3835"))
    elif ch == "f":
        for _ in range(5):
            img.set(ox + rng.randint(0, TILE - 1), oy + rng.randint(0, TILE - 1), FOREST_C)
        img.set(ox + 8, oy + 18, FOREST_C); img.set(ox + 9, oy + 19, FOREST_C)


def build_terrain(tiles):
    cols = MAP_W // CHUNK
    rows = MAP_H // CHUNK
    for cr in range(rows):
        for cc in range(cols):
            img = Img(CHUNK * TILE, CHUNK * TILE)
            rng = random.Random(1000 + cr * 37 + cc * 101)
            for ty in range(CHUNK):
                for tx in range(CHUNK):
                    gx, gy = cc * CHUNK + tx, cr * CHUNK + ty
                    ch = tiles[gy][gx]
                    draw_tile(img, ch, tx * TILE, ty * TILE, gx, gy, rng)
            # cliff shadow on top edge of walkable tiles bordering rock directly above
            for ty in range(CHUNK):
                for tx in range(CHUNK):
                    gx, gy = cc * CHUNK + tx, cr * CHUNK + ty
                    if tiles[gy][gx] != "#" and gy > 0 and tiles[gy - 1][gx] == "#":
                        for i in range(5):
                            img.rect(tx * TILE + i, ty * TILE, TILE - i * 2, 1, (0, 0, 0, 70))
                        img.rect(tx * TILE, ty * TILE + 4, TILE, 2, (0, 0, 0, 35))
            img.save_bmp(os.path.join(ASSETS, "Sprites", "terrain", f"chunk_r{cr}_c{cc}.bmp"))
    return cols, rows


# ---------------------------------------------------------------------------
# Object sprites (drawn bottom-anchored, procedural pixel art)
# ---------------------------------------------------------------------------

def draw_soldier(img, cx, feet_y, body, cloak, shield, shield_rim, helmet, crest=None,
                 spear=False, sword=False, bow=False, flute=False, scale=1):
    """Draws a small stylized soldier on a 32x32 canvas. cx is the column centre."""
    top = feet_y - 22 * scale
    # legs
    img.rect(cx - 4, feet_y - 6, 3, 6, SKIN_D)
    img.rect(cx + 1, feet_y - 6, 3, 6, SKIN_D)
    img.rect(cx - 4, feet_y - 2, 3, 2, WOOD_D)
    img.rect(cx + 1, feet_y - 2, 3, 2, WOOD_D)
    # tunic / torso
    img.rect(cx - 5, top + 8, 10, 9, body)
    img.rect(cx - 5, top + 8, 10, 2, shade(body, 0.75))
    img.rect(cx - 5, top + 15, 10, 2, cloak)
    # head and helmet
    img.disc(cx, top + 5, 3.2, SKIN)
    img.rect(cx - 3, top + 2, 7, 2, helmet)
    img.rect(cx - 3, top + 4, 2, 3, helmet)
    img.rect(cx - 1, top + 4, 3, 1, shade(helmet, 0.6))
    if crest:
        img.rect(cx - 1, top - 1, 3, 3, crest)
        img.rect(cx - 2, top - 2, 5, 2, crest)
    # arms
    img.rect(cx - 7, top + 9, 2, 6, body)
    img.rect(cx + 5, top + 9, 2, 6, body)
    # shield on the front (left side of sprite)
    if shield:
        sx, sy = cx - 7, top + 11
        img.disc(sx, sy, 5.2, shield_rim)
        img.disc(sx, sy, 4.2, shield)
        img.disc(sx, sy, 1.4, GOLD)
    # weapons
    if spear:
        img.line(cx + 7, top - 3, cx + 7, feet_y - 1, WOOD_L, 1)
        img.rect(cx + 6, top - 6, 3, 4, STONE_L)
        img.set(cx + 5, top - 3, STONE_L)
    if sword:
        img.line(cx + 7, top + 8, cx + 9, top + 2, STONE_L, 1)
        img.rect(cx + 6, top + 8, 3, 1, GOLD_D)
    if bow:
        for i in range(-6, 7):
            x = cx + 7 + int(round(2.2 * math.cos(i / 6.0 * math.pi / 2)))
            img.set(x, top + 11 + i, WOOD_L)
        img.line(cx + 8, top + 5, cx + 8, top + 17, CREAM, 1)
    if flute:
        img.line(cx + 6, top + 6, cx + 10, top + 12, WOOD_L, 1)
        img.set(cx + 10, top + 12, GOLD)


def build_unit_sprites():
    d = os.path.join(ASSETS, "Sprites", "units")

    def sprite(name, **kw):
        img = Img(32, 32)
        draw_soldier(img, 16, 31, **kw)
        img.save_bmp(os.path.join(d, name + ".bmp"))

    sprite("u_ilota", body=rgba("#9c7a4c"), cloak=rgba("#7a5c36"), shield=None, shield_rim=None,
           helmet=rgba("#8a6a3f"), spear=False, sword=False)
    # worker gets a tool instead of a crest
    img = Img(32, 32)
    draw_soldier(img, 16, 31, body=rgba("#9c7a4c"), cloak=rgba("#7a5c36"), shield=None, shield_rim=None,
                 helmet=rgba("#8a6a3f"))
    img.line(16 - 8, 31 - 26, 16 - 12, 31 - 20, WOOD_L, 1)
    img.rect(16 - 13, 31 - 22, 4, 3, STONE_L)
    img.save_bmp(os.path.join(d, "u_ilota.bmp"))
    sprite("u_psilo", body=RED_L, cloak=RED_D, shield=PELTE_COL, shield_rim=WOOD_D, helmet=BRONZE, spear=False)
    sprite("u_perieco", body=RED, cloak=RED_D, shield=RED, shield_rim=GOLD_D, helmet=BRONZE, sword=True)
    sprite("u_hoplita", body=RED_D, cloak=RED, shield=RED, shield_rim=GOLD, helmet=BRONZE,
           crest=RED_L, spear=True)
    sprite("u_leonidas", body=RED_D, cloak=RED_L, shield=GOLD, shield_rim=RED_D, helmet=GOLD,
           crest=RED_L, sword=True)
    sprite("u_flautista", body=CREAM, cloak=RED, shield=None, shield_rim=None, helmet=BRONZE, flute=True)
    sprite("u_sanador", body=CREAM, cloak=rgba("#3f7f66"), shield=None, shield_rim=None, helmet=BRONZE)
    sprite("u_esclavo", body=rgba("#9c7a4c"), cloak=BLUE_D, shield=None, shield_rim=None, helmet=rgba("#8a6a3f"))
    sprite("u_jerjes", body=BLUE_D, cloak=BLUE, shield=GOLD_D, shield_rim=BLUE_D, helmet=GOLD, crest=GOLD, sword=True)
    sprite("u_misterio", body=CREAM, cloak=BLUE, shield=None, shield_rim=None, helmet=BRONZE)
    sprite("u_acolito_de_fuego", body=rgba("#c96a2f"), cloak=RED_D, shield=None, shield_rim=None, helmet=BRONZE)
    sprite("u_nubio", body=rgba("#6b4a26"), cloak=rgba("#a8894f"), shield=None, shield_rim=None, helmet=rgba("#c9b07a"))
    sprite("u_guardia_del_faraon", body=rgba("#d9b24a"), cloak=BLUE, shield=GOLD_D, shield_rim=BLUE_D, helmet=GOLD, crest=GOLD, sword=True)
    sprite("u_arquero_egipcio", body=rgba("#d9b24a"), cloak=BLUE, shield=None, shield_rim=None, helmet=BLUE_D, bow=True)
    sprite("u_sacerdote_de_horus", body=CREAM, cloak=BLUE, shield=None, shield_rim=None, helmet=GOLD)
    sprite("u_sacerdote_de_anubis", body=rgba("#2b2b33"), cloak=BLUE_D, shield=None, shield_rim=None, helmet=GOLD_D)
    sprite("u_sacerdotisa_de_bast", body=CREAM, cloak=GOLD_D, shield=None, shield_rim=None, helmet=GOLD)
    sprite("u_inaros", body=GOLD_D, cloak=BLUE, shield=GOLD, shield_rim=BLUE_D, helmet=GOLD, crest=GOLD, spear=True)
    sprite("u_mighty_nadsez", body=rgba("#c9a24a"), cloak=BLUE, shield=BLUE, shield_rim=GOLD, helmet=GOLD_D, crest=BLUE, spear=True)
    # sacred panther (summoned beast)
    img = Img(32, 32)
    img.ellipse(16, 21, 9, 4.5, BLACK)
    img.disc(25, 17, 3.4, BLACK); img.disc(24, 13, 1.5, BLACK); img.disc(27, 13, 1.5, BLACK)
    img.rect(9, 24, 2, 6, BLACK); img.rect(13, 24, 2, 6, BLACK); img.rect(20, 24, 2, 6, BLACK); img.rect(24, 24, 2, 6, BLACK)
    img.set(26, 17, GOLD); img.set(6, 18, GOLD)
    img.save_bmp(os.path.join(d, "u_pantera.bmp"))
    sprite("u_arquero_persa", body=BLUE_L, cloak=BLUE_D, shield=None, shield_rim=None, helmet=BLUE_D, bow=True)
    sprite("u_lancero_persa", body=BLUE, cloak=BLUE_D, shield=BLUE, shield_rim=GOLD, helmet=GOLD_D, sword=True)
    sprite("u_inmortal", body=BLUE_D, cloak=BLUE, shield=BLUE_D, shield_rim=GOLD, helmet=GOLD_D, crest=GOLD, spear=True)
    # battering ram 48x32
    img = Img(48, 32)
    img.rect(4, 20, 40, 4, WOOD_D)
    img.rect(8, 26, 32, 3, WOOD)
    img.disc(10, 29, 3, WOOD_D); img.disc(21, 29, 3, WOOD_D); img.disc(32, 29, 3, WOOD_D); img.disc(40, 29, 3, WOOD_D)
    img.poly([(8, 20), (14, 10), (36, 10), (42, 20)], RED)
    img.poly([(14, 10), (25, 6), (36, 10)], RED_D)
    img.rect(4, 15, 32, 4, WOOD_L)
    img.rect(34, 13, 8, 8, STONE_D); img.rect(38, 15, 5, 4, BRONZE)
    img.save_bmp(os.path.join(d, "u_ariete.bmp"))


PELTE_COL = rgba("#c98a3c")

# ---------------------------------------------------------------------------
# Building sprites
# ---------------------------------------------------------------------------

def shadow(img, x, y, w, h, a=70):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            c = img.get(xx, yy)
            if c[3] > 0:
                continue
            img.set(xx, yy, (0, 0, 0, a))


def columns(img, x, y, w, h, count, col=STONE_L):
    for i in range(count):
        cx = x + int(i * (w - 4) / max(1, count - 1)) if count > 1 else x + w // 2 - 2
        img.rect(cx, y, 4, h, col)
        img.rect(cx + 3, y, 1, h, STONE_D)


def temple(img, w, h, roof=RED, roof_d=RED_D, wall=STONE, accent=GOLD, columns_count=6, banner_color=RED):
    # stone platform
    img.rect(2, h - 14, w - 4, 12, STONE_D)
    img.rect(2, h - 14, w - 4, 3, STONE_L)
    img.rect(8, h - 8, w - 16, 5, STONE)
    # wall
    img.rect(8, h - 38, w - 16, 24, wall)
    columns(img, 10, h - 38, w - 20, 24, columns_count)
    # door
    img.rect(w // 2 - 6, h - 26, 12, 12, WOOD_D)
    img.rect(w // 2 - 4, h - 24, 8, 10, WOOD)
    # architrave
    img.rect(4, h - 44, w - 8, 6, STONE_L)
    img.rect(4, h - 40, w - 8, 2, STONE_D)
    # pediment
    img.poly([(2, h - 44), (w // 2, h - 62), (w - 2, h - 44)], roof)
    img.poly([(8, h - 46), (w // 2, h - 59), (w - 8, h - 46)], roof_d)
    img.disc(w // 2, h - 49, 3.5, accent)
    # banners
    img.rect(4, h - 36, 3, 14, banner_color)
    img.rect(w - 7, h - 36, 3, 14, banner_color)
    # steps
    img.rect(0, h - 4, w, 4, STONE_D)
    img.rect(2, h - 4, w - 4, 2, SAND_C)


def building(name, w, h, painter):
    img = Img(w, h)
    painter(img, w, h)
    img.save_bmp(os.path.join(ASSETS, "Sprites", "buildings", name + ".bmp"))


def paint_acropolis(img, w, h):
    temple(img, w, h, roof=RED, roof_d=RED_D, accent=GOLD, columns_count=6)


def paint_tachara(img, w, h):
    temple(img, w, h, roof=BLUE, roof_d=BLUE_D, accent=GOLD, columns_count=6, wall=rgba("#d9c9a3"), banner_color=BLUE)


def paint_almacen(img, w, h):
    img.rect(2, h - 40, w - 4, 38, STONE)
    img.rect(2, h - 40, w - 4, 5, STONE_L)
    img.rect(2, h - 8, w - 4, 6, STONE_D)
    img.poly([(0, h - 40), (w // 2, h - 56), (w, h - 40)], rgba("#8a5a30"))
    img.poly([(6, h - 41), (w // 2, h - 53), (w - 6, h - 41)], rgba("#a06c3a"))
    img.rect(w // 2 - 7, h - 28, 14, 22, WOOD_D)
    img.rect(w // 2 - 5, h - 26, 10, 20, WOOD)
    img.line(w // 2, h - 26, w // 2, h - 6, WOOD_D, 1)
    # amphorae
    for i in range(3):
        ax = 7 + i * 9
        img.ellipse(ax, h - 12, 3, 4, rgba("#b5652f"))
        img.rect(ax - 1, h - 18, 2, 3, rgba("#8a4a22"))
    img.rect(3, h - 33, 25, 2, WOOD_D)


def paint_granja(img, w, h):
    img.rect(0, h - 26, w, 26, GREEN_FIELD)
    for i in range(0, w, 4):
        img.line(i, h - 26, i + 4, h - 2, rgba("#9fbf62"), 1)
    for i in range(0, w, 8):
        img.rect(i, h - 30, 2, 14, WOOD_D)
    img.rect(0, h - 22, w, 2, WOOD)
    img.rect(0, h - 12, w, 2, WOOD)
    # scarecrow / mill
    img.rect(w - 22, h - 46, 8, 22, rgba("#d9c9a3"))
    img.poly([(w - 26, h - 46), (w - 18, h - 58), (w - 10, h - 46)], rgba("#7d5a3a"))
    img.rect(w - 20, h - 40, 4, 8, WOOD_D)
    img.rect(w - 25, h - 36, 14, 2, WOOD)


def paint_mina(img, w, h):
    img.rect(0, h - 6, w, 6, SAND_C)
    img.rect(4, h - 26, w - 8, 20, STONE_D)
    img.poly([(2, h - 26), (w // 2, h - 32), (w - 2, h - 26)], WOOD_D)
    img.rect(w // 2 - 6, h - 20, 12, 14, BLACK)
    img.rect(w // 2 - 4, h - 18, 8, 12, rgba("#2c241b"))
    img.rect(2, h - 24, 3, 18, WOOD)
    img.rect(w - 5, h - 24, 3, 18, WOOD)
    img.disc(8, h - 4, 2, GOLD)
    img.disc(23, h - 3, 2, GOLD_D)


def paint_cuartel(img, w, h):
    img.rect(2, h - 52, w - 4, 48, SAND_B)
    img.rect(2, h - 52, w - 4, 4, STONE_L)
    img.rect(2, h - 8, w - 4, 8, STONE_D)
    img.poly([(0, h - 52), (w // 2, h - 72), (w, h - 52)], RED)
    img.poly([(6, h - 53), (w // 2, h - 68), (w - 6, h - 53)], RED_D)
    img.rect(w // 2 - 8, h - 32, 16, 28, WOOD_D)
    img.rect(w // 2 - 6, h - 30, 12, 26, WOOD)
    img.line(w // 2, h - 30, w // 2, h - 4, WOOD_D, 1)
    # rack of spears and shields
    for i in range(3):
        sx = 14 + i * 9
        img.disc(sx, h - 34, 4, RED)
        img.disc(sx, h - 34, 2, GOLD)
    for i in range(4):
        img.line(12 + i * 22, h - 12, 12 + i * 22, h - 50, WOOD_L, 1)
    img.rect(4, h - 50, 3, 12, RED)
    img.rect(w - 7, h - 50, 3, 12, RED)


def paint_cuartel_persa(img, w, h):
    img.rect(2, h - 50, w - 4, 46, rgba("#d2b98a"))
    img.rect(2, h - 50, w - 4, 4, STONE_L)
    img.rect(2, h - 8, w - 4, 8, STONE_D)
    img.poly([(0, h - 50), (w // 2, h - 70), (w, h - 50)], BLUE)
    img.poly([(6, h - 51), (w // 2, h - 66), (w - 6, h - 51)], BLUE_D)
    img.rect(w // 2 - 8, h - 32, 16, 28, WOOD_D)
    img.rect(w // 2 - 6, h - 30, 12, 26, rgba("#6b4a26"))
    columns(img, 10, h - 46, w - 20, 20, 4, col=STONE_L)
    for i in range(3):
        sx = 18 + i * 24
        img.ellipse(sx, h - 24, 4, 5, GOLD)
        img.ellipse(sx, h - 24, 2, 3, BLUE)
    img.rect(4, h - 48, 3, 14, BLUE)
    img.rect(w - 7, h - 48, 3, 14, BLUE)


def paint_campo_tiro(img, w, h):
    img.rect(2, h - 36, w - 4, 32, SAND_B)
    img.rect(2, h - 36, w - 4, 3, STONE_D)
    img.rect(2, h - 6, w - 4, 6, STONE_D)
    # shed on the left
    img.rect(6, h - 54, 36, 22, WOOD)
    img.poly([(2, h - 54), (24, h - 66), (46, h - 54)], rgba("#8a5a30"))
    for i in range(4):
        img.rect(9 + i * 9, h - 52, 3, 20, WOOD_D)
    # targets
    for i, tx in enumerate((58, 76, 90)):
        ty = h - 22 - (i % 2) * 8
        img.rect(tx - 1, ty, 2, 14, WOOD_D)
        img.disc(tx, ty, 7, CREAM)
        img.disc(tx, ty, 4.5, RED)
        img.disc(tx, ty, 2, CREAM)
    img.rect(6, h - 58, 3, 14, RED)


def paint_taller(img, w, h):
    img.rect(2, h - 44, w - 4, 40, STONE_D)
    img.rect(2, h - 44, w - 4, 4, STONE)
    img.rect(2, h - 8, w - 4, 6, STONE_D)
    img.poly([(0, h - 44), (w // 2 - 10, h - 62), (w, h - 44)], rgba("#7d7a72"))
    # chimney
    img.rect(w - 30, h - 76, 12, 34, STONE_D)
    img.rect(w - 32, h - 78, 16, 4, STONE)
    img.rect(w - 27, h - 88, 6, 10, rgba("#c8c4ba", 160))
    # forge glow and anvil
    img.rect(14, h - 36, 22, 20, rgba("#2c241b"))
    img.rect(16, h - 30, 18, 12, rgba("#e07a2a"))
    img.rect(20, h - 26, 10, 5, GOLD)
    img.rect(58, h - 30, 22, 6, rgba("#4a4a4a"))
    img.rect(64, h - 24, 10, 8, rgba("#333333"))
    img.rect(62, h - 16, 14, 4, rgba("#4a4a4a"))
    # tools
    img.line(90, h - 60, 98, h - 40, WOOD_L, 2)
    img.rect(86, h - 64, 8, 5, STONE_L)
    img.rect(6, h - 54, 3, 14, RED)


def paint_taller_asedio(img, w, h):
    img.rect(2, h - 36, w - 4, 32, SAND_C)
    img.rect(2, h - 36, w - 4, 3, STONE_D)
    img.rect(2, h - 6, w - 4, 6, STONE_D)
    # wooden frame
    img.rect(86, h - 66, 4, 40, WOOD)
    img.rect(72, h - 66, 4, 40, WOOD)
    img.rect(70, h - 68, 22, 4, WOOD_D)
    img.rect(72, h - 48, 18, 3, WOOD_D)
    # catapult arm and wheel
    img.line(82, h - 58, 102, h - 76, WOOD_L, 2)
    img.disc(102, h - 78, 4, STONE_D)
    img.disc(30, h - 16, 10, WOOD)
    img.disc(30, h - 16, 7, WOOD_D)
    img.disc(30, h - 16, 2, STONE)
    img.line(30, h - 16, 52, h - 48, WOOD_L, 2)
    img.rect(50, h - 52, 10, 6, STONE_D)
    img.rect(8, h - 56, 3, 14, RED)
    img.rect(60, h - 58, 3, 14, RED)


def paint_templo(img, w, h):
    img.rect(2, h - 50, w - 4, 46, rgba("#d8c7a1"))
    img.rect(2, h - 50, w - 4, 4, STONE_L)
    img.rect(2, h - 6, w - 4, 6, STONE_D)
    img.poly([(0, h - 50), (w // 2, h - 68), (w, h - 50)], rgba("#7a5a34"))
    img.poly([(6, h - 51), (w // 2, h - 64), (w - 6, h - 51)], rgba("#9a7040"))
    columns(img, 8, h - 44, w - 16, 26, 4, col=STONE)
    img.rect(w // 2 - 5, h - 30, 10, 24, WOOD_D)
    img.rect(w // 2 - 3, h - 28, 6, 22, GOLD_D)
    img.rect(4, h - 46, 3, 14, rgba("#d9b24a"))
    img.rect(w - 7, h - 46, 3, 14, rgba("#d9b24a"))


def build_building_sprites():
    building("b_acropolis", 128, 128, paint_acropolis)
    building("b_tachara", 128, 128, paint_tachara)
    building("b_almacen", 64, 64, paint_almacen)
    building("b_granja", 64, 64, paint_granja)
    building("b_mina", 32, 32, paint_mina)
    building("b_cuartel", 96, 96, paint_cuartel)
    building("b_cuartel_persa", 96, 96, paint_cuartel_persa)
    building("b_campo_de_tiro", 96, 96, paint_campo_tiro)
    building("b_taller", 96, 96, paint_taller)
    building("b_taller_de_asedio", 96, 96, paint_taller_asedio)
    building("b_redil", 64, 64, paint_granja)
    building("b_refineria", 32, 32, paint_mina)
    building("b_sala_de_trazado", 96, 96, paint_taller)
    building("b_templo_persa", 64, 64, paint_templo)
    building("b_palacio_del_faraon", 128, 128, paint_tachara)
    building("b_oasis", 64, 64, paint_granja)
    building("b_tamiz_de_oro", 32, 32, paint_mina)
    building("b_cuartel_egipcio", 96, 96, paint_cuartel)
    building("b_campo_de_tiro_egipcio", 96, 96, paint_campo_tiro)
    building("b_casa_del_conocimiento", 96, 96, paint_taller)
    building("b_templo_egipcio", 64, 64, paint_templo)
    building("b_oraculo", 64, 64, paint_templo)
    building("b_choza_del_sanador", 64, 64, paint_granja)
    building("b_granero", 64, 64, paint_almacen)
    building("b_almacen_madera_persa", 64, 64, paint_almacen)
    building("b_almacen_alimento_persa", 64, 64, paint_almacen)
    building("b_almacen_de_madera", 64, 64, paint_almacen)
    building("b_almacen_de_alimento", 64, 64, paint_almacen)
    building("b_palacio", 128, 128, paint_acropolis)
    building("b_casa_del_faraon", 128, 128, paint_tachara)
    building("b_altar_de_fuego", 64, 64, paint_templo)
    building("b_santuario", 64, 64, paint_templo)
    building("b_pinfold_camellos", 64, 64, paint_granja)
    building("b_granja_de_animales_de_guerra", 64, 64, paint_granja)


def build_props():
    d = os.path.join(ASSETS, "Sprites", "props")
    # tree
    img = Img(32, 32)
    img.rect(14, 22, 4, 9, WOOD_D)
    img.rect(15, 22, 2, 8, WOOD)
    img.disc(16, 15, 9, rgba("#2f5d28"))
    img.disc(12, 13, 6, rgba("#3f7a34"))
    img.disc(20, 14, 6, rgba("#3a7030"))
    img.disc(16, 10, 5, rgba("#4f9040"))
    img.set(13, 9, rgba("#6fb356")); img.set(20, 12, rgba("#5fa84a"))
    img.save_bmp(os.path.join(d, "p_arbol.bmp"))
    # gold deposit
    img = Img(32, 32)
    img.ellipse(16, 22, 12, 6, rgba("#7a7266"))
    img.disc(11, 19, 5, GOLD_D); img.disc(19, 21, 6, rgba("#b98a24")); img.disc(22, 16, 4, GOLD_D)
    img.disc(12, 18, 3, GOLD); img.disc(20, 19, 3, GOLD)
    img.set(11, 16, rgba("#fff2a8")); img.set(20, 17, rgba("#fff2a8")); img.set(23, 15, rgba("#fff2a8"))
    img.save_bmp(os.path.join(d, "p_oro.bmp"))
    # hunting animal (deer/boar) for food nodes
    img = Img(32, 32)
    img.ellipse(16, 22, 9, 5, rgba("#8a5a34"))
    img.disc(25, 17, 3.5, rgba("#9c6a3f"))
    img.rect(24, 12, 2, 5, WOOD_D); img.rect(27, 12, 2, 5, WOOD_D)
    img.rect(10, 26, 2, 5, WOOD_D); img.rect(20, 26, 2, 5, WOOD_D)
    img.rect(11, 26, 2, 5, WOOD_D); img.rect(21, 26, 2, 5, WOOD_D)
    img.rect(8, 19, 4, 2, rgba("#8a5a34")); img.set(26, 16, BLACK); img.set(25, 12, STONE_L); img.set(26, 11, STONE_L)
    img.save_bmp(os.path.join(d, "p_caza.bmp"))
    # rubble / destroyed marker
    img = Img(32, 32)
    img.ellipse(16, 24, 11, 4, rgba("#3a3631", 150))
    img.rect(8, 20, 6, 5, STONE_D); img.rect(15, 18, 7, 7, rgba("#6f6a61")); img.rect(22, 21, 5, 4, STONE_D)
    img.line(6, 24, 12, 16, WOOD_D, 1); img.line(20, 25, 26, 17, WOOD_D, 1)
    img.save_bmp(os.path.join(d, "p_rubble.bmp"))
    # corpse / fallen soldier with equipment
    img = Img(32, 24)
    img.ellipse(16, 18, 12, 4, rgba("#000000", 90))
    img.ellipse(12, 14, 7, 4, RED_D); img.disc(21, 13, 3.2, SKIN); img.rect(20, 10, 5, 2, BRONZE)
    img.disc(7, 14, 4, GOLD_D); img.disc(7, 14, 2.5, RED)
    img.line(4, 20, 26, 11, WOOD_L, 1)
    img.save_bmp(os.path.join(d, "p_cadaver.bmp"))
    # construction site: wooden scaffolding and stacked planks (64x64 = 2x2 tiles)
    img = Img(64, 64)
    img.rect(0, 0, 64, 64, (0, 0, 0, 0))
    # packed dirt base
    for yy in range(8, 62, 3):
        for xx in range(4, 60, 3):
            img.rect(xx, yy, 6, 4, SAND_C if (xx + yy) % 2 == 0 else rgba("#a98f60"))
    img.ellipse(32, 56, 29, 6, rgba("#8f7a52", 120))
    # beams
    img.rect(10, 12, 5, 46, WOOD)
    img.rect(49, 12, 5, 46, WOOD)
    img.rect(8, 12, 48, 5, WOOD_L)
    img.rect(8, 34, 48, 4, WOOD)
    img.line(12, 56, 50, 16, WOOD_D, 2)
    img.line(50, 56, 12, 16, WOOD_D, 2)
    # stacked planks
    img.rect(20, 50, 24, 4, WOOD_L)
    img.rect(22, 46, 24, 4, WOOD)
    img.rect(18, 54, 28, 4, WOOD_D)
    # hanging lantern / marker
    img.rect(30, 16, 4, 8, GOLD)
    img.rect(31, 13, 2, 3, WOOD_D)
    img.save_bmp(os.path.join(d, "p_obra.bmp"))
    # arrow projectile (horizontal, pointing right)
    img = Img(16, 6)
    img.line(0, 3, 12, 3, WOOD_L, 1)
    img.poly([(11, 1), (15, 3), (11, 5)], STONE_L)
    img.point = None
    img.set(0, 2, CREAM); img.set(0, 3, CREAM); img.set(1, 3, CREAM)
    img.save_bmp(os.path.join(d, "p_flecha.bmp"))


# ---------------------------------------------------------------------------
# Mission data
# ---------------------------------------------------------------------------

def build_mission(tiles, nodes):
    mission = {
        "id": "termopilas",
        "name": {"en": "The Pass of Thermopylae", "es": "La Garganta de las Termópilas"},
        "briefing": {
            "en": "The Persians have camped beyond the pass. Gather resources, raise your army and destroy the enemy palace before the Acropolis falls.",
            "es": "Los persas han acampado al otro lado del desfiladero. Reúne recursos, levanta tu ejército y destruye el palacio enemigo antes de que caiga la Acrópolis."
        },
        "map": {"width": MAP_W, "height": MAP_H, "tileSize": TILE, "chunkSize": CHUNK, "mapId": "desfiladero", "tiles": ["".join(row) for row in tiles]},
        "nodes": nodes,
        "players": [
            {"id": 0, "name": {"en": "Lacedaemonians", "es": "Lacedemonios"}, "faction": "lacedemonios", "human": True, "gold": 140, "wood": 190, "food": 230},
            {"id": 1, "name": {"en": "Persians", "es": "Persas"}, "faction": "persas", "human": False, "gold": 400, "wood": 400, "food": 3000}
        ],
        "initialBuildings": [
            {"def": "acropolis", "owner": 0, "col": 3, "row": 13},
            {"def": "tachara", "owner": 1, "col": 40, "row": 12},
            {"def": "cuartel_persa", "owner": 1, "col": 37, "row": 19}
        ],
        "initialUnits": [
            {"def": "ilota", "owner": 0, "x": 8.5, "y": 14.5},
            {"def": "ilota", "owner": 0, "x": 8.5, "y": 15.5},
            {"def": "ilota", "owner": 0, "x": 8.5, "y": 16.5},
            {"def": "ilota", "owner": 0, "x": 8.5, "y": 17.5},
            {"def": "hoplita", "owner": 0, "x": 10.5, "y": 16.5},
            {"def": "hoplita", "owner": 0, "x": 10.5, "y": 17.5},
            {"def": "psilo", "owner": 0, "x": 11.5, "y": 16.5},
            {"def": "arquero_persa", "owner": 1, "x": 40.5, "y": 17.5},
            {"def": "arquero_persa", "owner": 1, "x": 42.5, "y": 17.5},
            {"def": "lancero_persa", "owner": 1, "x": 41.5, "y": 18.5},
            {"def": "lancero_persa", "owner": 1, "x": 43.5, "y": 18.5},
            {"def": "inmortal", "owner": 1, "x": 41.5, "y": 20.5},
            {"def": "inmortal", "owner": 1, "x": 39.5, "y": 18.5}
        ],
        "objectives": [
            {"id": "tomar_campamento", "primary": True, "kind": "DestroyAll", "building": "tachara", "owner": 1,
             "text": {"en": "Destroy the Persian palace (Tachara)", "es": "Destruye el palacio persa (Tachara)"}, "reward": None},
            {"id": "recaudar_oro", "primary": False, "kind": "CollectResource", "resource": "gold", "amount": 250,
             "text": {"en": "Gather 250 gold (optional)", "es": "Recauda 250 de oro (opcional)"}, "reward": {"food": 120, "wood": 60}},
            {"id": "defender_acropolis", "primary": True, "kind": "ProtectBuilding", "building": "acropolis", "owner": 0,
             "text": {"en": "Do not lose the Acropolis", "es": "No pierdas la Acrópolis"}, "reward": None}
        ],
        "ai": {
            "owner": 1,
            "economicMode": True,
            "incomePerSecond": {"gold": 1.6, "food": 3.2, "wood": 0.5},
            "barracks": "cuartel_persa",
            "composition": ["arquero_persa", "arquero_persa", "lancero_persa", "inmortal", "arquero_persa", "inmortal"],
            "maxUnits": 26,
            "garrison": 3,
            "waveFirstSeconds": 75,
            "waveIntervalSeconds": 55,
            "waveBaseSize": 4,
            "waveSizeGrowth": 2,
            "rallyX": 41.5,
            "rallyY": 23.5
        }
    }
    path = os.path.join(ASSETS, "Data", "mission_termopilas.json")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(mission, f, ensure_ascii=False, indent=1)
    return mission


def build_extra_missions(tiles, nodes):
    map_def = {"width": MAP_W, "height": MAP_H, "tileSize": TILE, "chunkSize": CHUNK, "mapId": "desfiladero", "tiles": ["".join(row) for row in tiles]}
    shared_reward = {"food": 120, "wood": 60}
    shared_nodes = [dict(n) for n in nodes]
    persia = {
        "id": "persia",
        "name": {"en": "Revenge of the Great King", "es": "La venganza del Gran Rey"},
        "briefing": {"en": "The Lacedaemonians hold the pass. Raise a Persian host, defend your palace and destroy the enemy Acropolis to avenge the Great King.",
                     "es": "Los lacedemonios controlan el desfiladero. Levanta un ejército persa, defiende tu palacio y destruye la Acrópolis enemiga para vengar al Gran Rey."},
        "map": map_def,
        "nodes": shared_nodes,
        "players": [
            {"id": 0, "name": {"en": "Persians", "es": "Persas"}, "faction": "persas", "human": True, "gold": 180, "wood": 220, "food": 240},
            {"id": 1, "name": {"en": "Lacedaemonians", "es": "Lacedemonios"}, "faction": "lacedemonios", "human": False, "gold": 500, "wood": 500, "food": 3000}
        ],
        "initialBuildings": [
            {"def": "tachara", "owner": 0, "col": 3, "row": 13},
            {"def": "almacen_madera_persa", "owner": 0, "col": 3, "row": 18},
            {"def": "almacen_alimento_persa", "owner": 0, "col": 1, "row": 18},
            {"def": "acropolis", "owner": 1, "col": 40, "row": 12},
            {"def": "cuartel", "owner": 1, "col": 37, "row": 19}
        ],
        "initialUnits": [
            {"def": "esclavo", "owner": 0, "x": 8.5, "y": 14.5},
            {"def": "esclavo", "owner": 0, "x": 8.5, "y": 15.5},
            {"def": "esclavo", "owner": 0, "x": 8.5, "y": 16.5},
            {"def": "esclavo", "owner": 0, "x": 8.5, "y": 17.5},
            {"def": "lancero_persa", "owner": 0, "x": 10.5, "y": 16.5},
            {"def": "arquero_persa", "owner": 0, "x": 11.5, "y": 16.5},
            {"def": "hoplita", "owner": 1, "x": 40.5, "y": 17.5},
            {"def": "hoplita", "owner": 1, "x": 42.5, "y": 17.5},
            {"def": "psilo", "owner": 1, "x": 41.5, "y": 18.5}
        ],
        "objectives": [
            {"id": "tomar_acropolis", "primary": True, "kind": "DestroyAll", "building": "acropolis", "owner": 1,
             "text": {"en": "Destroy the Lacedaemonian Acropolis", "es": "Destruye la Acrópolis lacedemonia"}, "reward": None},
            {"id": "recaudar_oro", "primary": False, "kind": "CollectResource", "resource": "gold", "amount": 250,
             "text": {"en": "Gather 250 gold (optional)", "es": "Recauda 250 de oro (opcional)"}, "reward": shared_reward},
            {"id": "defender_tachara", "primary": True, "kind": "ProtectBuilding", "building": "tachara", "owner": 0,
             "text": {"en": "Do not lose the Tachara palace", "es": "No pierdas el palacio Tachara"}, "reward": None}
        ],
        "ai": {"owner": 1, "economicMode": True, "incomePerSecond": {"gold": 1.6, "food": 3.2, "wood": 0.5}, "barracks": "cuartel",
               "composition": ["hoplita", "psilo", "hoplita", "perieco"], "maxUnits": 26, "garrison": 3,
               "waveFirstSeconds": 75, "waveIntervalSeconds": 55, "waveBaseSize": 4, "waveSizeGrowth": 2,
               "rallyX": 41.5, "rallyY": 23.5}
    }
    egipto = {
        "id": "egipto",
        "name": {"en": "The Sands of the Nile", "es": "Las arenas del Nilo"},
        "briefing": {"en": "The Persians march on the Nile. Grow your kingdom with Nubian workers and priests, defend the palace of the Pharaoh and destroy the enemy Tachara.",
                     "es": "Los persas marchan sobre el Nilo. Haz crecer tu reino con trabajadores nubios y sacerdotes, defiende el palacio del Faraón y destruye el Tachara enemigo."},
        "map": map_def,
        "nodes": shared_nodes,
        "players": [
            {"id": 0, "name": {"en": "Egyptians", "es": "Egipcios"}, "faction": "egipcios", "human": True, "gold": 200, "wood": 230, "food": 250},
            {"id": 1, "name": {"en": "Persians", "es": "Persas"}, "faction": "persas", "human": False, "gold": 500, "wood": 500, "food": 3000}
        ],
        "initialBuildings": [
            {"def": "casa_del_faraon", "owner": 0, "col": 3, "row": 13},
            {"def": "almacen_de_madera", "owner": 0, "col": 3, "row": 18},
            {"def": "almacen_de_alimento", "owner": 0, "col": 1, "row": 18},
            {"def": "tachara", "owner": 1, "col": 40, "row": 12},
            {"def": "cuartel_persa", "owner": 1, "col": 37, "row": 19}
        ],
        "initialUnits": [
            {"def": "nubio", "owner": 0, "x": 8.5, "y": 14.5},
            {"def": "nubio", "owner": 0, "x": 8.5, "y": 15.5},
            {"def": "nubio", "owner": 0, "x": 8.5, "y": 16.5},
            {"def": "nubio", "owner": 0, "x": 8.5, "y": 17.5},
            {"def": "guardia_del_faraon", "owner": 0, "x": 10.5, "y": 16.5},
            {"def": "arquero_egipcio", "owner": 0, "x": 11.5, "y": 16.5},
            {"def": "arquero_persa", "owner": 1, "x": 40.5, "y": 17.5},
            {"def": "lancero_persa", "owner": 1, "x": 42.5, "y": 17.5},
            {"def": "inmortal", "owner": 1, "x": 41.5, "y": 18.5}
        ],
        "objectives": [
            {"id": "tomar_tachara", "primary": True, "kind": "DestroyAll", "building": "tachara", "owner": 1,
             "text": {"en": "Destroy the Persian palace (Tachara)", "es": "Destruye el palacio persa (Tachara)"}, "reward": None},
            {"id": "recaudar_oro", "primary": False, "kind": "CollectResource", "resource": "gold", "amount": 250,
             "text": {"en": "Gather 250 gold (optional)", "es": "Recauda 250 de oro (opcional)"}, "reward": shared_reward},
            {"id": "defender_palacio", "primary": True, "kind": "ProtectBuilding", "building": "casa_del_faraon", "owner": 0,
             "text": {"en": "Do not lose the palace of the Pharaoh", "es": "No pierdas el palacio del Faraón"}, "reward": None}
        ],
        "ai": {"owner": 1, "economicMode": True, "incomePerSecond": {"gold": 1.6, "food": 3.2, "wood": 0.5}, "barracks": "cuartel_persa",
               "composition": ["arquero_persa", "lancero_persa", "arquero_persa", "inmortal", "arquero_persa", "inmortal"],
               "maxUnits": 26, "garrison": 3, "waveFirstSeconds": 80, "waveIntervalSeconds": 55,
               "waveBaseSize": 4, "waveSizeGrowth": 2, "rallyX": 41.5, "rallyY": 23.5}
    }
    for filename, payload in (("mission_persas.json", persia), ("mission_egipcios.json", egipto)):
        with open(os.path.join(ASSETS, "Data", filename), "w", encoding="utf-8") as fh:
            json.dump(payload, fh, ensure_ascii=False, indent=2)
            fh.write("\n")


def print_map(tiles, nodes):
    grid = [row[:] for row in tiles]
    for n in nodes:
        grid[n["row"]][n["col"]] = "T" if n["kind"] == "wood" else "G"
    for row in grid:
        print("".join(row))



def paint_wall(img, w, h, stone=False):
    if stone:
        img.rect(0, 2, w, h - 2, STONE_D)
        for yy in range(4, h - 2, 8):
            img.rect(0, yy, w, 2, STONE)
            for xx in range(0, w, 10):
                img.rect((xx + (4 if (yy // 8) % 2 else 0)) % w, yy, 2, 8, STONE_D)
        img.rect(0, 0, w, 4, STONE_L)
    else:
        img.rect(3, 2, w - 6, h - 2, WOOD_D)
        for xx in range(4, w - 4, 6):
            img.rect(xx, 1, 4, h - 3, WOOD)
            img.rect(xx, 1, 4, 3, WOOD_L)
        img.rect(0, h // 2, w, 4, WOOD_D)
        img.rect(2, 6, w - 4, 3, WOOD_L)


def paint_gate(img, w, h):
    img.rect(0, 2, w, h - 2, STONE_D)
    img.rect(3, 6, w - 6, h - 6, WOOD_D)
    for xx in range(5, w - 4, 6):
        img.rect(xx, 7, 4, h - 8, WOOD)
    img.rect(2, 8, w - 4, 3, GOLD_D)
    img.rect(2, h - 12, w - 4, 3, GOLD_D)
    img.rect(0, 0, w, 4, STONE_L)


def paint_trap(img, w, h, stone=False):
    img.ellipse(16, 22, 12, 6, rgba("#3a3328", 180))
    if stone:
        for cx, cy in ((11, 20), (19, 18), (24, 22), (15, 25)):
            img.disc(cx, cy, 4, ROCK_A)
            img.disc(cx - 1, cy - 1, 2, ROCK_B)
    else:
        img.rect(4, 22, 24, 3, WOOD_D)
        for xx in range(6, 27, 5):
            img.poly([(xx, 22), (xx + 3, 10), (xx + 5, 22)], WOOD_L)
            img.line(xx + 2, 22, xx + 3, 11, CREAM, 1)
    img.rect(8, 27, 16, 2, rgba("#1a1712", 200))


def paint_port(img, w, h, sail_color):
    # Water band at the bottom and a stone quay with a moored galley.
    img.rect(0, h - 22, w, 22, WATER_A)
    for xx in range(2, w - 4, 12):
        img.rect(xx, h - 10, 7, 1, WATER_C)
    img.rect(4, h - 46, w - 8, 26, STONE_D)
    img.rect(4, h - 46, w - 8, 4, STONE_L)
    img.rect(0, h - 34, w, 5, WOOD)
    img.poly([(w // 2 - 20, h - 22), (w // 2 + 20, h - 22), (w // 2 + 14, h - 8), (w // 2 - 14, h - 8)], WOOD_D)
    img.rect(w // 2 - 1, h - 56, 2, 36, WOOD_D)
    img.poly([(w // 2 - 15, h - 52), (w // 2 + 14, h - 52), (w // 2 + 8, h - 34), (w // 2 - 9, h - 34)], sail_color)
    img.rect(6, h - 60, 3, 16, sail_color)
    img.rect(w - 9, h - 60, 3, 16, sail_color)


def paint_obelisk(img, w, h):
    img.rect(12, 4, 8, 22, SAND_B)
    img.rect(14, 1, 4, 4, GOLD)
    img.poly([(10, 26), (22, 26), (24, 31), (8, 31)], STONE_D)
    img.poly([(11, 6), (17, 2), (21, 6)], GOLD_D)
    img.rect(13, 12, 6, 10, SAND_A)
    img.rect(14, 15, 4, 1, GOLD_D)
    img.rect(14, 18, 4, 1, GOLD_D)


def build_extra_building_sprites():
    # Production and military buildings
    building("b_forja", 64, 64, paint_taller)
    building("b_arena", 96, 96, paint_cuartel)
    building("b_taller_de_maquinas", 96, 96, paint_taller_asedio)
    building("b_puerto", 96, 96, lambda i, w, h: paint_port(i, w, h, RED))
    building("b_establos", 96, 96, paint_granja)
    building("b_gimnasio", 96, 96, lambda i, w, h: paint_cuartel(i, w, h))
    building("b_armeria", 96, 96, paint_taller)
    building("b_hornos_de_fundicion", 64, 64, paint_taller)
    building("b_stud", 64, 64, paint_granja)
    building("b_escuela_de_guerra", 96, 96, paint_cuartel_persa)
    building("b_salon_ritual", 64, 64, paint_templo)
    building("b_casa_de_guerra", 96, 96, paint_cuartel_persa)
    building("b_casa_de_armas", 96, 96, paint_taller)
    building("b_cobertizo_de_caballos", 96, 96, paint_granja)
    building("b_campamento_de_asalto", 96, 96, paint_cuartel)
    building("b_taller_de_asedio_egipcio", 96, 96, paint_taller_asedio)
    building("b_astillero", 96, 96, lambda i, w, h: paint_port(i, w, h, GOLD))
    building("b_obelisco", 32, 32, paint_obelisk)
    for suffix, faction in (("", "red"), ("_persa", "blue"), ("_egipcia", "gold")):
        building("b_muralla_madera" + suffix, 32, 32, lambda i, w, h: paint_wall(i, w, h, False))
        building("b_muralla_piedra" + suffix, 32, 32, lambda i, w, h: paint_wall(i, w, h, True))
        building("b_puerta" + suffix, 32, 32, paint_gate)
        building("b_trampa_estacas" + suffix, 32, 32, lambda i, w, h: paint_trap(i, w, h, False))
        building("b_trampa_piedra" + suffix, 32, 32, lambda i, w, h: paint_trap(i, w, h, True))


def draw_mount_sprite(img, body, mane, armor=False, war=False):
    img.ellipse(15, 19, 9, 5, body)
    img.disc(24, 13, 4, body)
    img.poly([(21, 11), (24, 6), (27, 12)], body)
    img.rect(8, 23, 3, 7, shade(body, 0.7))
    img.rect(14, 23, 3, 7, shade(body, 0.7))
    img.rect(20, 23, 3, 7, shade(body, 0.7))
    img.line(25, 11, 29, 13, mane, 2)
    img.set(26, 14, BLACK)
    if armor:
        img.rect(9, 14, 13, 4, GOLD_D)
        img.rect(8, 14, 2, 6, GOLD)
        img.poly([(15, 6), (21, 10), (11, 10)], GOLD if war else BRONZE)
    if war:
        img.poly([(10, 16), (5, 22), (10, 24)], GOLD)
        img.rect(21, 16, 7, 2, GOLD)


def draw_ship_sprite(img, hull, sail, war=False):
    img.poly([(3, 19), (29, 19), (24, 27), (8, 27)], hull)
    img.rect(6, 17, 20, 3, shade(hull, 1.3))
    img.rect(15, 4, 2, 15, WOOD_D)
    img.poly([(10, 7), (22, 7), (22, 16), (10, 16)], sail)
    img.line(10, 7, 22, 7, shade(sail, 1.3), 1)
    for xx in (8, 13, 19, 24):
        img.line(xx, 22, xx - 2, 28, WOOD_L, 1)
    if war:
        img.poly([(28, 21), (32, 23), (28, 25)], BRONZE)
        img.rect(6, 13, 3, 4, GOLD_D)


def draw_siege_sprite(img, kind, accent):
    if kind == "chariot":
        img.rect(7, 15, 18, 8, WOOD_D)
        img.rect(9, 13, 14, 3, WOOD)
        img.disc(11, 26, 4, WOOD_D); img.disc(11, 26, 2, STONE)
        img.disc(23, 26, 4, WOOD_D); img.disc(23, 26, 2, STONE)
        img.rect(12, 8, 3, 6, accent)
        img.disc(13, 6, 2.4, SKIN)
        img.line(22, 15, 29, 10, STONE_L, 1)
        img.poly([(7, 16), (3, 20), (7, 22)], STONE_L)
    elif kind == "catapult":
        img.rect(6, 18, 20, 5, WOOD_D)
        img.disc(10, 26, 4, WOOD_D); img.disc(22, 26, 4, WOOD_D)
        img.line(9, 18, 25, 4, WOOD_L, 2)
        img.disc(25, 4, 3, STONE_D)
        img.line(6, 20, 14, 8, WOOD, 1)
        img.poly([(6, 18), (2, 22), (6, 24)], accent)
    elif kind == "tower":
        img.rect(9, 6, 14, 21, WOOD)
        img.rect(8, 4, 16, 4, WOOD_D)
        for xx in range(10, 24, 4):
            img.rect(xx, 10, 2, 14, WOOD_D)
        img.disc(11, 27, 3, WOOD_D); img.disc(21, 27, 3, WOOD_D)
        img.poly([(8, 6), (16, 0), (24, 6)], accent)
    elif kind == "ballista":
        img.rect(13, 18, 6, 10, WOOD_D)
        img.rect(6, 14, 20, 3, WOOD)
        img.line(6, 14, 12, 8, WOOD_L, 1); img.line(26, 14, 20, 8, WOOD_L, 1)
        img.line(16, 4, 16, 24, STONE_L, 1)
        img.poly([(16, 2), (19, 6), (13, 6)], STONE_L)
    elif kind == "ladder":
        img.line(7, 27, 24, 3, WOOD_L, 2); img.line(12, 28, 29, 4, WOOD, 2)
        for yy in range(8, 26, 5):
            img.line(8 + (26 - yy), yy, 13 + (26 - yy), yy + 2, WOOD_D, 1)
    elif kind == "shield":
        img.disc(16, 16, 11, accent); img.disc(16, 16, 8.5, BRONZE); img.disc(16, 16, 4, GOLD)
        img.rect(4, 25, 4, 4, WOOD_D); img.rect(24, 25, 4, 4, WOOD_D)
    elif kind == "bow":
        for i in range(-10, 11):
            x = 16 + int(round(8 * math.cos(i / 10.0 * math.pi / 2)))
            img.set(x, 16 + i, WOOD_L); img.set(x + 1, 16 + i, WOOD_L)
        img.line(16, 6, 16, 26, CREAM, 1)
        img.rect(13, 26, 6, 5, WOOD_D)
    elif kind == "ram":
        img.rect(5, 17, 24, 7, WOOD_D)
        img.poly([(4, 17), (9, 10), (26, 10), (30, 17)], accent)
        img.rect(5, 17, 25, 3, WOOD_L)
        img.rect(22, 12, 8, 2, STONE_D)
        img.disc(9, 26, 3, WOOD_D); img.disc(15, 26, 3, WOOD_D); img.disc(23, 26, 3, WOOD_D); img.disc(28, 26, 3, WOOD_D)


def build_extra_unit_sprites():
    d = os.path.join(ASSETS, "Sprites", "units")

    def humanoid(name, **kw):
        img = Img(32, 32)
        draw_soldier(img, 16, 31, **kw)
        img.save_bmp(os.path.join(d, name + ".bmp"))

    humanoid("u_kara", body=BLUE_L, cloak=BLUE_D, shield=None, shield_rim=None, helmet=BLUE_D, bow=True)
    humanoid("u_noble", body=BLUE, cloak=GOLD_D, shield=BLUE_D, shield_rim=GOLD, helmet=GOLD, sword=True)

    mounts = {
        "u_caballo": (rgba("#7a5230"), BLACK, False, False),
        "u_caballo_persa": (rgba("#8f6a45"), WOOD_D, False, False),
        "u_caballo_egipcio": (rgba("#c9a46a"), WOOD_D, False, False),
        "u_racer": (rgba("#6b4427"), BLACK, False, False),
        "u_racer_blindado": (rgba("#5a4a3a"), GOLD_D, True, False),
        "u_camello": (rgba("#b98a52"), WOOD_D, False, False),
        "u_elefante": (rgba("#6e6a63"), STONE_D, False, False),
        "u_elefante_de_guerra": (rgba("#5d5953"), GOLD_D, True, True),
    }
    for name, (body, mane, armor, war) in mounts.items():
        img = Img(32, 32)
        if "elefante" in name:
            img.ellipse(15, 18, 11, 8, body); img.disc(25, 14, 6, body)
            img.rect(25, 8, 2, 8, STONE_L)
            img.rect(8, 25, 4, 7, shade(body, 0.7)); img.rect(15, 25, 4, 7, shade(body, 0.7)); img.rect(22, 25, 4, 7, shade(body, 0.7))
            img.poly([(29, 18), (32, 23), (28, 24)], STONE_L)
            img.set(27, 13, BLACK)
            if armor: img.poly([(9, 12), (21, 12), (18, 6), (11, 6)], GOLD_D); img.rect(8, 12, 14, 3, GOLD)
            if war: img.poly([(10, 8), (15, 1), (20, 8)], GOLD)
        elif "camello" in name:
            img.ellipse(14, 20, 8, 4.5, body); img.line(20, 18, 25, 10, body, 3); img.disc(26, 9, 3, body)
            img.rect(9, 24, 2, 7, shade(body, 0.7)); img.rect(14, 24, 2, 7, shade(body, 0.7)); img.rect(19, 24, 2, 7, shade(body, 0.7))
            img.ellipse(13, 15, 4, 4, shade(body, 1.15)); img.set(27, 8, BLACK)
        else:
            draw_mount_sprite(img, body, mane, armor, war)
        img.save_bmp(os.path.join(d, name + ".bmp"))

    ships = {
        "u_barcaza": (WOOD_D, CREAM, False, RED), "u_birreme": (WOOD_D, RED, True, RED), "u_trirreme": (WOOD_D, GOLD, True, RED),
        "u_barcaza_persa": (WOOD_D, BLUE_L, False, BLUE), "u_nave_ligera_persa": (WOOD_D, BLUE, True, BLUE), "u_nave_pesada_persa": (WOOD_D, GOLD, True, BLUE),
        "u_barcaza_egipcia": (WOOD_D, SAND_B, False, GOLD), "u_nave_ligera_egipcia": (WOOD_D, GOLD, True, GOLD), "u_nave_pesada_egipcia": (WOOD_D, SAND_B, True, GOLD),
    }
    for name, (hull, sail, war, _accent) in ships.items():
        img = Img(32, 32); draw_ship_sprite(img, hull, sail, war); img.save_bmp(os.path.join(d, name + ".bmp"))

    sieges = {
        "u_carro": ("chariot", RED), "u_carro_de_batalla": ("chariot", GOLD_D),
        "u_carro_de_batalla_pesado": ("chariot", GOLD), "u_catapulta": ("catapult", RED),
        "u_maquina_lanzadora": ("catapult", GOLD_D), "u_torre_de_asedio": ("tower", RED),
        "u_ballesta": ("ballista", BLUE), "u_escalas_de_asedio": ("ladder", RED),
        "u_escalas_de_asedio_persa": ("ladder", BLUE), "u_escalas_de_asedio_egipcio": ("ladder", GOLD_D),
        "u_escudo_estacionario": ("shield", RED), "u_escudo_estacionario_persa": ("shield", BLUE),
        "u_escudo_estacionario_egipcio": ("shield", GOLD_D), "u_arco_estacionario": ("bow", RED),
        "u_arco_estacionario_persa": ("bow", BLUE), "u_arco_estacionario_egipcio": ("bow", GOLD_D),
        "u_ariete_persa": ("ram", BLUE), "u_ariete_egipcio": ("ram", GOLD_D),
    }
    for name, (kind, accent) in sieges.items():
        img = Img(32, 32); draw_siege_sprite(img, kind, accent); img.save_bmp(os.path.join(d, name + ".bmp"))


def main():
    tiles, forests = build_map()
    nodes = build_nodes(tiles, forests)
    mission = build_mission(tiles, nodes)
    build_extra_missions(tiles, nodes)
    build_terrain(tiles)
    build_unit_sprites()
    build_extra_unit_sprites()
    build_building_sprites()
    build_extra_building_sprites()
    build_props()
    print_map(tiles, nodes)
    print("nodes:", len([n for n in nodes if n["kind"] == "wood"]), "trees,", len([n for n in nodes if n["kind"] == "gold"]), "gold")
    print("assets generated under", ASSETS)


if __name__ == "__main__":
    main()
