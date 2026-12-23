#!/usr/bin/env python3
"""Deterministic, themed tile layouts for every campaign, custom and special map.

Every mission gets its own map id, dimensions and hand-tuned tile layout so
custom battles no longer share templates and campaign maps keep their faction
geography. Layouts only use the simulation symbols: '.' grass, ',' dirt/sand,
'f' forest floor (all walkable), '#' rock and '~' water (blocked).
"""
import math
import random

WALKABLE = ".,f"


def grid(w, h, fill="."):
    return [[fill for _ in range(w)] for _ in range(h)]


def put(g, x, y, ch):
    if 0 <= y < len(g) and 0 <= x < len(g[0]):
        g[y][x] = ch


def fill_rect(g, x, y, w, h, ch):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            put(g, xx, yy, ch)


def fill_ellipse(g, cx, cy, rx, ry, ch):
    for yy in range(int(cy - ry), int(cy + ry) + 1):
        for xx in range(int(cx - rx), int(cx + rx) + 1):
            if ((xx - cx) / max(1e-3, rx)) ** 2 + ((yy - cy) / max(1e-3, ry)) ** 2 <= 1.0:
                put(g, xx, yy, ch)


def stroke_tiles(g, x0, y0, x1, y1, radius, ch):
    steps = max(abs(x1 - x0), abs(y1 - y0)) * 2 + 1
    for i in range(steps + 1):
        t = i / float(steps)
        cx = int(round(x0 + (x1 - x0) * t))
        cy = int(round(y0 + (y1 - y0) * t))
        for dy in range(-radius, radius + 1):
            for dx in range(-radius, radius + 1):
                if dx * dx + dy * dy <= radius * radius + 1:
                    put(g, cx + dx, cy + dy, ch)


def stroke_path(g, x0, y0, x1, y1, ch=",", wide=True):
    """Draws a one or two tile wide road segment on walkable terrain."""
    steps = max(abs(x1 - x0), abs(y1 - y0))
    if steps == 0:
        put(g, x0, y0, ch)
        return
    for i in range(steps + 1):
        t = i / float(steps)
        cx = int(round(x0 + (x1 - x0) * t))
        cy = int(round(y0 + (y1 - y0) * t))
        if wide:
            for dx, dy in ((0, 0), (1, 0), (0, 1)):
                if g[cy + dy][cx + dx] in ".,":
                    put(g, cx + dx, cy + dy, ch)
        else:
            if g[cy][cx] in ".,":
                put(g, cx, cy, ch)


def road(g, points, ch=",", wide=True):
    for i in range(len(points) - 1):
        x0, y0 = points[i]
        x1, y1 = points[i + 1]
        stroke_path(g, x0, y0, x1, y1, ch, wide)


def sandy_edges(g):
    h, w = len(g), len(g[0])
    edges = []
    for y in range(h):
        for x in range(w):
            if g[y][x] != ".":
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and g[ny][nx] == "~":
                    edges.append((x, y))
                    break
    for x, y in edges:
        g[y][x] = ","


def shore(g, band=2, ch=","):
    """Converts land cells next to water into a short sand/beach band."""
    h, w = len(g), len(g[0])
    dist = {}
    frontier = []
    for y in range(h):
        for x in range(w):
            if g[y][x] == "~":
                frontier.append((x, y, 0))
    for x, y, d in frontier:
        if g[y][x] == "~":
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and g[ny][nx] in ".,":
                    dist[(nx, ny)] = 1
    for _ in range(band - 1):
        new = {}
        for (x, y) in list(dist.keys()):
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and g[ny][nx] in ".," and (nx, ny) not in dist:
                    new[(nx, ny)] = 1
        dist.update(new)
    for (x, y) in dist:
        if g[y][x] != "~":
            g[y][x] = ch


def oasis(g, cx, cy, water_rx=1.8, water_ry=1.3, lush_rx=4.0, lush_ry=2.8):
    fill_ellipse(g, cx, cy, lush_rx, lush_ry, "f")
    fill_ellipse(g, cx, cy, max(water_rx + 0.8, lush_rx * 0.62), max(water_ry + 0.7, lush_ry * 0.62), ",")
    fill_ellipse(g, cx, cy, water_rx, water_ry, "~")


def river_column(g, centers, radius=2.0, ch="~"):
    for y, cx in enumerate(centers):
        fill_ellipse(g, cx, y, radius, 1.0, ch)


def map_mountain_pass():
    w, h = 56, 40
    g = grid(w, h)
    for x in range(w):
        top = 7 + int(round(1.6 * math.sin(x * 0.32)))
        if 22 <= x <= 34:
            top += 3
        for y in range(0, top + 1):
            g[y][x] = "#"
        sea = 35 + int(round(1.5 * math.sin(x * 0.28)))
        for y in range(max(0, sea), h):
            g[y][x] = "~"
    fill_ellipse(g, 6, 15, 6, 4.5, ",")
    fill_ellipse(g, 41, 14, 7, 5, ",")
    road(g, [(6, 15), (17, 21), (27, 19), (37, 17), (43, 14)], ",")
    fill_ellipse(g, 12, 25, 4, 2.5, "f")
    fill_ellipse(g, 10, 29, 3, 2, "f")
    fill_ellipse(g, 20, 12, 2, 1.5, "f")
    fill_ellipse(g, 46, 26, 4, 2.3, "f")
    fill_ellipse(g, 47, 22, 2.3, 1.8, "f")
    fill_ellipse(g, 34, 22, 2.4, 1.5, "f")
    fill_ellipse(g, 19, 28, 2, 1.4, "#")
    fill_ellipse(g, 43, 24, 1.8, 1.3, "#")
    fill_ellipse(g, 3, 27, 2.5, 1.8, "#")
    fill_ellipse(g, 51, 27, 2.5, 1.8, "#")
    shore(g, 1)
    return w, h, g


