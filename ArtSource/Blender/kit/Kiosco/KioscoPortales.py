"""Kiosco de Jovel's portales (PRD GM-35; the Kiosco feature, part 2; the Kiosco realism feature, part 3), after the
standalone's "the portales": the two-storey colonial fronts round the plaza beyond the street (41 m out), painted in the
town's colours; the Palacio Municipal behind the player; the cathedral in the gap ahead. The fronts, their heights,
arcades, signs and colours come out as in the standalone (its rng(1528) sequence).

The realism feature builds them as the real thing instead of painted cards:
- Arcades: round arches in a 0.6 m wall on pillars with plinths and imposts, the arches' soffits and jambs, a covered
  walk 3 m deep under a beamed ceiling, a glass lantern hanging in every bay, and at the back of the walk the shops'
  lit fronts (a café, a bakery, textiles, crafts, amber and jade, a restaurant, a grocer, one closed for the night).
- Fronts without an arcade: their doors set back in the wall (carved, ajar onto a lit hall, a lit glass shop door).
- Upstairs: windows set back in the wall with their frames and mullions (lit curtains, lace, shutters, dark glass),
  most on a stone balcony slab with an iron railing; a string course at the floor and a moulded cornice under the
  barrel-tile roof.
- Signs: painted boards over the arcades, washed by a lamp; the amber jewellers' (ÁMBAR) real neon, in amber.

Texture set: KioscoFacades (2048 × 1024): each front's wall (its colour, the trims round its arches and windows, the
zócalo, string course and cornice, weathered: grime run down from the cornice and sills, the foot's splash, patches,
cracks) at the density that packs them all, and shared cells: eight shopfronts, eight windows, four doors, the walk's
ceiling and floor, the lantern's glass, and a cell per sign; the emissive map holds the shops' and windows' light, the
lanterns, the light they throw on the walk's ceiling, floor and back wall and spill out round the arches, the street
lamps' glow low on the walls, and the signs.
Modules: Fronts (AR_KioscoFacades: every front, slot LIGHTS; the signs, slot SIGN), Roofs (AR_KioscoClayTiles:
barrel-tile roofs, 1.4 m a repeat), Sides (AR_KioscoPlaster: the fronts' end walls), Balconies (AR_KioscoLattice, slot
FENCE: the balconies' iron railings, probe-lit, two-sided)."""

import math

import numpy as np

import _kiosco as kk
import nm_blender as nm

SEED = 6124
BUDGETS = {"Fronts": 17000, "Roofs": 300, "Sides": 300, "Balconies": 2500}
MAP_W, MAP_H = 2048, 1024
PAD = 2
WALLS = (("#C9873A", "#7A3A1E"), ("#A8402E", "#E8DCC6"), ("#E9E1D0", "#8A2D1F"), ("#3B5D8A", "#E8DCC6"), ("#C96A7B", "#E8DCC6"),
         ("#4E7A5C", "#E8DCC6"), ("#D9B44A", "#7A3A1E"), ("#E7D9BF", "#2F5A44"))
SIGNS = ("CAFÉ", "PAN COLETO", "POZOL", "ÁMBAR", "TEXTILES", "CAFÉ DE CHIAPAS", "TAMALES", "JADE")
SIGN_COLOURS = ("rosa", "turquesa", "ambar", "hierro", "cempasuchil", "violeta")
NEON = ("ÁMBAR",)                            # the jewellers' real neon, in amber; the rest are painted boards
BOARDS = ("#22382D", "#5E2018", "#1F2C46", "#2B2119", "#3E2E1E")
SIGN_H = 0.55                                 # a sign board's height (m)
SIGN_D = 88.0                                 # px a metre on the signs
DEPTH = 3.0                                   # the arcade's walk, front to the shops
WALL_T = 0.6                                  # the arcade wall's thickness
CORNICE = [(0.0, -0.45), (0.06, -0.45), (0.06, -0.38), (0.16, -0.3), (0.3, -0.13), (0.36, -0.13), (0.36, 0.0)]
SHOPS = ("cafe", "bakery", "textiles", "crafts", "closed", "jewels", "restaurant", "grocer")
WINDOWS = ("curtain", "lace", "dark", "shutters", "half", "warm", "dusk", "plants")
DOORS = ("carved", "open", "glass", "green")
SHOP_M, SHOP_D = (4.0, 3.65), 52.0            # a shop cell: metres, px a metre
WINDOW_M, WINDOW_D = (1.25, 1.7), 84.0
DOOR_M, DOOR_D = (1.2, 2.5), 72.0
CEIL_M, CEIL_D = (4.0, 2.4), 36.0
FLOOR_M, FLOOR_D = (4.0, 3.0), 36.0
LAMP_PX = 24
LIT = "#FFD6A0"


def js_round(x):
    """JavaScript's Math.round (halves up), so the bays come out as the standalone's."""
    return math.floor(x + 0.5)


# ---------------------------------------------------------------- the plan


def placements(L):
    """plaza.js's fronts round the plaza: (x0, x1, h, row, options, seed, sign), in the standalone's rng(1528) order."""
    Z = L["plaza"]
    PL = kk.PL()
    front = Z["front"]
    rows = [
        {"row": lambda a, y, d: [-front + d, y, -a], "dir": lambda a, y, d: [d, y, -a], "from": -36, "to": 36},
        {"row": lambda a, y, d: [front - d, y, a], "dir": lambda a, y, d: [-d, y, a], "from": -36, "to": 36},
        {"row": lambda a, y, d: [-a, y, front - d], "dir": lambda a, y, d: [-a, y, -d], "from": -36, "to": 36, "palacio": True},
        {"row": lambda a, y, d: [a, y, -front + d], "dir": lambda a, y, d: [a, y, d], "from": -40, "to": 40, "gap": (-14.5, 14.5)},
    ]
    br2 = kk.rng(1528)
    fronts = []
    state = {"b": 0, "sign": 0}

    def building(x0, x1, h, R, palacio=False):
        w = x1 - x0
        c = WALLS[state["b"] % len(WALLS)]
        if palacio:
            o = {"wall": "#ECE6D8", "trim": "#9A2B1D", "arcade": True, "floor": 4.6, "span": 3.0}
        else:
            arcade = br2() < 0.75
            o = {"wall": c[0], "trim": c[1], "arcade": arcade, "floor": 3.9, "span": 3.2 + br2()}
        seed = 900 + state["b"]
        state["b"] += 1
        sign = None
        if not palacio and br2() < 0.7:
            k = state["sign"] % len(SIGNS)
            state["sign"] += 1
            sw = min(w * 0.7, 1.0 + len(SIGNS[k]) * 0.32)
            sx = (x0 + x1) / 2 + (br2() - 0.5) * (w - sw) * 0.6
            sign = {"word": k, "colour": (state["sign"] * 7) % len(SIGN_COLOURS), "x": sx, "w": sw,
                    "y": PL + o["floor"] - 0.4}
        fronts.append({"x0": x0, "x1": x1, "h": h, "R": R, "o": o, "seed": seed, "sign": sign})

    for R in rows:
        a = R["from"]
        while a < R["to"] - 2:
            w = 7.5 + br2() * 6.5
            if R.get("palacio") and a < -13 and a + w > -13:
                w = -13 - a
            if R.get("palacio") and abs(a + 13) < 0.01:
                building(-13, 13, 11.5, R, True)
                a = 13
                continue
            gap = R.get("gap")
            if gap and a < gap[1] and a + w > gap[0]:
                if a < gap[0]:
                    h = 8 + br2() * 1.5
                    building(a, gap[0], h, R)
                a = gap[1]
                continue
            b = min(R["to"], a + w)
            h = 7.2 + br2() * 2.4
            building(a, b, h, R)
            a = b

    for f in fronts:
        f["bays"] = bays_of(f)
    return fronts


