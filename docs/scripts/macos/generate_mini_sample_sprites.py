#!/usr/bin/env python3
"""Give the remaining minimal samples their own original pixel-art sprites.

Generates Pong paddles/ball/logo/court emblem, Snake head/body/tail/food/logo and the base
sample emblem, plus unique app icons, so no sample depends on a generic shared bitmap.
Usage: python3 docs/scripts/macos/generate_mini_sample_sprites.py
"""
from __future__ import annotations

import math
import os
import struct

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
SAMPLES = os.path.join(ROOT, "2_Application", "Alis", "samples")
TAU = math.pi * 2.0


def rgba(hex_color, a=255):
    h = hex_color.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


class Img:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.px = [[(0, 0, 0, 0) for _ in range(w)] for _ in range(h)]

    def put(self, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y][x] = c

    def rect(self, x, y, w, h, c):
        for yy in range(int(round(y)), int(round(y + h))):
            for xx in range(int(round(x)), int(round(x + w))):
                self.put(xx, yy, c)

    def ellipse(self, cx, cy, rx, ry, c):
        for y in range(int(cy - ry), int(cy + ry) + 1):
            for x in range(int(cx - rx), int(cx + rx) + 1):
                dx = (x - cx) / max(0.1, rx)
                dy = (y - cy) / max(0.1, ry)
                if dx * dx + dy * dy <= 1.0:
                    self.put(x, y, c)

    def line(self, x0, y0, x1, y1, c, t=1):
        steps = max(1, int(max(abs(x1 - x0), abs(y1 - y0))))
        for i in range(steps + 1):
            f = i / steps
            x = x0 + (x1 - x0) * f
            y = y0 + (y1 - y0) * f
            if t <= 1:
                self.put(x, y, c)
            else:
                self.rect(x - t / 2, y - t / 2, t, t, c)

    def outline(self, c):
        solid = [[self.px[y][x][3] > 100 for x in range(self.w)] for y in range(self.h)]
        edges = []
        for y in range(self.h):
            for x in range(self.w):
                if not solid[y][x]:
                    continue
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < self.w and 0 <= ny < self.h and not solid[ny][nx]:
                        edges.append((nx, ny))
        for x, y in edges:
            self.px[y][x] = c


def save_bmp(path, img):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = bytearray()
    for y in range(img.h - 1, -1, -1):
        for x in range(img.w):
            r, g, b, a = img.px[y][x]
            data.extend((b, g, r, a))
    hdr = bytearray(54)
    hdr[0:2] = b"BM"
    struct.pack_into("<I", hdr, 2, 54 + len(data))
    struct.pack_into("<I", hdr, 10, 54)
    struct.pack_into("<I", hdr, 14, 40)
    struct.pack_into("<i", hdr, 18, img.w)
    struct.pack_into("<i", hdr, 22, img.h)
    struct.pack_into("<H", hdr, 26, 1)
    struct.pack_into("<H", hdr, 28, 32)
    struct.pack_into("<I", hdr, 34, len(data))
    with open(path, "wb") as fh:
        fh.write(hdr)
        fh.write(data)


def pong_logo():
    img = Img(128, 128)
    img.ellipse(64, 64, 60, 60, rgba("#0b1224"))
    img.ellipse(64, 64, 54, 54, rgba("#162a4a"))
    for x in range(64, 120, 8):
        img.rect(x, 12, 3, 104, rgba("#2a5478", 160))
    img.rect(28, 30, 12, 68, rgba("#6de2ff"))
    img.rect(31, 34, 6, 60, rgba("#d8f8ff"))
    img.rect(88, 30, 12, 68, rgba("#ff9a6c"))
    img.rect(91, 34, 6, 60, rgba("#ffe0c4"))
    img.ellipse(64, 64, 11, 11, rgba("#fff4c8"))
    img.ellipse(64, 64, 7, 7, rgba("#ffe28a"))
    img.rect(60, 60, 8, 8, rgba("#ffffff"))
    for i in range(8):
        a = i * TAU / 8
        img.rect(64 + math.cos(a) * 20 - 1, 64 + math.sin(a) * 20 - 1, 2, 2, rgba("#ffd778", 180))
    img.outline(rgba("#060a14"))
    return img


