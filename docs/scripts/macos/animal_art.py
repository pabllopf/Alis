#!/usr/bin/env python3
"""Original procedural pixel art for the huntable animal species.

Every species is drawn on a 64x48 cell, faces right and shares the 4-frame walk/graze
loop used by `p_animal_<species>_sheet.bmp`. Rendering scales are chosen so that a
deer is about 1.5 tiles long next to the 48 px humanoids, while birds and boars keep
readable silhouettes at the same 32 px tile scale.
"""
import math, os

import game_art as art

Img = art.Img
rgba = art.rgba
shade = art.shade
TAU = math.pi * 2.0

SPECIES = (
    ("deer", {"coat": rgba("#9a6b41"), "lit": rgba("#c29563"), "dark": rgba("#6c4729"),
              "belly": rgba("#e0c39d"), "hoof": rgba("#3c2a1c"), "accent": rgba("#f0d6a8")}),
    ("ibex", {"coat": rgba("#8c7d69"), "lit": rgba("#b6a58d"), "dark": rgba("#5d5143"),
              "belly": rgba("#d8c9b0"), "hoof": rgba("#30281f"), "accent": rgba("#dcc7a0")}),
    ("boar", {"coat": rgba("#4b3b2d"), "lit": rgba("#705b46"), "dark": rgba("#2f251d"),
              "belly": rgba("#8b7560"), "hoof": rgba("#211913"), "accent": rgba("#efe2c4")}),
    ("gazelle", {"coat": rgba("#c49c65"), "lit": rgba("#e4c18b"), "dark": rgba("#8d683d"),
                 "belly": rgba("#f6eddb"), "hoof": rgba("#3d2c1e"), "accent": rgba("#2f2922")}),
    ("oryx", {"coat": rgba("#e4d8c2"), "lit": rgba("#fff4dc"), "dark": rgba("#3d3027"),
              "belly": rgba("#fbf4e7"), "hoof": rgba("#2a211b"), "accent": rgba("#3d3027")}),
    ("ostrich", {"coat": rgba("#2d2c34"), "lit": rgba("#4d4b57"), "dark": rgba("#1b1a20"),
                 "belly": rgba("#e8dfce"), "hoof": rgba("#c48c70"), "accent": rgba("#d9b09a")}),
)


def _leg(layer, hip_x, hip_y, foot_x, foot_y, coat, dark, hoof, width=3, bend=0.0):
    knee_x = hip_x + (foot_x - hip_x) * 0.45 + bend
    knee_y = hip_y + (foot_y - hip_y) * 0.52
    layer.line(hip_x, hip_y, knee_x, knee_y, coat, width)
    layer.line(knee_x, knee_y, foot_x, foot_y - 2, dark, max(2, width - 1))
    layer.line(hip_x, hip_y, knee_x, knee_y, shade(coat, 1.16), 1)
    layer.rect(foot_x - 1, foot_y - 1, 4, 2, hoof)
    layer.set(foot_x + 2, foot_y - 1, shade(hoof, 1.35))


def _eye(layer, x, y, glint=True):
    layer.set(x, y, rgba("#141214"))
    if glint:
        layer.set(x, y - 1, rgba("#f7eed9"))


def _body_ellipse(layer, cx, cy, rx, ry, coat, lit, belly, dark):
    for y in range(int(cy - ry), int(cy + ry) + 1):
        for x in range(int(cx - rx), int(cx + rx) + 1):
            dx = (x - cx) / rx
            dy = (y - cy) / ry
            if dx * dx + dy * dy <= 1.0:
                if y <= cy - ry * 0.35:
                    c = lit
                elif y >= cy + ry * 0.35:
                    c = belly
                else:
                    c = coat
                if dy > 0.62 or dx > 0.72:
                    c = shade(c, 0.82)
                layer.set(x, y, c)
    # crisp underbelly shadow line
    for x in range(int(cx - rx * 0.75), int(cx + rx * 0.7)):
        t = (x - cx) / rx
        y = int(round(cy + ry * math.sqrt(max(0.0, 1.0 - t * t))))
        layer.set(x, y, dark)
    # shoulder/hip highlight patches
    art.disc_px(layer, cx - rx * 0.4, cy - ry * 0.35, rx * 0.34, lit, condition=lambda x, y: y <= cy - ry * 0.15)
    art.disc_px(layer, cx + rx * 0.38, cy - ry * 0.3, rx * 0.3, lit, condition=lambda x, y: y <= cy - ry * 0.1)