def bays_of(f):
    """Each bay's arch (or door) and window, and which shop, window and door cells it shows (each front's own seed)."""
    o, w = f["o"], f["x1"] - f["x0"]
    n = max(2, js_round(w / o["span"]))
    bw = w / n
    r = kk.rng(f["seed"])
    out = []
    for b in range(n):
        bx0 = f["x0"] + b * bw
        cx = bx0 + bw / 2
        ra = bw * 0.36
        top = o["floor"] - 0.75
        ww = min(1.25, bw * 0.45)
        out.append({"x0": bx0, "x1": bx0 + bw, "cx": cx, "ra": ra, "top": top, "spring": top - ra,
                    "ww": ww, "wy0": o["floor"] + 0.9, "wy1": o["floor"] + 2.6,
                    "shop": int(r() * len(SHOPS)) % len(SHOPS), "window": int(r() * len(WINDOWS)) % len(WINDOWS),
                    "door": int(r() * len(DOORS)) % len(DOORS), "balcony": r() < 0.72})
    return out


# ---------------------------------------------------------------- the geometry


def build(ctx):
    nm.reset_scene(SEED)
    L = kk.L_()
    PL = kk.PL()
    fronts = placements(L)
    cells = facade_maps(ctx, fronts)

    fronts_part = kk.KPart("Fronts")
    roofs = kk.KPart("Roofs")
    sides = kk.KPart("Sides")
    balconies = kk.KPart("Balconies", double=True)
    for i, f in enumerate(fronts):
        with fronts_part.slot(kk.FACADE_LIGHTS):
            build_front(fronts_part, balconies, f, cells, i, PL)
        x0, x1, h, R = f["x0"], f["x1"], f["h"], f["R"]
        w = x1 - x0
        P, D = R["row"], R["dir"]
        sign = f["sign"]
        if sign:
            sx, sw, sy = sign["x"], sign["w"], sign["y"]
            uvf = cells[("sign", i)]
            with fronts_part.slot(kk.FACADE_SIGN), fronts_part.using(uvf):
                a0, a1, y0, y1, d0, d1 = sx - sw / 2, sx + sw / 2, sy - SIGN_H / 2, sy + SIGN_H / 2, 0.02, 0.07
                fronts_part.quad_out([P(a0, y0, d1), P(a1, y0, d1), P(a1, y1, d1), P(a0, y1, d1)], [(0, 1), (1, 1), (1, 0), (0, 0)],
                                     D(0, 0, 1))
                edge = [(0.004, 0.5)] * 4   # the board's edges: its border's colour
                fronts_part.quad_out([P(a0, y1, d0), P(a1, y1, d0), P(a1, y1, d1), P(a0, y1, d1)], edge, D(0, 1, 0))
                fronts_part.quad_out([P(a0, y0, d0), P(a1, y0, d0), P(a1, y0, d1), P(a0, y0, d1)], edge, D(0, -1, 0))
                for ae, s in ((a0, -1), (a1, 1)):
                    fronts_part.quad_out([P(ae, y0, d0), P(ae, y0, d1), P(ae, y1, d1), P(ae, y1, d0)], edge, D(s, 0, 0))
        roofs.quad_out([P(x0 - 0.1, PL + h + 0.02, 0.5), P(x1 + 0.1, PL + h + 0.02, 0.5), P(x1 + 0.1, PL + h + 2.6, -5),
                        P(x0 - 0.1, PL + h + 2.6, -5)], [(0, 0), ((w + 0.2) / 1.4, 0), ((w + 0.2) / 1.4, 4.6), (0, 4.6)], [0, 1, 0])
        for xe in (x0, x1):
            sides.quad_out([P(xe, PL, 0), P(xe, PL, -10), P(xe, PL + h, -10), P(xe, PL + h, 0)],
                           [(0, h / 2), (5, h / 2), (5, 0), (0, 0)], D(-1 if xe < (x0 + x1) / 2 else 1, 0, 0))

    n_bays = sum(len(f["bays"]) for f in fronts)
    print(f"[KioscoPortales] {len(fronts)} fronts, {n_bays} bays, {sum(1 for f in fronts if f['sign'])} signs")
    entries = [kk.export(ctx, fronts_part, "Fronts", BUDGETS["Fronts"]),
               kk.export(ctx, roofs, "Roofs", BUDGETS["Roofs"]),
               kk.export(ctx, sides, "Sides", BUDGETS["Sides"]),
               kk.export(ctx, balconies, "Balconies", BUDGETS["Balconies"])]
    kk.write_sidecar(ctx, entries, "KioscoFacades")