def pong_ball():
    img = Img(24, 24)
    for y in range(24):
        for x in range(24):
            d = math.sqrt((x - 11.5) ** 2 + (y - 11.5) ** 2) / 11.5
            if d < 1.0:
                col = rgba("#fff6d8") if d < 0.45 else rgba("#ffd778") if d < 0.72 else rgba("#ff9a4e", int(210 * (1 - d)))
                img.px[y][x] = col
    img.ellipse(10, 9, 4, 3, rgba("#ffffff"))
    return img


def pong_paddle(left):
    img = Img(24, 116)
    c0 = rgba("#58d8ff") if left else rgba("#ff8c5e")
    c1 = rgba("#bff4ff") if left else rgba("#ffd6bc")
    c2 = rgba("#1d6a94") if left else rgba("#9e4127")
    img.rect(2, 10, 20, 96, c2)
    img.rect(4, 6, 16, 104, c0)
    img.rect(7, 9, 6, 96, c1)
    img.rect(6, 2, 12, 6, c2)
    img.rect(6, 108, 12, 6, c2)
    img.rect(4, 20, 16, 2, rgba("#ffffff", 180))
    img.outline(rgba("#06101f"))
    return img


def pong_emblem():
    img = Img(96, 96)
    img.ellipse(48, 48, 40, 40, rgba("#21486c", 150))
    img.ellipse(48, 48, 33, 33, rgba("#0d1c30", 190))
    img.ellipse(48, 48, 22, 22, rgba("#3c7ea8", 130))
    img.rect(44, 10, 8, 76, rgba("#4c8fb8", 170))
    img.rect(10, 44, 76, 8, rgba("#4c8fb8", 170))
    return img


def snake_logo():
    img = Img(128, 128)
    img.ellipse(64, 64, 60, 60, rgba("#08160f"))
    img.ellipse(64, 64, 53, 53, rgba("#123322"))
    img.ellipse(64, 74, 32, 22, rgba("#45a85c"))
    img.ellipse(64, 64, 22, 19, rgba("#6fd07a"))
    img.ellipse(78, 48, 17, 15, rgba("#5fc36e"))
    img.ellipse(83, 43, 6, 6, rgba("#ffe46e"))
    img.ellipse(84, 43, 3, 5, rgba("#1a1a12"))
    img.line(93, 52, 104, 54, rgba("#ff5c6c"), 2)
    img.line(104, 54, 108, 50, rgba("#ff5c6c"), 2)
    # Coiled tail.
    for i in range(6):
        img.ellipse(44 + i * 8, 84 - i * 2, 5 - i * 0.5, 4, rgba("#2f8447"))
    img.ellipse(42, 42, 9, 9, rgba("#d83d4c"))
    img.ellipse(39, 39, 3, 3, rgba("#ff9aa4"))
    img.rect(41, 31, 2, 6, rgba("#5d8a3e"))
    img.ellipse(44, 31, 4, 2, rgba("#7fc45a"))
    img.outline(rgba("#04100a"))
    return img


def snake_head():
    img = Img(32, 32)
    img.ellipse(14, 16, 12, 10, rgba("#53b565"))
    img.ellipse(21, 16, 8, 8, rgba("#6bd079"))
    img.ellipse(11, 11, 3, 2, rgba("#87e494"))
    img.rect(20, 13, 5, 3, rgba("#ffffff"))
    img.rect(22, 13, 3, 2, rgba("#161614"))
    img.line(28, 19, 32, 18, rgba("#ff5a6a"), 1)
    img.line(28, 19, 32, 21, rgba("#ff5a6a"), 1)
    img.outline(rgba("#0c3018"))
    return img