def map_persian_heartlands():
    w, h = 56, 40
    g = grid(w, h)
    for x in range(w):
        top = 3 + int(round(1.4 * math.sin(x * 0.3 + 1)))
        for y in range(0, max(1, top)):
            g[y][x] = "#"
        bottom = h - 3 - int(round(1.5 * math.sin(x * 0.24)))
        for y in range(bottom, h):
            g[y][x] = "#"
    centers = [22 + (13.0 * y / (h - 1)) for y in range(h)]
    for y, cx in enumerate(centers):
        fill_ellipse(g, cx, y, 2.7, 1.5, ",")
    river_column(g, centers, 1.7)
    for row in (14, 27):
        cx = int(round(centers[row]))
        fill_rect(g, cx - 4, row, 9, 2, ",")
    fill_ellipse(g, 6, 15, 5.5, 4, ",")
    fill_ellipse(g, 42, 14, 6, 4, ",")
    road(g, [(6, 15), (20, 16), (29, 15), (40, 14), (44, 14)], ",")
    fill_ellipse(g, 12, 26, 4, 2.5, "f")
    fill_ellipse(g, 17, 8, 3, 2, "f")
    fill_ellipse(g, 46, 27, 4, 2.5, "f")
    fill_ellipse(g, 45, 21, 2.5, 1.8, "f")
    fill_ellipse(g, 33, 33, 3, 2, "f")
    fill_ellipse(g, 30, 6, 3, 1.6, "#")
    fill_ellipse(g, 9, 33, 3, 1.6, "#")
    fill_ellipse(g, 49, 8, 2.2, 1.4, "#")
    shore(g, 1)
    return w, h, g


def map_nile_valley():
    w, h = 56, 40
    g = grid(w, h)
    centers = [27 + 2.6 * math.sin(y * 0.28) for y in range(h)]
    for y, cx in enumerate(centers):
        fill_ellipse(g, cx, y, 6.0, 1.4, ",")
    river_column(g, centers, 2.0)
    for row in (14, 27):
        cx = int(round(centers[row]))
        fill_rect(g, cx - 5, row, 11, 2, ",")
    fill_ellipse(g, 50, 20, 4, 9, ",")
    fill_ellipse(g, 5, 36, 5, 3, ",")
    fill_ellipse(g, 17, 8, 3, 2, "f")
    fill_ellipse(g, 16, 24, 3, 2.5, "f")
    fill_ellipse(g, 36, 10, 2.5, 1.8, "f")
    fill_ellipse(g, 36, 28, 3, 2.5, "f")
    fill_ellipse(g, 10, 33, 2.5, 1.5, "f")
    fill_ellipse(g, 46, 32, 2.5, 1.5, "f")
    fill_ellipse(g, 6, 2, 2.5, 1.5, "#")
    fill_ellipse(g, 50, 4, 2.5, 1.5, "#")
    fill_ellipse(g, 4, 36, 3, 1.5, "#")
    fill_ellipse(g, 50, 35, 3, 2, "#")
    road(g, [(7, 15), (21, 15), (33, 14), (42, 14)], ",")
    road(g, [(8, 26), (20, 27), (33, 27), (36, 28)], ",")
    shore(g, 1)
    return w, h, g


def map_sparta_coast():
    w, h = 48, 40
    g = grid(w, h)
    for x in range(w):
        coast = 32 + int(round(2.0 * math.sin(x * 0.22) + 1.2 * math.sin(x * 0.55 + 1)))
        coast = max(29, min(36, coast))
        for y in range(coast, h):
            g[y][x] = "~"
    shore(g, 2)
    fill_ellipse(g, 46, 2, 4, 3, "#")
    fill_ellipse(g, 43, 7, 2.2, 1.5, "#")
    fill_ellipse(g, 24, 6, 2.2, 1.3, "#")
    fill_ellipse(g, 18, 27, 2.0, 1.2, "#")
    fill_ellipse(g, 9, 22, 3, 2.5, "f")
    fill_ellipse(g, 20, 11, 2.5, 2, "f")
    fill_ellipse(g, 31, 19, 3, 2, "f")
    fill_ellipse(g, 41, 25, 3, 2, "f")
    fill_ellipse(g, 14, 8, 2, 1.5, "f")
    road(g, [(5, 12), (20, 18), (34, 20), (42, 16)], ",")
    fill_ellipse(g, 5, 6, 4, 3, ",")
    fill_ellipse(g, 38, 8, 4, 3, ",")
    shore(g, 1)
    return w, h, g


def map_persia_coast():
    w, h = 48, 40
    g = grid(w, h, ",")
    for x in range(w):
        coast = 33 + int(round(2.5 * math.sin(x * 0.18 + 0.5) + 1.5 * math.cos(x * 0.45)))
        coast = max(30, min(36, coast))
        for y in range(coast, h):
            g[y][x] = "~"
    fill_ellipse(g, 8, 34, 7, 4, "~")
    fill_ellipse(g, 28, 35, 6, 3, "~")
    shore(g, 2)
    for cx, cy, rx, ry in ((10, 22, 5, 3.2), (30, 24, 5, 3.2), (20, 12, 4, 2.7),
                           (40, 25, 3.5, 2.5), (7, 12, 3.5, 2.3), (31, 8, 3.5, 2.3)):
        fill_ellipse(g, cx, cy, rx, ry, ".")
    fill_ellipse(g, 10, 22, 3, 2.3, "f")
    fill_ellipse(g, 30, 24, 3, 2.3, "f")
    fill_ellipse(g, 20, 12, 2.4, 1.8, "f")
    fill_ellipse(g, 40, 25, 2.4, 1.8, "f")
    fill_ellipse(g, 8, 12, 2, 1.5, "f")
    fill_ellipse(g, 31, 8, 2, 1.5, "f")
    fill_ellipse(g, 17, 3, 2.5, 1.5, "#")
    fill_ellipse(g, 45, 3, 2.5, 2, "#")
    fill_ellipse(g, 2, 26, 2.2, 2.2, "#")
    fill_ellipse(g, 24, 24, 2.0, 1.4, "#")
    fill_ellipse(g, 12, 15, 1.5, 1.2, "#")
    road(g, [(5, 13), (20, 17), (34, 16), (42, 14)], ",")
    shore(g, 1)
    return w, h, g