def build_front(part, balconies, f, cells, i, PL):
    """One front, in its row's frame (a along the row, y up, d out toward the plaza): the ground floor (an arcade or
    doors), the string course, the upper floor's windows and balconies, the cornice."""
    x0, x1, h, R, o = f["x0"], f["x1"], f["h"], f["R"], f["o"]
    w = x1 - x0
    P, D = R["row"], R["dir"]
    wall = cells[("front", i)]
    floor = PL + o["floor"]

    def wuv(a, y):
        return wall((a - x0) / w, 1.0 - (y - PL) / h)

    def face(corners, facing, uvf=None):
        """A face from (a, y, d) corners; its UVs project onto the wall's cell unless uvf maps each corner itself."""
        pts = [P(a, y, d) for a, y, d in corners]
        uvs = [uvf(a, y, d) for a, y, d in corners] if uvf else [wuv(a, y) for a, y, d in corners]
        part.face(pts, uvs, facing=D(*facing))

    def rect(a0, y0, a1, y1, d=0.0):
        if a1 - a0 > 1e-4 and y1 - y0 > 1e-4:
            face([(a0, y0, d), (a1, y0, d), (a1, y1, d), (a0, y1, d)], (0, 0, 1))

    def block(a0, y0, d0, a1, y1, d1, top=True, bottom=False):
        """A block standing proud of the wall (front, ends, top; the bottom when it overhangs)."""
        face([(a0, y0, d1), (a1, y0, d1), (a1, y1, d1), (a0, y1, d1)], (0, 0, 1))
        face([(a0, y0, d0), (a0, y0, d1), (a0, y1, d1), (a0, y1, d0)], (-1, 0, 0))
        face([(a1, y0, d1), (a1, y0, d0), (a1, y1, d0), (a1, y1, d1)], (1, 0, 0))
        if top:
            face([(a0, y1, d1), (a1, y1, d1), (a1, y1, d0), (a0, y1, d0)], (0, 1, 0))
        if bottom:
            face([(a0, y0, d0), (a1, y0, d0), (a1, y0, d1), (a0, y0, d1)], (0, -1, 0))

    def cell_uv(key, a0, a1, y0, y1):
        uvf = cells[key]
        return lambda a, y, d: uvf((a - a0) / (a1 - a0), 1.0 - (y - y0) / (y1 - y0))

    ceiling = floor - 0.25
    for b in f["bays"]:
        bx0, bx1, cx = b["x0"], b["x1"], b["cx"]
        if o["arcade"]:
            ra = b["ra"]
            ys, yt = PL + b["spring"], floor
            # the pillars' halves and the spandrel round the arch
            rect(bx0, PL, cx - ra, ys)
            rect(cx + ra, PL, bx1, ys)
            angles = arch_angles(cx, ys, ra, bx0, bx1, yt)
            for t0, t1 in zip(angles[:-1], angles[1:]):
                a_0, a_1 = arch_point(cx, ys, ra, t0), arch_point(cx, ys, ra, t1)
                o_0, o_1 = rect_point(cx, ys, bx0, bx1, yt, t0), rect_point(cx, ys, bx0, bx1, yt, t1)
                face([(a_0[0], a_0[1], 0.0), (o_0[0], o_0[1], 0.0), (o_1[0], o_1[1], 0.0), (a_1[0], a_1[1], 0.0)], (0, 0, 1))
                tm = 0.5 * (t0 + t1)
                face([(a_0[0], a_0[1], 0.0), (a_1[0], a_1[1], 0.0), (a_1[0], a_1[1], -WALL_T), (a_0[0], a_0[1], -WALL_T)],
                     (-math.cos(tm), -math.sin(tm), 0))
            face([(cx - ra, PL, 0.0), (cx - ra, PL, -WALL_T), (cx - ra, ys, -WALL_T), (cx - ra, ys, 0.0)], (1, 0, 0))
            face([(cx + ra, PL, -WALL_T), (cx + ra, PL, 0.0), (cx + ra, ys, 0.0), (cx + ra, ys, -WALL_T)], (-1, 0, 0))
            # the walk behind: its beamed ceiling, its floor, the shop at its back, the lantern
            span = (bx0, bx1)
            face([(bx0, ceiling, -WALL_T), (bx1, ceiling, -WALL_T), (bx1, ceiling, -DEPTH), (bx0, ceiling, -DEPTH)], (0, -1, 0),
                 lambda a, y, d: cells[("ceiling",)]((a - span[0]) / (span[1] - span[0]), (-d - WALL_T) / (DEPTH - WALL_T)))
            face([(bx0, PL + 0.01, -DEPTH), (bx1, PL + 0.01, -DEPTH), (bx1, PL + 0.01, 0.0), (bx0, PL + 0.01, 0.0)], (0, 1, 0),
                 lambda a, y, d: cells[("floor",)]((a - span[0]) / (span[1] - span[0]), -d / DEPTH))
            face([(bx0, PL, -DEPTH), (bx1, PL, -DEPTH), (bx1, ceiling, -DEPTH), (bx0, ceiling, -DEPTH)], (0, 0, 1),
                 cell_uv(("shop", b["shop"]), bx0, bx1, PL, ceiling))
            lantern(part, P, D, cells[("lamp",)], cx, ceiling - 0.7, -WALL_T - 1.2)
        else:
            dw, dh, dd = 1.2, 2.5, 0.3
            rect(bx0, PL, cx - dw / 2, floor)
            rect(cx + dw / 2, PL, bx1, floor)
            rect(cx - dw / 2, PL + dh, cx + dw / 2, floor)
            face([(cx - dw / 2, PL, 0.0), (cx - dw / 2, PL, -dd), (cx - dw / 2, PL + dh, -dd), (cx - dw / 2, PL + dh, 0.0)], (1, 0, 0))
            face([(cx + dw / 2, PL, -dd), (cx + dw / 2, PL, 0.0), (cx + dw / 2, PL + dh, 0.0), (cx + dw / 2, PL + dh, -dd)], (-1, 0, 0))
            face([(cx - dw / 2, PL + dh, 0.0), (cx + dw / 2, PL + dh, 0.0), (cx + dw / 2, PL + dh, -dd), (cx - dw / 2, PL + dh, -dd)],
                 (0, -1, 0))
            face([(cx - dw / 2, PL, -dd), (cx + dw / 2, PL, -dd), (cx + dw / 2, PL + dh, -dd), (cx - dw / 2, PL + dh, -dd)], (0, 0, 1),
                 cell_uv(("door", b["door"]), cx - dw / 2, cx + dw / 2, PL, PL + dh))
            block(cx - dw / 2 - 0.12, PL, 0.0, cx + dw / 2 + 0.12, PL + 0.08, 0.12)   # the doorstep

        # upstairs: the window set back in the wall, on its balcony or its sill
        ww, wy0, wy1 = b["ww"], PL + b["wy0"], PL + b["wy1"]
        wx0, wx1, top = cx - ww / 2, cx + ww / 2, PL + h
        rect(bx0, floor, wx0, top)
        rect(wx1, floor, bx1, top)
        rect(wx0, floor, wx1, wy0)
        rect(wx0, wy1, wx1, top)
        rd = 0.22
        face([(wx0, wy0, 0.0), (wx0, wy0, -rd), (wx0, wy1, -rd), (wx0, wy1, 0.0)], (1, 0, 0))
        face([(wx1, wy0, -rd), (wx1, wy0, 0.0), (wx1, wy1, 0.0), (wx1, wy1, -rd)], (-1, 0, 0))
        face([(wx0, wy1, 0.0), (wx1, wy1, 0.0), (wx1, wy1, -rd), (wx0, wy1, -rd)], (0, -1, 0))
        face([(wx0, wy0, -rd), (wx1, wy0, -rd), (wx1, wy0, 0.0), (wx0, wy0, 0.0)], (0, 1, 0))
        face([(wx0, wy0, -rd), (wx1, wy0, -rd), (wx1, wy1, -rd), (wx0, wy1, -rd)], (0, 0, 1),
             cell_uv(("window", b["window"]), wx0, wx1, wy0, wy1))
        if b["balcony"]:
            a0, a1, depth = wx0 - 0.3, wx1 + 0.3, 0.55
            block(a0, wy0 - 0.14, 0.0, a1, wy0, depth, bottom=True)
            railing(balconies, P, D, a0, a1, wy0, depth)
        else:
            block(wx0 - 0.08, wy0 - 0.1, 0.0, wx1 + 0.08, wy0, 0.1, bottom=True)

    # the string course and the cornice
    block(x0, floor - 0.05, 0.0, x1, floor + 0.18, 0.1, bottom=True)
    for (d_0, y_0), (d_1, y_1) in zip(CORNICE[:-1], CORNICE[1:]):
        nd, ny = (y_1 - y_0), -(d_1 - d_0)            # the profile's outward normal
        face([(x0, PL + h + y_0, d_0), (x1, PL + h + y_0, d_0), (x1, PL + h + y_1, d_1), (x0, PL + h + y_1, d_1)], (0, ny, nd))
    face([(x0, PL + h, 0.36), (x1, PL + h, 0.36), (x1, PL + h, 0.0), (x0, PL + h, 0.0)], (0, 1, 0))


