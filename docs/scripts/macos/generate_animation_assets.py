#!/usr/bin/env python3
"""Generates original procedural sprite-sheet animations for the sample.

Outputs:
  Assets/Sprites/units/u_<id>_sheet.bmp      6 columns x 30 rows (6 clips x 5 canonical directions)
  Assets/Sprites/units/e_<equip>_sheet.bmp   6 columns x 30 rows (per-equipment dynamic overlay)
  Assets/Sprites/buildings/b_<id>_sheet.bmp  4 columns x 8 rows (2 clips x 4 2.5D facades)
  Assets/Sprites/buildings/b_<id>_sheet.bmp  4 columns x 32 rows for walls/gates/towers
                                             (16 neighbour masks x closed/idle and open/active states)
  Assets/Sprites/buildings/p_construction_sheet.bmp  4 columns x 1 row (construction loop)
  Assets/Sprites/props/p_*_sheet.bmp         4 columns x 1 row (tree/gold/hunt/water)
  Assets/Sprites/props/p_arrow_sheet.bmp    4 columns x 1 row (arrow flight)
  Assets/Sprites/fx/fx_world.bmp             4 columns x 21 rows (tools, impacts, statuses, carry)

Every pixel is drawn procedurally from the palette and the existing base sprites; no third-party
art is used. Usage: python3 docs/scripts/macos/generate_animation_assets.py
"""
import json
import math
import os
import random
import struct
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate_assets as base  # noqa: E402
import game_art as art  # noqa: E402

TOOLS = os.path.dirname(os.path.abspath(__file__))
REPO_ROOT = os.path.normpath(os.path.join(TOOLS, "..", "..", ".."))
SAMPLE_ROOT = os.path.join(REPO_ROOT, "2_Application", "Alis", "samples", "alis.sample.ancient.wars.sparta")
ROOT = os.path.join(SAMPLE_ROOT, "src")
ASSETS = os.path.join(ROOT, "Assets")
UNIT_DIR = os.path.join(ASSETS, "Sprites", "units")
BUILDING_DIR = os.path.join(ASSETS, "Sprites", "buildings")
PROP_DIR = os.path.join(ASSETS, "Sprites", "props")
FX_DIR = os.path.join(ASSETS, "Sprites", "fx")
UNIT_COLS, UNIT_CLIP_ROWS = 6, 6
UNIT_DIRECTIONS = getattr(art, "UNIT_CANONICAL_DIRECTIONS", 5)
UNIT_ROWS = UNIT_CLIP_ROWS * UNIT_DIRECTIONS
# Military humanoid units whose body sheet is generated without baked weapon/shield so the
# runtime composes the animated equipment overlay matching the live loadout.
DYNAMIC_EQUIPMENT_UNITS = {
    "u_psiloi", "u_spartiate", "u_hoplite", "u_leonidas", "u_xerxes", "u_inaros",
    "u_mighty_nadsez", "u_kara", "u_noble", "u_persian_archer", "u_persian_spearman",
    "u_immortal", "u_pharaohs_guard", "u_egyptian_archer",
}
BUILD_COLS, BUILD_CLIP_ROWS = 4, 2
BUILD_DIRECTIONS = getattr(art, "BUILDING_DIRECTIONS", 4)
BUILD_ROWS = BUILD_CLIP_ROWS * BUILD_DIRECTIONS
FORT_COLS, FORT_MASKS, FORT_STATES = 4, 16, 2
FORT_ROWS = FORT_MASKS * FORT_STATES
AMBIENT_COLS, AMBIENT_ROWS = 4, 1
EFFECT_COLS, EFFECT_ROWS = 4, 24

TAU = math.pi * 2.0
Img = base.Img
rgba = base.rgba
shade = base.shade
OUTLINE = base.OUTLINE
WOOD = base.WOOD
WOOD_D = base.WOOD_D
WOOD_L = base.WOOD_L
STONE = base.STONE
STONE_D = base.STONE_D
STONE_L = base.STONE_L
GOLD = base.GOLD
GOLD_D = base.GOLD_D
BRONZE = base.BRONZE
BRONZE_D = base.BRONZE_D
SKIN = base.SKIN
SKIN_D = base.SKIN_D
CREAM = base.CREAM
BLACK = base.BLACK
RED = base.RED
RED_D = base.RED_D
RED_L = base.RED_L
BLUE = base.BLUE
BLUE_D = base.BLUE_D
BLUE_L = base.BLUE_L
SAND_C = base.SAND_C
GREEN_FIELD = base.GREEN_FIELD

FACTION_COLORS = {
    "lacedaemonians": (RED, RED_L, GOLD),
    "persians": (BLUE, BLUE_L, GOLD),
    "egyptians": (GOLD, rgba("#f2d48a"), BLUE),
}


# ---------------------------------------------------------------------------
# Image helpers
# ---------------------------------------------------------------------------
def copy_img(src):
    img = Img(src.w, src.h)
    for y in range(src.h):
        img.px[y] = list(src.px[y])
    return img


def load_bmp(path):
    data = open(path, "rb").read()
    off = struct.unpack_from("<I", data, 10)[0]
    w, h = struct.unpack_from("<ii", data, 18)
    flip = h > 0
    h = abs(h)
    img = Img(w, h)
    row = w * 4
    for y in range(h):
        src_y = (h - 1 - y) if flip else y
        base_off = off + src_y * row
        for x in range(w):
            b, g, r, a = data[base_off + x * 4:base_off + x * 4 + 4]
            img.px[y][x] = (r, g, b, a)
    return img


def paste_cell(sheet, cell, x, y):
    for yy in range(cell.h):
        row = cell.px[yy]
        dst = sheet.px[y + yy]
        for xx in range(cell.w):
            dst[x + xx] = row[xx]


def blend_px(img, x, y, c):
    if x < 0 or y < 0 or x >= img.w or y >= img.h:
        return
    sr, sg, sb, sa = c
    if sa <= 0:
        return
    if sa >= 255:
        img.px[y][x] = (sr, sg, sb, 255)
        return
    dr, dg, db, da = img.px[y][x]
    f = sa / 255.0
    inv = 1.0 - f
    out_a = min(255.0, da + sa * (1.0 - da / 255.0))
    if out_a <= 0:
        img.px[y][x] = (0, 0, 0, 0)
        return
    # Composite in straight alpha over the existing pixel.
    r = (sr * f + dr * inv * (da / 255.0)) / (out_a / 255.0)
    g = (sg * f + dg * inv * (da / 255.0)) / (out_a / 255.0)
    b = (sb * f + db * inv * (da / 255.0)) / (out_a / 255.0)
    img.px[y][x] = (int(min(255, max(0, r))), int(min(255, max(0, g))), int(min(255, max(0, b))), int(out_a))


def blend_disc(img, cx, cy, r, c):
    r2 = r * r
    for yy in range(int(cy - r) - 1, int(cy + r) + 2):
        for xx in range(int(cx - r) - 1, int(cx + r) + 2):
            if (xx - cx) ** 2 + (yy - cy) ** 2 <= r2:
                blend_px(img, xx, yy, c)


def blend_ellipse(img, cx, cy, rx, ry, c):
    for yy in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for xx in range(int(cx - rx) - 1, int(cx + rx) + 2):
            if ((xx - cx) / max(rx, 0.01)) ** 2 + ((yy - cy) / max(ry, 0.01)) ** 2 <= 1.0:
                blend_px(img, xx, yy, c)


def blend_line(img, x0, y0, x1, y1, c, width=1):
    x0, y0, x1, y1 = int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))
    dx, dy = abs(x1 - x0), abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx - dy
    while True:
        for oy in range(width):
            for ox in range(width):
                blend_px(img, x0 + ox, y0 + oy, c)
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 > -dy:
            err -= dy
            x0 += sx
        if e2 < dx:
            err += dx
            y0 += sy


def top_opaque_y(img):
    for y in range(img.h):
        for x in range(img.w):
            if img.px[y][x][3] > 32:
                return y
    return 0


# ---------------------------------------------------------------------------
# Unit specs (matches generate_assets.build_unit_sprites)
# ---------------------------------------------------------------------------
def specs():
    return {
        "u_helot": dict(body=rgba("#9c7a4c"), cloak=rgba("#7a5c36"), shield=None, shield_rim=None,
                        helmet=rgba("#8a6a3f"), tool="axe"),
        "u_psiloi": dict(body=RED_L, cloak=RED_D, shield=base.PELTE_COL, shield_rim=WOOD_D, helmet=BRONZE,
                        weapon="shield"),
        "u_spartiate": dict(body=RED, cloak=RED_D, shield=RED, shield_rim=GOLD_D, helmet=BRONZE, weapon="sword"),
        "u_hoplite": dict(body=RED_D, cloak=RED, shield=RED, shield_rim=GOLD, helmet=BRONZE, crest=RED_L,
                          weapon="spear"),
        "u_leonidas": dict(body=RED_D, cloak=RED_L, shield=GOLD, shield_rim=RED_D, helmet=GOLD, crest=RED_L,
                           weapon="sword", hero=True),
        "u_flute_player": dict(body=CREAM, cloak=RED, shield=None, shield_rim=None, helmet=BRONZE, weapon="flute"),
        "u_healer": dict(body=CREAM, cloak=rgba("#3f7f66"), shield=None, shield_rim=None, helmet=BRONZE,
                          weapon="staff", staff_gem=rgba("#7ee08a")),
        "u_persian_slave": dict(body=rgba("#9c7a4c"), cloak=BLUE_D, shield=None, shield_rim=None,
                          helmet=rgba("#8a6a3f"), tool="pick"),
        "u_xerxes": dict(body=BLUE_D, cloak=BLUE, shield=GOLD_D, shield_rim=BLUE_D, helmet=GOLD, crest=GOLD,
                         weapon="sword", hero=True),
        "u_mystery": dict(body=CREAM, cloak=BLUE, shield=None, shield_rim=None, helmet=BRONZE, weapon="staff",
                           staff_gem=rgba("#8fd0ff")),
        "u_fire_acolyte": dict(body=rgba("#c96a2f"), cloak=RED_D, shield=None, shield_rim=None, helmet=BRONZE,
                                   weapon="staff", staff_gem=rgba("#ffb347")),
        "u_nubian_mercenary": dict(body=rgba("#6b4a26"), cloak=rgba("#a8894f"), shield=None, shield_rim=None,
                        helmet=rgba("#c9b07a"), tool="hoe"),
        "u_pharaohs_guard": dict(body=rgba("#d9b24a"), cloak=BLUE, shield=GOLD_D, shield_rim=BLUE_D,
                                     helmet=GOLD, crest=GOLD, weapon="sword"),
        "u_egyptian_archer": dict(body=rgba("#d9b24a"), cloak=BLUE, shield=None, shield_rim=None,
                                  helmet=BLUE_D, weapon="bow"),
        "u_priest_of_horus": dict(body=CREAM, cloak=BLUE, shield=None, shield_rim=None, helmet=GOLD,
                                     weapon="staff", staff_gem=GOLD),
        "u_priest_of_anubis": dict(body=rgba("#2b2b33"), cloak=BLUE_D, shield=None, shield_rim=None,
                                      helmet=GOLD_D, weapon="staff", staff_gem=rgba("#8fd0ff")),
        "u_priestess_of_bastet": dict(body=CREAM, cloak=GOLD_D, shield=None, shield_rim=None, helmet=GOLD,
                                      weapon="staff", staff_gem=rgba("#ffd166")),
        "u_inaros": dict(body=GOLD_D, cloak=BLUE, shield=GOLD, shield_rim=BLUE_D, helmet=GOLD, crest=GOLD,
                         weapon="spear", hero=True),
        "u_mighty_nadsez": dict(body=rgba("#c9a24a"), cloak=BLUE, shield=BLUE, shield_rim=GOLD,
                                helmet=GOLD_D, crest=BLUE, weapon="spear"),
        "u_persian_archer": dict(body=BLUE_L, cloak=BLUE_D, shield=None, shield_rim=None, helmet=BLUE_D,
                                weapon="bow"),
        "u_persian_spearman": dict(body=BLUE, cloak=BLUE_D, shield=BLUE, shield_rim=GOLD, helmet=GOLD_D,
                                weapon="sword"),
        "u_immortal": dict(body=BLUE_D, cloak=BLUE, shield=BLUE_D, shield_rim=GOLD, helmet=GOLD_D, crest=GOLD,
                           weapon="spear"),
        "u_kara": dict(body=BLUE_L, cloak=BLUE_D, shield=None, shield_rim=None, helmet=BLUE_D, weapon="bow"),
        "u_noble": dict(body=BLUE, cloak=GOLD_D, shield=BLUE_D, shield_rim=GOLD, helmet=GOLD, weapon="sword"),
    }