def map_egypt_coast():
    w, h = 48, 40
    g = grid(w, h)
    for x in range(w):
        coast = 35 + int(round(1.5 * math.sin(x * 0.3)))
        for y in range(coast, h):
            g[y][x] = "~"
    stroke_tiles(g, 24, 0, 24, 19, 2, "~")
    stroke_tiles(g, 24, 19, 16, 35, 2, "~")
    stroke_tiles(g, 24, 19, 32, 35, 2, "~")
    fill_rect(g, 20, 14, 8, 2, ",")
    fill_rect(g, 24, 25, 8, 2, ",")
    fill_rect(g, 16, 27, 8, 2, ",")
    fill_ellipse(g, 17, 10, 3, 2, "f")
    fill_ellipse(g, 32, 12, 3, 2, "f")
    fill_ellipse(g, 13, 26, 3, 2, "f")
    fill_ellipse(g, 36, 27, 3, 2, "f")
    fill_ellipse(g, 23, 28, 2.5, 2, "f")
    fill_ellipse(g, 1, 1, 2, 2, "#")
    fill_ellipse(g, 47, 1, 2.5, 2, "#")
    fill_ellipse(g, 2, 30, 2, 1.5, "#")
    fill_ellipse(g, 46, 30, 2, 1.5, "#")
    road(g, [(6, 15), (22, 15), (36, 15), (42, 14)], ",")
    shore(g, 1)
    return w, h, g


def map_persia_desert():
    w, h = 48, 40
    g = grid(w, h, ",")
    for cx, cy, rx, ry in ((14, 22, 5, 3.5), (35, 30, 5, 3.5)):
        fill_ellipse(g, cx, cy, rx, ry, "f")
        fill_ellipse(g, cx, cy, 3.1, 2.2, ",")
        fill_ellipse(g, cx, cy, 2.3, 1.6, "~")
    fill_ellipse(g, 24, 30, 1.8, 1.2, "~")
    fill_ellipse(g, 7, 19, 2.5, 1.8, "f")
    fill_ellipse(g, 10, 28, 4, 2.5, "#")
    fill_ellipse(g, 38, 27, 4, 2.5, "#")
    fill_ellipse(g, 4, 35, 4, 2, "#")
    fill_ellipse(g, 43, 35, 4, 2, "#")
    fill_ellipse(g, 24, 20, 2.5, 1.5, "#")
    fill_ellipse(g, 14, 18, 2, 1.2, "#")
    fill_ellipse(g, 34, 13, 2, 1.2, "#")
    road(g, [(5, 15), (22, 19), (38, 14)], ",", False)
    return w, h, g


def map_egypt_desert():
    w, h = 48, 40
    g = grid(w, h, ",")
    oasis(g, 24, 25, 4.5, 2.5, 9.0, 5.5)
    oasis(g, 8, 14, 1.8, 1.3, 4, 2.6)
    oasis(g, 40, 20, 2.0, 1.4, 4, 2.7)
    fill_ellipse(g, 14, 8, 2.5, 1.5, "#")
    fill_ellipse(g, 28, 8, 2, 1.1, "#")
    fill_ellipse(g, 4, 35, 4, 2, "#")
    fill_ellipse(g, 43, 35, 4, 2, "#")
    fill_ellipse(g, 7, 26, 2, 1.2, "#")
    fill_ellipse(g, 39, 30, 2.5, 1.5, "#")
    road(g, [(5, 15), (20, 15), (30, 17), (42, 15)], ",", False)
    road(g, [(7, 31), (20, 32), (36, 30)], ",", False)
    return w, h, g


def map_sparta_plain():
    w, h = 48, 40
    g = grid(w, h)
    fill_ellipse(g, 4, 35, 4.5, 3, "#")
    fill_ellipse(g, 43, 35, 4.5, 3, "#")
    fill_ellipse(g, 16, 3, 2.5, 1.2, "#")
    fill_ellipse(g, 32, 3, 2.5, 1.2, "#")
    fill_ellipse(g, 14, 27, 2, 1.3, "#")
    fill_ellipse(g, 34, 25, 2, 1.3, "#")
    fill_ellipse(g, 35, 33, 4, 2.4, ",")
    fill_ellipse(g, 35, 33, 2.5, 1.5, "~")
    fill_ellipse(g, 11, 13, 3, 2.5, "f")
    fill_ellipse(g, 23, 22, 3, 2, "f")
    fill_ellipse(g, 37, 14, 3, 2.5, "f")
    fill_ellipse(g, 17, 31, 2.5, 1.8, "f")
    fill_ellipse(g, 40, 28, 2.5, 1.8, "f")
    fill_ellipse(g, 28, 11, 2, 1.5, "f")
    fill_ellipse(g, 5, 7, 4, 3, ",")
    fill_ellipse(g, 38, 8, 4, 3, ",")
    road(g, [(5, 18), (23, 18), (43, 17)], ",")
    road(g, [(24, 4), (24, 36)], ",")
    shore(g, 1)
    return w, h, g