def arch_point(cx, ys, ra, t):
    return cx + ra * math.cos(t), ys + ra * math.sin(t)


def rect_point(cx, ys, bx0, bx1, yt, t):
    """Where the ray from the arch's centre at angle t meets the bay's outline above the spring (sides and top)."""
    c, s = math.cos(t), math.sin(t)
    best = None
    for k, (edge, axis) in enumerate(((bx0, 0), (bx1, 0), (yt, 1))):
        comp = c if axis == 0 else s
        if abs(comp) < 1e-9:
            continue
        r = (edge - (cx if axis == 0 else ys)) / comp
        if r <= 0:
            continue
        x, y = cx + r * c, ys + r * s
        if axis == 0 and ys - 1e-6 <= y <= yt + 1e-6 or axis == 1 and bx0 - 1e-6 <= x <= bx1 + 1e-6:
            if best is None or r < best[0]:
                best = (r, (x, y))
    return best[1]


def arch_angles(cx, ys, ra, bx0, bx1, yt, n=10):
    """The arch's angles from π to 0, with the bay's top corners' directions added so the spandrel's quads keep them."""
    angles = {math.pi - k * math.pi / n for k in range(n + 1)}
    angles.add(math.atan2(yt - ys, bx0 - cx))
    angles.add(math.atan2(yt - ys, bx1 - cx))
    return sorted(angles, reverse=True)


def lantern(part, P, D, uvf, a, y, d):
    """A glass lantern hanging in the walk: four panes and a base on the lamp cell, its iron cap a darker border."""
    s, hgt = 0.11, 0.32
    corners = [(a - s, d - s), (a + s, d - s), (a + s, d + s), (a - s, d + s)]
    with part.using(uvf):
        for k in range(4):
            (a_0, d_0), (a_1, d_1) = corners[k], corners[(k + 1) % 4]
            mid = (0.5 * (a_0 + a_1) - a, 0.5 * (d_0 + d_1) - d)
            part.face([P(a_0, y, d_0), P(a_1, y, d_1), P(a_1, y + hgt, d_1), P(a_0, y + hgt, d_0)], [(0, 1), (1, 1), (1, 0), (0, 0)],
                      facing=D(mid[0], 0, mid[1]))
        part.face([P(a - s, y, d + s), P(a + s, y, d + s), P(a + s, y, d - s), P(a - s, y, d - s)],
                  [(0.3, 0.7), (0.7, 0.7), (0.7, 0.3), (0.3, 0.3)], facing=D(0, -1, 0))


def railing(part, P, D, a0, a1, y0, depth):
    """A balcony's railing: the lattice's panels across the front and up the two ends (0.95 m; one repeat, 0.89 m, a
    panel), the top rail on the lattice's top bar."""
    hgt = 0.95
    across = max(1, round((a1 - a0) / 0.89))
    with part.slot(kk.LATTICE_FENCE):
        part.face([P(a0, y0, depth - 0.02), P(a1, y0, depth - 0.02), P(a1, y0 + hgt, depth - 0.02), P(a0, y0 + hgt, depth - 0.02)],
                  [(0, 0), (across, 0), (across, 1), (0, 1)], facing=D(0, 0, 1))
        ends = max(1, round(depth / 0.6)) * 0.5
        for ae, s in ((a0, -1), (a1, 1)):
            part.face([P(ae, y0, 0.0), P(ae, y0, depth - 0.02), P(ae, y0 + hgt, depth - 0.02), P(ae, y0 + hgt, 0.0)],
                      [(0, 0), (ends, 0), (ends, 1), (0, 1)], facing=D(s, 0, 0))


# ---------------------------------------------------------------- the maps


class Cell:
    """A canvas in metres: (a, y) from its bottom-left corner, D px a metre."""

    def __init__(self, w_m, h_m, density, fill):
        self.D = density
        self.W, self.H = max(8, int(round(w_m * density))), max(8, int(round(h_m * density)))
        self.w_m, self.h_m = self.W / density, self.H / density
        self.al = kk.Canvas(self.W, self.H, fill)
        self.em = kk.Canvas(self.W, self.H, "#000000")
        self.hgt = np.zeros((self.H, self.W))
        self.glass = np.zeros((self.H, self.W))

    def X(self, a):
        return a * self.D

    def Y(self, y):
        return self.H - y * self.D

    def rect(self, a0, y0, a1, y1):
        return self.al.rect(self.X(a0), self.Y(y1), (a1 - a0) * self.D, (y1 - y0) * self.D)

    def put(self, cover, colour=None, mm=None, glow=None, glass=False, alpha=1.0):
        if colour is not None:
            self.al.paint(cover, colour, alpha)
        if glow is not None:
            self.em.paint(cover, glow, alpha)
        if (mm is not None or glass) and cover.arr.size:
            rows, cols = cover.arr.shape
            sl = (slice(cover.j0, cover.j0 + rows), slice(cover.i0, cover.i0 + cols))
            k = np.clip(cover.arr * alpha, 0.0, 1.0)
            if mm is not None:
                self.hgt[sl] = self.hgt[sl] * (1.0 - k) + mm * k
            if glass:
                self.glass[sl] = np.maximum(self.glass[sl], k)

    def box(self, a0, y0, a1, y1, colour=None, mm=None, glow=None, glass=False, alpha=1.0):
        self.put(self.rect(a0, y0, a1, y1), colour, mm, glow, glass, alpha)

    def grid(self):
        yy, xx = np.mgrid[0:self.H, 0:self.W]
        return (xx + 0.5) / self.D, (self.H - (yy + 0.5)) / self.D