# ---------------------------------------------------------------------------
# Humanoid actor poses (32x32, feet at y=31)
# ---------------------------------------------------------------------------
def _pose_for(clip, frame):
    if clip == "idle":
        ph = TAU * frame / 4.0
        return dict(bob=int(round(0.6 * math.sin(ph))), lean=0, stride=0.0, arm=0.0, wpose="idle",
                    shield_dy=int(round(0.6 * math.sin(ph + 0.6))), shield_dx=0, crest=int(round(math.sin(ph + 1.2))),
                    glow=(frame % 4) / 4.0)
    if clip == "walk":
        ph = TAU * frame / 6.0
        return dict(bob=-int(round(abs(math.cos(ph)) * 1.2)), lean=1, stride=math.sin(ph),
                    arm=-math.sin(ph), wpose="walk", shield_dy=int(round(0.7 * math.sin(ph + 0.4))),
                    shield_dx=0, crest=int(round(math.sin(ph - 0.8))), glow=frame / 6.0)
    if clip == "attack":
        poses = [
            dict(bob=0, lean=-2, stride=-0.3, arm=-1.0, wpose="windup", shield_dy=-1, shield_dx=-1,
                 crest=-1, glow=0.0),
            dict(bob=-1, lean=1, stride=0.4, arm=0.2, wpose="strike1", shield_dy=-1, shield_dx=1,
                 crest=0, glow=0.33),
            dict(bob=0, lean=3, stride=0.9, arm=1.0, wpose="strike2", shield_dy=0, shield_dx=3,
                 crest=1, glow=0.66),
            dict(bob=0, lean=1, stride=0.4, arm=0.3, wpose="recover", shield_dy=0, shield_dx=1,
                 crest=0, glow=0.9),
        ]
        return poses[frame % 4]
    if clip == "work":
        poses = [
            dict(bob=0, lean=-1, stride=-0.2, arm=-0.6, wpose="work_raise", shield_dy=0, shield_dx=0,
                 crest=-1, glow=0.1),
            dict(bob=-1, lean=-2, stride=-0.3, arm=-1.0, wpose="work_high", shield_dy=-1, shield_dx=0,
                 crest=-1, glow=0.35),
            dict(bob=1, lean=2, stride=0.5, arm=1.0, wpose="work_hit", shield_dy=1, shield_dx=1,
                 crest=1, glow=0.7),
            dict(bob=0, lean=1, stride=0.3, arm=0.4, wpose="work_recover", shield_dy=0, shield_dx=0,
                 crest=0, glow=0.9),
        ]
        return poses[frame % 4]
    if clip == "cast":
        ph = TAU * frame / 4.0
        return dict(bob=int(round(0.5 * math.sin(ph))), lean=0, stride=0.0, arm=-1.0, wpose="cast",
                    shield_dy=int(round(0.5 * math.sin(ph + 1.0))), shield_dx=0,
                    crest=int(round(math.sin(ph))), glow=frame / 4.0)
    return dict(bob=0, lean=0, stride=0.0, arm=0.0, wpose="idle", shield_dy=0, shield_dx=0, crest=0, glow=0.0)


def _draw_tool(img, tool, cx, cy, pose, frame):
    """Draws an axe/pick/hammer/hoe around the tool hand at (cx, cy)."""
    blade = STONE_L
    if tool == "axe":
        if pose in ("work_high", "windup"):
            img.line(cx, cy, cx + 3, cy - 9, WOOD_L, 2)
            img.poly([(cx + 2, cy - 10), (cx + 8, cy - 9), (cx + 7, cy - 4), (cx + 3, cy - 6)], blade)
            img.line(cx + 2, cy - 10, cx + 8, cy - 9, STONE_D, 1)
        elif pose in ("work_hit", "strike2"):
            img.line(cx, cy, cx + 9, cy + 4, WOOD_L, 2)
            img.poly([(cx + 8, cy + 4), (cx + 13, cy + 2), (cx + 12, cy + 8), (cx + 9, cy + 7)], blade)
            img.line(cx + 8, cy + 4, cx + 13, cy + 2, STONE_D, 1)
        else:
            img.line(cx, cy, cx + 3, cy - 8, WOOD_L, 2)
            img.poly([(cx + 2, cy - 9), (cx + 7, cy - 8), (cx + 6, cy - 4), (cx + 3, cy - 5)], blade)
    elif tool == "pick":
        if pose in ("work_hit", "strike2"):
            img.line(cx, cy, cx + 9, cy + 3, WOOD_L, 2)
            img.line(cx + 6, cy + 4, cx + 13, cy + 1, blade, 2)
            img.set(cx + 13, cy + 1, CREAM)
        elif pose in ("work_high", "windup"):
            img.line(cx, cy, cx + 2, cy - 10, WOOD_L, 2)
            img.line(cx - 2, cy - 10, cx + 6, cy - 12, blade, 2)
        else:
            img.line(cx, cy, cx + 3, cy - 8, WOOD_L, 2)
            img.line(cx + 1, cy - 9, cx + 7, cy - 10, blade, 2)
    elif tool == "hammer":
        if pose in ("work_hit", "strike2"):
            img.line(cx, cy, cx + 9, cy + 2, WOOD_L, 2)
            img.rect(cx + 8, cy, 6, 5, STONE_D)
            img.rect(cx + 9, cy + 1, 4, 2, STONE)
        else:
            img.line(cx, cy, cx + 3, cy - 9, WOOD_L, 2)
            img.rect(cx + 1, cy - 12, 6, 5, STONE_D)
            img.rect(cx + 2, cy - 11, 4, 2, STONE)
    elif tool == "hoe":
        if pose in ("work_hit", "strike2"):
            img.line(cx, cy, cx + 9, cy + 4, WOOD_L, 2)
            img.line(cx + 9, cy + 4, cx + 13, cy + 7, STONE_D, 2)
        elif pose in ("work_high", "windup"):
            img.line(cx, cy, cx + 2, cy - 10, WOOD_L, 2)
            img.line(cx + 2, cy - 10, cx + 6, cy - 13, STONE_D, 2)
        else:
            img.line(cx, cy, cx + 3, cy - 8, WOOD_L, 2)
            img.line(cx + 3, cy - 8, cx + 7, cy - 9, STONE_D, 2)
    if pose == "work_hit":
        # chips / sparks at the impact point
        sx, sy = cx + 11, cy + 4
        for dx, dy, col in ((0, 0, CREAM), (3, -2, GOLD), (4, 2, STONE_L), (-1, 4, WOOD_L), (2, 5, CREAM)):
            img.set(sx + dx, sy + dy, col)