def map_persia_plain():
    w, h = 48, 40
    g = grid(w, h)
    fill_ellipse(g, 10, 12, 8, 5, ",")
    fill_ellipse(g, 38, 26, 8, 6, ",")
    fill_ellipse(g, 24, 34, 12, 3, ",")
    fill_ellipse(g, 30, 6, 8, 3, ",")
    fill_ellipse(g, 15, 24, 3, 2, "f")
    fill_ellipse(g, 38, 18, 3, 2, "f")
    fill_ellipse(g, 27, 29, 2.5, 1.8, "f")
    fill_ellipse(g, 8, 18, 2.5, 1.8, "f")
    fill_ellipse(g, 43, 33, 2.5, 1.8, "f")
    oasis(g, 10, 30, 1.8, 1.2, 3.2, 2.2)
    oasis(g, 40, 21, 1.8, 1.2, 3.2, 2.2)
    fill_ellipse(g, 14, 5, 2.5, 1.3, "#")
    fill_ellipse(g, 8, 35, 3, 1.5, "#")
    fill_ellipse(g, 40, 35, 3, 1.5, "#")
    fill_ellipse(g, 18, 16, 1.8, 1.2, "#")
    fill_ellipse(g, 32, 22, 1.8, 1.2, "#")
    fill_ellipse(g, 12, 34, 2, 1.2, "#")
    road(g, [(5, 15), (42, 18)], ",")
    road(g, [(24, 6), (24, 34)], ",")
    shore(g, 1)
    return w, h, g


def map_sparta_islands():
    w, h = 48, 40
    g = grid(w, h, "~")
    fill_rect(g, 2, 2, 18, 36, ".")
    fill_rect(g, 28, 2, 18, 36, ".")
    fill_rect(g, 19, 18, 10, 2, ",")
    fill_rect(g, 19, 28, 10, 2, ",")
    fill_ellipse(g, 8, 13, 2.5, 2, "f")
    fill_ellipse(g, 14, 24, 2.5, 2, "f")
    fill_ellipse(g, 6, 30, 2.5, 2, "f")
    fill_ellipse(g, 15, 7, 2, 1.5, "f")
    fill_ellipse(g, 34, 12, 2.5, 2, "f")
    fill_ellipse(g, 41, 24, 2.5, 2, "f")
    fill_ellipse(g, 34, 31, 2.5, 2, "f")
    fill_ellipse(g, 42, 8, 2, 1.5, "f")
    fill_ellipse(g, 11, 32, 1.8, 1.5, "#")
    fill_ellipse(g, 16, 5, 1.8, 1.2, "#")
    fill_ellipse(g, 30, 32, 1.8, 1.5, "#")
    fill_ellipse(g, 32, 7, 1.8, 1.2, "#")
    sandy_edges(g)
    return w, h, g


def map_egypt_islands():
    w, h = 48, 40
    g = grid(w, h, "~")
    fill_rect(g, 2, 3, 17, 35, ".")
    fill_rect(g, 30, 3, 17, 35, ".")
    fill_ellipse(g, 24, 31, 6.5, 5.5, ".")
    fill_rect(g, 17, 29, 4, 2, ",")
    fill_rect(g, 28, 29, 4, 2, ",")
    fill_ellipse(g, 8, 22, 2.5, 2, "f")
    fill_ellipse(g, 14, 10, 2, 1.5, "f")
    fill_ellipse(g, 6, 31, 2, 1.5, "f")
    fill_ellipse(g, 40, 23, 2.5, 2, "f")
    fill_ellipse(g, 34, 12, 2, 1.5, "f")
    fill_ellipse(g, 42, 9, 2, 1.5, "f")
    fill_ellipse(g, 24, 32, 3, 2, "f")
    fill_ellipse(g, 22, 34, 1.5, 1, "f")
    fill_ellipse(g, 15, 27, 1.5, 1.2, "#")
    fill_ellipse(g, 31, 33, 1.5, 1.2, "#")
    fill_ellipse(g, 27, 35, 1.2, 1, "#")
    sandy_edges(g)
    return w, h, g


def map_custom_waterway():
    w, h = 56, 40
    g = grid(w, h)
    centers1 = [15 + 2.0 * math.sin(y * 0.30) for y in range(h)]
    centers2 = [40 + 2.0 * math.sin(y * 0.27 + 1.0) for y in range(h)]
    river_column(g, centers1, 2.0)
    river_column(g, centers2, 2.0)
    for row in (9, 19, 29):
        fill_rect(g, 7, row, 42, 2, ",")
    for cx, cy, rx, ry in ((5, 10, 2.5, 2.0), (6, 28, 2.5, 2.0), (4, 35, 2.0, 1.5),
                           (25, 6, 2.5, 1.8), (29, 16, 2.2, 1.5), (24, 27, 2.5, 1.8),
                           (30, 35, 2.2, 1.5), (49, 29, 2.2, 1.8), (51, 10, 2.2, 1.8),
                           (47, 5, 2.0, 1.5)):
        fill_ellipse(g, cx, cy, rx, ry, "f")
    for cx, cy, rx, ry in ((10, 35, 1.5, 1.2), (21, 11, 1.5, 1.2), (33, 25, 1.5, 1.2)):
        fill_ellipse(g, cx, cy, rx, ry, "#")
    shore(g, 1)
    return w, h, g


def map_custom_thirst():
    w, h = 56, 40
    g = grid(w, h, ",")
    for cx, cy in ((16, 14), (40, 13), (14, 28), (42, 28), (28, 20)):
        oasis(g, cx, cy, 1.8, 1.3, 4.0, 2.8)
    for cx, cy, rx, ry in ((20, 5, 2.0, 1.2), (36, 5, 2.0, 1.2), (10, 34, 2.0, 1.2),
                           (43, 34, 1.8, 1.2), (9, 23, 1.5, 1.2), (21, 32, 2.0, 1.2)):
        fill_ellipse(g, cx, cy, rx, ry, "#")
    for cx, cy, rx, ry in ((18, 22, 2.0, 1.5), (38, 22, 2.0, 1.5), (10, 10, 1.8, 1.2),
                           (45, 10, 1.8, 1.2), (34, 33, 1.8, 1.2)):
        fill_ellipse(g, cx, cy, rx, ry, "f")
    shore(g, 1)
    return w, h, g