def lin(c):
    return np.array(kk.lin(c))


def weather(c, seed, ledges=(), foot=0.6, strength=1.0):
    """A plastered wall's age on a cell's albedo (linear): a patchy wash, grime run down from the ledges, the foot's
    splash, a few repaired patches, hairline cracks; returns (albedo, extra height)."""
    sel = kk.selva
    A, Y = c.grid()
    shape = (c.H, c.W)
    big = kk.noise(shape, seed, beta=3.2, low_cut=1.5)
    streak = kk.noise(shape, seed + 1, beta=2.8, low_cut=3.0, stretch=(1.0, 8.0))
    patch = sel.smoothstep(0.6, 0.64, kk.noise(shape, seed + 2, beta=3.6, low_cut=2.0))
    cracks = np.clip(1.0 - np.abs(kk.noise(shape, seed + 3, beta=3.2, low_cut=2.0) - 0.5) * 45.0, 0.0, 1.0)
    grime = np.zeros(shape)
    for ledge in ledges:
        below = ledge - Y
        grime = np.maximum(grime, np.where(below > 0.0, np.exp(-below / 1.3), 0.0) * sel.smoothstep(0.42, 0.68, streak))
    splash = np.exp(-np.maximum(Y, 0.0) / foot) * (0.6 + 0.4 * kk.noise(shape, seed + 4, beta=2.4, low_cut=8.0))
    k = (0.9 + 0.2 * (big - 0.5) + 0.05 * patch) * (1.0 - strength * (0.3 * grime + 0.28 * splash + 0.2 * cracks))
    return c.al.linear() * k[..., None], 1.2 * (big - 0.5) - 0.8 * cracks - 0.4 * patch


def wall_cell(f, density):
    """A front's wall: its colour, the trims round its arches (or doors) and windows, the zócalo, the string course, the
    balconies' slabs and the cornice in its trim colour, weathered."""
    o, w, h = f["o"], f["x1"] - f["x0"], f["h"]
    c = Cell(w, h, density, o["wall"])
    trim, stone = o["trim"], "#B9AE98"
    x0 = f["x0"]
    floor = o["floor"]
    c.box(0, 0, w, 0.6, trim, 10.0)                               # the zócalo
    c.box(0, floor - 0.05, w, floor + 0.18, trim, 14.0)           # the string course
    c.box(0, h - 0.45, w, h, trim, 18.0)                          # the cornice
    ledges = [h - 0.45, floor - 0.05]
    for b in f["bays"]:
        cx = b["cx"] - x0
        if o["arcade"]:
            ra, ys = b["ra"], b["spring"]
            ring = [(c.X(cx - ra - 0.18), c.Y(0))] + [(c.X(cx + (ra + 0.18) * math.cos(t)), c.Y(ys + (ra + 0.18) * math.sin(t)))
                                                     for t in np.linspace(math.pi, 0.0, 33)] + [(c.X(cx + ra + 0.18), c.Y(0))]
            c.put(c.al.poly(ring), trim, 8.0)
            hole = [(c.X(cx - ra + 0.02), c.Y(0))] + [(c.X(cx + (ra - 0.02) * math.cos(t)), c.Y(ys + (ra - 0.02) * math.sin(t)))
                                                     for t in np.linspace(math.pi, 0.0, 33)] + [(c.X(cx + ra - 0.02), c.Y(0))]
            c.put(c.al.poly(hole), o["wall"], 0.0)                 # the soffit and jambs show the wall's colour
            for a in (b["x0"] - x0, b["x1"] - x0):                 # the pillars' imposts and plinths
                c.box(a - 0.5, ys - 0.08, a + 0.5, ys + 0.08, stone, 16.0)
            ledges.append(ys - 0.08)
        else:
            c.box(cx - 0.75, 0, cx + 0.75, 2.65, trim, 8.0)
            c.box(cx - 0.6, 0, cx + 0.6, 2.5, "#3A2A1E", 0.0)
        ww, wy0, wy1 = b["ww"], b["wy0"], b["wy1"]
        c.box(cx - ww / 2 - 0.13, wy0 - 0.05, cx + ww / 2 + 0.13, wy1 + 0.13, trim, 8.0)
        c.box(cx - ww / 2 - 0.13, wy1 + 0.04, cx + ww / 2 + 0.13, wy1 + 0.2, trim, 14.0)   # the lintel's hood
        c.box(cx - ww / 2, wy0, cx + ww / 2, wy1, "#2A2018", 0.0)
        if b["balcony"]:
            c.box(cx - ww / 2 - 0.3, wy0 - 0.14, cx + ww / 2 + 0.3, wy0, stone, 20.0)
        else:
            c.box(cx - ww / 2 - 0.08, wy0 - 0.1, cx + ww / 2 + 0.08, wy0, stone, 16.0)
        ledges.append(wy0 - 0.14)
    albedo, extra = weather(c, f["seed"], ledges)
    # The light on the wall: the street's lamps low on the ground floor, and round each arch its lantern's light spilling
    # out of the walk onto the pillars, the spandrels and the soffit.
    A, Y = c.grid()
    light = 0.12 * np.exp(-Y / 2.5)
    if o["arcade"]:
        for b in f["bays"]:
            d2 = ((A - (b["cx"] - x0)) / 1.6) ** 2 + ((Y - b["spring"] + 0.3) / 1.4) ** 2
            light = light + 0.45 * np.exp(-d2) * (Y < floor)
    em = albedo * lin("#FFD8A0") * np.clip(light, 0.0, 0.6)[..., None]
    return albedo, em, c.hgt + extra, np.full((c.H, c.W), 0.93), c


