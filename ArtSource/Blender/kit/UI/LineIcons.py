"""UI line icons (UI-11): the mockups' 24 x 24 SVG icons (stroke 2, round caps and joins) rendered white with
antialiased alpha at 96 px into Assets/Art/UI/Icons/<Name>.png, one per UiIcon. Unity imports them as sprites and
tints them per state.

Self-contained (so the build hash covers everything that shapes the icons): a small SVG path reader (M L H V C S A Z,
absolute and relative, implicit repeats) flattens each path to polylines; each pixel's coverage is its distance to
the nearest stroke segment against the half stroke width (round caps and joins for free), or, for filled shapes,
the even-odd inside test softened at the outline. Pixels are written with bpy.data.images and saved as PNG."""

import math
import os
import re

import bpy

import nm_blender as nm

SEED = 0
SIZE = 96
VIEW = 24.0
STROKE = 2.0
ICONS_ROOT = os.path.join(nm.REPO_ROOT, "Assets", "Art", "UI", "Icons")


def circle(cx, cy, r):
    return f"M{cx - r} {cy}a{r} {r} 0 1 0 {2 * r} 0a{r} {r} 0 1 0 {-2 * r} 0z"


# name: (stroked paths, filled paths); path data from the mockups (Safety, Height setup, Pause, Options, Looper).
ICONS = {
    "Practice": (["M9 18V5l12-2v13", "M6 21a3 3 0 1 0 0-6 3 3 0 0 0 0 6z", "M18 19a3 3 0 1 0 0-6 3 3 0 0 0 0 6z"], []),
    "Instrument": (["M3 8h18 M3 16h18 M6 8v8 M10 8v8 M14 8v8 M18 8v8"], []),
    "Visuals": (["M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z "
                 "M19 16l.7 1.8 1.8.7-1.8.7-.7 1.8-.7-1.8-1.8-.7 1.8-.7z"], []),
    "Sound": (["M4 9v6h4l5 4V5L8 9z M16 9a4 4 0 0 1 0 6 M19 6a8 8 0 0 1 0 12"], []),
    "Comfort": (["M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z M8.5 12l2.5 2.5 4.5-5"], []),
    "ChooseWorld": ([circle(12, 12, 9), "M3 12h18", "M12 3a14 14 0 0 1 0 18a14 14 0 0 1 0-18z"], []),
    "Adjust": (["M12 3v18", "M8 7l4-4 4 4", "M8 17l4 4 4-4"], []),
    "Options": (["M4 6h10", "M18 6h2", "M4 12h3", "M11 12h9", "M4 18h11", "M19 18h1",
                 circle(16, 6, 2), circle(9, 12, 2), circle(17, 18, 2)], []),
    "Quit": (["M15 4h4v16h-4", "M10 8l-4 4 4 4", "M6 12h10"], []),
    "Resume": ([], ["M7 4.5v15l12-7.5z"]),
    "Undo": (["M4 9h11a5 5 0 0 1 0 10h-4", "M8 5L4 9l4 4"], []),
    "Clear": (["M4 7h16", "M9 7V4h6v3", "M6 7l1 13h10l1-13"], []),
    "Metronome": (["M8 21h8l-3-17h-2z", "M12 15l5-7"], []),
    "Check": (["M5 12l4.5 4.5L19 7"], []),
    "Rec": ([], [circle(12, 12, 7)]),
    "Flash": (["M13 2L4 14h7l-1 8 9-12h-7z"], []),
    "Space": (["M4 9V4h5", "M20 9V4h-5", "M4 15v5h5", "M20 15v5h-5", circle(12, 12, 2.5)], []),
    "Eye": (["M2 12s4-6 10-6 10 6 10 6-4 6-10 6S2 12 2 12z", circle(12, 12, 3)], []),
}

TOKEN = re.compile(r"[MmLlHhVvCcSsAaZz]|[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?")
ARGS = {"M": 2, "L": 2, "H": 1, "V": 1, "C": 6, "S": 4, "A": 7, "Z": 0}