def map_custom_six_roads():
    w, h = 48, 40
    g = grid(w, h)
    fill_ellipse(g, 24, 20, 4.5, 3.5, ",")
    fill_ellipse(g, 24, 20, 1.4, 1.1, "#")
    for ex, ey in ((4, 4), (43, 4), (4, 35), (43, 35), (2, 20), (45, 20)):
        road(g, [(24, 20), (ex, ey)], ",")
    oasis(g, 16, 30, 1.8, 1.2, 3.0, 2.2)
    oasis(g, 32, 10, 1.8, 1.2, 3.0, 2.2)
    fill_ellipse(g, 12, 12, 2.5, 2, "f")
    fill_ellipse(g, 36, 12, 2.5, 2, "f")
    fill_ellipse(g, 12, 28, 2.5, 2, "f")
    fill_ellipse(g, 36, 28, 2.5, 2, "f")
    fill_ellipse(g, 20, 6, 2, 1.4, "f")
    fill_ellipse(g, 28, 33, 2, 1.4, "f")
    fill_ellipse(g, 10, 18, 1.5, 1.2, "#")
    fill_ellipse(g, 37, 23, 1.5, 1.2, "#")
    fill_ellipse(g, 22, 11, 1.4, 1.0, "#")
    fill_ellipse(g, 26, 29, 1.4, 1.0, "#")
    shore(g, 1)
    return w, h, g


def map_custom_oasis():
    w, h = 48, 32
    g = grid(w, h, ",")
    oasis(g, 24, 16, 4.0, 2.3, 9.0, 5.5)
    fill_ellipse(g, 24, 16, 6.5, 4.0, ",")
    fill_ellipse(g, 24, 16, 4.0, 2.3, "~")
    for cx, cy, rx, ry in ((14, 6, 2.5, 1.8), (34, 6, 2.5, 1.8), (13, 26, 2.5, 1.8),
                           (35, 26, 2.5, 1.8)):
        fill_ellipse(g, cx, cy, rx, ry, "f")
    for cx, cy, rx, ry in ((24, 2, 2.5, 1.5), (24, 29, 2.5, 1.5), (3, 16, 2.0, 1.5),
                           (44, 16, 2.0, 1.5)):
        fill_ellipse(g, cx, cy, rx, ry, "#")
    shore(g, 1)
    return w, h, g


def map_custom_archipelago():
    w, h = 48, 32
    g = grid(w, h, "~")
    fill_rect(g, 0, 0, 19, 15, ".")
    fill_rect(g, 29, 0, 19, 15, ".")
    fill_rect(g, 0, 17, 19, 15, ".")
    fill_rect(g, 29, 17, 19, 15, ".")
    fill_rect(g, 19, 6, 10, 2, ",")
    fill_rect(g, 19, 24, 10, 2, ",")
    fill_rect(g, 8, 15, 2, 2, ",")
    fill_rect(g, 38, 15, 2, 2, ",")
    fill_ellipse(g, 12, 10, 2.5, 1.8, "f")
    fill_ellipse(g, 35, 11, 2.5, 1.8, "f")
    fill_ellipse(g, 10, 22, 2.5, 1.8, "f")
    fill_ellipse(g, 34, 22, 2.5, 1.8, "f")
    fill_ellipse(g, 4, 12, 1.5, 1.2, "#")
    fill_ellipse(g, 44, 12, 1.5, 1.2, "#")
    fill_ellipse(g, 4, 20, 1.5, 1.2, "#")
    fill_ellipse(g, 44, 20, 1.5, 1.2, "#")
    sandy_edges(g)
    return w, h, g


def map_custom_ancient_sign():
    w, h = 48, 32
    g = grid(w, h)
    fill_ellipse(g, 24, 16, 5, 3.5, ",")
    fill_ellipse(g, 24, 16, 2.6, 1.8, "#")
    for cx, cy in ((13, 8), (34, 8), (13, 24), (34, 24)):
        fill_ellipse(g, cx, cy, 2.2, 1.5, "#")
    road(g, [(6, 6), (21, 14)], ",")
    road(g, [(41, 6), (27, 14)], ",")
    road(g, [(6, 25), (21, 18)], ",")
    road(g, [(41, 25), (27, 18)], ",")
    fill_ellipse(g, 22, 6, 2.5, 1.8, "f")
    fill_ellipse(g, 26, 25, 2.5, 1.8, "f")
    fill_ellipse(g, 12, 16, 2, 1.5, "f")
    fill_ellipse(g, 36, 16, 2, 1.5, "f")
    fill_ellipse(g, 24, 27, 1.8, 1.2, "~")
    fill_ellipse(g, 20, 20, 1.4, 1.0, "#")
    fill_ellipse(g, 28, 11, 1.4, 1.0, "#")
    shore(g, 1)
    return w, h, g


def map_custom_over_the_river():
    w, h = 40, 32
    g = grid(w, h)
    centers = [20 + 2.0 * math.sin(y * 0.35) for y in range(h)]
    river_column(g, centers, 2.2)
    for row in (8, 22):
        cx = int(round(centers[row]))
        fill_rect(g, cx - 4, row, 9, 2, ",")
    fill_ellipse(g, 7, 10, 2.5, 2, "f")
    fill_ellipse(g, 9, 22, 2.5, 2, "f")
    fill_ellipse(g, 5, 16, 2, 1.5, "f")
    fill_ellipse(g, 32, 9, 2.5, 2, "f")
    fill_ellipse(g, 31, 23, 2.5, 2, "f")
    fill_ellipse(g, 34, 15, 2, 1.5, "f")
    fill_ellipse(g, 12, 28, 1.8, 1.3, "#")
    fill_ellipse(g, 28, 5, 1.8, 1.2, "#")
    fill_ellipse(g, 4, 13, 1.8, 1.2, "#")
    fill_ellipse(g, 36, 12, 1.8, 1.2, "#")
    shore(g, 1)
    return w, h, g