def _deer(frame):
    layer = Img(64, 48)
    p = SPECIES[0][1]
    coat, lit, dark, belly, hoof, accent = p["coat"], p["lit"], p["dark"], p["belly"], p["hoof"], p["accent"]
    bob = (0, -1, 0, 1)[frame]
    stride = (0, 2, 0, -2)[frame]
    # far legs
    _leg(layer, 21, 30 + bob, 19 - stride, 42, dark, shade(dark, 0.85), hoof, 3)
    _leg(layer, 38, 30 + bob, 40 + stride, 42, dark, shade(dark, 0.85), hoof, 3)
    # tail
    layer.poly([(12, 25 + bob), (7, 22 + bob + (frame % 2)), (8, 27 + bob)], dark)
    layer.set(7, 22 + bob, belly)
    # body and white rump
    _body_ellipse(layer, 28, 27 + bob, 16, 7.5, coat, lit, belly, dark)
    for sx, sy in ((17, 24), (21, 22), (25, 24), (19, 28), (24, 27), (29, 25)):
        layer.set(sx, sy + bob, accent)
    layer.set(10, 25 + bob, accent)
    # back spots
    for sx, sy in ((30, 21), (34, 20), (38, 21)):
        layer.set(sx, sy + bob, shade(accent, 0.9))
    # near legs
    _leg(layer, 24, 30 + bob, 23 + stride, 43, coat, dark, hoof, 3)
    _leg(layer, 36, 30 + bob, 37 - stride, 43, coat, dark, hoof, 3)
    # neck and head
    neck = [(39, 25 + bob), (45, 23 + bob), (51, 15 + bob), (56, 15 + bob), (52, 22 + bob), (45, 31 + bob), (38, 30 + bob)]
    layer.poly(neck, coat)
    layer.poly([(41, 24 + bob), (46, 22 + bob), (51, 16 + bob), (53, 16 + bob), (49, 22 + bob), (44, 28 + bob)], lit)
    layer.line(47, 26 + bob, 52, 19 + bob, belly, 2)
    layer.poly([(49, 13 + bob), (55, 12 + bob), (60, 16 + bob), (58, 20 + bob), (53, 20 + bob), (49, 18 + bob)], coat)
    layer.poly([(50, 13 + bob), (54, 13 + bob), (58, 16 + bob), (54, 16 + bob)], lit)
    layer.set(59, 17 + bob, dark)
    layer.set(58, 19 + bob, dark)
    _eye(layer, 52, 15 + bob)
    # ear
    layer.poly([(48, 12 + bob), (47, 6 + bob), (51, 12 + bob)], coat)
    layer.set(48, 9 + bob, rgba("#d9a69a"))
    # branching antlers
    bx, by = 52, 13
    layer.line(bx + 2, by + 1 + bob, bx - 1, by - 4 + bob, accent, 2)
    layer.line(bx - 1, by - 4 + bob, bx - 4, by - 7 + bob, accent, 2)
    layer.line(bx - 2, by - 3 + bob, bx + 1, by - 7 + bob, accent, 1)
    layer.line(bx, by - 5 + bob, bx - 5, by - 6 + bob, shade(accent, 0.9), 1)
    for bx, by in ((50, 5), (45, 4), (54, 3)):
        layer.set(bx, by + bob, accent)
    # forelock / beard hint
    layer.set(50, 20 + bob, belly)
    layer.set(51, 21 + bob, belly)
    return layer