def draw_humanoid(img, spec, clip, frame, cx=16, feet_y=31):
    p = _pose_for(clip, frame)
    bob = p["bob"]
    lean = p["lean"]
    stride = p["stride"]
    wpose = p["wpose"]
    top = feet_y - 22 + bob
    body = spec["body"]
    cloak = spec["cloak"]
    helmet = spec["helmet"]
    crest = spec.get("crest")
    shield = spec.get("shield")
    shield_rim = spec.get("shield_rim")
    # Shadow
    img.ellipse(cx, feet_y - 1, 8, 2.3, (0, 0, 0, 70))
    # Back leg then front leg
    left_foot = cx - 4 + int(round(stride * 2.4))
    right_foot = cx + 1 - int(round(stride * 2.4))
    img.line(cx - 2 + lean, top + 15, left_foot, feet_y - 3, shade(SKIN_D, 0.8), 2)
    img.rect(left_foot - 1, feet_y - 3, 3, 3, WOOD_D)
    img.line(cx + 2 + lean, top + 15, right_foot, feet_y - 3, SKIN_D, 2)
    img.rect(right_foot - 1, feet_y - 3, 3, 3, WOOD_D)
    # Torso and tunic
    img.rect(cx - 5 + lean, top + 8, 10, 9, body)
    img.rect(cx - 5 + lean, top + 8, 10, 2, shade(body, 0.75))
    img.rect(cx - 5 + lean, top + 15, 10, 2, cloak)
    img.rect(cx - 3 + lean, top + 9, 2, 6, shade(cloak, 0.85))
    # Left and right arms
    arm_y = top + 9 + int(round(p["arm"] * 2))
    img.rect(cx - 7 + lean, arm_y, 2, 6, shade(body, 0.85))
    img.rect(cx + 5 + lean, arm_y, 2, 6, body)
    # Cloak tail flutter
    tail = int(round(math.sin(TAU * frame / 4.0) * 1.4))
    img.rect(cx - 4 + lean, top + 16, 7, 2, cloak)
    img.rect(cx - 7 + lean, top + 17 + (frame % 2), 3 + (tail % 2), 2, cloak)
    # Head and helmet
    head_x = cx + lean
    head_y = top + 5
    img.disc(head_x, head_y, 3.2, SKIN)
    img.rect(head_x - 3, top + 2, 7, 2, helmet)
    img.rect(head_x - 3, top + 4, 2, 3, helmet)
    img.rect(head_x - 1, top + 4, 3, 1, shade(helmet, 0.6))
    img.set(head_x + 1, head_y, BLACK)
    if crest:
        cs = p["crest"]
        img.rect(head_x - 1 + cs, top - 1, 3, 3, crest)
        img.rect(head_x - 2 + cs, top - 2, 5, 2, crest)
        img.set(head_x + cs, top - 1, shade(crest, 0.7))
    # Shield (left side)
    if shield:
        sx = cx - 7 + lean + p["shield_dx"]
        sy = top + 11 + p["shield_dy"]
        img.disc(sx, sy, 5.2, shield_rim)
        img.disc(sx, sy, 4.2, shield)
        img.disc(sx, sy, 1.4, GOLD)
        img.set(sx - 2, sy - 2, shade(shield, 1.3))
    # Cast glow ring for staffs / heroes
    if wpose == "cast":
        g = p["glow"]
        rad = 7 + g * 3.0
        blend_ellipse(img, cx, top + 11, rad, rad * 0.42, rgba("#ffe08a", int(110 * (1.0 - g * 0.7))))
        for k in range(4):
            a = TAU * (k / 4.0 + g)
            px = int(round(cx + math.cos(a) * rad))
            py = int(round(top + 11 + math.sin(a) * rad * 0.42))
            img.set(px, py, GOLD)
    weapon = spec.get("weapon")
    tool = spec.get("tool")
    hand_x = cx + 7 + lean
    hand_y = top + 10 + int(round(p["arm"] * 2))
    if weapon == "sword":
        if wpose in ("windup",):
            img.line(hand_x - 3, hand_y + 2, hand_x - 5, top - 2, STONE_L, 2)
            img.rect(hand_x - 5, hand_y, 3, 1, GOLD_D)
        elif wpose in ("strike1",):
            img.line(hand_x, hand_y, hand_x + 5, top - 1, STONE_L, 2)
            img.rect(hand_x - 1, hand_y - 1, 3, 1, GOLD_D)
        elif wpose in ("strike2",):
            img.line(hand_x - 1, hand_y, hand_x + 8, hand_y + 4, STONE_L, 2)
            img.rect(hand_x - 1, hand_y - 1, 3, 1, GOLD_D)
            for k in range(4):
                img.set(hand_x + 5 + k, hand_y - 1 + k, rgba("#fff2b0", 220 - k * 40))
        else:
            img.line(hand_x, hand_y + 1, hand_x + 2, hand_y - 6, STONE_L, 2)
            img.rect(hand_x - 1, hand_y, 3, 1, GOLD_D)
    elif weapon == "spear":
        if wpose in ("strike1", "strike2", "windup"):
            reach = {"windup": 0, "strike1": 5, "strike2": 9}.get(wpose, 3)
            ty = top + 10
            sx = cx + 1 + reach
            ex = cx + 11 + reach
            img.line(sx, ty, ex, ty, WOOD_L, 2)
            img.poly([(ex, ty - 1), (ex + 4, ty + 1), (ex, ty + 3)], STONE_L)
            if wpose == "strike2":
                for k in range(3):
                    img.line(ex - 2 - k * 3, ty - 3 - k, ex - 6 - k * 3, ty - 3 - k, rgba("#fff2c0", 180 - k * 40), 1)
        elif wpose in ("work_hit",):
            img.line(cx + 4, top + 8, cx + 12, top + 15, WOOD_L, 2)
            img.poly([(cx + 12, top + 14), (cx + 15, top + 17), (cx + 11, top + 18)], STONE_L)
        else:
            img.line(hand_x, top + 8, hand_x, feet_y - 1, WOOD_L, 2)
            img.poly([(hand_x - 1, top + 3), (hand_x + 1, top - 1), (hand_x + 3, top + 3)], STONE_L)
    elif weapon == "bow":
        bcx = cx + 7 + lean
        bcy = top + 11 + int(round(p["arm"] * 1.5))
        if wpose in ("windup", "strike1"):
            # drawing the string
            pull = 4 if wpose == "strike1" else 1
            bcx -= 1
            for i in range(-7, 8):
                x = bcx + int(round(2.4 * math.cos(i / 7.0 * math.pi / 2)))
                img.set(x, bcy + i, WOOD_L)
            img.line(bcx + 2, bcy - 7, bcx + 2 - pull, bcy, CREAM, 1)
            img.line(bcx + 2 - pull, bcy, bcx + 2, bcy + 7, CREAM, 1)
            if pull > 2:
                img.line(bcx - pull, bcy, bcx + 7, bcy, WOOD_L, 1)
                img.set(bcx + 8, bcy, STONE_L)
        elif wpose == "strike2":
            for i in range(-7, 8):
                x = bcx + int(round(2.4 * math.cos(i / 7.0 * math.pi / 2)))
                img.set(x, bcy + i, WOOD_L)
            img.line(bcx + 2, bcy - 7, bcx + 2, bcy + 7, CREAM, 1)
            img.line(bcx + 5, bcy, bcx + 14, bcy, STONE_L, 1)
            img.poly([(bcx + 14, bcy - 1), (bcx + 16, bcy), (bcx + 14, bcy + 1)], STONE_L)
        else:
            for i in range(-7, 8):
                x = bcx + int(round(2.4 * math.cos(i / 7.0 * math.pi / 2)))
                img.set(x, bcy + i, WOOD_L)
            img.line(bcx + 2, bcy - 7, bcx + 2, bcy + 7, CREAM, 1)
        # quiver
        img.line(cx - 5 + lean, top + 6, cx - 7 + lean, top + 12, WOOD_D, 2)
        img.set(cx - 7 + lean, top + 5, CREAM)
    elif weapon == "shield":
        # shield bash / brace animation
        if wpose in ("strike1", "strike2"):
            img.disc(cx - 8 + p["shield_dx"] + 3, top + 11, 5.2, BRONZE)
            img.disc(cx - 8 + p["shield_dx"] + 3, top + 11, 4.0, RED)
            for k in range(3):
                img.line(cx + 1 + k * 2, top + 5 - k, cx + 4 + k * 2, top + 4 - k, rgba("#fff2c0", 170), 1)
        else:
            img.line(cx + 7 + lean, top + 7, cx + 8 + lean, top + 14, STONE_D, 1)
    elif weapon == "flute":
        if wpose in ("cast", "work_high", "work_hit", "work_raise", "work_recover"):
            img.line(cx + 4 + lean, top + 6, cx + 11 + lean, top + 9, WOOD_L, 2)
            img.rect(cx + 10 + lean, top + 8, 2, 3, GOLD)
            if frame % 2 == 0:
                img.set(cx + 13 + lean, top + 4, CREAM)
                img.set(cx + 14 + lean, top + 7, GOLD)
        else:
            img.line(hand_x, top + 5, hand_x + 4, top + 12, WOOD_L, 2)
            img.rect(hand_x + 3, top + 11, 2, 2, GOLD)
    elif weapon == "staff":
        gem = spec.get("staff_gem", GOLD)
        if wpose in ("cast", "work_high", "work_raise", "work_hit", "work_recover"):
            sx = cx + 9 + lean
            img.line(sx, feet_y - 1, sx, top - 2, WOOD_L, 2)
            sy = top - 3
            if wpose in ("cast", "work_high", "work_hit"):
                sy = top - 4
            img.disc(sx, sy, 3, gem)
            img.disc(sx, sy, 1.5, CREAM)
            if wpose == "cast":
                for k in range(3):
                    a = TAU * (p["glow"] + k / 3.0)
                    img.set(int(round(sx + math.cos(a) * 4)), int(round(sy + math.sin(a) * 4)), CREAM)
            elif wpose == "work_hit":
                img.set(sx + 3, sy - 2, CREAM)
                img.set(sx - 3, sy + 1, gem)
        else:
            sx = cx + 8 + lean
            img.line(sx, feet_y - 1, sx, top + 2, WOOD_L, 2)
            if frame % 2 == 0:
                img.disc(sx, top + 1, 2.4, gem)
                img.set(sx - 1, top, CREAM)
            else:
                img.disc(sx, top + 1, 2.0, gem)
    elif tool:
        _draw_tool(img, tool, hand_x + 1, hand_y + 1, wpose, frame)
    # Bow / staff draw order leaves hand visible; add small hand dot
    img.set(hand_x - 1, hand_y, SKIN_D)


def draw_death_humanoid(img, spec, frame):
    body = spec["body"]
    cloak = spec["cloak"]
    helmet = spec["helmet"]
    crest = spec.get("crest")
    shield = spec.get("shield")
    shield_rim = spec.get("shield_rim")
    cx = 16
    if frame == 0:
        # Stagger back
        p = dict(bob=1, lean=-2, stride=-0.4, arm=-0.6, wpose="recover", shield_dy=1, shield_dx=-1, crest=-1, glow=0.5)
        # inline pose by temporarily using a small helper draw
        _draw_stagger(img, spec, cx, 31, lean=-2, bob=1, arm=-1.0)
    elif frame == 1:
        # Kneeling
        img.ellipse(cx, 29, 9, 2.5, (0, 0, 0, 70))
        img.rect(cx - 5, 18, 10, 8, body)
        img.rect(cx - 5, 24, 10, 2, cloak)
        img.line(cx - 4, 24, cx - 7, 29, SKIN_D, 2)
        img.line(cx + 3, 24, cx + 7, 29, SKIN_D, 2)
        img.disc(cx - 1, 14, 3.2, SKIN)
        img.rect(cx - 4, 11, 7, 2, helmet)
        img.rect(cx - 4, 13, 2, 3, helmet)
        if crest:
            img.rect(cx - 2, 9, 4, 3, crest)
        if shield:
            img.disc(cx - 8, 21, 4.5, shield_rim)
            img.disc(cx - 8, 21, 3.4, shield)
        img.line(cx + 7, 15, cx + 11, 25, STONE_L, 2)
    elif frame == 2:
        # Falling sideways
        img.ellipse(18, 27, 9, 2.5, (0, 0, 0, 70))
        img.poly([(8, 18), (18, 16), (25, 22), (18, 27), (9, 24)], body)
        img.poly([(10, 23), (20, 24), (18, 28), (9, 26)], cloak)
        img.disc(25, 17, 3.2, SKIN)
        img.rect(23, 13, 6, 2, helmet)
        if crest:
            img.rect(25, 11, 3, 3, crest)
        if shield:
            img.disc(7, 20, 4.5, shield_rim)
            img.disc(7, 20, 3.4, shield)
        img.line(27, 24, 14, 12, STONE_L, 2)
        img.rect(5, 26, 3, 2, WOOD_D)
    else:
        # Lying on the ground, slightly settled on the last frame
        dy = 0 if frame == 3 else 1
        img.ellipse(16, 28, 12, 2.4, (0, 0, 0, 70))
        img.poly([(6, 24), (16, 21 + dy), (25, 24), (24, 28), (12, 28), (6, 27)], body)
        img.poly([(14, 22 + dy), (24, 24), (23, 27), (15, 27)], cloak)
        img.line(6, 25 + dy, 2, 23 + dy, SKIN_D, 2)
        img.line(11, 27, 8, 29, SKIN_D, 2)
        img.disc(25, 22 + dy, 3.2, SKIN)
        img.rect(23, 19 + dy, 6, 2, helmet)
        img.rect(27, 21 + dy, 2, 3, helmet)
        if crest:
            img.rect(25, 17 + dy, 4, 2, crest)
        if shield:
            img.disc(8, 20 + dy, 4.5, shield_rim)
            img.disc(8, 20 + dy, 3.4, shield)
            img.disc(8, 20 + dy, 1.2, GOLD)
        img.line(28, 27, 18, 29, WOOD_L, 2)
        img.poly([(18, 28), (15, 29), (18, 30)], STONE_L)
        if frame == 4:
            for dx, dy2, col in ((12, 22, WOOD_L), (19, 19, STONE_D), (26, 25, GOLD)):
                img.set(dx, dy2 + dy, col)