def interior(c, a0, y0, a1, y1, kind, r):
    """A lit interior seen through an opening: its back wall warm, its contents by kind."""
    warm = {"jewels": ("#F4E6CC", "#FFF0D8"), "closed": ("#2A2622", "#000000")}.get(kind, ("#E9B57A", LIT))
    k = 0.9 if kind != "closed" else 0.0
    c.box(a0, y0, a1, y1, warm[0], -60.0, warm[1] if k else None, glass=True)
    for j in range(12):   # the light falling off toward the floor and the sides
        t = j / 12
        c.box(a0, y0, a1, y0 + (y1 - y0) * (0.35 - 0.3 * t), "#000000", glow="#000000", alpha=0.06)
    w, h = a1 - a0, y1 - y0
    if kind == "cafe":
        c.box(a0, y0, a1, y0 + 0.95, "#5A3A22", glow="#6A3A16")
        for s in range(3):
            x = a0 + w * (0.2 + 0.3 * s)
            c.put(c.al.circle(c.X(x), c.Y(y1 - 0.25), 0.05 * c.D), "#FFF2D6", glow="#FFF2D6")
            c.box(x - 0.18, y0 + 0.6, x + 0.18, y0 + 0.66, "#2A1A10")
    elif kind == "bakery":
        for k_ in range(4):
            yy = y0 + 0.5 + k_ * 0.42
            c.box(a0 + 0.05, yy, a1 - 0.05, yy + 0.04, "#4A2E18")
            for s in range(int(w / 0.16)):
                c.put(c.al.ellipse(c.X(a0 + 0.12 + s * 0.16), c.Y(yy + 0.08), 0.065 * c.D, 0.045 * c.D), "#C88A3E", glow="#B8702A")
    elif kind == "textiles":
        cols = ("#B0203A", "#2B3F8F", "#C8326E", "#2F7A4A", "#E0A030", "#6A2A7A", "#C04020")
        for s in range(int(w / 0.22)):
            x = a0 + 0.06 + s * 0.22
            c.box(x, y0 + 0.4 + 0.3 * r(), x + 0.18, y1 - 0.2, cols[s % len(cols)], glow=cols[s % len(cols)], alpha=0.95)
            c.box(x, y0 + 0.9, x + 0.18, y0 + 0.95, "#F0E0C0", alpha=0.8)
    elif kind == "crafts":
        for k_ in range(3):
            yy = y0 + 0.45 + k_ * 0.55
            c.box(a0 + 0.05, yy, a1 - 0.05, yy + 0.04, "#3A2614")
            for s in range(int(w / 0.25)):
                x = a0 + 0.15 + s * 0.25
                c.put(c.al.ellipse(c.X(x), c.Y(yy + 0.13), 0.08 * c.D, 0.1 * c.D), "#A0502E" if s % 3 else "#3A5A7A", glow="#7A3A1A")
    elif kind == "jewels":
        c.box(a0 + 0.1, y0 + 0.6, a1 - 0.1, y0 + 1.0, "#1E1A16", glow="#30281E")
        for s in range(int(w / 0.09)):
            x = a0 + 0.15 + s * 0.09
            col = "#FFB43A" if s % 2 else "#4ACB8A"
            c.put(c.al.circle(c.X(x), c.Y(y0 + 0.85 + 0.06 * (s % 3)), 0.025 * c.D), col, glow=col)
    elif kind == "restaurant":
        for s in range(int(w / 0.5)):
            x = a0 + 0.3 + s * 0.5
            c.box(x - 0.2, y0 + 0.7, x + 0.2, y0 + 0.75, "#3A2214")
            c.box(x - 0.03, y0, x + 0.03, y0 + 0.7, "#3A2214")
        for s in range(int(w / 0.18)):
            col = ("#D8344E", "#2A9A8A", "#E8A030", "#7A3AA0")[s % 4]
            c.box(a0 + s * 0.18, y1 - 0.35, a0 + s * 0.18 + 0.14, y1 - 0.2, col, glow=col, alpha=0.9)
    elif kind == "grocer":
        for k_ in range(4):
            yy = y0 + 0.4 + k_ * 0.4
            c.box(a0 + 0.05, yy, a1 - 0.05, yy + 0.03, "#3A2A1A")
            for s in range(int(w / 0.1)):
                col = ("#C83A2A", "#E8C040", "#3A7A3A", "#E8E0D0", "#2A4A8A")[(s * 7 + k_) % 5]
                c.box(a0 + 0.08 + s * 0.1, yy + 0.03, a0 + 0.15 + s * 0.1, yy + 0.2 + 0.08 * r(), col, glow=col, alpha=0.9)
    elif kind == "closed":
        for k_ in range(int(h / 0.08)):
            yy = y0 + k_ * 0.08
            c.box(a0, yy, a1, yy + 0.02, "#46423C", 4.0)
        c.box(a0, y0, a1, y1, "#6A665E", alpha=0.35)


def shop_cell(kind, seed):
    """The back of the walk, one bay: the shop's front in cream plaster (an oxblood zócalo), its door and window open
    onto the lit shop, a small painted sign; the lantern's light on the wall."""
    w, h = SHOP_M
    c = Cell(w, h, SHOP_D, "#E2D3B6")
    r = kk.rng(seed)
    c.box(0, 0, w, 0.8, "#7A2E1E", 10.0)
    dx0, dx1, wx0, wx1 = 0.45, 1.75, 2.15, 3.65
    c.box(dx0 - 0.12, 0, dx1 + 0.12, 2.75, "#6A4A30", 8.0)
    c.box(wx0 - 0.1, 0.7, wx1 + 0.1, 2.4, "#6A4A30", 8.0)
    interior(c, dx0, 0.0, dx1, 2.6, kind, r)
    interior(c, wx0, 0.8, wx1, 2.3, kind, r)
    if kind != "closed":
        c.box(wx0, 0.8, wx1, 2.3, "#FFFFFF", alpha=0.06)       # the glass
        c.box(wx0 + (wx1 - wx0) / 2 - 0.02, 0.8, wx0 + (wx1 - wx0) / 2 + 0.02, 2.3, "#3A2818", 2.0)
    c.box(0.6, 2.9, 3.4, 3.25, ("#22382D", "#5E2018", "#1F2C46", "#E6DCC4")[seed % 4], 6.0)
    A, Y = c.grid()
    pool = np.exp(-(((A - w / 2) / 1.8) ** 2 + ((Y - h) / 1.6) ** 2)) * 0.22
    em = c.em.linear() + lin("#FFC890") * pool[..., None] * (1.0 - c.glass[..., None])
    albedo, extra = weather(c, seed, ledges=(0.8,), strength=0.6)
    rough = np.clip(0.93 - 0.75 * c.glass, 0.1, 1.0)
    return albedo, em, c.hgt + extra, rough, c


