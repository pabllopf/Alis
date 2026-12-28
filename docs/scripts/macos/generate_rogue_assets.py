#!/usr/bin/env python3
"""Generate original pixel-art sprites, tiles, effects and audio for the Rogue sample.

Everything is deterministic and uses only the Python standard library. No third-party art or
audio is downloaded; every pixel and sample is synthesised from code so the sample owns a
complete, coherent dungeon identity (hero, goblins, skeletons, cultists, wraiths, rats, brutes,
the final boss, animated props, four themed tilesets and dungeon ambience).

Usage: python3 docs/scripts/macos/generate_rogue_assets.py
"""
from __future__ import annotations

import math
import os
import random
import struct
import wave

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
ASSETS = os.path.join(ROOT, "2_Application", "Alis", "samples", "alis.sample.rogue", "src", "Assets")
SPRITES = os.path.join(ASSETS, "sprites")
AUDIO = os.path.join(ASSETS, "audio")
RATE = 22050
TAU = math.pi * 2.0


def rgba(hex_color: str, alpha: int = 255):
    value = hex_color.lstrip("#")
    return (int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16), alpha)


def clamp_byte(v):
    return max(0, min(255, int(round(v))))


def blend(dst, src):
    if src[3] >= 255:
        return src
    if src[3] <= 0:
        return dst
    a = src[3] / 255.0
    da = dst[3] / 255.0
    out_a = a + da * (1.0 - a)
    if out_a <= 0.0001:
        return (0, 0, 0, 0)
    r = (src[0] * a + dst[0] * da * (1.0 - a)) / out_a
    g = (src[1] * a + dst[1] * da * (1.0 - a)) / out_a
    b = (src[2] * a + dst[2] * da * (1.0 - a)) / out_a
    return (clamp_byte(r), clamp_byte(g), clamp_byte(b), clamp_byte(out_a * 255))


class Img:
    def __init__(self, w, h):
        self.w = w
        self.h = h
        self.px = [[(0, 0, 0, 0) for _ in range(w)] for _ in range(h)]

    def put(self, x, y, color):
        x = int(round(x))
        y = int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y][x] = blend(self.px[y][x], color)

    def rect(self, x, y, w, h, color):
        for yy in range(int(round(y)), int(round(y + h))):
            for xx in range(int(round(x)), int(round(x + w))):
                self.put(xx, yy, color)

    def ellipse(self, cx, cy, rx, ry, color):
        if rx <= 0 or ry <= 0:
            return
        for y in range(int(math.floor(cy - ry)), int(math.ceil(cy + ry)) + 1):
            for x in range(int(math.floor(cx - rx)), int(math.ceil(cx + rx)) + 1):
                dx = (x - cx) / rx
                dy = (y - cy) / ry
                if dx * dx + dy * dy <= 1.0:
                    self.put(x, y, color)

    def line(self, x0, y0, x1, y1, color, thickness=1):
        steps = max(1, int(max(abs(x1 - x0), abs(y1 - y0))))
        for i in range(steps + 1):
            t = i / steps
            x = x0 + (x1 - x0) * t
            y = y0 + (y1 - y0) * t
            if thickness <= 1:
                self.put(x, y, color)
            else:
                self.rect(x - thickness * 0.5, y - thickness * 0.5, thickness, thickness, color)

    def blit(self, other, ox, oy):
        for y in range(other.h):
            for x in range(other.w):
                c = other.px[y][x]
                if c[3] > 0:
                    self.put(ox + x, oy + y, c)

    def flip_x(self):
        out = Img(self.w, self.h)
        for y in range(self.h):
            for x in range(self.w):
                out.px[y][self.w - 1 - x] = self.px[y][x]
        return out

    def outline(self, color, threshold=140, max_alpha=40):
        solid = [[self.px[y][x][3] >= threshold for x in range(self.w)] for y in range(self.h)]
        edges = []
        for y in range(self.h):
            for x in range(self.w):
                if not solid[y][x]:
                    continue
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < self.w and 0 <= ny < self.h and not solid[ny][nx] and self.px[ny][nx][3] <= max_alpha:
                        edges.append((nx, ny))
        for x, y in edges:
            self.px[y][x] = color


def save_bmp(path, img: Img):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    stride = img.w * 4
    data = bytearray()
    for y in range(img.h - 1, -1, -1):
        for x in range(img.w):
            r, g, b, a = img.px[y][x]
            data.extend((b, g, r, a))
    header = bytearray(54)
    header[0:2] = b"BM"
    struct.pack_into("<I", header, 2, 54 + len(data))
    struct.pack_into("<I", header, 10, 54)
    struct.pack_into("<I", header, 14, 40)
    struct.pack_into("<i", header, 18, img.w)
    struct.pack_into("<i", header, 22, img.h)
    struct.pack_into("<H", header, 26, 1)
    struct.pack_into("<H", header, 28, 32)
    struct.pack_into("<I", header, 34, len(data))
    with open(path, "wb") as fh:
        fh.write(header)
        fh.write(data)