def _draw_stagger(img, spec, cx, feet_y, lean, bob, arm):
    """Frame 0 of death: a backward lean using the regular actor renderer."""
    tmp = Img(32, 32)
    # Build a pose by temporarily overriding _pose_for output.
    original = _pose_for

    def custom(clip, frame):
        return dict(bob=bob, lean=lean, stride=-0.4, arm=arm, wpose="recover", shield_dy=1, shield_dx=-1,
                    crest=-1, glow=0.5)

    globals()["_pose_for"] = custom
    try:
        draw_humanoid(tmp, spec, "idle", 1, cx, feet_y)
    finally:
        globals()["_pose_for"] = original
    # Add a few stagger marks / dust
    tmp.set(4, 26, STONE_L)
    tmp.set(27, 27, rgba("#d9c9a3", 180))
    for y in range(32):
        for x in range(32):
            if tmp.px[y][x][3] > 0:
                img.px[y][x] = tmp.px[y][x]


# ---------------------------------------------------------------------------
# Special units: battering ram and sacred panther
# ---------------------------------------------------------------------------
def draw_ram(img, clip, frame):
    cx = 24
    shadow = rgba("#000000", 70)
    img.ellipse(cx, 29, 20, 2.6, shadow)
    if clip == "death" and frame >= 3:
        # Collapsed ram
        tilt = 2 if frame == 3 else 3
        img.rect(5, 22 + tilt, 38, 4, WOOD_D)
        img.rect(10, 25, 26, 3, WOOD)
        img.poly([(9, 22 + tilt), (15, 14 + tilt), (34, 16 + tilt), (40, 22 + tilt)], shade(RED, 0.7))
        img.disc(10, 28, 3, WOOD_D)
        img.disc(38, 28, 3, WOOD_D)
        img.rect(34, 23, 8, 4, STONE_D)
        for k in range(4):
            img.set(12 + k * 7, 20 + (k % 2), rgba("#b9b2a1", 150))
        return
    phase = TAU * frame / (5.0 if clip == "walk" else 4.0)
    bob = -int(round(abs(math.sin(phase)) * 0.8)) if clip in ("walk", "work") else 0
    body_y = 14 + bob
    # Cover / roof
    img.poly([(8, body_y + 4), (14, body_y - 5), (36, body_y - 5), (42, body_y + 4)], RED)
    img.poly([(14, body_y - 5), (25, body_y - 9), (36, body_y - 5)], RED_D)
    # Wavy cover trim
    wob = int(round(math.sin(phase) * 1.2))
    img.rect(8 + wob, body_y + 3, 34, 2, RED_L)
    # Chassis
    img.rect(4, body_y + 6, 40, 4, WOOD_D)
    img.rect(8, body_y + 10, 32, 3, WOOD)
    # Ram log and bronze head
    offset = 0
    if clip in ("walk", "work"):
        offset = int(round(math.sin(phase) * 2))
    elif clip == "attack":
        offset = [-4, -5, 4, 2][frame % 4]
    elif clip == "cast":
        offset = 1
    img.rect(8 + offset, body_y + 8, 34, 4, WOOD_L)
    img.rect(36 + offset, body_y + 6, 7, 8, STONE_D)
    img.rect(37 + offset, body_y + 7, 4, 3, BRONZE)
    if clip == "attack" and frame == 2:
        for k in range(4):
            img.set(41 + k * 2, body_y + 5 + k, rgba("#fff2c0", 200 - k * 35))
            img.set(42 + k * 2, body_y + 7 - k, rgba("#fff2c0", 160 - k * 30))
    # Wheels with rotating spokes
    wheel_phase = phase if clip in ("walk", "work") else (TAU * frame / 4.0)
    for wx in (10, 20, 31, 41):
        img.disc(wx, 28, 4, WOOD_D)
        img.disc(wx, 28, 2.6, WOOD)
        for k in range(4):
            a = wheel_phase + k * math.pi / 2.0
            img.line(wx, 28, wx + int(round(math.cos(a) * 3.2)), 28 + int(round(math.sin(a) * 3.2)), WOOD_D, 1)
        img.disc(wx, 28, 1.1, GOLD_D)
    # Crew silhouettes peeking under cover
    for i, hx in enumerate((17, 29)):
        img.disc(hx, body_y + 3, 2.2, SKIN)
        img.rect(hx - 2, body_y + 1, 4, 2, BRONZE)
    # Dust / motion for walk and attack
    if clip == "walk":
        img.set(2 + frame % 2, 30, rgba("#d9c9a3", 160))
        img.set(45 - frame % 2, 30, rgba("#d9c9a3", 150))
    if clip == "work":
        img.set(15 + (frame % 3), body_y - 8, STONE_L)
        img.set(31 - (frame % 2), body_y - 9, CREAM)
    if clip == "cast":
        ga = TAU * frame / 4.0
        blend_ellipse(img, 24, 26, 18, 6, rgba("#ffe08a", 92))
        for k in range(4):
            a = ga + k * math.pi / 2.0
            img.set(int(round(24 + math.cos(a) * 16)), int(round(26 + math.sin(a) * 5)), GOLD)


def draw_panther(img, clip, frame):
    if clip == "death":
        return draw_panther_death(img, frame)
    cx, cy = 16, 22
    ph = TAU * frame / 4.0
    if clip == "idle":
        bob = int(round(math.sin(ph) * 0.6))
        stride = 0.0
        tail = int(round(math.sin(ph) * 2.0))
        head_dy = 0
        jaw = 0
    elif clip == "walk":
        stride = math.sin(TAU * frame / 6.0)
        bob = -int(round(abs(math.cos(TAU * frame / 6.0)) * 1.0))
        tail = int(round(math.sin(TAU * frame / 6.0 + 1.0) * 2.0))
        head_dy = 0
        jaw = 0
    elif clip == "attack":
        lunge = [-2, 0, 2, 1][frame % 4]
        cx += lunge
        cy -= 1 if frame in (1, 2) else 0
        stride = 0.8 if frame == 2 else -0.4
        bob = -1 if frame == 2 else 0
        tail = -2 if frame == 2 else 2
        head_dy = -1 if frame == 2 else 0
        jaw = 1 if frame in (1, 2) else 0
    elif clip == "work":
        stride = 0.0
        bob = int(round(math.sin(TAU * frame / 4.0) * 1.0))
        tail = int(round(math.cos(TAU * frame / 4.0) * 2.0))
        head_dy = 1 + (frame % 2)
        jaw = 1 if frame == 2 else 0
    else:  # cast
        bob = -1
        stride = 0.0
        tail = int(round(math.sin(ph) * 2.0))
        head_dy = -1
        jaw = 1
    img.ellipse(cx, 29, 10, 2.2, (0, 0, 0, 70))
    body_c = rgba("#2b2b30")
    dark = rgba("#141418")
    gold = GOLD
    # Tail
    for i in range(6):
        tx = cx - 8 - i
        ty = cy - 2 + tail + int(round(math.sin(ph + i * 0.7) * 1.2))
        img.set(tx, ty, body_c)
    # Legs
    l1 = cx - 5 + int(round(stride * 2.0))
    l2 = cx + 4 - int(round(stride * 2.0))
    img.line(cx - 4, cy + 4, l1, 28, dark, 2)
    img.line(cx + 3, cy + 4, l2, 28, dark, 2)
    img.line(cx - 1, cy + 4, cx - 2 - int(round(stride * 2.0)), 28, body_c, 2)
    img.line(cx + 2, cy + 4, cx + 3 + int(round(stride * 2.0)), 28, body_c, 2)
    img.rect(l1 - 1, 27, 3, 2, gold)
    img.rect(l2 - 1, 27, 3, 2, gold)
    # Body
    img.ellipse(cx, cy, 8.5, 4.6, body_c)
    img.ellipse(cx + 1, cy - 1, 5.5, 2.4, rgba("#3a3a42"))
    # Head
    hx, hy = cx + 8, cy - 3 + head_dy + bob
    img.disc(hx, hy, 3.4, body_c)
    img.poly([(hx - 2, hy - 3), (hx - 4, hy - 6), (hx, hy - 3)], body_c)
    img.poly([(hx + 1, hy - 3), (hx + 3, hy - 6), (hx + 3, hy - 1)], body_c)
    img.set(hx + 1, hy - 1, gold)
    img.set(hx + 2, hy, BLACK)
    if jaw:
        img.line(hx + 2, hy + 2, hx + 5, hy + 3, CREAM, 1)
    if clip == "cast":
        for k in range(4):
            a = TAU * (k / 4.0 + frame / 4.0)
            img.set(int(round(cx + math.cos(a) * 9)), int(round(cy + math.sin(a) * 4)), gold)
        blend_ellipse(img, cx, cy + 2, 12, 4.5, rgba("#ffd166", 70))
    # Highlights
    img.set(cx - 3, cy - 3, rgba("#6a6a74"))
    img.set(cx + 2, cy - 3, rgba("#6a6a74"))


def draw_panther_death(img, frame):
    img.ellipse(16, 28, 10, 2.2, (0, 0, 0, 70))
    body_c = rgba("#2b2b30")
    dark = rgba("#141418")
    if frame == 0:
        img.ellipse(15, 23, 8, 4.5, body_c)
        img.disc(23, 20, 3.2, body_c)
        img.line(11, 25, 9, 29, dark, 2)
        img.line(19, 25, 20, 29, dark, 2)
        img.set(24, 19, GOLD)
    elif frame == 1:
        img.ellipse(16, 26, 8.5, 3.6, body_c)
        img.disc(24, 24, 3.0, body_c)
        img.line(11, 26, 7, 29, dark, 2)
        img.line(18, 27, 21, 29, dark, 2)
        img.set(25, 23, GOLD)
    else:
        dy = 0 if frame < 4 else 1
        img.ellipse(16, 27 + dy, 11, 3.0, body_c)
        img.disc(26, 25 + dy, 3.0, body_c)
        img.line(7, 26 + dy, 3, 28 + dy, dark, 2)
        img.line(14, 28 + dy, 12, 30, dark, 2)
        img.set(27, 24 + dy, rgba("#4a4a52"))
        if frame == 4:
            img.set(22, 22, GOLD)
            img.set(11, 29, rgba("#d9c9a3", 170))