def _ibex(frame):
    layer = Img(64, 48)
    p = SPECIES[1][1]
    coat, lit, dark, belly, hoof, accent = p["coat"], p["lit"], p["dark"], p["belly"], p["hoof"], p["accent"]
    bob = (0, -1, 0, 1)[frame]
    stride = (0, 2, 0, -2)[frame]
    # far legs, stocky
    _leg(layer, 20, 31 + bob, 18 - stride, 42, dark, shade(dark, 0.85), hoof, 4)
    _leg(layer, 37, 31 + bob, 39 + stride, 42, dark, shade(dark, 0.85), hoof, 4)
    # tail
    layer.poly([(11, 26 + bob), (7, 25 + bob), (9, 31 + bob)], dark)
    # humped body
    _body_ellipse(layer, 27, 28 + bob, 16, 8.5, coat, lit, belly, dark)
    layer.poly([(18, 22 + bob), (24, 17 + bob), (31, 18 + bob), (35, 22 + bob)], coat)
    layer.poly([(22, 21 + bob), (25, 18 + bob), (29, 19 + bob)], lit)
    for sx, sy in ((16, 26), (21, 24), (26, 25), (31, 24)):
        layer.set(sx, sy + bob, shade(coat, 0.84))
    # near legs
    _leg(layer, 23, 32 + bob, 22 + stride, 43, coat, dark, hoof, 4)
    _leg(layer, 35, 32 + bob, 36 - stride, 43, coat, dark, hoof, 4)
    # neck, lowered horns and beard
    layer.poly([(38, 26 + bob), (44, 24 + bob), (49, 18 + bob), (54, 19 + bob), (50, 26 + bob), (44, 32 + bob), (36, 31 + bob)], coat)
    layer.poly([(40, 25 + bob), (45, 23 + bob), (49, 19 + bob), (51, 20 + bob), (47, 25 + bob), (43, 29 + bob)], lit)
    layer.poly([(47, 17 + bob), (53, 16 + bob), (57, 20 + bob), (55, 24 + bob), (50, 24 + bob), (47, 21 + bob)], coat)
    layer.poly([(48, 17 + bob), (52, 17 + bob), (55, 20 + bob), (52, 20 + bob)], lit)
    layer.set(57, 21 + bob, dark)
    _eye(layer, 51, 19 + bob)
    # ear
    layer.poly([(47, 16 + bob), (43, 13 + bob), (49, 15 + bob)], coat)
    # beard
    layer.poly([(52, 24 + bob), (54, 24 + bob), (53, 30 + bob)], dark)
    layer.set(52, 27 + bob, accent)
    # massive backward-curving ridged horns
    for i in range(11):
        t = i / 10.0
        hx = 50 - t * 17
        hy = 16 + bob - math.sin(t * math.pi * 0.82) * 13 + t * 2
        w = 3 if i < 7 else 2
        layer.line(50, 16 + bob, hx, hy, accent, 1) if i == 0 else layer.rect(int(round(hx)), int(round(hy)), w, 3, accent if i % 2 == 0 else shade(accent, 0.78))
        if i % 2 == 1:
            layer.set(int(round(hx)), int(round(hy)) - 1, belly)
    for k in range(4):
        layer.set(34 + k, 11 + bob - (k % 2), shade(accent, 0.7))
    return layer