def sheet(frames, cell_w, cell_h, cols, rows):
    img = Img(cols * cell_w, rows * cell_h)
    for index, frame in enumerate(frames):
        cx = (index % cols) * cell_w
        cy = (index // cols) * cell_h
        img.blit(frame, cx, cy)
    return img


OUTLINE = rgba("#17131f")
SHADOW = rgba("#0a0810", 150)
WHITE = rgba("#fff6e4")


def humanoid_base(cell_w, cell_h, direction, frame, palette, build=1.0):
    """Draws a shaded top-down humanoid body with four-frame walk/stride animation."""
    down = direction == 0
    up = direction == 2
    right = direction == 3
    img = Img(cell_w, cell_h)
    cx = cell_w // 2
    stride = (0, 1, 0, -1)[frame % 4]
    bob = (0, -1, 0, 1)[frame % 4]
    skin = palette["skin"]
    skin_d = palette["skin_d"]
    hair = palette["hair"]
    hair_l = palette["hair_l"]
    cloth = palette["cloth"]
    cloth_d = palette["cloth_d"]
    cloth_l = palette["cloth_l"]
    accent = palette["accent"]
    pants = palette["pants"]
    boots = palette["boots"]

    body_w = int(round(10 * build))
    body_x = cx - body_w // 2
    head_r = max(4, int(round(6 * min(1.25, build))))
    head_y = 12 + bob
    torso_y = 18 + bob
    torso_h = 11
    leg_top = torso_y + torso_h

    if down or up:
        # Legs and boots, one foot forward on odd frames.
        left_y = leg_top
        right_y = leg_top
        if not up:
            img.rect(cx - 4, left_y, 3, 7, pants)
            img.rect(cx + 1, right_y, 3, 7, pants)
            img.rect(cx - 5, left_y + 6 + max(0, stride), 4, 3, boots)
            img.rect(cx + 1, right_y + 6 + max(0, -stride), 4, 3, boots)
        else:
            img.rect(cx - 4, left_y, 3, 8, cloth_d)
            img.rect(cx + 1, right_y, 3, 8, cloth_d)
            img.rect(cx - 5, left_y + 7 + max(0, stride), 4, 3, boots)
            img.rect(cx + 1, right_y + 7 + max(0, -stride), 4, 3, boots)
        # Torso tunic / cloak.
        img.rect(body_x, torso_y, body_w, torso_h, cloth)
        img.rect(body_x, torso_y, max(2, body_w // 3), torso_h, cloth_l)
        img.rect(body_x + body_w - max(2, body_w // 4), torso_y, max(2, body_w // 4), torso_h, cloth_d)
        img.rect(body_x, torso_y + torso_h - 2, body_w, 2, accent)
        if not up:
            # Belt buckle and chest highlight.
            img.rect(cx - 1, torso_y + torso_h - 3, 3, 3, accent)
            img.rect(cx - 2, torso_y + 2, 4, 2, cloth_l)
        else:
            # Back cloak seam.
            img.rect(cx - 1, torso_y + 1, 2, torso_h - 2, cloth_d)
        # Arms.
        arm_swing = stride
        img.rect(body_x - 4, torso_y + 1, 4, 7, cloth_d)
        img.rect(body_x + body_w, torso_y + 1, 4, 7, cloth_d)
        img.rect(body_x - 3, torso_y + 7 + max(0, arm_swing), 3, 4, skin)
        img.rect(body_x + body_w, torso_y + 7 + max(0, -arm_swing), 3, 4, skin)
        # Head.
        img.ellipse(cx, head_y, head_r, head_r + 1, skin)
        img.ellipse(cx, head_y - 2, head_r + 1, head_r - 1, hair)
        if down:
            img.rect(cx - head_r + 2, head_y - 2, head_r * 2 - 4, 2, hair_l)
            img.rect(cx - 3, head_y + 1, 2, 2, rgba("#231a1c"))
            img.rect(cx + 2, head_y + 1, 2, 2, rgba("#231a1c"))
            img.rect(cx - 1, head_y + 4, 3, 1, skin_d)
        else:
            img.rect(cx - 2, head_y - 1, 4, 2, hair_l)
            img.rect(cx - 3, head_y + 2, head_r * 2 - 4, 3, hair)
        img.outline(OUTLINE)
        return img

    # Profile (right), then mirror for left.
    img.rect(cx - 2, leg_top, 3, 8, pants)
    img.rect(cx + 1, leg_top, 3, 8, pants)
    img.rect(cx - 4 + stride, leg_top + 7, 5, 3, boots)
    img.rect(cx + 1 - stride, leg_top + 7, 5, 3, boots)
    img.rect(body_x + 1, torso_y, max(6, body_w - 2), torso_h, cloth)
    img.rect(body_x + 1, torso_y, 3, torso_h, cloth_l)
    img.rect(body_x + body_w - 3, torso_y, 3, torso_h, cloth_d)
    img.rect(body_x + 1, torso_y + torso_h - 2, body_w - 1, 2, accent)
    # Leading and trailing arm.
    img.rect(cx, torso_y + 2, 5 + max(0, -stride), 4, cloth_d)
    img.rect(cx + 4 + max(0, -stride), torso_y + 5, 3, 4, skin)
    img.rect(cx - 4 - max(0, stride), torso_y + 2, 4, 5, cloth_d)
    img.rect(cx - 5 - max(0, stride), torso_y + 6, 3, 3, skin)
    # Head profile looking right.
    img.ellipse(cx + 1, head_y, head_r - 1, head_r + 1, skin)
    img.ellipse(cx - 1, head_y - 1, head_r, head_r, hair)
    img.rect(cx + 4, head_y + 1, 2, 2, rgba("#231a1c"))
    img.rect(cx + 5, head_y + 3, 2, 2, skin_d)
    img.rect(cx - 2, head_y - 4, 5, 2, hair_l)
    img.outline(OUTLINE)
    return img.flip_x() if direction == 1 else img


def make_hero():
    palette = {
        "skin": rgba("#e9b98f"), "skin_d": rgba("#bf8a5f"),
        "hair": rgba("#4f3322"), "hair_l": rgba("#7a5030"),
        "cloth": rgba("#2f7892"), "cloth_d": rgba("#1d4a5d"), "cloth_l": rgba("#57a6bd"),
        "accent": rgba("#e6b54c"), "pants": rgba("#2a3145"), "boots": rgba("#503a2a"),
    }
    frames = []
    for direction in range(4):
        for frame in range(4):
            cell = humanoid_base(32, 40, direction, frame, palette, 1.0)
            # Sword held in the leading hand, red scarf fluttering behind.
            if direction == 0:
                cell.rect(24, 16, 2, 16, rgba("#cfd9e6"))
                cell.rect(22, 29, 6, 2, rgba("#e6b54c"))
                cell.rect(12, 18, 8, 2, rgba("#c94445"))
            elif direction == 2:
                cell.rect(24, 14, 2, 16, rgba("#cfd9e6"))
                cell.rect(22, 27, 6, 2, rgba("#e6b54c"))
                cell.rect(11, 18, 12, 3, rgba("#c94445"))
                cell.rect(14, 20, 6, 2, rgba("#9e2f36"))
            elif direction == 3:
                cell.rect(23, 16, 2, 15, rgba("#cfd9e6"))
                cell.rect(21, 29, 6, 2, rgba("#e6b54c"))
                cell.rect(8, 18, 7, 2, rgba("#c94445"))
            else:
                cell.rect(7, 16, 2, 15, rgba("#cfd9e6"))
                cell.rect(5, 29, 6, 2, rgba("#e6b54c"))
                cell.rect(17, 18, 7, 2, rgba("#c94445"))
            frames.append(cell)
    return sheet(frames, 32, 40, 4, 4)


def draw_monster_cell(kind, direction, frame):
    cell_w, cell_h = (24, 24) if kind == "rat" else (48, 56) if kind == "boss" else (32, 40)
    img = Img(cell_w, cell_h)
    cx = cell_w // 2
    bob = (0, -1, 0, 1)[frame % 4]
    stride = (0, 1, 0, -1)[frame % 4]
    down, up, right = direction == 0, direction == 2, direction == 3

    if kind == "rat":
        fur = rgba("#7b6a5f")
        fur_l = rgba("#a38e7d")
        fur_d = rgba("#4b3d39")
        pink = rgba("#d98c96")
        eye = rgba("#ff5650")
        img.ellipse(cx - 1 + stride, 15 + bob, 7, 5, fur)
        img.ellipse(cx + 5 + stride, 12 + bob, 4, 4, fur)
        img.ellipse(cx + 8 + stride, 11 + bob, 2, 2, pink)
        img.rect(cx + 6 + stride, 13 + bob, 2, 2, rgba("#1a1418"))
        if right:
            img.put(cx + 7 + stride, 11 + bob, eye)
        elif not up:
            img.put(cx + 5 + stride, 11 + bob, eye)
        img.line(cx - 8 + stride, 16 + bob, cx - 12 - stride, 13 + bob, pink)
        img.line(cx - 12 - stride, 13 + bob, cx - 14, 16, pink)
        img.rect(cx - 5, 19, 2, 3, fur_d)
        img.rect(cx + 2, 19, 2, 3, fur_d)
        img.outline(OUTLINE)
        return img.flip_x() if direction == 1 else img

    if kind == "goblin":
        skin, skin_d, skin_l = rgba("#79b85a"), rgba("#3f7a35"), rgba("#b5e389")
        rags, rag_d, accent = rgba("#6c4d32"), rgba("#463120"), rgba("#d8a64c")
        cell = humanoid_base(32, 40, direction, frame, {
            "skin": skin, "skin_d": skin_d, "hair": rags, "hair_l": accent,
            "cloth": rags, "cloth_d": rag_d, "cloth_l": accent, "accent": accent,
            "pants": rag_d, "boots": rag_d}, 0.86)
        # Pointed ears, red/yellow eyes, jagged dagger, slightly larger head.
        if down:
            cell.rect(4, 12 + bob, 4, 2, skin)
            cell.rect(24, 12 + bob, 4, 2, skin)
            cell.rect(12, 13 + bob, 2, 2, rgba("#ffd45c"))
            cell.rect(18, 13 + bob, 2, 2, rgba("#ffd45c"))
            cell.rect(24, 23, 2, 12, rgba("#cfd8e3"))
            cell.rect(23, 24, 4, 2, accent)
        elif up:
            cell.rect(4, 12 + bob, 4, 2, skin)
            cell.rect(24, 12 + bob, 4, 2, skin)
            cell.rect(23, 21, 2, 13, rgba("#cfd8e3"))
        elif right:
            cell.rect(25, 14 + bob, 3, 2, skin)
            cell.rect(19, 13 + bob, 2, 2, rgba("#ffd45c"))
            cell.rect(23, 23, 5, 2, rgba("#cfd8e3"))
            cell.rect(25, 21, 2, 3, accent)
        else:
            cell.rect(4, 14 + bob, 3, 2, skin)
            cell.rect(11, 13 + bob, 2, 2, rgba("#ffd45c"))
            cell.rect(4, 23, 5, 2, rgba("#cfd8e3"))
            cell.rect(5, 21, 2, 3, accent)
        return cell

    if kind == "skeleton":
        bone, bone_d, bone_l = rgba("#e8e2cf"), rgba("#b1a88f"), rgba("#fffbea")
        rust, rust_d = rgba("#9c6a4a"), rgba("#5d3d32")
        cell = Img(32, 40)
        # Legs and pelvis.
        cell.rect(cx - 4, 28, 2, 8, bone)
        cell.rect(cx + 2, 28, 2, 8, bone)
        cell.rect(cx - 5, 34 + max(0, stride), 4, 2, bone_d)
        cell.rect(cx + 2, 34 + max(0, -stride), 4, 2, bone_d)
        cell.rect(cx - 4, 27, 8, 3, bone_d)
        # Ribcage.
        cell.rect(cx - 3, 19 + bob, 6, 8, bone)
        for ry in range(21, 27, 2):
            cell.rect(cx - 4, ry + bob, 8, 1, bone_d)
        cell.rect(cx - 1, 20 + bob, 2, 7, bone_l)
        # Arms.
        cell.rect(cx - 7, 20 + bob, 3, 7 + max(0, stride), bone)
        cell.rect(cx + 4, 20 + bob, 3, 7 + max(0, -stride), bone)
        # Skull.
        cell.ellipse(cx, 13 + bob, 6, 6, bone)
        cell.rect(cx - 3, 12 + bob, 2, 2, rgba("#201b1c"))
        cell.rect(cx + 1, 12 + bob, 2, 2, rgba("#201b1c"))
        cell.rect(cx - 2, 17 + bob, 4, 2, bone_d)
        cell.rect(cx - 3, 16 + bob, 1, 2, bone_l)
        # Rusty blade + small round shield.
        cell.rect(24, 17 + bob, 2, 14, rust)
        cell.rect(22, 18 + bob, 6, 2, rust_d)
        if down or right:
            cell.ellipse(7, 25, 4, 4, rgba("#707a88"))
            cell.ellipse(7, 25, 2, 2, rgba("#3c4552"))
        if up:
            cell.rect(cx + 4, 20, 8, 5, rgba("#707a88"))
        cell.outline(OUTLINE)
        return cell.flip_x() if direction == 1 else cell

    if kind == "cultist":
        robe, robe_d, robe_l = rgba("#5c2d7c"), rgba("#301743"), rgba("#8e57b3")
        gold, glow = rgba("#e5b95c"), rgba("#ff80fa")
        cell = Img(32, 40)
        sway = (0, 1, 0, -1)[frame % 4]
        # Robe body, flared bottom.
        cell.rect(12, 21 + bob, 8, 13, robe)
        cell.rect(10 + max(0, sway), 30 + bob, 12, 6, robe_d)
        cell.rect(13, 22 + bob, 3, 11, robe_l)
        cell.rect(11, 32 + bob, 10, 2, gold)
        # Sleeves and hands.
        cell.rect(8 + max(0, sway), 22 + bob, 5, 9, robe_d)
        cell.rect(19 - max(0, sway), 22 + bob, 5, 9, robe_d)
        cell.rect(8 + max(0, sway), 30 + bob, 3, 3, rgba("#d8b08c"))
        # Hood and dark face void with glowing eyes.
        cell.ellipse(cx, 14 + bob, 7, 8, robe)
        cell.ellipse(cx + 1, 15 + bob, 4, 5, robe_d)
        if down:
            cell.rect(cx - 2, 14 + bob, 2, 2, glow)
            cell.rect(cx + 2, 14 + bob, 2, 2, glow)
        elif right:
            cell.rect(cx + 3, 14 + bob, 2, 2, glow)
        # Staff with orb.
        sx = 25 if not (direction == 1) else 6
        cell.rect(sx, 13 + bob, 2, 23, rgba("#6a4a2e"))
        cell.ellipse(sx + 1, 11 + bob, 3, 3, rgba("#a54ad6"))
        cell.ellipse(sx + 1, 10 + bob, 1, 1, glow)
        cell.outline(OUTLINE)
        return cell.flip_x() if direction == 1 else cell

    if kind == "wraith":
        ghost, ghost_d, ghost_l = rgba("#62cfe0", 230), rgba("#28658f", 210), rgba("#c5f6ff", 235)
        eye = rgba("#f2ffff")
        cell = Img(32, 40)
        float_y = (0, -2, 0, 2)[frame % 4]
        cell.ellipse(cx, 16 + float_y, 8, 9, ghost)
        cell.ellipse(cx, 13 + float_y, 6, 6, ghost_l)
        cell.ellipse(cx, 15 + float_y, 4, 5, ghost_d)
        # Tattered spectral tail.
        for tx in range(cx - 7, cx + 8, 3):
            tail = 3 + ((tx + frame * 2) % 4)
            cell.rect(tx, 23 + float_y, 3, 8 + tail, ghost if tx % 2 else ghost_d)
        # Arms reaching out.
        cell.rect(4, 18 + float_y, 6, 3, ghost_l)
        cell.rect(22, 18 + float_y, 6, 3, ghost_l)
        cell.rect(3, 17 + float_y, 3, 2, ghost_d)
        cell.rect(26, 17 + float_y, 3, 2, ghost_d)
        if down or right:
            cell.rect(cx - 2, 14 + float_y, 2, 2, eye)
            if down:
                cell.rect(cx + 2, 14 + float_y, 2, 2, eye)
        cell.outline(rgba("#12364f", 220))
        return cell.flip_x() if direction == 1 else cell

    if kind == "brute":
        skin, skin_d, skin_l = rgba("#c45d42"), rgba("#7e3528"), rgba("#ed9169")
        armor, armor_d = rgba("#555d6b"), rgba("#2d323d")
        horn = rgba("#e9dcc2")
        club, club_d = rgba("#7a5a3d"), rgba("#4b3524")
        cell = humanoid_base(32, 40, direction, frame, {
            "skin": skin, "skin_d": skin_d, "hair": armor_d, "hair_l": armor_d,
            "cloth": armor, "cloth_d": armor_d, "cloth_l": skin_l,
            "accent": rgba("#d7a54a"), "pants": armor_d, "boots": rgba("#3a2c26")}, 1.38)
        cell.ellipse(cx, 12 + bob, 7, 6, skin)
        cell.rect(cx - 4, 9 + bob, 3, 4, horn)
        cell.rect(cx + 2, 9 + bob, 3, 4, horn)
        if down:
            cell.rect(cx - 3, 12 + bob, 2, 2, rgba("#ffd65c"))
            cell.rect(cx + 2, 12 + bob, 2, 2, rgba("#ffd65c"))
            cell.rect(cx - 2, 15 + bob, 2, 2, white if False else rgba("#f0e4ce"))
        elif right:
            cell.rect(cx + 3, 12 + bob, 2, 2, rgba("#ffd65c"))
        # Iron pauldron and large club.
        cell.ellipse(8, 22 + bob, 4, 4, armor)
        cell.ellipse(8, 22 + bob, 2, 2, armor_d)
        club_x = 25 if direction != 1 else 5
        cell.rect(club_x, 14 + bob, 3, 20, club)
        cell.rect(club_x - 1, 12 + bob, 5, 5, club_d)
        cell.outline(OUTLINE)
        return cell.flip_x() if direction == 1 else cell

    # Boss: obsidian armored lich with a crown, cape and glowing core.
    armor, armor_d, armor_l = rgba("#31263e"), rgba("#17111f"), rgba("#5a4774")
    trim, core = rgba("#efc05a"), rgba("#ff5d3c")
    cape, cape_d = rgba("#7f2038"), rgba("#481223")
    cell = Img(48, 56)
    bx = 24
    by = 4 + bob
    # Tattered cape behind.
    for sx in (-15, -9, -3, 3, 9, 15):
        if down or up:
            cell.rect(bx + sx - 2, 22 + by, 4, 24 + (abs(sx) % 3) * 3, cape if sx % 2 else cape_d)
    if right or direction == 1:
        cell.rect(bx - 16, 20 + by, 10, 26, cape_d)
    # Legs and armored boots.
    cell.rect(bx - 8, 40 + by, 6, 10, armor_d)
    cell.rect(bx + 2, 40 + by, 6, 10, armor_d)
    cell.rect(bx - 9, 47 + by, 8, 4, armor)
    cell.rect(bx + 1, 47 + by, 8, 4, armor)
    # Torso plate with glowing core.
    cell.rect(bx - 11, 24 + by, 22, 19, armor)
    cell.rect(bx - 9, 26 + by, 18, 4, armor_l)
    cell.rect(bx - 7, 31 + by, 14, 3, trim)
    cell.ellipse(bx, 38 + by, 4, 4, core)
    cell.ellipse(bx, 37 + by, 2, 2, rgba("#ffe6a8"))
    # Pauldrons and arms.
    cell.ellipse(bx - 13, 27 + by, 6, 5, armor_l)
    cell.ellipse(bx + 13, 27 + by, 6, 5, armor_l)
    cell.rect(bx - 17, 31 + by, 5, 13, armor_d)
    cell.rect(bx + 12, 31 + by, 5, 13, armor_d)
    # Horned skull head.
    cell.ellipse(bx, 16 + by, 8, 8, armor_l)
    cell.ellipse(bx, 17 + by, 5, 5, rgba("#cfc1ab"))
    cell.rect(bx - 3, 15 + by, 2, 2, rgba("#1b1420"))
    cell.rect(bx + 2, 15 + by, 2, 2, rgba("#1b1420"))
    cell.rect(bx - 2, 20 + by, 4, 1, armor_d)
    # Crown horns and tips.
    cell.line(bx - 7, 11 + by, bx - 12, 3 + by, trim, 2)
    cell.line(bx + 7, 11 + by, bx + 12, 3 + by, trim, 2)
    cell.rect(bx - 5, 7 + by, 10, 4, trim)
    cell.put(bx - 8, 4 + by, core)
    cell.put(bx + 8, 4 + by, core)
    cell.put(bx, 5 + by, core)
    # Scythe.
    if right or direction == 0:
        cell.rect(bx + 17, 8 + by, 3, 42, armor_d)
        cell.line(bx + 18, 8 + by, bx + 9, 4 + by, rgba("#d8d2e2"), 3)
    else:
        cell.rect(bx - 19, 8 + by, 3, 42, armor_d)
        cell.line(bx - 18, 8 + by, bx - 9, 4 + by, rgba("#d8d2e2"), 3)
    cell.outline(OUTLINE)
    return cell.flip_x() if direction == 1 else cell


def make_monster_sheet(kind):
    cell_w, cell_h = (24, 24) if kind == "rat" else (48, 56) if kind == "boss" else (32, 40)
    frames = []
    for direction in range(4):
        for frame in range(4):
            frames.append(draw_monster_cell(kind, direction, frame))
    return sheet(frames, cell_w, cell_h, 4, 4)


def make_glow():
    img = Img(64, 64)
    for y in range(64):
        for x in range(64):
            dx = (x - 31.5) / 31.5
            dy = (y - 31.5) / 31.5
            d = math.sqrt(dx * dx + dy * dy)
            if d < 1.0:
                a = clamp_byte((1.0 - d) ** 2.2 * 230)
                img.px[y][x] = (255, 255, 255, a)
    return img


def make_shadow():
    img = Img(32, 16)
    for y in range(16):
        for x in range(32):
            dx = (x - 15.5) / 15.5
            dy = (y - 7.5) / 7.5
            d = dx * dx + dy * dy
            if d < 1.0:
                img.px[y][x] = (8, 8, 14, clamp_byte((1.0 - d) * 130))
    return img


def make_tile_sheet(theme):
    palettes = {
        "cellar": (rgba("#24392d"), rgba("#1a2b22"), rgba("#3a5844"), rgba("#7b9b6c"), rgba("#101c17")),
        "flooded": (rgba("#173347"), rgba("#102536"), rgba("#2d5d78"), rgba("#72b7cf"), rgba("#091723")),
        "ember": (rgba("#3c211f"), rgba("#291514"), rgba("#6b3730"), rgba("#f1834c"), rgba("#180b0b")),
        "throne": (rgba("#251e35"), rgba("#171225"), rgba("#49396c"), rgba("#b393ef"), rgba("#0d0918")),
    }
    base, dark, light, accent, deepest = palettes[theme]
    img = Img(48 * 4, 48)
    for variant in range(2):
        floor = Img(48, 48)
        floor.rect(0, 0, 48, 48, dark)
        for ty in range(2):
            for tx in range(2):
                ox = tx * 24 + (variant * 4 if ty % 2 else 0) - 3
                oy = ty * 24
                floor.rect(ox, oy + 1, 28, 22, base)
                floor.rect(ox, oy + 1, 28, 2, light)
                floor.rect(ox, oy + 21, 28, 2, deepest)
                floor.line(ox + 3, oy + 7, ox + 12 + variant * 5, oy + 6, light, 1)
                floor.line(ox + 14, oy + 17, ox + 24, oy + 15, dark, 1)
        if theme == "cellar":
            floor.ellipse(12 + variant * 18, 15, 9, 5, rgba("#385b3e", 170))
            floor.rect(8 + variant * 22, 40, 2, 4, rgba("#9cb17b"))
            floor.rect(6 + variant * 22, 38, 6, 2, rgba("#7ea367"))
            floor.ellipse(35 - variant * 8, 35, 5, 3, rgba("#3d6144", 180))
        elif theme == "flooded":
            floor.ellipse(14 + variant * 17, 30, 13, 6, rgba("#2f8db0", 120))
            floor.line(5 + variant * 18, 29, 24 + variant * 15, 29, rgba("#98e4f4", 150), 1)
            floor.line(10 + variant * 12, 34, 20 + variant * 12, 34, rgba("#76c5df", 110), 1)
        elif theme == "ember":
            for i in range(3):
                x0 = 6 + i * 12 + variant * 5
                floor.line(x0, 8, x0 + 7, 26, rgba("#ff7a3c", 190))
                floor.line(x0 + 7, 26, x0 + 2, 42, rgba("#ffb05c", 160))
            floor.ellipse(35 - variant * 10, 15, 5, 2, rgba("#ff6636", 90))
        else:
            floor.ellipse(24, 24, 11, 11, rgba("#4a356d", 130))
            floor.line(18, 24, 24, 16, accent, 1)
            floor.line(24, 16, 30, 24, accent, 1)
            floor.line(30, 24, 24, 32, accent, 1)
            floor.line(24, 32, 18, 24, accent, 1)
            floor.rect(23, 23, 2, 2, rgba("#f4dcff"))
            for i in range(6):
                floor.put((i * 11 + variant * 7) % 46 + 1, (i * 17 + variant * 9) % 46 + 1, rgba("#8d83a5", 150))
        floor.rect(0, 0, 48, 1, deepest)
        floor.rect(0, 47, 48, 1, deepest)
        img.blit(floor, variant * 48, 0)

        wall = Img(48, 48)
        wall.rect(0, 0, 48, 48, deepest)
        wall.rect(2, 2, 44, 44, dark)
        wall.rect(3, 3, 42, 40, base)
        wall.rect(4, 4, 40, 4, light)
        wall.rect(4, 40, 40, 4, deepest)
        # Stone blocks.
        for row in range(4):
            by = 9 + row * 9
            wall.rect(4, by, 40, 1, darkest_line(palettes[theme]))
            offset = 8 if row % 2 else 0
            for bx in range(offset, 44, 16):
                wall.rect(bx, by, 1, 8, darkest_line(palettes[theme]))
        if theme == "cellar":
            wall.ellipse(12 + variant * 18, 39, 8, 4, rgba("#4e7b4e", 170))
            wall.rect(30 - variant * 10, 5, 2, 7, rgba("#6f9863"))
        elif theme == "flooded":
            wall.line(6, 14 + variant * 12, 39, 17 + variant * 12, rgba("#4c91ae", 180), 2)
            wall.rect(8 + variant * 20, 4, 10, 2, rgba("#9be1ee", 150))
        elif theme == "ember":
            wall.line(10 + variant * 14, 8, 16 + variant * 14, 24, rgba("#ff8a46", 200), 2)
            wall.line(16 + variant * 14, 24, 11 + variant * 14, 39, rgba("#ffb65c", 160), 1)
        else:
            wall.line(15, 17, 33, 17, accent, 1)
            wall.line(24, 10, 24, 30, accent, 1)
            wall.ellipse(24, 20, 5, 5, rgba("#b99cff", 130))
            wall.rect(23, 19, 2, 2, rgba("#fff0d0"))
        wall.rect(0, 0, 48, 2, rgba("#d7f4ff", 35 if theme == "flooded" else 18))
        img.blit(wall, 96 + variant * 48, 0)
    return img


def darkest_line(palette):
    return palette[4]


def make_chest(opened):
    img = Img(32, 32)
    wood, wood_d, wood_l = rgba("#70482e"), rgba("#42281c"), rgba("#a06b3f")
    gold, gold_d = rgba("#f0c05a"), rgba("#9a6d27")
    img.ellipse(16, 28, 12, 3, SHADOW)
    img.rect(4, 13, 24, 15, wood)
    img.rect(4, 21, 24, 2, gold_d)
    img.rect(4, 12, 24, 3, wood_l)
    img.rect(13, 16, 6, 8, gold)
    img.rect(15, 19, 2, 3, gold_d)
    if opened:
        img.rect(5, 7, 22, 7, wood_d)
        img.rect(7, 8, 18, 4, gold)
        img.rect(8, 9, 16, 3, rgba("#fff2a8"))
        img.rect(4, 28, 24, 2, wood_d)
    else:
        img.ellipse(16, 12, 12, 6, wood_l)
        img.rect(4, 13, 24, 2, gold_d)
        img.rect(12, 8, 8, 2, gold)
    img.outline(OUTLINE)
    return img


def make_portal_sheet():
    frames = []
    for f in range(4):
        img = Img(48, 48)
        img.ellipse(24, 26, 17, 18, rgba("#322345"))
        img.ellipse(24, 26, 14, 15, rgba("#6b3d9e"))
        for i in range(4):
            ang = f * math.pi / 8 + i * math.pi / 2
            r = 9 - f * 0.7
            x = 24 + math.cos(ang) * r
            y = 26 + math.sin(ang) * r
            img.line(24, 26, x, y, rgba("#c88bff" if i % 2 else "#78d9ff"), 2)
            img.ellipse(x, y, 2, 2, rgba("#fff3c4"))
        img.ellipse(24, 26, 4 + f * 0.8, 5 + f, rgba("#fff0b0", 210))
        img.outline(rgba("#1b1226"))
        frames.append(img)
    return sheet(frames, 48, 48, 4, 1)


def make_relic_sheet():
    frames = []
    for f in range(4):
        img = Img(32, 32)
        pulse = (0, 1, 2, 1)[f]
        img.ellipse(16, 18, 9 + pulse * 0.5, 9 + pulse * 0.5, rgba("#6e3f20", 180))
        img.ellipse(16, 18, 7, 7, rgba("#2b6b50"))
        for i in range(5):
            ang = i * TAU / 5 + f * 0.25
            px = 16 + math.cos(ang) * 8
            py = 18 + math.sin(ang) * 8
            img.ellipse(px, py, 3, 3, rgba("#ffd56e"))
        img.ellipse(16, 18, 4, 4, rgba("#fff4b8"))
        img.rect(15, 24, 2, 5, rgba("#5c8e52"))
        img.outline(rgba("#20140f"))
        frames.append(img)
    return sheet(frames, 32, 32, 4, 1)


def make_coin_sheet():
    frames = []
    for f in range(4):
        img = Img(16, 16)
        w = (6, 4, 2, 4)[f]
        img.ellipse(8, 8, w + 1, 6, rgba("#9a6d27"))
        img.ellipse(8, 8, w, 5, rgba("#f4cb5e"))
        img.rect(8 - max(1, w // 2), 6, max(1, w), 4, rgba("#fff0a8"))
        img.outline(rgba("#2b1d10"))
        frames.append(img)
    return sheet(frames, 16, 16, 4, 1)


def make_potion():
    img = Img(16, 20)
    img.rect(6, 2, 4, 3, rgba("#cfd8e3"))
    img.rect(5, 5, 6, 3, rgba("#9fd7e6"))
    img.ellipse(8, 13, 5, 5, rgba("#d83d5c"))
    img.ellipse(7, 11, 2, 2, rgba("#ff9bb0"))
    img.rect(6, 6, 4, 2, rgba("#f0e4d4"))
    img.outline(rgba("#2b1420"))
    return img


def make_equipment():
    img = Img(20, 20)
    img.ellipse(10, 17, 7, 2, SHADOW)
    img.rect(4, 7, 12, 10, rgba("#5f4632"))
    img.rect(6, 5, 8, 4, rgba("#8a6545"))
    img.rect(9, 6, 2, 9, rgba("#e5b95c"))
    img.rect(4, 11, 12, 2, rgba("#3f2d21"))
    img.outline(OUTLINE)
    return img


def make_brazier_sheet():
    frames = []
    for f in range(4):
        img = Img(24, 32)
        img.rect(10, 20, 4, 10, rgba("#4b4440"))
        img.rect(6, 29, 12, 3, rgba("#2e2a2b"))
        img.ellipse(12, 18, 8, 3, rgba("#4f4a48"))
        img.rect(5, 15, 14, 4, rgba("#77716c"))
        img.rect(6, 16, 12, 1, rgba("#b1a89e"))
        flame_h = 9 + (f % 2) * 2
        img.ellipse(12, 14 - flame_h * 0.35, 5, flame_h * 0.7, rgba("#ff7b32"))
        img.ellipse(12 + (0.8 if f % 2 else -0.8), 15 - flame_h * 0.35, 3, flame_h * 0.55, rgba("#ffcf58"))
        img.ellipse(12, 16, 2, 2, rgba("#fff6c8"))
        img.outline(rgba("#1c1718"))
        frames.append(img)
    return sheet(frames, 24, 32, 4, 1)


def make_projectile_sheet(enemy):
    frames = []
    for f in range(4):
        img = Img(24, 24)
        c0 = rgba("#ff5bd6") if enemy else rgba("#62d7ff")
        c1 = rgba("#b48cff") if enemy else rgba("#d8f7ff")
        c2 = rgba("#fff0ff") if enemy else rgba("#ffffff")
        wob = (0, 1, 0, -1)[f]
        img.ellipse(12, 12, 8, 5 + wob * 0.5, c0)
        img.ellipse(11, 12, 5, 3 + wob * 0.5, c1)
        img.ellipse(10, 12, 2, 2, c2)
        img.line(4, 12 - wob, 0, 12 - wob * 2, c0, 2)
        img.line(5, 12 + wob, 1, 12 + wob * 2, c1, 1)
        img.outline(rgba("#1a1530"))
        frames.append(img)
    return sheet(frames, 24, 24, 4, 1)


def make_slash_sheet():
    frames = []
    for f in range(4):
        img = Img(64, 64)
        cx, cy = 20, 32
        radius = 18 + f * 5
        start = -0.85 + f * 0.18
        end = 0.85 - f * 0.12
        prev = None
        for i in range(15):
            t = i / 14
            ang = start + (end - start) * t
            x = cx + math.cos(ang) * radius
            y = cy + math.sin(ang) * radius * 0.85
            if prev is not None:
                img.line(prev[0], prev[1], x, y, rgba("#fff3c4", 235 - f * 35), 2 + (i % 3 == 0))
            prev = (x, y)
        for i in range(5):
            ang = start + (end - start) * i / 4
            x = cx + math.cos(ang) * (radius + 4)
            y = cy + math.sin(ang) * (radius + 4) * 0.85
            img.ellipse(x, y, 2, 2, rgba("#ffffff", 220 - f * 35))
        frames.append(img)
    return sheet(frames, 64, 64, 4, 1)


def make_logo():
    img = Img(128, 128)
    img.ellipse(64, 68, 52, 54, rgba("#140f1f"))
    img.ellipse(64, 68, 46, 48, rgba("#4b2b66"))
    img.ellipse(64, 68, 38, 40, rgba("#2d1b3e"))
    # Shield.
    for y in range(28, 102):
        half = 28 if y < 72 else int(28 * (102 - y) / 30)
        img.rect(64 - half, y, half * 2, 1, rgba("#6c4a9a"))
        img.rect(64 - half + 3, y, 4, 1, rgba("#9573c7"))
    img.rect(60, 38, 8, 50, rgba("#e6b54c"))
    img.rect(48, 64, 32, 6, rgba("#e6b54c"))
    # Dagger.
    img.ellipse(64, 72, 10, 20, rgba("#dbe7f3"))
    img.ellipse(64, 72, 5, 15, rgba("#ffffff"))
    img.rect(58, 90, 12, 4, rgba("#e6b54c"))
    img.rect(61, 94, 6, 10, rgba("#6f432c"))
    # Gem.
    img.ellipse(64, 68, 4, 4, rgba("#ff6d8f"))
    img.ellipse(64, 67, 2, 2, rgba("#ffe6a8"))
    img.outline(rgba("#140f1f"), threshold=20)
    return img


# ---------------------------------------------------------------------------
# Deterministic WAV synthesis
# ---------------------------------------------------------------------------
def samples(duration):
    return max(1, int(round(duration * RATE)))


def fade(values, attack=0.005, release=0.03):
    n = len(values)
    a = min(n, max(1, int(attack * RATE)))
    r = min(n, max(1, int(release * RATE)))
    out = list(values)
    for i in range(a):
        out[i] *= i / a
    for i in range(r):
        out[n - 1 - i] *= i / r
    return out


def tone(start_hz, end_hz, duration, volume=0.5, waveform="sine"):
    count = samples(duration)
    out = []
    phase = 0.0
    for i in range(count):
        t = i / max(1, count - 1)
        freq = start_hz + (end_hz - start_hz) * t
        phase += TAU * freq / RATE
        if waveform == "square":
            value = 1.0 if math.sin(phase) >= 0.0 else -1.0
        elif waveform == "saw":
            value = 2.0 * ((phase / TAU) % 1.0) - 1.0
        elif waveform == "triangle":
            value = 2.0 / math.pi * math.asin(math.sin(phase))
        else:
            value = math.sin(phase)
        env = min(1.0, t * 28.0) * (1.0 - t) ** 0.5
        out.append(value * env * volume)
    return fade(out)


def noise(duration, volume=0.3, roughness=0.5, seed=1, lowpass=1):
    rng = random.Random(seed)
    count = samples(duration)
    out = []
    last = 0.0
    for i in range(count):
        raw = rng.uniform(-1.0, 1.0)
        raw = raw * roughness + last * (1.0 - roughness)
        last = raw
        for _ in range(lowpass):
            raw *= 0.82
        env = max(0.0, math.sin(math.pi * i / max(1, count - 1))) ** 0.7
        out.append(raw * env * volume)
    return fade(out)


def mix(*tracks):
    length = max(len(t) for t in tracks)
    out = [0.0] * length
    for track in tracks:
        for i, value in enumerate(track):
            out[i] += value
    peak = max(1.0, max(abs(v) for v in out) * 1.05)
    return [v / peak for v in out]


def sequence(*tracks):
    out = []
    for track in tracks:
        out.extend(track)
    return out


def write_wav(relative_path, values):
    path = os.path.join(ROOT, relative_path)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    frames = bytearray()
    for value in values:
        frames.extend(struct.pack("<h", int(round(max(-1.0, min(1.0, value)) * 32767.0))))
    with wave.open(path, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(RATE)
        wav.writeframes(bytes(frames))


def make_ambience(theme):
    duration = 4.0
    count = samples(duration)
    out = []
    rng = random.Random({"cellar": 11, "flooded": 22, "ember": 33, "throne": 44}[theme])
    for i in range(count):
        t = i / RATE
        # Loop-safe periodic envelopes.
        p = t / duration
        base = 0.06 * math.sin(TAU * (2 + p) * t)
        if theme == "cellar":
            v = base + 0.035 * math.sin(TAU * 55.0 * t) + 0.02 * math.sin(TAU * 82.5 * t + 0.5)
            v += 0.02 * math.sin(TAU * 110.0 * t) * (0.5 + 0.5 * math.sin(TAU * 2 * p))
        elif theme == "flooded":
            v = base + 0.045 * math.sin(TAU * 48.0 * t) + 0.022 * math.sin(TAU * 96.0 * t + p * TAU)
            v += 0.02 * math.sin(TAU * 147.0 * t) * (0.45 + 0.55 * math.sin(TAU * 3 * p))
        elif theme == "ember":
            v = base + 0.06 * math.sin(TAU * 41.0 * t) + 0.03 * math.sin(TAU * 61.5 * t + 1.1)
            crackle = 1.0 if rng.random() < 0.003 else 0.0
            v += crackle * rng.uniform(-0.12, 0.12)
        else:
            v = base + 0.05 * math.sin(TAU * 36.7 * t) + 0.025 * math.sin(TAU * 73.4 * t + p * TAU)
            v += 0.015 * math.sin(TAU * 220.0 * t) * (0.5 + 0.5 * math.sin(TAU * 4 * p))
        edge = min(1.0, p * 40.0, (1.0 - p) * 40.0)
        out.append(v * edge)
    return out


def generate_audio():
    base = "2_Application/Alis/samples/alis.sample.rogue/src/Assets/audio/"
    write_wav(base + "sfx_footstep_0.wav", noise(0.07, 0.25, 0.35, seed=101, lowpass=2))
    write_wav(base + "sfx_footstep_1.wav", noise(0.07, 0.22, 0.4, seed=102, lowpass=2))
    write_wav(base + "sfx_goblin.wav", mix(
        sequence(tone(520, 760, 0.06, 0.4, "square"), tone(700, 420, 0.09, 0.35, "saw")),
        noise(0.12, 0.18, 0.5, seed=111)))
    write_wav(base + "sfx_skeleton.wav", mix(
        sequence(noise(0.03, 0.4, 0.7, seed=121), noise(0.04, 0.3, 0.8, seed=122)),
        tone(240, 180, 0.1, 0.25, "triangle")))
    write_wav(base + "sfx_cultist.wav", mix(
        tone(210, 150, 0.28, 0.28, "sine"), noise(0.26, 0.2, 0.25, seed=131, lowpass=3)))
    write_wav(base + "sfx_brute.wav", mix(
        tone(95, 58, 0.36, 0.5, "saw"), noise(0.34, 0.26, 0.25, seed=141, lowpass=2)))
    write_wav(base + "sfx_rat.wav", sequence(
        tone(1250, 1650, 0.045, 0.32, "square"), tone(1500, 1100, 0.055, 0.28, "square")))
    write_wav(base + "sfx_wraith.wav", mix(
        tone(420, 190, 0.34, 0.28, "sine"), tone(630, 260, 0.32, 0.16, "sine")))
    write_wav(base + "sfx_boss_ambient.wav", mix(
        tone(70, 52, 0.85, 0.45, "saw"), noise(0.8, 0.2, 0.2, seed=151, lowpass=3)))
    write_wav(base + "sfx_projectile.wav", mix(
        tone(880, 320, 0.16, 0.35, "triangle"), noise(0.14, 0.22, 0.6, seed=161)))
    for theme in ("cellar", "flooded", "ember", "throne"):
        write_wav(base + "ambience_" + theme + ".wav", make_ambience(theme))


def main():
    os.makedirs(SPRITES, exist_ok=True)
    save_bmp(os.path.join(SPRITES, "player_sheet.bmp"), make_hero())
    for kind in ("goblin", "skeleton", "cultist", "brute", "boss", "rat", "wraith"):
        save_bmp(os.path.join(SPRITES, "enemy_" + kind + ".bmp"), make_monster_sheet(kind))
    for theme in ("cellar", "flooded", "ember", "throne"):
        save_bmp(os.path.join(SPRITES, "tiles_" + theme + ".bmp"), make_tile_sheet(theme))
    save_bmp(os.path.join(SPRITES, "chest_closed.bmp"), make_chest(False))
    save_bmp(os.path.join(SPRITES, "chest_open.bmp"), make_chest(True))
    save_bmp(os.path.join(SPRITES, "exit_portal.bmp"), make_portal_sheet())
    save_bmp(os.path.join(SPRITES, "relic_bloom.bmp"), make_relic_sheet())
    save_bmp(os.path.join(SPRITES, "gold.bmp"), make_coin_sheet())
    save_bmp(os.path.join(SPRITES, "potion.bmp"), make_potion())
    save_bmp(os.path.join(SPRITES, "equipment.bmp"), make_equipment())
    save_bmp(os.path.join(SPRITES, "brazier.bmp"), make_brazier_sheet())
    save_bmp(os.path.join(SPRITES, "projectile_friendly.bmp"), make_projectile_sheet(False))
    save_bmp(os.path.join(SPRITES, "projectile_enemy.bmp"), make_projectile_sheet(True))
    save_bmp(os.path.join(SPRITES, "slash.bmp"), make_slash_sheet())
    save_bmp(os.path.join(SPRITES, "glow.bmp"), make_glow())
    save_bmp(os.path.join(SPRITES, "shadow.bmp"), make_shadow())
    save_bmp(os.path.join(SPRITES, "logo.bmp"), make_logo())
    save_bmp(os.path.join(ASSETS, "icon", "app.bmp"), make_logo())
    generate_audio()
    print("Generated Rogue sprites, tiles, effects and ambience in", SPRITES)


if __name__ == "__main__":
    main()