def window_cell(kind, seed):
    """An upstairs window: its painted wooden frame and mullions round the glass, and what is behind it."""
    w, h = WINDOW_M
    c = Cell(w, h, WINDOW_D, "#3A2818")
    r = kk.rng(seed)
    f, g0, g1 = 0.07, 0.07, h - 0.07
    if kind == "curtain":
        c.box(f, g0, w - f, g1, "#E3B070", -30.0, "#FFC48A", glass=True)
        for s in range(14):
            c.box(f + s * 0.08, g0, f + s * 0.08 + 0.03, g1, "#B07838", glow="#B06A30", alpha=0.5)
    elif kind == "lace":
        c.box(f, g0, w - f, g1, "#F2E6CC", -30.0, "#FFE2B4", glass=True)
        for s in range(60):
            c.put(c.al.circle(c.X(f + r() * (w - 2 * f)), c.Y(g0 + r() * (g1 - g0)), 0.015 * c.D), "#C8B898", glow="#A08868")
    elif kind == "dark":
        c.box(f, g0, w - f, g1, "#14181C", -30.0, glass=True)
        c.put(c.al.poly([(c.X(f), c.Y(g1)), (c.X(f + 0.5), c.Y(g1)), (c.X(f), c.Y(g1 - 0.8))]), "#3A4652", alpha=0.6)
    elif kind == "shutters":
        c.box(f, g0, w - f, g1, "#2E4A36", -10.0)
        for s in range(int((g1 - g0) / 0.06)):
            c.box(f, g0 + s * 0.06, w - f, g0 + s * 0.06 + 0.015, "#1A2C20", -12.0)
        c.box(w / 2 - 0.015, g0, w / 2 + 0.015, g1, "#1A2C20", -8.0)
    elif kind == "half":
        c.box(f, g0, w - f, g1, "#D89A58", -40.0, LIT, glass=True)
        c.box(f, g0, w / 2, g1, "#5A3A22", -10.0)
        for s in range(int((g1 - g0) / 0.06)):
            c.box(f, g0 + s * 0.06, w / 2, g0 + s * 0.06 + 0.015, "#3A2414", -12.0)
        c.box(w * 0.68, g0 + 0.3, w * 0.8, g0 + 0.75, "#3A2214")                     # a lamp's silhouette
        c.put(c.al.ellipse(c.X(w * 0.74), c.Y(g0 + 0.85), 0.12 * c.D, 0.09 * c.D), "#FFE8C0", glow="#FFE8C0")
    elif kind == "warm":
        c.box(f, g0, w - f, g1, "#C8603A", -30.0, "#FFA070", glass=True)
        for s in range(10):
            c.box(f + s * 0.11, g0, f + s * 0.11 + 0.04, g1, "#8A3A22", glow="#8A3A1A", alpha=0.5)
    elif kind == "dusk":
        c.box(f, g0, w - f, g1, "#1E2430", -30.0, "#2A3650", glass=True)
    elif kind == "plants":
        c.box(f, g0, w - f, g1, "#E8B878", -30.0, LIT, glass=True)
        for s in range(4):
            x = f + 0.12 + s * 0.27
            c.box(x - 0.07, g0, x + 0.07, g0 + 0.16, "#8A4A2A")
            for k_ in range(9):
                c.put(c.al.ellipse(c.X(x + (r() - 0.5) * 0.24), c.Y(g0 + 0.2 + r() * 0.3), 0.05 * c.D, 0.025 * c.D, r() * 3), "#1E3A1A")
    # the mullions and transoms, the frame's inner moulding
    for x in (w / 2,):
        c.box(x - 0.025, g0, x + 0.025, g1, "#3A2818", 6.0)
    for y in (g0 + (g1 - g0) / 3, g0 + 2 * (g1 - g0) / 3):
        c.box(f, y - 0.02, w - f, y + 0.02, "#3A2818", 6.0)
    for a0, y0, a1, y1 in ((0, 0, w, f), (0, h - f, w, h), (0, 0, f, h), (w - f, 0, w, h)):
        c.box(a0, y0, a1, y1, "#4A3220", 10.0)
    albedo = c.al.linear()
    rough = np.clip(0.75 - 0.6 * c.glass, 0.08, 1.0)
    return albedo, c.em.linear(), c.hgt, rough, c


def door_cell(kind, seed):
    """A street door: carved double leaves, one ajar onto a lit hall, a lit glass shop door, a green-painted door."""
    w, h = DOOR_M
    wood = {"green": "#2E4A36"}.get(kind, "#4A2E18")
    c = Cell(w, h, DOOR_D, wood)
    r = kk.rng(seed)
    if kind == "open":
        interior(c, w / 2, 0.0, w, h, "restaurant" if seed % 2 else "cafe", r)
    if kind == "glass":
        interior(c, 0.1, 0.1, w - 0.1, h - 0.1, "grocer", r)
        c.box(0.1, 0.1, w - 0.1, h - 0.1, "#FFFFFF", alpha=0.08)
    else:
        for s in (0, 1):
            if kind == "open" and s == 1:
                continue
            for j in range(3):
                a0 = 0.08 + s * w / 2
                y0 = 0.15 + j * 0.78
                c.box(a0, y0, a0 + w / 2 - 0.16, y0 + 0.62, "#000000", -6.0, alpha=0.25)
                c.box(a0 + 0.06, y0 + 0.06, a0 + w / 2 - 0.22, y0 + 0.56, wood, -3.0)
        c.put(c.al.circle(c.X(w / 2 - 0.08), c.Y(1.1), 0.03 * c.D), "#B58B3A", 4.0)
    c.box(w / 2 - 0.015, 0, w / 2 + 0.015, h, "#000000", -8.0, alpha=0.5)
    albedo = c.al.linear()
    rough = np.clip(0.7 - 0.55 * c.glass, 0.1, 1.0)
    return albedo, c.em.linear(), c.hgt, rough, c


def ceiling_cell():
    """The walk's ceiling: boards on vigas running back from the arches, warm round the lantern."""
    w, h = CEIL_M
    c = Cell(w, h, CEIL_D, "#6A4A32")
    a = 0.1
    while a < w:
        c.box(a, 0, a + 0.15, h, "#3A281A", 30.0)
        a += 0.55
    A, Y = c.grid()
    pool = np.exp(-(((A - w / 2) / 1.3) ** 2 + ((Y - h / 2) / 1.0) ** 2))
    em = lin("#FFB870") * (0.05 + 0.4 * pool)[..., None]
    grain = kk.noise((c.H, c.W), SEED + 11, beta=2.4, low_cut=4.0, stretch=(6.0, 1.0))
    albedo = c.al.linear() * (0.9 + 0.2 * (grain - 0.5))[..., None]
    return albedo, em, c.hgt + 1.0 * (grain - 0.5), np.full((c.H, c.W), 0.8), c


def floor_cell():
    """The walk's floor: worn terracotta tiles in a lantern's pool of light."""
    w, h = FLOOR_M
    c = Cell(w, h, FLOOR_D, "#2E1E16")
    r = kk.rng(77)
    s = 0.3
    for i in range(int(w / s) + 1):
        for j in range(int(h / s) + 1):
            t = 0.85 + 0.3 * r()
            c.box(i * s + 0.01, j * s + 0.01, i * s + s - 0.01, j * s + s - 0.01, (0.55 * t, 0.3 * t, 0.2 * t), 3.0)
    A, Y = c.grid()
    pool = np.exp(-(((A - w / 2) / 1.4) ** 2 + ((Y - h * 0.6) / 1.2) ** 2))
    em = lin("#FFB870") * (0.03 + 0.25 * pool)[..., None]
    return c.al.linear(), em, c.hgt, np.full((c.H, c.W), 0.7), c