def map_custom_lake_of_war():
    w, h = 40, 32
    g = grid(w, h)
    fill_ellipse(g, 20, 23, 11, 7.2, ",")
    fill_ellipse(g, 20, 23, 9, 5.5, "~")
    fill_ellipse(g, 20, 11, 2.5, 1.8, "f")
    fill_ellipse(g, 10, 15, 2.5, 1.8, "f")
    fill_ellipse(g, 30, 15, 2.5, 1.8, "f")
    fill_ellipse(g, 13, 29, 1.8, 1.2, "#")
    fill_ellipse(g, 27, 29, 1.8, 1.2, "#")
    fill_ellipse(g, 15, 10, 1.8, 1.2, "#")
    fill_ellipse(g, 25, 29, 1.5, 1.2, "#")
    road(g, [(5, 12), (20, 10), (35, 12)], ",")
    shore(g, 1)
    return w, h, g


def map_custom_eternal_enmity():
    w, h = 40, 32
    g = grid(w, h)
    fill_rect(g, 19, 0, 3, 9, "#")
    fill_rect(g, 19, 12, 3, 9, "#")
    fill_rect(g, 19, 24, 3, 8, "#")
    for cx, cy, rx, ry in ((17, 5, 4, 2), (23, 6, 2.5, 1.5), (17, 16, 4, 2),
                           (24, 18, 4, 2), (17, 27, 4, 2), (24, 28, 4, 2)):
        fill_ellipse(g, cx, cy, rx, ry, "#")
    fill_rect(g, 17, 9, 7, 3, ",")
    fill_rect(g, 17, 21, 7, 3, ",")
    fill_ellipse(g, 9, 17, 2.5, 2, "f")
    fill_ellipse(g, 12, 26, 2.5, 2, "f")
    fill_ellipse(g, 31, 17, 2.5, 2, "f")
    fill_ellipse(g, 29, 26, 2.5, 2, "f")
    fill_ellipse(g, 8, 3, 2, 1.5, "f")
    fill_ellipse(g, 31, 2, 2, 1.5, "f")
    fill_ellipse(g, 12, 14, 1.5, 1.0, "#")
    fill_ellipse(g, 28, 17, 1.5, 1.0, "#")
    road(g, [(6, 12), (17, 10), (23, 10), (34, 12)], ",")
    road(g, [(6, 22), (17, 22), (23, 22), (34, 22)], ",")
    return w, h, g


def map_custom_testing_grounds():
    """Debug-only proving grounds with a 29x23 camp inset 8 tiles from edges and a private inlet."""
    w, h = 72, 56
    g = grid(w, h)
    # Private shoreline beside the human camp (camp occupies columns 8..36, rows 8..30).
    fill_rect(g, 36, 19, 10, 12, ",")
    fill_rect(g, 37, 20, 8, 10, "~")
    shore(g, 1)
    road(g, [(14, 12), (34, 12), (46, 15), (62, 8)], ",", False)
    # Forest patches and decorative rock outcrops stay outside the camp/AI anchors and
    # at least six tiles away from every map border.
    for cx, cy, rx, ry in ((54, 10, 4, 3), (62, 27, 4, 3), (48, 41, 5, 3),
                           (14, 44, 5, 3), (24, 48, 4, 2), (62, 46, 3, 2),
                           (42, 48, 3, 2), (10, 36, 3, 2)):
        fill_ellipse(g, cx, cy, rx, ry, "f")
    for cx, cy, rx, ry in ((64, 12, 1.5, 2.0), (64, 34, 1.5, 2.5), (50, 48, 3.0, 1.2),
                           (30, 48, 3.0, 1.2), (8, 40, 1.5, 2.0), (32, 34, 1.5, 1.5)):
        fill_ellipse(g, cx, cy, rx, ry, "#")
    shore(g, 1)
    return w, h, g


def map_special_hot_gates():
    w, h = 48, 32
    g = grid(w, h)
    fill_rect(g, 8, 0, 23, 6, "#")
    fill_rect(g, 8, 26, 31, 6, "#")
    fill_rect(g, 20, 6, 7, 6, "#")
    fill_rect(g, 20, 20, 7, 6, "#")
    fill_ellipse(g, 14, 20, 2.0, 1.4, "#")
    fill_ellipse(g, 36, 10, 2.0, 1.4, "#")
    fill_ellipse(g, 16, 8, 2.5, 1.8, "f")
    fill_ellipse(g, 31, 7, 2.5, 1.8, "f")
    fill_ellipse(g, 15, 23, 2.5, 1.8, "f")
    fill_ellipse(g, 32, 24, 2.5, 1.8, "f")
    fill_ellipse(g, 6, 16, 3.5, 2.5, ",")
    fill_ellipse(g, 42, 16, 3.5, 2.5, ",")
    road(g, [(6, 16), (23, 15), (42, 16)], ",")
    shore(g, 1)
    return w, h, g


def map_special_royal_road():
    w, h = 48, 40
    g = grid(w, h)
    fill_rect(g, 10, 0, 28, 5, "#")
    fill_rect(g, 10, 35, 28, 5, "#")
    fill_rect(g, 0, 18, w, 3, ",")
    fill_ellipse(g, 14, 12, 4.2, 2.8, "f")
    fill_ellipse(g, 14, 12, 1.8, 1.2, "~")
    fill_ellipse(g, 34, 12, 4.2, 2.8, "f")
    fill_ellipse(g, 34, 12, 1.8, 1.2, "~")
    fill_ellipse(g, 14, 27, 4.2, 2.8, "f")
    fill_ellipse(g, 14, 27, 1.8, 1.2, "~")
    fill_ellipse(g, 34, 27, 4.2, 2.8, "f")
    fill_ellipse(g, 34, 27, 1.8, 1.2, "~")
    fill_ellipse(g, 20, 9, 1.8, 1.2, "#")
    fill_ellipse(g, 28, 31, 1.8, 1.2, "#")
    fill_ellipse(g, 6, 11, 2.5, 1.8, ",")
    fill_ellipse(g, 42, 29, 2.5, 1.8, ",")
    shore(g, 1)
    return w, h, g