# ---------------------------------------------------------------------------
# Unit sheet generation
# ---------------------------------------------------------------------------
def _paste_directional_unit(sheet, cell, col, clip_row, direction, cell_w, cell_h):
    row = direction * UNIT_CLIP_ROWS + clip_row
    paste_cell(sheet, cell, col * cell_w, row * cell_h)


def build_unit_sheets():
    os.makedirs(UNIT_DIR, exist_ok=True)
    spec_map = art.unit_specs()
    clips = ("idle", "walk", "attack", "work", "death", "cast")
    for name, spec in spec_map.items():
        sheet = Img(48 * UNIT_COLS, 48 * UNIT_ROWS)
        dynamic = name in DYNAMIC_EQUIPMENT_UNITS
        for direction in range(UNIT_DIRECTIONS):
            for clip_row, clip in enumerate(clips):
                frames = 6 if clip == "walk" else (5 if clip == "death" else 4)
                for f in range(frames):
                    cell = Img(48, 48)
                    if clip == "death":
                        art.draw_actor_death_frame(cell, spec, f, direction)
                    else:
                        art.draw_actor_frame(cell, spec, clip, f, direction, show_equipment=not dynamic)
                    _paste_directional_unit(sheet, cell, f, clip_row, direction, 48, 48)
        sheet.save_bmp(os.path.join(UNIT_DIR, name + "_sheet.bmp"))

    # Battering ram: 64x48 frames with the same five canonical directions.
    ram = Img(64 * UNIT_COLS, 48 * UNIT_ROWS)
    for clip_row, clip in enumerate(clips):
        frames = 6 if clip == "walk" else (5 if clip == "death" else 4)
        base_cells = []
        for f in range(frames):
            cell = Img(64, 48)
            art.draw_ram_frame(cell, "sparta", clip, f)
            base_cells.append(cell)
        for direction in range(UNIT_DIRECTIONS):
            for f, base_cell in enumerate(base_cells):
                cell = base_cell if direction == 0 else art.directional_transform(base_cell, direction, back=direction >= 3)
                _paste_directional_unit(ram, cell, f, clip_row, direction, 64, 48)
    ram.save_bmp(os.path.join(UNIT_DIR, "u_battering_ram_sheet.bmp"))

    # Sacred panther: 48x48 frames with all canonical directions.
    panther = Img(48 * UNIT_COLS, 48 * UNIT_ROWS)
    for clip_row, clip in enumerate(clips):
        frames = 6 if clip == "walk" else (5 if clip == "death" else 4)
        base_cells = []
        for f in range(frames):
            cell = Img(48, 48)
            art.draw_panther_frame(cell, clip, f)
            base_cells.append(cell)
        for direction in range(UNIT_DIRECTIONS):
            for f, base_cell in enumerate(base_cells):
                cell = base_cell if direction == 0 else art.directional_transform(base_cell, direction, back=direction >= 3)
                _paste_directional_unit(panther, cell, f, clip_row, direction, 48, 48)
    panther.save_bmp(os.path.join(UNIT_DIR, "u_sacred_panther_sheet.bmp"))
    print("  unit sheets:", len(spec_map) + 2, "x", UNIT_DIRECTIONS, "directions")


def build_equipment_sheets():
    """Generates one 6x30 overlay sheet per equipment piece so each weapon/shield animates distinctly."""
    os.makedirs(UNIT_DIR, exist_ok=True)
    data = json.load(open(os.path.join(ASSETS, "Data", "gamedata.json"), encoding="utf-8"))
    equipment = data.get("equipment", [])
    clips = ("idle", "walk", "attack", "work", "death", "cast")
    for item in equipment:
        eid = item.get("id", "")
        if not eid:
            continue
        is_shield = item.get("kind") == "shield"
        spec = {"skin": SKIN, "weapon": eid} if not is_shield else {"skin": SKIN}
        if eid in ("short_bow", "long_bow"):
            spec["quiver"] = True
        sheet = Img(48 * UNIT_COLS, 48 * UNIT_ROWS)
        for direction in range(UNIT_DIRECTIONS):
            for clip_row, clip in enumerate(clips):
                frames = 6 if clip == "walk" else (5 if clip == "death" else 4)
                for f in range(frames):
                    cell = Img(48, 48)
                    if is_shield:
                        art.draw_actor_shield_frame(cell, spec, clip, f, direction, eid)
                    else:
                        art.draw_actor_weapon_frame(cell, spec, clip, f, direction, eid)
                    _paste_directional_unit(sheet, cell, f, clip_row, direction, 48, 48)
        sheet.save_bmp(os.path.join(UNIT_DIR, "e_" + eid + "_sheet.bmp"))
    print("  equipment overlay sheets:", len(equipment))