def snake_body():
    img = Img(32, 32)
    img.ellipse(16, 16, 13, 12, rgba("#3f9952"))
    img.ellipse(15, 14, 10, 9, rgba("#64c573"))
    img.ellipse(12, 11, 5, 3, rgba("#8be095"))
    for ex, ey in ((10, 20), (17, 21), (22, 13)):
        img.ellipse(ex, ey, 2, 2, rgba("#2f7b42"))
    img.outline(rgba("#0c3018"))
    return img


def snake_tail():
    img = Img(32, 32)
    points = [(4, 16), (8, 12), (14, 10), (22, 10), (28, 16), (22, 22), (14, 22), (8, 20)]
    for i in range(len(points) - 1):
        img.line(points[i][0], points[i][1], points[i + 1][0], points[i + 1][1], rgba("#3f9952"), 7)
    img.line(12, 14, 22, 14, rgba("#6fd07a"), 3)
    img.outline(rgba("#0c3018"))
    return img


def snake_food():
    img = Img(32, 32)
    img.ellipse(16, 18, 10, 10, rgba("#c92e46"))
    img.ellipse(14, 16, 7, 7, rgba("#ef4a62"))
    img.ellipse(11, 13, 3, 3, rgba("#ffb2bc"))
    img.rect(15, 5, 2, 6, rgba("#5d8a3e"))
    img.ellipse(20, 7, 5, 2, rgba("#7fc45a"))
    img.outline(rgba("#3c1018"))
    return img


def empty_emblem():
    img = Img(64, 64)
    img.ellipse(32, 32, 29, 29, rgba("#101927"))
    img.ellipse(32, 32, 25, 25, rgba("#1b3049"))
    c = rgba("#ffd27a")
    # Stylised A / health check mark.
    img.line(20, 46, 32, 16, c, 4)
    img.line(44, 46, 32, 16, c, 4)
    img.line(25, 36, 39, 36, c, 3)
    img.ellipse(32, 16, 3, 3, rgba("#8ce8ff"))
    img.line(14, 50, 50, 50, rgba("#59c7e8"), 2)
    for i in range(6):
        a = i * TAU / 6
        img.ellipse(32 + math.cos(a) * 23, 32 + math.sin(a) * 23, 2, 2, rgba("#6fd7f5"))
    img.outline(rgba("#07101c"))
    return img


def main():
    pong = os.path.join(SAMPLES, "alis.sample.pong", "src", "Assets")
    pong_sprites = os.path.join(pong, "sprites")
    logo = pong_logo()
    save_bmp(os.path.join(pong_sprites, "pong_logo.bmp"), logo)
    save_bmp(os.path.join(pong, "app.bmp"), logo)
    save_bmp(os.path.join(pong_sprites, "pong_ball.bmp"), pong_ball())
    save_bmp(os.path.join(pong_sprites, "pong_paddle_left.bmp"), pong_paddle(True))
    save_bmp(os.path.join(pong_sprites, "pong_paddle_right.bmp"), pong_paddle(False))
    save_bmp(os.path.join(pong_sprites, "pong_court_emblem.bmp"), pong_emblem())

    snake = os.path.join(SAMPLES, "alis.sample.snake", "src", "Assets")
    snake_sprites = os.path.join(snake, "sprites")
    logo = snake_logo()
    save_bmp(os.path.join(snake_sprites, "snake_logo.bmp"), logo)
    save_bmp(os.path.join(snake, "app.bmp"), logo)
    save_bmp(os.path.join(snake_sprites, "snake_head.bmp"), snake_head())
    save_bmp(os.path.join(snake_sprites, "snake_body.bmp"), snake_body())
    save_bmp(os.path.join(snake_sprites, "snake_tail.bmp"), snake_tail())
    save_bmp(os.path.join(snake_sprites, "snake_food.bmp"), snake_food())

    empty = os.path.join(SAMPLES, "alis.sample.empty", "src", "Assets")
    emblem = empty_emblem()
    save_bmp(os.path.join(empty, "sprites", "empty_emblem.bmp"), emblem)
    save_bmp(os.path.join(empty, "app.bmp"), emblem)
    print("Generated Pong, Snake and Empty sprites.")


if __name__ == "__main__":
    main()