def _boar(frame):
    layer = Img(64, 48)
    p = SPECIES[2][1]
    coat, lit, dark, belly, hoof, accent = p["coat"], p["lit"], p["dark"], p["belly"], p["hoof"], p["accent"]
    bob = (0, 0, 1, 0)[frame]
    stride = (0, 2, 0, -2)[frame]
    # short far legs
    _leg(layer, 20, 31 + bob, 18 - stride, 41, dark, shade(dark, 0.85), hoof, 4)
    _leg(layer, 39, 31 + bob, 41 + stride, 41, dark, shade(dark, 0.85), hoof, 4)
    # tail curl
    layer.line(10, 25 + bob, 7, 22 + bob, dark, 2)
    layer.line(7, 22 + bob, 8, 19 + bob, dark, 1)
    layer.set(9, 18 + bob, coat)
    # heavy barrel body
    _body_ellipse(layer, 28, 27 + bob, 18, 9, coat, lit, belly, dark)
    # bristly back ridge
    for x in range(15, 43, 3):
        h = 3 + (x % 5 == 0) * 2
        layer.poly([(x, 20 + bob), (x + 2, 20 - h + bob), (x + 4, 20 + bob)], dark if x % 2 else shade(coat, 0.85))
    # near legs
    _leg(layer, 23, 32 + bob, 22 + stride, 42, coat, dark, hoof, 4)
    _leg(layer, 36, 32 + bob, 37 - stride, 42, coat, dark, hoof, 4)
    # shoulder and head
    layer.poly([(39, 22 + bob), (46, 21 + bob), (54, 24 + bob), (57, 29 + bob), (53, 35 + bob), (43, 34 + bob), (38, 30 + bob)], coat)
    layer.poly([(41, 22 + bob), (46, 22 + bob), (52, 24 + bob), (51, 28 + bob), (43, 29 + bob)], lit)
    layer.poly([(51, 29 + bob), (58, 29 + bob), (61, 33 + bob), (57, 36 + bob), (52, 35 + bob)], shade(coat, 0.88))
    layer.rect(58, 32 + bob, 3, 2, dark)
    layer.set(58, 30 + bob, rgba("#f7eed9"))  # eye glint
    _eye(layer, 53, 26 + bob, False)
    layer.poly([(48, 22 + bob), (46, 15 + bob), (52, 20 + bob)], coat)
    layer.set(47, 18 + bob, rgba("#a87368"))
    # tusks and mane
    layer.poly([(55, 33 + bob), (60, 31 + bob), (62, 34 + bob), (57, 36 + bob)], accent)
    layer.poly([(52, 35 + bob), (56, 36 + bob), (55, 39 + bob), (51, 37 + bob)], shade(accent, 0.86))
    for k in range(3):
        layer.set(47 + k * 2, 38 + bob, accent if k == 1 else shade(accent, 0.8))
    # mud/dirt at hooves
    for x in (17, 22, 37, 42):
        layer.set(x, 42, shade(coat, 0.65))
    return layer


def _gazelle(frame):
    layer = Img(64, 48)
    p = SPECIES[3][1]
    coat, lit, dark, belly, hoof, accent = p["coat"], p["lit"], p["dark"], p["belly"], p["hoof"], p["accent"]
    bob = (0, -1, 0, 1)[frame]
    stride = (0, 3, 0, -3)[frame]
    # very slender far legs
    _leg(layer, 21, 29 + bob, 19 - stride, 43, dark, shade(dark, 0.85), hoof, 2)
    _leg(layer, 39, 29 + bob, 41 + stride, 43, dark, shade(dark, 0.85), hoof, 2)
    # tail
    layer.line(11, 25 + bob, 7, 23 + bob + (frame % 2), dark, 2)
    layer.set(7, 22 + bob, accent)
    # slim body
    _body_ellipse(layer, 29, 26 + bob, 15, 6.2, coat, lit, belly, dark)
    # side flank stripe and white rump
    layer.line(18, 27 + bob, 36, 25 + bob, accent, 2)
    layer.set(12, 24 + bob, belly)
    layer.set(13, 26 + bob, belly)
    layer.set(14, 28 + bob, belly)
    # near legs
    _leg(layer, 24, 29 + bob, 23 + stride, 44, coat, dark, hoof, 2)
    _leg(layer, 37, 29 + bob, 38 - stride, 44, coat, dark, hoof, 2)
    # graceful neck and head
    layer.poly([(40, 25 + bob), (46, 25 + bob), (51, 15 + bob), (55, 14 + bob), (52, 22 + bob), (46, 31 + bob), (39, 30 + bob)], coat)
    layer.poly([(42, 24 + bob), (46, 24 + bob), (51, 16 + bob), (53, 16 + bob), (49, 22 + bob), (44, 28 + bob)], lit)
    layer.line(48, 27 + bob, 52, 19 + bob, belly, 1)
    layer.poly([(50, 13 + bob), (55, 12 + bob), (59, 15 + bob), (57, 18 + bob), (53, 19 + bob), (50, 17 + bob)], coat)
    layer.poly([(51, 13 + bob), (54, 13 + bob), (57, 15 + bob), (54, 16 + bob)], lit)
    layer.set(58, 16 + bob, accent)
    _eye(layer, 53, 14 + bob)
    # ears
    layer.poly([(49, 12 + bob), (45, 8 + bob), (50, 11 + bob)], coat)
    layer.poly([(51, 12 + bob), (49, 7 + bob), (53, 11 + bob)], lit)
    layer.set(50, 9 + bob, rgba("#d9a69a"))
    # lyre-shaped ringed horns
    for k in range(9):
        t = k / 8.0
        hx = 52 - t * 8 - math.sin(t * math.pi) * 2
        hy = 12 + bob - t * 11 - math.sin(t * math.pi) * 2
        layer.rect(int(round(hx)), int(round(hy)), 2, 2, accent if k % 3 else shade(accent, 0.65))
        if k in (2, 4, 6):
            layer.set(int(round(hx)) - 1, int(round(hy)) + 1, belly)
    # dewlap tuft
    layer.set(47, 28 + bob, belly)
    return layer


