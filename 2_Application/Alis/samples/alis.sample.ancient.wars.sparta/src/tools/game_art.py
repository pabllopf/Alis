#!/usr/bin/env python3
"""Refined procedural 2D pixel art for the Ancient Wars: Sparta sample.

The original reference game renders detailed 3D models; this module translates that visual
language into hand-crafted procedural pixel art: richer silhouettes, material shading,
faction emblems, readable weapons and armor, and world props that respect the 32 px tile scale.
All pixels are drawn deterministically from code; no external art is copied.
"""
import math
import os

import generate_assets as base

rgba = base.rgba
shade = base.shade


class Img(base.Img):
    """Image canvas whose pixel writes accept fractional coordinates."""

    def set(self, x, y, c):
        super().set(int(round(x)), int(round(y)), c)

    def get(self, x, y):
        return super().get(int(round(x)), int(round(y)))

# ---------------------------------------------------------------------------
# Palette extensions (warm bronze age tones, faction-specific materials)
# ---------------------------------------------------------------------------
CLEAR = (0, 0, 0, 0)
OUTLINE = rgba("#17120f")
BRONZE_L = rgba("#efc97a")
BRONZE_M = rgba("#b9863d")
BRONZE_D = rgba("#75501f")
GOLD_L = rgba("#ffe49a")
GOLD_M = rgba("#e4b545")
GOLD_D = rgba("#a37422")
WOOD_L = rgba("#b77e47")
WOOD_M = rgba("#8b5b30")
WOOD_D = rgba("#5b3a1e")
WOOD_XD = rgba("#382314")
STEEL_L = rgba("#f2f1ea")
STEEL_M = rgba("#b8bcc2")
STEEL_D = rgba("#727982")
IRON_D = rgba("#393d43")
SKIN_L = rgba("#f1c49d")
SKIN_M = rgba("#d39a6c")
SKIN_D = rgba("#9a6642")
SKIN_DD = rgba("#5d3c25")
RED_L = rgba("#dc5a49")
RED_M = rgba("#b23a2f")
RED_D = rgba("#7c261f")
RED_XD = rgba("#4f1916")
BLUE_L = rgba("#5b91dc")
BLUE_M = rgba("#3462ad")
BLUE_D = rgba("#234276")
BLUE_XD = rgba("#142847")
CYAN_L = rgba("#8fd3dd")
CYAN_M = rgba("#3c8aa0")
CYAN_D = rgba("#225365")
CREAM_L = rgba("#fff5de")
CREAM_M = rgba("#e8dbc0")
CREAM_D = rgba("#b5a689")
SAND_L = rgba("#f0d59a")
SAND_M = rgba("#d6b374")
SAND_D = rgba("#9c7a49")
SAND_XD = rgba("#6d5231")
STONE_L = rgba("#e3ddd0")
STONE_M = rgba("#b7b0a1")
STONE_D = rgba("#857f74")
STONE_XD = rgba("#514d46")
MORTAR = rgba("#39352f")
GREEN_L = rgba("#7eb858")
GREEN_M = rgba("#4f8b3b")
GREEN_D = rgba("#2f5f2a")
GREEN_XD = rgba("#1c3f21")
WATER_L = rgba("#8fd6e8")
WATER_M = rgba("#3f8fbe")
WATER_D = rgba("#26608f")
BLACK = rgba("#141214")
SHADOW = (0, 0, 0, 70)
ROCK_A = base.ROCK_A
ROCK_B = base.ROCK_B
ROCK_C = base.ROCK_C


# ---------------------------------------------------------------------------
# Low-level helpers
# ---------------------------------------------------------------------------
def add_outline(img, color=OUTLINE, threshold=150, max_alpha=28):
    """Adds a crisp 1 px silhouette outline around solid pixels (leaves glows untouched)."""
    solid = [[img.px[y][x][3] >= threshold for x in range(img.w)] for y in range(img.h)]
    edges = []
    for y in range(img.h):
        for x in range(img.w):
            if not solid[y][x]:
                continue
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < img.w and 0 <= ny < img.h and not solid[ny][nx] and img.px[ny][nx][3] <= max_alpha:
                    edges.append((nx, ny))
    for x, y in edges:
        img.px[y][x] = color


def composite(dst, src, dx=0, dy=0):
    for y in range(src.h):
        ty = y + dy
        if ty < 0 or ty >= dst.h:
            continue
        for x in range(src.w):
            tx = x + dx
            if tx < 0 or tx >= dst.w:
                continue
            r, g, b, a = src.px[y][x]
            if a <= 0:
                continue
            if a >= 255:
                dst.px[ty][tx] = (r, g, b, 255)
            else:
                blend_px(dst, tx, ty, (r, g, b, a))


def disc_px(img, cx, cy, r, color, condition=None):
    rr = r * r
    for yy in range(int(math.floor(cy - r)), int(math.ceil(cy + r)) + 1):
        for xx in range(int(math.floor(cx - r)), int(math.ceil(cx + r)) + 1):
            if (xx - cx) ** 2 + (yy - cy) ** 2 <= rr and (condition is None or condition(xx, yy)):
                img.set(xx, yy, color)


def ring_px(img, cx, cy, r0, r1, color, condition=None):
    rr1, rr0 = r1 * r1, r0 * r0
    for yy in range(int(math.floor(cy - r1)), int(math.ceil(cy + r1)) + 1):
        for xx in range(int(math.floor(cx - r1)), int(math.ceil(cx + r1)) + 1):
            d = (xx - cx) ** 2 + (yy - cy) ** 2
            if rr0 <= d <= rr1 and (condition is None or condition(xx, yy)):
                img.set(xx, yy, color)


def ellipse_shadow(img, cx, cy, rx, ry, alpha=70):
    img.ellipse(cx, cy, rx, ry, (0, 0, 0, alpha))


def line_glow(img, x0, y0, x1, y1, color, width=1):
    blend_line(img, x0, y0, x1, y1, color, width)


def wrap_poly_pattern(img, pts, base_col, pattern):
    """Fills a polygon and lets pattern(x, y) override individual pixels for tiled surfaces."""
    ys = [p[1] for p in pts]
    for y in range(int(min(ys)), int(max(ys)) + 1):
        xs = []
        n = len(pts)
        for i in range(n):
            x1, y1 = pts[i]
            x2, y2 = pts[(i + 1) % n]
            if y1 == y2:
                continue
            if (y1 <= y < y2) or (y2 <= y < y1):
                xs.append(x1 + (y - y1) * (x2 - x1) / (y2 - y1))
        xs.sort()
        for i in range(0, len(xs) - 1, 2):
            for x in range(int(math.floor(xs[i])), int(math.ceil(xs[i + 1])) + 1):
                c = pattern(x, y) if pattern else None
                img.set(x, y, base_col if c is None else c)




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
    r = (sr * f + dr * inv * (da / 255.0)) / (out_a / 255.0)
    g = (sg * f + dg * inv * (da / 255.0)) / (out_a / 255.0)
    b = (sb * f + db * inv * (da / 255.0)) / (out_a / 255.0)
    img.px[y][x] = (int(min(255, max(0, r))), int(min(255, max(0, g))),
                    int(min(255, max(0, b))), int(out_a))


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


# ---------------------------------------------------------------------------
# Eight-way directional sprite synthesis (5 canonical views + runtime mirror)
# ---------------------------------------------------------------------------
# Canonical views: 0 south (front), 1 south-east, 2 east, 3 north-east, 4 north (back).
# The runtime mirrors 1/2/3 horizontally for south-west/west/north-west, so every unit
# and building has crisp 2D views for all eight compass directions while keeping the
# generated sheets compact.
UNIT_DIRECTIONS = 8
UNIT_CANONICAL_DIRECTIONS = 5
BUILDING_DIRECTIONS = 4


def _direction_profile(direction):
    """Returns (horizontal_squeeze, top_shear_px, brightness, side_light, is_back)."""
    if direction <= 0:
        return 1.0, 0.0, 1.025, 0.0, False
    if direction == 1:
        return 0.84, 1.1, 1.0, 0.07, False
    if direction == 2:
        return 0.68, 1.8, 0.99, 0.10, False
    if direction == 3:
        return 0.84, 1.1, 0.93, 0.06, True
    return 1.0, 0.0, 0.88, 0.0, True


def directional_transform(src, direction, back=None, volumetric=False):
    """Returns a directional copy of a transparent sprite canvas.

    Side views compress the silhouette horizontally and lean the upper body toward
    the facing direction; diagonal views use an intermediate angle. Right-facing
    views receive a warm leading-edge rim light, while back views are cooled and
    darkened. ``volumetric`` adds top-left sunlight / bottom-right occlusion used
    for buildings and static props.
    """
    squeeze, shear, brightness, side_light, is_back = _direction_profile(direction)
    if back is None:
        back = is_back
    w, h = src.w, src.h
    out = Img(w, h)
    cx = w * 0.5
    ground = h - max(2.0, h * 0.17)
    span = max(1.0, ground - h * 0.12)
    for y in range(h):
        t = max(0.0, min(1.0, (ground - y) / span))
        shift = shear * t
        if volumetric:
            ny = (y - h * 0.5) / max(1.0, h * 0.5)
        for x in range(w):
            sx = cx + (x - cx - shift) / squeeze
            if sx < -0.5 or sx >= w - 0.5:
                continue
            col = src.px[y][max(0, min(w - 1, int(round(sx))))]
            if col[3] <= 0:
                continue
            if squeeze < 0.999 or shear > 0.0 or volumetric:
                factor = brightness
                nx = (x - cx) / max(1.0, w * 0.5)
                if side_light > 0.0:
                    factor += nx * side_light
                if volumetric:
                    factor += 0.055 - 0.07 * ny - 0.045 * nx
                if back:
                    factor *= 0.95
                r = max(0, min(255, int(round(col[0] * factor))))
                g = max(0, min(255, int(round(col[1] * factor))))
                b = max(0, min(255, int(round(col[2] * factor))))
                if back:
                    # Cool shadow tint for rear-facing frames.
                    r = max(0, min(255, int(r * 0.94)))
                    b = max(0, min(255, int(b * 1.04)))
                out.px[y][x] = (r, g, b, col[3])
            else:
                out.px[y][x] = col
    return out


def building_direction_variant(src, direction):
    """Builds one of four 2.5D facades for a static building sheet.

    0 keeps the front-three-quarter artwork, 1 mirrors it, and 2/3 add a slight
    compressed oblique yaw. All variants receive directional sunlight shading so
    buildings read as solid volumes next to the eight-way actors.
    """
    direction = max(0, min(BUILDING_DIRECTIONS - 1, direction))
    w, h = src.w, src.h
    mirrored = Img(w, h)
    flip = direction in (1, 3)
    if flip:
        for y in range(h):
            row = src.px[y]
            mirrored.px[y] = [row[w - 1 - x] for x in range(w)]
    else:
        for y in range(h):
            mirrored.px[y] = list(src.px[y])
    oblique = direction >= 2
    out = Img(w, h)
    cx = w * 0.5
    squeeze = 0.88 if oblique else 1.0
    shear = 1.6 if oblique else 0.0
    for y in range(h):
        t = max(0.0, min(1.0, (h - y) / max(1.0, h)))
        shift = shear * t
        ny = (y - h * 0.5) / max(1.0, h * 0.5)
        for x in range(w):
            sx = cx + (x - cx - shift) / squeeze
            if sx < -0.5 or sx >= w - 0.5:
                continue
            col = mirrored.px[y][max(0, min(w - 1, int(round(sx))))]
            if col[3] <= 0:
                continue
            nx = (x - cx) / max(1.0, w * 0.5)
            factor = 1.02 - 0.065 * ny - 0.035 * nx
            if oblique:
                factor += nx * 0.05
            r = max(0, min(255, int(round(col[0] * factor))))
            g = max(0, min(255, int(round(col[1] * factor))))
            b = max(0, min(255, int(round(col[2] * factor))))
            out.px[y][x] = (r, g, b, col[3])
    return out


def _draw_back_details(layer, spec, cx, by, waist, pose):
    """Overlays the back cape, shoulder yoke and helmet rear for north-facing actors."""
    body = spec["body"]
    cloak = spec.get("cloak") or shade(body, 0.65)
    trim = spec.get("trim") or BRONZE_M
    hcol = spec.get("helmet_color", BRONZE_M)
    crest = spec.get("crest")
    lean = pose["lean"]
    bob = pose["bob"]
    hx = cx + lean
    hy = by - 5 + bob
    top = by - 1
    bottom = min(41, waist + 4)
    for y in range(top, bottom + 1):
        t = (y - top) / max(1.0, bottom - top)
        half = 7.6 - t * 1.4
        x0 = int(round(hx - half))
        x1 = int(round(hx + half))
        col = cloak if (y // 3) % 2 == 0 else shade(cloak, 0.8)
        layer.rect(x0, y, max(1, x1 - x0), 1, col)
        layer.set(x0, y, shade(cloak, 0.62))
        layer.set(x1 - 1, y, shade(cloak, 1.16))
        if trim and y in (top + 1, bottom - 1, bottom - 2):
            layer.rect(x0 + 2, y, max(1, x1 - x0 - 4), 1, trim)
    # Shoulder yoke and the rear of the helmet/head.
    layer.rect(int(round(hx - 7)), top, 14, 2, shade(cloak, 0.9))
    layer.rect(int(round(hx - 6)), top, 12, 1, trim)
    layer.rect(int(round(hx - 2)), top + 2, 4, max(2, bottom - top - 3), shade(cloak, 0.72))
    layer.disc(hx, hy - 1, 4.8, shade(hcol, 0.78))
    layer.disc(hx - 1, hy - 2, 3.1, shade(hcol, 0.97))
    layer.rect(int(round(hx - 4)), hy + 2, 8, 3, shade(hcol, 0.6))
    if crest:
        for k in range(7):
            px = int(round(hx + 1 - k))
            layer.set(px, int(round(hy - 5 - k * 0.35)), shade(crest, 1.05 if k % 2 == 0 else 0.78))
            layer.set(px, int(round(hy - 4 - k * 0.35)), shade(crest, 0.66))
    if spec.get("hero"):
        layer.disc(hx, by + 5, 2.2, GOLD_M)
        layer.disc(hx - 0.5, by + 4.5, 1.0, GOLD_L)


# ---------------------------------------------------------------------------
# Unit specifications (shared by static portraits and animation sheets)
# ---------------------------------------------------------------------------
def unit_specs():
    return {
        "u_helot": dict(faction="sparta", kind="worker", skin=SKIN_M, body=rgba("#8e6b45"), cloak=rgba("#665033"),
                        trim=rgba("#b79a6a"), helmet="bare", helmet_color=rgba("#6d4d2e"), crest=None,
                        shield=None, shield_rim=None, emblem=None, shield_size="small", weapon=None, tool="axe",
                        armor="none", cape_len=12, hair=rgba("#4a3320")),
        "u_psiloi": dict(faction="sparta", kind="light", skin=SKIN_M, body=RED_L, cloak=RED_D, trim=GOLD_M,
                         helmet="cap", helmet_color=BRONZE_M, crest=None, shield=RED_M, shield_rim=BRONZE_D,
                         emblem="boss", shield_size="small", weapon="shield", javelin=True, armor="linen", cape_len=11),
        "u_spartiate": dict(faction="sparta", kind="medium", skin=SKIN_M, body=RED_M, cloak=RED_D, trim=GOLD_D,
                            helmet="corinthian", helmet_color=BRONZE_M, crest=RED_D, shield=RED_M,
                            shield_rim=BRONZE_D, emblem="lambda", shield_size="round", weapon="sword",
                            armor="bronze", cape_len=15),
        "u_hoplite": dict(faction="sparta", kind="heavy", skin=SKIN_M, body=RED_D, cloak=RED_M, trim=GOLD_M,
                          helmet="corinthian", helmet_color=BRONZE_M, crest=RED_L, shield=RED_M,
                          shield_rim=GOLD_D, emblem="lambda", shield_size="large", weapon="spear",
                          armor="bronze", cape_len=18, greaves=True, beard=rgba("#3e2a19")),
        "u_leonidas": dict(faction="sparta", kind="hero", skin=SKIN_M, body=RED_XD, cloak=RED_M, trim=GOLD_L,
                           helmet="corinthian", helmet_color=GOLD_M, crest=rgba("#d83b2e"), shield=GOLD_M,
                           shield_rim=RED_D, emblem="lambda_dark", shield_size="large", weapon="sword",
                           armor="bronze", cape_len=24, cape_trim=GOLD_L, greaves=True, beard=rgba("#3e2a19"),
                           hero=True, cape_emblem=True),
        "u_flute_player": dict(faction="sparta", kind="support", skin=SKIN_M, body=CREAM_M, cloak=RED_M,
                               trim=GOLD_D, helmet="cap", helmet_color=BRONZE_M, crest=None, shield=None,
                               shield_rim=None, emblem=None, weapon="flute", armor="linen", cape_len=13,
                               hair=rgba("#4d3622")),
        "u_healer": dict(faction="persia", kind="support", skin=SKIN_M, body=CREAM_L, cloak=CYAN_D, trim=GOLD_M,
                         helmet="hood", helmet_color=CREAM_M, crest=None, shield=None, shield_rim=None,
                         emblem=None, weapon="staff", staff_gem=rgba("#7fe59a"), armor="robes", cape_len=17),
        "u_persian_slave": dict(faction="persia", kind="worker", skin=SKIN_M, body=rgba("#b58a58"),
                                cloak=BLUE_D, trim=GOLD_D, helmet="bare", helmet_color=BLUE_D, crest=None,
                                shield=None, shield_rim=None, emblem=None, weapon=None, tool="pick",
                                armor="none", cape_len=10, hair=BLACK, headband=GOLD_D),
        "u_xerxes": dict(faction="persia", kind="hero", skin=SKIN_M, body=BLUE_D, cloak=BLUE_M, trim=GOLD_L,
                         helmet="crown", helmet_color=GOLD_M, crest=None, shield=GOLD_M, shield_rim=BLUE_D,
                         emblem="sun_blue", shield_size="large", weapon="sword", armor="scale",
                         cape_len=25, cape_trim=GOLD_L, hero=True, beard=BLACK, crown_gems=RED_L),
        "u_mystery": dict(faction="sparta", kind="support", skin=SKIN_L, body=CREAM_L, cloak=BLUE_M,
                          trim=GOLD_M, helmet="laurel", helmet_color=GOLD_M, crest=None, shield=None,
                          shield_rim=None, emblem=None, weapon="staff", staff_gem=rgba("#8fd0ff"),
                          armor="robes", cape_len=18, hair=rgba("#4a3320")),
        "u_fire_acolyte": dict(faction="persia", kind="support", skin=SKIN_M, body=rgba("#c9662e"), cloak=RED_D,
                               trim=GOLD_M, helmet="hood", helmet_color=rgba("#d97b36"), crest=None, shield=None,
                               shield_rim=None, emblem=None, weapon="staff", staff_gem=rgba("#ffb347"),
                               armor="robes", cape_len=16),
        "u_nubian_mercenary": dict(faction="egypt", kind="worker", skin=SKIN_DD, body=CREAM_M, cloak=rgba("#c49442"),
                                   trim=GOLD_D, helmet="bare", helmet_color=BLACK, crest=None, shield=None,
                                   shield_rim=None, emblem=None, weapon=None, tool="hoe", armor="linen",
                                   cape_len=10, headband=GOLD_M, hair=BLACK, feather=CREAM_L),
        "u_pharaohs_guard": dict(faction="egypt", kind="heavy", skin=SKIN_M, body=CREAM_L, cloak=BLUE_M,
                                 trim=GOLD_M, helmet="nemes", helmet_color=GOLD_M, crest=None, shield=GOLD_M,
                                 shield_rim=BLUE_D, emblem="ankh_blue", shield_size="large", weapon="sword",
                                 armor="scale", cape_len=17, greaves=True, cape_trim=GOLD_L),
        "u_egyptian_archer": dict(faction="egypt", kind="light", skin=SKIN_M, body=CREAM_M, cloak=BLUE_M,
                                  trim=GOLD_M, helmet="nemes", helmet_color=BLUE_D, crest=None, shield=None,
                                  shield_rim=None, emblem=None, weapon="bow", armor="linen", cape_len=11, quiver=True),
        "u_priest_of_horus": dict(faction="egypt", kind="support", skin=SKIN_M, body=CREAM_L, cloak=BLUE_M,
                                  trim=GOLD_L, helmet="falcon", helmet_color=CYAN_D, crest=None, shield=None,
                                  shield_rim=None, emblem=None, weapon="staff", staff_gem=GOLD_L,
                                  armor="robes", cape_len=19, cape_trim=GOLD_L),
        "u_priest_of_anubis": dict(faction="egypt", kind="support", skin=SKIN_D, body=rgba("#2c2b3a"),
                                   cloak=BLUE_XD, trim=GOLD_D, helmet="jackal", helmet_color=rgba("#23222c"),
                                   crest=None, shield=None, shield_rim=None, emblem=None, weapon="staff",
                                   staff_gem=rgba("#a8e6ef"), armor="robes", cape_len=19, cape_trim=GOLD_D),
        "u_priestess_of_bastet": dict(faction="egypt", kind="support", skin=SKIN_M, body=rgba("#f1e2c2"),
                                      cloak=GOLD_D, trim=GOLD_L, helmet="cat", helmet_color=GOLD_M, crest=None,
                                      shield=None, shield_rim=None, emblem=None, weapon="staff",
                                      staff_gem=rgba("#ffe49a"), armor="robes", cape_len=18, cape_trim=GOLD_L),
        "u_inaros": dict(faction="egypt", kind="hero", skin=SKIN_M, body=GOLD_M, cloak=BLUE_M, trim=GOLD_L,
                         helmet="nemes", helmet_color=GOLD_L, crest=None, shield=GOLD_M, shield_rim=BLUE_D,
                         emblem="sun_blue", shield_size="large", weapon="spear", armor="scale", cape_len=24,
                         cape_trim=GOLD_L, hero=True, feather=RED_L, beard=BLACK),
        "u_mighty_nadsez": dict(faction="egypt", kind="medium", skin=SKIN_M, body=rgba("#d2a449"), cloak=BLUE_M,
                                trim=GOLD_L, helmet="nemes", helmet_color=BLUE_D, crest=None, shield=BLUE_M,
                                shield_rim=GOLD_M, emblem="sun_gold", shield_size="round", weapon="spear",
                                armor="scale", cape_len=14),
        "u_persian_archer": dict(faction="persia", kind="light", skin=SKIN_M, body=BLUE_L, cloak=BLUE_D,
                                 trim=GOLD_M, helmet="tiara", helmet_color=BLUE_D, crest=None, shield=None,
                                 shield_rim=None, emblem=None, weapon="bow", armor="linen", cape_len=13, quiver=True),
        "u_persian_spearman": dict(faction="persia", kind="medium", skin=SKIN_M, body=BLUE_M, cloak=BLUE_D,
                                   trim=GOLD_M, helmet="tiara", helmet_color=BRONZE_M, crest=None, shield=BLUE_M,
                                   shield_rim=GOLD_M, emblem="sun_gold", shield_size="round", weapon="sword",
                                   armor="scale", cape_len=14),
        "u_immortal": dict(faction="persia", kind="heavy", skin=SKIN_M, body=BLUE_D, cloak=BLUE_M, trim=GOLD_L,
                           helmet="tiara", helmet_color=GOLD_M, crest=None, shield=BLUE_D, shield_rim=GOLD_L,
                           emblem="sun_gold", shield_size="large", weapon="spear", armor="scale", cape_len=17,
                           greaves=True, beard=BLACK, tiara_tall=True),
        "u_kara": dict(faction="persia", kind="light", skin=SKIN_M, body=BLUE_L, cloak=BLUE_D, trim=GOLD_D,
                       helmet="cap", helmet_color=BLUE_D, crest=None, shield=None, shield_rim=None, emblem=None,
                       weapon="bow", armor="linen", cape_len=11, quiver=True),
        "u_noble": dict(faction="persia", kind="medium", skin=SKIN_M, body=BLUE_M, cloak=GOLD_D, trim=GOLD_L,
                        helmet="tiara", helmet_color=GOLD_M, crest=None, shield=BLUE_M, shield_rim=GOLD_L,
                        emblem="sun_gold", shield_size="round", weapon="sword", armor="scale", cape_len=16,
                        beard=BLACK),
        "u_spartan_royal_guard": dict(faction="sparta", kind="heavy", skin=SKIN_M, body=RED_XD, cloak=RED_D,
                                      trim=GOLD_L, helmet="corinthian", helmet_color=GOLD_M, crest=RED_L,
                                      shield=GOLD_M, shield_rim=RED_D, emblem="lambda_dark", shield_size="large",
                                      weapon="spear", armor="bronze", cape_len=19, cape_trim=GOLD_L,
                                      greaves=True, beard=BLACK),
        "u_spartan_myrmidon": dict(faction="sparta", kind="heavy", skin=SKIN_M, body=RED_XD, cloak=RED_M,
                                   trim=GOLD_L, helmet="corinthian", helmet_color=GOLD_L, crest=GOLD_M,
                                   shield=GOLD_M, shield_rim=RED_XD, emblem="lambda_dark", shield_size="large",
                                   weapon="sword", armor="bronze", cape_len=23, cape_trim=GOLD_L,
                                   greaves=True, beard=BLACK),
        "u_persian_royal_cavalry": dict(faction="persia", kind="heavy", skin=SKIN_M, body=BLUE_D, cloak=BLUE_M,
                                        trim=GOLD_L, helmet="tiara", helmet_color=GOLD_M, crest=None,
                                        shield=BLUE_D, shield_rim=GOLD_L, emblem="sun_gold", shield_size="large",
                                        weapon="spear", armor="scale", cape_len=18, cape_trim=GOLD_L,
                                        greaves=True, beard=BLACK, tiara_tall=True),
        "u_persian_savaran": dict(faction="persia", kind="heavy", skin=SKIN_M, body=BLUE_XD, cloak=GOLD_D,
                                  trim=GOLD_L, helmet="tiara", helmet_color=GOLD_L, crest=None,
                                  shield=GOLD_M, shield_rim=BLUE_D, emblem="sun_blue", shield_size="large",
                                  weapon="spear", armor="scale", cape_len=22, cape_trim=GOLD_L,
                                  greaves=True, beard=BLACK, tiara_tall=True),
        "u_egyptian_nile_guard": dict(faction="egypt", kind="heavy", skin=SKIN_M, body=CREAM_L, cloak=BLUE_M,
                                      trim=GOLD_M, helmet="nemes", helmet_color=GOLD_M, crest=None,
                                      shield=BLUE_M, shield_rim=GOLD_M, emblem="sun_gold", shield_size="large",
                                      weapon="sword", armor="scale", cape_len=17, cape_trim=GOLD_L,
                                      greaves=True),
        "u_egyptian_royal_medjay": dict(faction="egypt", kind="heavy", skin=SKIN_D, body=CREAM_M, cloak=GOLD_D,
                                        trim=GOLD_L, helmet="nemes", helmet_color=GOLD_L, crest=None,
                                        shield=GOLD_M, shield_rim=BLUE_D, emblem="ankh_blue", shield_size="large",
                                        weapon="sword", armor="scale", cape_len=22, cape_trim=GOLD_L,
                                        greaves=True, feather=RED_L, beard=BLACK),
    }


# ---------------------------------------------------------------------------
# Actor renderer (48x48 canvas, feet baseline y=40)
# ---------------------------------------------------------------------------
def _pose(clip, frame):
    if clip == "idle":
        ph = math.tau * frame / 4.0
        return dict(bob=int(round(0.6 * math.sin(ph))), stride=0.0, lean=0, phase=ph, cape=int(round(math.sin(ph + 0.4) * 1.2)),
                    attack=None, work=None, cast=None, step=0.0)
    if clip == "walk":
        ph = math.tau * frame / 6.0
        s = math.sin(ph)
        return dict(bob=-int(round(abs(math.cos(ph)) * 1.2)), stride=s, lean=1, phase=ph,
                    cape=int(round(math.sin(ph - 0.8) * 2.2)), attack=None, work=None, cast=None,
                    step=abs(s))
    if clip == "attack":
        poses = [
            dict(bob=0, stride=-0.2, lean=-1, phase=0.0, cape=0, attack="windup", work=None, cast=None, step=0.0),
            dict(bob=0, stride=0.2, lean=1, phase=0.3, cape=-1, attack="strike", work=None, cast=None, step=0.3),
            dict(bob=0, stride=0.5, lean=2, phase=0.6, cape=1, attack="thrust", work=None, cast=None, step=0.5),
            dict(bob=0, stride=0.2, lean=1, phase=0.9, cape=0, attack="recover", work=None, cast=None, step=0.2),
        ]
        return poses[frame % 4]
    if clip == "work":
        poses = [
            dict(bob=0, stride=0.0, lean=-1, phase=0.0, cape=0, attack=None, work="raise", cast=None, step=0.0),
            dict(bob=-1, stride=0.0, lean=-1, phase=0.3, cape=-1, attack=None, work="high", cast=None, step=0.0),
            dict(bob=1, stride=0.2, lean=2, phase=0.6, cape=1, attack=None, work="hit", cast=None, step=0.2),
            dict(bob=0, stride=0.1, lean=1, phase=0.9, cape=0, attack=None, work="recover", cast=None, step=0.1),
        ]
        return poses[frame % 4]
    if clip == "cast":
        ph = math.tau * frame / 4.0
        return dict(bob=int(round(0.5 * math.sin(ph))), stride=0.0, lean=0, phase=ph, cape=int(round(math.sin(ph + 0.8) * 1.5)),
                    attack=None, work=None, cast="raise", step=0.0)
    return dict(bob=0, stride=0.0, lean=0, phase=0.0, cape=0, attack=None, work=None, cast=None, step=0.0)


def _draw_cape(layer, spec, cx, by, waist, pose):
    cloak = spec.get("cloak")
    if not cloak:
        return
    clen = spec.get("cape_len", 15)
    trim = spec.get("cape_trim")
    sway = pose.get("cape", 0)
    lean = pose["lean"]
    top_y = by + 2
    bottom_y = min(39, waist + clen - 4)
    dark = shade(cloak, 0.7)
    light = shade(cloak, 1.18)
    # Main cape silhouette sweeping behind the body, tattered lower edge.
    for y in range(top_y, bottom_y + 1):
        t = (y - top_y) / max(1.0, bottom_y - top_y)
        half = 6 + t * 5.5
        off = int(round(sway * t * 1.6))
        x0 = int(round(cx + lean - half + off))
        x1 = int(round(cx + lean + half * 0.75 + off))
        # keep the right edge mostly behind the torso, flowing to the left
        x1 = min(x1, cx + lean + 7)
        layer.rect(x0, y, max(1, x1 - x0), 1, cloak if (y // 2) % 3 else dark)
        layer.set(x0, y, dark)
        layer.set(x0 + 1, y, light if y % 3 == 0 else cloak)
        if trim and y >= bottom_y - 2:
            layer.set(x0 + 2, y, trim)
            layer.set(x1 - 1, y, trim)
    # hem fringe
    for k in range(4):
        fx = int(round(cx + lean - 5 + k * 3 + sway))
        layer.rect(fx, bottom_y + 1, 2, 2 + (k % 2), dark)
    if trim and clen >= 18:
        for k in range(3):
            lx = int(round(cx + lean - 3 + k * 4 + sway))
            layer.rect(lx, bottom_y - 1, 2, 2, trim)


def _draw_legs(layer, spec, cx, waist, pose):
    stride = pose["stride"]
    bob = pose["bob"]
    skin = spec["skin"]
    body = spec["body"]
    faction = spec["faction"]
    armor = spec.get("armor", "none")
    greaves = spec.get("greaves", False)
    dark_skin = shade(skin, 0.72)
    light_skin = shade(skin, 1.1)
    trousers = None
    if spec["kind"] == "worker" or spec["kind"] == "light":
        trousers = shade(body, 0.72)
    if spec["faction"] == "persia" and spec["kind"] in ("worker", "light"):
        trousers = BLUE_D
    # back leg (drawn first, slightly darker)
    foot_back_x = int(round(cx - 4 + stride * 3.2))
    lift_back = int(round(max(0.0, -stride) * 2.0))
    hip_back_x = cx - 2
    _leg(layer, hip_back_x, waist, foot_back_x, 40 - lift_back, trousers or skin, dark_skin, greaves, armor, True)
    # front leg
    foot_front_x = int(round(cx + 4 - stride * 3.2))
    lift_front = int(round(max(0.0, stride) * 2.0))
    hip_front_x = cx + 2
    _leg(layer, hip_front_x, waist, foot_front_x, 40 - lift_front, trousers or skin, light_skin if not trousers else shade(trousers, 1.12),
         greaves, armor, False)
    # skirt hem / pteruges covering hips
    sk_col = body if armor in ("none", "linen", "robes") else shade(body, 0.82)
    for k in range(4):
        sx = cx - 6 + k * 3
        col = sk_col if k % 2 == 0 else shade(sk_col, 0.8)
        layer.rect(sx, waist - 1, 2, 5 if spec["kind"] not in ("hero",) else 6, col)
        if spec.get("trim") and spec["kind"] in ("heavy", "hero", "medium"):
            layer.set(sx, waist + 3, spec["trim"])


def _leg(layer, hip_x, hip_y, foot_x, foot_y, color, highlight, greaves, armor, back):
    steps = max(1, foot_y - hip_y)
    for i in range(steps + 1):
        t = i / steps
        x = int(round(hip_x + (foot_x - hip_x) * t))
        y = int(round(hip_y + (foot_y - hip_y) * t))
        w = 3 if t < 0.7 else 2
        layer.rect(x - 1, y, w, 1, color)
        if not back:
            layer.set(x - 1, y, highlight)
        else:
            layer.set(x + w - 2, y, shade(color, 0.72))
    # sandal / greave
    if greaves and not back:
        for i in range(max(0, steps - 4), steps):
            t = i / max(1.0, steps)
            x = int(round(hip_x + (foot_x - hip_x) * t))
            y = int(round(hip_y + (foot_y - hip_y) * t))
            layer.rect(x - 1, y, 3, 1, BRONZE_M)
            layer.set(x - 1, y, BRONZE_L)
    # foot
    layer.rect(foot_x - 1, foot_y - 1, 4, 2, WOOD_XD if spec_dark(armor) else WOOD_D)
    layer.set(foot_x - 1, foot_y - 1, WOOD_M)
    layer.set(foot_x, foot_y, WOOD_M)


def spec_dark(armor):
    return armor in ("bronze", "scale")


def _draw_torso(layer, spec, cx, by, waist, pose):
    body = spec["body"]
    trim = spec.get("trim")
    armor = spec.get("armor", "none")
    lean = pose["lean"]
    faction = spec["faction"]
    bx = cx + lean
    # torso shape: shoulders slightly wider than waist
    top = by + 1
    for y in range(top, waist + 1):
        t = (y - top) / max(1.0, waist - top)
        half = 6.5 - t * 1.5
        x0 = int(round(bx - half))
        x1 = int(round(bx + half))
        layer.rect(x0, y, x1 - x0 + 1, 1, body)
        layer.set(x0, y, shade(body, 0.72))
        layer.set(x0 + 1, y, shade(body, 1.16) if y < waist - 1 else shade(body, 0.86))
        layer.set(x1, y, shade(body, 0.68))
    if armor == "bronze":
        # muscled cuirass with highlight planes and leather pteruges
        for y in range(top + 1, waist - 1):
            for x in range(bx - 5, bx + 6):
                if (x - bx + 0.5) ** 2 / 30.0 + (y - (top + 5)) ** 2 / 42.0 <= 1.0:
                    c = BRONZE_M
                    if x <= bx - 2:
                        c = BRONZE_L if y < top + 5 else BRONZE_M
                    elif x >= bx + 3:
                        c = BRONZE_D
                    layer.set(x, y, c)
        # pectoral / abdominal engraving
        layer.rect(bx - 4, top + 5, 8, 1, BRONZE_D)
        layer.set(bx - 1, top + 6, BRONZE_D)
        layer.set(bx, top + 7, BRONZE_D)
        layer.set(bx - 3, top + 2, BRONZE_L)
        layer.rect(bx - 4, top + 1, 2, 2, BRONZE_L)
        layer.rect(bx + 3, top + 1, 2, 2, BRONZE_M)
    elif armor == "scale":
        # lamellar / scale armor rows (gold or bronze alternating with body/faction color)
        scale_a = GOLD_D if faction != "egypt" else BRONZE_M
        scale_b = GOLD_M if faction == "persia" else BRONZE_L
        base_scale = shade(scale_a, 0.75)
        for y in range(top + 1, waist):
            for x in range(bx - 5, bx + 6):
                if (x - bx + 0.5) ** 2 / 34.0 + (y - (top + 5)) ** 2 / 44.0 <= 1.0:
                    row = (y - top) // 3
                    col = (x + row * 2) // 3
                    c = scale_a if (row + col) % 2 == 0 else scale_b
                    if (y - top) % 3 == 0:
                        c = shade(c, 0.68)
                    if x == bx - 5 or x == bx + 5:
                        c = shade(c, 0.55)
                    layer.set(x, y, c)
        layer.rect(bx - 5, top + 1, 10, 2, trim or GOLD_M)
    elif armor == "linen":
        # light tunic folds and belt
        layer.rect(bx - 4, top + 2, 1, waist - top - 3, shade(body, 0.82))
        layer.rect(bx + 2, top + 3, 1, waist - top - 4, shade(body, 0.78))
    elif armor == "robes":
        # long ornate robe with central trim
        for y in range(top + 1, waist + 4):
            layer.rect(bx - 4, y, 1, 1, shade(body, 0.85))
            layer.rect(bx + 3, y, 1, 1, shade(body, 0.76))
        if trim:
            layer.rect(bx - 1, top + 1, 2, waist - top + 3, trim)
            layer.set(bx - 1, top + 2, CREAM_L)
    # shoulders
    layer.rect(bx - 6, top, 3, 2, shade(body, 0.8) if armor in ("none", "robes", "linen") else BRONZE_M)
    layer.rect(bx + 4, top, 3, 2, shade(body, 0.72) if armor in ("none", "robes", "linen") else BRONZE_D)
    if armor in ("bronze", "scale"):
        layer.set(bx - 6, top, BRONZE_L)
    # belt
    belt = trim or WOOD_D
    layer.rect(bx - 5, waist - 2, 11, 2, WOOD_D if not trim else shade(belt, 0.66))
    layer.rect(bx - 5, waist - 2, 11, 1, belt)
    layer.set(bx, waist - 1, GOLD_L)
    # hero chest medallion / cloak pin
    if spec.get("hero"):
        layer.disc(bx - 3, top + 2, 1.6, GOLD_L)
        layer.set(bx - 3, top + 2, CREAM_L)


def _draw_arms(layer, spec, cx, by, waist, pose, hand_r, hand_l):
    skin = spec["skin"]
    body = spec["body"]
    armor = spec.get("armor", "none")
    lean = pose["lean"]
    sleeve = None
    if armor == "robes" or spec["faction"] == "persia" and spec["kind"] in ("support", "hero"):
        sleeve = shade(body, 0.86)
    # left (shield) arm
    lx = cx + lean - 6
    if sleeve:
        layer.rect(lx - 1, by + 2, 2, 4, sleeve)
    else:
        layer.rect(lx - 1, by + 2, 2, 3, skin if armor != "bronze" else BRONZE_M)
    if hand_l:
        layer.rect(lx - 1, by + 5, 2, 2, skin)
        layer.set(lx - 1, by + 5, shade(skin, 1.12))
    # right weapon arm
    rx = cx + lean + 6
    if sleeve:
        layer.rect(rx, by + 2, 2, 3, sleeve)
    else:
        layer.rect(rx, by + 2, 2, 3, skin)
    # elbow / forearm toward hand_r
    ex = rx
    ey = by + 6
    hx, hy = hand_r
    steps = max(1, abs(hx - ex) + abs(hy - ey))
    for i in range(steps + 1):
        t = i / steps
        px = int(round(ex + (hx - ex) * t))
        py = int(round(ey + (hy - ey) * t))
        layer.rect(px, py, 2, 2, skin if not sleeve else sleeve)
        if i > steps * 0.45:
            layer.set(px, py, shade(skin, 1.14) if not sleeve else shade(sleeve, 1.15))
            if armor in ("bronze", "scale"):
                layer.set(px + 1, py + 1, BRONZE_D)
    # hand
    layer.rect(hx - 1, hy - 1, 3, 3, skin)
    layer.set(hx - 1, hy - 1, shade(skin, 1.18))
    return hx, hy


def _draw_head(layer, spec, cx, by, pose, crown_phase):
    faction = spec["faction"]
    skin = spec["skin"]
    bob = pose["bob"]
    lean = pose["lean"]
    hx = cx + lean
    hy = by - 5 + bob  # head centre (around y=11 when by=16)
    helm = spec.get("helmet", "bare")
    hcol = spec.get("helmet_color", BRONZE_M)
    crest = spec.get("crest")
    hair = spec.get("hair", rgba("#3f2c1c"))
    # neck
    layer.rect(hx - 1, hy + 4, 3, 3, shade(skin, 0.72))
    # head base
    layer.disc(hx, hy, 4.1, skin)
    # jaw/cheek shading
    disc_px(layer, hx + 0.7, hy + 1.2, 3.5, shade(skin, 0.8), condition=lambda x, y: y >= hy + 1 and x <= hx + 2)
    # highlight brow/nose
    layer.set(hx - 2, hy - 1, shade(skin, 1.16))
    layer.rect(hx, hy, 2, 2, shade(skin, 1.08))
    # face features
    layer.set(hx + 2, hy - 1, BLACK)
    layer.set(hx + 2, hy, dark_px(skin))
    layer.set(hx + 3, hy + 1, shade(skin, 0.8))
    # beard
    if spec.get("beard"):
        disc_px(layer, hx + 1, hy + 3, 2.7, spec["beard"], condition=lambda x, y: y >= hy + 2)
        layer.set(hx, hy + 5, shade(spec["beard"], 1.25))
    elif faction == "sparta" and spec["kind"] in ("heavy", "hero"):
        layer.rect(hx, hy + 4, 3, 2, hair)
    # helmet / headgear
    if helm == "corinthian":
        layer.disc(hx, hy - 1, 4.9, hcol)
        layer.disc(hx - 1, hy - 2, 3.2, shade(hcol, 1.16))
        layer.set(hx - 2, hy - 4, BRONZE_L)
        # cheek guards and nasal
        layer.rect(hx - 5, hy + 1, 2, 5, hcol)
        layer.rect(hx + 3, hy + 1, 2, 5, shade(hcol, 0.78))
        layer.rect(hx, hy - 1, 2, 5, shade(hcol, 0.88))
        layer.set(hx, hy - 1, BRONZE_L)
        # T-shaped eye slit
        layer.rect(hx - 4, hy + 1, 3, 1, BLACK)
        layer.rect(hx + 2, hy + 1, 2, 1, BLACK)
        layer.set(hx + 2, hy + 1, shade(skin, 1.05))
        # crest plume arching back-left
        if crest:
            wave = math.sin(crown_phase) * 1.2 + (pose["bob"] * 0.5)
            pts = []
            n = 13
            for i in range(n):
                t = i / (n - 1)
                ang = math.pi * (0.12 + t * 0.88)
                px = hx + 1 - math.cos(ang) * (3 + t * 5.5) - t * 2.0
                py = hy - 5 - math.sin(ang) * (3.6 + t * 1.5) - wave * t
                pts.append((px, py))
            for i, (px, py) in enumerate(pts):
                thick = 3 if i < n - 2 else 2
                ix, iy = int(round(px)), int(round(py))
                for k in range(thick):
                    layer.set(ix, iy + k, crest if k < thick - 1 else shade(crest, 0.66))
                if i < n - 3:
                    layer.set(ix, iy, shade(crest, 1.25))
        # neck guard
        layer.rect(hx - 4, hy + 5, 8, 2, shade(hcol, 0.7))
    elif helm == "cap":
        capc = hcol
        layer.disc(hx, hy - 1.6, 4.4, capc)
        layer.disc(hx - 1, hy - 2.6, 2.8, shade(capc, 1.18))
        layer.rect(hx - 5, hy + 0.5, 10, 2, shade(capc, 0.78))
        layer.rect(hx - 4, hy - 1, 8, 1, shade(capc, 1.12))
        layer.set(hx - 2, hy - 4, BRONZE_L if capc[0] < 210 else CREAM_L)
        if spec.get("tiara_tall"):
            layer.rect(hx - 3, hy - 6, 6, 3, capc)
            layer.rect(hx - 3, hy - 4, 6, 1, spec.get("trim", GOLD_M))
    elif helm == "tiara":
        capc = hcol
        layer.disc(hx, hy - 2, 4.2, capc)
        layer.rect(hx - 4, hy - 3, 8, 4, capc)
        layer.disc(hx - 1, hy - 3.5, 2.7, shade(capc, 1.16))
        # band
        band = spec.get("trim", GOLD_M)
        layer.rect(hx - 4, hy - 0.8, 8, 2, band)
        layer.rect(hx - 4, hy - 0.8, 8, 1, shade(band, 1.25))
        # side lappets / neck cloth
        layer.rect(hx - 5, hy + 1, 2, 4, shade(capc, 0.8))
        layer.rect(hx + 3, hy + 1, 2, 4, shade(capc, 0.7))
        if spec.get("tiara_tall"):
            layer.rect(hx - 3, hy - 6, 6, 3, capc)
            layer.rect(hx - 3, hy - 5, 6, 1, band)
            layer.set(hx, hy - 7, GOLD_L)
            layer.set(hx - 3, hy - 4, GOLD_L)
            layer.set(hx + 2, hy - 4, GOLD_L)
    elif helm == "crown":
        # Persian royal crown: tall gold mitre with gem band and rays
        layer.disc(hx, hy - 1.5, 4.5, hcol)
        layer.poly([(hx - 4, hy - 3), (hx - 5, hy - 9), (hx, hy - 11), (hx + 5, hy - 9), (hx + 4, hy - 3)], hcol)
        layer.poly([(hx - 2, hy - 4), (hx - 2, hy - 9), (hx, hy - 10), (hx + 1, hy - 4)], shade(hcol, 1.2))
        layer.rect(hx - 5, hy - 2, 10, 2, shade(hcol, 0.72))
        layer.rect(hx - 4, hy - 7, 8, 1, spec.get("trim", GOLD_L))
        gem = spec.get("crown_gems", RED_L)
        layer.set(hx, hy - 5, gem)
        layer.set(hx, hy - 6, CREAM_L)
        layer.rect(hx - 5, hy + 1, 2, 6, shade(hcol, 0.8))
        layer.rect(hx + 3, hy + 1, 2, 6, shade(hcol, 0.7))
        # gold beard ornaments / headband
        layer.set(hx - 3, hy - 3, GOLD_L)
        layer.set(hx + 3, hy - 3, GOLD_L)
    elif helm == "nemes":
        # striped Egyptian headcloth flaring at the sides
        basec = hcol
        for side in (-1, 1):
            for i in range(4):
                w = 2 + (3 - i) // 2
                sx = hx + side * (4 + i) - (w if side < 0 else 0)
                col = [BLUE_M, GOLD_M, BLUE_D, GOLD_D][i % 4] if basec != GOLD_L else [GOLD_M, BLUE_M, GOLD_L, BLUE_D][i % 4]
                layer.rect(sx, hy - 3 + i, w, 8 - i, col)
        layer.disc(hx, hy - 2, 4.3, GOLD_M if basec != BLUE_D else BLUE_D)
        layer.disc(hx - 1, hy - 3, 2.6, GOLD_L if basec != BLUE_D else BLUE_L)
        # striped brow band
        for k in range(4):
            layer.rect(hx - 4 + k * 2, hy - 2, 2, 2, GOLD_M if k % 2 == 0 else BLUE_M)
        layer.rect(hx - 4, hy, 8, 1, GOLD_D)
        if spec.get("feather"):
            layer.line(hx + 4, hy - 5, hx + 8, hy - 10, spec["feather"], 2)
            layer.set(hx + 8, hy - 11, CREAM_L)
        # lappets
        layer.rect(hx - 4, hy + 4, 2, 4, BLUE_M)
        layer.rect(hx + 2, hy + 4, 2, 4, GOLD_M)
    elif helm == "falcon":
        # Horus falcon head: blue/teal helmet with gold beak and eye
        layer.disc(hx, hy - 1.5, 4.7, hcol)
        layer.disc(hx - 1, hy - 2.5, 2.9, CYAN_M)
        layer.poly([(hx + 2, hy - 1), (hx + 8, hy + 1), (hx + 3, hy + 3)], GOLD_M)
        layer.line(hx + 3, hy, hx + 7, hy + 1, GOLD_L, 1)
        layer.rect(hx + 3, hy + 2, 2, 2, GOLD_D)
        layer.rect(hx + 1, hy - 2, 2, 2, BLACK)
        layer.set(hx + 1, hy - 2, GOLD_L)
        # side feather tufts / gold collar
        layer.rect(hx - 5, hy + 1, 2, 4, BLUE_D)
        layer.rect(hx - 3, hy + 4, 7, 2, GOLD_M)
        for k in range(3):
            layer.set(hx - 2 + k * 2, hy + 4, GOLD_L)
    elif helm == "jackal":
        # Anubis jackal mask with tall pointed ears and long snout
        mcol = hcol
        layer.disc(hx, hy - 0.5, 4.4, mcol)
        layer.poly([(hx - 4, hy - 2), (hx - 5, hy - 10), (hx - 1, hy - 4)], mcol)
        layer.poly([(hx + 1, hy - 4), (hx + 3, hy - 11), (hx + 4, hy - 2)], mcol)
        layer.line(hx - 4, hy - 8, hx - 4, hy - 4, GOLD_D, 1)
        layer.line(hx + 2, hy - 9, hx + 2, hy - 4, GOLD_D, 1)
        # long snout to the right
        layer.poly([(hx + 2, hy - 1), (hx + 8, hy + 1), (hx + 8, hy + 3), (hx + 2, hy + 4)], mcol)
        layer.line(hx + 3, hy + 0, hx + 8, hy + 2, shade(mcol, 1.6), 1)
        layer.rect(hx + 6, hy + 2, 2, 1, BLACK)
        layer.set(hx + 1, hy - 1, GOLD_L)
        layer.set(hx + 1, hy, GOLD_M)
        # gold collar
        layer.rect(hx - 4, hy + 4, 8, 2, GOLD_M)
        layer.set(hx - 3, hy + 4, GOLD_L)
        layer.set(hx + 1, hy + 4, GOLD_L)
    elif helm == "cat":
        # Bastet cat head with pointed ears and gold circlet
        ccol = hcol
        layer.disc(hx, hy - 1, 4.4, ccol)
        layer.poly([(hx - 4, hy - 3), (hx - 4, hy - 9), (hx - 1, hy - 4)], ccol)
        layer.poly([(hx + 1, hy - 4), (hx + 4, hy - 9), (hx + 4, hy - 3)], ccol)
        layer.line(hx - 3, hy - 7, hx - 3, hy - 5, rgba("#ff9f8a"), 1)
        layer.line(hx + 3, hy - 7, hx + 3, hy - 5, rgba("#ff9f8a"), 1)
        layer.disc(hx - 1, hy - 2, 2.7, GOLD_L)
        # eyes, nose, whiskers
        layer.set(hx - 2, hy, BLACK)
        layer.set(hx + 2, hy, BLACK)
        layer.set(hx, hy + 2, rgba("#b45a62"))
        layer.set(hx - 3, hy + 3, CREAM_D)
        layer.set(hx + 3, hy + 3, CREAM_D)
        layer.rect(hx - 5, hy + 3, 10, 2, GOLD_D)
        layer.set(hx - 4, hy + 3, GOLD_L)
    elif helm == "hood":
        hood = hcol
        layer.disc(hx, hy - 1.2, 5.0, hood)
        layer.disc(hx + 1, hy + 0.2, 3.7, shade(skin, 0.95) if spec["kind"] != "support" else skin)
        disc_px(layer, hx + 1, hy + 1.7, 3.0, shade(skin, 0.82), condition=lambda x, y: y >= hy + 1 and x >= hx)
        layer.set(hx + 2, hy - 1, BLACK)
        layer.set(hx + 3, hy + 1, shade(skin, 0.82))
        layer.rect(hx - 5, hy + 3, 10, 3, shade(hood, 0.78))
        if spec.get("trim"):
            layer.rect(hx - 4, hy + 4, 8, 1, spec["trim"])
    elif helm == "laurel":
        # dark hair with gold/green laurel wreath and veil
        layer.disc(hx, hy - 2, 4.5, hair)
        layer.rect(hx - 4, hy - 1, 2, 5, hair)
        layer.rect(hx + 3, hy - 1, 2, 6, shade(hair, 0.75))
        for k in range(5):
            lx = hx - 4 + k * 2
            ly = hy - 4 + abs(k - 2) // 2
            layer.rect(lx, ly, 2, 2, GREEN_M if k % 2 == 0 else GOLD_M)
            layer.set(lx, ly, GOLD_L if k % 2 else GREEN_L)
        layer.rect(hx - 4, hy - 2, 8, 1, GOLD_L)
        # gold circlet jewel
        layer.set(hx, hy - 1, CYAN_L)
        layer.rect(hx - 5, hy + 2, 1, 5, CREAM_M)
        layer.rect(hx + 4, hy + 2, 1, 5, CREAM_M)
    else:  # bare / worker hair
        layer.disc(hx, hy - 2.8, 4.0, hair)
        layer.disc(hx - 1, hy - 3.5, 2.4, shade(hair, 1.25))
        layer.rect(hx - 4, hy - 1, 1, 4, hair)
        layer.rect(hx + 3, hy - 1, 1, 4, shade(hair, 0.75))
        if spec.get("headband"):
            layer.rect(hx - 4, hy - 2, 8, 1, spec["headband"])
        if spec.get("feather"):
            layer.line(hx + 2, hy - 4, hx + 5, hy - 9, spec["feather"], 2)
    return hx, hy


def dark_px(c):
    return shade(c, 0.55)


def _draw_shield(layer, spec, cx, by, pose):
    shield = spec.get("shield")
    if not shield:
        return None
    rim = spec.get("shield_rim") or BRONZE_D
    emblem = spec.get("emblem")
    size = {"large": 7.6, "round": 6.4, "small": 4.8}.get(spec.get("shield_size", "round"), 6.4)
    lean = pose["lean"]
    bob = pose["bob"]
    sx = cx + lean - 8.0
    sy = by + 8.0 + bob
    if pose.get("attack") in ("strike", "thrust"):
        sx += 1.5
        sy -= 0.3
    if pose.get("attack") == "windup":
        sx -= 0.5
        sy += 0.4
    sx0, sy0 = sx, sy
    # rim & face
    layer.disc(sx0, sy0, size, rim)
    layer.disc(sx0, sy0, size - 1.4, shield)
    # bevel shading: top-left bright, bottom-right dark
    ring_px(layer, sx0, sy0, size - 1.4, size, shade(rim, 1.2),
            condition=lambda x, y: (x - sx0) + (y - sy0) < -size * 0.5)
    ring_px(layer, sx0, sy0, size - 1.4, size, shade(rim, 0.62),
            condition=lambda x, y: (x - sx0) + (y - sy0) > size * 0.8)
    # face gradient
    disc_px(layer, sx0 - 0.7, sy0 - 0.7, size - 2.1, shade(shield, 1.2),
            condition=lambda x, y: (x - sx0) + (y - sy0) < -size * 0.45)
    disc_px(layer, sx0 + 0.8, sy0 + 0.8, size - 2.4, shade(shield, 0.76),
            condition=lambda x, y: (x - sx0) + (y - sy0) > size * 0.7)
    # emblem
    ecx, ecy = sx0, sy0
    if emblem in ("lambda", "lambda_dark"):
        col = RED_XD if emblem == "lambda_dark" else GOLD_L
        col2 = RED_D if emblem == "lambda_dark" else GOLD_D
        # Lambda strokes
        for i in range(int(size)):
            t = i / max(1.0, size - 1)
            lx = int(round(ecx - t * (size - 2.4)))
            ly = int(round(ecy - size + 2.0 + t * (size * 1.5)))
            rx = int(round(ecx + t * (size - 2.4)))
            layer.set(lx, ly, col)
            layer.set(lx + 1, ly + 1, col2)
            layer.set(rx, ly, col)
            layer.set(rx - 1, ly + 1, col2)
    elif emblem in ("sun_gold", "sun_blue"):
        c1 = BLUE_L if emblem == "sun_gold" else GOLD_L
        c2 = GOLD_L if emblem == "sun_gold" else BLUE_D
        # central boss with four pointed rays / wings
        layer.disc(ecx, ecy, max(1.4, size * 0.22), c2)
        layer.disc(ecx - 0.4, ecy - 0.4, max(1.0, size * 0.14), c1)
        for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            for k in range(int(size * 0.65)):
                layer.set(int(round(ecx + dx * (2 + k))), int(round(ecy + dy * (2 + k))), c2 if k < 2 else c1)
        for dx, dy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
            layer.set(int(round(ecx + dx * 2.6)), int(round(ecy + dy * 2.6)), c1)
    elif emblem in ("ankh_blue", "ankh_gold"):
        col = BLUE_D if emblem == "ankh_blue" else GOLD_L
        col2 = GOLD_L if emblem == "ankh_blue" else BLUE_D
        # Ankh: loop, stem, crossbar
        layer.rect(ecx - 1, ecy - 4, 3, 1, col)
        layer.rect(ecx - 2, ecy - 3, 1, 2, col)
        layer.rect(ecx + 2, ecy - 3, 1, 2, col)
        layer.rect(ecx - 1, ecy - 3, 3, 1, col2)
        layer.rect(ecx, ecy - 2, 1, 6, col)
        layer.rect(ecx - 3, ecy, 7, 1, col)
        layer.set(ecx, ecy + 4, col2)
    elif emblem == "stripes":
        for yy in range(int(sy0 - size), int(sy0 + size) + 1):
            for xx in range(int(sx0 - size), int(sx0 + size) + 1):
                if (xx - sx0) ** 2 + (yy - sy0) ** 2 <= (size - 1.8) ** 2:
                    layer.set(xx, yy, BLUE_D if ((yy - int(sy0)) // 2) % 2 == 0 else GOLD_M)
    else:  # boss
        layer.disc(ecx, ecy, max(1.5, size * 0.25), GOLD_M)
        layer.disc(ecx - 0.5, ecy - 0.5, max(1.0, size * 0.14), GOLD_L)
        ring_px(layer, ecx, ecy, size * 0.42, size * 0.52, shade(rim, 0.8))
    # specular glint
    gx = int(round(sx0 - size * 0.45))
    gy = int(round(sy0 - size * 0.5))
    layer.set(gx, gy, CREAM_L)
    layer.set(gx + 1, gy, shade(rim, 1.25))
    return (sx0, sy0, size)


def _draw_weapon(layer, spec, cx, by, waist, pose, hand_r):
    weapon = spec.get("weapon")
    tool = spec.get("tool")
    lean = pose["lean"]
    hx, hy = hand_r
    attack = pose.get("attack")
    if weapon is None and not tool:
        return
    if weapon in ("spear", "long_spear", "short_spear", "heavy_spear") or spec.get("javelin"):
        short = weapon == "short_spear" or bool(spec.get("javelin"))
        heavy = weapon == "heavy_spear"
        if attack in ("strike", "thrust"):
            start_x = cx + 2
            end_x = cx + (13 if short else (19 if heavy else 16))
            y = by + 4
            shaft_w = 3 if heavy else 2
            layer.line(start_x, y, end_x, y, WOOD_L, shaft_w)
            layer.line(start_x, y + 1, end_x, y + 1, WOOD_M, 1)
            head_h = 3 if heavy else 2
            extra = 2 if heavy else 0
            layer.poly([(end_x, y - head_h - extra), (end_x + 5 + extra, y + 1), (end_x, y + head_h + 1 + extra)], STEEL_L)
            layer.line(end_x, y, end_x + 4 + extra, y + 1, STEEL_D, 2)
            layer.set(end_x + 1, y, STEEL_L)
            if heavy:
                layer.rect(end_x - 2, y - 4, 2, 9, BRONZE_M)
            if not short:
                for k in range(3):
                    layer.line(cx - 2 - k, y - 2 + k * 2, cx + 5 + k * 2, y - 2 + k * 2, (255, 244, 208, 180 - k * 35), 1)
            return
        if attack == "windup":
            back = 2 if short else 0
            layer.line(cx + 6, by + 8, cx + 12 - back, by - 2, WOOD_L, 3 if heavy else 2)
            layer.poly([(cx + 12 - back, by - 2), (cx + 15 - back, by - 6), (cx + 14 - back, by + 1), (cx + 10 - back, by - 1)], STEEL_L)
            if heavy:
                layer.rect(cx + 9 - back, by + 1, 6, 2, BRONZE_M)
            return
        top_y = by - 14 if not short else by - 7
        if heavy:
            top_y = by - 16
        bottom_y = 39
        x = hx + 1
        if short:
            x = hx + 1
        layer.line(x, top_y + 6, x, bottom_y, WOOD_L, 3 if heavy else 2)
        layer.line(x + 1, top_y + 6, x + 1, bottom_y, WOOD_M, 1)
        layer.rect(x - 1, bottom_y - 1, 2 if not heavy else 3, 2, BRONZE_D)
        tip_y = top_y
        if heavy:
            layer.rect(x - 2, tip_y + 7, 4, 2, BRONZE_M)
        layer.poly([(x - 2, tip_y + 5), (x, tip_y), (x + 3, tip_y + 5), (x + 1, tip_y + 8)], STEEL_L)
        layer.line(x, tip_y + 1, x, tip_y + 7, STEEL_D, 1)
        layer.set(x - 1, tip_y + 4, CREAM_L)
        layer.rect(x - 1, tip_y + 5, 3, 1, BRONZE_M)
        if short:
            layer.rect(x - 1, by + 10, 3, 2, BRONZE_D)
        return
    if weapon == "sword":
        if attack == "windup":
            layer.line(hx - 2, hy, hx - 8, by - 3, STEEL_L, 2)
            layer.rect(hx - 5, hy - 1, 3, 2, BRONZE_M)
        elif attack in ("strike", "thrust"):
            layer.line(hx, hy, hx + 11, by - 1, STEEL_L, 2)
            layer.line(hx + 1, hy + 1, hx + 11, by, STEEL_M, 1)
            layer.rect(hx - 1, hy - 1, 2, 3, GOLD_M)
            layer.set(hx + 11, by - 1, CREAM_L)
            for k in range(3):
                layer.line(hx + 6 + k, by - 5, hx + 12 + k, by - 7, (255, 244, 208, 180 - k * 40), 1)
        else:
            layer.line(hx, hy, hx + 2, hy - 11, STEEL_L, 2)
            layer.line(hx + 1, hy, hx + 3, hy - 11, STEEL_M, 1)
            layer.rect(hx - 1, hy - 1, 4, 2, GOLD_M)
            layer.set(hx + 3, hy - 11, CREAM_L)
        return
    if weapon == "dual_swords":
        lx, ly = cx - 8, by + 9
        if attack == "windup":
            layer.line(hx - 1, hy, hx - 6, by - 4, STEEL_L, 2)
            layer.line(lx + 1, ly, lx - 5, by - 4, STEEL_L, 2)
            layer.rect(hx - 3, hy - 1, 3, 2, GOLD_M)
            layer.rect(lx, ly - 1, 3, 2, GOLD_M)
        elif attack in ("strike", "thrust"):
            layer.line(hx, hy, hx + 11, by - 1, STEEL_L, 2)
            layer.line(hx + 1, hy + 1, hx + 11, by, STEEL_M, 1)
            layer.line(lx + 2, ly, lx + 14, by + 2, STEEL_L, 2)
            layer.line(lx + 3, ly - 1, lx + 14, by - 1, STEEL_M, 1)
            layer.rect(hx - 1, hy - 1, 2, 3, GOLD_M)
            layer.rect(lx + 1, ly - 1, 2, 3, GOLD_M)
            layer.set(hx + 11, by - 1, CREAM_L)
            layer.set(lx + 14, by + 2, CREAM_L)
            for k in range(3):
                layer.line(hx + 6 + k, by - 5, hx + 13 + k, by - 7, (255, 244, 208, 180 - k * 40), 1)
                layer.line(lx + 8 + k, by + 5, lx + 15 + k, by + 6, (255, 220, 150, 160 - k * 35), 1)
        else:
            layer.line(hx, hy, hx + 2, hy - 10, STEEL_L, 2)
            layer.line(hx + 1, hy, hx + 3, hy - 10, STEEL_M, 1)
            layer.line(lx, ly, lx - 3, ly - 9, STEEL_L, 2)
            layer.line(lx - 1, ly, lx - 4, ly - 9, STEEL_M, 1)
            layer.rect(hx - 1, hy - 1, 4, 2, GOLD_M)
            layer.rect(lx - 1, ly - 1, 4, 2, GOLD_M)
            layer.set(hx + 3, hy - 10, CREAM_L)
            layer.set(lx - 4, ly - 9, CREAM_L)
        return
    if weapon in ("bow", "short_bow", "long_bow"):
        long_bow = weapon == "long_bow"
        bx = cx + 10 + lean
        by2 = by + 5
        drawing = attack in ("windup", "strike")
        pull = (5 if long_bow else 4) if attack == "windup" else ((7 if long_bow else 6) if attack == "thrust" else 1)
        span = 12 if long_bow else 9
        depth = 12.5 if long_bow else 10.5
        for i in range(-span, span + 1):
            t = i / float(span)
            x = bx + int(round(math.cos(t * math.pi / 2) * 3.8 - abs(t) * 1.3))
            y = int(round(by2 + t * depth))
            layer.set(x, y, WOOD_L if not long_bow else (GOLD_M if abs(i) > span - 3 else WOOD_D))
            layer.set(x + 1, y, WOOD_M if abs(i) < span - 3 else WOOD_D)
        if drawing:
            layer.line(bx + 2, by2 - depth, bx + 2 - pull, by2, CREAM_M, 1)
            layer.line(bx + 2 - pull, by2, bx + 2, by2 + depth, CREAM_M, 1)
            layer.line(bx + 2 - pull, by2, bx + 10, by2, WOOD_M, 1)
            layer.poly([(bx + 10, by2 - 2), (bx + (15 if long_bow else 14), by2), (bx + 10, by2 + 2)], STEEL_L)
            if pull >= 5:
                layer.set(bx + (14 if long_bow else 13), by2, CREAM_L)
        else:
            layer.line(bx + 2, by2 - depth, bx + 2, by2 + depth, CREAM_M, 1)
        if spec.get("quiver"):
            layer.rect(cx - 8 + lean, by + 2, 3, 7, WOOD_D)
            layer.set(cx - 8 + lean, by + 1, CREAM_L)
            layer.set(cx - 6 + lean, by + 1, GOLD_M)
        return
    if weapon in ("war_axe", "axe"):
        if attack == "windup":
            layer.line(hx - 3, hy + 1, hx - 9, by - 8, WOOD_L, 2)
            layer.line(hx - 3, hy + 1, hx - 9, by - 8, WOOD_M, 1)
            layer.poly([(hx - 12, by - 8), (hx - 6, by - 12), (hx - 2, by - 9), (hx - 5, by - 5), (hx - 9, by - 5)], STEEL_L)
            layer.line(hx - 9, by - 8, hx - 6, by - 11, STEEL_D, 1)
            layer.rect(hx - 5, by - 7, 3, 5, BRONZE_D)
        elif attack in ("strike", "thrust"):
            layer.line(hx, hy, hx + 10, by + 1, WOOD_L, 2)
            layer.line(hx, hy + 1, hx + 10, by + 2, WOOD_M, 1)
            layer.poly([(hx + 7, by - 4), (hx + 15, by - 2), (hx + 16, by + 4), (hx + 12, by + 7), (hx + 8, by + 4)], STEEL_L)
            layer.line(hx + 10, by - 1, hx + 14, by + 5, STEEL_D, 1)
            layer.rect(hx + 7, by + 1, 4, 2, BRONZE_D)
            layer.set(hx + 15, by, CREAM_L)
            for k in range(3):
                layer.line(hx + 9 + k, by - 7 + k, hx + 15 + k, by - 8 + k, (255, 244, 208, 170 - k * 35), 1)
        else:
            layer.line(hx - 1, hy + 1, hx + 2, hy - 12, WOOD_L, 2)
            layer.line(hx, hy + 1, hx + 3, hy - 12, WOOD_M, 1)
            layer.poly([(hx + 1, hy - 15), (hx + 8, hy - 13), (hx + 7, hy - 7), (hx + 3, hy - 9), (hx + 1, hy - 10)], STEEL_L)
            layer.line(hx + 2, hy - 14, hx + 7, hy - 12, STEEL_D, 1)
            layer.rect(hx + 1, hy - 10, 3, 2, BRONZE_D)
            layer.set(hx + 6, hy - 9, CREAM_L)
        return
    if weapon == "battering_ram":
        shift = 0 if attack != "strike" else 3
        if attack == "windup":
            shift = -3
        y = by + 10
        layer.line(cx + 2, y, cx + 14 + shift, y, WOOD_L, 3)
        layer.line(cx + 2, y + 1, cx + 14 + shift, y + 1, WOOD_M, 1)
        layer.poly([(cx + 13 + shift, y - 3), (cx + 20 + shift, y + 1), (cx + 13 + shift, y + 4)], BRONZE_M)
        layer.line(cx + 14 + shift, y + 1, cx + 19 + shift, y + 1, BRONZE_L, 1)
        layer.line(cx + 3, y + 2, cx + 6, y + 7, WOOD_D, 2)
        layer.line(cx + 11 + shift, y + 2, cx + 14 + shift, y + 7, WOOD_D, 2)
        layer.disc(cx + 5, y + 8, 2.2, WOOD_D)
        layer.disc(cx + 13 + shift, y + 8, 2.2, WOOD_D)
        layer.set(cx + 5, y + 8, BRONZE_M)
        layer.set(cx + 13 + shift, y + 8, BRONZE_M)
        return
    if weapon == "catapult_stone":
        if attack == "windup":
            sx, sy = cx + 3, by - 2
            layer.disc(sx, sy, 4.2, STEEL_D)
            layer.disc(sx - 1, sy - 1, 3.2, STONE_L)
            layer.disc(sx - 2, sy - 2, 1.2, CREAM_L)
        elif attack in ("strike", "thrust"):
            sx, sy = cx + 13, by - 1
            layer.disc(sx, sy, 3.8, STONE_L)
            layer.disc(sx + 1, sy + 1, 2.4, STEEL_D)
            for k in range(3):
                layer.line(cx + 3, by + 3 - k * 2, cx + 9, by + 2 - k * 2, (255, 244, 208, 170 - k * 35), 1)
        else:
            layer.disc(hx + 1, hy - 1, 3.0, STEEL_D)
            layer.disc(hx, hy - 2, 2.1, STONE_L)
            layer.set(hx - 1, hy - 3, CREAM_L)
        return
    if weapon == "naval_ram":
        if attack in ("strike", "thrust"):
            tip = cx + 19
            layer.line(cx + 2, by + 4, tip, by + 4, WOOD_L, 3)
            layer.poly([(tip - 3, by), (tip + 4, by + 4), (tip - 3, by + 8), (tip - 6, by + 4)], BRONZE_M)
            layer.line(tip - 2, by + 2, tip + 2, by + 4, BRONZE_L, 1)
            layer.set(tip + 2, by + 4, CREAM_L)
            for k in range(2):
                layer.line(cx, by + 8 + k, cx + 8 + k * 3, by + 8 + k, rgba("#8fd6e8", 190 - k * 40), 1)
        elif attack == "windup":
            layer.line(cx + 1, by + 7, cx + 10, by, WOOD_L, 3)
            layer.poly([(cx + 9, by - 3), (cx + 15, by - 1), (cx + 11, by + 3)], BRONZE_M)
        else:
            layer.line(hx - 6, by + 9, hx + 11, by + 9, WOOD_L, 3)
            layer.poly([(hx + 10, by + 6), (hx + 16, by + 9), (hx + 10, by + 12)], BRONZE_M)
            layer.line(hx + 11, by + 8, hx + 14, by + 9, BRONZE_L, 1)
        return
    if weapon == "tusks":
        shift = 5 if attack in ("strike", "thrust") else (-2 if attack == "windup" else 0)
        for off, flip in ((1, 1), (12, 1)):
            base_x = cx + off + shift
            y = by + 4
            layer.poly([(base_x, y + 7), (base_x + 2, y - 1), (base_x + 8, y - 7), (base_x + 5, y), (base_x + 4, y + 7)], CREAM_L)
            layer.line(base_x + 4, y + 3, base_x + 6, y - 3, CREAM_D, 1)
            layer.line(base_x + 1, y + 5, base_x + 3, y, STEEL_D, 1)
        if attack in ("strike", "thrust"):
            for k in range(3):
                layer.line(cx + 16 + shift, by - 4 + k * 4, cx + 20 + shift, by - 4 + k * 4, (255, 244, 208, 180 - k * 35), 1)
        return
    if weapon == "bolt_thrower":
        recoil = -2 if attack == "strike" else 0
        if attack == "windup":
            recoil = -3
        bx = cx + 3 + recoil
        y = by + 3
        layer.line(bx - 3, y, bx + 11, y, WOOD_D, 2)
        layer.line(bx - 3, y - 3, bx - 1, y + 4, WOOD_L, 2)
        layer.line(bx - 3, y + 3, bx - 1, y - 4, WOOD_L, 2)
        layer.line(bx - 2, y - 7, bx + 4, y, CREAM_M, 1)
        layer.line(bx - 2, y + 7, bx + 4, y, CREAM_M, 1)
        if attack in ("strike", "thrust"):
            layer.line(bx + 6, y, bx + 15, y, WOOD_L, 1)
            layer.poly([(bx + 14, y - 1), (bx + 18, y), (bx + 14, y + 1)], STEEL_L)
        else:
            layer.line(bx + 5, y, bx + 10, y, WOOD_L, 1)
            layer.poly([(bx + 9, y - 1), (bx + 12, y), (bx + 9, y + 1)], STEEL_L)
        return
    if weapon == "fists":
        if attack in ("strike", "thrust"):
            layer.rect(cx + 9, by + 5, 5, 4, SKIN_M)
            layer.set(cx + 13, by + 6, CREAM_L)
            layer.line(cx + 8, by + 4, cx + 13, by + 4, (255, 244, 208, 180), 1)
        elif attack == "windup":
            layer.rect(cx + 2, by + 2, 5, 4, SKIN_M)
            layer.rect(cx + 2, by + 4, 5, 2, BRONZE_D)
        else:
            layer.rect(hx, hy, 3, 3, SKIN_M)
        return
    if weapon == "staff":
        gem = spec.get("staff_gem", GOLD_L)
        raised = pose.get("cast") is not None or pose.get("work") in ("high", "hit") or attack in ("windup", "strike")
        if raised and attack in ("strike", "thrust"):
            sx = cx + 13
            top_y = by - 4
            layer.line(cx + 5, by + 8, sx, by + 2, WOOD_M, 2)
            layer.line(cx + 5, by + 7, sx - 1, by + 1, WOOD_L, 1)
        else:
            sx = hx + 2
            top_y = by - 9 if pose.get("cast") else by - 4
            layer.line(sx, 39, sx, top_y + 6, WOOD_M, 2)
            layer.line(sx - 1, 38, sx - 1, top_y + 6, WOOD_L, 1)
        # ornate head
        gy = top_y + 2
        layer.disc(sx, gy, 3.0, shade(gem, 0.7))
        layer.disc(sx, gy, 2.1, gem)
        layer.disc(sx - 0.5, gy - 0.5, 1.2, shade(gem, 1.4))
        layer.set(sx, gy, CREAM_L)
        # crescent / rings ornament
        layer.rect(sx - 3, gy + 3, 7, 1, GOLD_D)
        layer.set(sx - 4, gy, GOLD_M)
        layer.set(sx + 4, gy, GOLD_M)
        for k in (-1, 1):
            layer.set(sx + k * 3, gy - 2, GOLD_M)
        return
    if weapon == "flute":
        # double aulos pipes reaching the mouth, with gold bands
        mx, my = cx + lean + 2, by - 4
        layer.line(mx, my, cx + 11, by + 2, WOOD_L, 2)
        layer.line(mx - 1, my + 1, cx + 6, by + 8, WOOD_M, 2)
        layer.rect(cx + 9, by, 2, 2, GOLD_M)
        layer.rect(cx + 5, by + 6, 2, 2, GOLD_M)
        layer.set(cx + 12, by + 2, CREAM_L)
        return
    if weapon == "shield":
        # Psiloi: javelin in right hand (if not javelin branch)
        layer.line(hx, hy, hx + 2, hy - 6, WOOD_L, 1)
        layer.set(hx + 2, hy - 7, STEEL_L)
        return
    if tool:
        blade_c = STEEL_L
        handle_x = hx + 1
        handle_y = hy + 1
        wpose = pose.get("work")
        if tool == "axe":
            if wpose in ("high", "raise"):
                layer.line(handle_x, handle_y, handle_x + 2, handle_y - 9, WOOD_L, 2)
                layer.poly([(handle_x + 1, handle_y - 10), (handle_x + 7, handle_y - 9),
                            (handle_x + 6, handle_y - 4), (handle_x + 2, handle_y - 6)], STEEL_L)
                layer.line(handle_x + 2, handle_y - 9, handle_x + 6, handle_y - 8, STEEL_D, 1)
            elif wpose == "hit":
                layer.line(handle_x, handle_y, handle_x + 8, handle_y + 4, WOOD_L, 2)
                layer.poly([(handle_x + 7, handle_y + 2), (handle_x + 13, handle_y + 3),
                            (handle_x + 12, handle_y + 8), (handle_x + 8, handle_y + 7)], STEEL_L)
                for dx, dy, col in ((1, 0, CREAM_L), (4, -2, GOLD_M), (5, 2, STEEL_L), (-1, 3, WOOD_L)):
                    layer.set(handle_x + 9 + dx, handle_y + 6 + dy, col)
            else:
                layer.line(handle_x, handle_y, handle_x + 2, handle_y - 8, WOOD_L, 2)
                layer.poly([(handle_x + 1, handle_y - 9), (handle_x + 6, handle_y - 8),
                            (handle_x + 5, handle_y - 4), (handle_x + 2, handle_y - 5)], STEEL_L)
        elif tool == "pick":
            if wpose == "hit":
                layer.line(handle_x, handle_y, handle_x + 8, handle_y + 3, WOOD_L, 2)
                layer.line(handle_x + 5, handle_y + 4, handle_x + 12, handle_y + 1, STEEL_L, 2)
                layer.set(handle_x + 12, handle_y + 1, CREAM_L)
            elif wpose in ("high", "raise"):
                layer.line(handle_x, handle_y, handle_x + 1, handle_y - 9, WOOD_L, 2)
                layer.line(handle_x - 3, handle_y - 9, handle_x + 5, handle_y - 11, STEEL_L, 2)
            else:
                layer.line(handle_x, handle_y, handle_x + 2, handle_y - 7, WOOD_L, 2)
                layer.line(handle_x + 1, handle_y - 8, handle_x + 7, handle_y - 9, STEEL_L, 2)
        elif tool == "hoe":
            if wpose == "hit":
                layer.line(handle_x, handle_y, handle_x + 8, handle_y + 4, WOOD_L, 2)
                layer.line(handle_x + 8, handle_y + 4, handle_x + 12, handle_y + 7, STEEL_L, 2)
            elif wpose in ("high", "raise"):
                layer.line(handle_x, handle_y, handle_x + 1, handle_y - 9, WOOD_L, 2)
                layer.line(handle_x + 1, handle_y - 9, handle_x + 6, handle_y - 12, STEEL_L, 2)
            else:
                layer.line(handle_x, handle_y, handle_x + 2, handle_y - 7, WOOD_L, 2)
                layer.line(handle_x + 2, handle_y - 7, handle_x + 7, handle_y - 8, STEEL_L, 2)


def _actor_right_hand(spec, cx, by, pose):
    weapon = spec.get("weapon")
    tool = spec.get("tool")
    attack = pose.get("attack")
    work = pose.get("work")
    cast = pose.get("cast")
    hand_r = (cx + 8, by + 9)
    if attack == "windup":
        hand_r = (cx + 7, by + 2)
    elif attack == "strike":
        hand_r = (cx + 11, by + 5)
    elif attack == "thrust":
        hand_r = (cx + 13, by + 5)
    elif attack == "recover":
        hand_r = (cx + 9, by + 7)
    if work in ("raise", "high"):
        hand_r = (cx + 8, by + 2)
    elif work == "hit":
        hand_r = (cx + 11, by + 8)
    if cast:
        hand_r = (cx + 8, by + 2)
    if weapon is None and tool is None:
        hand_r = (cx + 7, by + 10)
    return hand_r


def draw_actor_frame(img, spec, clip="idle", frame=0, direction=0, show_equipment=True):
    """Draws one 48x48 actor frame (feet baseline at y=40) with outline and shading.

    ``direction`` is a canonical view in [0, 4] (south, south-east, east,
    north-east, north); western directions are produced by mirroring at runtime.
    ``show_equipment=False`` draws the body-only layer used with dynamic weapon and
    shield overlay sheets.
    """
    cx, by, waist = 24, 16, 29
    pose = _pose(clip, frame)
    cx += pose["lean"]
    by += pose["bob"]
    waist += pose["bob"]
    # shadow on final canvas
    img.ellipse(24, 40, 11.5, 3.0, (0, 0, 0, 68))
    layer = Img(48, 48)
    _draw_cape(layer, spec, 24, by, waist, pose)
    # back quiver for archers
    _draw_legs(layer, spec, 24, waist, pose)
    _draw_torso(layer, spec, 24, by, waist, pose)
    weapon = spec.get("weapon")
    attack = pose.get("attack")
    work = pose.get("work")
    cast = pose.get("cast")
    hand_r = _actor_right_hand(spec, cx, by, pose)
    hand_l = None if not spec.get("shield") else True
    _draw_arms(layer, spec, 24, by, waist, pose, hand_r, hand_l)
    hx, hy = _draw_head(layer, spec, 24, by, pose, pose["phase"])
    if direction == 4:
        _draw_back_details(layer, spec, 24, by, waist, pose)
    if show_equipment:
        _draw_shield(layer, spec, 24, by, pose)
        _draw_weapon(layer, spec, 24, by, waist, pose, hand_r)
    if direction != 0:
        layer = directional_transform(layer, direction, back=direction >= 3)
    add_outline(layer)
    composite(img, layer)
    if not show_equipment:
        return
    # Ambient cast / magic effects drawn on top without outline
    if cast and weapon == "staff":
        gem = spec.get("staff_gem", GOLD_L)
        gx, gy = cx + 10, by - 5
        rad = 8 + frame * 1.5
        blend_disc(img, gx, gy, rad, (gem[0], gem[1], gem[2], 36))
        for k in range(4):
            a = math.tau * (k / 4.0 + frame / 4.0)
            px = int(round(gx + math.cos(a) * (6 + frame * 1.3)))
            py = int(round(gy + math.sin(a) * (4 + frame * 0.8)))
            img.set(px, py, (gem[0], gem[1], gem[2], 230))
            img.set(px + 1, py, CREAM_L)
    elif cast and spec.get("faction") == "sparta":
        # flute player / support aura
        for k in range(3):
            a = math.tau * (k / 3.0 + frame / 4.0)
            px = int(round(cx + math.cos(a) * 10))
            py = int(round(24 + math.sin(a) * 4))
            img.set(px, py, GOLD_L)
            img.set(px - 1, py, (228, 181, 69, 190))


def draw_actor_weapon_frame(img, spec, clip, frame, direction, weapon_id):
    """Draws one 48x48 overlay frame containing only the requested weapon.

    The cell baseline, pose and directional transform match :func:`draw_actor_frame`
    so the overlay aligns pixel-perfectly with the body-only actor sheet.
    """
    pose = _pose(clip, frame)
    by = 16 + pose["bob"]
    waist = 29 + pose["bob"]
    cx = 24 + pose["lean"]
    temp = dict(spec)
    temp["weapon"] = weapon_id
    temp["tool"] = None
    temp.pop("javelin", None)
    hand_r = _actor_right_hand(temp, cx, by, pose)
    layer = Img(48, 48)
    _draw_weapon(layer, temp, 24, by, waist, pose, hand_r)
    if direction != 0:
        layer = directional_transform(layer, direction, back=direction >= 3)
    add_outline(layer)
    composite(img, layer)


def draw_actor_shield_frame(img, spec, clip, frame, direction, shield_id):
    """Draws one 48x48 overlay frame containing only the requested loadout shield."""
    pose = _pose(clip, frame)
    by = 16 + pose["bob"]
    temp = dict(spec)
    if shield_id == "pelta":
        temp.update(shield=rgba("#d8b06b"), shield_rim=BRONZE_M, emblem="boss", shield_size="small")
    elif shield_id == "aspis":
        temp.update(shield=RED_M, shield_rim=GOLD_M, emblem="lambda", shield_size="large")
    elif shield_id == "stationary_shield":
        temp.update(shield=GOLD_M, shield_rim=BRONZE_D, emblem="sun_gold", shield_size="large")
    else:
        temp.update(shield=GOLD_M, shield_rim=BRONZE_D, emblem="boss", shield_size="round")
    layer = Img(48, 48)
    _draw_shield(layer, temp, 24, by, pose)
    if direction != 0:
        layer = directional_transform(layer, direction, back=direction >= 3)
    add_outline(layer)
    composite(img, layer)


def draw_actor_death_frame(img, spec, frame, direction=0):
    """Draws one 48x48 falling / fallen actor frame."""
    layer = Img(48, 48)
    body = spec["body"]
    cloak = spec.get("cloak", shading_default(body))
    skin = spec["skin"]
    helmet = spec.get("helmet", "bare")
    hcol = spec.get("helmet_color", BRONZE_M)
    crest = spec.get("crest")
    shield = spec.get("shield")
    rim = spec.get("shield_rim") or BRONZE_D
    cx = 24
    img.ellipse(24, 41, 15, 3.5, (0, 0, 0, 60))
    if frame == 0:
        # reeling backwards, struck
        pose = dict(bob=1, stride=-0.4, lean=-2, phase=0.0, cape=-2, attack="windup", work=None, cast=None, step=0.0)
        layer2 = Img(48, 48)
        _draw_cape(layer2, spec, cx, 17, 30, pose)
        _draw_legs(layer2, spec, cx - 1, 30, pose)
        _draw_torso(layer2, spec, cx, 17, 30, pose)
        _draw_arms(layer2, spec, cx, 17, 30, pose, (cx - 3, 22), True if shield else None)
        _draw_head(layer2, spec, cx - 2, 17, pose, 0.0)
        # shield knocked back
        if shield:
            layer2.disc(cx - 11, 27, 6.6, rim)
            layer2.disc(cx - 11, 27, 5.2, shield)
            layer2.disc(cx - 11, 27, 2.0, GOLD_M)
        # weapon falling
        layer2.line(cx + 5, 25, cx + 15, 16, STEEL_L, 2)
        layer2.rect(cx + 3, 24, 3, 3, GOLD_D)
        for k in range(4):
            img.set(cx + 12 + k, 30 + (k % 2), (230, 164, 69, 190))
        composite(layer, layer2)
    elif frame == 1:
        # dropping to a knee
        layer.ellipse(cx, 38, 11, 3, (0, 0, 0, 60))
        layer.rect(cx - 6, 28, 12, 10, body)
        layer.rect(cx - 6, 36, 12, 2, cloak)
        layer.line(cx - 4, 37, cx - 8, 40, shade(skin, 0.8), 3)
        layer.line(cx + 3, 37, cx + 7, 40, skin, 3)
        layer.rect(cx - 8, 39, 5, 2, WOOD_D)
        layer.rect(cx + 5, 39, 5, 2, WOOD_D)
        layer.disc(cx - 1, 24, 4.0, skin)
        layer.rect(cx - 5, 20, 8, 3, hcol)
        if crest:
            layer.rect(cx - 3, 17, 5, 3, crest)
        if shield:
            layer.disc(cx - 11, 32, 6.2, rim)
            layer.disc(cx - 11, 32, 4.8, shield)
            layer.disc(cx - 11, 32, 1.8, GOLD_M)
        layer.line(cx + 5, 21, cx + 10, 34, STEEL_M, 2)
        layer.rect(cx + 4, 20, 3, 2, GOLD_D)
    elif frame == 2:
        # falling sideways
        layer.poly([(10, 27), (22, 23), (33, 29), (27, 37), (12, 35)], body)
        layer.poly([(12, 32), (28, 33), (25, 39), (10, 37)], cloak)
        layer.disc(33, 23, 4.2, skin)
        layer.rect(29, 18, 8, 3, hcol)
        if crest:
            layer.rect(31, 15, 4, 3, crest)
        layer.line(31, 36, 15, 17, STEEL_L, 2)
        if shield:
            layer.disc(9, 25, 6.4, rim)
            layer.disc(9, 25, 5.0, shield)
            layer.disc(9, 25, 2.0, GOLD_M)
    else:
        # lying on the ground, settled
        dy = 0 if frame == 3 else 1
        layer.ellipse(24, 39, 16, 3, (0, 0, 0, 60))
        layer.poly([(8, 34), (20, 30 + dy), (33, 34), (32, 39), (12, 39)], body)
        layer.poly([(19, 31 + dy), (33, 35), (31, 39), (18, 37)], cloak)
        layer.line(8, 36 + dy, 3, 35 + dy, shade(skin, 0.82), 3)
        layer.line(14, 38, 10, 40, skin, 2)
        layer.line(9, 39, 27, 37, shade(skin, 0.75), 3)
        layer.disc(34, 32 + dy, 4.2, skin)
        layer.rect(31, 28 + dy, 8, 3, hcol)
        layer.rect(37, 31 + dy, 2, 3, hcol)
        if crest:
            layer.rect(32, 25 + dy, 5, 3, crest)
        if shield:
            layer.disc(10, 29 + dy, 6.4, rim)
            layer.disc(10, 29 + dy, 5.0, shield)
            layer.disc(10, 29 + dy, 1.8, GOLD_M)
        layer.line(38, 38, 24, 41, WOOD_M, 2)
        layer.poly([(24, 40), (21, 41), (24, 43)], STEEL_L)
        if frame == 4:
            # dropped helmet / dust / blood-dark earth
            layer.disc(39, 35, 3.6, hcol)
            layer.ellipse(31, 42, 8, 1.2, rgba("#5b1b17", 120))
            for px, py, col in ((17, 28, WOOD_M), (25, 26, STEEL_D), (36, 40, GOLD_M), (6, 32, CREAM_D)):
                layer.set(px, py, col)
    add_outline(layer)
    composite(img, layer)
    if direction != 0:
        copy = directional_transform(img, direction, back=direction >= 3)
        for yy in range(img.h):
            img.px[yy] = copy.px[yy]


def shading_default(c):
    return shade(c, 0.62)


# ---------------------------------------------------------------------------
# Mounts and animals
# ---------------------------------------------------------------------------
def _horse_palette(faction):
    if faction == "persia":
        return dict(coat=rgba("#8a6440"), lit=rgba("#b38a5a"), dark=rgba("#5d4127"), mane=rgba("#3a2717"),
                    hoof=rgba("#2a211a"), tack=BLUE_M, trim=GOLD_M, cloth=BLUE_D)
    if faction == "egypt":
        return dict(coat=rgba("#c79b62"), lit=rgba("#e7c48c"), dark=rgba("#916b40"), mane=rgba("#5c4127"),
                    hoof=rgba("#382b20"), tack=GOLD_M, trim=BLUE_M, cloth=GOLD_D)
    return dict(coat=rgba("#7c5634"), lit=rgba("#a77d52"), dark=rgba("#503520"), mane=rgba("#2b1c12"),
                hoof=rgba("#231b16"), tack=RED_M, trim=GOLD_M, cloth=RED_D)


def draw_horse_frame(img, faction="sparta", armor=False, armored_full=False):
    """Draws a 48x48 side-profile horse facing right, baseline y=40."""
    pal = _horse_palette(faction)
    coat, lit, dark, mane = pal["coat"], pal["lit"], pal["dark"], pal["mane"]
    img.ellipse(23, 40, 15, 3.0, (0, 0, 0, 64))
    layer = Img(48, 48)
    # tail
    for i in range(10):
        t = i / 9.0
        tx = int(round(9 - t * 5.5 - math.sin(t * math.pi) * 1.2))
        ty = int(round(22 + t * 15))
        layer.rect(tx, ty, 2, 2, mane if i % 2 == 0 else dark)
        if i < 5:
            layer.set(tx - 1, ty, shade(mane, 1.35))
    # far legs
    for lx, col in ((14, dark), (30, dark)):
        layer.rect(lx, 28, 3, 10, col)
        layer.rect(lx, 36, 2, 3, col)
        layer.rect(lx - 1, 38, 4, 2, pal["hoof"])
    # body
    for y in range(19, 33):
        for x in range(9, 37):
            dx = (x - 22.5) / 14.0
            dy = (y - 25.5) / 7.2
            d = dx * dx + dy * dy
            if d <= 1.0:
                c = coat
                if y <= 22:
                    c = lit
                elif y >= 29:
                    c = dark
                if x < 14 and y < 27:
                    c = lit if y < 24 else coat
                if x > 30 and y > 25:
                    c = shade(coat, 0.86)
                layer.set(x, y, c)
    # rump/chest muscle highlights
    disc_px(layer, 15, 23, 4.2, lit, condition=lambda x, y: y <= 24)
    disc_px(layer, 31, 23, 4.0, lit, condition=lambda x, y: x >= 29 and y <= 25)
    layer.set(13, 22, shade(lit, 1.12))
    layer.set(14, 21, shade(lit, 1.12))
    layer.set(30, 21, shade(lit, 1.1))
    # belly shading
    for x in range(13, 33):
        layer.set(x, 31, dark)
        if x % 3 == 0:
            layer.set(x, 30, shade(dark, 1.12))
    # near legs
    for lx, col in ((16, coat), (32, coat)):
        layer.rect(lx, 28, 4, 9, col)
        layer.rect(lx + 1, 35, 3, 4, shade(col, 0.82))
        layer.rect(lx - 1, 38, 5, 2, pal["hoof"])
        layer.set(lx - 1, 38, shade(pal["hoof"], 1.6))
        # knee highlight
        layer.set(lx, 33, lit)
    # neck
    layer.poly([(30, 19), (36, 19), (43, 13), (43, 19), (38, 25), (32, 28)], coat)
    layer.poly([(32, 19), (36, 19), (42, 14), (41, 17), (36, 23), (32, 25)], lit)
    layer.poly([(33, 24), (39, 22), (38, 26), (32, 29)], dark)
    # mane along the crest
    for i in range(10):
        t = i / 9.0
        mx = int(round(35.0 + t * 7.5 - t * 1.2))
        my = int(round(19.5 - t * 6.2))
        layer.rect(mx - 1, my, 2, 3, mane)
        if i % 2 == 0:
            layer.set(mx - 1, my, shade(mane, 1.4))
    # head
    layer.poly([(38, 12), (42, 11), (46, 15), (46, 19), (43, 21), (40, 19), (38, 16)], coat)
    layer.poly([(39, 12), (42, 12), (45, 15), (45, 17), (42, 16), (39, 15)], lit)
    layer.rect(44, 17, 2, 2, shade(coat, 0.72))
    layer.set(42, 15, BLACK)
    layer.set(42, 15, rgba("#f7f0dc"))
    layer.set(41, 15, BLACK)
    layer.set(45, 18, BLACK)
    layer.line(44, 19, 46, 19, dark, 1)
    # ears
    layer.poly([(38, 10), (39, 12), (37, 13)], coat)
    layer.poly([(41, 10), (42, 12), (40, 12)], coat)
    layer.set(38, 11, lit)
    layer.set(41, 11, lit)
    # bridle and tack
    layer.line(38, 14, 41, 21, WOOD_XD, 1)
    layer.line(42, 17, 45, 17, WOOD_XD, 1)
    layer.set(41, 20, pal["trim"])
    layer.set(43, 17, pal["trim"])
    # saddle blanket and saddle
    layer.poly([(17, 20), (28, 20), (29, 28), (19, 29), (16, 26)], pal["cloth"])
    layer.line(17, 20, 28, 20, pal["trim"], 1)
    layer.line(19, 28, 29, 27, pal["trim"], 1)
    layer.rect(20, 19, 6, 4, WOOD_D)
    layer.rect(21, 19, 4, 2, WOOD_M)
    layer.line(28, 25, 36, 17, WOOD_XD, 1)  # rein
    layer.set(22, 26, pal["trim"])
    layer.set(25, 25, pal["trim"])
    # armored barding
    if armor:
        # chest and neck plates, chanfron
        layer.poly([(30, 20), (36, 21), (37, 29), (31, 28)], BRONZE_M)
        layer.poly([(31, 21), (35, 22), (35, 27), (32, 26)], BRONZE_L)
        layer.line(31, 24, 36, 25, BRONZE_D, 1)
        layer.poly([(39, 11), (43, 12), (45, 15), (43, 18), (39, 16)], BRONZE_M)
        layer.line(40, 12, 43, 17, BRONZE_L, 1)
        layer.set(43, 14, pal["trim"])
        # scale skirt over flank
        for k in range(4):
            layer.rect(13 + k * 4, 27, 5, 5, pal["cloth"])
            layer.set(13 + k * 4, 31, pal["trim"])
            layer.set(16 + k * 4, 31, pal["trim"])
    if armored_full:
        # ornate caparison covering body, gold medallions and crest
        layer.poly([(10, 23), (30, 20), (34, 27), (30, 33), (12, 32), (8, 27)], pal["cloth"])
        for ex in range(10, 33, 6):
            layer.set(ex, 23 + (ex // 6) % 2, pal["trim"])
            layer.rect(ex, 29, 3, 2, pal["trim"])
        layer.poly([(31, 18), (37, 19), (39, 27), (33, 28)], pal["cloth"])
        layer.line(32, 20, 37, 26, pal["trim"], 1)
        for k in range(3):
            layer.set(34, 17 - k, pal["trim"])
            layer.set(35, 16 - k, pal["trim"] if k % 2 == 0 else RED_L)
        # gold chanfron horn plate
        layer.poly([(38, 10), (43, 11), (46, 15), (43, 18), (38, 16)], GOLD_M)
        layer.line(39, 12, 44, 16, GOLD_L, 1)
        layer.set(42, 13, RED_L)
        layer.poly([(40, 9), (41, 4), (42, 9)], GOLD_L)
    add_outline(layer)
    composite(img, layer)


def draw_camel_frame(img, faction="persia"):
    """Draws a 48x48 side-profile camel facing right, baseline y=40."""
    body = rgba("#c08e56")
    lit = rgba("#e0b478")
    dark = rgba("#8b6239")
    dark2 = rgba("#644425")
    img.ellipse(23, 40, 15, 3.0, (0, 0, 0, 64))
    layer = Img(48, 48)
    cloth = BLUE_M if faction != "egypt" else GOLD_D
    trim = GOLD_L if faction != "egypt" else BLUE_L
    # tail
    layer.line(9, 24, 5, 35, dark, 2)
    layer.rect(4, 34, 2, 3, dark2)
    # far legs
    for lx in (14, 30):
        layer.rect(lx, 28, 3, 10, dark)
        layer.rect(lx, 35, 2, 4, dark2)
        layer.rect(lx - 1, 38, 4, 2, WOOD_XD)
    # body
    for y in range(21, 34):
        for x in range(9, 35):
            dx = (x - 22) / 13.0
            dy = (y - 27) / 6.2
            if dx * dx + dy * dy <= 1.0:
                c = body
                if y <= 24:
                    c = lit
                elif y >= 31:
                    c = dark
                layer.set(x, y, c)
    # hump
    for y in range(15, 25):
        for x in range(15, 29):
            dx = (x - 22) / 6.6
            dy = (y - 24) / 8.4
            if dx * dx + dy * dy <= 1.0:
                c = lit if y < 20 else body
                if x > 25:
                    c = shade(body, 0.88)
                layer.set(x, y, c)
    # shaggy fur tufts on hump/neck
    for k in range(8):
        layer.set(16 + k * 2, 17 + (k % 3), shade(lit, 1.08))
    # neck
    layer.poly([(30, 24), (36, 22), (41, 14), (44, 15), (43, 20), (37, 29), (30, 29)], body)
    layer.poly([(32, 24), (37, 22), (41, 15), (42, 17), (37, 25), (32, 27)], lit)
    layer.line(37, 29, 42, 20, dark, 2)
    # head
    layer.poly([(39, 12), (43, 11), (47, 14), (47, 17), (44, 18), (41, 17), (39, 15)], lit)
    layer.line(42, 16, 46, 16, dark, 1)
    layer.set(44, 13, BLACK)
    layer.set(44, 13, CREAM_L)
    layer.set(46, 15, dark2)
    layer.poly([(39, 10), (40, 12), (38, 13)], body)
    layer.set(39, 11, lit)
    # near long legs with knees
    for lx, bend in ((16, 1), (32, -1)):
        layer.rect(lx, 29, 4, 6, body)
        layer.rect(lx + bend, 34, 3, 5, dark)
        layer.rect(lx + bend - 1, 38, 5, 2, WOOD_XD)
        layer.set(lx + bend, 35, lit)
        layer.set(lx, 30, lit)
    # saddle blanket with tassels and packs
    layer.poly([(16, 20), (27, 20), (29, 28), (18, 29), (15, 26)], cloth)
    layer.line(16, 20, 27, 20, trim, 1)
    layer.line(18, 28, 29, 27, trim, 1)
    for k in range(3):
        layer.line(18 + k * 4, 29, 18 + k * 4, 32, trim, 1)
        layer.set(18 + k * 4, 32, GOLD_M)
    layer.rect(19, 15, 3, 5, WOOD_D)
    layer.rect(24, 15, 3, 5, WOOD_D)
    layer.rect(19, 15, 3, 2, WOOD_M)
    layer.rect(24, 15, 3, 2, WOOD_M)
    # bridle rope
    layer.line(40, 15, 44, 18, WOOD_XD, 1)
    layer.set(42, 17, trim)
    layer.line(27, 24, 39, 15, WOOD_XD, 1)
    add_outline(layer)
    composite(img, layer)


def draw_elephant_frame(img, war=False, faction="persia"):
    """Draws a 64x64 side-profile elephant facing right, baseline y=48."""
    gray = rgba("#77736d")
    lit = rgba("#9d9890")
    dark = rgba("#57534e")
    dark2 = rgba("#3e3b37")
    ivory = rgba("#f2ead4")
    img.ellipse(32, 48, 24, 4.0, (0, 0, 0, 70))
    layer = Img(64, 64)
    cloth = (RED_M if faction == "egypt" else BLUE_M) if war else (GOLD_D if faction == "egypt" else BLUE_D)
    trim = GOLD_L if war else GOLD_M
    # tail
    layer.line(12, 29, 8, 44, dark, 2)
    layer.rect(6, 42, 3, 5, dark2)
    # far legs
    for lx in (17, 40):
        layer.rect(lx, 38, 6, 12, dark)
        layer.rect(lx, 46, 8, 3, dark2)
        layer.set(lx + 1, 47, ivory)
        layer.set(lx + 5, 47, ivory)
    # body
    for y in range(22, 45):
        for x in range(10, 46):
            dx = (x - 28) / 18.5
            dy = (y - 33.5) / 11.5
            if dx * dx + dy * dy <= 1.0:
                c = gray
                if y <= 27:
                    c = lit
                elif y >= 40:
                    c = dark
                if x > 38 and y > 32:
                    c = shade(gray, 0.9)
                layer.set(x, y, c)
    # skin wrinkles/highlights
    for k in range(5):
        layer.line(15, 26 + k * 3, 25, 24 + k * 3, shade(gray, 0.86 if k % 2 else 1.1), 1)
    disc_px(layer, 20, 30, 6, lit, condition=lambda x, y: y <= 31 and x < 26)
    # near legs with toenails
    for lx in (15, 37):
        layer.rect(lx, 39, 8, 10, gray)
        layer.rect(lx + 1, 38, 6, 4, lit)
        layer.rect(lx, 46, 10, 3, dark2)
        for tx in (lx + 1, lx + 4, lx + 7):
            layer.set(tx, 47, ivory)
            layer.line(lx + 1, 41, lx + 6, 45, dark, 1)
    # head
    for y in range(24, 45):
        for x in range(38, 55):
            dx = (x - 44) / 10.8
            dy = (y - 34) / 11.0
            if dx * dx + dy * dy <= 1.0:
                c = gray
                if y <= 29:
                    c = lit
                elif x > 50:
                    c = shade(gray, 0.9)
                layer.set(x, y, c)
    # forehead dome
    disc_px(layer, 43, 26, 7.0, lit)
    disc_px(layer, 46, 29, 5.0, gray)
    # ear (large fan behind eye)
    layer.poly([(39, 24), (49, 25), (52, 34), (47, 43), (39, 40), (36, 32)], dark)
    layer.poly([(40, 26), (47, 27), (49, 33), (46, 40), (40, 38), (38, 32)], shade(gray, 0.95))
    layer.line(42, 28, 45, 36, dark, 1)
    # eye
    layer.rect(49, 30, 2, 2, BLACK)
    layer.set(49, 30, CREAM_L)
    layer.rect(48, 29, 3, 1, dark2)
    # trunk curving down and forward
    for i in range(20):
        t = i / 19.0
        tx = 52 + math.sin(t * 2.4) * 5.0 + t * 3.5
        ty = 34 + t * 15 - (t ** 3) * 3.0
        w = 5 if t < 0.6 else 4
        layer.rect(int(round(tx)), int(round(ty)), w, 3, gray if int(t * 20) % 4 else lit)
        layer.rect(int(round(tx + w - 1)), int(round(ty)), 1, 3, dark)
    # trunk tip curl
    layer.rect(58, 44, 4, 3, gray)
    layer.rect(59, 42, 3, 2, dark)
    layer.set(61, 43, lit)
    # tusks
    layer.poly([(53, 37), (60, 35), (62, 38), (57, 40), (53, 40)], ivory)
    layer.line(54, 38, 60, 37, shade(ivory, 0.82), 1)
    layer.poly([(50, 39), (55, 37), (56, 39), (51, 41)], shade(ivory, 0.9))
    # head/back cloth and howdah or riders
    if war:
        # caparison
        layer.poly([(12, 28), (36, 22), (42, 30), (38, 42), (16, 41), (10, 34)], cloth)
        for k in range(5):
            layer.rect(14 + k * 5, 27 + (k % 2), 3, 3, trim)
            layer.line(14 + k * 5, 33, 13 + k * 5, 40, trim, 1)
        layer.line(12, 28, 36, 22, trim, 1)
        # head armor
        layer.poly([(42, 24), (48, 24), (51, 29), (46, 31), (41, 28)], BRONZE_M)
        layer.line(43, 25, 49, 29, GOLD_L, 1)
        layer.set(46, 25, RED_L)
        layer.rect(49, 29, 1, 2, GOLD_L)
        # gold tusk caps
        layer.set(60, 36, GOLD_L)
        layer.set(61, 37, GOLD_M)
        layer.set(59, 36, GOLD_L)
        # howdah tower on the back
        layer.rect(19, 13, 18, 14, WOOD_M)
        layer.rect(19, 13, 18, 2, WOOD_L)
        layer.rect(18, 24, 20, 3, WOOD_D)
        for px in (20, 26, 32):
            layer.rect(px, 15, 2, 9, WOOD_D)
            layer.set(px, 15, WOOD_L)
        layer.rect(21, 17, 4, 5, dark2)
        layer.rect(27, 17, 4, 5, dark2)
        # archers peeking from howdah
        for hx in (23, 29):
            layer.disc(hx, 16, 2.2, SKIN_M)
            layer.rect(hx - 2, 13, 5, 2, BRONZE_M)
            layer.set(hx + 1, 16, BLACK)
            layer.line(hx + 2, 18, hx + 5, 12, WOOD_L, 1)
        # crenellated top + banner
        for bx in (19, 24, 29, 34):
            layer.rect(bx, 10, 3, 4, WOOD_M)
            layer.set(bx, 10, WOOD_L)
        layer.rect(35, 4, 1, 10, WOOD_D)
        layer.rect(36, 4, 7, 4, cloth if cloth != RED_M else RED_L)
        layer.set(36, 4, trim)
    else:
        # compact saddle cloth with tassels, mahout with goad, and rope halter
        layer.poly([(18, 25), (30, 23), (34, 30), (29, 35), (20, 34), (16, 29)], cloth)
        layer.line(18, 25, 30, 23, trim, 2)
        layer.line(20, 34, 29, 35, trim, 1)
        for k in range(3):
            layer.set(20 + k * 4, 26 + k % 2, trim)
            layer.line(21 + k * 4, 35, 21 + k * 4, 38, trim, 1)
        layer.rect(21, 20, 7, 4, WOOD_D)
        layer.rect(22, 19, 5, 2, WOOD_M)
        layer.line(28, 25, 34, 22, WOOD_XD, 1)
        # mahout seated on the neck
        layer.rect(35, 22, 5, 6, CREAM_M)
        layer.line(35, 25, 37, 28, CREAM_L, 1)
        layer.disc(38, 20, 2.6, SKIN_D)
        layer.rect(35, 17, 6, 2, CREAM_M)
        layer.rect(35, 18, 7, 1, BLUE_M)
        layer.set(39, 20, BLACK)
        layer.line(39, 23, 43, 31, WOOD_M, 2)
        layer.set(43, 31, GOLD_M)
        # rope halter
        layer.line(44, 27, 51, 31, WOOD_XD, 1)
        layer.line(45, 30, 50, 33, WOOD_XD, 1)
        layer.line(46, 26, 49, 29, trim, 1)
    add_outline(layer)
    composite(img, layer)


def _panther_pose(clip, frame):
    if clip == "idle":
        ph = math.tau * frame / 4.0
        return dict(dx=0, dy=int(round(math.sin(ph) * 0.5)), stride=0.0, tail=math.sin(ph) * 2.0,
                    head=0, jaw=False, lunge=0, cast=False, death=None)
    if clip == "walk":
        ph = math.tau * frame / 6.0
        return dict(dx=0, dy=-int(round(abs(math.cos(ph)) * 0.7)), stride=math.sin(ph),
                    tail=math.sin(ph + 0.8) * 2.5, head=0, jaw=False, lunge=0, cast=False, death=None)
    if clip == "attack":
        states = [
            dict(dx=-2, dy=0, stride=-0.5, tail=2.5, head=-1, jaw=False, lunge=-2, cast=False, death=None),
            dict(dx=1, dy=-1, stride=0.4, tail=-1.0, head=-1, jaw=True, lunge=1, cast=False, death=None),
            dict(dx=4, dy=-2, stride=0.9, tail=-2.5, head=0, jaw=True, lunge=4, cast=False, death=None),
            dict(dx=2, dy=0, stride=0.4, tail=1.0, head=0, jaw=True, lunge=2, cast=False, death=None),
        ]
        return states[frame % 4]
    if clip == "work":
        ph = math.tau * frame / 4.0
        return dict(dx=0, dy=int(round(math.sin(ph))), stride=0.0, tail=math.cos(ph) * 2.0,
                    head=1, jaw=frame == 2, lunge=0, cast=False, death=None)
    if clip == "cast":
        ph = math.tau * frame / 4.0
        return dict(dx=0, dy=-1, stride=0.0, tail=math.sin(ph) * 2.0, head=-1, jaw=True, lunge=0, cast=True, death=None)
    return dict(dx=0, dy=0, stride=0.0, tail=0.0, head=0, jaw=False, lunge=0, cast=False, death=frame)


def draw_panther_frame(img, clip="idle", frame=0):
    """Draws a 48x48 sacred panther facing right, baseline y=40."""
    p = _panther_pose(clip, frame)
    img.ellipse(24, 40, 13, 2.6, (0, 0, 0, 64))
    layer = Img(48, 48)
    black = rgba("#20222c")
    mid = rgba("#2f3340")
    lit = rgba("#4b5266")
    dark = rgba("#12131a")
    gold = GOLD_M
    if clip == "death":
        f = frame
        if f == 0:
            layer.poly([(12, 27), (28, 24), (37, 30), (30, 36), (14, 35)], black)
            layer.disc(36, 25, 4.4, mid)
            layer.poly([(34, 23), (35, 19), (37, 22)], black)
            layer.poly([(38, 23), (41, 19), (40, 24)], black)
            layer.line(14, 34, 10, 40, dark, 3)
            layer.line(28, 35, 31, 40, dark, 3)
            layer.set(37, 25, gold)
        elif f == 1:
            layer.poly([(12, 31), (29, 29), (36, 34), (27, 39), (14, 38)], black)
            layer.poly([(18, 31), (30, 32), (28, 36), (17, 36)], mid)
            layer.disc(36, 32, 4.0, mid)
            layer.line(16, 38, 12, 40, dark, 3)
            layer.line(28, 39, 32, 40, dark, 3)
            layer.set(37, 32, rgba("#a08f58"))
        else:
            dy = 0 if f < 4 else 1
            layer.poly([(9, 37), (23, 34 + dy), (37, 37), (35, 40), (12, 40)], black)
            layer.poly([(16, 36 + dy), (28, 35 + dy), (31, 39), (17, 39)], mid)
            layer.disc(38, 35 + dy, 4.0, mid)
            layer.poly([(36, 33 + dy), (37, 29 + dy), (39, 33 + dy)], black)
            layer.line(10, 38, 5, 36, dark, 2)
            layer.set(39, 35 + dy, rgba("#8c7a44"))
            if f == 4:
                for px, py, col in ((20, 31, lit), (30, 31, gold), (14, 40, CREAM_D)):
                    layer.set(px, py, col)
        add_outline(layer)
        composite(img, layer)
        return
    cx, cy = 23 + p["dx"], 29 + p["dy"]
    stride = p["stride"]
    # tail curling behind
    tail_phase = p["tail"]
    for i in range(9):
        t = i / 8.0
        tx = cx - 10 - math.sin(t * 2.3) * 4.0 - t * 2.5
        ty = cy - 2 - t * 9 + math.sin(t * 4.0 + tail_phase) * 1.5
        layer.rect(int(round(tx)), int(round(ty)), 2, 2, black if i % 3 else mid)
        if i > 5:
            layer.set(int(round(tx)), int(round(ty)), gold)
    # far legs
    for lx, off in ((cx - 5, -1), (cx + 7, 1)):
        fx = int(round(lx + stride * 3.0 * off))
        layer.line(lx, cy + 3, fx, 39, dark, 3)
    # body
    for y in range(cy - 6, cy + 7):
        for x in range(int(cx - 11), int(cx + 11)):
            dx = (x - cx) / 10.5
            dy = (y - cy) / 5.0
            if dx * dx + dy * dy <= 1.0:
                c = black
                if y <= cy - 2:
                    c = mid
                if y <= cy - 4 and x < cx + 4:
                    c = lit
                layer.set(x, y, c)
    # shoulder and haunch shading
    disc_px(layer, cx - 5, cy - 1, 4.2, mid, condition=lambda x, y: y <= cy)
    disc_px(layer, cx + 5, cy, 3.8, mid, condition=lambda x, y: y <= cy + 2)
    layer.set(int(cx - 7), int(cy - 3), lit)
    layer.set(int(cx + 3), int(cy - 4), lit)
    # near legs with paws
    for lx, off in ((cx - 7, 1), (cx + 5, -1)):
        fx = int(round(lx + stride * 3.4 * off + p["lunge"] * 0.5))
        fy = 40 - (2 if (stride * off > 0.55) else 0)
        layer.line(lx, cy + 3, fx, fy - 2, black, 3)
        layer.rect(fx - 1, fy - 2, 4, 2, mid)
        layer.set(fx + 2, fy - 1, gold if clip == "cast" else dark)
    # head
    hx = cx + 10 + p["lunge"] * 0.4
    hy = cy - 4 + p["head"]
    layer.disc(hx, hy, 4.6, black)
    layer.disc(hx - 1, hy - 1, 3.2, mid)
    layer.poly([(hx - 3, hy - 3), (hx - 4, hy - 8), (hx - 1, hy - 4)], black)
    layer.poly([(hx + 1, hy - 4), (hx + 3, hy - 8), (hx + 3, hy - 3)], black)
    layer.set(hx - 3, hy - 6, gold if clip == "cast" else black)
    layer.set(hx + 2, hy - 6, gold if clip == "cast" else black)
    # muzzle
    layer.poly([(hx + 2, hy + 1), (hx + 6, hy + 2), (hx + 5, hy + 4), (hx + 1, hy + 4)], mid)
    layer.set(hx + 5, hy + 2, dark)
    layer.set(hx + 3, hy + 1, gold)
    layer.set(hx + 4, hy + 1, BLACK)
    if p["jaw"]:
        layer.line(hx + 2, hy + 4, hx + 6, hy + 5, CREAM_L, 1)
        layer.set(hx + 4, hy + 5, CREAM_L)
        if clip == "attack" and frame in (1, 2):
            for k in range(3):
                layer.line(hx + 5, hy + 2, hx + 10 + k, hy - 1 + k * 2, (255, 240, 190, 180 - k * 35), 1)
    # gold collar and markings
    layer.line(hx - 4, hy + 2, hx - 1, hy + 4, gold, 2)
    layer.set(hx - 3, hy + 3, RED_L)
    # cast aura
    if p["cast"]:
        for k in range(4):
            a = math.tau * (k / 4.0 + frame / 4.0)
            px = int(round(cx + math.cos(a) * 12))
            py = int(round(cy + math.sin(a) * 5))
            layer.set(px, py, gold)
            layer.set(px + 1, py, CREAM_L)
        blend_ellipse(img, cx, cy + 1, 15, 5.5, rgba("#ffd166", 70))
    add_outline(layer)
    composite(img, layer)


# ---------------------------------------------------------------------------
# Battering ram (56x48, baseline y=40)
# ---------------------------------------------------------------------------
def draw_ram_frame(img, faction="sparta", clip="idle", frame=0):
    """Draws a 64x48 battering ram with a clear log, bronze head, roof and two wheels."""
    cloth = RED_M if faction == "sparta" else (GOLD_D if faction == "egypt" else BLUE_M)
    cloth_l = RED_L if faction == "sparta" else (GOLD_M if faction == "egypt" else BLUE_L)
    trim = GOLD_M if faction != "egypt" else BLUE_M
    img.ellipse(32, 45, 29, 3.2, (0, 0, 0, 64))
    if clip == "death" and frame >= 1:
        layer = Img(64, 48)
        settle = frame - 1
        layer.rect(7, 29 + settle, 48, 5, WOOD_D)
        layer.rect(11, 34 + settle, 39, 3, WOOD_M)
        layer.poly([(10, 29 + settle), (17, 19 + settle), (46, 21 + settle), (54, 29 + settle)], shade(cloth, 0.72))
        layer.rect(12, 25 + settle, 41, 2, shade(cloth_l, 0.75))
        layer.rect(46, 29 + settle, 13, 4, BRONZE_D)
        for wx in (19, 49):
            layer.disc(wx, 38 + settle, 5.2, WOOD_XD)
            layer.disc(wx, 38 + settle, 3.8, WOOD_M)
            layer.disc(wx, 38 + settle, 1.2, BRONZE_D)
        for k in range(5):
            layer.set(17 + k * 7, 23 + settle + (k % 2), STONE_L)
        if frame >= 3:
            layer.ellipse(32, 45, 24, 3.5, rgba("#c9b892", 80))
        add_outline(layer)
        composite(img, layer)
        return
    phase = math.tau * frame / (6.0 if clip == "walk" else 4.0)
    bob = int(round(abs(math.sin(phase)) * 0.8)) if clip in ("walk", "work", "attack") else 0
    roll = 0
    if clip == "walk":
        roll = int(round(math.sin(phase) * 1.0))
    elif clip == "attack":
        roll = (-2, 0, 4, 1)[frame % 4]
    elif clip == "work":
        roll = 1 if frame % 2 else 0
    layer = Img(64, 48)
    cx0 = 4 + roll
    # Underframe and axles.
    layer.rect(cx0 + 3, 31 - bob, 49, 4, WOOD_D)
    layer.rect(cx0 + 5, 30 - bob, 45, 2, WOOD_M)
    layer.rect(cx0 + 7, 35 - bob, 42, 2, WOOD_XD)
    layer.rect(cx0 + 16, 35 - bob, 2, 4, WOOD_D)
    layer.rect(cx0 + 38, 35 - bob, 2, 4, WOOD_D)
    # Large spoked wheels.
    wheel_phase = phase if clip in ("walk", "work", "attack") else (math.tau * frame / 4.0)
    for wx in (cx0 + 14, cx0 + 44):
        wy = 39 - bob
        layer.disc(wx, wy, 7.2, WOOD_XD)
        layer.disc(wx, wy, 5.8, WOOD_M)
        layer.disc(wx, wy, 4.6, shade(WOOD_M, 0.88))
        layer.disc(wx, wy, 1.9, BRONZE_M)
        layer.disc(wx, wy, 1.0, GOLD_M)
        for k in range(6):
            a = wheel_phase + k * math.pi / 3.0
            layer.line(wx, wy, wx + math.cos(a) * 5.0, wy + math.sin(a) * 5.0, WOOD_D, 1)
        layer.set(wx - 2, wy - 4, WOOD_L)
        layer.set(wx + 2, wy + 3, WOOD_XD)
    # Dark interior and crew peeking from under the eaves.
    layer.rect(cx0 + 8, 19 - bob, 38, 10, rgba("#2a1d14"))
    for hx2 in (cx0 + 22, cx0 + 33):
        layer.disc(hx2, 22 - bob, 2.5, SKIN_M)
        layer.rect(hx2 - 3, 19 - bob, 6, 2, BRONZE_M if faction == "sparta" else trim)
        layer.set(hx2 + 1, 22 - bob, BLACK)
        layer.set(hx2 + 1, 24 - bob, SKIN_D)
        if faction == "sparta":
            layer.rect(hx2 - 1, 17 - bob, 2, 2, RED_L)
    # Protective peaked roof with ribs and cloth trim.
    layer.poly([(cx0 + 5, 29 - bob), (cx0 + 12, 13 - bob), (cx0 + 36, 13 - bob), (cx0 + 45, 29 - bob)], cloth)
    layer.poly([(cx0 + 8, 27 - bob), (cx0 + 14, 15 - bob), (cx0 + 34, 15 - bob), (cx0 + 40, 27 - bob)], cloth_l)
    layer.rect(cx0 + 12, 12 - bob, 25, 3, WOOD_M)
    layer.rect(cx0 + 12, 12 - bob, 25, 1, WOOD_L)
    for rx in (cx0 + 17, cx0 + 25, cx0 + 33):
        layer.line(rx, 15 - bob, rx - 3, 27 - bob, shade(cloth, 0.68), 1)
        layer.set(rx, 15 - bob, WOOD_L)
    trim_wob = int(round(math.sin(phase) * 1.0))
    layer.rect(cx0 + 6 + trim_wob, 27 - bob, 38, 2, trim)
    layer.rect(cx0 + 6 + trim_wob, 29 - bob, 38, 1, shade(cloth, 0.72))
    # Two hanging round shields on the flank.
    for k, sx in enumerate((cx0 + 15, cx0 + 37)):
        layer.disc(sx, 25 - bob, 3.0, BRONZE_D)
        layer.disc(sx, 25 - bob, 2.1, cloth if k == 0 else cloth_l)
        layer.set(sx - 1, 24 - bob, GOLD_L)
    # Prominent ram log and bronze ram head protruding to the right.
    layer.rect(cx0 + 6, 29 - bob, 43, 4, WOOD_M)
    layer.rect(cx0 + 6, 29 - bob, 43, 1, WOOD_L)
    layer.rect(cx0 + 6, 32 - bob, 43, 1, WOOD_XD)
    layer.rect(cx0 + 13, 28 - bob, 2, 6, WOOD_XD)
    layer.rect(cx0 + 36, 28 - bob, 2, 6, WOOD_XD)
    layer.rect(cx0 + 13, 28 - bob, 1, 5, WOOD_L)
    layer.rect(cx0 + 36, 28 - bob, 1, 5, WOOD_L)
    hx = cx0 + 47
    layer.poly([(hx - 1, 27 - bob), (hx + 5, 23 - bob), (hx + 11, 27 - bob), (hx + 10, 33 - bob),
                (hx + 1, 34 - bob), (hx - 2, 31 - bob)], BRONZE_M)
    layer.poly([(hx + 1, 27 - bob), (hx + 5, 25 - bob), (hx + 9, 27 - bob), (hx + 7, 30 - bob),
                (hx + 2, 30 - bob)], BRONZE_L)
    layer.line(hx + 3, 30 - bob, hx + 8, 30 - bob, BRONZE_D, 1)
    layer.set(hx + 5, 28 - bob, BLACK)
    layer.set(hx + 4, 29 - bob, CREAM_L)
    layer.set(hx + 2, 32 - bob, RED_L if faction == "sparta" else CREAM_L)
    # Horns / ears on the ram head.
    layer.line(hx + 2, 24 - bob, hx - 1, 19 - bob, BRONZE_L, 2)
    layer.line(hx + 7, 23 - bob, hx + 10, 18 - bob, BRONZE_L, 2)
    layer.set(hx - 1, 18 - bob, GOLD_L)
    layer.set(hx + 10, 17 - bob, GOLD_L)
    # Pennant above the roof.
    wave = int(round(math.sin(phase) * 1.2))
    layer.rect(cx0 + 25, 3 - bob, 1, 10, WOOD_D)
    layer.poly([(cx0 + 26, 4 - bob), (cx0 + 35 + wave, 5 - bob), (cx0 + 25, 9 - bob)], cloth_l)
    layer.set(cx0 + 26, 4 - bob, trim)
    layer.set(cx0 + 29, 6 - bob, trim)
    # Motion dust and action flourishes.
    if clip == "walk":
        for k in range(3):
            layer.set(cx0 + 2 - frame % 2 - k * 2, 40 - (k % 2), rgba("#d9c9a3", 170 - k * 30))
    if clip == "attack" and frame in (1, 2):
        for k in range(4):
            layer.line(hx + 12 + k, 23 - bob + k * 2, hx + 17 + k, 21 - bob + k * 2,
                       (255, 244, 208, 200 - k * 35), 1)
        layer.set(hx + 12, 28 - bob, CREAM_L)
    if clip == "work":
        layer.set(hx + 3, 19 - bob - frame % 2, GOLD_L)
        layer.set(cx0 + 25, 1 - bob, trim)
    if clip == "cast":
        blend_ellipse(layer, cx0 + 25, 24, 24, 9, rgba("#ffe08a", 60))
        for k in range(4):
            a = math.tau * (k / 4.0 + frame / 4.0)
            layer.set(int(round(cx0 + 25 + math.cos(a) * 21)), int(round(24 + math.sin(a) * 6)), GOLD_L)
    add_outline(layer)
    composite(img, layer)


# ---------------------------------------------------------------------------
# Ships (48x48 or 56x48, waterline around y=38-40)
# ---------------------------------------------------------------------------
def _ship_palette(faction):
    if faction == "persia":
        return dict(hull=rgba("#6f4526"), hull_l=rgba("#9a6536"), hull_d=rgba("#3f2514"),
                    sail=BLUE_M, sail_d=BLUE_D, sail_l=BLUE_L, trim=GOLD_M, accent=GOLD_L)
    if faction == "egypt":
        return dict(hull=rgba("#8a5a2c"), hull_l=rgba("#b98246"), hull_d=rgba("#533316"),
                    sail=CREAM_L, sail_d=GOLD_D, sail_l=CREAM_L, trim=GOLD_M, accent=BLUE_M)
    return dict(hull=rgba("#7a4c28"), hull_l=rgba("#ad743c"), hull_d=rgba("#482912"),
                sail=RED_M, sail_d=RED_D, sail_l=RED_L, trim=GOLD_M, accent=GOLD_L)


def draw_ship_frame(img, kind="bireme", faction="sparta"):
    """Draws a side-profile ancient galley facing right."""
    pal = _ship_palette(faction)
    w = img.w
    layer = Img(w, 48)
    base_y = 39
    # water shadow and ripples
    img.ellipse(w // 2, 40, w * 0.44, 2.6, rgba("#15364f", 120))
    # oars (behind hull)
    oars = 0 if kind == "barge" else (4 if kind == "light" else (6 if kind in ("bireme", "heavy") else 7))
    if kind == "heavy":
        oars = 6
    if oars:
        x_start = 9
        x_end = w - 12
        for i in range(oars):
            t = i / max(1, oars - 1)
            ox = int(round(x_start + t * (x_end - x_start)))
            layer.line(ox, 34, ox - 4, 41, WOOD_L, 1)
            layer.set(ox - 4, 41, CREAM_M)
        if kind in ("bireme", "trireme", "heavy"):
            for i in range(oars - 1):
                t = (i + 0.5) / max(1, oars - 1)
                ox = int(round(x_start + t * (x_end - x_start)))
                layer.line(ox, 35, ox - 3, 40, WOOD_M, 1)
                layer.set(ox - 3, 40, CREAM_M)
    # hull profile
    stern_x = 3 if kind != "barge" else 4
    bow_x = w - 3 if kind != "barge" else w - 4
    if kind == "barge":
        hull_pts = [(stern_x, 28), (w - 5, 28), (w - 3, 33), (w - 7, 39), (8, 39), (stern_x + 1, 35)]
    else:
        # raised curved stern and sweeping bow
        hull_pts = [(stern_x + 2, 23), (stern_x + 5, 27), (w - 12, 28), (bow_x - 5, 26),
                    (bow_x, 29), (bow_x - 2, 34), (w - 11, 39), (stern_x + 6, 39), (stern_x + 1, 33)]
    layer.poly(hull_pts, pal["hull"])
    # lower hull shading
    layer.poly([(stern_x + 4, 34), (w - 9, 34), (w - 11, 38), (stern_x + 6, 38)], pal["hull_d"])
    # gunwale trim
    layer.line(stern_x + 4, 28, w - 8, 28, pal["hull_l"], 2)
    layer.line(w - 9, 29, w - 4, 27, pal["hull_l"], 2)
    # planking
    for yy in (31, 34, 36):
        layer.line(stern_x + 5, yy, w - 9, yy, shade(pal["hull_d"], 1.1), 1)
    # stern ornament curl
    if kind != "barge":
        layer.line(stern_x + 2, 23, stern_x - 1, 18, pal["hull_l"], 2)
        layer.line(stern_x - 1, 18, stern_x + 3, 17, pal["trim"], 2)
        layer.line(stern_x - 1, 18, stern_x, 15, pal["trim"], 1)
    # eye at the bow
    ex, ey = w - 10, 30
    layer.rect(ex, ey, 3, 2, CREAM_L)
    layer.set(ex + 1, ey, BLACK)
    layer.set(ex + 1, ey + 1, BLACK)
    layer.line(ex - 2, ey - 1, ex + 4, ey - 1, pal["hull_d"], 1)
    # bronze ram
    if kind not in ("barge",):
        layer.poly([(w - 7, 33), (w, 34), (w - 6, 38)], BRONZE_M)
        layer.line(w - 6, 35, w - 1, 35, BRONZE_L, 1)
    # shields along rail
    if kind not in ("barge", "light"):
        for i in range(3 if kind != "heavy" else 4):
            sx = w - 15 - i * 7
            layer.disc(sx, 29, 2.9, BRONZE_D)
            layer.disc(sx, 29, 2.0, pal["sail"] if i % 2 == 0 else pal["trim"])
            layer.set(sx - 1, 28, CREAM_L)
    # deck rail and cargo on barges
    if kind == "barge":
        layer.rect(8, 26, w - 15, 2, pal["hull_l"])
        # amphorae / crates
        for k in range(3):
            ax = 12 + k * 7
            layer.ellipse(ax, 23, 2.4, 3.4, rgba("#b5652f"))
            layer.rect(ax - 1, 19, 2, 2, rgba("#8a4a22"))
            layer.set(ax - 1, 22, rgba("#e09a63"))
        layer.rect(w - 18, 21, 8, 5, WOOD_D)
        layer.rect(w - 18, 21, 8, 1, WOOD_L)
        layer.line(w - 14, 21, w - 14, 26, WOOD_XD, 1)
    else:
        layer.rect(7, 26, w - 18, 2, pal["hull_l"])
        # steering oar at stern
        layer.line(stern_x + 4, 23, stern_x - 1, 34, WOOD_M, 2)
        layer.rect(stern_x - 2, 33, 4, 2, WOOD_L)
    # mast, yard and sail
    mast_x = int(round(w * 0.5))
    mast_top = 4 if kind in ("trireme", "heavy") else 7
    layer.rect(mast_x, mast_top, 2, 26, WOOD_D)
    layer.rect(mast_x, mast_top, 1, 24, WOOD_L)
    yard_y = mast_top + 3
    yard_half = 11 if kind in ("bireme", "trireme", "heavy") else (8 if kind == "light" else 9)
    layer.line(mast_x - yard_half, yard_y, mast_x + yard_half, yard_y, WOOD_M, 2)
    layer.line(mast_x - yard_half, yard_y, mast_x + yard_half, yard_y - 1, WOOD_L, 1)
    sail_w = yard_half * 2 - 2
    sail_h = 15 if kind in ("bireme", "trireme", "heavy") else 12
    sx0 = mast_x - yard_half + 2
    # billowing sail (curved right edge)
    sail_pts = [(sx0, yard_y + 1), (sx0 + sail_w, yard_y + 1),
                (sx0 + sail_w + 2, yard_y + sail_h - 3), (sx0 + sail_w - 3, yard_y + sail_h),
                (sx0 + 3, yard_y + sail_h), (sx0 - 1, yard_y + sail_h - 4)]
    layer.poly(sail_pts, pal["sail"])
    # sail shading and stripes
    for yy in range(yard_y + 2, yard_y + sail_h):
        t = (yy - (yard_y + 2)) / max(1.0, sail_h - 2)
        layer.set(sx0 + 1, yy, pal["sail_l"])
        layer.set(sx0 + 2, yy, pal["sail_l"] if yy % 2 == 0 else pal["sail"])
        layer.set(sx0 + sail_w - 2 + int(t * 2), yy, pal["sail_d"])
        layer.set(sx0 + sail_w - 1 + int(t * 2), yy, pal["sail_d"])
    if faction == "egypt":
        for k in range(2):
            yy = yard_y + 4 + k * 4
            layer.line(sx0 + 3, yy, sx0 + sail_w - 2 + k, yy, BLUE_M, 1)
            layer.line(sx0 + 2, yy + 1, sx0 + sail_w - 2 + k, yy + 1, GOLD_L, 1)
    else:
        mid_y = yard_y + sail_h // 2
        layer.line(sx0 + 2, mid_y, sx0 + sail_w - 1, mid_y, pal["trim"], 2)
        layer.line(sx0 + 2, mid_y - 1, sx0 + sail_w - 1, mid_y - 1, pal["accent"], 1)
    # emblem on sail
    ecx, ecy = mast_x, yard_y + sail_h // 2 + (2 if faction == "sparta" else 0)
    if faction == "sparta":
        # gold circle / lambda
        layer.disc(ecx, ecy, 3.0, GOLD_M)
        layer.disc(ecx, ecy, 2.0, RED_D)
        layer.line(ecx - 1, ecy + 1, ecx, ecy - 1, GOLD_L, 1)
        layer.line(ecx + 1, ecy + 1, ecx, ecy - 1, GOLD_L, 1)
    elif faction == "persia":
        layer.disc(ecx, ecy, 3.2, GOLD_M)
        layer.disc(ecx, ecy, 1.8, BLUE_D)
        layer.rect(ecx - 4, ecy - 1, 8, 1, GOLD_L)
        layer.rect(ecx - 1, ecy - 4, 1, 8, GOLD_L)
    else:
        layer.disc(ecx, ecy, 3.0, GOLD_M)
        layer.rect(ecx - 1, ecy - 3, 2, 6, BLUE_D)
        layer.rect(ecx - 3, ecy - 1, 6, 2, BLUE_D)
    # rigging
    layer.line(mast_x, mast_top, sx0 + 1, yard_y + 1, CREAM_D, 1)
    layer.line(mast_x, mast_top, sx0 + sail_w, yard_y + 1, CREAM_D, 1)
    layer.line(mast_x, mast_top, w - 8, 28, CREAM_D, 1)
    layer.line(mast_x, mast_top, 8, 28, CREAM_D, 1)
    # crow's nest / masthead banner
    if kind in ("trireme", "heavy"):
        layer.rect(mast_x - 2, mast_top + 1, 6, 2, WOOD_D)
        layer.rect(mast_x - 2, mast_top + 1, 6, 1, WOOD_L)
        layer.rect(mast_x, mast_top - 3, 1, 4, WOOD_D)
        layer.poly([(mast_x + 1, mast_top - 3), (mast_x + 8, mast_top - 2), (mast_x + 1, mast_top)], pal["sail"])
        layer.set(mast_x + 1, mast_top - 3, pal["accent"])
    else:
        layer.poly([(mast_x + 1, mast_top), (mast_x + 6, mast_top + 1), (mast_x + 1, mast_top + 3)], pal["sail"])
        layer.set(mast_x + 1, mast_top, pal["accent"])
    add_outline(layer)
    composite(img, layer)


# ---------------------------------------------------------------------------
# Siege engines, chariots and stationary emplacements
# ---------------------------------------------------------------------------
def _faction_trim(faction):
    if faction == "persia":
        return BLUE_M, GOLD_M, BLUE_D
    if faction == "egypt":
        return GOLD_D, BLUE_M, GOLD_M
    return RED_M, GOLD_M, RED_D


def draw_siege_frame(img, kind, faction="sparta"):
    """Draws 48x48 siege engines, stationary weapons and ladders."""
    w, h = img.w, img.h
    cloth, trim, cloth_d = _faction_trim(faction)
    layer = Img(w, h)
    img.ellipse(24, 40, 15, 3.0, (0, 0, 0, 64))
    if kind in ("shield", "bow"):
        # tall pavise / emplacement with painted face and large arm
        if kind == "shield":
            # wooden stand behind pavise
            layer.line(10, 38, 5, 40, WOOD_XD, 3)
            layer.line(38, 38, 43, 40, WOOD_XD, 3)
            layer.poly([(13, 39), (18, 23), (32, 22), (37, 38)], BRONZE_D)
            layer.poly([(15, 38), (20, 24), (30, 23), (35, 37)], cloth)
            # vertical planks
            for k in range(3):
                layer.line(19 + k * 5, 25, 17 + k * 6, 37, cloth_d, 1)
            # painted emblem
            layer.disc(25, 29, 4.5, trim)
            layer.disc(25, 29, 3.0, cloth_d)
            layer.line(23, 31, 25, 27, CREAM_L, 1)
            layer.line(27, 31, 25, 27, CREAM_L, 1)
            layer.rect(21, 15, 8, 7, WOOD_D)
            layer.rect(22, 16, 6, 3, WOOD_M)
            layer.line(20, 21, 25, 22, trim, 2)
            layer.line(25, 22, 30, 20, trim, 2)
            layer.set(24, 23, CREAM_L)
            layer.set(27, 23, CREAM_L)
            layer.rect(23, 40, 4, 2, WOOD_D)
        else:
            # stationary compound bow on a sturdy wooden frame
            layer.poly([(8, 39), (15, 23), (33, 23), (40, 39)], WOOD_D)
            layer.poly([(11, 38), (17, 25), (31, 25), (37, 38)], WOOD_M)
            for k in range(4):
                layer.line(13 + k * 6, 27, 11 + k * 7, 38, WOOD_D, 1)
                layer.set(13 + k * 6, 27, WOOD_L)
            # bow limbs
            for i in range(-12, 13):
                t = i / 12.0
                x = 24 + int(round(math.cos(t * math.pi / 2) * 13))
                y = int(round(26 + t * 11))
                layer.set(x, y, WOOD_L)
                layer.set(x + 1, y, WOOD_M if abs(i) < 9 else GOLD_D)
                layer.set(x - 1, y + 1, WOOD_D)
            # string and loaded bolt
            layer.line(37, 15, 37, 37, CREAM_M, 1)
            layer.line(8, 26, 42, 26, WOOD_M, 2)
            layer.poly([(41, 24), (47, 26), (41, 28)], STEEL_L)
            layer.line(12, 26, 6, 26, cloth, 2)
            layer.rect(21, 31, 6, 3, BRONZE_D)
            layer.set(23, 32, trim)
            layer.set(26, 32, trim)
            # top shield cover
            layer.poly([(14, 22), (19, 16), (30, 16), (35, 22)], cloth)
            layer.line(14, 22, 35, 22, trim, 1)
            layer.set(24, 18, trim)
    elif kind in ("catapult", "stone_thrower"):
        # wheeled torsion catapult / onager
        layer.rect(7, 29, 34, 5, WOOD_D)
        layer.rect(9, 28, 30, 2, WOOD_M)
        layer.line(9, 31, 39, 31, WOOD_XD, 1)
        # frame triangle
        layer.poly([(12, 29), (22, 16), (27, 16), (27, 29)], WOOD_M)
        layer.poly([(30, 29), (26, 20), (22, 18), (16, 29)], WOOD_D)
        layer.line(15, 28, 22, 18, WOOD_L, 2)
        layer.rect(20, 14, 8, 3, BRONZE_D)
        layer.rect(22, 15, 4, 1, trim)
        # throwing arm + sling cup / stone
        layer.line(22, 17, 38, 7, WOOD_L, 2)
        layer.line(23, 18, 38, 8, WOOD_M, 1)
        layer.disc(39, 6, 3.0, BRONZE_D)
        layer.disc(39, 6, 1.8, trim)
        if kind == "stone_thrower":
            layer.disc(40, 5, 2.4, STONE_M)
            layer.set(39, 4, STONE_L)
        # winch / rope
        layer.line(23, 17, 30, 25, CREAM_D, 1)
        layer.disc(31, 26, 2.2, WOOD_D)
        layer.line(31, 24, 31, 28, WOOD_L, 1)
        # wheels
        for wx in (13, 35):
            layer.disc(wx, 35, 5.0, WOOD_XD)
            layer.disc(wx, 35, 3.8, WOOD_M)
            layer.disc(wx, 35, 1.4, BRONZE_M)
            for k in range(4):
                a = k * math.pi / 2.0 + 0.4
                layer.line(wx, 35, wx + math.cos(a) * 3.2, 35 + math.sin(a) * 3.2, WOOD_XD, 1)
            layer.set(wx - 2, 33, WOOD_L)
        # ammunition pile and cloth
        for k in range(3):
            layer.disc(6 + k * 3, 37 - (k % 2), 2.0, STONE_M)
            layer.set(5 + k * 3, 36 - (k % 2), STONE_L)
        layer.poly([(7, 27), (12, 21), (18, 22), (13, 25)], cloth)
        layer.set(12, 22, trim)
    elif kind == "tower":
        # tall rolling siege tower
        layer.rect(8, 8, 32, 29, WOOD_M)
        layer.rect(10, 9, 28, 27, WOOD_L if faction != "egypt" else WOOD_M)
        layer.rect(8, 8, 32, 3, WOOD_D)
        layer.rect(8, 34, 32, 4, WOOD_D)
        # plank courses
        for yy in range(11, 35, 4):
            layer.line(9, yy, 39, yy, WOOD_D, 1)
            layer.line(10, yy + 1, 38, yy + 1, WOOD_L, 1)
        # hide/cloth armor panels
        for k in range(3):
            px = 10 + k * 10
            layer.poly([(px, 12), (px + 7, 12), (px + 8, 25), (px + 1, 25)], cloth if k % 2 == 0 else cloth_d)
            layer.line(px + 1, 23, px + 7, 23, trim, 1)
            layer.disc(px + 4, 18, 2.2, trim)
            layer.set(px + 4, 18, cloth_d)
        # battlement top with archers
        for k in range(4):
            layer.rect(8 + k * 8, 4, 5, 5, WOOD_D if k % 2 == 0 else WOOD_M)
        layer.rect(6, 7, 36, 2, WOOD_D)
        for k, ax in enumerate((14, 33)):
            layer.disc(ax, 4, 2.2, SKIN_M)
            layer.rect(ax - 2, 1, 5, 2, BRONZE_M if faction == "sparta" else trim)
            layer.set(ax + 1, 4, BLACK)
        # central ladder on the front
        layer.line(20, 12, 20, 36, WOOD_L, 1)
        layer.line(27, 12, 27, 36, WOOD_L, 1)
        for yy in range(14, 36, 3):
            layer.line(20, yy, 27, yy, WOOD_D, 1)
        # wheels
        for wx in (13, 35):
            layer.disc(wx, 39, 4.6, WOOD_XD)
            layer.disc(wx, 39, 3.4, WOOD_M)
            layer.disc(wx, 39, 1.2, BRONZE_M)
            layer.line(wx - 3, 38, wx + 3, 40, WOOD_D, 1)
        # banner
        layer.rect(24, 0, 1, 5, WOOD_D)
        layer.poly([(25, 0), (33, 2), (25, 4)], cloth)
        layer.set(25, 0, trim)
        layer.set(28, 2, trim)
    elif kind == "ballista":
        # Persian bolt thrower: tripod + large horizontal bow + winch
        layer.poly([(24, 24), (17, 39), (31, 39)], WOOD_D)
        layer.line(20, 27, 17, 38, WOOD_M, 2)
        layer.line(28, 27, 31, 38, WOOD_M, 2)
        layer.line(24, 24, 24, 39, WOOD_M, 2)
        layer.rect(13, 38, 22, 2, WOOD_D)
        layer.disc(12, 36, 2.0, WOOD_D)
        layer.disc(36, 36, 2.0, WOOD_D)
        # stock / rail
        layer.rect(7, 20, 34, 4, WOOD_M)
        layer.rect(7, 20, 34, 1, WOOD_L)
        layer.rect(9, 23, 30, 1, WOOD_XD)
        # bow limbs sweeping back
        for i in range(-14, 15):
            t = i / 14.0
            bx = 26 + int(round(t * 10))
            by = 22 + int(round(abs(t) ** 0.75 * 15))
            layer.set(bx, by, WOOD_L)
            layer.set(bx + 1, by, WOOD_D if abs(t) < 0.9 else GOLD_M)
            layer.set(bx - 1, by, WOOD_D)
        layer.line(26, 22, 36, 37, CREAM_M, 1)
        layer.line(26, 22, 16, 37, CREAM_M, 1)
        # loaded bolt
        layer.line(10, 21, 44, 21, WOOD_L, 2)
        layer.poly([(44, 19), (48, 21), (44, 23)], STEEL_L)
        layer.set(12, 20, CREAM_L)
        layer.set(13, 22, CREAM_L)
        # torsion bundles / color trim
        layer.rect(21, 18, 3, 6, BRONZE_D)
        layer.rect(29, 18, 3, 6, BRONZE_D)
        layer.rect(22, 18, 1, 5, trim)
        layer.rect(30, 18, 1, 5, trim)
        layer.poly([(10, 24), (14, 29), (10, 31)], cloth)
        layer.set(10, 24, trim)
    elif kind == "ladder":
        # assault ladder on a wheeled frame
        layer.line(12, 38, 38, 5, WOOD_L, 2)
        layer.line(17, 39, 42, 6, WOOD_M, 2)
        for yy in range(9, 37, 5):
            t = (38 - yy) / 34.0
            x0 = 12 + t * 26
            x1 = 17 + t * 25
            layer.line(x0, yy, x1, yy + 2, WOOD_D, 1)
            layer.set(x0, yy, WOOD_L)
        # iron hooks at the top
        layer.line(38, 5, 43, 3, STEEL_M, 1)
        layer.line(43, 3, 45, 6, STEEL_M, 1)
        layer.line(42, 6, 46, 5, STEEL_L, 1)
        # base cart with wheels
        layer.rect(8, 36, 16, 3, WOOD_D)
        layer.disc(11, 38, 2.6, WOOD_XD)
        layer.disc(20, 38, 2.6, WOOD_XD)
        layer.set(11, 38, WOOD_M)
        layer.set(20, 38, WOOD_M)
        layer.line(10, 35, 22, 24, CREAM_D, 1)
        layer.poly([(8, 33), (12, 36), (8, 38)], cloth)
        layer.set(9, 34, trim)

    add_outline(layer)
    composite(img, layer)


def draw_chariot_frame(img, kind="chariot", faction="sparta"):
    """Draws a 72x56 chariot with full-size horse(s), cart, crew and optional scythes."""
    w, h = img.w, img.h
    cloth, trim, cloth_d = _faction_trim(faction)
    heavy = kind == "heavy"
    battle = kind == "battle" or heavy
    img.ellipse(36, 52, 31, 3.4, (0, 0, 0, 64))
    layer = Img(w, h)
    pal_faction = "egypt" if heavy else faction
    # Full-size side-profile horses first so the cart and crew overlap their rear.
    if battle:
        far = Img(48, 48)
        draw_horse_frame(far, pal_faction, armor=True, armored_full=False)
        composite(layer, far, 15, 4)
    near = Img(48, 48)
    draw_horse_frame(near, pal_faction, armor=battle, armored_full=False)
    near_dx = 22 if battle else 23
    near_dy = 5
    composite(layer, near, near_dx, near_dy)
    # Cart body at the left.
    cx0 = 2 if not heavy else 1
    layer.rect(cx0 + 1, 27, 27, 12, WOOD_D)
    layer.rect(cx0 + 2, 25, 25, 8, WOOD_M)
    layer.rect(cx0 + 2, 25, 25, 2, WOOD_L)
    layer.rect(cx0 + 3, 33, 23, 4, WOOD_D)
    for k in range(4):
        px = cx0 + 5 + k * 6
        layer.line(px, 27, px, 35, WOOD_XD, 1)
        layer.set(px, 27, WOOD_L)
    # Painted side panel and emblem.
    layer.rect(cx0 + 4, 29, 21, 5, cloth)
    layer.rect(cx0 + 4, 29, 21, 1, trim)
    layer.rect(cx0 + 4, 33, 21, 1, shade(cloth, 0.72))
    layer.disc(cx0 + 8, 31, 2.6, BRONZE_D)
    layer.disc(cx0 + 8, 31, 1.8, shade(cloth, 1.18) if battle else trim)
    layer.set(cx0 + 7, 30, GOLD_L)
    # Front curved rail and ramming lip.
    layer.line(cx0 + 28, 27, cx0 + 31, 24, WOOD_L, 2)
    layer.line(cx0 + 28, 28, cx0 + 31, 25, WOOD_D, 1)
    # Wheel: far wheel first, then large near spoked wheel.
    wx = cx0 + 14
    layer.disc(wx + 5, 43, 7.0, shade(WOOD_XD, 0.9))
    layer.disc(wx, 43, 9.0, WOOD_XD)
    layer.disc(wx, 43, 7.4, WOOD_M)
    layer.disc(wx, 43, 6.2, shade(WOOD_M, 0.86))
    layer.disc(wx, 43, 2.2, BRONZE_M)
    layer.disc(wx, 43, 1.1, GOLD_M)
    for k in range(8):
        a = k * math.pi / 4.0 + 0.2
        layer.line(wx, 43, wx + math.cos(a) * 6.5, 43 + math.sin(a) * 6.5, WOOD_D, 1)
    layer.set(wx - 3, 38, WOOD_L)
    if battle:
        layer.line(wx, 43, wx - 10, 50, STEEL_L, 2)
        layer.line(wx - 6, 46, wx - 11, 50, STEEL_M, 1)
        layer.line(wx, 43, wx + 9, 51, STEEL_L, 2)
        layer.line(wx + 5, 47, wx + 10, 51, STEEL_M, 1)
    # Shaft/yoke to the horse and reins back to the driver.
    layer.line(cx0 + 27, 35, near_dx + 31, 34, WOOD_M, 2)
    layer.line(cx0 + 27, 36, near_dx + 31, 35, WOOD_XD, 1)
    layer.line(cx0 + 18, 26, near_dx + 38, 26, WOOD_XD, 1)
    # Crew: driver plus optional archer/warrior, standing behind the front panel.
    crew = [(cx0 + 10, True)]
    if battle:
        crew.append((cx0 + 19, False))
    for (px, is_driver) in crew:
        layer.rect(px - 3, 19, 6, 9, cloth_d if battle else cloth)
        layer.rect(px - 3, 19, 6, 2, cloth)
        layer.rect(px - 3, 27, 6, 1, trim)
        layer.disc(px, 15, 3.0, SKIN_M)
        layer.rect(px - 3, 11, 7, 3, BRONZE_M if faction == "sparta" else trim)
        layer.set(px + 1, 15, BLACK)
        if faction == "sparta" and battle:
            layer.rect(px - 1, 9, 3, 2, RED_L)
            layer.set(px - 1, 10, RED_M)
        elif heavy:
            layer.rect(px - 2, 9, 5, 2, BLUE_M)
        if is_driver:
            layer.line(px + 3, 22, px + 10, 23, WOOD_XD, 1)
        elif battle:
            bx = px + 7
            for i in range(-5, 6):
                layer.set(bx + int(round(math.cos(i / 5.0 * math.pi / 2) * 2.4)), 18 + i, WOOD_L)
                layer.set(bx + 1 + int(round(math.cos(i / 5.0 * math.pi / 2) * 2.4)), 18 + i, WOOD_D)
            layer.line(bx - 1, 13, bx - 1, 23, CREAM_M, 1)
    # Front panel lip drawn over the crew waists so they sit inside the cart.
    layer.rect(cx0 + 2, 25, 25, 3, WOOD_L)
    layer.rect(cx0 + 2, 28, 25, 1, WOOD_D)
    layer.rect(cx0 + 4, 25, 21, 2, cloth)
    layer.rect(cx0 + 4, 25, 21, 1, trim)
    # Banner behind the crew.
    layer.rect(cx0 + 3, 14, 1, 13, WOOD_D)
    layer.poly([(cx0 + 4, 14), (cx0 + 12, 16), (cx0 + 4, 20)], cloth)
    layer.set(cx0 + 4, 14, trim)
    layer.set(cx0 + 6, 17, trim)
    if heavy:
        layer.disc(cx0 + 24, 29, 3.2, BRONZE_D)
        layer.disc(cx0 + 24, 29, 2.2, BLUE_M)
        layer.set(cx0 + 23, 28, GOLD_L)
    add_outline(layer)
    composite(img, layer)


def _mini_horse(layer, x, base_y, coat, lit, dark, mane, pal, armored=False, throwback=1.0, scale=1.0):
    """Compact side-profile horse used by chariots; x is the body centre, base_y the hooves."""
    def sc(v):
        return int(round(v * scale))
    # far legs
    for lx in (x - 2 * scale, x + 6 * scale):
        layer.rect(sc(lx), sc(base_y - 10), 2, 9, dark)
        layer.rect(sc(lx), base_y - 2, 3, 2, pal["hoof"])
    # body
    by = base_y - 19
    for yy in range(sc(by), sc(by + 12)):
        for xx in range(sc(x - 10), sc(x + 10)):
            dx = (xx - (x - 0.5)) / (9.5 * scale)
            dy = (yy - (by + 6)) / (5.8 * scale)
            if dx * dx + dy * dy <= 1.0:
                c = coat if throwback >= 0.9 else shade(coat, 0.8)
                if yy < sc(by + 4):
                    c = lit if throwback >= 0.9 else shade(lit, 0.78)
                elif yy > sc(by + 9):
                    c = dark
                layer.set(xx, yy, c)
    # neck and head (angled forward/up)
    layer.poly([(x + 4, by + 3), (x + 9, by + 2), (x + 14, by - 5), (x + 17, by - 3),
                (x + 13, by + 7), (x + 8, by + 10)], coat if throwback >= 0.9 else shade(coat, 0.8))
    layer.poly([(x + 6, by + 2), (x + 10, by + 1), (x + 14, by - 4), (x + 15, by - 2),
                (x + 11, by + 5), (x + 8, by + 7)], lit if throwback >= 0.9 else shade(lit, 0.8))
    layer.poly([(x + 12, by - 6), (x + 16, by - 7), (x + 19, by - 3), (x + 18, by), (x + 15, by + 1), (x + 13, by - 2)], coat)
    layer.poly([(x + 12, by - 6), (x + 15, by - 7), (x + 18, by - 3), (x + 16, by - 2), (x + 13, by - 4)], lit)
    layer.set(x + 16, by - 3, BLACK)
    layer.set(x + 16, by - 3, CREAM_L)
    layer.set(x + 18, by - 1, BLACK)
    # mane
    for i in range(5):
        layer.rect(sc(x + 12 - i * 1.2), sc(by - 5 + i * 1.6), 2, 2, mane)
    # near legs
    for lx, off in ((x - 6 * scale, 0), (x + 3 * scale, 2)):
        layer.rect(sc(lx), sc(base_y - 10), 3, 8, coat)
        layer.rect(sc(lx), base_y - 3, 2, 3, shade(coat, 0.82))
        layer.rect(sc(lx - 1), base_y - 2, 4, 2, pal["hoof"])
        layer.set(sc(lx), sc(base_y - 7), lit)
    # tail
    layer.line(x - 10, by + 2, x - 14, base_y - 7, mane, 2)
    layer.set(x - 14, base_y - 7, dark)
    # saddle / harness
    layer.rect(sc(x - 5), sc(by + 1), 9, 2, pal["cloth"])
    layer.rect(sc(x - 5), sc(by + 1), 9, 1, pal["trim"])
    layer.line(x - 4, by + 3, x + 7, by + 3, WOOD_XD, 1)
    if armored:
        layer.poly([(x + 9, by - 5), (x + 13, by - 5), (x + 16, by - 2), (x + 13, by), (x + 10, by - 2)], BRONZE_M)
        layer.line(x + 10, by - 4, x + 15, by - 2, BRONZE_L, 1)
        layer.set(x + 13, by - 3, pal["trim"])
        layer.poly([(x - 8, by + 2), (x - 2, by + 1), (x - 3, by + 8), (x - 9, by + 7)], pal["cloth"])
        layer.set(x - 6, by + 3, pal["trim"])
        layer.set(x - 4, by + 5, pal["trim"])


# ---------------------------------------------------------------------------
# Gameplay unit generation (61 units)
# ---------------------------------------------------------------------------
def build_all_units(assets_dir):
    unit_dir = os.path.join(assets_dir, "Sprites", "units")
    os.makedirs(unit_dir, exist_ok=True)
    # Humanoids (48x48)
    for sprite_name, spec in unit_specs().items():
        img = Img(48, 48)
        draw_actor_frame(img, spec, "idle", 0)
        img.save_bmp(os.path.join(unit_dir, sprite_name + ".bmp"))
    # Sacred panther (48x48)
    img = Img(48, 48)
    draw_panther_frame(img, "idle", 0)
    img.save_bmp(os.path.join(unit_dir, "u_sacred_panther.bmp"))
    # Mounts and animals
    for name, faction, armor, full in (
            ("u_horse", "sparta", False, False),
            ("u_persian_horse", "persia", False, False),
            ("u_egyptian_horse", "egypt", False, False),
            ("u_racer", "persia", False, False),
            ("u_armoured_racer", "persia", True, True)):
        img = Img(48, 48)
        draw_horse_frame(img, faction, armor, full)
        img.save_bmp(os.path.join(unit_dir, name + ".bmp"))
    img = Img(48, 48)
    draw_camel_frame(img, "persia")
    img.save_bmp(os.path.join(unit_dir, "u_camel.bmp"))
    img = Img(64, 64)
    draw_elephant_frame(img, False, "persia")
    img.save_bmp(os.path.join(unit_dir, "u_elephant.bmp"))
    img = Img(64, 64)
    draw_elephant_frame(img, True, "persia")
    img.save_bmp(os.path.join(unit_dir, "u_war_elephant.bmp"))
    # Battering rams (64x48)
    for name, faction in (("u_battering_ram", "sparta"), ("u_persian_battering_ram", "persia"),
                          ("u_egyptian_battering_ram", "egypt")):
        img = Img(64, 48)
        draw_ram_frame(img, faction, "idle", 0)
        img.save_bmp(os.path.join(unit_dir, name + ".bmp"))
    # Chariots (72x56)
    for name, kind, faction in (("u_chariot", "chariot", "sparta"),
                                ("u_battle_chariot", "battle", "sparta"),
                                ("u_heavy_battle_chariot", "heavy", "egypt")):
        img = Img(72, 56)
        draw_chariot_frame(img, kind, faction)
        img.save_bmp(os.path.join(unit_dir, name + ".bmp"))
    # Ships
    for name, kind, faction, width in (
            ("u_barge", "barge", "sparta", 48), ("u_bireme", "bireme", "sparta", 48),
            ("u_trireme", "trireme", "sparta", 56),
            ("u_persian_barge", "barge", "persia", 48), ("u_persian_light_ship", "light", "persia", 48),
            ("u_persian_heavy_ship", "heavy", "persia", 56),
            ("u_egyptian_barge", "barge", "egypt", 48), ("u_egyptian_light_ship", "light", "egypt", 48),
            ("u_egyptian_heavy_ship", "heavy", "egypt", 56)):
        img = Img(width, 48)
        draw_ship_frame(img, kind, faction)
        img.save_bmp(os.path.join(unit_dir, name + ".bmp"))
    # Siege engines, stationary emplacements and ladders (48x48)
    siege = {
        "u_catapult": ("catapult", "sparta"), "u_stone_thrower": ("stone_thrower", "egypt"),
        "u_siege_tower": ("tower", "sparta"), "u_bolt_thrower": ("ballista", "persia"),
        "u_siege_ladders": ("ladder", "sparta"), "u_persian_siege_ladders": ("ladder", "persia"),
        "u_egyptian_siege_ladders": ("ladder", "egypt"),
        "u_stationary_shield": ("shield", "sparta"), "u_persian_stationary_shield": ("shield", "persia"),
        "u_egyptian_stationary_shield": ("shield", "egypt"),
        "u_stationary_bow": ("bow", "sparta"), "u_persian_stationary_bow": ("bow", "persia"),
        "u_egyptian_stationary_bow": ("bow", "egypt"),
    }
    for name, (kind, faction) in siege.items():
        img = Img(48, 48)
        draw_siege_frame(img, kind, faction)
        img.save_bmp(os.path.join(unit_dir, name + ".bmp"))
    print("  detailed unit sprites:", len(os.listdir(unit_dir)))


# ---------------------------------------------------------------------------
# Building art helpers
# ---------------------------------------------------------------------------
def blocks(img, x, y, w, h, col, light, dark, bw=8, bh=4, seed=0):
    """Draws a coursed masonry wall with per-block shading and mortar joints."""
    x, y, w, h = int(x), int(y), int(w), int(h)
    if w <= 0 or h <= 0:
        return
    img.rect(x, y, w, h, col)
    row = 0
    yy = 0
    while yy < h:
        rh = min(bh, h - yy)
        off = (bw // 2) if row % 2 else 0
        for bx in range(-off, w, bw):
            x0 = max(x, x + bx)
            x1 = min(x + w, x + bx + bw)
            if x1 <= x0:
                continue
            v = (row * 7 + ((bx + bw) * 3 // 5) + seed) % 7
            c = col
            if v == 0:
                c = light
            elif v in (3, 5):
                c = shade(col, 0.86)
            elif v == 6:
                c = dark
            img.rect(x0, y + yy, x1 - x0, rh, c)
            # top-left bevel
            img.line(x0, y + yy, x1 - 1, y + yy, light if c != light else shade(light, 1.08), 1)
            img.set(x0, y + yy, light)
            # bottom shadow
            if rh > 1:
                img.line(x0, y + yy + rh - 1, x1 - 1, y + yy + rh - 1, dark, 1)
            # vertical mortar
            img.line(x1 - 1, y + yy, x1 - 1, y + yy + rh - 1, dark, 1)
        yy += bh
        row += 1
    img.rect(x, y, w, 1, light)
    img.rect(x, y + h - 1, w, 1, dark)


def planks(img, x, y, w, h, col, light, dark, pw=5, vertical=True):
    x, y, w, h = int(x), int(y), int(w), int(h)
    img.rect(x, y, w, h, col)
    if vertical:
        for i, px in enumerate(range(0, w, pw)):
            pw2 = min(pw - 1, w - px)
            if pw2 <= 0:
                continue
            c = light if i % 3 == 0 else (shade(col, 0.88) if i % 3 == 1 else col)
            img.rect(x + px, y, pw2, h, c)
            img.line(x + px, y, x + px, y + h - 1, shade(light, 1.06), 1)
            img.line(x + px + pw2, y, x + px + pw2, y + h - 1, dark, 1)
            if (i + int(y)) % 4 == 0:
                ky = y + (h // 3 + i * 5) % max(1, h - 4) + 2
                img.rect(x + px + max(1, pw2 // 2 - 1), ky, 2, 2, shade(dark, 0.85))
        img.rect(x + w - 1, y, 1, h, dark)
    else:
        for i, py in enumerate(range(0, h, pw)):
            ph = min(pw - 1, h - py)
            if ph <= 0:
                continue
            c = light if i % 3 == 0 else (shade(col, 0.86) if i % 3 == 1 else col)
            img.rect(x, y + py, w, ph, c)
            img.line(x, y + py, x + w - 1, y + py, light, 1)
            img.line(x, y + py + ph, x + w - 1, y + py + ph, dark, 1)
    img.rect(x, y, w, 1, light)
    img.rect(x, y + h - 1, w, 1, dark)


def tiled_roof(img, pts, col, light, dark, tw=6, rh=3):
    """Fills a roof polygon with scalloped tile courses."""
    def pattern(x, y):
        row = y // rh
        off = (row % 2) * (tw // 2)
        cx = (x + off) % tw
        if y % rh == 0:
            return dark
        if cx == 0:
            return shade(col, 0.78)
        if cx == 1:
            return light
        if cx == tw - 1:
            return shade(col, 0.86)
        return col
    wrap_poly_pattern(img, pts, col, pattern)


def column(img, x, y, w, h, col, light, dark, capital="greek", accent=None):
    x, y, w, h = int(x), int(y), int(w), int(h)
    # shaft fluted
    img.rect(x + 1, y + 4, w - 2, h - 8, col)
    for sx in range(x + 1, x + w - 1):
        k = (sx - x) % 3
        c = light if k == 1 else (shade(col, 0.84) if k == 2 else col)
        img.line(sx, y + 4, sx, y + h - 5, c, 1)
    img.line(x + 1, y + 4, x + 1, y + h - 5, shade(light, 1.05), 1)
    img.line(x + w - 2, y + 4, x + w - 2, y + h - 5, dark, 1)
    # base
    img.rect(x, y + h - 4, w, 3, col)
    img.rect(x - 1, y + h - 2, w + 2, 2, dark)
    img.line(x, y + h - 4, x + w - 1, y + h - 4, light, 1)
    # capital
    if capital == "persian":
        # twin-bull / bracket capital
        img.rect(x - 2, y, w + 4, 4, col)
        img.rect(x - 2, y, w + 4, 1, light)
        img.rect(x - 3, y - 2, 3, 3, accent or GOLD_M)
        img.rect(x + w, y - 2, 3, 3, accent or GOLD_M)
        img.set(x - 3, y - 2, GOLD_L)
        img.set(x + w + 2, y - 2, GOLD_L)
        img.rect(x + w // 2 - 1, y - 2, 2, 2, accent or GOLD_D)
    elif capital == "egyptian":
        # papyrus / lotus flared capital
        img.poly([(x - 2, y - 1), (x + w + 2, y - 1), (x + w + 1, y + 2), (x + 2, y + 2)], col)
        img.rect(x - 2, y - 2, w + 4, 2, light)
        for kx in range(x - 2, x + w + 2, 3):
            img.line(kx, y - 2, kx + 1, y + 1, accent or BLUE_M, 1)
        img.rect(x, y + 2, w, 2, dark)
    else:
        img.rect(x - 1, y, w + 2, 3, col)
        img.rect(x - 2, y - 1, w + 4, 2, light)
        img.rect(x, y + 3, w, 1, dark)
        img.rect(x - 1, y + 5, w + 2, 1, dark)


def arch_door(img, cx, by, w, h, wood=WOOD_M, wood_d=WOOD_D, frame=STONE_L, frame_d=STONE_D,
              metal=BRONZE_D, arch=True, open_dark=False, emblem=None):
    """Draws an arched or rectangular doorway with frame, planks and metal bands."""
    cx, by, w, h = int(cx), int(by), int(w), int(h)
    x = cx - w // 2
    y = by - h
    # pale stone frame
    if arch:
        img.rect(x - 2, y + 2, w + 4, h - 2, frame)
        img.disc(cx, y + 2, w / 2.0 + 2, frame)
        img.rect(x - 2, by, w + 4, 2, frame_d)
        inner_top = y + 4
        img.disc(cx, inner_top, max(1.0, w / 2.0 - 1), wood_d)
        img.rect(x + 1, inner_top, w - 2, h - 4, wood_d)
    else:
        img.rect(x - 2, y - 2, w + 4, h + 2, frame)
        img.rect(x - 2, y - 2, w + 4, 2, shade(frame, 1.08))
        img.rect(x, y, w, h, wood_d)
    # recessed door
    if arch:
        img.disc(cx, inner_top, max(1.0, w / 2.0 - 2), wood)
        img.rect(x + 2, inner_top, max(1, w - 4), h - 6, wood)
    else:
        img.rect(x + 1, y + 1, w - 2, h - 2, wood)
    # planks
    for px in range(x + 2, x + w - 2, 3):
        img.line(px, y + (4 if arch else 2), px, by - 3, shade(wood, 0.78), 1)
        if (px - x) % 2 == 0:
            img.line(px + 1, y + (4 if arch else 2), px + 1, by - 3, shade(wood, 1.12), 1)
    # metal bands and studs
    img.line(x + 1, y + h // 3, x + w - 2, y + h // 3, metal, 1)
    img.line(x + 1, y + h // 2 + 1, x + w - 2, y + h // 2 + 1, metal, 1)
    for px in range(x + 3, x + w - 2, 4):
        img.set(px, y + h // 3, GOLD_L if metal != GOLD_M else CREAM_L)
        img.set(px, y + h // 2 + 1, metal)
    img.line(cx, y + (3 if arch else 1), cx, by - 2, shade(wood_d, 0.8), 1)
    # handles
    img.rect(cx - 3, by - h // 2, 2, 2, GOLD_M)
    img.rect(cx + 2, by - h // 2, 2, 2, GOLD_M)
    if open_dark:
        img.rect(x + 2, y + 4, w - 4, h - 6, rgba("#1c1712", 220))
    if emblem:
        img.disc(cx, y + h // 2 - 3, 2.6, GOLD_M)
        img.disc(cx, y + h // 2 - 3, 1.5, RED_D if emblem == "lambda" else BLUE_D)


def banner(img, x, y, w, h, color, trim=GOLD_M, emblem=None, banner_h=None):
    """Hanging wall banner with folds, trim and a swallowtail."""
    x, y, w, h = int(x), int(y), int(w), int(h)
    img.rect(x, y, w, h, color)
    img.rect(x, y, 1, h, trim)
    img.rect(x + w - 1, y, 1, h, shade(color, 0.66))
    img.line(x, y + 1, x + w - 1, y + 1, trim, 1)
    # fold lines
    for k in range(1, w - 1, 3):
        img.line(x + k, y + 2, x + k, y + h - 3, shade(color, 0.78), 1)
    # swallowtail
    img.set(x, y + h, color)
    img.set(x + w - 1, y + h, color)
    img.rect(x + w // 2 - 1, y + h - 1, 2, 2, shade(color, 0.8))
    if emblem:
        ex, ey = x + w // 2, y + h // 2
        if emblem == "lambda":
            img.line(ex - 2, ey + 2, ex, ey - 2, GOLD_L, 1)
            img.line(ex + 2, ey + 2, ex, ey - 2, GOLD_L, 1)
        elif emblem == "sun":
            img.disc(ex, ey, 2.4, GOLD_M)
            img.set(ex, ey, GOLD_L)
            img.line(ex - 4, ey, ex + 4, ey, GOLD_M, 1)
        elif emblem == "ankh":
            img.line(ex, ey - 2, ex, ey + 3, GOLD_L, 1)
            img.line(ex - 2, ey, ex + 2, ey, GOLD_L, 1)
            img.rect(ex - 1, ey - 4, 3, 1, GOLD_L)
    return


def amphora(img, cx, base_y, scale=1.0, col=rgba("#b5652f")):
    r = 2.6 * scale
    img.ellipse(cx, base_y - 3 * scale, r, r * 1.35, col)
    img.rect(cx - 1 * scale, base_y - 6.5 * scale, 2 * scale, 2 * scale, shade(col, 0.8))
    img.rect(cx - 1 * scale, base_y - 4.5 * scale, 2 * scale, 1.5 * scale, shade(col, 1.25))
    img.set(cx - r * 0.5, base_y - 4 * scale, shade(col, 1.4))


def crate(img, x, y, w, h, col=WOOD_M):
    img.rect(x, y, w, h, col)
    img.rect(x, y, w, 1, shade(col, 1.2))
    img.rect(x, y + h - 1, w, 1, shade(col, 0.65))
    img.line(x, y, x + w - 1, y + h - 1, shade(col, 0.72), 1)
    img.line(x + w - 1, y, x, y + h - 1, shade(col, 0.72), 1)


def sack(img, cx, by, c=SAND_M):
    img.ellipse(cx, by - 2, 3.2, 2.6, c)
    img.rect(cx - 1, by - 5, 2, 2, shade(c, 0.8))
    img.set(cx - 1, by - 3, shade(c, 1.2))


def weapon_rack(img, x, y, w, h, shafts=4, shield_col=RED_M, trim=GOLD_M):
    # horizontal rail with spears standing in a rack
    img.line(x, y + 3, x + w, y + 3, WOOD_D, 2)
    img.line(x, y + h - 4, x + w, y + h - 4, WOOD_D, 2)
    for k in range(shafts):
        sx = x + 3 + int(k * (w - 6) / max(1, shafts - 1))
        img.line(sx, y + h, sx, y - 4, WOOD_L, 1)
        img.poly([(sx, y - 7), (sx + 1, y - 4), (sx - 1, y - 4)], STEEL_L)
    img.disc(x + 2, y + h - 3, 3.0, trim)
    img.disc(x + 2, y + h - 3, 2.0, shield_col)


def shield_wall(img, cx, cy, r, col, trim, emblem="lambda"):
    img.disc(cx, cy, r, trim)
    img.disc(cx, cy, r - 1.3, col)
    disc_px(img, cx - 0.6, cy - 0.6, r - 1.9, shade(col, 1.2), condition=lambda x, y: (x - cx) + (y - cy) < -r * 0.5)
    if emblem == "lambda":
        img.line(cx - r * 0.4, cy + r * 0.4, cx, cy - r * 0.45, GOLD_L, 1)
        img.line(cx + r * 0.4, cy + r * 0.4, cx, cy - r * 0.45, GOLD_L, 1)
    elif emblem == "sun":
        img.disc(cx, cy, max(1.0, r * 0.38), GOLD_L)
        img.disc(cx, cy, max(0.6, r * 0.18), trim)
    elif emblem == "ankh":
        img.line(cx, cy - r * 0.4, cx, cy + r * 0.45, BLUE_D if col == GOLD_M else GOLD_L, 1)
        img.line(cx - r * 0.35, cy, cx + r * 0.35, cy, BLUE_D if col == GOLD_M else GOLD_L, 1)
    img.set(cx - r * 0.4, cy - r * 0.5, CREAM_L)


def palm_small(img, x, base_y, h=22, scale=1.0):
    # curved trunk
    for i in range(h):
        t = i / max(1.0, h - 1)
        tx = int(round(x + math.sin(t * 2.0) * 2.2 * scale + t * 2.0 * scale))
        ty = int(round(base_y - i))
        img.rect(tx, ty, max(1, int(2 * scale)), 1, WOOD_D if i % 3 else WOOD_M)
    topx = int(round(x + 4.0 * scale))
    topy = base_y - h
    # crown of fronds
    for k in range(7):
        ang = math.pi + (k / 6.0) * math.pi
        length = (8 + (k % 2) * 3) * scale
        for j in range(int(length)):
            fx = topx + math.cos(ang) * j
            fy = topy + math.sin(ang) * j * 0.45 + (j * j) / max(10.0, length * 1.6) * scale
            c = GREEN_M if j < length * 0.7 else GREEN_D
            img.rect(int(round(fx)), int(round(fy)), max(1, int(round(scale))), max(1, int(round(scale * 0.8))), c)
            if j % 3 == 0:
                img.set(int(round(fx)), int(round(fy)) - 1, GREEN_L)
    img.disc(topx, topy, 1.6 * scale, GREEN_D)


def olive_tree(img, x, base_y, scale=1.0, col=GREEN_M, lit=GREEN_L, dark=GREEN_D):
    # trunk
    img.rect(x - 1, base_y - int(10 * scale), max(2, int(3 * scale)), int(10 * scale), WOOD_D)
    img.line(x, base_y - int(10 * scale), x, base_y - 1, WOOD_M, 1)
    # leafy canopy
    for (dx, dy, r) in ((-4, -14, 5), (3, -16, 6), (0, -12, 6), (5, -11, 4), (-5, -10, 4)):
        img.disc(x + dx * scale, base_y + dy * scale, r * scale, dark)
    for (dx, dy, r) in ((-3, -15, 4), (2, -17, 4), (0, -13, 4), (4, -12, 3)):
        img.disc(x + dx * scale, base_y + dy * scale, r * scale, col)
    for (dx, dy, r) in ((-4, -17, 2), (0, -19, 2), (4, -16, 2)):
        img.disc(x + dx * scale, base_y + dy * scale, r * scale, lit)


def brazier(img, x, base_y, scale=1.0, glow=True):
    img.rect(x - 1, base_y - 7 * scale, 2, 7 * scale, BRONZE_D)
    img.rect(x - int(3 * scale), base_y - 8 * scale, int(6 * scale), 2, BRONZE_M)
    img.disc(x, base_y - 10 * scale, 2.6 * scale, rgba("#ff9f1c", 240))
    img.disc(x, base_y - 11 * scale, 1.6 * scale, GOLD_L)
    if glow:
        blend_disc(img, x, base_y - 11 * scale, 6 * scale, rgba("#ffb347", 42))


def ground_patch(img, w, h, kind="cobble"):
    hx, hy = w / 2.0, h * 0.88
    rx, ry = w * 0.46, h * 0.105
    img.ellipse(hx, hy, rx, ry, (0, 0, 0, 64))
    if kind == "sand":
        img.ellipse(hx, hy - 1, rx, ry, SAND_M)
        for k in range(int(w * 0.8)):
            px = int(hx - rx + (k * 37 + 11) % int(rx * 2))
            py = int(hy - ry + (k * 19 + 5) % int(ry * 2))
            img.set(px, py, SAND_L if k % 3 == 0 else SAND_D)
    elif kind == "grass":
        img.ellipse(hx, hy - 1, rx, ry, GREEN_M)
        for k in range(int(w * 0.9)):
            px = int(hx - rx + (k * 31 + 7) % int(rx * 2))
            py = int(hy - ry + (k * 17 + 3) % int(ry * 2))
            img.set(px, py, GREEN_L if k % 2 else GREEN_D)
    elif kind == "marble":
        img.ellipse(hx, hy - 1, rx, ry, STONE_M)
        for k in range(int(w * 0.9)):
            px = int(hx - rx + (k * 41 + 3) % int(rx * 2))
            py = int(hy - ry + (k * 23 + 7) % int(ry * 2))
            img.set(px, py, STONE_L if k % 2 else STONE_D)
    elif kind == "water":
        img.ellipse(hx, hy - 1, rx, ry, WATER_D)
        img.ellipse(hx - 1, hy - 2, rx * 0.9, ry * 0.7, WATER_M)
        for k in range(int(w * 0.7)):
            px = int(hx - rx * 0.8 + (k * 29 + 5) % max(1, int(rx * 1.6)))
            py = int(hy - ry * 0.5 + (k * 13 + 3) % max(1, int(ry * 0.8)))
            img.set(px, py, WATER_L)
    else:  # cobble / packed earth
        img.ellipse(hx, hy - 1, rx, ry, rgba("#a68c62"))
        for k in range(int(w * 1.1)):
            px = int(hx - rx + (k * 43 + 9) % int(rx * 2))
            py = int(hy - ry + (k * 29 + 5) % int(ry * 2))
            c = STONE_M if k % 4 == 0 else (SAND_D if k % 3 == 0 else rgba("#b79b6f"))
            img.set(px, py, c)
            if k % 5 == 0:
                img.set(px + 1, py, SAND_L)


# ---------------------------------------------------------------------------
# 128x128 main civilization centres
# ---------------------------------------------------------------------------
def paint_greek_acropolis(img, w, h, palace=False):
    ground_patch(img, w, h, "marble")
    cx = w // 2
    marble, marble_l, marble_d = STONE_L, CREAM_L, STONE_D
    # rear side wings (treasuries) with tiled roofs
    for sx, sw in ((9, 27), (w - 36, 27)):
        blocks(img, sx, 66, sw, 38, SAND_M, SAND_L, SAND_D, 7, 4, seed=sx)
        tiled_roof(img, [(sx - 2, 67), (sx + 4, 55), (sx + sw - 4, 55), (sx + sw + 2, 67)],
                   RED_M, RED_L, RED_D, 5, 3)
        img.rect(sx + sw // 2 - 5, 84, 10, 19, WOOD_D)
        arch_door(img, sx + sw // 2, 103, 9, 17, WOOD_M, WOOD_D, STONE_L, STONE_D, BRONZE_D, False)
        banner(img, sx + 3, 70, 6, 15, RED_M, GOLD_M, "lambda")
        shield_wall(img, sx + sw - 7, 76, 4.4, DARK_RED if False else RED_D, GOLD_M, "lambda")
    # great plinth + three steps
    blocks(img, 18, 100, w - 36, 18, STONE_M, STONE_L, STONE_D, 10, 5, seed=2)
    img.rect(18, 100, w - 36, 2, marble_l)
    img.rect(12, 113, w - 24, 4, STONE_D)
    img.rect(14, 110, w - 28, 3, STONE_M)
    img.rect(16, 107, w - 32, 3, marble)
    img.rect(16, 107, w - 32, 1, marble_l)
    # central staircase
    for i in range(7):
        sy = 99 + i * 3
        sw = 30 + i * 2
        img.rect(cx - sw // 2, sy, sw, 3, marble if i % 2 == 0 else STONE_M)
        img.line(cx - sw // 2, sy, cx + sw // 2 - 1, sy, marble_l, 1)
        img.line(cx - sw // 2, sy + 2, cx + sw // 2 - 1, sy + 2, STONE_D, 1)
    # cella wall
    blocks(img, 30, 53, w - 60, 46, CREAM_M, CREAM_L, STONE_D, 9, 5, seed=4)
    # frieze: blue triglyphs and gold metopes
    img.rect(28, 47, w - 56, 7, BLUE_D)
    for tx in range(31, w - 31, 8):
        img.rect(tx, 47, 4, 7, STONE_L)
        img.line(tx, 47, tx, 53, STONE_M, 1)
        img.set(tx + 5, 50, GOLD_M)
        img.set(tx + 6, 50, GOLD_M)
    img.rect(26, 44, w - 52, 4, marble)
    img.rect(26, 44, w - 52, 1, marble_l)
    for dx in range(28, w - 28, 4):
        img.set(dx, 46, STONE_D)
    # central cella door with bronze details and banner
    arch_door(img, cx, 101, 19, 33, WOOD_M, WOOD_D, STONE_L, STONE_D, BRONZE_D, True)
    img.rect(cx - 11, 65, 22, 4, GOLD_D)
    banner(img, cx - 12, 70, 6, 20, RED_M, GOLD_M, "lambda")
    banner(img, cx + 7, 70, 6, 20, RED_M, GOLD_M, "lambda")
    # colonnade across the front (6 columns)
    for i in range(6):
        colx = 29 + i * 12
        column(img, colx, 52, 7, 48, CREAM_M, CREAM_L, STONE_D, "greek")
        # cast shadow between columns
        if i < 5:
            img.rect(colx + 8, 56, 3, 42, rgba("#4e4536", 38))
    # shield trophies on the entablature
    for sx in (42, 64, 86):
        shield_wall(img, sx, 62, 3.6, RED_D, GOLD_M, "lambda")
    # pediment and roof slopes
    tiled_roof(img, [(cx, 16), (w - 14, 46), (w - 20, 50), (cx, 23), (20, 50), (14, 46)],
               RED_M, RED_L, RED_D, 5, 3)
    # marble pediment face
    img.poly([(20, 45), (cx, 23), (w - 20, 45)], CREAM_M)
    img.poly([(25, 43), (cx, 27), (w - 25, 43)], BLUE_D)
    # relief figures / gold shield in pediment
    img.disc(cx, 37, 5.2, GOLD_M)
    img.disc(cx, 37, 3.6, GOLD_L)
    img.line(cx - 2, 39, cx, 34, RED_D, 1)
    img.line(cx + 2, 39, cx, 34, RED_D, 1)
    for k in range(4):
        img.disc(cx - 18 + k * 5, 41, 1.8, STONE_M)
        img.disc(cx + 18 - k * 5, 41, 1.8, STONE_M)
    img.line(20, 45, cx, 23, marble_l, 2)
    img.line(cx, 23, w - 20, 45, marble_l, 2)
    # roof acroteria and central emblem
    for ax in (14, w - 15):
        img.poly([(ax, 46), (ax + 3, 38), (ax + 6, 46)], GOLD_M)
        img.set(ax + 3, 40, GOLD_L)
    img.poly([(cx - 5, 21), (cx, 11), (cx + 5, 21)], GOLD_M)
    img.set(cx, 14, GOLD_L)
    img.set(cx, 17, RED_L)
    # braziers and laurels flanking the stairs
    brazier(img, 38, 101, 1.3)
    brazier(img, w - 38, 101, 1.3)
    olive_tree(img, 9, 116, 1.15)
    palm_small(img, w - 8, 118, 20, 1.0)
    # corner shields / statues on plinth
    for sx in (24, w - 24):
        shield_wall(img, sx, 107, 4.2, RED_D, GOLD_M, "lambda")
    if palace:
        # upgraded royal palace: golden pediment trim, extra standards and banners
        img.line(20, 45, cx, 23, GOLD_M, 1)
        img.line(cx, 23, w - 20, 45, GOLD_M, 1)
        for k in range(3):
            bx = 26 + k * 4
            banner(img, bx, 58, 6, 22, RED_M, GOLD_L, "lambda")
        gold_cap = [(cx - 8, 20), (cx - 8, 14), (cx, 8), (cx + 8, 14), (cx + 8, 20)]
        img.poly(gold_cap, GOLD_M)
        img.line(cx, 9, cx, 19, GOLD_L, 1)
        img.set(cx - 3, 15, CREAM_L)
        img.set(cx + 3, 15, CREAM_L)
        # royal guards / tripods at the sides
        for gx in (10, w - 10):
            img.rect(gx - 1, 92, 2, 20, BRONZE_D)
            img.disc(gx, 91, 2.6, BRONZE_M)
            img.set(gx - 1, 90, GOLD_L)
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


DARK_RED = RED_D


def paint_persian_palace(img, w, h, grand=False):
    ground_patch(img, w, h, "sand")
    cx = w // 2
    stone, stone_l, stone_d = rgba("#b79b74"), rgba("#d9c19a"), rgba("#77624a")
    glazed, glazed_l, glazed_d = BLUE_D, BLUE_M, BLUE_XD
    # towering side pylons / corner towers
    for sx in (8, w - 26):
        blocks(img, sx, 34, 18, 74, SAND_D, SAND_M, SAND_XD, 6, 4, seed=sx)
        tiled_roof(img, [(sx - 2, 34), (sx + 4, 22), (sx + 14, 22), (sx + 20, 34)], glazed, glazed_l, glazed_d, 5, 3)
        img.rect(sx + 3, 40, 12, 4, GOLD_D)
        for gy in range(48, 94, 10):
            img.rect(sx + 5, gy, 8, 7, shade(glazed, 0.85))
            img.line(sx + 5, gy, sx + 12, gy, glazed_l, 1)
            img.set(sx + 9, gy + 3, GOLD_L)
    # apadana terrace with relief frieze
    blocks(img, 14, 96, w - 28, 20, stone, stone_l, stone_d, 9, 5, seed=10)
    img.rect(12, 93, w - 24, 4, stone_l)
    img.rect(12, 96, w - 24, 3, glazed_d)
    for rx in range(16, w - 16, 6):
        img.set(rx, 97, GOLD_M)
        img.set(rx + 1, 97, BLUE_L if (rx // 6) % 2 else RED_L)
        img.set(rx, 98, GOLD_D)
    # grand central stair
    for i in range(7):
        sy = 101 + i * 3
        sw = 34 + i * 4
        img.rect(cx - sw // 2, sy, sw, 3, stone_l if i % 2 == 0 else stone)
        img.line(cx - sw // 2, sy, cx + sw // 2 - 1, sy, stone_l, 1)
        img.line(cx - sw // 2, sy + 2, cx + sw // 2 - 1, sy + 2, stone_d, 1)
    # stair balustrades with gold caps
    for bx in (cx - 26, cx + 21):
        img.rect(bx, 98, 5, 24, stone)
        img.line(bx, 98, bx, 121, stone_l, 1)
        img.rect(bx - 1, 96, 7, 3, GOLD_M)
    # main hall wall with blue glazed bands
    blocks(img, 28, 50, w - 56, 48, SAND_M, SAND_L, SAND_D, 9, 5, seed=5)
    img.rect(28, 56, w - 56, 5, glazed)
    img.rect(28, 56, w - 56, 1, glazed_l)
    for gx in range(32, w - 30, 10):
        img.disc(gx, 58, 2.0, GOLD_M)
        img.set(gx, 58, GOLD_L)
    img.rect(28, 80, w - 56, 4, glazed_d)
    for gx in range(31, w - 30, 8):
        img.set(gx, 81, GOLD_M)
        img.set(gx + 2, 82, GOLD_L)
    # central tall doorway with blue frame and royal curtain
    img.rect(cx - 12, 58, 24, 42, glazed_d)
    img.rect(cx - 10, 60, 20, 40, shade(glazed, 0.85))
    img.rect(cx - 8, 64, 16, 36, rgba("#191c26"))
    img.poly([(cx - 7, 64), (cx + 7, 64), (cx + 4, 73), (cx, 69), (cx - 4, 73)], GOLD_D)
    img.line(cx - 6, 68, cx - 6, 98, RED_M, 2)
    img.line(cx + 6, 68, cx + 6, 98, BLUE_M, 2)
    img.rect(cx - 12, 56, 24, 3, GOLD_M)
    img.rect(cx - 12, 56, 24, 1, GOLD_L)
    img.set(cx - 9, 57, CREAM_L)
    img.set(cx + 8, 57, CREAM_L)
    banner(img, cx - 10, 60, 5, 22, BLUE_M, GOLD_L, "sun")
    banner(img, cx + 5, 60, 5, 22, BLUE_M, GOLD_L, "sun")
    # rows of towering Persian columns
    for i, colx in enumerate((30, 40, 50, 76, 86, 96)):
        column(img, colx, 46, 6, 52, CREAM_M, CREAM_L, SAND_D, "persian", accent=GOLD_M)
    # cedar entablature / parapet with crenellations
    img.rect(22, 38, w - 44, 8, WOOD_D)
    img.rect(22, 38, w - 44, 2, WOOD_M)
    for px in range(24, w - 24, 7):
        img.set(px, 41, GOLD_D)
        img.set(px + 2, 42, GOLD_M)
    # stepped central parapet with winged sun disk
    img.rect(cx - 20, 28, 40, 12, glazed_d)
    img.rect(cx - 20, 28, 40, 2, glazed_l)
    img.rect(cx - 16, 24, 32, 5, glazed)
    img.rect(cx - 16, 24, 32, 1, glazed_l)
    for mx in range(cx - 18, cx + 19, 6):
        img.rect(mx, 20, 3, 4, glazed_l if mx % 2 else stone_l)
    # winged sun emblem (Faravahar-inspired)
    ex, ey = cx, 33
    img.disc(ex, ey, 4.0, GOLD_M)
    img.disc(ex - 0.5, ey - 0.5, 2.5, GOLD_L)
    for k in range(1, 15):
        for side in (-1, 1):
            wx = ex + side * k
            wy = ey - k // 4
            img.set(wx, wy, GOLD_M)
            img.set(wx, wy + 1, GOLD_D)
            if k % 3 == 0:
                img.set(wx, wy - 1, GOLD_L)
    img.poly([(ex - 2, ey + 4), (ex + 2, ey + 4), (ex + 3, ey + 8), (ex, ey + 7), (ex - 3, ey + 8)], GOLD_D)
    # roof standards and lamps
    for lx in (40, w - 40):
        img.rect(lx, 20, 2, 18, WOOD_D)
        img.disc(lx + 1, 19, 2.6, GOLD_M)
        img.set(lx, 18, CREAM_L)
        banner(img, lx + 3, 21, 8, 10, BLUE_M, GOLD_L, "sun")
    # corner banners
    for bx in (14, w - 19):
        banner(img, bx, 44, 5, 20, BLUE_D, GOLD_M, "sun")
    # terrace statues: winged bulls / lamassu flanking stairs
    for sx, flip in ((30, 1), (w - 38, -1)):
        stone_c = stone_l
        img.rect(sx, 86, 10, 12, stone_c)
        img.rect(sx + 1, 82, 8, 5, stone_c)
        img.rect(sx + 3, 80, 4, 3, stone_l)
        img.set(sx + 4 + (flip < 0), 81, BLACK)
        img.rect(sx, 91, 10, 2, stone_d)
        # wings
        img.line(sx + (0 if flip > 0 else 9), 83, sx + (-4 if flip > 0 else 14), 80, GOLD_D, 2)
        img.line(sx + (1 if flip > 0 else 8), 86, sx + (-3 if flip > 0 else 13), 85, GOLD_M, 1)
    # braziers on terrace, palms/sand details
    brazier(img, 42, 98, 1.25)
    brazier(img, w - 42, 98, 1.25)
    palm_small(img, 8, 118, 22, 1.0)
    palm_small(img, w - 6, 120, 24, 1.1)
    # glazed tile panels on plinth
    for px in (20, w - 32):
        img.rect(px, 104, 12, 8, glazed)
        img.rect(px + 1, 105, 10, 6, glazed_l)
        img.disc(px + 6, 108, 2.4, GOLD_L)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_egyptian_palace(img, w, h, grand=True):
    ground_patch(img, w, h, "sand")
    cx = w // 2
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d, gold = BLUE_M, BLUE_D, GOLD_M
    # rear palace / upper kiosk peeking above the pylons
    blocks(img, 45, 26, 38, 44, sand, sand_l, sand_d, 8, 4, seed=3)
    img.rect(43, 24, 42, 4, sand_l)
    img.rect(43, 27, 42, 2, blue_d)
    for k in range(6):
        img.set(46 + k * 7, 28, gold)
    column(img, 48, 30, 5, 34, sand_l, CREAM_L, sand_d, "egyptian", accent=blue)
    column(img, 60, 30, 5, 34, sand_l, CREAM_L, sand_d, "egyptian", accent=blue)
    column(img, 72, 30, 5, 34, sand_l, CREAM_L, sand_d, "egyptian", accent=blue)
    img.rect(53, 36, 14, 24, rgba("#332619"))
    img.disc(cx, 37, 6.0, GOLD_M)
    img.disc(cx, 37, 4.2, GOLD_L)
    img.set(cx, 37, RED_L)
    # twin great pylons (battered walls)
    for side in (-1, 1):
        px0 = 8 if side < 0 else w - 50
        pw = 42
        # sloped silhouette
        for row_i in range(66):
            yy = 112 - row_i
            t = row_i / 65.0
            inset = int(round((1.0 - t) * 5.0))
            x0 = px0 + inset
            x1 = px0 + pw - inset
            col = sand if row_i % 8 < 5 else sand_d
            if row_i % 4 == 0:
                col = sand_d
            img.line(x0, yy, x1, yy, col)
        blocks(img, px0 + 4, 54, pw - 8, 52, sand_l, CREAM_L, sand_d, 7, 4, seed=px0)
        # cavetto cornice at the top (flared)
        for k in range(6):
            yy = 48 + k
            expand = 4 - k
            x0 = px0 - expand + 1
            x1 = px0 + pw + expand - 1
            img.line(x0, yy, x1, yy, GOLD_M if k % 2 == 0 else blue)
        img.rect(px0 + 1, 45, pw - 2, 3, sand_l)
        # vertical recessed panel with hieroglyphs
        panel_x = px0 + 11
        img.rect(panel_x, 62, 20, 40, shade(sand, 0.86))
        img.rect(panel_x, 62, 20, 1, sand_d)
        img.rect(panel_x, 62, 1, 40, sand_d)
        img.rect(panel_x + 19, 62, 1, 40, sand_l)
        for gy in range(65, 99, 7):
            img.rect(panel_x + 3, gy, 4, 4, gold)
            img.set(panel_x + 4, gy + 1, blue_d)
            img.line(panel_x + 9, gy + 2, panel_x + 16, gy + 2, blue_d, 1)
            img.rect(panel_x + 11, gy - 1, 2, 6, blue)
            img.set(panel_x + 11, gy, GOLD_L)
        # top cornice gold band
        img.rect(px0 + 5, 54, pw - 10, 3, GOLD_D)
        img.rect(px0 + 5, 54, pw - 10, 1, GOLD_L)
        # flag masts on top with pennants
        for fx in (px0 + 8, px0 + pw - 10):
            img.rect(fx, 30, 2, 16, WOOD_D)
            img.poly([(fx + 2, 31), (fx + 12, 33), (fx + 2, 36)], RED_M if side < 0 else blue)
            img.set(fx + 2, 31, GOLD_L)
            img.set(fx + 6, 33, GOLD_M)
    # central monumental gateway
    img.rect(49, 78, 30, 36, sand)
    blocks(img, 50, 78, 28, 32, sand_l, CREAM_L, sand_d, 7, 4, seed=8)
    img.rect(48, 76, 32, 4, gold)
    img.rect(48, 76, 32, 1, CREAM_L)
    img.rect(49, 80, 30, 2, blue_d)
    # winged sun disk above the gateway
    ex, ey = cx, 68
    img.disc(ex, ey, 5.4, GOLD_M)
    img.disc(ex, ey, 3.4, GOLD_L)
    img.set(ex, ey, RED_L)
    for k in range(1, 17):
        for s in (-1, 1):
            wx = ex + s * k
            wy = ey - (k // 5) + (1 if k > 10 else 0)
            img.set(wx, wy, GOLD_M)
            img.set(wx, wy + 1, blue if k % 2 == 0 else GOLD_D)
            if k % 4 == 0:
                img.set(wx, wy - 1, GOLD_L)
    img.poly([(ex - 5, ey + 2), (ex + 5, ey + 2), (ex, ey + 10)], blue)
    img.line(ex, ey + 3, ex, ey + 8, GOLD_M, 1)
    # gateway doorway
    img.rect(54, 86, 20, 26, rgba("#2d2117"))
    img.rect(53, 85, 22, 3, GOLD_M)
    img.rect(53, 85, 22, 1, GOLD_L)
    arch_door(img, cx, 112, 14, 24, WOOD_M, WOOD_D, GOLD_D, SAND_D, BLUE_M, False, emblem="ankh")
    # grand steps and flanking sphinx statues
    for i in range(6):
        sy = 108 + i * 2
        sw = 28 + i * 4
        img.rect(cx - sw // 2, sy, sw, 2, CREAM_M if i % 2 == 0 else sand_l)
        img.line(cx - sw // 2, sy, cx + sw // 2 - 1, sy, CREAM_L, 1)
        img.line(cx - sw // 2, sy + 1, cx + sw // 2 - 1, sy + 1, sand_d, 1)
    for sx, flip in ((38, 1), (w - 48, -1)):
        # sphinx: lion body and nemes head with gold/blue stripes
        img.ellipse(sx + 5, 107, 7, 3.4, sand_l)
        img.rect(sx, 108, 10, 3, sand_d)
        img.rect(sx + 2, 104, 6, 4, sand_l)
        img.disc(sx + (7 if flip > 0 else 3), 102, 3.0, GOLD_M)
        img.rect(sx + (4 if flip > 0 else 1), 99, 6, 2, blue_d)
        img.line(sx + (4 if flip > 0 else 1), 100, sx + (9 if flip > 0 else 6), 100, GOLD_L, 1)
        img.set(sx + (8 if flip > 0 else 2), 102, BLACK)
        img.rect(sx + 1, 107, 7, 1, GOLD_D)
    # obelisks at pylon corners (only grand palace gets both tall pair)
    for ox in ((24, 88) if grand else (30,)):
        img.rect(ox, 78, 5, 34, SAND_L)
        img.line(ox, 78, ox, 111, CREAM_L, 1)
        img.line(ox + 4, 78, ox + 4, 111, SAND_D, 1)
        img.poly([(ox - 1, 78), (ox + 2, 68), (ox + 6, 78)], GOLD_M)
        img.line(ox + 2, 70, ox + 2, 77, GOLD_L, 1)
        for gy in range(82, 108, 6):
            img.set(ox + 2, gy, BLUE_D)
            img.set(ox + 1, gy + 2, GOLD_D)
    # palms / pool / lotus garden
    palm_small(img, 7, 118, 24, 1.05)
    palm_small(img, w - 5, 120, 26, 1.05)
    # blue lotus pool at bottom corners
    for px in (6, w - 24):
        img.ellipse(px + 8, 122, 9, 2.5, WATER_M)
        img.ellipse(px + 7, 121, 5, 1.2, WATER_L)
        for k in range(2):
            lx = px + 4 + k * 6
            img.set(lx, 121, GREEN_L)
            img.set(lx + 1, 120, rgba("#f7a8c4"))
    # hanging royal banners on gateway
    banner(img, 51, 88, 5, 16, GOLD_M, BLUE_D, "ankh")
    banner(img, 72, 88, 5, 16, GOLD_M, BLUE_D, "ankh")
    if grand:
        # golden shrine crown / extra kiosk columns and colorful pennants
        img.rect(cx - 14, 18, 28, 6, GOLD_D)
        img.rect(cx - 12, 15, 24, 3, GOLD_M)
        img.poly([(cx - 10, 15), (cx, 5), (cx + 10, 15)], GOLD_M)
        img.line(cx, 7, cx, 14, GOLD_L, 1)
        img.disc(cx, 12, 2.2, BLUE_M)
        for bx in (20, w - 25):
            banner(img, bx, 56, 5, 18, RED_M, GOLD_L, "sun")
    add_outline(img, rgba("#3a2817"), threshold=148, max_alpha=40)


# ---------------------------------------------------------------------------
# Shared 96x96 courtyard props
# ---------------------------------------------------------------------------
def training_dummy(img, x, base_y, cloth=RED_M, trim=GOLD_M, scale=1.0):
    img.rect(x - 1, base_y - 20 * scale, 2, 20 * scale, WOOD_D)
    img.line(x, base_y - 20 * scale, x, base_y - 1, WOOD_M, 1)
    img.rect(x - 6 * scale, base_y - 15 * scale, 12 * scale, 2, WOOD_D)
    img.rect(x - 4 * scale, base_y - 18 * scale, 8 * scale, 7 * scale, SAND_M)
    img.disc(x, base_y - 19 * scale, 2.4 * scale, SACK_COL if False else SAND_L)
    img.rect(x - 4 * scale, base_y - 11 * scale, 8 * scale, 2, cloth)
    img.rect(x - 3 * scale, base_y - 10 * scale, 6 * scale, 1, trim)
    img.disc(x - 5 * scale, base_y - 13 * scale, 2.6 * scale, trim)
    img.disc(x - 5 * scale, base_y - 13 * scale, 1.7 * scale, cloth)


SACK_COL = SAND_M


def archery_target(img, x, y, scale=1.0, ring1=CREAM_L, ring2=RED_M, ring3=CREAM_L, center=GOLD_M):
    img.rect(x - 1, y + 5 * scale, 2, max(4, 16 - 5 * scale), WOOD_D)
    img.line(x - 4 * scale, y + 16, x, y + 10 * scale, WOOD_D, 1)
    img.disc(x, y, 7.0 * scale, ring1)
    img.disc(x, y, 5.2 * scale, ring2)
    img.disc(x, y, 3.3 * scale, ring3)
    img.disc(x, y, 1.6 * scale, center)
    img.set(x - 3 * scale, y - 3 * scale, CREAM_L)


def tent(img, x, base_y, w, h, cloth, trim, dark):
    # ridge tent silhouette
    img.poly([(x, base_y), (x + w // 2, base_y - h), (x + w, base_y)], cloth)
    img.poly([(x + w // 2, base_y - h), (x + w, base_y), (x + w // 2, base_y)], dark)
    img.line(x + w // 2, base_y - h, x + w // 2, base_y, trim, 1)
    img.line(x, base_y, x + w // 2, base_y - h, trim, 1)
    img.line(x + w // 2, base_y - h, x + w, base_y, trim, 1)
    img.rect(x + w // 2 - 3, base_y - h // 3, 6, h // 3, dark)
    img.set(x + w // 2, base_y - h - 2, GOLD_M)


def low_wall(img, x, y, w, h, col, light, dark, crenel=False):
    blocks(img, x, y, w, h, col, light, dark, 7, 4, seed=x + y)
    img.rect(x - 1, y - 2, w + 2, 3, light)
    img.rect(x - 1, y - 2, w + 2, 1, shade(light, 1.08))
    if crenel:
        for cx in range(x, x + w - 3, 7):
            img.rect(cx, y - 5, 4, 3, col)
            img.rect(cx, y - 5, 4, 1, light)


def paint_greek_military(img, w, h, variant="barracks"):
    ground_patch(img, w, h, "cobble")
    # main hall (left)
    blocks(img, 8, 48, 54, 34, CREAM_M, CREAM_L, STONE_D, 8, 4, seed=3)
    img.rect(8, 48, 54, 3, STONE_L)
    img.rect(8, 79, 54, 3, STONE_D)
    tiled_roof(img, [(4, 49), (12, 30), (58, 30), (66, 49)], RED_M, RED_L, RED_D, 5, 3)
    img.rect(12, 30, 46, 2, RED_D)
    img.line(12, 30, 58, 30, RED_L, 1)
    arch_door(img, 35, 81, 13, 22, WOOD_M, WOOD_D, STONE_L, STONE_D, BRONZE_D, True)
    for wx in (18, 52):
        img.rect(wx - 3, 58, 6, 8, BLUE_D)
        img.rect(wx - 2, 59, 4, 6, rgba("#1a2a3a"))
        img.line(wx - 3, 62, wx + 2, 62, WOOD_D, 1)
    banner(img, 11, 55, 6, 17, RED_M, GOLD_M, "lambda")
    banner(img, 53, 55, 6, 17, RED_M, GOLD_M, "lambda")
    shield_wall(img, 26, 56, 4.2, RED_D, GOLD_M, "lambda")
    shield_wall(img, 44, 56, 4.2, RED_D, GOLD_M, "lambda")
    # columned porch on the right corner of hall
    img.rect(48, 56, 3, 24, CREAM_M)
    column(img, 50, 54, 6, 29, CREAM_M, CREAM_L, STONE_D, "greek")
    # courtyard wall and sand training yard
    low_wall(img, 58, 70, 34, 12, STONE_M, STONE_L, STONE_D, crenel=False)
    img.ellipse(76, 84, 16, 5, rgba("#c9b07a"))
    img.rect(60, 82, 33, 4, SAND_M)
    for k in range(8):
        img.set(63 + k * 4, 84, SAND_L)
    if variant == "arena":
        img.ellipse(76, 80, 15, 6.5, STONE_D)
        img.ellipse(76, 80, 13, 5.0, SAND_L)
        img.ellipse(76, 80, 9, 3.0, SAND_M)
        for k in range(8):
            px = 63 + k * 4
            img.set(px, 77 - (k % 2), RED_M)
        img.line(66, 77, 76, 66, WOOD_L, 1)
        img.line(86, 77, 76, 66, WOOD_L, 1)
        img.poly([(76, 63), (80, 68), (72, 68)], GOLD_M)
        img.set(76, 66, RED_L)
    elif variant == "gymnasium":
        # palaestra colonnade, olive tree and oil amphorae
        for cx in (66, 78, 90):
            column(img, cx, 55, 5, 26, CREAM_M, CREAM_L, STONE_D, "greek")
        img.rect(61, 53, 36, 3, STONE_L)
        img.rect(61, 51, 36, 2, CREAM_M)
        olive_tree(img, 89, 88, 1.1)
        amphora(img, 64, 88, 0.9)
        amphora(img, 69, 89, 0.8)
        shield_wall(img, 73, 68, 3.6, RED_D, GOLD_M, "lambda")
    else:
        training_dummy(img, 84, 86, RED_M, GOLD_M)
        training_dummy(img, 72, 84, RED_D, GOLD_M, 0.9)
        weapon_rack(img, 60, 72, 10, 15, 4, RED_M, GOLD_M)
    brazier(img, 60, 89, 1.0)
    banner_pole(img, 91, 68, 20, RED_M, GOLD_M)
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def banner_pole(img, x, base_y, h, cloth, trim):
    img.rect(x, base_y - h, 2, h, WOOD_D)
    img.line(x, base_y - h, x, base_y - 1, WOOD_M, 1)
    img.poly([(x + 2, base_y - h + 1), (x + 11, base_y - h + 4), (x + 2, base_y - h + 8)], cloth)
    img.line(x + 2, base_y - h + 1, x + 10, base_y - h + 4, trim, 1)
    img.set(x + 5, base_y - h + 4, GOLD_L)


def paint_greek_range(img, w, h):
    ground_patch(img, w, h, "grass")
    # open shed with tiled roof
    blocks(img, 8, 52, 36, 26, CREAM_M, CREAM_L, STONE_D, 7, 4, seed=6)
    img.rect(8, 52, 36, 2, STONE_L)
    tiled_roof(img, [(4, 53), (12, 34), (44, 34), (52, 53)], RED_M, RED_L, RED_D, 5, 3)
    arch_door(img, 24, 78, 12, 20, WOOD_M, WOOD_D, STONE_L, STONE_D, BRONZE_D, True)
    # open training frame / awning right
    img.rect(48, 52, 42, 3, WOOD_D)
    img.rect(48, 52, 42, 1, WOOD_L)
    for px in (50, 68, 86):
        img.rect(px, 52, 3, 30, WOOD_M)
        img.line(px, 52, px, 80, WOOD_L, 1)
    # hanging bows/spears under awning
    for k in range(3):
        bx = 56 + k * 11
        img.line(bx, 57, bx + 2, 68, WOOD_L, 1)
        img.line(bx + 2, 68, bx, 78, WOOD_L, 1)
        img.line(bx, 57, bx, 78, CREAM_M, 1)
    # targets at varied distances
    archery_target(img, 60, 78, 1.1, CREAM_L, RED_M, CREAM_L, GOLD_M)
    archery_target(img, 79, 73, 1.0, CREAM_L, BLUE_M if False else RED_M, CREAM_L, RED_M)
    archery_target(img, 90, 80, 0.85, CREAM_L, RED_M, CREAM_L, GOLD_M)
    # arrows stuck in ground / hay bales
    for k in range(5):
        ax = 46 + k * 7
        ay = 88 - (k % 2) * 2
        img.line(ax, ay, ax - 2, ay - 7, WOOD_L, 1)
        img.set(ax - 2, ay - 8, RED_L)
        img.set(ax - 3, ay - 6, CREAM_L)
    img.rect(44, 84, 12, 6, SAND_M)
    img.rect(44, 84, 12, 1, SAND_L)
    banner_pole(img, 92, 66, 20, RED_M, GOLD_M)
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def paint_persian_military(img, w, h, variant="barracks"):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d = BLUE_M, BLUE_D
    # main mudbrick hall
    blocks(img, 8, 48, 54, 34, sand, sand_l, sand_d, 8, 4, seed=8)
    img.rect(8, 48, 54, 3, sand_l)
    img.rect(8, 79, 54, 3, sand_d)
    # blue glazed band
    img.rect(8, 52, 54, 4, blue_d)
    for k in range(8):
        img.set(11 + k * 7, 54, GOLD_M)
    # arched iwan doorway
    arch_door(img, 35, 81, 15, 24, WOOD_M, WOOD_D, GOLD_D, sand_d, BLUE_M, True)
    img.rect(24, 55, 22, 3, blue)
    img.rect(24, 55, 22, 1, GOLD_M)
    for k in range(5):
        img.set(26 + k * 4, 56, GOLD_L)
    # crenellated flat roof with corner towers
    img.rect(6, 43, 58, 6, sand_l)
    img.rect(6, 43, 58, 2, CREAM_L)
    for tx in range(8, 62, 8):
        img.rect(tx, 39, 5, 4, sand)
        img.rect(tx, 39, 5, 1, sand_l)
    for tx in (8, 58):
        img.rect(tx - 2, 36, 8, 14, sand)
        tiled_roof(img, [(tx - 4, 37), (tx + 2, 28), (tx + 8, 37)], blue, BLUE_L, blue_d, 4, 2)
        img.set(tx + 2, 28, GOLD_M)
    banner(img, 11, 56, 5, 16, blue, GOLD_M, "sun")
    banner(img, 54, 56, 5, 16, blue, GOLD_M, "sun")
    # courtyard
    low_wall(img, 58, 70, 34, 12, sand, sand_l, sand_d, crenel=True)
    img.ellipse(76, 84, 16, 5, rgba("#d7bc8b"))
    if variant == "war_school":
        # blue awning with weapon display
        img.rect(60, 56, 32, 2, WOOD_D)
        for k in range(6):
            img.poly([(60 + k * 6, 58), (63 + k * 6, 67), (66 + k * 6, 58)], blue if k % 2 == 0 else blue_d)
        for px in (62, 89):
            img.rect(px, 58, 2, 28, WOOD_M)
        weapon_rack(img, 65, 72, 18, 15, 4, blue, GOLD_M)
        training_dummy(img, 84, 86, blue, GOLD_M)
    elif variant == "house_of_war":
        training_dummy(img, 82, 86, blue, GOLD_M)
        shield_wall(img, 68, 76, 5.0, blue, GOLD_M, "sun")
        shield_wall(img, 78, 80, 4.4, blue_d, GOLD_M, "sun")
        weapon_rack(img, 60, 72, 12, 14, 3, blue, GOLD_M)
        banner_pole(img, 91, 68, 22, blue, GOLD_M)
    else:
        training_dummy(img, 84, 86, blue, GOLD_M)
        training_dummy(img, 72, 85, blue_d, GOLD_M, 0.9)
        weapon_rack(img, 60, 72, 11, 15, 4, blue, GOLD_M)
        banner_pole(img, 91, 68, 20, blue, GOLD_M)
    brazier(img, 60, 89, 1.0)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_persian_range(img, w, h):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d = BLUE_M, BLUE_D
    blocks(img, 8, 52, 34, 26, sand, sand_l, sand_d, 7, 4, seed=2)
    img.rect(8, 52, 34, 2, sand_l)
    # flat roof with blue awning
    img.rect(6, 44, 38, 5, sand_l)
    img.rect(6, 44, 38, 1, CREAM_L)
    for tx in range(8, 42, 8):
        img.rect(tx, 40, 5, 4, sand)
    tiled_roof(img, [(44, 46), (52, 36), (66, 46), (58, 52)], blue, BLUE_L, blue_d, 4, 2)
    arch_door(img, 25, 78, 11, 19, WOOD_M, WOOD_D, GOLD_D, sand_d, blue, True)
    banner(img, 11, 57, 5, 14, blue, GOLD_M, "sun")
    # canopy on poles
    img.rect(50, 52, 40, 2, WOOD_D)
    for k in range(8):
        img.poly([(50 + k * 5, 54), (52 + k * 5, 62), (55 + k * 5, 54)], blue if k % 2 == 0 else CREAM_M)
    for px in (52, 88):
        img.rect(px, 54, 2, 30, WOOD_M)
    # targets (gold/blue rings)
    archery_target(img, 60, 78, 1.05, CREAM_L, blue, GOLD_M, RED_M)
    archery_target(img, 77, 72, 1.0, CREAM_L, blue, GOLD_M, RED_M)
    archery_target(img, 89, 79, 0.85, CREAM_L, blue, GOLD_M, RED_M)
    for k in range(4):
        ax = 48 + k * 8
        img.line(ax, 87, ax - 2, 80, WOOD_L, 1)
        img.set(ax - 2, 79, CREAM_L)
    img.rect(44, 84, 12, 6, SAND_M)
    palm_small(img, 90, 90, 18, 0.8)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_persian_workshop(img, w, h, kind="records"):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_l, blue_d = BLUE_M, BLUE_L, BLUE_D
    # main open-fronted hall with columns
    blocks(img, 8, 50, 52, 32, sand, sand_l, sand_d, 8, 4, seed=7)
    img.rect(8, 50, 52, 3, sand_l)
    img.rect(6, 44, 56, 6, blue_d)
    img.rect(6, 44, 56, 2, blue)
    for k in range(9):
        img.set(9 + k * 6, 47, GOLD_M)
    for tx in range(8, 62, 8):
        img.rect(tx, 40, 5, 4, sand)
    # big central iwan arch
    img.rect(22, 58, 28, 24, rgba("#261c14"))
    img.disc(36, 58, 14, rgba("#261c14"))
    img.rect(20, 58, 3, 24, sand_l)
    img.rect(49, 58, 3, 24, sand_d)
    for k in range(7):
        img.set(22 + k * 4, 56, GOLD_D)
    # interior details by kind
    if kind == "armoury":
        for k in range(3):
            sx = 27 + k * 7
            img.line(sx, 75, sx, 62, WOOD_L, 1)
            img.poly([(sx, 59), (sx + 2, 63), (sx - 1, 63)], STEEL_L)
            img.disc(sx, 72, 2.6, GOLD_D)
            img.disc(sx, 72, 1.7, RED_M)
        img.disc(36, 80, 3.0, rgba("#ff9f1c"))
        img.disc(36, 80, 1.6, GOLD_L)
    else:
        # scribe table, scrolls, tablets
        img.rect(27, 73, 20, 3, WOOD_M)
        img.rect(28, 76, 2, 6, WOOD_D)
        img.rect(44, 76, 2, 6, WOOD_D)
        for k in range(3):
            img.rect(29 + k * 6, 69, 5, 4, CREAM_L if k % 2 == 0 else SAND_L)
            img.line(31 + k * 6, 70, 32 + k * 6, 72, WOOD_D, 1)
        img.disc(43, 70, 2.0, GOLD_M)
        img.set(43, 69, CREAM_L)
    # columns at the entrance
    for colx in (20, 50):
        column(img, colx, 56, 5, 27, CREAM_M, CREAM_L, sand_d, "persian", accent=GOLD_M)
    banner(img, 10, 55, 5, 15, blue, GOLD_M, "sun")
    banner(img, 55, 55, 5, 15, blue, GOLD_M, "sun")
    # courtyard with work items
    low_wall(img, 60, 72, 32, 10, sand, sand_l, sand_d)
    img.ellipse(78, 84, 15, 5, rgba("#d7bc8b"))
    if kind == "armoury":
        weapon_rack(img, 62, 70, 13, 16, 4, blue, GOLD_M)
        shield_wall(img, 82, 78, 5.0, blue, GOLD_M, "sun")
        shield_wall(img, 88, 87, 4.2, blue_d, GOLD_M, "sun")
        training_dummy(img, 70, 88, blue, GOLD_M, 0.85)
    else:
        # scribes' desks and tablet racks
        img.rect(62, 74, 12, 2, WOOD_D)
        img.rect(62, 76, 2, 8, WOOD_M)
        img.rect(72, 76, 2, 8, WOOD_M)
        img.rect(64, 70, 8, 4, CREAM_L)
        img.line(66, 71, 69, 72, WOOD_D, 1)
        img.rect(78, 72, 10, 12, WOOD_D)
        for k in range(3):
            img.rect(79, 74 + k * 3, 8, 2, CREAM_M if k % 2 == 0 else SAND_L)
        banner_pole(img, 91, 68, 20, blue, GOLD_M)
    brazier(img, 58, 89, 1.0)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_egyptian_military(img, w, h, variant="barracks"):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d, gold = BLUE_M, BLUE_D, GOLD_M
    blocks(img, 8, 48, 54, 34, sand_l, CREAM_L, sand_d, 8, 4, seed=9)
    img.rect(8, 48, 54, 3, CREAM_L)
    img.rect(8, 79, 54, 3, sand_d)
    # blue/gold frieze
    img.rect(8, 51, 54, 4, blue)
    for k in range(9):
        img.rect(10 + k * 6, 52, 3, 2, gold if k % 2 == 0 else BLUE_XD)
    # flat roof with cavetto cornice and crenellations
    img.rect(5, 42, 60, 5, sand_l)
    img.rect(5, 42, 60, 1, CREAM_L)
    for tx in range(7, 64, 8):
        img.rect(tx, 38, 5, 4, sand)
    # central doorway with blue frame and gold winged disk
    arch_door(img, 35, 81, 14, 23, WOOD_M, WOOD_D, gold, sand_d, BLUE_M, False, emblem="ankh")
    img.disc(35, 63, 3.8, gold)
    img.disc(35, 63, 2.3, CREAM_L)
    for k in range(1, 9):
        img.set(35 - k, 63 - k // 4, gold)
        img.set(35 + k, 63 - k // 4, gold)
        if k % 2 == 0:
            img.set(35 - k, 64 - k // 4, blue_d)
            img.set(35 + k, 64 - k // 4, blue_d)
    banner(img, 11, 54, 5, 15, gold, blue_d, "ankh")
    banner(img, 55, 54, 5, 15, gold, blue_d, "ankh")
    # courtyard with low wall
    low_wall(img, 58, 70, 34, 12, sand_l, CREAM_L, sand_d, crenel=True)
    img.ellipse(76, 84, 16, 5, rgba("#d8be8c"))
    if variant == "assault_camp":
        # war tent, palisade and siege parts
        tent(img, 59, 88, 24, 17, CREAM_M, BLUE_M, SAND_D)
        img.rect(80, 68, 2, 20, WOOD_D)
        banner_pole(img, 82, 68, 21, blue, gold)
        weapon_rack(img, 62, 73, 11, 14, 3, blue, gold)
        for k in range(3):
            img.line(84 + k * 2, 71, 88 + k * 2, 66, WOOD_L, 1)
        training_dummy(img, 70, 88, blue, gold, 0.8)
    else:
        training_dummy(img, 84, 86, blue, gold)
        training_dummy(img, 72, 85, gold, blue, 0.9)
        shield_wall(img, 80, 77, 4.4, gold, blue, "ankh")
        weapon_rack(img, 60, 72, 10, 15, 4, blue, gold)
    brazier(img, 59, 89, 1.0)
    palm_small(img, 92, 90, 20, 0.85)
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


def paint_egyptian_range(img, w, h):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d, gold = BLUE_M, BLUE_D, GOLD_M
    blocks(img, 8, 52, 34, 26, sand_l, CREAM_L, sand_d, 7, 4, seed=4)
    img.rect(6, 46, 38, 5, sand_l)
    for tx in range(8, 42, 8):
        img.rect(tx, 42, 5, 4, sand)
    img.rect(8, 48, 34, 3, blue)
    for k in range(5):
        img.set(11 + k * 6, 49, gold)
    arch_door(img, 25, 78, 11, 19, WOOD_M, WOOD_D, gold, sand_d, blue, False)
    # white/blue striped awning
    img.rect(48, 50, 42, 2, WOOD_D)
    for k in range(14):
        col = CREAM_L if k % 2 == 0 else blue
        img.poly([(48 + k * 3, 52), (49 + k * 3, 62), (51 + k * 3, 52)], col)
    for px in (50, 87):
        img.rect(px, 52, 2, 32, WOOD_M)
        img.line(px, 52, px, 83, WOOD_L, 1)
    # targets with gold/blue rings
    archery_target(img, 60, 78, 1.05, CREAM_L, blue, gold, RED_M)
    archery_target(img, 77, 73, 1.0, CREAM_L, blue, gold, RED_M)
    archery_target(img, 89, 79, 0.85, CREAM_L, blue, gold, RED_M)
    img.rect(44, 85, 12, 6, SAND_M)
    img.rect(44, 85, 12, 1, SAND_L)
    for k in range(4):
        ax = 47 + k * 8
        img.line(ax, 88, ax - 2, 81, WOOD_L, 1)
        img.set(ax - 2, 80, CREAM_L)
    palm_small(img, 90, 72, 20, 0.85)
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


def paint_egyptian_workshop(img, w, h, kind="knowledge"):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_l, blue_d = BLUE_M, BLUE_L, BLUE_D
    gold = GOLD_M
    # hall with portico
    blocks(img, 8, 48, 54, 34, sand_l, CREAM_L, sand_d, 8, 4, seed=6)
    img.rect(5, 42, 60, 5, sand_l)
    img.rect(5, 42, 60, 1, CREAM_L)
    for tx in range(7, 64, 8):
        img.rect(tx, 38, 5, 4, sand)
    img.rect(8, 50, 54, 4, blue)
    for k in range(9):
        img.set(10 + k * 6, 52, gold)
    # open front workshop with columns
    img.rect(20, 58, 30, 24, rgba("#2f2418"))
    for colx in (18, 33, 48):
        column(img, colx, 56, 5, 27, sand_l, CREAM_L, sand_d, "egyptian", accent=blue)
    if kind == "knowledge":
        # scribe desk with papyrus, shelving of scrolls, inkpot and lamp
        img.rect(24, 72, 22, 3, WOOD_M)
        img.rect(26, 75, 2, 6, WOOD_D)
        img.rect(42, 75, 2, 6, WOOD_D)
        for k in range(3):
            img.poly([(25 + k * 6, 71), (29 + k * 6, 69), (30 + k * 6, 72), (26 + k * 6, 73)], CREAM_L)
            img.line(27 + k * 6, 71, 28 + k * 6, 72, WOOD_D, 1)
        img.rect(22, 62, 6, 8, WOOD_D)
        for k in range(3):
            img.rect(23, 63 + k * 2, 4, 1, CREAM_M)
        img.disc(43, 69, 1.8, GOLD_M)
        img.set(43, 68, GOLD_L)
        img.line(33, 70, 35, 64, WOOD_M, 1)
        img.disc(35, 63, 1.4, rgba("#ffb347"))
    elif kind == "weapons":
        for k in range(3):
            sx = 25 + k * 7
            img.line(sx, 78, sx, 63, WOOD_L, 1)
            img.poly([(sx, 60), (sx + 2, 64), (sx - 1, 64)], STEEL_L)
            img.disc(sx, 73, 2.4, gold)
            img.disc(sx, 73, 1.4, blue)
        img.disc(36, 80, 2.6, rgba("#ff9f1c"))
        img.disc(36, 80, 1.4, GOLD_L)
    else:  # siege workshop
        img.rect(24, 73, 22, 3, WOOD_D)
        img.rect(24, 73, 22, 1, WOOD_M)
        img.disc(30, 74, 5.2, WOOD_D)
        img.disc(30, 74, 3.4, WOOD_M)
        img.line(25, 74, 35, 74, WOOD_XD, 1)
        img.line(30, 69, 30, 79, WOOD_XD, 1)
        img.line(24, 70, 42, 60, WOOD_L, 2)
        img.rect(40, 57, 6, 5, STONE_D)
        img.rect(41, 58, 4, 2, STONE_M)
        img.rect(38, 63, 8, 2, blue)
        img.line(26, 66, 36, 78, WOOD_M, 1)
    banner(img, 10, 55, 5, 15, gold, blue_d, "ankh")
    banner(img, 55, 55, 5, 15, gold, blue_d, "ankh")
    # courtyard
    low_wall(img, 60, 72, 32, 10, sand_l, CREAM_L, sand_d, crenel=True)
    img.ellipse(78, 84, 15, 5, rgba("#d8be8c"))
    if kind == "knowledge":
        # reading table, scrolls and palm
        img.rect(64, 74, 13, 2, WOOD_M)
        img.rect(64, 76, 2, 9, WOOD_D)
        img.rect(75, 76, 2, 9, WOOD_D)
        img.poly([(66, 72), (71, 70), (74, 73), (69, 74)], CREAM_L)
        img.rect(80, 72, 8, 11, WOOD_D)
        for k in range(3):
            img.rect(81, 74 + k * 3, 6, 2, CREAM_M)
        palm_small(img, 91, 90, 20, 0.85)
    elif kind == "weapons":
        weapon_rack(img, 62, 70, 13, 16, 4, blue, gold)
        shield_wall(img, 83, 78, 4.6, gold, blue, "ankh")
        shield_wall(img, 88, 88, 4.0, blue, gold, "sun")
        training_dummy(img, 72, 88, blue, gold, 0.85)
    else:
        # timber pile, wheel, tools, awning
        for k in range(5):
            img.rect(62, 80 - k * 2, 22, 2, WOOD_M if k % 2 == 0 else WOOD_L)
            img.set(63, 80 - k * 2, WOOD_D)
        img.disc(82, 78, 5.4, WOOD_D)
        img.disc(82, 78, 3.6, WOOD_M)
        img.line(77, 78, 87, 78, WOOD_XD, 1)
        img.line(82, 73, 82, 83, WOOD_XD, 1)
        weapon_rack(img, 64, 72, 10, 12, 3, blue, gold)
    brazier(img, 59, 89, 1.0)
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


def paint_greek_port(img, w, h):
    ground_patch(img, w, h, "cobble")
    # harbor water band
    img.rect(0, 78, w, 18, WATER_D)
    img.rect(0, 78, w, 2, WATER_M)
    for k in range(16):
        px = (k * 13 + 3) % (w - 8)
        py = 80 + (k * 7) % 14
        img.line(px, py, px + 7, py, WATER_L, 1)
    # stone quay
    blocks(img, 0, 74, w, 6, STONE_M, STONE_L, STONE_D, 12, 3, seed=5)
    img.rect(0, 73, w, 2, STONE_L)
    # warehouse / portico on the left
    blocks(img, 8, 46, 46, 28, CREAM_M, CREAM_L, STONE_D, 8, 4, seed=4)
    tiled_roof(img, [(4, 47), (12, 28), (50, 28), (58, 47)], RED_M, RED_L, RED_D, 5, 3)
    arch_door(img, 31, 74, 12, 21, WOOD_M, WOOD_D, STONE_L, STONE_D, BRONZE_D, True)
    for k in range(3):
        column(img, 12 + k * 15, 50, 5, 24, CREAM_M, CREAM_L, STONE_D, "greek")
    banner(img, 24, 52, 5, 14, RED_M, GOLD_M, "lambda")
    banner(img, 39, 52, 5, 14, RED_M, GOLD_M, "lambda")
    # amphorae and crates on the quay
    for k in range(4):
        amphora(img, 12 + k * 7, 72, 0.95)
    crate(img, 38, 66, 8, 6)
    # moored trireme on the right (composited 56x48)
    ship = Img(56, 48)
    draw_ship_frame(ship, "trireme", "sparta")
    composite(img, ship, 39, 33)
    # bollards and mooring rope
    for bx in (42, 62, 84):
        img.rect(bx, 70, 4, 5, WOOD_D)
        img.rect(bx, 69, 5, 2, WOOD_L)
    img.line(45, 73, 57, 66, CREAM_D, 1)
    # lighthouse / watch post
    img.rect(84, 40, 8, 34, CREAM_M)
    blocks(img, 84, 44, 8, 30, CREAM_M, CREAM_L, STONE_D, 4, 4, seed=9)
    tiled_roof(img, [(81, 41), (88, 31), (95, 41)], RED_M, RED_L, RED_D, 4, 2)
    img.rect(86, 46, 4, 5, rgba("#ffd166"))
    img.set(87, 48, CREAM_L)
    brazier(img, 64, 74, 0.95)
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def paint_egyptian_shipyard(img, w, h):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d, gold = BLUE_M, BLUE_D, GOLD_M
    # water on left/bottom with stone quay
    img.rect(0, 66, w, 30, WATER_D)
    img.rect(0, 66, w, 2, WATER_M)
    for k in range(14):
        px = (k * 15 + 2) % (w - 8)
        py = 70 + (k * 9) % 22
        img.line(px, py, px + 8, py, WATER_L, 1)
    # slipway beams
    for k in range(3):
        img.line(7, 76 + k * 3, 52, 60 + k * 2, WOOD_D, 2)
        img.line(7, 75 + k * 3, 52, 59 + k * 2, WOOD_L, 1)
    # ship under construction
    ship = Img(48, 48)
    draw_ship_frame(ship, "light", "egypt")
    composite(img, ship, 2, 24)
    # scaffold / ladder
    img.line(30, 42, 30, 71, WOOD_M, 2)
    img.line(36, 40, 36, 67, WOOD_M, 2)
    for yy in range(44, 68, 4):
        img.line(30, yy, 36, yy - 1, WOOD_D, 1)
    # shipyard shed on the right
    blocks(img, 58, 44, 34, 30, sand_l, CREAM_L, sand_d, 7, 4, seed=2)
    img.rect(55, 39, 40, 5, sand_l)
    img.rect(55, 39, 40, 1, CREAM_L)
    for tx in range(57, 95, 8):
        img.rect(tx, 35, 5, 4, sand)
    img.rect(58, 48, 34, 4, blue)
    for k in range(6):
        img.set(60 + k * 6, 50, gold)
    arch_door(img, 75, 74, 14, 22, WOOD_M, WOOD_D, gold, sand_d, blue, False)
    banner(img, 61, 54, 5, 14, gold, blue_d, "ankh")
    banner(img, 84, 54, 5, 14, gold, blue_d, "ankh")
    # timber stack, rope coils, papyrus bundles
    for k in range(4):
        img.rect(8, 86 - k * 3, 22, 3, WOOD_M if k % 2 == 0 else WOOD_L)
        img.set(9, 86 - k * 3, WOOD_D)
    for k in range(3):
        img.disc(43 + k * 5, 89, 2.4, SAND_L)
        img.disc(43 + k * 5, 89, 1.2, SAND_D)
    for k in range(4):
        img.line(58 + k * 4, 86, 60 + k * 4, 73, GREEN_M, 2)
        img.set(60 + k * 4, 72, SAND_L)
    palm_small(img, 91, 89, 18, 0.8)
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


def paint_egyptian_stables(img, w, h):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d, gold = BLUE_M, BLUE_D, GOLD_M
    # long mudbrick stable with open bays
    blocks(img, 8, 48, 76, 32, sand_l, CREAM_L, sand_d, 8, 4, seed=5)
    img.rect(5, 42, 82, 5, sand_l)
    img.rect(5, 42, 82, 1, CREAM_L)
    for tx in range(7, 86, 8):
        img.rect(tx, 38, 5, 4, sand)
    img.rect(8, 50, 76, 4, blue)
    for k in range(12):
        img.set(11 + k * 6, 52, gold if k % 2 == 0 else BLUE_XD)
    # open stalls with horses
    for k in range(3):
        sx = 14 + k * 22
        img.rect(sx, 56, 18, 24, rgba("#2f2418"))
        column(img, sx - 3, 54, 5, 27, sand_l, CREAM_L, sand_d, "egyptian", accent=blue)
        # hay and trough
        img.ellipse(sx + 9, 78, 8, 3, rgba("#d8b65a"))
        img.rect(sx + 4, 75, 10, 2, WOOD_D)
        # mini horse inside stall
        pal = _horse_palette("egypt")
        _mini_horse(img, sx + 10, 80, pal["coat"], pal["lit"], pal["dark"], pal["mane"], pal, False, 0.75)
    banner(img, 62, 55, 5, 13, gold, blue_d, "ankh")
    # yard with fence, trough, hay bales, palm
    img.rect(58, 80, 34, 2, WOOD_D)
    for px in range(58, 92, 6):
        img.rect(px, 76, 2, 10, WOOD_M)
        img.set(px, 76, WOOD_L)
    img.ellipse(70, 87, 7, 2.4, WOOD_D)
    img.ellipse(70, 86, 6, 1.2, WATER_M)
    for k in range(2):
        img.rect(82 - k * 6, 82 - k * 3, 7, 4, rgba("#d8b65a"))
        img.line(82 - k * 6, 82 - k * 3, 88 - k * 6, 85 - k * 3, SAND_D, 1)
    palm_small(img, 91, 90, 18, 0.8)
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


# ---------------------------------------------------------------------------
# 64x64 buildings: farms, pens, storehouses, temples, forges
# ---------------------------------------------------------------------------
def paste_scaled(dst, src, dx, dy, tw, th):
    """Nearest-neighbor alpha-composited scale paste for detail sprites inside buildings."""
    if tw <= 0 or th <= 0:
        return
    for y in range(th):
        sy = min(src.h - 1, int(y * src.h / th))
        for x in range(tw):
            sx = min(src.w - 1, int(x * src.w / tw))
            r, g, b, a = src.px[sy][sx]
            if a <= 0:
                continue
            tx, ty = dx + x, dy + y
            if a >= 250:
                dst.set(tx, ty, (r, g, b, 255))
            else:
                blend_px(dst, tx, ty, (r, g, b, a))


def flame_art(img, cx, base_y, h=12, w=8, glow=True, colors=None):
    colors = colors or (rgba("#c94b2b"), rgba("#f08a24"), rgba("#ffd166"), rgba("#fff1bf"))
    if glow:
        blend_disc(img, cx, base_y - h * 0.4, w * 1.8, (255, 165, 60, 48))
    for i in range(h):
        t = i / max(1.0, h - 1)
        half = max(0.6, (1.0 - t) * (w / 2.0) * (0.72 + 0.28 * math.sin(i * 1.7 + cx)))
        y = base_y - i
        for x in range(int(cx - half), int(cx + half) + 1):
            k = abs(x - cx) / max(0.8, half)
            col = colors[0] if k > 0.72 else (colors[1] if k > 0.42 else (colors[2] if k > 0.16 else colors[3]))
            img.set(x, y, col)


def smoke_wisp(img, x, y, size=1.0, alpha=90):
    blend_disc(img, x, y, 2.6 * size, (208, 206, 198, alpha))
    blend_disc(img, x + 1.5 * size, y - 1.5 * size, 2.0 * size, (228, 226, 220, int(alpha * 0.7)))


def paint_greek_storehouse(img, w, h, granary=False):
    ground_patch(img, w, h, "cobble" if not granary else "grass")
    if not granary:
        # Greek stone-and-timber storehouse
        blocks(img, 6, 30, 52, 27, CREAM_M, CREAM_L, STONE_D, 8, 4, seed=2)
        img.rect(6, 30, 52, 2, STONE_L)
        img.rect(6, 55, 52, 3, STONE_D)
        tiled_roof(img, [(3, 32), (10, 16), (54, 16), (61, 32)], RED_M, RED_L, RED_D, 5, 3)
        img.rect(10, 16, 44, 2, RED_D)
        img.line(10, 16, 54, 16, RED_L, 1)
        arch_door(img, 32, 57, 17, 22, WOOD_M, WOOD_D, STONE_L, STONE_D, BRONZE_D, True)
        shield_wall(img, 32, 41, 3.6, RED_D, GOLD_M, "lambda")
        banner(img, 8, 36, 5, 13, RED_M, GOLD_M, "lambda")
        banner(img, 51, 36, 5, 13, RED_M, GOLD_M, "lambda")
        # storage goods
        for k, cx in enumerate((10, 17, 51)):
            amphora(img, cx, 60, 0.95)
        crate(img, 20, 51, 9, 8)
        crate(img, 43, 52, 8, 7)
        sack(img, 45, 61)
        sack(img, 50, 60)
    else:
        # granary: round stone tower with conical tiled roof, sacks and sheaves
        blocks(img, 12, 28, 40, 30, SAND_L, CREAM_L, SAND_D, 7, 4, seed=5)
        img.rect(12, 55, 40, 3, STONE_D)
        tiled_roof(img, [(8, 31), (32, 10), (56, 31)], RED_M, RED_L, RED_D, 5, 3)
        img.rect(31, 8, 2, 4, GOLD_M)
        img.line(31, 8, 31, 12, GOLD_L, 1)
        arch_door(img, 32, 56, 12, 19, WOOD_M, WOOD_D, STONE_L, STONE_D, GOLD_D, True)
        # wheat emblem
        img.line(32, 34, 32, 44, SAND_L, 1)
        for k in range(3):
            img.line(29, 36 + k * 3, 32, 38 + k * 3, GOLD_M, 1)
            img.line(35, 36 + k * 3, 32, 38 + k * 3, GOLD_M, 1)
        # sacks and baskets
        for k, cx in enumerate((10, 17, 48, 55)):
            sack(img, cx, 60, SAND_M if k % 2 else SAND_L)
        img.ellipse(44, 57, 5, 2.4, WOOD_D)
        img.ellipse(44, 56, 4.3, 1.6, GOLD_M)
        for k in range(3):
            img.line(7 + k * 4, 60, 9 + k * 4, 48, GOLD_D, 1)
            img.set(9 + k * 4, 47, GOLD_L)
        banner(img, 15, 34, 4, 11, RED_M, GOLD_M, "lambda")
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def paint_persian_storehouse(img, w, h, food=False):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d, gold = BLUE_M, BLUE_D, GOLD_M
    if not food:
        # Persian timber storehouse: mudbrick hall with glazed arch
        blocks(img, 6, 28, 52, 30, sand_l, CREAM_L, sand_d, 7, 4, seed=3)
        img.rect(4, 24, 56, 5, sand_l)
        img.rect(4, 24, 56, 1, CREAM_L)
        for tx in range(6, 58, 8):
            img.rect(tx, 20, 5, 4, sand)
        img.rect(6, 31, 52, 4, blue)
        for k in range(8):
            img.set(9 + k * 6, 33, gold)
        arch_door(img, 30, 58, 16, 23, WOOD_M, WOOD_D, GOLD_D, sand_d, blue, True)
        banner(img, 8, 37, 5, 13, blue, GOLD_M, "sun")
        banner(img, 51, 37, 5, 13, blue, GOLD_M, "sun")
        # stacked timber, crates and saw
        planks(img, 40, 50, 17, 9, WOOD_M, WOOD_L, WOOD_D, 4, False)
        for k in range(4):
            img.rect(8 + k * 5, 52 + (k % 2), 4, 7, WOOD_L if k % 2 == 0 else WOOD_M)
            img.rect(8 + k * 5, 52 + (k % 2), 4, 1, WOOD_L)
        crate(img, 44, 42, 8, 6, WOOD_M)
        img.line(14, 42, 24, 49, STEEL_M, 1)
        img.line(14, 42, 15, 40, WOOD_D, 1)
    else:
        # Persian food storehouse: domed clay silos and grain baskets
        for sx, sw, sh in ((10, 18, 34), (34, 16, 30)):
            blocks(img, sx, 32, sw, 24, sand_l, CREAM_L, sand_d, 7, 4, seed=sx)
            img.ellipse(sx + sw // 2, 30, sw // 2 + 1, 10, sand)
            img.ellipse(sx + sw // 2 - 2, 27, sw // 3, 5, sand_l)
            img.rect(sx, 52, sw, 2, blue)
            for k in range(sw // 5):
                img.set(sx + 3 + k * 5, 53, gold)
            img.rect(sx + sw // 2 - 3, 46, 6, 8, WOOD_D)
            img.rect(sx + sw // 2 - 2, 47, 4, 6, WOOD_M)
        # baskets, sacks, amphorae, pomegranates
        for k in range(4):
            sack(img, 8 + k * 4, 61, SAND_L if k % 2 == 0 else SAND_M)
        img.ellipse(54, 58, 6, 2.6, WOOD_D)
        img.ellipse(54, 56, 5, 1.6, GOLD_M)
        for k in range(3):
            img.disc(52 + k * 2, 55 - (k % 2), 1.2, RED_M)
        amphora(img, 58, 62, 0.9, rgba("#a85a35"))
        # blue awning pegs
        for px in (48, 59):
            img.rect(px, 40, 2, 22, WOOD_D)
        img.poly([(47, 41), (61, 41), (59, 47), (49, 47)], blue)
        img.set(54, 44, gold)
    palm_small(img, 8, 62, 14, 0.7)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_egyptian_storage(img, w, h, food=False):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d, gold = BLUE_M, BLUE_D, GOLD_M
    if not food:
        # Egyptian open colonnaded wood store with timber stacks
        blocks(img, 6, 28, 52, 28, sand_l, CREAM_L, sand_d, 8, 4, seed=6)
        img.rect(4, 24, 56, 5, sand_l)
        img.rect(4, 24, 56, 1, CREAM_L)
        for tx in range(6, 58, 8):
            img.rect(tx, 20, 5, 4, sand)
        img.rect(6, 31, 52, 4, blue)
        for k in range(8):
            img.set(9 + k * 6, 33, gold)
        # open storage bay with columns
        img.rect(10, 40, 44, 18, rgba("#2d2217"))
        for colx in (10, 24, 38, 50):
            column(img, colx, 37, 5, 23, sand_l, CREAM_L, sand_d, "egyptian", accent=blue)
        for k in range(4):
            img.rect(14, 52 - k * 3, 36, 3, WOOD_M if k % 2 == 0 else WOOD_L)
            img.set(15, 52 - k * 3, WOOD_D)
        for k in range(3):
            img.disc(17 + k * 11, 53 - k * 2, 2.0, WOOD_D)
            img.disc(17 + k * 11, 53 - k * 2, 1.2, WOOD_L)
        banner(img, 8, 37, 4, 12, gold, blue_d, "ankh")
        banner(img, 52, 37, 4, 12, gold, blue_d, "ankh")
        planks(img, 10, 57, 18, 6, WOOD_M, WOOD_L, WOOD_D, 4, False)
        for k in range(3):
            img.line(48 + k * 3, 61, 51 + k * 3, 49, GREEN_M, 1)
            img.set(51 + k * 3, 48, SAND_L)
    else:
        # Egyptian food storage: mudbrick domed silos and baskets
        for sx, sw in ((7, 18), (28, 17), (47, 13)):
            blocks(img, sx, 34, sw, 22, sand_l, CREAM_L, sand_d, 6, 4, seed=sx)
            img.ellipse(sx + sw // 2, 32, sw // 2 + 1, 9, sand)
            img.ellipse(sx + sw // 2 - 2, 29, sw // 3, 4.5, sand_l)
            img.rect(sx, 52, sw, 2, blue)
            for k in range(max(1, sw // 5)):
                img.set(sx + 2 + k * 5, 53, gold)
            img.rect(sx + sw // 2 - 2, 45, 5, 11, WOOD_D)
            img.rect(sx + sw // 2 - 1, 46, 3, 10, WOOD_M)
        for k in range(5):
            sack(img, 8 + k * 5, 62, SAND_L if k % 2 == 0 else SAND_M)
        img.ellipse(57, 58, 5, 2.4, WOOD_D)
        img.ellipse(57, 56, 4, 1.4, GOLD_M)
        for k in range(3):
            img.disc(55 + k * 2, 55 - (k % 2), 1.2, RED_M)
        palm_small(img, 60, 63, 14, 0.65)
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


def paint_greek_farm(img, w, h):
    ground_patch(img, w, h, "grass")
    # cultivated field rows
    for row in range(4):
        yy = 42 + row * 4
        img.rect(4, yy, 56, 3, rgba("#7aa442") if row % 2 == 0 else rgba("#8fb54e"))
        for k in range(0, 56, 5):
            sx = 5 + k + (row % 2) * 2
            img.line(sx, yy + 3, sx + 1, yy - 2, GOLD_D, 1)
            img.set(sx + 1, yy - 3, GOLD_L if (k + row) % 2 == 0 else GOLD_M)
            img.set(sx + 2, yy - 2, GOLD_D)
    # farmhouse
    blocks(img, 8, 22, 26, 20, CREAM_M, CREAM_L, STONE_D, 6, 4, seed=2)
    tiled_roof(img, [(5, 23), (12, 10), (30, 10), (37, 23)], RED_M, RED_L, RED_D, 4, 2)
    arch_door(img, 20, 42, 8, 13, WOOD_M, WOOD_D, STONE_L, STONE_D, BRONZE_D, True)
    img.rect(27, 15, 6, 9, STONE_D)
    img.rect(28, 14, 4, 3, STONE_M)
    smoke_wisp(img, 31, 11, 1.3, 80)
    # low stone wall / fence, scarecrow, olive tree, baskets
    for px in range(38, 62, 5):
        img.rect(px, 32, 2, 9, WOOD_D)
        img.set(px, 31, WOOD_L)
    img.line(38, 35, 60, 35, WOOD_D, 1)
    img.rect(47, 34, 2, 12, WOOD_D)
    img.line(42, 38, 53, 38, WOOD_D, 2)
    img.disc(48, 32, 2.6, SAND_L)
    img.poly([(44, 31), (48, 26), (52, 31)], rgba("#8a6a3c"))
    img.rect(46, 37, 5, 3, RED_M)
    img.rect(41, 29, 5, 1, WOOD_D)
    img.rect(51, 29, 5, 1, WOOD_D)
    olive_tree(img, 54, 44, 0.85)
    img.ellipse(10, 56, 5, 2.6, WOOD_D)
    img.ellipse(10, 54, 4, 1.5, GOLD_M)
    for k in range(4):
        img.disc(8 + k * 2, 54 - (k % 2), 1.2, GOLD_L)
    sack(img, 20, 60, SAND_M)
    # irrigation channel
    img.line(0, 54, 18, 48, WATER_M, 2)
    img.line(0, 55, 18, 49, WATER_L, 1)
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def paint_sheep(img, x, base_y, scale=1.0, col=CREAM_M):
    img.ellipse(x, base_y - 4 * scale, 5 * scale, 3.4 * scale, col)
    img.disc(x - 2 * scale, base_y - 5 * scale, 2.4 * scale, col)
    img.disc(x + 1 * scale, base_y - 6 * scale, 2.2 * scale, CREAM_L)
    img.disc(x + 4 * scale, base_y - 5 * scale, 2.0 * scale, SAND_D)
    img.set(x + 5 * scale, base_y - 6 * scale, BLACK)
    img.rect(x - 3 * scale, base_y - 2 * scale, 2, 2, SAND_XD)
    img.rect(x + 1 * scale, base_y - 2 * scale, 2, 2, SAND_XD)


def paint_persian_sheepfold(img, w, h):
    ground_patch(img, w, h, "grass")
    # low enclosure walls
    low_wall(img, 5, 42, 54, 8, SAND_M, SAND_L, SAND_D)
    low_wall(img, 5, 34, 6, 26, SAND_M, SAND_L, SAND_D)
    low_wall(img, 53, 34, 6, 26, SAND_M, SAND_L, SAND_D)
    img.ellipse(32, 46, 24, 9, rgba("#c9b27f"))
    # thatch awning shed inside
    img.rect(40, 26, 16, 3, WOOD_D)
    for px in (42, 54):
        img.rect(px, 26, 2, 18, WOOD_M)
    for k in range(8):
        img.line(40 + k * 2, 26, 42 + k * 2, 20, SAND_D, 2)
        img.line(41 + k * 2, 26, 43 + k * 2, 21, SAND_L, 1)
    img.rect(10, 34, 14, 3, WOOD_D)
    img.rect(12, 36, 2, 10, WOOD_M)
    # sheep in pen
    for k, (sx, sy) in enumerate(((16, 50), (26, 44), (34, 52), (43, 46))):
        paint_sheep(img, sx, sy, 1.0, CREAM_M if k % 2 == 0 else CREAM_L)
    # trough, hay, gate
    img.rect(42, 52, 12, 3, WOOD_D)
    img.rect(43, 50, 10, 2, rgba("#d8b65a"))
    for px in range(26, 38, 4):
        img.rect(px, 54, 2, 8, WOOD_M)
    img.line(26, 57, 38, 57, WOOD_D, 1)
    banner_pole(img, 8, 36, 22, BLUE_M, GOLD_M)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_persian_camel_pen(img, w, h):
    ground_patch(img, w, h, "sand")
    low_wall(img, 5, 40, 54, 9, SAND_M, SAND_L, SAND_D)
    low_wall(img, 5, 32, 6, 24, SAND_M, SAND_L, SAND_D)
    low_wall(img, 53, 32, 6, 24, SAND_M, SAND_L, SAND_D)
    img.ellipse(32, 46, 24, 9, rgba("#d7bc8b"))
    # camels from the detailed animal renderer, scaled down
    cam = Img(48, 48)
    draw_camel_frame(cam, "persia")
    paste_scaled(img, cam, 13, 24, 28, 28)
    cam2 = Img(48, 48)
    draw_camel_frame(cam2, "persia")
    paste_scaled(img, cam2, 35, 27, 23, 23)
    # awning, trough, bundles
    for px in (10, 28):
        img.rect(px, 22, 2, 18, WOOD_D)
    img.poly([(8, 22), (32, 22), (29, 30), (11, 30)], BLUE_M)
    img.line(8, 22, 32, 22, GOLD_M, 1)
    img.set(20, 25, GOLD_L)
    img.rect(9, 52, 13, 3, WOOD_D)
    img.rect(10, 51, 11, 2, SAND_L)
    for k in range(3):
        img.disc(47 + k * 3, 57, 2.2, SAND_M)
    palm_small(img, 8, 58, 15, 0.7)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_persian_war_animal_farm(img, w, h):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d, gold = BLUE_M, BLUE_D, GOLD_M
    # sturdy pens and shelter
    low_wall(img, 4, 34, 56, 8, sand, sand_l, sand_d, crenel=True)
    blocks(img, 38, 20, 20, 22, sand_l, CREAM_L, sand_d, 6, 4, seed=4)
    img.rect(36, 17, 24, 4, sand_l)
    for tx in (40, 48, 55):
        img.rect(tx, 13, 4, 4, sand)
    img.rect(38, 23, 20, 3, blue)
    arch_door(img, 48, 42, 11, 17, WOOD_D, WOOD_XD, GOLD_D, sand_d, blue, True)
    banner(img, 39, 26, 4, 11, blue, gold, "sun")
    # small elephant from detailed renderer
    ele = Img(64, 64)
    draw_elephant_frame(ele, True, "persia")
    paste_scaled(img, ele, 5, 24, 36, 36)
    # chains, armour rack, hay, water trough
    for px in (28, 34):
        img.rect(px, 46, 2, 12, WOOD_D)
    img.line(28, 49, 34, 49, GOLD_D, 1)
    img.rect(36, 53, 18, 3, WOOD_D)
    img.rect(37, 51, 16, 2, WATER_M)
    img.rect(8, 56, 14, 4, rgba("#d8b65a"))
    img.line(8, 56, 21, 59, SAND_D, 1)
    palm_small(img, 60, 60, 15, 0.7)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_persian_stud(img, w, h):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, gold = BLUE_M, GOLD_M
    # stable shed + fenced paddock
    blocks(img, 6, 24, 28, 22, sand_l, CREAM_L, sand_d, 6, 4, seed=3)
    img.rect(4, 20, 32, 5, sand_l)
    img.rect(4, 20, 32, 1, CREAM_L)
    img.rect(6, 27, 28, 3, blue)
    arch_door(img, 20, 46, 11, 17, WOOD_D, WOOD_XD, GOLD_D, sand_d, blue, True)
    for px in range(34, 62, 5):
        img.rect(px, 36, 2, 14, WOOD_D)
        img.set(px, 35, WOOD_L)
    img.line(34, 41, 60, 41, WOOD_D, 1)
    img.line(34, 46, 60, 46, WOOD_D, 1)
    # horses: mare and foal
    pal = _horse_palette("persia")
    _mini_horse(img, 43, 57, pal["coat"], pal["lit"], pal["dark"], pal["mane"], pal, True, 0.85)
    pal2 = _horse_palette("egypt")
    _mini_horse(img, 56, 59, pal2["coat"], pal2["lit"], pal2["dark"], pal2["mane"], pal2, False, 0.55)
    # hay bales, water trough, banner
    img.rect(8, 51, 14, 6, rgba("#d8b65a"))
    img.line(8, 51, 21, 56, SAND_D, 1)
    img.line(8, 57, 21, 52, SAND_D, 1)
    img.rect(24, 52, 10, 3, WOOD_D)
    img.rect(25, 51, 8, 1, WATER_M)
    banner_pole(img, 62, 34, 24, blue, gold)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_egyptian_oasis(img, w, h):
    ground_patch(img, w, h, "water")
    # sandy rim and lush grass around pool
    img.ellipse(32, 45, 30, 14, SAND_M)
    img.ellipse(32, 45, 25, 10, GREEN_M)
    img.ellipse(30, 46, 19, 7, WATER_D)
    img.ellipse(29, 45, 17, 5.6, WATER_M)
    for k in range(8):
        px = 15 + (k * 11) % 28
        py = 42 + (k * 5) % 8
        img.line(px, py, px + 4, py, WATER_L, 1)
    # papyrus reeds and lotus
    for k in range(5):
        rx = 13 + k * 8
        img.line(rx, 46, rx + (k % 2) * 2, 36, GREEN_D, 1)
        img.rect(rx - 1 + (k % 2) * 2, 34, 3, 3, GREEN_M)
        img.set(rx + (k % 2) * 2, 33, GREEN_L)
    for k in range(3):
        lx = 24 + k * 6
        img.set(lx, 48, GREEN_L)
        img.set(lx + 1, 47, rgba("#f7a8c4"))
    # mudbrick hut with blue frieze
    blocks(img, 36, 28, 22, 17, SAND_L, CREAM_L, SAND_D, 6, 4, seed=4)
    img.rect(34, 25, 26, 4, SAND_L)
    img.rect(34, 25, 26, 1, CREAM_L)
    img.rect(36, 30, 22, 3, BLUE_M)
    for k in range(4):
        img.set(39 + k * 5, 31, GOLD_M)
    arch_door(img, 47, 45, 8, 12, WOOD_D, WOOD_XD, GOLD_D, SAND_D, BLUE_M, True)
    banner(img, 37, 34, 4, 10, GOLD_M, BLUE_D, "ankh")
    # palms
    palm_small(img, 10, 38, 24, 1.15)
    palm_small(img, 25, 34, 20, 1.0)
    palm_small(img, 57, 40, 18, 0.9)
    # crops and baskets
    for k in range(3):
        img.line(4 + k * 3, 58, 6 + k * 3, 50, GREEN_D, 1)
        img.set(6 + k * 3, 49, GOLD_L)
    img.ellipse(19, 58, 4, 2.2, WOOD_D)
    img.ellipse(19, 57, 3.2, 1.3, GOLD_M)
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


def paint_persian_healers_hut(img, w, h):
    ground_patch(img, w, h, "grass")
    # open healing pavilion: white canopy, teal drapes, cots, herbs
    for px in (8, 30, 54):
        img.rect(px, 20, 3, 38, WOOD_M)
        img.line(px, 20, px, 57, WOOD_L, 1)
    img.poly([(4, 24), (32, 9), (60, 24), (58, 29), (32, 17), (6, 29)], CREAM_M)
    img.poly([(4, 24), (32, 9), (32, 15), (6, 29)], CREAM_L)
    img.line(6, 29, 32, 17, CYAN_M, 1)
    img.line(32, 17, 58, 29, CYAN_M, 1)
    img.line(32, 9, 32, 17, CYAN_M, 1)
    img.disc(32, 12, 2.4, CYAN_M)
    img.disc(32, 12, 1.4, CREAM_L)
    # hanging herb bundles and teal curtains
    for k in range(4):
        hx = 12 + k * 10
        img.line(hx, 28, hx, 36, WOOD_D, 1)
        img.rect(hx - 1, 35, 3, 5, GREEN_M if k % 2 else CYAN_M)
        img.set(hx, 34, GREEN_L)
    img.rect(9, 29, 4, 24, CYAN_D)
    img.rect(10, 28, 2, 26, CYAN_M)
    # cots with cushions
    for cx in (18, 42):
        img.rect(cx - 7, 46, 16, 4, WOOD_D)
        img.rect(cx - 6, 45, 14, 2, CREAM_L)
        img.ellipse(cx - 2, 43, 4, 2.0, SAND_L)
        img.rect(cx - 8, 50, 2, 6, WOOD_M)
        img.rect(cx + 5, 50, 2, 6, WOOD_M)
    # mortar & pestle, bowls, brazier, palm
    img.disc(32, 53, 4.0, BRONZE_M)
    img.disc(32, 52, 2.6, BRONZE_D)
    img.line(34, 52, 37, 46, WOOD_L, 1)
    img.disc(35, 56, 2.4, CREAM_L)
    img.set(35, 55, GREEN_M)
    brazier(img, 56, 56, 0.8)
    palm_small(img, 60, 62, 16, 0.75)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_persian_fire_temple(img, w, h, variant="ritual"):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_l, blue_d = BLUE_M, BLUE_L, BLUE_D
    gold = GOLD_M
    if variant == "altar":
        # stepped plinth, glazed altar block and tall sacred flame
        blocks(img, 8, 44, 48, 14, sand_l, CREAM_L, sand_d, 7, 4, seed=2)
        blocks(img, 14, 36, 36, 10, sand_l, CREAM_L, sand_d, 7, 3, seed=4)
        img.rect(14, 34, 36, 3, sand_l)
        img.rect(14, 34, 36, 1, CREAM_L)
        img.rect(18, 37, 28, 4, blue_d)
        for k in range(5):
            img.rect(20 + k * 5, 38, 3, 2, gold)
        # back wall arch with glazed tiles
        blocks(img, 22, 16, 20, 21, sand_l, CREAM_L, sand_d, 6, 4, seed=6)
        img.poly([(23, 18), (32, 10), (41, 18)], blue)
        img.line(23, 18, 32, 10, gold, 1)
        img.line(32, 10, 41, 18, gold, 1)
        img.disc(32, 18, 2.6, gold)
        img.disc(32, 18, 1.4, CREAM_L)
        # altar bowl and flame
        img.rect(26, 42, 12, 5, BRONZE_D)
        img.rect(27, 40, 10, 4, BRONZE_M)
        img.rect(28, 39, 8, 2, GOLD_M)
        flame_art(img, 32, 40, 18, 10)
        for k in range(4):
            img.set(28 + k * 3, 28 - (k % 2) * 3, GOLD_L)
        banner_pole(img, 8, 44, 22, blue, gold)
        banner_pole(img, 56, 44, 22, blue, gold)
        brazier(img, 12, 56, 0.8)
        brazier(img, 52, 56, 0.8)
    elif variant == "sanctuary":
        # domed sanctuary with colonnade and huge eternal flame
        blocks(img, 8, 40, 48, 20, sand_l, CREAM_L, sand_d, 7, 4, seed=3)
        img.rect(6, 38, 52, 4, sand_l)
        img.rect(6, 38, 52, 1, CREAM_L)
        for k in range(5):
            column(img, 10 + k * 10, 30, 5, 28, sand_l, CREAM_L, sand_d, "persian", accent=gold)
        img.rect(8, 24, 48, 7, blue_d)
        img.rect(8, 24, 48, 2, blue_l)
        for k in range(8):
            img.rect(10 + k * 6, 26, 3, 2, gold)
        # central golden dome
        img.ellipse(32, 24, 12, 11, GOLD_D)
        img.ellipse(31, 22, 10, 8.5, GOLD_M)
        img.ellipse(28, 19, 4, 3, GOLD_L)
        img.rect(31, 8, 2, 5, GOLD_M)
        img.disc(32, 7, 1.8, GOLD_L)
        # great central fire in portico
        img.rect(20, 36, 24, 16, rgba("#2c1d12"))
        img.rect(24, 39, 16, 13, BRONZE_D)
        img.rect(26, 38, 12, 4, BRONZE_M)
        flame_art(img, 32, 40, 22, 12)
        # stairs and braziers
        for i in range(4):
            img.rect(10 - i * 2, 54 + i * 2, 44 + i * 4, 2, CREAM_M if i % 2 == 0 else sand_l)
        brazier(img, 9, 51, 0.9)
        brazier(img, 55, 51, 0.9)
        banner_pole(img, 6, 44, 24, blue, gold)
        banner_pole(img, 57, 44, 24, blue, gold)
    else:
        # grand ritual hall with four-column iwan and central fire
        blocks(img, 6, 22, 52, 32, sand_l, CREAM_L, sand_d, 7, 4, seed=5)
        img.rect(4, 18, 56, 5, sand_l)
        img.rect(4, 18, 56, 1, CREAM_L)
        for tx in range(6, 58, 8):
            img.rect(tx, 14, 5, 4, sand)
        img.rect(6, 25, 52, 4, blue)
        for k in range(8):
            img.set(9 + k * 6, 27, gold)
        img.rect(12, 34, 40, 20, rgba("#2a1b11"))
        for colx in (10, 24, 36, 50):
            column(img, colx, 32, 5, 25, sand_l, CREAM_L, sand_d, "persian", accent=gold)
        img.rect(24, 40, 16, 12, BRONZE_D)
        img.rect(26, 38, 12, 3, GOLD_M)
        flame_art(img, 32, 40, 18, 10)
        # dome/tower above center
        img.rect(26, 6, 12, 9, blue_d)
        img.ellipse(32, 8, 6, 4, blue)
        img.set(32, 4, GOLD_L)
        img.ellipse(32, 4, 1.4, 1.4, GOLD_M)
        banner(img, 8, 30, 4, 11, blue, gold, "sun")
        banner(img, 52, 30, 4, 11, blue, gold, "sun")
        for k in range(3):
            img.rect(14 + k * 16, 52, 8, 3, CREAM_M if k % 2 else sand_l)
        brazier(img, 32, 57, 0.9)
        smoke_wisp(img, 32, 17, 1.6, 80)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_egyptian_temple(img, w, h):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, blue_d, gold = BLUE_M, BLUE_D, GOLD_M
    # twin pylons
    for px, pw in ((6, 19), (39, 19)):
        for row_i in range(32):
            yy = 54 - row_i
            t = row_i / 31.0
            inset = int(round((1.0 - t) * 3.0))
            x0 = px + inset
            x1 = px + pw - inset
            col = sand_l if row_i % 5 else sand
            img.line(x0, yy, x1, yy, col)
        blocks(img, px + 2, 26, pw - 4, 24, sand_l, CREAM_L, sand_d, 5, 4, seed=px)
        # cavetto cornice
        img.rect(px - 1, 21, pw + 2, 3, sand_l)
        img.line(px - 1, 22, px + pw, 22, gold, 1)
        img.line(px, 24, px + pw - 1, 24, blue, 1)
        # hieroglyph column
        for gy in range(30, 48, 6):
            img.set(px + 6, gy, blue_d)
            img.set(px + 7, gy + 1, gold)
            img.line(px + 10, gy + 2, px + 14, gy + 2, blue)
        for fx in (px + 4, px + pw - 6):
            img.rect(fx, 12, 2, 10, WOOD_D)
            img.poly([(fx + 2, 13), (fx + 9, 15), (fx + 2, 18)], CREAM_M if px < 20 else BLUE_M)
            img.set(fx + 2, 13, GOLD_L)
    # central chapel gateway
    blocks(img, 25, 28, 14, 26, sand_l, CREAM_L, sand_d, 5, 4, seed=9)
    img.rect(24, 26, 16, 3, gold)
    img.rect(24, 26, 16, 1, CREAM_L)
    img.rect(26, 29, 12, 2, blue)
    # winged sun disk
    img.disc(32, 23, 3.2, gold)
    img.disc(32, 23, 2.0, CREAM_L)
    for k in range(1, 8):
        img.set(32 - k, 23 - k // 3, gold)
        img.set(32 + k, 23 - k // 3, gold)
    arch_door(img, 32, 54, 9, 17, WOOD_M, WOOD_D, gold, sand_d, blue_d, False, emblem="ankh")
    # steps, sphinx, palms, lotus
    for i in range(3):
        img.rect(22 - i * 2, 54 + i * 2, 20 + i * 4, 2, CREAM_M if i % 2 == 0 else sand_l)
    for sx, flip in ((17, 1), (38, -1)):
        img.ellipse(sx + 4, 55, 5, 2.4, sand_l)
        img.disc(sx + (6 if flip > 0 else 2), 51, 2.2, gold)
        img.rect(sx + (3 if flip > 0 else 0), 49, 5, 2, blue_d)
        img.set(sx + (6 if flip > 0 else 2), 51, BLACK)
    palm_small(img, 6, 59, 16, 0.75)
    palm_small(img, 58, 60, 17, 0.75)
    img.ellipse(32, 61, 12, 1.6, WATER_M)
    for k in range(3):
        img.set(26 + k * 5, 60, GREEN_L)
        img.set(27 + k * 5, 59, rgba("#f7a8c4"))
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


def paint_greek_oracle(img, w, h):
    ground_patch(img, w, h, "grass")
    # stone terrace and circular tholos
    img.ellipse(32, 56, 25, 5, STONE_M)
    img.ellipse(32, 55, 23, 4, STONE_L)
    blocks(img, 20, 52, 24, 4, STONE_M, STONE_L, STONE_D, 6, 2, seed=3)
    # columns ring
    for cx in (14, 21, 43, 50):
        column(img, cx, 34, 5, 22, CREAM_M, CREAM_L, STONE_D, "greek")
    # cella / back wall
    blocks(img, 19, 34, 26, 20, CREAM_M, CREAM_L, STONE_D, 6, 4, seed=2)
    arch_door(img, 32, 53, 10, 16, WOOD_D, WOOD_XD, STONE_L, STONE_D, GOLD_D, True)
    # colonnade front
    for cx in (27, 35):
        column(img, cx, 34, 5, 22, CREAM_M, CREAM_L, STONE_D, "greek")
    # entablature + conical tiled roof
    img.rect(12, 30, 40, 5, CREAM_M)
    img.rect(12, 30, 40, 1, CREAM_L)
    img.rect(13, 33, 38, 2, BLUE_M)
    for k in range(9):
        img.set(15 + k * 4, 34, GOLD_M)
    tiled_roof(img, [(8, 31), (32, 12), (56, 31)], RED_M, RED_L, RED_D, 5, 3)
    img.line(32, 12, 32, 30, RED_D, 1)
    img.disc(32, 9, 2.4, GOLD_M)
    img.set(32, 8, GOLD_L)
    # prophetic tripod and rising vapours in front of the door
    img.rect(29, 45, 6, 10, BRONZE_D)
    img.rect(30, 43, 4, 3, BRONZE_M)
    img.disc(32, 42, 2.6, GOLD_M)
    flame_art(img, 32, 42, 11, 7)
    for k in range(5):
        px = 26 + k * 3 + int(math.sin(k * 1.2) * 1.5)
        py = 36 - k * 3
        blend_disc(img, px, py, 2.2, (140, 210, 230, 56))
        img.set(px, py, CYAN_L)
    # olive tree and laurel
    olive_tree(img, 9, 56, 0.95)
    olive_tree(img, 56, 57, 0.85, GREEN_M, GREEN_L, GREEN_D)
    # stone tripod tablets / steps
    for k in range(3):
        img.rect(14 + k * 14, 57, 7, 3, STONE_L if k % 2 == 0 else STONE_M)
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def paint_greek_forge(img, w, h):
    ground_patch(img, w, h, "cobble")
    # stone forge workshop with tiled roof and tall chimney
    blocks(img, 6, 26, 42, 30, STONE_M, STONE_L, STONE_D, 7, 4, seed=4)
    img.rect(6, 54, 42, 3, STONE_D)
    tiled_roof(img, [(3, 28), (10, 12), (45, 12), (52, 28)], RED_M, RED_L, RED_D, 5, 3)
    img.rect(38, 2, 10, 22, STONE_D)
    blocks(img, 38, 4, 10, 18, STONE_D, STONE_M, STONE_XD, 5, 4, seed=6)
    img.rect(36, 2, 14, 3, STONE_L)
    smoke_wisp(img, 43, 0, 1.5, 72)
    # open forge bay with glowing furnace
    img.rect(10, 36, 24, 20, rgba("#261b12"))
    img.rect(13, 43, 15, 12, rgba("#b5431f"))
    img.rect(15, 45, 11, 8, rgba("#ff9f1c"))
    img.rect(17, 47, 7, 5, GOLD_L)
    img.rect(18, 48, 4, 3, CREAM_L)
    img.rect(10, 34, 26, 3, STONE_L)
    img.rect(38, 30, 4, 26, CREAM_M)
    # chimney hood over forge
    img.poly([(10, 35), (14, 29), (30, 29), (34, 35)], STONE_D)
    img.line(14, 29, 30, 29, STONE_M, 1)
    # anvil on block, hammer, tools
    img.rect(40, 50, 12, 6, STONE_D)
    img.rect(41, 49, 10, 2, IRON_D)
    img.poly([(40, 46), (51, 46), (53, 48), (49, 48), (49, 50), (43, 50), (43, 48), (40, 48)], IRON_D)
    img.line(41, 46, 51, 46, STEEL_M, 1)
    img.line(44, 44, 50, 40, WOOD_M, 2)
    img.rect(49, 38, 4, 3, STEEL_M)
    # sparks and glow
    for k in range(6):
        sx = 16 + (k * 7) % 16
        sy = 34 - (k * 5) % 14
        img.set(sx, sy, GOLD_L if k % 2 == 0 else rgba("#ffb347"))
    blend_disc(img, 22, 46, 13, rgba("#ff9f1c", 35))
    weapon_rack(img, 56, 44, 8, 15, 3, RED_M, GOLD_M)
    banner(img, 8, 30, 4, 10, RED_M, GOLD_M, "lambda")
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def paint_persian_foundry(img, w, h):
    ground_patch(img, w, h, "sand")
    sand, sand_l, sand_d = SAND_M, SAND_L, SAND_D
    blue, gold = BLUE_M, GOLD_M
    # three domed kilns / foundry ovens
    for k, (cx, r) in enumerate(((18, 10), (34, 12), (49, 10))):
        img.rect(cx - r, 34, r * 2, 22, sand_d)
        img.ellipse(cx, 33, r, r * 0.85, sand)
        img.ellipse(cx - r // 3, 29, r // 2, r * 0.38, sand_l)
        img.rect(cx - r, 53, r * 2, 3, sand_d)
        # arched glowing mouth
        img.rect(cx - 4, 43, 8, 10, rgba("#3a1d10"))
        img.disc(cx, 43, 4, rgba("#3a1d10"))
        img.rect(cx - 3, 44, 6, 8, rgba("#c9541f"))
        img.rect(cx - 2, 46, 4, 5, rgba("#ff9f1c"))
        img.rect(cx - 1, 48, 2, 2, CREAM_L)
        blend_disc(img, cx, 49, 9, rgba("#ff9f1c", 38))
        # chimney and smoke
        img.rect(cx + r - 5, 14 + k * 2, 4, 14, sand_d)
        img.rect(cx + r - 6, 13 + k * 2, 6, 2, sand)
        smoke_wisp(img, cx + r - 3, 11 + k * 2, 1.3, 78)
    # blue glazed base band
    for sx in (8, 23, 39, 54):
        img.rect(sx, 55, 5, 3, blue)
        img.set(sx + 2, 56, gold)
    # crucibles, ingots, tools, bellows
    for k in range(3):
        img.rect(6 + k * 4, 57, 3, 2, GOLD_M)
        img.set(6 + k * 4, 57, GOLD_L)
    img.rect(42, 58, 10, 3, STONE_D)
    img.rect(43, 57, 8, 2, IRON_D)
    img.line(13, 55, 20, 58, WOOD_M, 2)
    img.rect(20, 56, 5, 4, WOOD_D)
    banner_pole(img, 6, 36, 24, blue, gold)
    palm_small(img, 59, 60, 15, 0.65)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


# ---------------------------------------------------------------------------
# 32x32 tile buildings: mines, walls, gates, traps, obelisk
# ---------------------------------------------------------------------------
def paint_gold_mine_greek(img):
    img.ellipse(16, 27, 13, 4.0, (0, 0, 0, 64))
    # rocky outcrop
    img.poly([(2, 27), (5, 16), (11, 11), (19, 9), (26, 15), (30, 27)], ROCK_A)
    img.poly([(5, 16), (11, 11), (19, 9), (22, 14), (14, 18), (7, 22)], ROCK_B)
    img.poly([(19, 9), (26, 15), (30, 27), (22, 27)], ROCK_C)
    img.line(6, 16, 11, 12, STONE_L, 1)
    img.line(12, 12, 18, 10, STONE_M, 1)
    # timber-framed mine entrance
    img.rect(9, 18, 14, 9, rgba("#1d1712"))
    img.disc(16, 18, 7, rgba("#1d1712"))
    img.rect(7, 18, 3, 9, WOOD_M)
    img.rect(22, 18, 3, 9, WOOD_D)
    img.rect(6, 16, 20, 3, WOOD_L)
    img.rect(6, 16, 20, 1, WOOD_L)
    img.line(7, 18, 7, 26, WOOD_L, 1)
    img.line(22, 18, 22, 26, WOOD_XD, 1)
    img.set(9, 19, GOLD_L)
    # gold veins and nuggets
    for gx, gy, c in ((6, 23, GOLD_M), (9, 25, GOLD_L), (25, 21, GOLD_M), (27, 25, GOLD_L),
                      (4, 19, GOLD_D), (20, 23, GOLD_M), (15, 25, GOLD_D)):
        img.set(gx, gy, c)
        if c != GOLD_L:
            img.set(gx + 1, gy, GOLD_L)
    # lantern and rail/cart
    img.rect(4, 12, 2, 5, WOOD_D)
    img.rect(3, 12, 4, 3, rgba("#ffd166"))
    img.set(4, 13, CREAM_L)
    img.line(12, 28, 26, 28, IRON_D, 1)
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def paint_gold_refinery_persian(img):
    img.ellipse(16, 27, 13, 4.0, (0, 0, 0, 64))
    # mudbrick refinery with furnace + chimney
    blocks(img, 5, 15, 22, 12, SAND_M, SAND_L, SAND_D, 6, 4, seed=2)
    img.rect(4, 13, 24, 3, SAND_L)
    img.rect(4, 13, 24, 1, CREAM_L)
    img.rect(5, 17, 22, 2, BLUE_M)
    for k in range(4):
        img.set(8 + k * 5, 17, GOLD_M)
    img.rect(20, 3, 6, 11, SAND_D)
    blocks(img, 20, 4, 6, 10, SAND_D, SAND_M, SAND_XD, 4, 3, seed=4)
    img.rect(19, 2, 8, 2, SAND_L)
    smoke_wisp(img, 23, 0, 1.1, 75)
    # furnace mouth glowing
    img.rect(10, 20, 7, 8, rgba("#3a1d10"))
    img.disc(13, 20, 3.5, rgba("#3a1d10"))
    img.rect(11, 21, 5, 6, rgba("#ff9f1c"))
    img.rect(12, 22, 3, 4, GOLD_L)
    blend_disc(img, 13, 23, 6, rgba("#ff9f1c", 35))
    # gold pouring pot / ingots and trough
    img.rect(19, 22, 7, 5, BRONZE_D)
    img.ellipse(22, 21, 4, 2.2, BRONZE_M)
    img.ellipse(22, 20, 3, 1.3, GOLD_L)
    for k in range(3):
        img.rect(5 + k * 3, 26 - (k % 2), 3, 2, GOLD_M)
        img.set(5 + k * 3, 26 - (k % 2), GOLD_L)
    img.line(15, 26, 25, 26, WATER_M, 1)
    add_outline(img, rgba("#2a1d12"), threshold=150, max_alpha=40)


def paint_gold_sieve_egyptian(img):
    img.ellipse(16, 27, 13, 4.0, (0, 0, 0, 64))
    # wooden washing table / sluice and basin
    img.poly([(3, 16), (28, 13), (30, 18), (5, 21)], WOOD_M)
    img.poly([(5, 18), (29, 15), (30, 18), (5, 21)], WATER_M)
    img.line(6, 18, 28, 15, WATER_L, 1)
    img.line(8, 19, 27, 17, CREAM_L, 1)
    for gx, gy in ((10, 17), (15, 18), (20, 16), (24, 17), (13, 20)):
        img.set(gx, gy, GOLD_L)
        img.set(gx + 1, gy, GOLD_M)
    # legs
    img.rect(5, 20, 2, 8, WOOD_D)
    img.rect(27, 18, 2, 9, WOOD_D)
    img.line(5, 24, 28, 21, WOOD_D, 1)
    # sieve tray beside
    img.poly([(8, 13), (20, 12), (22, 15), (9, 16)], SAND_M)
    img.line(9, 14, 21, 13, WOOD_L, 1)
    for k in range(5):
        img.set(10 + k * 2, 14, WOOD_D)
    # mudbrick post with blue band and basket
    img.rect(22, 5, 5, 10, SAND_L)
    img.rect(22, 8, 5, 2, BLUE_M)
    img.rect(23, 10, 3, 3, rgba("#2d2117"))
    img.rect(20, 4, 9, 2, SAND_M)
    img.ellipse(7, 25, 4, 2.6, SAND_D)
    img.ellipse(7, 23, 3, 1.4, GOLD_M)
    img.set(6, 23, GOLD_L)
    img.rect(2, 26, 28, 2, rgba("#c9b07a"))
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


def paint_faction_wall(img, faction="sparta", stone=False):
    if faction == "persia":
        cloth, gold = BLUE_M, GOLD_M
        wood, wood_l, wood_d = WOOD_M, WOOD_L, WOOD_D
        st, st_l, st_d = SAND_M, SAND_L, SAND_D
    elif faction == "egypt":
        cloth, gold = GOLD_M, BLUE_M
        wood, wood_l, wood_d = WOOD_M, WOOD_L, WOOD_D
        st, st_l, st_d = SAND_L, CREAM_L, SAND_D
    else:
        cloth, gold = RED_M, GOLD_M
        wood, wood_l, wood_d = WOOD_M, WOOD_L, WOOD_D
        st, st_l, st_d = STONE_M, STONE_L, STONE_D
    if stone:
        # ashlar wall section with crenellated top and faction tile band
        blocks(img, 0, 9, 32, 22, st, st_l, st_d, 8, 4, seed=1)
        img.rect(0, 9, 32, 2, st_l)
        img.rect(0, 30, 32, 2, st_d)
        # crenellations
        for cx in (0, 8, 16, 24):
            blocks(img, cx, 4, 8, 6, st, st_l, st_d, 4, 3, seed=cx)
            img.rect(cx, 4, 8, 1, st_l)
            img.rect(cx, 9, 8, 1, st_d)
        img.rect(0, 12, 32, 3, BLUE_D if faction != "persia" else BLUE_D)
        for k in range(5):
            img.rect(3 + k * 6, 13, 3, 1, gold if k % 2 == 0 else CREAM_L)
        # subtle painted shield / sigil
        shield_wall(img, 16, 22, 4.0, cloth, gold, "lambda" if faction == "sparta" else ("sun" if faction == "persia" else "ankh"))
        # mortar / edges so tiles join seamlessly
        img.rect(0, 4, 1, 28, shade(st_d, 0.94))
        img.rect(31, 4, 1, 28, shade(st_d, 0.94))
    else:
        # wooden palisade with sharpened tops, crossbeams and lashings
        img.rect(0, 29, 32, 3, rgba("#3a2e22"))
        for i in range(4):
            px = i * 8
            img.poly([(px, 30), (px + 1, 8), (px + 4, 3), (px + 7, 8), (px + 7, 30)], wood if i % 2 == 0 else shade(wood, 0.86))
            img.line(px + 1, 9, px + 1, 29, wood_l, 1)
            img.line(px + 6, 9, px + 6, 29, wood_d, 1)
            img.line(px + 4, 4, px + 4, 12, wood_l, 1)
            img.rect(px + 2, 18, 4, 2, gold if i % 2 == 0 else cloth)
        img.rect(0, 13, 32, 3, wood_d)
        img.rect(0, 13, 32, 1, wood_l)
        img.rect(0, 24, 32, 2, wood_d)
        for rx in range(3, 32, 8):
            img.rect(rx, 13, 2, 3, CREAM_D)
            img.rect(rx, 24, 2, 2, CREAM_D)
        img.rect(0, 29, 32, 3, rgba("#3a2e22"))
    add_outline(img, rgba("#231b14"), threshold=160, max_alpha=40)


def paint_faction_gate(img, faction="sparta"):
    if faction == "persia":
        cloth, gold, trim = BLUE_M, GOLD_M, BLUE_D
        st, st_l, st_d = SAND_M, SAND_L, SAND_D
    elif faction == "egypt":
        cloth, gold, trim = GOLD_M, BLUE_M, BLUE_D
        st, st_l, st_d = SAND_L, CREAM_L, SAND_D
    else:
        cloth, gold, trim = RED_M, GOLD_M, RED_D
        st, st_l, st_d = STONE_M, STONE_L, STONE_D
    # stone gatehouse tower blocks
    blocks(img, 0, 3, 32, 28, st, st_l, st_d, 8, 4, seed=3)
    for tx in (0, 24):
        blocks(img, tx, 0, 8, 8, st, st_l, st_d, 4, 3, seed=tx)
        img.rect(tx, 0, 8, 1, st_l)
    img.rect(0, 8, 32, 3, st_l)
    img.rect(0, 11, 32, 3, trim if faction != "egypt" else BLUE_D)
    for k in range(5):
        img.set(3 + k * 6, 12, gold)
    # double doors recessed in arch
    img.rect(6, 14, 20, 17, shade(st_d, 0.78))
    img.disc(16, 15, 10, shade(st_d, 0.78))
    arch_door(img, 16, 31, 16, 16, shade(WOOD_M, 0.9), WOOD_D, gold, st_d, trim, False)
    img.rect(14, 14, 4, 17, WOOD_XD)
    img.rect(15, 14, 2, 17, WOOD_D)
    for bx, by in ((9, 20), (22, 20)):
        img.rect(bx - 1, by, 2, 4, gold)
        img.set(bx - 1, by, GOLD_L)
    # hanging faction banner
    img.rect(13, 16, 6, 7, cloth)
    img.line(13, 16, 18, 16, gold, 1)
    if faction == "sparta":
        img.line(14, 21, 16, 17, gold, 1)
        img.line(18, 21, 16, 17, gold, 1)
    elif faction == "persia":
        img.set(16, 19, gold)
        img.line(14, 19, 18, 19, gold, 1)
    else:
        img.line(16, 17, 16, 22, gold, 1)
        img.line(14, 19, 18, 19, gold, 1)
    add_outline(img, rgba("#231b14"), threshold=150, max_alpha=40)


FORTIFICATION_KINDS = {
    "wooden_wall": ("wall", "sparta", False),
    "stone_wall": ("wall", "sparta", True),
    "gate": ("gate", "sparta", True),
    "watchtower": ("tower", "sparta", True),
    "persian_wooden_wall": ("wall", "persia", False),
    "persian_stone_wall": ("wall", "persia", True),
    "persian_gate": ("gate", "persia", True),
    "persian_watchtower": ("tower", "persia", True),
    "egyptian_wooden_wall": ("wall", "egypt", False),
    "egyptian_stone_wall": ("wall", "egypt", True),
    "egyptian_gate": ("gate", "egypt", True),
    "egyptian_watchtower": ("tower", "egypt", True),
}


def _fortification_palette(faction):
    if faction == "persia":
        return BLUE_M, GOLD_M, BLUE_D, SAND_M, SAND_L, SAND_D
    if faction == "egypt":
        return GOLD_M, BLUE_M, BLUE_D, SAND_L, CREAM_L, SAND_D
    return RED_M, GOLD_M, RED_D, STONE_M, STONE_L, STONE_D


def _stone_wall_band(img, x, y, w, h, st, st_l, st_d, crenels="top"):
    blocks(img, x, y, w, h, st, st_l, st_d, 8, 4, seed=1)
    img.rect(x, y, w, 1, st_l)
    img.rect(x, y + h - 1, w, 1, st_d)
    if crenels == "top":
        start = int(x) - (int(x) % 8)
        for cx in range(start, int(x + w), 8):
            if cx + 8 <= x or cx >= x + w:
                continue
            blocks(img, cx + 1, y - 4, 4, 4, st, st_l, st_d, 4, 2, seed=cx + 3)
            img.rect(cx + 1, y - 4, 4, 1, st_l)


def _wood_wall_band(img, x, y, w, h, horizontal=True):
    img.rect(x, y, w, h, WOOD_D)
    if horizontal:
        for px in range(int(x), int(x + w), 4):
            pw = min(3, int(x + w) - px)
            if pw <= 0:
                continue
            col = WOOD_M if (px // 4) % 2 == 0 else shade(WOOD_M, 0.86)
            img.rect(px, y, pw, h - 2, col)
            img.line(px, y, px, y + h - 3, WOOD_L, 1)
            if y >= 3:
                img.poly([(px, y), (px + pw - 1, y), (px + (pw - 1) * 0.5, y - 3)], WOOD_L if (px // 4) % 2 == 0 else WOOD_M)
        img.rect(x, y + 5, w, 2, WOOD_D)
        img.rect(x, y + 5, w, 1, WOOD_L)
        img.rect(x, y + h - 6, w, 2, WOOD_D)
        for rx in range(int(x) + 2, int(x + w), 8):
            img.rect(rx, y + 5, 2, 2, CREAM_D)
            img.rect(rx, y + h - 6, 2, 2, CREAM_D)
    else:
        for py in range(int(y), int(y + h), 4):
            ph = min(3, int(y + h) - py)
            if ph <= 0:
                continue
            col = WOOD_M if (py // 4) % 2 == 0 else shade(WOOD_M, 0.86)
            img.rect(x, py, w, ph, col)
            img.line(x, py, x + w - 1, py, WOOD_L, 1)
            img.line(x + w - 2, py, x + w - 2, py + ph - 1, WOOD_D, 1)
        img.rect(x + 2, y, 2, h, WOOD_D)
        img.rect(x + w - 4, y, 2, h, WOOD_D)
    img.rect(x, y, 1, h, WOOD_XD)
    img.rect(x + w - 1, y, 1, h, WOOD_XD)


def paint_fortification_cell(img, kind, faction="sparta", stone=True, mask=0, state=0, frame=0):
    """Draws one connection-aware wall/gate/tower cell for a 4x32 fortification sheet.

    mask bits: north=1, east=2, south=4, west=8. state 0 is gates closed / towers idle,
    state 1 is gates open / towers occupied. frame is 0..3 for small banner/torch motion.
    """
    cloth, gold, trim, st, st_l, st_d = _fortification_palette(faction)
    n = bool(mask & 1)
    e = bool(mask & 2)
    s = bool(mask & 4)
    w = bool(mask & 8)
    phase = frame / 4.0

    if kind == "wall":
        # Horizontal and vertical bands meet in a central hinge so straights, corners and T/cross
        # junctions all read as continuous masonry or palisade.
        if e or w or (not n and not s):
            x0 = 0 if w else 12
            x1 = 32 if e else 20
            if stone:
                _stone_wall_band(img, x0, 11, x1 - x0, 18, st, st_l, st_d)
            else:
                _wood_wall_band(img, x0, 10, x1 - x0, 20, True)
        if n or s:
            y0 = 0 if n else 13
            y1 = 32 if s else 21
            if stone:
                blocks(img, 10, y0, 12, y1 - y0, st, st_l, st_d, 6, 4, seed=1)
                img.rect(10, y0, 1, y1 - y0, st_l)
                img.rect(21, y0, 1, y1 - y0, st_d)
                for cy in range(0 if n else 14, 32 if s else 18, 8):
                    img.rect(8, cy + 1, 2, 4, st_d)
                    img.rect(22, cy + 1, 2, 4, st_d)
                    img.rect(9, cy, 14, 2, st_l)
            else:
                _wood_wall_band(img, 9, y0, 14, y1 - y0, False)
        # central hinge block
        if stone:
            blocks(img, 9, 9, 14, 21, st, st_l, st_d, 7, 4, seed=2)
            img.rect(9, 9, 14, 2, st_l)
            img.rect(9, 29, 14, 1, st_d)
            for cx in (10, 16, 22):
                img.rect(cx, 6, 3, 5, st_l if cx != 16 else st)
                img.rect(cx, 10, 3, 1, st_d)
            # faction tile band and small sigil on the hinge
            img.rect(11, 14, 10, 3, trim)
            for k in range(3):
                img.rect(12 + k * 3, 15, 2, 1, gold)
            emblem = "lambda" if faction == "sparta" else ("sun" if faction == "persia" else "ankh")
            shield_wall(img, 16, 23, 3.2, cloth, gold, emblem)
        else:
            img.rect(9, 9, 14, 21, WOOD_D)
            for px in range(9, 23, 4):
                img.rect(px, 9, 3, 18, WOOD_M if (px // 4) % 2 == 0 else shade(WOOD_M, 0.86))
                img.line(px, 9, px, 26, WOOD_L, 1)
            img.rect(9, 14, 14, 2, gold if faction == "sparta" else cloth)
            img.rect(9, 26, 14, 2, WOOD_XD)
        add_outline(img, rgba("#231b14"), threshold=150, max_alpha=36)
        return

    if kind == "gate":
        horizontal = e or w or not (n or s)
        # Low wall arms connect the gatehouse to its neighbouring fortifications.
        if e or w:
            x0 = 0 if w else 12
            x1 = 32 if e else 20
            _stone_wall_band(img, x0, 12, x1 - x0, 17, st, st_l, st_d)
        if n or s:
            y0 = 0 if n else 13
            y1 = 32 if s else 21
            blocks(img, 10, y0, 12, y1 - y0, st, st_l, st_d, 6, 4, seed=4)
            img.rect(10, y0, 1, y1 - y0, st_l)
            img.rect(21, y0, 1, y1 - y0, st_d)

        if horizontal:
            blocks(img, 4, 7, 24, 24, st, st_l, st_d, 8, 4, seed=3)
            blocks(img, 3, 2, 8, 8, st, st_l, st_d, 4, 3, seed=5)
            blocks(img, 21, 2, 8, 8, st, st_l, st_d, 4, 3, seed=6)
            img.rect(4, 7, 24, 2, st_l)
            img.rect(4, 10, 24, 2, trim if faction != "egypt" else BLUE_D)
            for k in range(4):
                img.set(6 + k * 6, 11, gold)
            # arched gate passage
            img.rect(8, 14, 16, 17, shade(st_d, 0.62))
            img.disc(16, 15, 8, shade(st_d, 0.62))
            if state == 1:
                # open gate: dark passage, raised portcullis and folded door leaves
                img.rect(10, 25, 12, 6, rgba("#16130f", 235))
                img.rect(10, 24, 12, 2, rgba("#2a2620", 235))
                for k in range(3):
                    img.line(11 + k * 4, 14, 11 + k * 4, 22, IRON_D, 1)
                    img.set(11 + k * 4, 22, STEEL_M)
                img.line(10, 17, 21, 17, IRON_D, 1)
                img.line(10, 20, 21, 20, IRON_D, 1)
                img.poly([(7, 15), (10, 14), (10, 30), (7, 29)], shade(WOOD_M, 0.72))
                img.poly([(25, 15), (22, 14), (22, 30), (25, 29)], shade(WOOD_M, 0.72))
                img.rect(7, 16, 2, 12, WOOD_D)
                img.rect(23, 16, 2, 12, WOOD_D)
                # warm torch glow frames above the open passage
                flick = 0.0 if frame % 2 == 0 else 0.8
                blend_disc(img, 8, 15, 2.2 + flick, rgba("#ffd166", 95))
                blend_disc(img, 24, 15, 2.2 + flick, rgba("#ffd166", 95))
                img.set(8, 14, GOLD_L)
                img.set(24, 14, GOLD_L)
            else:
                arch_door(img, 16, 31, 16, 17, shade(WOOD_M, 0.86), WOOD_D, shade(st_l, 1.02), st_d, trim, True, False)
                img.rect(14, 15, 4, 16, WOOD_XD)
                img.line(16, 15, 16, 30, WOOD_XD, 1)
                for bx in (10, 21):
                    img.rect(bx, 21, 2, 3, GOLD_M)
                    img.set(bx, 21, GOLD_L)
                img.rect(14, 23, 4, 2, gold)
        else:
            # north-south gateway: flanking towers with a passage between them
            blocks(img, 2, 4, 10, 27, st, st_l, st_d, 5, 4, seed=7)
            blocks(img, 20, 4, 10, 27, st, st_l, st_d, 5, 4, seed=8)
            blocks(img, 2, 0, 6, 6, st, st_l, st_d, 3, 3, seed=9)
            blocks(img, 24, 0, 6, 6, st, st_l, st_d, 3, 3, seed=10)
            img.rect(12, 0, 8, 32, shade(st_d, 0.62))
            img.rect(12, 4, 8, 3, st_l)
            if state == 1:
                img.rect(12, 3, 8, 26, rgba("#16130f", 235))
                for k in range(2):
                    img.line(14 + k * 4, 6, 14 + k * 4, 14, IRON_D, 1)
                    img.set(14 + k * 4, 14, STEEL_M)
                img.line(12, 10, 19, 10, IRON_D, 1)
                img.line(12, 13, 19, 13, IRON_D, 1)
                img.rect(11, 16, 2, 12, WOOD_M)
                img.rect(19, 16, 2, 12, WOOD_M)
                blend_disc(img, 13, 21, 2.4, rgba("#ffd166", 92))
                blend_disc(img, 19, 21, 2.4, rgba("#ffd166", 92))
            else:
                img.rect(13, 12, 6, 18, WOOD_M)
                for py in range(14, 29, 3):
                    img.line(13, py, 18, py, WOOD_D, 1)
                img.rect(13, 16, 6, 2, gold)
                img.rect(13, 24, 6, 2, gold)
                img.line(16, 12, 16, 29, WOOD_XD, 1)
        # top faction banner with a gentle frame wave
        bx = 14 + (1 if frame == 2 else 0)
        img.rect(bx, 5, 5, 8, cloth)
        img.line(bx, 5, bx + 4, 5, gold, 1)
        img.line(bx, 6, bx, 12, gold, 1)
        if faction == "sparta":
            img.line(bx + 1, 11, bx + 2, 7, gold, 1)
            img.line(bx + 3, 11, bx + 2, 7, gold, 1)
        elif faction == "persia":
            img.set(bx + 2, 9, gold)
            img.line(bx + 1, 9, bx + 3, 9, gold, 1)
        else:
            img.line(bx + 2, 7, bx + 2, 11, gold, 1)
            img.line(bx + 1, 9, bx + 3, 9, gold, 1)
        add_outline(img, rgba("#231b14"), threshold=145, max_alpha=36)
        return

    # Wall tower: low connection arms, a tall battlemented shaft, arrow loops, banner and brazier.
    if e or w:
        x0 = 0 if w else 8
        x1 = 32 if e else 24
        _stone_wall_band(img, x0, 19, x1 - x0, 11, st, st_l, st_d, crenels="")
    if n or s:
        y0 = 0 if n else 16
        y1 = 32 if s else 24
        blocks(img, 11, y0, 10, y1 - y0, st, st_l, st_d, 5, 4, seed=11)
        img.rect(11, y0, 1, y1 - y0, st_l)
        img.rect(20, y0, 1, y1 - y0, st_d)
    # plinth and shaft
    blocks(img, 5, 24, 22, 8, st, st_l, st_d, 6, 3, seed=12)
    blocks(img, 8, 10, 16, 16, st, st_l, st_d, 8, 4, seed=13)
    img.rect(8, 10, 2, 16, st_l)
    img.rect(22, 10, 2, 16, st_d)
    # battlements
    blocks(img, 4, 4, 24, 8, st, st_l, st_d, 6, 3, seed=14)
    img.rect(4, 4, 24, 2, st_l)
    for cx in (4, 11, 18, 25):
        blocks(img, cx, 1, 4, 5, st, st_l, st_d, 4, 2, seed=cx + 1)
        img.rect(cx, 1, 4, 1, st_l)
    img.rect(5, 9, 22, 2, trim if faction != "egypt" else BLUE_D)
    for k in range(4):
        img.set(7 + k * 5, 10, gold)
    # arrow slits and door
    for sx in (11, 20):
        img.rect(sx, 14, 2, 6, rgba("#17130f", 220))
        img.set(sx, 14, shade(st_d, 0.7))
    img.rect(14, 21, 5, 9, rgba("#2d2117"))
    img.rect(15, 23, 3, 7, WOOD_D)
    img.line(15, 23, 17, 28, WOOD_M, 1)
    img.rect(14, 21, 5, 1, GOLD_D)
    # hanging faction banner
    banner(img, 13, 12, 3, 7, cloth, gold, "lambda" if faction == "sparta" else ("sun" if faction == "persia" else "ankh"))
    if state == 1:
        # occupied tower: lit signal brazier and brighter arrow loops
        blend_disc(img, 16, 2, 4.2, rgba("#ffd166", 90))
        sway = (0, 1, 0, -1)[frame % 4]
        img.poly([(14, 4), (18, 4), (16 + sway, 0)], rgba("#ff9f1c"))
        img.line(16, 4, 16 + sway, 1, rgba("#ffe49a"), 1)
        blend_disc(img, 16 + sway, 2, 1.4, rgba("#fff3b0", 160))
        img.set(11, 15, GOLD_L)
        img.set(20, 15, GOLD_L)
    else:
        img.rect(15, 2, 3, 2, STONE_L)
    add_outline(img, rgba("#231b14"), threshold=145, max_alpha=36)


def paint_faction_watchtower(img, faction="sparta", mask=0, active=False, frame=0):
    """Draws the 32x32 static base sprite of a faction wall watchtower."""
    paint_fortification_cell(img, "tower", faction, True, mask, 1 if active else 0, frame)


def paint_faction_trap(img, faction="sparta", stone=False):
    img.ellipse(16, 25, 14, 5.0, rgba("#2c241a", 150))
    if faction == "persia":
        cloth, trim = BLUE_M, GOLD_M
        stone_a, stone_b, stone_c = SAND_D, SAND_M, SAND_XD
    elif faction == "egypt":
        cloth, trim = GOLD_M, BLUE_M
        stone_a, stone_b, stone_c = SAND_D, SAND_L, SAND_XD
    else:
        cloth, trim = RED_M, GOLD_M
        stone_a, stone_b, stone_c = ROCK_A, ROCK_B, ROCK_C
    if not stone:
        # pit with sharpened stakes and foliage cover
        img.ellipse(16, 25, 12, 4.5, rgba("#1d1712", 210))
        img.ellipse(16, 26, 14, 4.5, rgba("#6d8f45"))
        img.ellipse(16, 25, 11, 3.2, rgba("#1d1712", 235))
        for k, (sx, sh) in enumerate(((6, 15), (10, 19), (15, 22), (20, 20), (25, 16))):
            lean = (-3, -1, 0, 1, 3)[k]
            tipx = sx + lean
            img.poly([(sx - 2, 26), (sx + 2, 26), (tipx + 1, 26 - sh), (tipx, 25 - sh)], WOOD_L if k % 2 == 0 else WOOD_M)
            img.line(sx, 25, tipx, 26 - sh + 2, WOOD_D, 1)
            img.set(tipx, 25 - sh, CREAM_L)
            img.line(sx - 1, 22, sx + 1, 22, trim if k == 2 else WOOD_D, 1)
        # foliage / netting
        for gx, gy, c in ((3, 26, GREEN_M), (8, 28, GREEN_L), (23, 28, GREEN_M), (28, 25, GREEN_L), (17, 29, GREEN_D)):
            img.set(gx, gy, c)
            img.set(gx + 1, gy, GREEN_D)
        img.line(2, 24, 5, 27, cloth, 1)
        img.line(27, 24, 30, 27, cloth, 1)
    else:
        # loose boulders on a trigger trench with bronze/stone shards
        for cx, cy, r, col in ((9, 22, 5.2, stone_a), (17, 20, 5.8, stone_b), (24, 23, 5.0, stone_a),
                               (13, 26, 3.6, stone_c), (21, 26, 3.8, stone_c)):
            img.disc(cx, cy, r, col)
            disc_px(img, cx - 1, cy - 1, r * 0.6, shade(col, 1.18), condition=lambda x, y: True)
            img.line(cx - r * 0.6, cy + r * 0.5, cx + r * 0.5, cy + r * 0.6, shade(col, 0.68), 1)
        img.line(5, 18, 27, 28, WOOD_D, 1)
        img.line(27, 17, 6, 28, WOOD_D, 1)
        img.rect(14, 28, 4, 2, cloth)
        img.set(15, 28, trim)
        img.ellipse(16, 29, 12, 2.4, rgba("#3a2e22", 110))
    add_outline(img, rgba("#231b14"), threshold=150, max_alpha=40)


def paint_egyptian_obelisk(img):
    img.ellipse(16, 29, 12, 3.2, (0, 0, 0, 64))
    # stepped sandstone base
    blocks(img, 7, 24, 18, 6, SAND_M, SAND_L, SAND_D, 6, 3, seed=3)
    img.rect(9, 22, 14, 2, SAND_L)
    img.rect(9, 22, 14, 1, CREAM_L)
    # tapering shaft
    img.poly([(14, 22), (18, 22), (17, 6), (15, 6)], SAND_L)
    img.poly([(18, 22), (19, 22), (17, 6), (17, 6)], SAND_D)
    img.line(14, 22, 15, 6, CREAM_L, 1)
    img.line(17, 22, 17, 6, SAND_D, 1)
    # gold pyramidion
    img.poly([(15, 6), (16, 1), (18, 6)], GOLD_M)
    img.line(16, 2, 16, 6, GOLD_L, 1)
    img.line(15, 6, 16, 2, GOLD_L, 1)
    # hieroglyph bands
    for gy in range(9, 21, 4):
        img.rect(15, gy, 2, 2, BLUE_D)
        img.set(15, gy, GOLD_M)
        img.set(16, gy + 1, GOLD_D)
    # small lotus / sand at base
    for k in range(4):
        img.set(5 + k * 7, 28 - (k % 2), GREEN_M)
        img.set(6 + k * 7, 29, GREEN_D)
    add_outline(img, rgba("#3a2817"), threshold=150, max_alpha=40)


# ---------------------------------------------------------------------------
# World props (larger readable trees, ore, game, rubble, corpse, construction)
# ---------------------------------------------------------------------------
def draw_tree(img):
    """Lush olive / laurel tree (48x56), base at y=44."""
    img.ellipse(24, 44, 16, 4.0, (0, 0, 0, 72))
    layer = Img(48, 56)
    # gnarled trunk with roots and branches
    layer.poly([(20, 44), (22, 34), (21, 27), (24, 24), (27, 28), (27, 35), (29, 44)], WOOD_M)
    layer.poly([(22, 44), (23, 35), (22, 28), (24, 26), (25, 34), (27, 44)], WOOD_L)
    layer.poly([(26, 44), (27, 35), (28, 28), (29, 43)], WOOD_D)
    layer.line(20, 43, 16, 45, WOOD_D, 1)
    layer.line(29, 43, 33, 45, WOOD_D, 1)
    layer.line(23, 36, 24, 29, WOOD_D, 1)
    layer.line(25, 37, 26, 31, WOOD_XD, 1)
    layer.disc(24, 33, 1.4, WOOD_XD)
    # spreading branches
    layer.line(22, 27, 12, 19, WOOD_D, 2)
    layer.line(27, 27, 37, 18, WOOD_M, 2)
    layer.line(24, 24, 24, 14, WOOD_M, 2)
    # canopy clusters in three tones
    clusters = [
        (24, 14, 9), (15, 18, 7), (33, 18, 7), (19, 10, 6), (30, 10, 6), (24, 7, 6),
        (11, 24, 5), (37, 24, 5), (15, 28, 4), (33, 28, 4), (24, 20, 8),
    ]
    for cx, cy, r in clusters:
        layer.disc(cx, cy, r, GREEN_D)
    for cx, cy, r in clusters:
        layer.disc(cx - 0.8, cy - 0.8, max(1.0, r - 2.0), GREEN_M)
    highlight = [(20, 9, 4.6), (28, 9, 3.8), (15, 16, 4), (24, 15, 5.4), (33, 17, 3.4), (10, 23, 2.4), (29, 23, 3)]
    for cx, cy, r in highlight:
        layer.disc(cx, cy, r, GREEN_L)
    light = [(19, 7, 2.0), (26, 6, 1.8), (14, 15, 2.0), (24, 12, 2.6), (32, 15, 1.6), (11, 22, 1.4)]
    for cx, cy, r in light:
        layer.disc(cx, cy, r, rgba("#9fd16a"))
    for k in range(14):
        ang = k * 0.86
        lx = int(round(24 + math.cos(ang) * (13 + (k % 3) * 2)))
        ly = int(round(17 + math.sin(ang) * (10 + (k % 2) * 2)))
        layer.set(lx, ly, GREEN_L if k % 2 else GREEN_D)
    for ox, oy in ((16, 11), (30, 17), (21, 20), (35, 22), (12, 20)):
        layer.set(ox, oy, GOLD_M)
        layer.set(ox, oy - 1, GOLD_L)
    add_outline(layer, rgba("#16210f"), threshold=150)
    composite(img, layer)


def draw_gold_deposit(img):
    """Gold ore outcrop (48x40), base y=36."""
    img.ellipse(24, 36, 18, 4.2, (0, 0, 0, 66))
    layer = Img(48, 40)
    # layered boulders
    rocks = [
        (16, 27, 10, 8, ROCK_A), (29, 26, 11, 9, ROCK_B), (23, 20, 9, 7, ROCK_A),
        (37, 29, 7, 5, ROCK_C), (9, 30, 6, 4, ROCK_C), (23, 30, 12, 5, ROCK_C),
    ]
    for cx, cy, rx, ry, col in rocks:
        layer.ellipse(cx, cy, rx, ry, col)
        disc_px(layer, cx - rx * 0.3, cy - ry * 0.3, min(rx, ry) * 0.55, shade(col, 1.2))
    layer.poly([(7, 32), (12, 20), (19, 15), (24, 19), (17, 27), (10, 33)], ROCK_B)
    layer.poly([(24, 19), (32, 14), (40, 22), (42, 31), (28, 27)], ROCK_A)
    layer.line(14, 19, 21, 23, STONE_L, 1)
    layer.line(30, 17, 37, 23, STONE_M, 1)
    layer.line(11, 28, 16, 32, ROCK_C, 1)
    # golden veins and nuggets
    veins = [
        [(13, 24), (16, 22), (19, 24), (22, 22), (25, 24)],
        [(29, 21), (32, 23), (35, 21), (38, 24)],
        [(18, 31), (21, 29), (24, 31), (27, 29)],
    ]
    for vein in veins:
        for i in range(len(vein) - 1):
            layer.line(vein[i][0], vein[i][1], vein[i + 1][0], vein[i + 1][1], GOLD_D, 2)
            layer.line(vein[i][0], vein[i][1] - 1, vein[i + 1][0], vein[i + 1][1] - 1, GOLD_M, 1)
    for gx, gy, r in ((15, 23, 2.0), (22, 23, 1.8), (31, 22, 2.2), (36, 22, 1.7), (21, 30, 1.8), (27, 30, 1.6), (41, 27, 1.4)):
        layer.disc(gx, gy, r, GOLD_M)
        layer.disc(gx - 0.5, gy - 0.5, r * 0.55, GOLD_L)
        layer.set(gx + 1, gy + 1, GOLD_D)
    for sx, sy in ((12, 20), (33, 18), (18, 28), (39, 25), (25, 17)):
        layer.set(sx, sy, CREAM_L)
    # pebbles and grass tufts
    for k in range(5):
        layer.ellipse(5 + k * 9, 35 - (k % 2), 2.0, 1.2, STONE_D)
    for gx in (4, 12, 39, 44):
        layer.line(gx, 36, gx + 1, 32, GREEN_D, 1)
        layer.set(gx + 1, 31, GREEN_L)
    add_outline(layer, rgba("#1e1a15"), threshold=150)
    composite(img, layer)


def draw_hunt_animal(img):
    """Wild ibex / deer (48x40), base y=36."""
    img.ellipse(24, 36, 16, 3.4, (0, 0, 0, 64))
    layer = Img(48, 40)
    coat = rgba("#9a6b41")
    lit = rgba("#c29563")
    dark = rgba("#6c4729")
    belly = rgba("#e0c39d")
    # tail
    layer.line(11, 22, 7, 19, dark, 2)
    layer.set(6, 18, coat)
    # far legs
    for lx, fx in ((15, 14), (30, 32)):
        layer.line(lx, 24, fx, 35, dark, 2)
        layer.rect(fx - 1, 34, 3, 2, WOOD_XD)
    # body
    for y in range(18, 28):
        for x in range(10, 35):
            dx = (x - 22.5) / 12.0
            dy = (y - 22.5) / 4.8
            if dx * dx + dy * dy <= 1.0:
                c = coat
                if y <= 20:
                    c = lit
                elif y >= 25:
                    c = belly
                layer.set(x, y, c)
    disc_px(layer, 16, 20, 4.5, lit, condition=lambda x, y: y <= 21)
    disc_px(layer, 29, 21, 4.0, lit, condition=lambda x, y: y <= 22)
    # spots along flank
    for sx, sy in ((18, 21), (22, 20), (26, 21), (20, 24), (25, 23)):
        layer.set(sx, sy, CREAM_L)
    # near legs
    for lx, fx in ((17, 16), (31, 33)):
        layer.rect(lx, 24, 3, 8, coat)
        layer.rect(lx + (1 if fx > lx else -1), 31, 2, 5, dark)
        layer.rect(fx - 1, 35, 4, 2, WOOD_XD)
        layer.set(lx, 25, lit)
    # neck rising to head
    layer.poly([(30, 21), (36, 19), (41, 13), (44, 14), (42, 20), (37, 25), (31, 26)], coat)
    layer.poly([(32, 20), (36, 18), (40, 13), (42, 14), (40, 19), (36, 23), (32, 24)], lit)
    layer.line(35, 24, 42, 17, belly, 2)
    # head and muzzle
    layer.poly([(40, 11), (45, 11), (48, 14), (47, 17), (43, 17), (40, 15)], coat)
    layer.poly([(41, 11), (45, 12), (47, 14), (44, 14), (41, 14)], lit)
    layer.set(44, 13, BLACK)
    layer.set(44, 13, CREAM_L)
    layer.set(47, 15, dark)
    layer.line(45, 17, 47, 17, dark, 1)
    # ear
    layer.poly([(39, 10), (40, 6), (42, 11)], coat)
    layer.set(40, 8, rgba("#d9a69a"))
    # swept horns / antlers
    for k in range(9):
        t = k / 8.0
        hx = 42 + math.sin(t * 2.4) * 2.0 - t * 1.0
        hy = 9 - t * 10 - (t ** 2) * 2
        layer.rect(int(round(hx)), int(round(hy)), 2, 2, SAND_L if k < 6 else CREAM_L)
        if k in (3, 5, 7):
            layer.set(int(round(hx)) + 2, int(round(hy)) - 1, SAND_L)
            layer.set(int(round(hx)) + 1, int(round(hy)) - 2, CREAM_L)
    layer.set(43, 1, CREAM_L)
    # grass patch
    for gx in (6, 20, 38, 44):
        layer.line(gx, 36, gx + 1, 32, GREEN_D, 1)
        layer.set(gx + 1, 31, GREEN_L)
    layer.line(24, 37, 34, 37, GREEN_D, 1)
    add_outline(layer, rgba("#1f1913"), threshold=150)
    composite(img, layer)


def draw_rubble(img):
    """Destroyed building rubble (32x32)."""
    img.ellipse(16, 26, 14, 4.5, (0, 0, 0, 66))
    layer = Img(32, 32)
    # dirt and ash
    layer.ellipse(16, 25, 13, 4.2, rgba("#5f5648", 180))
    layer.ellipse(14, 24, 9, 2.6, rgba("#7a7060", 150))
    # broken ashlar blocks
    for x, y, w, h, col in ((4, 20, 7, 5, STONE_M), (11, 17, 8, 6, STONE_L), (19, 21, 7, 5, STONE_M),
                            (8, 24, 6, 4, STONE_D), (22, 25, 6, 4, STONE_D), (15, 24, 7, 4, STONE_M)):
        layer.rect(x, y, w, h, col)
        layer.line(x, y, x + w - 1, y, shade(col, 1.15), 1)
        layer.line(x, y + h - 1, x + w - 1, y + h - 1, shade(col, 0.7), 1)
        layer.line(x + w // 2, y, x + w // 2 - 1 + (x % 2), y + h - 1, shade(col, 0.82), 1)
    # charred beams
    layer.line(5, 17, 19, 27, WOOD_XD, 3)
    layer.line(5, 16, 19, 26, WOOD_D, 1)
    layer.line(26, 15, 13, 28, WOOD_XD, 2)
    layer.line(27, 15, 14, 28, WOOD_D, 1)
    # rubble chips, dust and embers
    for x, y, c in ((3, 24, STONE_D), (20, 15, STONE_M), (28, 19, STONE_D), (11, 13, STONE_M),
                    (25, 28, STONE_D), (7, 28, STONE_D)):
        layer.set(x, y, c)
    for ex, ey in ((18, 29), (9, 22), (23, 18)):
        layer.set(ex, ey, rgba("#ff9f1c"))
        layer.set(ex + 1, ey, rgba("#ffd166"))
    blend_disc(layer, 18, 29, 4, rgba("#ff9f1c", 40))
    for k in range(4):
        blend_disc(layer, 8 + k * 5, 10 + (k % 2) * 2, 2.4, (200, 195, 185, 30))
    add_outline(layer, rgba("#1f1913"), threshold=150)
    composite(img, layer)


def draw_corpse(img):
    """Fallen hoplite with dropped shield and spear (32x32)."""
    img.ellipse(16, 23, 14, 4.0, (0, 0, 0, 62))
    layer = Img(32, 32)
    # dark earth / dust patch
    layer.ellipse(16, 23, 12, 3.4, rgba("#5c4a36", 120))
    # legs / sandals
    layer.poly([(4, 22), (11, 19), (13, 22), (8, 25), (4, 24)], CREAM_M)
    layer.line(4, 23, 2, 25, WOOD_D, 2)
    # tunic & red cloak
    layer.poly([(10, 18), (21, 16), (25, 21), (21, 25), (12, 24), (8, 22)], RED_D)
    layer.poly([(12, 17), (22, 17), (24, 20), (16, 21), (11, 20)], RED_M)
    layer.line(11, 21, 23, 22, GOLD_D, 1)
    # arm and head
    layer.line(19, 24, 24, 26, SKIN_M, 2)
    layer.disc(24, 20, 3.4, SKIN_M)
    # bronze helmet with crest tumbled beside head
    layer.disc(24, 19, 3.8, BRONZE_M)
    layer.disc(23, 18, 2.0, BRONZE_L)
    layer.rect(20, 18, 6, 2, BRONZE_D)
    layer.line(25, 18, 28, 16, RED_L, 2)
    layer.line(26, 17, 29, 15, RED_M, 1)
    # round shield on the ground left/up
    layer.disc(8, 16, 5.6, BRONZE_D)
    layer.disc(8, 16, 4.2, RED_M)
    layer.line(6, 18, 8, 14, GOLD_M, 1)
    layer.line(10, 18, 8, 14, GOLD_M, 1)
    layer.set(6, 14, GOLD_L)
    # spear and torn helmet plume
    layer.line(3, 27, 28, 13, WOOD_M, 2)
    layer.line(4, 27, 28, 14, WOOD_D, 1)
    layer.poly([(28, 11), (31, 13), (28, 15)], STEEL_L)
    layer.set(27, 12, CREAM_L)
    for bx, by in ((14, 27), (18, 28), (11, 15)):
        blend_px(layer, bx, by, rgba("#5b1b17", 150))
    add_outline(layer, rgba("#1f1913"), threshold=150)
    composite(img, layer)


def draw_construction(img):
    """Construction site with scaffold, stone pile, tools, tarp and lantern (64x64)."""
    img.ellipse(32, 57, 29, 6.0, (0, 0, 0, 58))
    layer = Img(64, 64)
    # packed earth / foundation plot with irregular edges
    layer.ellipse(32, 56, 27, 6.5, rgba("#8b7652", 220))
    layer.ellipse(32, 55, 24, 5.0, rgba("#a38c62", 230))
    for k in range(26):
        px = int(32 + math.cos(k * 1.37) * (10 + (k * 7) % 14))
        py = int(55 + math.sin(k * 0.9) * 4)
        layer.set(px, py, SAND_M if k % 2 else SAND_D)
    # stone foundation outline
    for k in range(5):
        bx = 8 + k * 10
        layer.rect(bx, 52 - (k % 2), 9, 4, STONE_M)
        layer.line(bx, 52 - (k % 2), bx + 8, 52 - (k % 2), STONE_L, 1)
        layer.line(bx, 55 - (k % 2), bx + 8, 55 - (k % 2), STONE_D, 1)
    # main scaffold posts, beams, braces
    for px in (10, 38, 48):
        layer.rect(px, 16, 4, 38, WOOD_M)
        layer.line(px, 16, px, 52, WOOD_L, 1)
        layer.line(px + 3, 16, px + 3, 52, WOOD_D, 1)
        layer.rect(px - 1, 52, 6, 3, WOOD_XD)
    layer.rect(8, 15, 44, 4, WOOD_L)
    layer.rect(8, 15, 44, 1, shade(WOOD_L, 1.1))
    layer.rect(8, 19, 44, 1, WOOD_D)
    layer.rect(9, 32, 42, 3, WOOD_M)
    layer.rect(9, 32, 42, 1, WOOD_L)
    layer.line(10, 50, 38, 22, WOOD_D, 2)
    layer.line(48, 50, 14, 30, WOOD_D, 2)
    # rope lashings
    for rx, ry in ((12, 16), (40, 16), (50, 16), (12, 32), (40, 32), (50, 32)):
        layer.rect(rx - 1, ry, 6, 2, CREAM_D)
        layer.set(rx, ry, CREAM_L)
    # upper platform planks and railing
    planks(layer, 13, 26, 32, 4, WOOD_M, WOOD_L, WOOD_D, 4, True)
    for px in range(14, 46, 8):
        layer.rect(px, 20, 2, 7, WOOD_D)
    layer.line(13, 22, 44, 22, WOOD_L, 1)
    # ladder leaning on scaffold
    layer.line(53, 54, 42, 14, WOOD_L, 2)
    layer.line(58, 54, 47, 14, WOOD_M, 2)
    for k in range(7):
        yy = 20 + k * 5
        xx = 53 - (54 - yy) * 11 // 40
        layer.line(xx - 2, yy, xx + 3, yy, WOOD_D, 1)
    # red tarp / banner draped over top beam
    layer.poly([(14, 13), (30, 13), (33, 25), (27, 22), (23, 27), (18, 22), (15, 24)], RED_M)
    layer.line(14, 13, 30, 13, GOLD_M, 1)
    layer.line(16, 15, 18, 21, RED_D, 1)
    layer.line(21, 15, 23, 23, RED_D, 1)
    layer.set(24, 18, GOLD_L)
    layer.set(25, 19, GOLD_D)
    # stone block pile, planks, crate, barrel, tools
    for k in range(3):
        blocks(layer, 5 + k * 2, 44 + k * 3, 11, 5, STONE_M, STONE_L, STONE_D, 5, 3, seed=k)
    planks(layer, 36, 47, 17, 4, WOOD_L, CREAM_M, WOOD_D, 4, False)
    planks(layer, 37, 51, 16, 4, WOOD_M, WOOD_L, WOOD_D, 4, False)
    crate(layer, 54, 44, 7, 7)
    layer.rect(27, 42, 5, 9, WOOD_D)
    layer.rect(28, 42, 3, 8, WOOD_M)
    layer.line(27, 45, 31, 45, IRON_D, 1)
    layer.line(27, 48, 31, 48, IRON_D, 1)
    # pickaxe and shovel leaning
    layer.line(34, 55, 44, 39, WOOD_L, 2)
    layer.line(42, 38, 48, 39, STEEL_M, 2)
    layer.line(52, 56, 57, 42, WOOD_M, 2)
    layer.poly([(55, 41), (59, 41), (59, 44), (56, 43)], STEEL_M)
    # dust motes and small lantern marker
    layer.rect(31, 10, 1, 6, WOOD_D)
    layer.disc(32, 10, 2.0, GOLD_M)
    layer.set(32, 9, CREAM_L)
    blend_disc(layer, 32, 10, 6, rgba("#ffd166", 36))
    for k in range(4):
        blend_disc(layer, 22 + k * 9, 40 - (k % 2) * 4, 2.2, (216, 206, 188, 45))
    add_outline(layer, rgba("#231b14"), threshold=150, max_alpha=40)
    composite(img, layer)


def draw_arrow(img):
    """Projectile arrow (16x6) pointing right."""
    layer = Img(16, 6)
    # shaft
    layer.line(2, 3, 12, 3, WOOD_L, 1)
    layer.line(2, 4, 11, 4, WOOD_M, 1)
    # fletching
    layer.set(1, 2, CREAM_L)
    layer.set(2, 2, CREAM_M)
    layer.set(0, 3, CREAM_L)
    layer.set(1, 3, RED_L)
    layer.set(2, 3, CREAM_L)
    layer.set(1, 4, CREAM_M)
    layer.set(2, 4, CREAM_L)
    # steel head
    layer.poly([(12, 1), (15, 3), (12, 5), (13, 3)], STEEL_L)
    layer.set(13, 3, STEEL_D)
    layer.set(14, 3, CREAM_L)
    layer.set(12, 3, BRONZE_M)
    return layer


# ---------------------------------------------------------------------------
# Building catalogue mapping and build entry points
# ---------------------------------------------------------------------------
def build_all_buildings(assets_dir):
    bdir = os.path.join(assets_dir, "Sprites", "buildings")
    os.makedirs(bdir, exist_ok=True)
    big = {
        "acropolis": lambda im: paint_greek_acropolis(im, 128, 128, False),
        "palace": lambda im: paint_greek_acropolis(im, 128, 128, True),
        "tachara": lambda im: paint_persian_palace(im, 128, 128, False),
        "pharaohs_house": lambda im: paint_egyptian_palace(im, 128, 128, False),
        "palace_of_the_pharaoh": lambda im: paint_egyptian_palace(im, 128, 128, True),
    }
    large = {
        "barracks": lambda im: paint_greek_military(im, 96, 96, "barracks"),
        "arena": lambda im: paint_greek_military(im, 96, 96, "arena"),
        "gymnasium": lambda im: paint_greek_military(im, 96, 96, "gymnasium"),
        "archery_range": lambda im: paint_greek_range(im, 96, 96),
        "workshop": lambda im: paint_greek_workshop_large(im, 96, 96, False),
        "siege_workshop": lambda im: paint_greek_workshop_large(im, 96, 96, True),
        "siege_machine_workshop": lambda im: paint_greek_workshop_large(im, 96, 96, True),
        "port": lambda im: paint_greek_port(im, 96, 96),
        "stables": lambda im: paint_greek_stables(im, 96, 96),
        "persian_barracks": lambda im: paint_persian_military(im, 96, 96, "barracks"),
        "war_school": lambda im: paint_persian_military(im, 96, 96, "war_school"),
        "house_of_war": lambda im: paint_persian_military(im, 96, 96, "house_of_war"),
        "hall_of_records": lambda im: paint_persian_workshop(im, 96, 96, "records"),
        "armoury": lambda im: paint_persian_workshop(im, 96, 96, "armoury"),
        "egyptian_barracks": lambda im: paint_egyptian_military(im, 96, 96, "barracks"),
        "assault_camp": lambda im: paint_egyptian_military(im, 96, 96, "assault_camp"),
        "egyptian_archery_range": lambda im: paint_egyptian_range(im, 96, 96),
        "house_of_knowledge": lambda im: paint_egyptian_workshop(im, 96, 96, "knowledge"),
        "house_of_weapons": lambda im: paint_egyptian_workshop(im, 96, 96, "weapons"),
        "egyptian_siege_workshop": lambda im: paint_egyptian_workshop(im, 96, 96, "siege"),
        "shipyard": lambda im: paint_egyptian_shipyard(im, 96, 96),
        "horse_shed": lambda im: paint_egyptian_stables(im, 96, 96),
    }
    medium = {
        "storehouse": lambda im: paint_greek_storehouse(im, 64, 64, False),
        "granary": lambda im: paint_greek_storehouse(im, 64, 64, True),
        "persian_wood_storehouse": lambda im: paint_persian_storehouse(im, 64, 64, False),
        "persian_food_storehouse": lambda im: paint_persian_storehouse(im, 64, 64, True),
        "wood_storage": lambda im: paint_egyptian_storage(im, 64, 64, False),
        "food_storage": lambda im: paint_egyptian_storage(im, 64, 64, True),
        "farm": lambda im: paint_greek_farm(im, 64, 64),
        "sheepfold": lambda im: paint_persian_sheepfold(im, 64, 64),
        "camel_pinfold": lambda im: paint_persian_camel_pen(im, 64, 64),
        "war_animal_farm": lambda im: paint_persian_war_animal_farm(im, 64, 64),
        "stud": lambda im: paint_persian_stud(im, 64, 64),
        "oasis": lambda im: paint_egyptian_oasis(im, 64, 64),
        "healers_hut": lambda im: paint_persian_healers_hut(im, 64, 64),
        "fire_altar": lambda im: paint_persian_fire_temple(im, 64, 64, "altar"),
        "sanctuary": lambda im: paint_persian_fire_temple(im, 64, 64, "sanctuary"),
        "persian_ritual_hall": lambda im: paint_persian_fire_temple(im, 64, 64, "ritual"),
        "ritual_hall": lambda im: paint_persian_fire_temple(im, 64, 64, "ritual"),
        "egyptian_temple": lambda im: paint_egyptian_temple(im, 64, 64),
        "oracle": lambda im: paint_greek_oracle(im, 64, 64),
        "forge": lambda im: paint_greek_forge(im, 64, 64),
        "foundry_ovens": lambda im: paint_persian_foundry(im, 64, 64),
    }
    small = {
        "gold_mine": paint_gold_mine_greek,
        "gold_refinery": paint_gold_refinery_persian,
        "gold_sieve": paint_gold_sieve_egyptian,
        "obelisk": paint_egyptian_obelisk,
        "wooden_wall": lambda im: paint_faction_wall(im, "sparta", False),
        "stone_wall": lambda im: paint_faction_wall(im, "sparta", True),
        "gate": lambda im: paint_faction_gate(im, "sparta"),
        "watchtower": lambda im: paint_faction_watchtower(im, "sparta"),
        "stake_trap": lambda im: paint_faction_trap(im, "sparta", False),
        "stone_trap": lambda im: paint_faction_trap(im, "sparta", True),
        "persian_wooden_wall": lambda im: paint_faction_wall(im, "persia", False),
        "persian_stone_wall": lambda im: paint_faction_wall(im, "persia", True),
        "persian_gate": lambda im: paint_faction_gate(im, "persia"),
        "persian_watchtower": lambda im: paint_faction_watchtower(im, "persia"),
        "persian_stake_trap": lambda im: paint_faction_trap(im, "persia", False),
        "persian_stone_trap": lambda im: paint_faction_trap(im, "persia", True),
        "egyptian_wooden_wall": lambda im: paint_faction_wall(im, "egypt", False),
        "egyptian_stone_wall": lambda im: paint_faction_wall(im, "egypt", True),
        "egyptian_gate": lambda im: paint_faction_gate(im, "egypt"),
        "egyptian_watchtower": lambda im: paint_faction_watchtower(im, "egypt"),
        "egyptian_stake_trap": lambda im: paint_faction_trap(im, "egypt", False),
        "egyptian_stone_trap": lambda im: paint_faction_trap(im, "egypt", True),
    }
    for table, size in ((big, 128), (large, 96), (medium, 64), (small, 32)):
        for name, painter in table.items():
            img = Img(size, size)
            painter(img)
            img.save_bmp(os.path.join(bdir, "b_" + name + ".bmp"))
    print("  detailed building sprites:", len(big) + len(large) + len(medium) + len(small))


def paint_greek_workshop_large(img, w, h, siege=False):
    """Large Greek workshop / siege workshop (96x96)."""
    ground_patch(img, w, h, "cobble")
    if not siege:
        # Greek workshop with open forge bay and tiled roof
        blocks(img, 8, 44, 52, 36, STONE_M, STONE_L, STONE_D, 8, 4, seed=2)
        img.rect(8, 78, 52, 3, STONE_D)
        tiled_roof(img, [(4, 45), (12, 26), (56, 26), (64, 45)], RED_M, RED_L, RED_D, 5, 3)
        img.rect(12, 26, 44, 2, RED_D)
        img.rect(44, 14, 10, 30, STONE_D)
        blocks(img, 44, 15, 10, 26, STONE_D, STONE_M, STONE_XD, 5, 4, seed=6)
        img.rect(42, 12, 14, 3, STONE_L)
        smoke_wisp(img, 49, 10, 1.4, 75)
        img.rect(12, 48, 20, 28, rgba("#261b12"))
        img.rect(15, 56, 14, 17, rgba("#b5431f"))
        img.rect(17, 58, 10, 13, rgba("#ff9f1c"))
        img.rect(19, 61, 6, 8, GOLD_L)
        img.rect(20, 63, 4, 4, CREAM_L)
        blend_disc(img, 22, 64, 11, rgba("#ff9f1c", 36))
        img.poly([(12, 47), (16, 42), (28, 42), (32, 47)], STONE_D)
        arch_door(img, 46, 80, 12, 21, WOOD_M, WOOD_D, STONE_L, STONE_D, BRONZE_D, True)
        banner(img, 11, 48, 5, 16, RED_M, GOLD_M, "lambda")
        banner(img, 36, 48, 5, 16, RED_M, GOLD_M, "lambda")
        # anvil and weapon racks in courtyard
        img.rect(68, 76, 14, 6, STONE_D)
        img.rect(69, 74, 12, 2, IRON_D)
        img.poly([(68, 70), (81, 70), (83, 72), (79, 72), (79, 74), (72, 74), (72, 72), (68, 72)], IRON_D)
        img.line(69, 70, 80, 70, STEEL_M, 1)
        img.line(73, 68, 79, 62, WOOD_M, 2)
        img.rect(78, 60, 5, 3, STEEL_M)
        weapon_rack(img, 60, 60, 10, 16, 3, RED_M, GOLD_M)
        shield_wall(img, 29, 57, 4.4, RED_D, GOLD_M, "lambda")
        img.rect(30, 52, 9, 4, GOLD_D)
    else:
        # siege workshop: open timber yard with catapult under construction
        blocks(img, 8, 46, 38, 32, CREAM_M, CREAM_L, STONE_D, 8, 4, seed=5)
        tiled_roof(img, [(4, 47), (12, 30), (42, 30), (50, 47)], RED_M, RED_L, RED_D, 5, 3)
        arch_door(img, 27, 78, 11, 21, WOOD_M, WOOD_D, STONE_L, STONE_D, BRONZE_D, True)
        banner(img, 11, 51, 5, 15, RED_M, GOLD_M, "lambda")
        # frame crane and timber yard
        lower = Img(48, 48)
        draw_siege_frame(lower, "catapult", "sparta")
        paste_scaled(img, lower, 43, 31, 43, 43)
        for k in range(4):
            planks(img, 56, 82 - k * 4, 32, 3, WOOD_M if k % 2 == 0 else WOOD_L, WOOD_L, WOOD_D, 4, False)
        img.rect(8, 78, 42, 3, STONE_D)
        # crane post and rope
        img.rect(78, 38, 4, 45, WOOD_M)
        img.line(78, 38, 78, 82, WOOD_L, 1)
        img.line(78, 40, 60, 52, WOOD_D, 2)
        img.line(78, 38, 94, 50, WOOD_D, 2)
        img.line(64, 51, 64, 64, CREAM_D, 1)
        img.rect(61, 64, 6, 5, WOOD_D)
        img.disc(60, 42, 4.0, WOOD_XD)
        img.disc(60, 42, 2.6, WOOD_M)
        img.disc(60, 42, 1.0, BRONZE_M)
        weapon_rack(img, 54, 64, 10, 15, 3, RED_M, GOLD_M)
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def paint_greek_stables(img, w, h):
    ground_patch(img, w, h, "cobble")
    # long stable with tiled roof and open stalls
    blocks(img, 8, 44, 58, 34, CREAM_M, CREAM_L, STONE_D, 8, 4, seed=4)
    img.rect(8, 45, 58, 2, STONE_L)
    tiled_roof(img, [(4, 46), (12, 28), (62, 28), (70, 46)], RED_M, RED_L, RED_D, 5, 3)
    for k in range(3):
        sx = 12 + k * 18
        img.rect(sx, 52, 16, 24, rgba("#261b12"))
        column(img, sx - 4, 50, 5, 27, CREAM_M, CREAM_L, STONE_D, "greek")
        img.ellipse(sx + 8, 76, 7, 2.4, rgba("#d8b65a"))
        pal = _horse_palette("sparta" if k % 2 == 0 else "egypt")
        _mini_horse(img, sx + 8, 78, pal["coat"], pal["lit"], pal["dark"], pal["mane"], pal, k == 0, 0.7)
    banner(img, 10, 49, 5, 14, RED_M, GOLD_M, "lambda")
    banner(img, 59, 49, 5, 14, RED_M, GOLD_M, "lambda")
    # paddock with fence, hay, trough
    for px in range(66, 94, 5):
        img.rect(px, 64, 2, 16, WOOD_D)
        img.set(px, 63, WOOD_L)
    img.line(66, 68, 91, 68, WOOD_D, 1)
    img.line(66, 75, 91, 75, WOOD_D, 1)
    img.rect(68, 86, 22, 4, WOOD_D)
    img.rect(70, 85, 18, 2, WATER_M)
    for k in range(4):
        img.rect(86 - k * 2, 88 - k * 2, 8, 3, rgba("#d8b65a"))
    banner_pole(img, 92, 66, 22, RED_M, GOLD_M)
    add_outline(img, rgba("#2a2118"), threshold=150, max_alpha=40)


def build_all_props(assets_dir):
    pdir = os.path.join(assets_dir, "Sprites", "props")
    os.makedirs(pdir, exist_ok=True)
    img = Img(48, 56)
    draw_tree(img)
    img.save_bmp(os.path.join(pdir, "p_tree.bmp"))
    img = Img(48, 40)
    draw_gold_deposit(img)
    img.save_bmp(os.path.join(pdir, "p_gold.bmp"))
    img = Img(48, 40)
    draw_hunt_animal(img)
    img.save_bmp(os.path.join(pdir, "p_hunt.bmp"))
    import animal_art
    animal_art.build_species_sprites(pdir)
    img = Img(32, 32)
    draw_rubble(img)
    img.save_bmp(os.path.join(pdir, "p_rubble.bmp"))
    img = Img(32, 32)
    draw_corpse(img)
    img.save_bmp(os.path.join(pdir, "p_corpse.bmp"))
    img = Img(64, 64)
    draw_construction(img)
    img.save_bmp(os.path.join(pdir, "p_construction.bmp"))
    img = Img(16, 6)
    arrow = draw_arrow(img)
    arrow.save_bmp(os.path.join(pdir, "p_arrow.bmp"))
    print("  detailed prop sprites: 7")


# ---------------------------------------------------------------------------
# World effect atlas frames (32x32, 4 frames per row) matching the refined palette
# ---------------------------------------------------------------------------
def draw_effect_row(img, name, f):
    ph = f / 4.0
    cx = cy = 16

    def dot(x, y, c):
        img.set(int(round(x)), int(round(y)), c)

    def glow(x, y, r, c):
        blend_disc(img, x, y, r, c)

    if name == "slash":
        # bright sword crescent sweeping left-to-right
        start = 1.2 + f * 0.12
        for k in range(10):
            t = k / 9.0
            ang = -2.0 + start + t * 1.55
            r = 10.5 - f * 0.8
            x = cx + math.cos(ang) * r - 2
            y = cy + math.sin(ang) * r * 0.85
            dot(x, y, rgba("#fff6dc") if t < 0.7 else CREAM_M)
            dot(x + 1, y + 1, rgba("#ffcf6b") if f < 3 else rgba("#ffcf6b", 140 - f * 30))
            if k % 2 == 0:
                dot(x - 1, y - 1, rgba("#ffd166", 220 - f * 45))
        if f == 1:
            dot(8, 9, CREAM_L)
            dot(23, 22, GOLD_L)
    elif name == "thrust":
        # horizontal spear streak with shaft, head and speed lines
        head_x = 24 + f * 1.5
        tail_x = max(2, 8 - f * 2.2)
        y = 16
        img.line(tail_x, y, head_x, y, WOOD_L, 2)
        img.line(tail_x + 2, y + 1, head_x - 2, y + 1, WOOD_M, 1)
        img.poly([(head_x - 1, y - 2), (head_x + 4, y), (head_x - 1, y + 2)], STEEL_L)
        dot(head_x + 2, y, CREAM_L)
        for k in range(3):
            ly = 11 + k * 5
            img.line(max(2, tail_x - 5 + f), ly, max(4, tail_x - 1 + f), ly, rgba("#ffe7a8", 210 - f * 40), 1)
        if f == 2:
            dot(head_x + 5, y - 2, GOLD_L)
            dot(head_x + 6, y + 2, GOLD_M)
    elif name in ("chop", "mine", "hammer", "hoe"):
        # tools arc down and strike, then chips burst
        handle_col = WOOD_L
        metal = BRONZE_M if name in ("mine", "hammer") else STEEL_L
        angles = (-1.15, -0.55, 0.25, 0.7)[f]
        hx, hy = 15, 22
        ex = hx + math.cos(angles) * 11
        ey = hy + math.sin(angles) * 11
        img.line(hx, hy, ex, ey, handle_col, 2)
        img.line(hx, hy + 1, ex, ey + 1, WOOD_D, 1)
        if name == "hammer":
            img.rect(ex - 3, ey - 3, 7, 6, metal)
            img.rect(ex - 2, ey - 2, 5, 2, STEEL_L)
            img.line(ex - 3, ey + 3, ex + 4, ey + 3, BRONZE_D, 1)
        elif name == "mine":
            img.line(ex - 4, ey, ex + 4, ey - 2, metal, 2)
            dot(ex + 5, ey - 2, CREAM_L)
            dot(ex - 4, ey + 1, BRONZE_D)
        elif name == "hoe":
            img.line(ex - 1, ey, ex + 4, ey + 3, metal, 2)
            dot(ex + 4, ey + 3, CREAM_L)
        else:  # axe
            img.poly([(ex - 1, ey - 1), (ex + 5, ey - 3), (ex + 6, ey + 3), (ex + 1, ey + 2)], metal)
            img.line(ex + 5, ey - 3, ex + 6, ey + 2, CREAM_L, 1)
            img.line(ex - 1, ey - 1, ex + 1, ey + 2, BRONZE_D, 1)
        if f >= 2:
            spread = 2 + (f - 2) * 5
            for k in range(6):
                a = -1.2 + k * 0.5
                dx = 21 + math.cos(a) * spread
                dy = 22 + math.sin(a) * spread * 0.8
                dot(dx, dy, GOLD_L if k % 2 == 0 else CREAM_M)
                if f == 2:
                    dot(dx + 1, dy, rgba("#ffcf6b", 200))
            glow(21, 22, 7, rgba("#ffd166", 42))
        elif f == 1:
            dot(ex + 2, ey + 4, rgba("#fff2b0", 180))
    elif name == "block":
        r = 7.5 + f * 0.8
        img.disc(cx, cy, r + 1.5, BRONZE_D)
        img.disc(cx, cy, r, RED_M)
        img.disc(cx - 1, cy - 1, r * 0.65, RED_L)
        # lambda emblem
        img.line(cx - 3, cy + 4, cx, cy - 4, GOLD_L, 1)
        img.line(cx + 3, cy + 4, cx, cy - 4, GOLD_L, 1)
        for k in range(8):
            a = math.tau * k / 8.0 + 0.3
            d = r + 3 + f * 0.8
            dot(cx + math.cos(a) * d, cy + math.sin(a) * d, rgba("#fff2c0", 235 - f * 45))
        if f >= 2:
            glow(cx, cy, 12, rgba("#ffe08a", 30 - f * 5))
    elif name == "impact":
        r = 3 + f * 3.2
        glow(cx, cy, 6 + f * 2, rgba("#ffb347", 52 - f * 8))
        for k in range(10):
            a = math.tau * k / 10.0 + 0.2
            d1 = r + 1
            d2 = r + 4 - f * 0.4
            dot(cx + math.cos(a) * d1, cy + math.sin(a) * d1, rgba("#fff4d2", 245 - f * 45))
            dot(cx + math.cos(a) * d2, cy + math.sin(a) * d2, rgba("#ffb347", 225 - f * 45))
        img.disc(cx, cy, max(1.2, 5 - f), CREAM_L if f < 2 else GOLD_L)
        img.disc(cx, cy, max(0.7, 2.8 - f * 0.5), CREAM_L)
    elif name == "dust":
        for k in range(5):
            a = math.tau * k / 5.0 + 0.4
            d = 3 + f * 2.6
            px = cx + math.cos(a) * d
            py = cy + 2 + math.sin(a) * d * 0.65
            r = 4.0 - f * 0.55
            img.disc(px, py, r, rgba("#d2bc93", 170 - f * 30))
            img.disc(px - 1, py - 1, r * 0.55, rgba("#efe0bc", 155 - f * 28))
        if f == 3:
            glow(cx, cy + 2, 12, rgba("#cbb68f", 36))
    elif name == "smoke":
        for k in range(4):
            a = math.tau * (k / 4.0 + 0.1)
            px = cx + math.cos(a) * (3 + (k % 2) * 2) + math.sin(ph * math.tau + k) * 1.5
            py = 22 - ((ph + k * 0.12) % 1.0) * 14
            r = 4.6 - ((ph + k * 0.12) % 1.0) * 1.6
            img.disc(px, py, r, rgba("#b9bcc0", 120))
            img.disc(px - 1, py - 1.2, r * 0.65, rgba("#e2e4e6", 135))
            img.disc(px + 1.2, py + 1.4, r * 0.5, rgba("#8d9298", 90))
    elif name == "fire":
        for k in range(3):
            fx = cx - 6 + k * 6 + math.sin(ph * math.tau + k * 1.6) * 1.2
            h = 11 + (k % 2) * 4 - (k == 1) * 1
            flame_art(img, fx, 25, int(h), 7, glow=False)
        glow(cx, 22, 11 + f, rgba("#ff9f1c", 46))
        for k in range(3):
            dot(cx - 5 + (k * 7 + f * 3) % 12, 10 + (k * 5 + f) % 12, GOLD_L)
    elif name == "heal":
        glow(cx, 18, 11, rgba("#7ee08a", 42))
        for k in range(4):
            t = (ph + k * 0.25) % 1.0
            px = 6 + k * 6 + math.sin(t * math.tau) * 1.6
            py = 26 - t * 17
            col = rgba("#8ff09a", int(235 * (1.0 - t * 0.5)))
            img.rect(px - 1, py - 3, 3, 7, col)
            img.rect(px - 3, py - 1, 7, 3, col)
            img.set(px, py - 2, CREAM_L)
            img.set(px - 2, py, rgba("#d8ffe0", 220))
        img.ellipse(cx, 26, 10, 3, rgba("#8ff09a", 60 - f * 10))
    elif name == "poison":
        for k in range(5):
            t = (ph + k * 0.2) % 1.0
            bx = 5 + k * 5 + math.sin(t * math.tau + k) * 1.6
            by = 27 - t * 19
            r = 1.4 + t * 2.0
            img.disc(bx, by, r, rgba("#6fcf62" if k % 2 else "#9be36f", int(225 * (1.0 - t * 0.45))))
            img.disc(bx - r * 0.35, by - r * 0.4, r * 0.45, rgba("#efffd6", 210))
            if k == 1:
                img.set(bx + 1, by + 1, rgba("#2d6b2f"))
    elif name == "burn":
        glow(cx, 22, 11, rgba("#e0582a", 46))
        for k in range(3):
            fx = cx - 7 + k * 7 + math.sin(ph * math.tau + k * 1.4) * 1.0
            flame_art(img, fx, 25, 8 + (k % 2) * 3, 5, glow=False,
                      colors=(rgba("#9c2b1e"), rgba("#e0582a"), rgba("#ffa33c"), rgba("#ffe4a0")))
        for k in range(3):
            dot(cx - 7 + (k * 7 + f * 4) % 15, 18 + (k * 4 + f) % 8, BLACK)
        img.ellipse(cx, 26, 9, 2.4, rgba("#7d2118", 95))
    elif name == "stun":
        for k in range(3):
            a = math.tau * (k / 3.0 + ph)
            px = cx + math.cos(a) * 9
            py = 12 + math.sin(a) * 3.6
            if k == f % 3:
                img.disc(px, py, 3.1, GOLD_M)
                img.disc(px - 0.7, py - 0.7, 1.8, GOLD_L)
                img.set(px, py - 3, CREAM_L)
                img.set(px + 2, py, CREAM_L)
            else:
                img.disc(px, py, 2.1, GOLD_D)
                img.set(px - 1, py - 1, GOLD_M)
        img.ellipse(cx, 18, 8, 2.2, rgba("#ffd166", 34))
    elif name == "armor_break":
        # shield cracking and metal shards flying outward
        for k in range(5):
            a = -2.4 + k * 0.8
            d = 4 + f * 2.8
            px = cx + math.cos(a) * d
            py = cy + math.sin(a) * d
            col = STEEL_L if k % 2 == 0 else BRONZE_L
            s = 3 if f < 2 else 2
            img.poly([(px - s, py), (px, py - s), (px + s, py + 1), (px - 1, py + s)], col)
            img.set(px, py, CREAM_L)
        if f < 3:
            r = 6 - f * 1.1
            img.disc(cx, cy + 1, r + 1.5, BRONZE_D)
            img.disc(cx, cy + 1, r, STEEL_D)
            img.line(cx - 1, cy - 3, cx + 2, cy, STEEL_L, 1)
            img.line(cx + 2, cy, cx - 1, cy + 4, STEEL_L, 1)
        for k in range(4):
            a = math.tau * k / 4.0 + 0.5
            dot(cx + math.cos(a) * (10 + f), cy + math.sin(a) * (10 + f), rgba("#fff2c0", 190 - f * 30))
    elif name == "aura":
        for ring_i, r in enumerate((9, 13)):
            for k in range(12):
                a = math.tau * k / 12.0 + ph * math.tau * (1 if ring_i == 0 else -1)
                px = cx + math.cos(a) * r
                py = cy + 2 + math.sin(a) * (r * 0.45)
                dot(px, py, GOLD_L if (k + f) % 2 == 0 else rgba("#8fd0ff", 210))
        for k in range(3):
            t = (ph + k / 3.0) % 1.0
            dot(cx - 7 + k * 7, 24 - t * 16, rgba("#fff2b0", int(220 - t * 60)))
        glow(cx, 18, 11, rgba("#9ad8ff", 28))
    elif name == "bow" or name == "slash_arrow":
        # arrow streaking right with a curved trail
        ax = 5 + f * 5
        img.line(ax - 8, 16, ax + 4, 16, WOOD_L, 2)
        img.poly([(ax + 3, 13), (ax + 9, 16), (ax + 3, 19)], STEEL_L)
        img.set(ax + 6, 16, CREAM_L)
        img.line(ax - 8, 14, ax - 6, 18, CREAM_M, 1)
        img.line(ax - 6, 14, ax - 4, 18, CREAM_L, 1)
        for k in range(2):
            img.line(max(1, ax - 12 - k * 2), 15 + k * 2, max(4, ax - 8), 15 + k * 2, rgba("#ffe7a8", 210 - k * 60), 1)
    elif name == "carry_wood":
        bob = int(round(math.sin(ph * math.tau) * 1.2))
        for k in range(3):
            yy = 14 + k * 4 + bob
            img.rect(5, yy, 22, 4, WOOD_M if k % 2 == 0 else WOOD_L)
            img.rect(5, yy, 22, 1, WOOD_L)
            img.disc(5, yy + 1.5, 2.0, SAND_L)
            img.set(5, yy + 1, WOOD_D)
            img.disc(26, yy + 1.5, 2.0, WOOD_L)
            img.set(26, yy + 2, WOOD_D)
        img.line(13, 12 + bob, 14, 27 + bob, CREAM_M, 1)
        img.line(20, 12 + bob, 21, 27 + bob, CREAM_M, 1)
        img.set(21, 14 + bob, GOLD_M)
    elif name == "carry_gold":
        bob = int(round(math.sin(ph * math.tau) * 1.2))
        img.poly([(7, 26 + bob), (25, 26 + bob), (23, 14 + bob), (9, 14 + bob)], SAND_M)
        img.poly([(9, 15 + bob), (20, 14 + bob), (18, 20 + bob), (10, 21 + bob)], SAND_L)
        img.rect(9, 13 + bob, 14, 3, WOOD_D)
        for gx, gy in ((12, 17), (18, 16), (15, 21), (21, 21), (10, 24)):
            img.disc(gx, gy + bob, 1.8, GOLD_M)
            img.set(gx - 1, gy - 1 + bob, GOLD_L)
        img.line(16, 15 + bob, 16, 26 + bob, CREAM_M, 1)
        if f == 2:
            dot(26, 14, GOLD_L)
        if f == 0:
            dot(8, 18 + bob, CREAM_L)
    elif name == "carry_food":
        bob = int(round(math.sin(ph * math.tau) * 1.2))
        img.ellipse(16, 23 + bob, 10, 5.2, WOOD_M)
        img.ellipse(16, 21 + bob, 9, 4.4, WOOD_L)
        for k in range(5):
            bx = 9 + k * 3
            img.disc(bx, 19 + bob + (k % 2), 2.1, GOLD_M if k % 2 == 0 else SAND_L)
            img.set(bx - 1, 18 + bob + (k % 2), CREAM_L)
        img.rect(10, 21 + bob, 12, 2, WOOD_D)
        img.line(8, 24 + bob, 24, 24 + bob, SAND_D, 1)
        img.set(22, 18 + bob, RED_L)
        img.set(23, 19 + bob, GREEN_L)
    elif name == "stone":
        r = 4.5 + f * 0.8
        sy = 18 - f * 2.2
        img.disc(cx, sy, r, ROCK_A)
        img.disc(cx - r * 0.35, sy - r * 0.35, r * 0.55, ROCK_B)
        img.disc(cx + r * 0.35, sy + r * 0.4, r * 0.45, ROCK_C)
        img.line(cx - r * 0.7, sy + r * 0.4, cx + r * 0.5, sy + r * 0.6, ROCK_C, 1)
        img.line(cx - r * 0.2, sy - r * 0.6, cx + r * 0.2, sy, STONE_L, 1)
        for k in range(4):
            a = math.tau * k / 4.0 + f
            dot(cx + math.cos(a) * (8 + f * 1.5), 23 + math.sin(a) * (3 + f * 0.4), rgba("#d9c9a3", 190 - f * 35))
    elif name == "orb":
        r = 4 + f * 2.0
        glow(cx, cy, r + 6, rgba("#ff9f1c", 58 - f * 9))
        img.disc(cx, cy, r + 1.8, rgba("#d9521f", 230))
        img.disc(cx, cy, r, rgba("#ff9f1c", 240))
        img.disc(cx - 1, cy - 1, max(1.3, r * 0.6), GOLD_L)
        img.disc(cx - 1.5, cy - 1.5, max(0.8, r * 0.28), CREAM_L)
        for k in range(6):
            a = math.tau * (k / 6.0 + ph)
            dot(cx + math.cos(a) * (r + 4), cy + math.sin(a) * (r + 4), rgba("#ffd166", 225 - f * 35))
            dot(cx + math.cos(a + 0.4) * (r + 2), cy + math.sin(a + 0.4) * (r + 2), CREAM_M)
    elif name == "wreck":
        fade = 245 - f * 35
        # broken cart / boat planks, wheel and dust/water
        img.poly([(4, 21), (27, 21), (22, 27), (8, 27)], rgba("#6b4426", fade))
        img.poly([(7, 19), (23, 17), (25, 22), (5, 23)], rgba("#8b5b30", fade))
        img.line(6, 17 + f, 26, 11 + f, rgba("#b07a42", fade), 2)
        img.line(9, 12, 21, 26, rgba("#8b5b30", fade), 2)
        img.disc(26, 25, 3.6, rgba("#5f3c1c", fade))
        img.disc(26, 25, 1.8, rgba("#b07a42", fade))
        img.line(23, 25, 29, 25, rgba("#5f3c1c", fade), 1)
        for k in range(4):
            img.line(4 + k * 6, 28, 8 + k * 6, 28, rgba("#3f82b4", 170 - f * 32), 1)
        for k in range(3):
            glow(8 + k * 8, 8 + k % 2, 3, (210, 202, 188, 34))
        if f >= 2:
            glow(cx, 24, 10, rgba("#ff9f1c", 18))
            dot(15, 20, rgba("#ffd166", 190))
    else:
        img.disc(cx, cy, 4 + f, rgba("#d6c49a", 200 - f * 35))