def parse(d):
    """SVG path data -> list of polylines [(x, y), ...] in viewBox units."""
    tokens = TOKEN.findall(d)
    polylines, current = [], []
    x = y = start_x = start_y = 0.0
    last_ctrl = None
    command = None
    i = 0
    while i < len(tokens):
        if tokens[i].isalpha():
            command = tokens[i]
            i += 1
            if command in "Zz":
                if current:
                    current.append((start_x, start_y))
                    polylines.append(current)
                    current = []
                x, y = start_x, start_y
                last_ctrl = None
                continue
        upper = command.upper()
        relative = command.islower()
        values = [float(v) for v in tokens[i:i + ARGS[upper]]]
        i += ARGS[upper]
        ox, oy = (x, y) if relative else (0.0, 0.0)
        if upper == "M":
            if current:
                polylines.append(current)
            x, y = ox + values[0], oy + values[1]
            start_x, start_y = x, y
            current = [(x, y)]
            command = "l" if relative else "L"  # further pairs are line-tos
            last_ctrl = None
        elif upper == "L":
            x, y = ox + values[0], oy + values[1]
            current.append((x, y))
            last_ctrl = None
        elif upper == "H":
            x = (x if relative else 0.0) + values[0]
            current.append((x, y))
            last_ctrl = None
        elif upper == "V":
            y = (y if relative else 0.0) + values[0]
            current.append((x, y))
            last_ctrl = None
        elif upper in "CS":
            if upper == "C":
                c1 = (ox + values[0], oy + values[1])
                c2 = (ox + values[2], oy + values[3])
                end = (ox + values[4], oy + values[5])
            else:
                c1 = (2 * x - last_ctrl[0], 2 * y - last_ctrl[1]) if last_ctrl else (x, y)
                c2 = (ox + values[0], oy + values[1])
                end = (ox + values[2], oy + values[3])
            current.extend(cubic((x, y), c1, c2, end))
            last_ctrl = c2
            x, y = end
        elif upper == "A":
            end = (ox + values[5], oy + values[6])
            current.extend(arc((x, y), values[0], values[1], values[2], values[3] != 0, values[4] != 0, end))
            x, y = end
            last_ctrl = None
    if current:
        polylines.append(current)
    return polylines


def cubic(p0, p1, p2, p3, steps=16):
    points = []
    for k in range(1, steps + 1):
        t = k / steps
        u = 1 - t
        points.append((u * u * u * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t * t * t * p3[0],
                       u * u * u * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t * t * t * p3[1]))
    return points


def arc(p0, rx, ry, rotation, large, sweep, p1):
    """SVG endpoint arc -> points after p0 (SVG 1.1 F.6.5 center parameterization)."""
    if rx == 0 or ry == 0:
        return [p1]
    phi = math.radians(rotation)
    cos_p, sin_p = math.cos(phi), math.sin(phi)
    dx, dy = (p0[0] - p1[0]) / 2, (p0[1] - p1[1]) / 2
    x1 = cos_p * dx + sin_p * dy
    y1 = -sin_p * dx + cos_p * dy
    rx, ry = abs(rx), abs(ry)
    scale = (x1 * x1) / (rx * rx) + (y1 * y1) / (ry * ry)
    if scale > 1:
        rx, ry = rx * math.sqrt(scale), ry * math.sqrt(scale)
    num = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1
    den = rx * rx * y1 * y1 + ry * ry * x1 * x1
    factor = math.sqrt(max(0.0, num / den)) if den else 0.0
    if large == sweep:
        factor = -factor
    cx1, cy1 = factor * rx * y1 / ry, -factor * ry * x1 / rx
    cx = cos_p * cx1 - sin_p * cy1 + (p0[0] + p1[0]) / 2
    cy = sin_p * cx1 + cos_p * cy1 + (p0[1] + p1[1]) / 2

    def angle(ux, uy, vx, vy):
        a = math.atan2(ux * vy - uy * vx, ux * vx + uy * vy)
        return a

    theta = angle(1, 0, (x1 - cx1) / rx, (y1 - cy1) / ry)
    delta = angle((x1 - cx1) / rx, (y1 - cy1) / ry, (-x1 - cx1) / rx, (-y1 - cy1) / ry)
    if not sweep and delta > 0:
        delta -= 2 * math.pi
    elif sweep and delta < 0:
        delta += 2 * math.pi
    steps = max(4, int(abs(delta) / (math.pi / 24)))
    points = []
    for k in range(1, steps + 1):
        t = theta + delta * k / steps
        ex, ey = rx * math.cos(t), ry * math.sin(t)
        points.append((cos_p * ex - sin_p * ey + cx, sin_p * ex + cos_p * ey + cy))
    points[-1] = p1
    return points