def _oryx(frame):
    layer = Img(64, 48)
    p = SPECIES[4][1]
    coat, lit, dark, belly, hoof, accent = p["coat"], p["lit"], p["dark"], p["belly"], p["hoof"], p["accent"]
    bob = (0, -1, 0, 1)[frame]
    stride = (0, 2, 0, -2)[frame]
    # dark far legs
    _leg(layer, 21, 30 + bob, 19 - stride, 43, dark, shade(dark, 1.2), hoof, 3)
    _leg(layer, 39, 30 + bob, 41 + stride, 43, dark, shade(dark, 1.2), hoof, 3)
    # tail with black tuft
    layer.line(11, 24 + bob, 7, 29 + bob, coat, 2)
    layer.poly([(6, 28 + bob), (9, 29 + bob), (8, 34 + bob)], accent)
    # pale body
    _body_ellipse(layer, 28, 27 + bob, 16, 7.2, coat, lit, belly, dark)
    # dark chest/shoulder patch
    layer.poly([(37, 22 + bob), (43, 23 + bob), (45, 31 + bob), (38, 34 + bob), (35, 29 + bob)], accent)
    layer.poly([(39, 24 + bob), (41, 25 + bob), (43, 30 + bob), (39, 32 + bob)], shade(accent, 1.25))
    # near legs dark
    _leg(layer, 24, 31 + bob, 23 + stride, 44, dark, shade(dark, 0.85), hoof, 3)
    _leg(layer, 36, 31 + bob, 37 - stride, 44, dark, shade(dark, 0.85), hoof, 3)
    # neck and mask
    layer.poly([(41, 25 + bob), (47, 23 + bob), (52, 15 + bob), (56, 16 + bob), (52, 23 + bob), (46, 32 + bob), (39, 30 + bob)], coat)
    layer.poly([(42, 24 + bob), (47, 22 + bob), (51, 16 + bob), (53, 17 + bob), (49, 23 + bob), (44, 28 + bob)], lit)
    layer.line(44, 27 + bob, 49, 20 + bob, accent, 2)
    layer.poly([(50, 14 + bob), (56, 13 + bob), (60, 16 + bob), (58, 20 + bob), (53, 20 + bob), (50, 18 + bob)], coat)
    layer.poly([(51, 14 + bob), (55, 14 + bob), (52, 17 + bob), (50, 17 + bob)], accent)
    layer.set(59, 17 + bob, dark)
    layer.set(55, 19 + bob, accent)
    _eye(layer, 53, 15 + bob)
    # ears
    layer.poly([(49, 13 + bob), (46, 8 + bob), (51, 12 + bob)], coat)
    # long straight ridged horns sweeping back
    for side, off in ((0, 0), (1, -2)):
        for k in range(10):
            t = k / 9.0
            hx = 52 - t * 24 + off
            hy = 13 + bob - t * 10 - math.sin(t * math.pi * 0.25) * 2
            layer.rect(int(round(hx)), int(round(hy)), 3 if k < 6 else 2, 2, accent if k % 2 else shade(accent, 0.62))
            if k % 3 == 1:
                layer.set(int(round(hx)), int(round(hy)) - 1, coat)
    return layer