# ---------------------------------------------------------------------------
# Building overlay animations (base BMP + procedural living details)
# ---------------------------------------------------------------------------
def _flag(img, x, y, w, h, color, phase, wave=1.0):
    img.rect(x, y - 1, 2, h + 3, WOOD_D)
    for i in range(w):
        off = int(round(math.sin(phase + i * 1.1) * 1.3 * wave * (i / max(1, w - 1))))
        col = color if (i // 2) % 2 == 0 else shade(color, 0.82)
        img.rect(x + 2 + i, y + off, 1, h, col)
        img.set(x + 2 + i, y + off, shade(color, 1.25))
        img.set(x + 2 + i, y + off + h - 1, shade(color, 0.6))
    img.rect(x, y - 3, 2, 3, GOLD)


def _flame(img, x, y, phase, size=1.0, active=False):
    """Small brazier/forge flame with 3 tongues."""
    base = 1.6 * size + (0.5 if active else 0.0)
    for k in range(3):
        off = int(round(math.sin(phase * TAU + k * 2.1) * 1.2))
        h = int(round((3 + 2 * size) + (1 if active else 0) + (k % 2)))
        col = (rgba("#ffd166") if k == 0 else rgba("#ff9f1c") if k == 1 else rgba("#e0532a"))
        blend_ellipse(img, x + (k - 1) * base * 0.8, y - h * 0.4, 1.3 * size, h * 0.55, col)
        blend_px(img, x + (k - 1) * int(base) + off, y - h, rgba("#fff3b0", 190))
    blend_ellipse(img, x, y, 2.2 * size, 1.3 * size, rgba("#ffcf4a", 180))


def _smoke(img, x, y, phase, active=False, count=3):
    for k in range(count):
        p = (phase + k / count) % 1.0
        px = x + int(round(math.sin((phase + k) * TAU) * 2.5))
        py = y - int(round(p * (7 + (2 if active else 0))))
        r = 1.4 + p * (2.2 + (0.6 if active else 0))
        a = int(130 * (1.0 - p * 0.75))
        blend_disc(img, px, py, r, rgba("#c8c8c4", a))


def _sparkle(img, x, y, phase, color, size=1, active=False):
    if size <= 0:
        return
    a = int(200 + 50 * math.sin(phase * TAU))
    col = (color[0], color[1], color[2], a)
    img.rect(x, y, 1, 1, col)
    if size >= 2:
        img.set(x - 1, y, col)
        img.set(x + 1, y, col)
        img.set(x, y - 1, col)
        img.set(x, y + 1, col)
    if active and size >= 2:
        img.set(x, y, CREAM)


def _crop_row(img, x0, x1, y0, y1, phase, active=False, color=GREEN_FIELD, count=6):
    for i in range(count):
        x = int(round(x0 + (x1 - x0) * i / max(1, count - 1)))
        sway = math.sin(phase * TAU + i * 0.9) * (1.2 + (0.4 if active else 0.0))
        top = y0 + int(round(sway))
        h = max(4, y1 - y0)
        img.line(x, y1, x + int(round(sway * 0.7)), top, shade(color, 0.85 + 0.15 * (i % 2)), 1)
        img.set(x + int(round(sway * 0.7)), top, GOLD if i % 3 == 0 else shade(color, 1.25))
        if active and i % 2 == 0:
            img.set(x + int(round(sway * 0.7)) + 1, top + 1, GOLD)


def _water_ripple(img, cx, cy, w, phase, active=False):
    for k in range(2):
        yy = cy + k * 3
        xoff = int(round(math.sin((phase + k * 0.4) * TAU) * 2))
        blend_line(img, cx - w // 2 + xoff, yy, cx + w // 2 - xoff, yy, rgba("#bfe6ff", 150), 1)
        if active:
            blend_px(img, cx + int(round(math.sin(phase * TAU) * (w // 3))), yy - 1, rgba("#f2fbff", 190))


def _building_kind(bid):
    if "war_animal_farm" in bid or "pinfold" in bid or bid in ("farm", "sheepfold", "healers_hut"):
        return "farm"
    if bid == "oasis":
        return "oasis"
    if bid in ("gold_mine", "gold_refinery", "gold_sieve"):
        return "mine"
    if bid in ("workshop", "siege_workshop", "hall_of_records", "house_of_knowledge"):
        return "workshop"
    if bid in ("archery_range", "egyptian_archery_range"):
        return "range"
    if bid in ("barracks", "persian_barracks", "egyptian_barracks"):
        return "barracks"
    if bid in ("storehouse", "granary", "persian_wood_storehouse", "persian_food_storehouse",
               "wood_storage", "food_storage"):
        return "storehouse"
    if bid in ("persian_ritual_hall", "egyptian_temple", "oracle", "sanctuary", "fire_altar"):
        return "sanctuary"
    return "temple"


def build_building_sheets():
    os.makedirs(BUILDING_DIR, exist_ok=True)
    data = json.load(open(os.path.join(ASSETS, "Data", "gamedata.json"), encoding="utf-8"))
    buildings = data["buildings"]
    for bdef in buildings:
        bid = bdef["id"]
        faction = bdef.get("faction", "lacedaemonians")
        color, bright, trim = FACTION_COLORS.get(faction, FACTION_COLORS["lacedaemonians"])
        base_path = os.path.join(BUILDING_DIR, "b_" + bid + ".bmp")
        base_img = load_bmp(base_path)
        w, h = base_img.w, base_img.h
        fort = art.FORTIFICATION_KINDS.get(bid)
        if fort is not None:
            kind, faction_key, stone = fort
            sheet = Img(w * FORT_COLS, h * FORT_ROWS)
            for state in range(FORT_STATES):
                for mask in range(FORT_MASKS):
                    row = state * FORT_MASKS + mask
                    for col in range(FORT_COLS):
                        cell = art.Img(w, h)
                        art.paint_fortification_cell(cell, kind, faction_key, stone, mask, state, col)
                        paste_cell(sheet, cell, col * w, row * h)
            sheet.save_bmp(os.path.join(BUILDING_DIR, "b_" + bid + "_sheet.bmp"))
            continue
        top = top_opaque_y(base_img)
        kind = _building_kind(bid)
        sheet = Img(w * BUILD_COLS, h * BUILD_ROWS)
        # Render the animated idle/active frames once, then derive each 2.5D facade.
        base_frames = [[None for _ in range(BUILD_COLS)] for _ in range(BUILD_CLIP_ROWS)]
        for row in range(BUILD_CLIP_ROWS):
            active = row == 1
            for col in range(BUILD_COLS):
                ph = col / float(BUILD_COLS)
                img = copy_img(base_img)
                # Roof banner: every building flies its faction colour.
                fx = w // 2 + 2
                fy = max(4, top + 1)
                fw = max(5, min(11, w // 8))
                fh = max(4, min(7, h // 14))
                _flag(img, fx, fy, fw, fh, color, ph * TAU + (0.4 if active else 0.0), 1.0 + (0.35 if active else 0.0))
                img.rect(fx + 2, fy + 1, max(2, fw // 3), max(1, fh // 3), trim)
                if kind == "farm":
                    # swaying crops in the lower field band
                    _crop_row(img, 5, w - 5, h - 24, h - 5, ph, active, GREEN_FIELD, 7 if w >= 64 else 5)
                    if bid != "healers_hut":
                        # tiny grazing animal / sheep or camel shadow bobbing
                        ax = 12 + int(round(math.sin(ph * TAU) * (w * 0.25)))
                        ay = h - 16 + (1 if active and col % 2 == 0 else 0)
                        img.ellipse(ax, ay, 4, 2.3, rgba("#e8e0d0") if bid != "camel_pinfold" else rgba("#b98a52"))
                        img.disc(ax + 3, ay - 2, 1.8, rgba("#d8d0c0") if bid != "camel_pinfold" else rgba("#a67842"))
                        img.set(ax + 4, ay - 2, BLACK)
                elif kind == "oasis":
                    _water_ripple(img, w // 2, h - 14, w - 16, ph, active)
                    _water_ripple(img, w // 2 - 4, h - 8, w - 24, (ph + 0.5) % 1.0, active)
                    _crop_row(img, 4, w - 4, h - 30, h - 22, ph, active, rgba("#4f9048"), 5)
                elif kind == "mine":
                    # lantern glow at the entrance and gold glints
                    lx = w // 2 - 4 + int(round(math.sin(ph * TAU) * 1.2))
                    ly = h - 27
                    blend_disc(img, lx, ly, 3.0 + (1 if active else 0), rgba("#ffd166", 90))
                    img.rect(lx - 1, ly - 2, 3, 4, GOLD)
                    for k in range(3 if active else 2):
                        sx = 6 + int((base_math_hash(bid, k) * (w - 12)))
                        sy = h - 6 - int((base_math_hash(bid + "y", k) * 10))
                        s = 2 if ((col + k) % 3 == 0) else 1
                        _sparkle(img, sx, sy, ph + k * 0.37, GOLD, s, active)
                elif kind == "workshop":
                    # forge glow, sparks and chimney smoke
                    blend_ellipse(img, 23, h - 27, 9 + (2 if active else 0), 6, rgba("#ff9f1c", 80 if active else 48))
                    for k in range(4 if active else 2):
                        a = (ph + k * 0.25) % 1.0
                        _sparkle(img, 20 + int(round(math.sin(a * TAU) * 7)),
                                 h - 24 - int(round(a * 20)), a, GOLD if k % 2 == 0 else rgba("#ffb347"),
                                 2 if active else 1, active)
                    _flame(img, 23, h - 24, ph, 1.0, active)
                    cx = w - 24
                    cy = h - 78
                    if bid == "siege_workshop":
                        # wobbling siege arm / wheel highlight
                        wob = int(round(math.sin(ph * TAU) * (2.0 if active else 0.8)))
                        blend_line(img, 30, h - 16, 52, h - 48 + wob, rgba("#ffd166", 170), 1)
                        img.set(52, h - 48 + wob, CREAM)
                        blend_line(img, 17, h - 16, 24, h - 28, rgba("#ffbd59", 140), 1)
                    else:
                        _smoke(img, cx, max(3, top + 2), ph, active, 3)
                elif kind == "range":
                    # arrows flying from the shed toward the targets
                    y = h - 24
                    if active:
                        for k in range(2):
                            p = (ph + k * 0.5) % 1.0
                            ax = int(round(w * 0.42 + p * w * 0.48))
                            img.line(ax - 5, y, ax, y, WOOD_L, 1)
                            img.set(ax + 1, y, STONE_L)
                            img.set(ax, y - 1, STONE_L)
                    else:
                        p = ph
                        ax = int(round(w * 0.42 + p * w * 0.48))
                        img.line(ax - 4, y, ax, y, WOOD_L, 1)
                        img.set(ax + 1, y, STONE_L)
                    _flag(img, w - 48, top + 6, 6, 4, color, ph * TAU + 1.0, 1.1)
                    blend_disc(img, 58, h - 22, 4, rgba("#ffd166", 40 if not active else 80))
                elif kind == "barracks":
                    # spears / shields glint and training brazier
                    _flame(img, w // 2 - 16, h - 34, ph, 0.9, active)
                    _sparkle(img, 14, h - 30, ph, STONE_L, 2, active)
                    _sparkle(img, w - 14, h - 31, (ph + 0.4) % 1.0, GOLD, 2, active)
                    _smoke(img, w // 2, top + 3, ph, active, 2)
                elif kind == "storehouse":
                    # torches beside the door and dust motes around amphorae
                    _flame(img, w // 2 - 12, h - 30, ph, 0.8, active)
                    _flame(img, w // 2 + 12, h - 30, (ph + 0.5) % 1.0, 0.8, active)
                    _sparkle(img, 12, h - 14, ph, GOLD, 1, active)
                else:  # temple / palace / sanctuary
                    # twin torches, glowing sanctuary orb and drifting smoke
                    _flame(img, w // 2 - 12, h - 26, ph, 1.0 + (0.2 if w >= 96 else 0), active)
                    _flame(img, w // 2 + 12, h - 26, (ph + 0.5) % 1.0, 1.0 + (0.2 if w >= 96 else 0), active)
                    blend_disc(img, w // 2, top + max(3, (h - top) // 2), 4 + (1 if active else 0),
                               rgba("#ffe08a", 70 if active else 42))
                    _sparkle(img, w // 2, top + max(3, (h - top) // 2), ph, GOLD, 2, active)
                    if w >= 96:
                        # secondary roof standards
                        _flag(img, max(4, w // 2 - w // 4), top + 4 + (h - top) // 5, fw, fh, color,
                              (ph + 0.25) % 1.0 * TAU, 1.1 + (0.3 if active else 0.0))
                        _flag(img, min(w - fw - 6, w // 2 + w // 4 - 2), top + 4 + (h - top) // 5, fw, fh, color,
                              (ph + 0.65) % 1.0 * TAU, 1.1 + (0.3 if active else 0.0))
                    _smoke(img, w // 2 - w // 6, max(3, top + 2), ph, active, 2)
                    if kind == "sanctuary":
                        for k in range(3):
                            ang = TAU * (ph + k / 3.0)
                            _sparkle(img, w // 2 + int(round(math.cos(ang) * (w * 0.28))),
                                     top + (h - top) // 2 + int(round(math.sin(ang) * 5)), ph, bright, 2, active)
                base_frames[row][col] = img
        for direction in range(BUILD_DIRECTIONS):
            for row in range(BUILD_CLIP_ROWS):
                for col in range(BUILD_COLS):
                    cell = art.building_direction_variant(base_frames[row][col], direction)
                    paste_cell(sheet, cell, col * w, (direction * BUILD_CLIP_ROWS + row) * h)
        sheet.save_bmp(os.path.join(BUILDING_DIR, "b_" + bid + "_sheet.bmp"))
    print("  building sheets:", len(buildings))


def base_math_hash(text, k):
    """Small deterministic hash in [0,1)."""
    h = 2166136261
    for ch in text:
        h = ((h ^ ord(ch)) * 16777619) & 0xFFFFFFFF
    h = (h ^ (k * 2654435761)) & 0xFFFFFFFF
    return (h % 10007) / 10007.0


# ---------------------------------------------------------------------------
# Construction, props, arrow, world FX
# ---------------------------------------------------------------------------
def build_construction_sheet():
    base_img = load_bmp(os.path.join(PROP_DIR, "p_construction.bmp"))
    w, h = base_img.w, base_img.h
    sheet = Img(w * 4, h)
    for f in range(4):
        img = copy_img(base_img)
        ph = f / 4.0
        # pulsing lantern glow around the work-site marker
        sway = int(round(math.sin(ph * TAU) * 1.2))
        blend_disc(img, 32 + sway, 10, 5 + f * 0.8, rgba("#ffd166", 52 + f * 14))
        img.disc(32 + sway, 10, 1.7, art.GOLD_L)
        # pennant on the watch post
        _flag(img, 49, 5, 10, 6, RED, ph * TAU, 1.2)
        # hammer sparks / chips when the crew strikes mid-cycle
        if f == 2:
            for dx, dy, col in ((0, 0, CREAM), (3, -2, GOLD), (5, 2, STONE_L), (-2, 3, WOOD_L), (2, 5, CREAM)):
                img.set(38 + dx, 24 + dy, col)
            for dx, dy, col in ((0, 0, art.GOLD_L), (2, -1, CREAM), (-1, 2, GOLD)):
                img.set(15 + dx, 45 + dy, col)
        # dust puffs rising from the foundation
        blend_ellipse(img, 32, 57, 22 + f * 1.2, 5, rgba("#d9c9a3", 45 + f * 10))
        for k in range(4):
            px = 12 + k * 13 + int(round(math.sin((ph + k * 0.3) * TAU) * 3))
            py = 50 - ((f * 2 + k * 5) % 18)
            blend_px(img, px, py, rgba("#e6dcc6", 120))
        paste_cell(sheet, img, f * w, 0)
    sheet.save_bmp(os.path.join(PROP_DIR, "p_construction_sheet.bmp"))


def build_prop_sheets():
    # Tree: gentle canopy sway through row shifting.
    tree = load_bmp(os.path.join(PROP_DIR, "p_tree.bmp"))
    sheet = Img(tree.w * 4, tree.h)
    canopy_bottom = 34
    for f in range(4):
        ph = f / 4.0
        cell = copy_img(tree)
        for y in range(3, canopy_bottom):
            dx = int(round(math.sin(ph * TAU + y * 0.22) * (1.8 * (1.0 - y / float(tree.h)))))
            if dx == 0:
                continue
            row = tree.px[y]
            new_row = list(row)
            for x in range(tree.w):
                if 20 <= x <= 28 and y >= 24:
                    new_row[x] = row[x]
                    continue
                src_x = x - dx
                if 0 <= src_x < tree.w:
                    new_row[x] = row[src_x]
                else:
                    new_row[x] = (0, 0, 0, 0)
            cell.px[y] = new_row
        # drifting leaf / fruit sparkles
        lx = 12 + int(round(math.sin(ph * TAU) * 6))
        ly = 12 + int(round(ph * 20))
        cell.set(lx, ly, rgba("#9fe06e"))
        cell.set(lx + 1, ly + 1, rgba("#d8f2a0"))
        paste_cell(sheet, cell, f * tree.w, 0)
    sheet.save_bmp(os.path.join(PROP_DIR, "p_tree_sheet.bmp"))

    # Gold deposit: twinkling veins.
    gold = load_bmp(os.path.join(PROP_DIR, "p_gold.bmp"))
    sheet = Img(gold.w * 4, gold.h)
    vein_pts = ((15, 23), (22, 23), (31, 22), (36, 22), (21, 30), (27, 30), (41, 27))
    for f in range(4):
        cell = copy_img(gold)
        for k, (gx, gy) in enumerate(vein_pts):
            if (f + k) % 4 == 0:
                _sparkle(cell, gx, gy, 0.25, GOLD, 2)
            elif (f + k) % 4 == 2:
                cell.set(gx, gy, CREAM)
                cell.set(gx - 1, gy, art.GOLD_L)
        paste_cell(sheet, cell, f * gold.w, 0)
    sheet.save_bmp(os.path.join(PROP_DIR, "p_gold_sheet.bmp"))

    # Hunting animal: breathing bob, antler glint and grass sway.
    hunt = load_bmp(os.path.join(PROP_DIR, "p_hunt.bmp"))
    sheet = Img(hunt.w * 4, hunt.h)
    for f in range(4):
        dx = (0, 1, 0, -1)[f]
        cell = Img(hunt.w, hunt.h)
        for y in range(hunt.h):
            for x in range(hunt.w):
                c = hunt.px[y][x]
                if c[3] > 0:
                    sx = x - dx if 12 <= x <= 40 and 8 <= y < 33 else x
                    sx = max(0, min(hunt.w - 1, sx))
                    cell.px[y][sx] = c
        if f == 1:
            cell.set(43, 1, rgba("#fff2b0"))
            cell.set(44, 2, rgba("#fff2b0"))
        if f == 3:
            cell.set(44, 8, rgba("#bfe6ff"))
        for k in range(3):
            gx = 6 + k * 2 + (f % 2)
            cell.line(gx, 36, gx + 1, 32, rgba("#4f8b3b"), 1)
            cell.set(gx + 1, 31, rgba("#7eb858"))
        paste_cell(sheet, cell, f * hunt.w, 0)
    sheet.save_bmp(os.path.join(PROP_DIR, "p_hunt_sheet.bmp"))

    # Water shoreline sheet (overlay frames, transparent background).
    water = Img(32 * 4, 32)
    for f in range(4):
        cell = Img(32, 32)
        ph = f / 4.0
        for k in range(3):
            y = 7 + k * 9
            wob = int(round(math.sin((ph + k * 0.3) * TAU) * 2.5))
            blend_line(cell, 2 + wob, y, 29 - wob, y, rgba("#6aa6cf", 120), 1)
            blend_line(cell, 5 - wob, y + 2, 24 + wob, y + 2, rgba("#bfe6ff", 80), 1)
        for k in range(3):
            gx = int(round((k * 11 + 5 + ph * 32) % 32))
            gy = 10 + k * 7
            glint = int((f + k) % 4)
            if glint == 0:
                _sparkle(cell, gx, gy, 0, rgba("#e8f7ff"), 1)
            else:
                cell.set(gx, gy, rgba("#d9f2ff", 170))
        paste_cell(water, cell, f * 32, 0)
    water.save_bmp(os.path.join(PROP_DIR, "p_water_sheet.bmp"))

    # Arrow flight sheet 16x6 (lightly glowing trail).
    arrow = load_bmp(os.path.join(PROP_DIR, "p_arrow.bmp"))
    sheet = Img(arrow.w * 4, arrow.h)
    for f in range(4):
        cell = copy_img(arrow)
        # feather shimmer / trail pixels behind the shaft
        if f % 2 == 0:
            cell.set(0, 2, CREAM)
            cell.set(0, 4, rgba("#e6dcc6", 180))
        else:
            cell.set(1, 4, CREAM)
            cell.set(0, 3, rgba("#e6dcc6", 140))
        cell.set(14 - (f % 2), 3, rgba("#fff2b0"))
        paste_cell(sheet, cell, f * arrow.w, 0)
    sheet.save_bmp(os.path.join(PROP_DIR, "p_arrow_sheet.bmp"))
    print("  prop/construction sheets: 7")
    import animal_art
    animal_art.build_species_sheets(PROP_DIR)
    print("  animal species sheets: 6")


# Effect rows: (name, fps, loop)
EFFECT_ROWS = [
    ("slash", 16, False),
    ("thrust", 16, False),
    ("chop", 14, False),
    ("mine", 14, False),
    ("hammer", 14, False),
    ("hoe", 12, False),
    ("block", 14, False),
    ("impact", 16, False),
    ("dust", 10, False),
    ("smoke", 6, True),
    ("fire", 10, True),
    ("heal", 8, True),
    ("poison", 8, True),
    ("burn", 10, True),
    ("stun", 8, True),
    ("armor_break", 8, True),
    ("aura", 8, True),
    ("bow", 16, False),
    ("carry_wood", 6, True),
    ("carry_gold", 6, True),
    ("carry_food", 6, True),
    ("stone", 14, False),
    ("orb", 12, False),
    ("wreck", 8, False),
]


def _draw_effect_row(img, name, f):
    ph = f / 4.0
    if name == "slash":
        # Diagonal white-gold cut arc that expands and fades.
        spread = 0.45 + f * 0.18
        for k in range(7):
            t = k / 6.0
            ang = -2.35 + t * 1.75
            r = 5 + f * 1.8
            x = int(round(16 + math.cos(ang) * r))
            y = int(round(16 + math.sin(ang) * r))
            blend_px(img, x, y, rgba("#fff2b0", 240 - f * 48))
            if k % 2 == 0:
                blend_px(img, x + 1, y + 1, rgba("#ffd166", 180 - f * 35))
        if f == 2:
            blend_line(img, 5, 24, 25, 8, rgba("#ffffff", 230), 1)
    elif name == "thrust":
        # Horizontal spear streak pointing right.
        start = 3 + f * 3
        end = min(31, start + 13)
        blend_line(img, start, 16, end, 16, rgba("#f2ead6", 230 - f * 40), 2 if f < 3 else 1)
        img.poly([(end - 1, 14), (end + 3, 16), (end - 1, 18)], rgba("#fff2b0", 230 - f * 40))
        for k in range(2):
            y = 13 + k * 6
            blend_line(img, max(0, start - 6), y, max(2, start - 1), y, rgba("#ffd166", 160 - f * 30), 1)
    elif name in ("chop", "mine", "hammer", "hoe"):
        # Tool swing + impact chips. Tool moves from up-right to centre.
        if f == 0:
            blend_line(img, 19, 7, 25, 3, rgba("#c9c2b0"), 2)
            blend_line(img, 20, 8, 25, 3, rgba("#d9c07a"), 2)
            blend_line(img, 23, 5, 28, 4, rgba("#e8e2d2"), 2)
        elif f == 1:
            blend_line(img, 19, 8, 25, 12, rgba("#c9c2b0"), 2)
            blend_line(img, 19, 9, 25, 13, rgba("#d9c07a"), 2)
            blend_line(img, 23, 12, 28, 15, rgba("#e8e2d2"), 2)
        elif f == 2:
            blend_line(img, 17, 11, 21, 18, rgba("#d9c07a"), 2)
            blend_line(img, 20, 17, 27, 22, rgba("#fff2c0"), 2)
            for k, (dx, dy, col) in enumerate(((3, -2, "#fff2b0"), (6, 1, "#d9c07a"), (0, 4, "#c9c2b0"),
                                               (-3, 1, "#ffd166"), (4, 4, "#ffffff"))):
                _sparkle(img, 22 + dx, 20 + dy, 0.25 if k % 2 else 0.75, rgba(col), 2 if k < 2 else 1)
        else:
            for k, (dx, dy) in enumerate(((4, 2), (6, -1), (2, 5), (-2, 3), (5, 4))):
                blend_px(img, 22 + dx + (f - 3) * 2, 20 + dy - (f - 3) * 2, rgba("#e6dcc6", 170 - f * 30))
    elif name == "block":
        # Shield disc flash and ring.
        r = 5 + f * 2
        blend_disc(img, 16, 16, r, rgba("#ffe08a", 150 - f * 30))
        blend_disc(img, 16, 16, max(1, r - 3), rgba("#b23a2f", 170 - f * 35))
        for k in range(8):
            a = TAU * k / 8.0
            blend_px(img, int(round(16 + math.cos(a) * (r + 2))), int(round(16 + math.sin(a) * (r + 2))),
                     rgba("#fff2c0", 230 - f * 45))
    elif name == "impact":
        r = 2 + f * 2.2
        for k in range(10):
            a = TAU * k / 10.0 + f * 0.2
            d = r + (k % 3)
            blend_disc(img, int(round(16 + math.cos(a) * d)), int(round(16 + math.sin(a) * d)),
                       2.0 - f * 0.35, rgba("#fff2b0" if k % 2 == 0 else "#ff9f1c", 240 - f * 45))
        blend_disc(img, 16, 16, max(1, 4 - f * 0.6), rgba("#ffffff", 220 - f * 40))
    elif name == "dust":
        for k in range(4):
            a = TAU * k / 4.0 + 0.3
            d = 3 + f * 2.4
            blend_disc(img, int(round(16 + math.cos(a) * d)), int(round(16 + math.sin(a) * d * 0.7)),
                       3.5 - f * 0.3, rgba("#d9c9a3", 130 - f * 28))
    elif name == "smoke":
        for k in range(3):
            p = (ph + k / 3.0) % 1.0
            blend_disc(img, 16 + int(round(math.sin(p * TAU + k) * 4)), 25 - int(round(p * 16)),
                       3.5 + p * 2.5, rgba("#d0d0cc", int(130 * (1.0 - p * 0.7))))
        blend_disc(img, 16, 16, 2, rgba("#e6e6e2", 80))
    elif name == "fire":
        _flame(img, 16, 25, ph, 2.0, True)
        for k in range(2):
            a = (ph + k * 0.5) % 1.0
            blend_px(img, 12 + int(round(math.sin(a * TAU) * 4)), 16 - int(round(a * 10)), rgba("#ffd166", 200))
    elif name == "heal":
        for k in range(4):
            p = (ph + k * 0.25) % 1.0
            x = 8 + k * 5 + int(round(math.sin(p * TAU) * 2))
            y = 26 - int(round(p * 18))
            col = rgba("#7ee08a", int(230 * (1.0 - p * 0.5)))
            img.rect(x, y - 2, 2, 5, col)
            img.rect(x - 2, y, 6, 2, col)
            img.set(x, y - 4, CREAM)
        blend_ellipse(img, 16, 24, 10, 3.5, rgba("#9ff0a8", 70))
    elif name == "poison":
        for k in range(4):
            p = (ph + k * 0.25) % 1.0
            bx = 8 + k * 5 + int(round(math.sin(p * TAU) * 2))
            by = 27 - int(round(p * 18))
            r = 1.5 + (1 - p)
            blend_disc(img, bx, by, r, rgba("#7ee08a" if k % 2 else "#b6f36f", int(210 * (1.0 - p * 0.4))))
            blend_px(img, bx - int(r * 0.4), by - int(r * 0.4), rgba("#efffd9", 180))
    elif name == "burn":
        for k in range(2):
            x = 12 + k * 8
            _flame(img, x + int(round(math.sin((ph + k * 0.5) * TAU) * 1.5)), 25, ph + k * 0.33, 1.2, True)
        for k in range(2):
            blend_px(img, 10 + k * 10, 9 + ((f + k) % 3), rgba("#ff9f1c", 190))
    elif name == "stun":
        for k in range(3):
            a = TAU * (ph + k / 3.0)
            x = int(round(16 + math.cos(a) * 8))
            y = int(round(10 + math.sin(a) * 3))
            _sparkle(img, x, y, 0.25 if k % 2 == 0 else 0.75, GOLD, 2)
        blend_ellipse(img, 16, 10, 9, 3, rgba("#ffd166", 50))
    elif name == "armor_break":
        for k in range(5):
            a = TAU * (ph + k / 5.0)
            d = 5 + f * 1.5
            x = int(round(16 + math.cos(a) * d))
            y = int(round(16 + math.sin(a) * d))
            img.poly([(x, y - 2), (x + 2, y), (x, y + 2), (x - 2, y)], rgba("#d9e6f2", 220 - f * 25))
        blend_ellipse(img, 16, 16, 5 + f, 3 + f * 0.5, rgba("#9fc2e0", 60))
    elif name == "aura":
        rad = 9 + math.sin(ph * TAU) * 1.5
        for k in range(16):
            a = TAU * k / 16.0
            blend_px(img, int(round(16 + math.cos(a) * rad)), int(round(20 + math.sin(a) * rad * 0.42)),
                     rgba("#ffe08a", 200))
        for k in range(4):
            a = TAU * (ph + k / 4.0)
            _sparkle(img, int(round(16 + math.cos(a) * rad * 0.6)),
                     int(round(18 + math.sin(a) * rad * 0.3)), ph, GOLD, 1)
    elif name == "bow":
        for i in range(-7, 8):
            x = 15 + int(round(2.4 * math.cos(i / 7.0 * math.pi / 2)))
            blend_px(img, x, 16 + i, rgba("#d9c07a", 230))
        pull = max(0, 4 - f * 2)
        blend_line(img, 17, 9, 17 - pull, 16, rgba("#f2ead6", 220), 1)
        blend_line(img, 17 - pull, 16, 17, 23, rgba("#f2ead6", 220), 1)
        if f >= 1:
            ax = 18 + f * 3
            blend_line(img, ax - 6, 16, ax, 16, rgba("#fff2c0", 230 - f * 35), 1)
            img.set(ax + 1, 16, rgba("#ffffff", 230))
    elif name == "carry_wood":
        bob = int(round(math.sin(ph * TAU) * 1.5))
        for k in range(3):
            img.ellipse(16, 20 + bob + k * 2, 8 - k, 2, WOOD if k % 2 == 0 else WOOD_D)
            img.disc(8 + k, 20 + bob + k * 2, 2, WOOD_L)
        img.rect(14, 16 + bob, 2, 12, CREAM)
    elif name == "carry_gold":
        bob = int(round(math.sin(ph * TAU) * 1.5))
        img.poly([(8, 25 + bob), (24, 25 + bob), (21, 15 + bob), (11, 15 + bob)], rgba("#8a7a54"))
        img.rect(11, 15 + bob, 10, 3, GOLD_D)
        for k, (gx, gy) in enumerate(((11, 17), (16, 14), (21, 18), (14, 21))):
            img.disc(gx, gy + bob, 2.2, GOLD)
            img.set(gx - 1, gy + bob - 1, CREAM)
    elif name == "carry_food":
        bob = int(round(math.sin(ph * TAU) * 1.5))
        img.poly([(8, 25 + bob), (24, 25 + bob), (21, 16 + bob), (11, 16 + bob)], rgba("#b98a52"))
        for k in range(4):
            img.disc(11 + k * 3, 15 + bob + (k % 2), 2, GOLD if k % 2 == 0 else rgba("#e6c36a"))
        img.rect(12, 18 + bob, 8, 2, WOOD_D)
    elif name == "stone":
        r = 3 + f * 2
        img.disc(16, 16 + f, r, rgba("#8d8779", 235 - f * 45))
        img.disc(14, 14 + f, max(1, r // 2), rgba("#b9b2a1", 235 - f * 45))
        for k in range(5):
            a = TAU * (f / 5.0 + k / 5.0)
            blend_px(img, int(round(16 + math.cos(a) * (5 + f * 3))), int(round(16 + math.sin(a) * (5 + f * 3))),
                     rgba("#d8d2c2", 210 - f * 40))
    elif name == "orb":
        rad = 5 + f * 2
        blend_ellipse(img, 16, 16, rad + 3, rad + 3, rgba("#ff7b2a", 85 - f * 15))
        img.disc(16, 16, rad, rgba("#ff9f1c", 240 - f * 35))
        img.disc(15, 15, max(1, rad // 2), rgba("#ffe08a", 245 - f * 30))
        for k in range(6):
            a = TAU * (f / 4.0 + k / 6.0)
            blend_px(img, int(round(16 + math.cos(a) * (rad + 3))), int(round(16 + math.sin(a) * (rad + 3))),
                     rgba("#ffd166", 220 - f * 40))
    elif name == "wreck":
        fade = 245 - f * 45
        img.poly([(4 + f, 20), (27 - f, 20), (22, 26), (9, 26)], rgba("#5f3c1c", fade))
        img.line(6, 18 + f, 26, 12 + f, rgba("#8b5a2b", fade), 2)
        img.line(10, 13, 22, 25, rgba("#b07a42", fade), 2)
        img.rect(15, 6 + f * 2, 2, 10, rgba("#5f3c1c", fade))
        for k in range(3):
            img.rect(5 + k * 9, 27, 6, 1, rgba("#3f82b4", 160 - f * 30))


def build_fx_sheet():
    os.makedirs(FX_DIR, exist_ok=True)
    sheet = Img(32 * EFFECT_COLS, 32 * len(EFFECT_ROWS))
    for row, (name, fps, loop) in enumerate(EFFECT_ROWS):
        for f in range(4):
            cell = art.Img(32, 32)
            art.draw_effect_row(cell, name, f)
            paste_cell(sheet, cell, f * 32, row * 32)
    sheet.save_bmp(os.path.join(FX_DIR, "fx_world.bmp"))




def _copy_sprite_frame(cell, base, dx, dy, scale_y=1.0, alpha=255, glow=None):
    """Pastes a static unit sprite into a 32x32 animation frame with a small transform."""
    src_h = max(1, int(round(base.h * scale_y)))
    for y in range(src_h):
        sy = min(base.h - 1, int(y / max(0.001, scale_y)))
        ty = dy + y
        if ty < 0 or ty >= cell.h:
            continue
        for x in range(base.w):
            r, g, b, a = base.get(x, sy)
            if a == 0:
                continue
            tx = dx + x
            if tx < 0 or tx >= cell.w:
                continue
            if alpha < 255:
                a = int(round(a * alpha / 255.0))
            if glow is not None:
                r = min(255, int(r * 0.75 + glow[0] * 0.25)); g = min(255, int(g * 0.75 + glow[1] * 0.25)); b = min(255, int(b * 0.75 + glow[2] * 0.25))
            cell.px[ty][tx] = (r, g, b, a)


def build_generic_unit_sheets():
    """Builds procedural 6x6 sheets for every non-humanoid unit using its base sprite."""
    data = json.load(open(os.path.join(ASSETS, "Data", "gamedata.json"), encoding="utf-8"))
    covered = {name[2:] if name.startswith("u_") else name for name in art.unit_specs().keys()} | {"battering_ram", "sacred_panther"}
    built = 0
    for u in data["units"]:
        uid = u["id"]
        if uid in covered:
            continue
        base_path = os.path.join(UNIT_DIR, "u_" + uid + ".bmp")
        if not os.path.exists(base_path):
            continue
        base = load_bmp(base_path)
        cw, ch = base.w, base.h
        sheet = Img(cw * UNIT_COLS, ch * UNIT_ROWS)
        for clip_row, clip in enumerate(("idle", "walk", "attack", "work", "death", "cast")):
            frames = 6 if clip == "walk" else (5 if clip == "death" else 4)
            base_cells = []
            for f in range(frames):
                cell = Img(cw, ch)
                phase = TAU * f / frames
                dx = 0; dy = 0; alpha = 255; sy = 1.0; glow = None
                if clip == "idle":
                    dy = int(round(0.6 * math.sin(phase)))
                elif clip == "walk":
                    dx = int(round(1.1 * math.sin(phase))); dy = -1 if f % 3 in (1, 2) else 0
                elif clip == "attack":
                    dx = (0, 2, 4, 1)[f]; dy = (1, 0, -1, 0)[f]; glow = (255, 120, 60)
                elif clip == "work":
                    dx = (0, 1, 2, 1)[f]; dy = (0, -1, 1, 0)[f]; glow = (255, 200, 90)
                elif clip == "death":
                    alpha = max(30, 255 - f * 50); sy = max(0.3, 1.0 - f * 0.17); dy = 2 + f * 2
                elif clip == "cast":
                    dy = int(round(0.5 * math.sin(phase))); glow = (140, 200, 255)
                _copy_sprite_frame(cell, base, dx, dy, sy, alpha, glow)
                base_cells.append(cell)
            for direction in range(UNIT_DIRECTIONS):
                for f, base_cell in enumerate(base_cells):
                    cell = base_cell if direction == 0 else art.directional_transform(base_cell, direction, back=direction >= 3)
                    _paste_directional_unit(sheet, cell, f, clip_row, direction, cw, ch)
        sheet.save_bmp(os.path.join(UNIT_DIR, "u_" + uid + "_sheet.bmp"))
        built += 1
    print("  generic unit sheets:", built, "x", UNIT_DIRECTIONS, "directions")



def main():
    build_unit_sheets()
    build_equipment_sheets()
    build_generic_unit_sheets()
    build_building_sheets()
    build_construction_sheet()
    build_prop_sheets()
    build_fx_sheet()
    print("Animation assets generated under", os.path.join(ASSETS, "Sprites"))


if __name__ == "__main__":
    main()