def map_special_nile_delta():
    w, h = 48, 32
    g = grid(w, h)
    stroke_tiles(g, 24, 0, 24, 14, 2, "~")
    stroke_tiles(g, 24, 14, 16, 31, 2, "~")
    stroke_tiles(g, 24, 14, 32, 31, 2, "~")
    fill_rect(g, 20, 9, 8, 2, ",")
    fill_rect(g, 17, 22, 7, 2, ",")
    fill_rect(g, 25, 24, 7, 2, ",")
    fill_ellipse(g, 18, 18, 2.5, 2, "f")
    fill_ellipse(g, 30, 19, 2.5, 2, "f")
    fill_ellipse(g, 24, 26, 3, 2.5, "f")
    fill_ellipse(g, 10, 20, 2.5, 2, "f")
    fill_ellipse(g, 38, 20, 2.5, 2, "f")
    fill_ellipse(g, 10, 3, 2.0, 1.5, "#")
    fill_ellipse(g, 36, 4, 2.0, 1.5, "#")
    fill_ellipse(g, 3, 20, 1.8, 1.2, "#")
    fill_ellipse(g, 44, 20, 1.8, 1.2, "#")
    shore(g, 1)
    return w, h, g


LAYOUTS = {
    "mountain_pass": map_mountain_pass,
    "persian_heartlands": map_persian_heartlands,
    "nile_valley": map_nile_valley,
    "sparta_coast": map_sparta_coast,
    "persia_coast": map_persia_coast,
    "egypt_coast": map_egypt_coast,
    "persia_desert": map_persia_desert,
    "egypt_desert": map_egypt_desert,
    "sparta_plain": map_sparta_plain,
    "persia_plain": map_persia_plain,
    "sparta_islands": map_sparta_islands,
    "egypt_islands": map_egypt_islands,
    "custom_waterway": map_custom_waterway,
    "custom_thirst": map_custom_thirst,
    "custom_six_roads": map_custom_six_roads,
    "custom_oasis": map_custom_oasis,
    "custom_archipelago": map_custom_archipelago,
    "custom_ancient_sign": map_custom_ancient_sign,
    "custom_over_the_river": map_custom_over_the_river,
    "custom_lake_of_war": map_custom_lake_of_war,
    "custom_eternal_enmity": map_custom_eternal_enmity,
    "custom_testing_grounds": map_custom_testing_grounds,
    "special_hot_gates": map_special_hot_gates,
    "special_royal_road": map_special_royal_road,
    "special_nile_delta": map_special_nile_delta,
}


def base_coords(map_key, w, h):
    """Returns main/barracks/base anchors suited to a layout key."""
    if map_key == "custom_testing_grounds":
        return {
            "p_main": (8, 8), "e_main": (w - 12, 8),
            "p_barracks": (14, 15), "e_barracks": (w - 12, 17),
            "p_base": (12, 12), "e_base": (w - 16, 12),
        }
    if map_key in ("sparta_islands", "egypt_islands"):
        return {
            "p_main": (3, 4), "e_main": (w - 12, 5),
            "p_barracks": (9, 14), "e_barracks": (w - 11, 17),
            "p_base": (8, 9), "e_base": (w - 15, 10),
        }
    return {
        "p_main": (3, 4), "e_main": (w - 12, 6),
        "p_barracks": (10, 14), "e_barracks": (w - 8, 13),
        "p_base": (8, 8), "e_base": (w - 14, 12),
    }


def local_ground(g, x, y, default="."):
    comma = 0
    dot = 0
    h, w = len(g), len(g[0])
    for yy in range(max(0, y - 3), min(h, y + 4)):
        for xx in range(max(0, x - 3), min(w, x + 4)):
            if g[yy][xx] == ",":
                comma += 1
            elif g[yy][xx] == ".":
                dot += 1
    if comma > dot:
        return ","
    if dot > 0:
        return "."
    return default


def clear_rect(g, x, y, w, h, ch):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if 0 <= yy < len(g) and 0 <= xx < len(g[0]):
                g[yy][xx] = ch


def clear_blocked_rect(g, x, y, w, h, ch):
    """Turns only rock/water inside a rectangle into buildable ground."""
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if 0 <= yy < len(g) and 0 <= xx < len(g[0]) and g[yy][xx] not in WALKABLE:
                g[yy][xx] = ch