def _ostrich(frame):
    layer = Img(64, 48)
    p = SPECIES[5][1]
    coat, lit, dark, belly, hoof, accent = p["coat"], p["lit"], p["dark"], p["belly"], p["hoof"], p["accent"]
    bob = (0, -1, 0, 1)[frame]
    stride = (0, 3, 0, -3)[frame]
    # long pink legs with backwards knee
    for off, foot_off in ((0, -stride), (4, stride)):
        hip_x = 27 + off
        knee_x = 24 + off + foot_off * 0.4
        foot_x = 22 + off + foot_off
        layer.line(hip_x, 31 + bob, knee_x, 37 + bob, accent, 2)
        layer.line(knee_x, 37 + bob, foot_x, 43, shade(accent, 0.85), 2)
        layer.line(foot_x, 43, foot_x + 4, 44, hoof, 2)
        layer.set(foot_x + 3, 43, shade(hoof, 1.2))
    # fanned tail plumes
    for k, (dx, dy, c) in enumerate(((-4, -3, belly), (-6, 0, shade(belly, 0.92)), (-4, 3, shade(belly, 0.84)))):
        layer.poly([(15, 26 + bob), (8 + dx, 22 + bob + dy), (12, 29 + bob + k)], c)
    # round black feathered body
    _body_ellipse(layer, 27, 26 + bob, 13, 9, coat, lit, coat, dark)
    for f in range(4):
        layer.poly([(16 + f * 3, 22 + bob), (19 + f * 3, 19 + bob), (22 + f * 3, 22 + bob)], shade(coat, 1.12))
    # white wing flash
    layer.poly([(22, 25 + bob), (31, 27 + bob), (28, 33 + bob), (20, 31 + bob)], belly)
    layer.line(24, 28 + bob, 30, 29 + bob, shade(belly, 0.85), 1)
    # long neck
    layer.line(36, 25 + bob, 42, 16 + bob, accent, 4)
    layer.line(42, 16 + bob, 48, 10 + bob, accent, 3)
    layer.line(36, 24 + bob, 42, 15 + bob, shade(accent, 1.2), 1)
    # head and beak
    layer.disc(50, 9 + bob, 3.2, accent)
    layer.disc(49, 8 + bob, 2.1, shade(accent, 1.16))
    layer.poly([(52, 8 + bob), (58, 9 + bob), (53, 11 + bob)], rgba("#c9a24a"))
    layer.set(57, 9 + bob, rgba("#6b4c22"))
    layer.set(50, 8 + bob, rgba("#141214"))
    layer.set(50, 7 + bob, rgba("#f7eed9"))
    # crest feathers
    for k in range(3):
        layer.set(48 + k, 5 + bob - (k % 2), coat)
        layer.set(49 + k, 4 + bob - ((k + 1) % 2), lit)
    # dust at feet
    if frame % 2 == 1:
        layer.set(19, 44, rgba("#d9c9a3", 170))
        layer.set(17, 42, rgba("#d9c9a3", 120))
    return layer


_DRAWERS = {
    "deer": _deer,
    "ibex": _ibex,
    "boar": _boar,
    "gazelle": _gazelle,
    "oryx": _oryx,
    "ostrich": _ostrich,
}


def draw_species_frame(img, species, frame):
    """Draws one 64x48 frame (feet baseline at y=44) for the requested species."""
    layer = _DRAWERS[species](frame % 4)
    # ground shadow
    img.ellipse(31, 43, 19 if species in ("deer", "oryx", "ostrich") else 16, 3.4, (0, 0, 0, 64))
    art.add_outline(layer, rgba("#19140f"), threshold=150)
    art.composite(img, layer)


def build_species_sprites(prop_dir):
    """Writes the static base sprite for every huntable species (64x48)."""
    os.makedirs(prop_dir, exist_ok=True)
    for species, _ in SPECIES:
        cell = Img(64, 48)
        draw_species_frame(cell, species, 0)
        cell.save_bmp(os.path.join(prop_dir, "p_animal_" + species + ".bmp"))
    print("  animal species sprites:", len(SPECIES))


def build_species_sheets(prop_dir):
    """Writes a 4-frame 64x48 walking/graze sheet for every huntable species."""
    os.makedirs(prop_dir, exist_ok=True)
    for species, _ in SPECIES:
        sheet = Img(64 * 4, 48)
        for frame in range(4):
            cell = Img(64, 48)
            draw_species_frame(cell, species, frame)
            for y in range(48):
                for x in range(64):
                    sheet.px[y][frame * 64 + x] = cell.px[y][x]
        sheet.save_bmp(os.path.join(prop_dir, "p_animal_" + species + "_sheet.bmp"))