def lamp_cell():
    c = Cell(LAMP_PX, LAMP_PX, 1.0, "#1A1612")
    c.box(3, 3, LAMP_PX - 3, LAMP_PX - 3, "#FFE6B8", 0.0, "#FFD89A", glass=True)
    return c.al.linear(), c.em.linear(), c.hgt, np.full((c.H, c.W), 0.3), c


def sign_cell(word, colour, width_m, seed):
    """A sign: most a painted board (cream letters on its colour, a lamp's wash from above); ÁMBAR real neon, in amber."""
    c = Cell(width_m, SIGN_H, SIGN_D, BOARDS[seed % len(BOARDS)])
    W, H = c.W, c.H
    if word in NEON:
        c.al = kk.Canvas(W, H, "#16110E")
        kk.neon_text(c.em, word, 4, 4, W - 4, H - 4, kk.L_()["palette"]["ambar"], width_frac=0.1)
        tube = np.clip(c.em.rgb.max(axis=2), 0.0, 1.0)
        c.al.paint(tube, np.array([0.85, 0.82, 0.78]), 0.5)
        em = c.em.linear()
    else:
        c.al.stroke([(2, 2), (W - 2, 2), (W - 2, H - 2), (2, H - 2)], 2.5, "#C9A95A", closed=True)
        cover = kk.neon_text(c.al, word, 6, 5, W - 6, H - 5, "#EDE2C4", width_frac=0.15)
        A, Y = c.grid()
        wash = np.clip(0.12 + 0.3 * (Y / SIGN_H) ** 2, 0.0, 1.0)
        em = c.al.linear() * (wash * (1.0 + 0.8 * cover))[..., None] * lin("#FFE2B0")
        c.hgt += 4.0 * cover
    return c.al.linear(), em, c.hgt, np.full((c.H, c.W), 0.55), c


def pack(sizes, W, H):
    """Shelf packing, tallest first: {key: (x, y)} or None when they don't fit."""
    order = sorted(sizes, key=lambda k: (-sizes[k][1], -sizes[k][0], str(k)))
    x = y = shelf = 0
    out = {}
    for k in order:
        w, h = sizes[k][0] + 2 * PAD, sizes[k][1] + 2 * PAD
        if w > W:
            return None
        if x + w > W:
            x, y, shelf = 0, y + shelf, 0
        if y + h > H:
            return None
        out[k] = (x + PAD, y + PAD)
        x += w
        shelf = max(shelf, h)
    return out


def facade_maps(ctx, fronts):
    """Draws the walls, the shared cells and the signs, packs them into KioscoFacades and returns each one's
    (u, v) -> atlas map (v down the cell, as the canvas)."""
    def size(w_m, h_m, d):
        return max(8, int(round(w_m * d))), max(8, int(round(h_m * d)))

    fixed = {}
    for k in range(len(SHOPS)):
        fixed[("shop", k)] = size(*SHOP_M, SHOP_D)
    for k in range(len(WINDOWS)):
        fixed[("window", k)] = size(*WINDOW_M, WINDOW_D)
    for k in range(len(DOORS)):
        fixed[("door", k)] = size(*DOOR_M, DOOR_D)
    fixed[("ceiling",)] = size(*CEIL_M, CEIL_D)
    fixed[("floor",)] = size(*FLOOR_M, FLOOR_D)
    fixed[("lamp",)] = (LAMP_PX, LAMP_PX)
    for i, f in enumerate(fronts):
        if f["sign"]:
            fixed[("sign", i)] = size(f["sign"]["w"], SIGN_H, SIGN_D)
    density = 22.0
    while True:
        sizes = dict(fixed)
        for i, f in enumerate(fronts):
            sizes[("front", i)] = size(f["x1"] - f["x0"], f["h"], density)
        places = pack(sizes, MAP_W, MAP_H)
        if places is not None:
            break
        density *= 0.97
    print(f"[KioscoPortales] the walls at {density:.1f} px a metre")

    drawn = {}
    for i, f in enumerate(fronts):
        drawn[("front", i)] = wall_cell(f, density)
        if f["sign"]:
            s = f["sign"]
            drawn[("sign", i)] = sign_cell(SIGNS[s["word"]], SIGN_COLOURS[s["colour"]], s["w"], i)
    for k, kind in enumerate(SHOPS):
        drawn[("shop", k)] = shop_cell(kind, SEED + 100 + k)
    for k, kind in enumerate(WINDOWS):
        drawn[("window", k)] = window_cell(kind, SEED + 200 + k)
    for k, kind in enumerate(DOORS):
        drawn[("door", k)] = door_cell(kind, SEED + 300 + k)
    drawn[("ceiling",)] = ceiling_cell()
    drawn[("floor",)] = floor_cell()
    drawn[("lamp",)] = lamp_cell()

    albedo = np.tile(lin("#D8CDB8"), (MAP_H, MAP_W, 1))
    emissive = np.zeros((MAP_H, MAP_W, 3))
    height = np.zeros((MAP_H, MAP_W))
    rough = np.full((MAP_H, MAP_W), 0.9)
    maps = {}
    for k, (al, em, hg, ro, c) in drawn.items():
        x, y = places[k]
        hh, ww = al.shape[:2]
        assert (ww, hh) == sizes[k], (k, (ww, hh), sizes[k])
        sl = (slice(y - PAD, y + hh + PAD), slice(x - PAD, x + ww + PAD))
        albedo[sl] = np.pad(al, ((PAD, PAD), (PAD, PAD), (0, 0)), mode="edge")
        emissive[sl] = np.pad(em, ((PAD, PAD), (PAD, PAD), (0, 0)), mode="edge")
        height[sl] = np.pad(hg, PAD, mode="edge")
        rough[sl] = np.pad(ro, PAD, mode="edge")
        e = 0.5
        u0, v0 = (x + e) / MAP_W, (y + e) / MAP_H
        du, dv = (ww - 2 * e) / MAP_W, (hh - 2 * e) / MAP_H
        maps[k] = (lambda u0, v0, du, dv: (lambda u, v: (u0 + du * u, v0 + dv * v)))(u0, v0, du, dv)

    texel = 1000.0 / density
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5, wrap=False)
    kk.save_set(ctx, "KioscoFacades", albedo, height, occlusion, rough, emissive=np.clip(emissive, 0.0, 1.0), texel_mm=(texel, texel),
                wrap=False)
    return maps