def prepare_bases(g, bases):
    """Guarantees flat, walkable ground around the main and barracks footprints."""
    if not bases:
        return
    for key, size in (("p_main", 4), ("e_main", 4), ("p_barracks", 3), ("e_barracks", 3)):
        if key not in bases:
            continue
        col, row = bases[key]
        ch = local_ground(g, col + size // 2, row + size // 2)
        if key == "e_main":
            # Fortification ring and its trap approach need clear land.
            clear_blocked_rect(g, col - 3, row - 3, size + 7, size + 7, ch)
        else:
            clear_blocked_rect(g, col - 1, row - 1, size + 2, size + 2, ch)


def prepare_units(g, units):
    """Keeps starting unit cells walkable without changing their coordinates."""
    for unit in units:
        col, row = int(math.floor(unit["x"])), int(math.floor(unit["y"]))
        if 0 <= row < len(g) and 0 <= col < len(g[0]) and g[row][col] in "#~":
            g[row][col] = local_ground(g, col, row)


def layout_grid(map_key, bases=None):
    if map_key not in LAYOUTS:
        raise KeyError("Unknown map layout: " + map_key)
    w, h, g = LAYOUTS[map_key]()
    prepare_bases(g, bases)
    return w, h, g


def anchor_cells(w, h):
    return [
        (2, 2), (w - 7, 2), (2, h - 7), (w - 7, h - 7),
        (2, h // 2 - 2), (w - 7, h // 2 - 2),
        (w // 2 - 2, 2), (w // 2 - 2, h - 7),
    ]


def testing_anchor_cells(w, h):
    """Bases on the proving grounds stay 8 tiles away from every map edge."""
    m = 8
    return [
        (m, m), (w - m - 4, m), (m, h - m - 4), (w - m - 4, h - m - 4),
        (m, h // 2 - 2), (w - m - 4, h // 2 - 2),
        (w // 2 - 2, m), (w // 2 - 2, h - m - 4),
    ]


def reserved_for_skirmish(w, h):
    cells = set()
    for col, row in anchor_cells(w, h):
        for y in range(row - 2, row + 7):
            for x in range(col - 2, col + 7):
                cells.add((x, y))
    return cells


def reserved_for_buildings(buildings, units, sizes):
    cells = set()
    for b in buildings:
        size = sizes.get(b.get("def"), 2)
        col, row = b["col"], b["row"]
        for y in range(row - 1, row + size + 1):
            for x in range(col - 1, col + size + 1):
                cells.add((x, y))
    for u in units:
        cx, cy = int(math.floor(u["x"])), int(math.floor(u["y"]))
        for y in range(cy - 1, cy + 2):
            for x in range(cx - 1, cx + 2):
                cells.add((x, y))
    return cells


def _shuffled_candidates(w, h, map_key):
    rng = random.Random(sum((i + 1) * ord(c) for i, c in enumerate(map_key)) + 37)
    cells = [(x, y) for y in range(h) for x in range(w)]
    rng.shuffle(cells)
    return cells


def _spaced(cell, placed, distance):
    x, y = cell
    for px, py in placed:
        if abs(px - x) < distance and abs(py - y) < distance:
            return False
    return True


def build_nodes(map_key, tiles, reserved=None, extra_reserved=None, wood_target=None, gold_target=None, hunt_target=None):
    """Places deterministic wood, gold and hunt nodes on walkable, free cells."""
    h = len(tiles)
    w = len(tiles[0])
    blocked = set(reserved or ())
    if extra_reserved:
        blocked |= set(extra_reserved)
    area = w * h
    wood_target = wood_target or max(16, min(24, area // 100))
    gold_target = gold_target or max(4, round(area / 320.0))
    hunt_target = hunt_target or max(5, round(area / 240.0))

    def walk(x, y):
        return 0 <= x < w and 0 <= y < h and tiles[y][x] in WALKABLE and (x, y) not in blocked

    def near_forest(x, y):
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and tiles[ny][nx] == "f":
                    return True
        return False

    wood = []
    placed = []
    candidates = _shuffled_candidates(w, h, map_key)
    wood_priority = [c for c in candidates if walk(*c) and tiles[c[1]][c[0]] == "f"]
    wood_priority += [c for c in candidates if walk(*c) and tiles[c[1]][c[0]] != "f" and near_forest(*c)]
    wood_priority += [c for c in candidates if walk(*c) and tiles[c[1]][c[0]] != "f" and not near_forest(*c)]
    seen = set()
    for cell in wood_priority:
        if cell in seen:
            continue
        seen.add(cell)
        if len(wood) >= wood_target:
            break
        if not _spaced(cell, placed, 2):
            continue
        wood.append(cell)
        placed.append(cell)

    gold = []
    gold_fractions = [(0.12, 0.25), (0.88, 0.25), (0.50, 0.35), (0.25, 0.75), (0.75, 0.75),
                      (0.50, 0.10), (0.08, 0.55), (0.92, 0.55)]
    for fx, fy in gold_fractions:
        if len(gold) >= gold_target:
            break
        tx, ty = int(round((w - 1) * fx)), int(round((h - 1) * fy))
        best = None
        best_dist = 10 ** 9
        for y in range(h):
            for x in range(w):
                cell = (x, y)
                if cell in gold or cell in wood or not walk(x, y):
                    continue
                if not _spaced(cell, gold, 4):
                    continue
                d = abs(x - tx) + abs(y - ty)
                if d < best_dist and _spaced(cell, placed, 2):
                    best_dist = d
                    best = cell
        if best is not None:
            gold.append(best)
            placed.append(best)

    hunt = []
    hunt_fractions = [(0.20, 0.45), (0.80, 0.45), (0.40, 0.70), (0.60, 0.70), (0.50, 0.15),
                      (0.15, 0.85), (0.85, 0.85), (0.25, 0.12), (0.75, 0.12)]
    for fx, fy in hunt_fractions:
        if len(hunt) >= hunt_target:
            break
        tx, ty = int(round((w - 1) * fx)), int(round((h - 1) * fy))
        best = None
        best_dist = 10 ** 9
        for y in range(h):
            for x in range(w):
                cell = (x, y)
                if cell in gold or cell in wood or cell in hunt or not walk(x, y):
                    continue
                if tiles[y][x] not in ".,":
                    continue
                if not _spaced(cell, placed, 3) or not _spaced(cell, hunt, 3):
                    continue
                d = abs(x - tx) + abs(y - ty)
                if d < best_dist:
                    best_dist = d
                    best = cell
        if best is not None:
            hunt.append(best)
            placed.append(best)

    nodes = []
    for x, y in sorted(wood, key=lambda c: (c[1], c[0])):
        nodes.append({"kind": "wood", "col": x, "row": y, "amount": 70})
    for x, y in sorted(gold, key=lambda c: (c[1], c[0])):
        nodes.append({"kind": "gold", "col": x, "row": y, "amount": 999999})
    for x, y in sorted(hunt, key=lambda c: (c[1], c[0])):
        nodes.append({"kind": "hunt", "col": x, "row": y, "amount": 60})
    return nodes


def build_layout(map_key, bases=None, reserved=None, extra_reserved=None):
    """Returns width, height, tile rows and deterministic nodes for a map key."""
    w, h, g = layout_grid(map_key, bases)
    tiles = ["".join(row) for row in g]
    nodes = build_nodes(map_key, tiles, reserved=reserved, extra_reserved=extra_reserved)
    return w, h, tiles, nodes