def segments(polylines):
    out = []
    for line in polylines:
        for a, b in zip(line, line[1:]):
            out.append((a[0], a[1], b[0], b[1]))
        if len(line) == 1:
            out.append((line[0][0], line[0][1], line[0][0], line[0][1]))
    return out


def distance(px, py, seg):
    ax, ay, bx, by = seg
    vx, vy = bx - ax, by - ay
    length2 = vx * vx + vy * vy
    t = 0.0 if length2 == 0 else max(0.0, min(1.0, ((px - ax) * vx + (py - ay) * vy) / length2))
    qx, qy = ax + vx * t - px, ay + vy * t - py
    return math.sqrt(qx * qx + qy * qy)


def inside(px, py, segs):
    crossings = 0
    for ax, ay, bx, by in segs:
        if (ay > py) != (by > py) and px < ax + (py - ay) * (bx - ax) / (by - ay):
            crossings += 1
    return crossings % 2 == 1


def render(stroked, filled):
    """Coverage 0..1 per pixel, rows from the top."""
    unit = SIZE / VIEW
    half = STROKE * 0.5 * unit
    strokes = [(ax * unit, ay * unit, bx * unit, by * unit) for ax, ay, bx, by in segments([p for d in stroked for p in parse(d)])]
    fills = [(ax * unit, ay * unit, bx * unit, by * unit) for ax, ay, bx, by in segments([p for d in filled for p in parse(d)])]
    reach = half + 1.0
    coverage = []
    for row in range(SIZE):
        py = row + 0.5
        row_strokes = [s for s in strokes if min(s[1], s[3]) - reach <= py <= max(s[1], s[3]) + reach]
        values = []
        for col in range(SIZE):
            px = col + 0.5
            value = 0.0
            near = [s for s in row_strokes if min(s[0], s[2]) - reach <= px <= max(s[0], s[2]) + reach]
            if near:
                d = min(distance(px, py, s) for s in near)
                value = max(0.0, min(1.0, half + 0.5 - d))
            if fills:
                d = min(distance(px, py, s) for s in fills)
                edge = max(0.0, min(1.0, 0.5 + d)) if inside(px, py, fills) else max(0.0, min(1.0, 0.5 - d))
                value = max(value, edge)
            values.append(value)
        coverage.append(values)
    return coverage


def build(ctx):
    os.makedirs(ICONS_ROOT, exist_ok=True)
    for name, (stroked, filled) in ICONS.items():
        coverage = render(stroked, filled)
        image = bpy.data.images.new(f"Icon_{name}", SIZE, SIZE, alpha=True)
        pixels = [0.0] * (SIZE * SIZE * 4)
        for row, values in enumerate(coverage):
            base = (SIZE - 1 - row) * SIZE * 4  # Blender rows start at the bottom
            for col, value in enumerate(values):
                i = base + col * 4
                pixels[i] = pixels[i + 1] = pixels[i + 2] = 1.0
                pixels[i + 3] = value
        image.pixels.foreach_set(pixels)
        path = os.path.join(ICONS_ROOT, f"{name}.png")
        image.filepath_raw = path
        image.file_format = "PNG"
        image.save()
        ctx.record(path)
        bpy.data.images.remove(image)
        print(f"[LineIcons] {name}")
