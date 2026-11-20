"""Kiosco de Jovel's cathedral (PRD GM-35; the Kiosco feature, part 2), after the standalone's "the cathedral": San
Cristóbal's ochre baroque façade across the plaza at z 44 (Unity), 24 m wide and 19 m to the cross, framed by the
bandstand's front face: the stone zócalo; three storeys of paired Solomonic columns with their bases and capitals;
argamasa reliefs (vines, leaves, rosettes) framed in red; shell niches with candles for the fiesta; the portal's mouldings
and carved doors ajar onto the lit nave; cornices with dentils; the choir window; the remate's scrolls, óculo, panels
and pinnacles; the nave and the tower with its lit belfry and cupola behind; the atrium with its railing; the
floodlight washing up the façade from its foot.

Texture sets:
- KioscoCathedral (1024², a zones set): plaza.js's cathedralTex at 42.7 px a metre (1024 px across the 24 m; the 19 m
  of height fill rows 0–811, the rest ochre) as the albedo, the stucco's relief in the normal map and occlusion, and its
  light lines in four zones (r: storey 1 on low, g: storey 2 on lowmid, b: the remate on mid, a: the outline, cornices
  and pilasters on presence). UVs project the façade: u = (x + 12) / 24, v = (19 − y) / 24 (canvas v).
- KioscoOchre (512²): ochre stucco #e3a536, 2 m a repeat (the nave and the tower).
- KioscoClayTiles (512²): plaza.js's roofTileTex, barrel tiles in rows, 1.4 m a repeat (the nave's roof; the portales'
  roofs share it).
Modules: Facade (AR_KioscoCathedral: the outline, plus the cornices' and pilasters' boxes projected onto the same art so
their light lines show in front of the façade), White (AR_KioscoPlaster: columns, bases and capitals, the arches'
mouldings, pinnacles, the tower's white bands, the cupola, the cross, the atrium's wall), Ochre (AR_KioscoOchre), Wood
(AR_KioscoTrim, wood band: the doors), Roof (AR_KioscoClayTiles), Windows (AR_KioscoLamps, slot WINDOW: the belfry, the
doors' crack), Atrium (AR_KioscoFlagstone), Rails (AR_KioscoIron), Flood (AR_KioscoFlood, NM_Glow: one quad, v 0 at its
foot and 1 at its top), Candles (AR_KioscoLights, NM_Glow: the niches' candles)."""

import math

import numpy as np

import _kiosco as kk
import nm_blender as nm

SEED = 6122
BUDGETS = {"Facade": 200, "White": 9000, "Ochre": 200, "Wood": 50, "Roof": 50, "Windows": 100, "Atrium": 50, "Rails": 800,
           "Flood": 10, "Candles": 300}
MAP = 1024
PX = MAP / 24.0           # px per metre on the façade map
K = PX / 40.0             # the standalone's pixel sizes (40 px a metre) scaled to this map
FACADE_H = int(round(19 * PX))
OUTLINE = [[-12, 0], [12, 0], [12, 14], [6.2, 14], [6.0, 15.6], [5.0, 16.7], [3.6, 17.2], [1.6, 19], [-1.6, 19], [-3.6, 17.2],
           [-5.0, 16.7], [-6.0, 15.6], [-6.2, 14], [-12, 14]]


def build(ctx):
    nm.reset_scene(SEED)
    cathedral_maps(ctx)
    ochre_maps(ctx)
    clay_maps(ctx)

    L = kk.L_()
    CA = L["cathedral"]
    PL = kk.PL()
    cz = CA["z"]
    base = PL + 0.6

    def fy(y):
        return base + y

    def uv_c(x, y):
        return (x + 12.0) / 24.0, (19.0 - y) / 24.0

    # --- the façade, and the boxes that carry its art forward
    facade = kk.KPart("Facade")
    pts = [[x, fy(y), cz] for x, y in OUTLINE]
    facade.fan(pts, [0, 0, 1], lambda p: uv_c(p[0], p[1] - base))
    for y0, y1 in ((6.0, 6.5), (11.2, 11.7), (13.6, 14.0)):
        projected_box(facade, -12.3, y0, cz, 12.3, y1, cz + 0.45, base, cz, uv_c)
    for s in (-1, 1):
        projected_box(facade, s * 11.5 - 0.35, 0.0, cz, s * 11.5 + 0.35, 13.6, cz + 0.4, base, cz, uv_c)

    # --- the white stone: columns, bases and capitals, mouldings, pinnacles, the tower's bands, cupola, cross
    white = kk.KPart("White", tile=2.0)
    for s in (-1, 1):
        for x in (3.0, 4.4, 9.6):
            white.tube([[s * x, fy(0.6), cz + 0.35], [s * x, fy(6.0), cz + 0.35]], 1.0, 12, radius=lambda d, k: 0.3, u_scale=0.5)
            white.tube([[s * x, fy(6.5), cz + 0.35], [s * x, fy(11.2), cz + 0.35]], 1.0, 12, radius=lambda d, k: 0.28, u_scale=0.5)
            for y0, y1, r in ((0.6, 6.0, 0.3), (6.5, 11.2, 0.28)):
                white.box(s * x - r - 0.08, fy(y0), cz, s * x + r + 0.08, fy(y0 + 0.3), cz + 0.35 + r + 0.08, skip=("-z",))
                white.box(s * x - r - 0.12, fy(y1 - 0.32), cz, s * x + r + 0.12, fy(y1), cz + 0.35 + r + 0.12, skip=("-z",))

    def arch_path(x, y0, y1, w, z):
        out = [[x - w / 2, fy(y0), z]]
        for i in range(19):
            a = math.pi - i / 18 * math.pi
            out.append([x + math.cos(a) * w / 2, fy(y1 - w / 2) + math.sin(a) * w / 2, z])
        out.append([x + w / 2, fy(y0), z])
        return out

    white.tube(arch_path(0, 0, 5.6, 4.0, cz + 0.12), 0.14, 8, u_scale=0.5)
    white.tube(arch_path(0, 0, 5.25, 3.4, cz + 0.08), 0.08, 6, u_scale=0.5)
    white.tube(arch_path(0, 7.0, 10.9, 2.5, cz + 0.08), 0.09, 6, u_scale=0.5)
    candles = kk.KPart("Candles", glow=True)
    candles.slots = tuple(kk.lin("#FFC77A"))
    for s in (-1, 1):
        for y0, y1 in ((1.4, 4.9), (7.3, 10.6)):
            white.tube(arch_path(s * 7.0, y0 - 0.2, y1 + 0.25, 1.9, cz + 0.06), 0.07, 6, u_scale=0.5)
            for k in range(5):
                candles.octa([s * 7.0 + (k - 2) * 0.16, fy(y0 + 0.62 + 0.04 * (k % 2)), cz + 0.12], 0.045, (0.5, 0.5))
    pinnacle = [(0.2, 0), (0.24, 0.12), (0.13, 0.3), (0.19, 0.6), (0.06, 1.05), (0.09, 1.25), (0, 1.5)]
    for x, y in ((-11.5, 14), (11.5, 14), (-9.6, 14), (9.6, 14), (-4.4, 14), (4.4, 14), (-3.0, 14), (3.0, 14), (-6.1, 15.4),
                 (6.1, 15.4), (-3.6, 17.2), (3.6, 17.2)):
        with white.frame([x, fy(y), cz + 0.25], kk.qx(-math.pi / 2)):
            with white.using(lambda u, v: (u * 0.6, v * 0.75)):
                white.lathe(pinnacle, 10)
    # the cross on the remate
    white.cyl([0, fy(19), cz + 0.2], [0, fy(20.4), cz + 0.2], 0.06, 0.06, 6, caps=True)
    white.cyl([-0.4, fy(19.9), cz + 0.2], [0.4, fy(19.9), cz + 0.2], 0.05, 0.05, 6, caps=True)
    # the tower on the right: its white bands and the cupola
    tx = 15.4
    white.box(tx - 3.2, fy(17), cz - 6.2, tx + 3.2, fy(17.5), cz + 0.2)
    white.box(tx - 2.8, fy(22.5), cz - 5.8, tx + 2.8, fy(23), cz - 0.2)
    with white.frame([tx, fy(23), cz - 3], kk.qx(-math.pi / 2)):
        with white.using(lambda u, v: (u * 6.9, v * 2.2)):
            white.lathe([(2.2, 0), (2.0, 1.2), (1.2, 2.4), (0.3, 3.1), (0.08, 3.6)], 16)
    # the atrium's wall
    white.box(-14, PL, cz + CA["atrium"] - 0.2, 14, PL + 0.6, cz + CA["atrium"])

    ochre = kk.KPart("Ochre", tile=2.0)
    ochre.box(-12, fy(0), cz - 36, -7.5, fy(13), cz - 0.01, skip=("+z",))
    ochre.box(7.5, fy(0), cz - 36, 12, fy(13), cz - 0.01, skip=("+z",))
    ochre.box(-7.5, fy(0), cz - 36, 7.5, fy(15), cz - 0.01, skip=("+z",))
    ochre.box(tx - 3, fy(0), cz - 6, tx + 3, fy(17), cz)
    ochre.box(tx - 2.6, fy(17.5), cz - 5.6, tx + 2.6, fy(22.5), cz - 0.4)

    # the doors ajar, set back in the portal
    wood = kk.KPart("Wood")
    band_box(wood, kk.TRIM, "wood", -1.65, fy(0), cz - 0.9, 1.65, fy(3.55), cz + 0.02)

    roof = kk.KPart("Roof")
    roof.quad_out([[-8, fy(15), cz - 0.5], [8, fy(15), cz - 0.5], [8, fy(15), cz - 36], [-8, fy(15), cz - 36]],
                  [(0, 0), (16 / 1.4, 0), (16 / 1.4, 35.5 / 1.4), (0, 35.5 / 1.4)], [0, 1, 0])

    windows = kk.KPart("Windows")
    with windows.slot(kk.LAMP_WINDOW):
        v0, v1, _, _ = kk.LEDS["window"]
        for s in (-1, 1):
            unit_box(windows, kk.region_uv(0.0, v0, 1.0, v1), tx + s * 1.1 - 0.5, fy(18.4), cz - 0.42, tx + s * 1.1 + 0.5, fy(21.2), cz - 0.38)
        unit_box(windows, kk.lens_uv(), -0.06, fy(0), cz + 0.01, 0.06, fy(3.6), cz + 0.04)

    atrium = kk.KPart("Atrium")
    atrium.quad_out([[-14, PL + 0.6, cz + 0.01], [14, PL + 0.6, cz + 0.01], [14, PL + 0.6, cz + CA["atrium"]],
                     [-14, PL + 0.6, cz + CA["atrium"]]], [(0, 0), (7, 0), (7, 1.5), (0, 1.5)], [0, 1, 0])

    rails = kk.KPart("Rails")
    za = cz + CA["atrium"]
    x = -14.0
    while x <= 14.0 + 1e-9:
        if abs(x) > 2.2:
            rails.box(x - 0.025, PL + 0.6, za - 0.12, x + 0.025, PL + 1.6, za - 0.08)
        x += 1.0
    for s in (-1, 1):
        rails.box(min(s * 14, s * 2.2), PL + 1.56, za - 0.12, max(s * 14, s * 2.2), PL + 1.62, za - 0.08)

    flood = kk.KPart("Flood", glow=True)
    flood.slots = tuple(kk.lin("#FFBF6A"))
    flood.quad_out([[-12.6, fy(-0.2), cz + 0.7], [12.6, fy(-0.2), cz + 0.7], [12.6, fy(19.5), cz + 0.7], [-12.6, fy(19.5), cz + 0.7]],
                   [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 0, 1])   # v 0 at the foot: NM_Glow's along-fade is brightest there

    entries = [kk.export(ctx, facade, "Facade", BUDGETS["Facade"]),
               kk.export(ctx, white, "White", BUDGETS["White"]),
               kk.export(ctx, ochre, "Ochre", BUDGETS["Ochre"]),
               kk.export(ctx, wood, "Wood", BUDGETS["Wood"]),
               kk.export(ctx, roof, "Roof", BUDGETS["Roof"]),
               kk.export(ctx, windows, "Windows", BUDGETS["Windows"]),
               kk.export(ctx, atrium, "Atrium", BUDGETS["Atrium"]),
               kk.export(ctx, rails, "Rails", BUDGETS["Rails"]),
               kk.export(ctx, flood, "Flood", BUDGETS["Flood"], lightmapped=False),
               kk.export(ctx, candles, "Candles", BUDGETS["Candles"], lightmapped=False)]
    kk.write_sidecar(ctx, entries, "KioscoCathedral")


# ---------------------------------------------------------------- boxes with their own UVs

BOX_FACES = {
    "+x": ([1, 0, 0], lambda x0, y0, z0, x1, y1, z1: [[x1, y0, z1], [x1, y0, z0], [x1, y1, z0], [x1, y1, z1]]),
    "-x": ([-1, 0, 0], lambda x0, y0, z0, x1, y1, z1: [[x0, y0, z0], [x0, y0, z1], [x0, y1, z1], [x0, y1, z0]]),
    "+y": ([0, 1, 0], lambda x0, y0, z0, x1, y1, z1: [[x0, y1, z1], [x1, y1, z1], [x1, y1, z0], [x0, y1, z0]]),
    "-y": ([0, -1, 0], lambda x0, y0, z0, x1, y1, z1: [[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]]),
    "+z": ([0, 0, 1], lambda x0, y0, z0, x1, y1, z1: [[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]]),
    "-z": ([0, 0, -1], lambda x0, y0, z0, x1, y1, z1: [[x1, y0, z0], [x0, y0, z0], [x0, y1, z0], [x1, y1, z0]]),
}


def unit_box(part, uvf, x0, y0, z0, x1, y1, z1, skip=()):
    """A box whose every face covers uvf's whole 0..1 square (a window, a lens)."""
    for key, (normal, corners) in BOX_FACES.items():
        if key in skip:
            continue
        pts = corners(x0, y0, z0, x1, y1, z1)
        part.face(pts, [uvf(*uv) for uv in ((0, 1), (1, 1), (1, 0), (0, 0))], facing=normal)


def band_box(part, bands, name, x0, y0, z0, x1, y1, z1):
    """A box on a band: each face tiles the band across its width (metres / the band's tile) and spans its height."""
    v0, v1, tile, _ = bands[name]
    for key, (normal, corners) in BOX_FACES.items():
        pts = corners(x0, y0, z0, x1, y1, z1)
        width = math.dist(pts[0], pts[1])
        part.face(pts, [(0, v1), (width / tile, v1), (width / tile, v0), (0, v0)], facing=normal)


def projected_box(part, x0, y0, z0, x1, y1, z1, base, cz, uv_c):
    """A box (y relative to the façade's foot) whose faces show the façade art behind them: front and back projected
    straight on, the top and bottom and the sides projected along their own normals at the façade's scale."""
    for key, (normal, corners) in BOX_FACES.items():
        if key == "-z":
            continue
        pts = corners(x0, y0, z0, x1, y1, z1)
        uvs = []
        for x, y, z in pts:
            u, v = uv_c(x, y)
            depth = (z - cz) / 24.0
            if key in ("+y", "-y"):
                v += depth if key == "-y" else -depth
            elif key in ("+x", "-x"):
                u += depth if key == "-x" else -depth
            uvs.append((u, v))
        part.face([[x, base + y, z] for x, y, z in pts], uvs, facing=normal)


# ---------------------------------------------------------------- maps


def X(x):
    return (x + 12.0) * PX


def Y(y):
    return FACADE_H - y * PX


def px(v):
    return v * K


def cathedral_maps(ctx):
    """plaza.js's cathedralTex, drawn at 42.7 px a metre; the light lines into four zone canvases."""
    n = MAP
    cv = kk.Canvas(n, n, "#000000")
    zones = [kk.Canvas(n, n, "#000000") for _ in range(4)]
    outline_pts = ([(X(-12), Y(0)), (X(-12), Y(14)), (X(-6.2), Y(14))]
                   + kk.quad_points((X(-6.2), Y(14)), (X(-6.2), Y(16.6)), (X(-3.6), Y(17.2)))[1:]
                   + [(X(-1.6), Y(19)), (X(1.6), Y(19)), (X(3.6), Y(17.2))]
                   + kk.quad_points((X(3.6), Y(17.2)), (X(6.2), Y(16.6)), (X(6.2), Y(14)))[1:]
                   + [(X(12), Y(14)), (X(12), Y(0))])
    mask = cv.poly(outline_pts).full()
    cv.fill_poly(outline_pts, "#E3A536")
    r = kk.rng(1528)
    for _ in range(1400):
        col = np.array([130, 70, 20]) / 255.0 if r() < 0.55 else np.array([255, 235, 190]) / 255.0
        a = 0.03 + 0.05 * r()
        cv.fill_rect(r() * n, r() * FACADE_H, px(3 + r() * 14), px(3 + r() * 14), col, a)
    for _ in range(70):
        cv.fill_rect(r() * n, r() * FACADE_H * 0.8, px(3 + r() * 5), (3 + r() * 8) * PX, np.array([90, 50, 20]) / 255.0, 0.07)
    white, red, dark, black = "#FBF3E2", "#A8301E", "#2A1A12", "#1B1512"
    cv.fill_rect(X(-12), Y(0.6), 24 * PX, 0.6 * PX, "#8F8676")

    def stroke_rect(canvas, x, y, w, h, width, colour):
        canvas.stroke([(x, y), (x + w, y), (x + w, y + h), (x, y + h)], width, colour, closed=True)

    def rosette(x, y, sz):
        for a in range(8):
            t = a * kk.TAU / 8
            cv.fill_ellipse(X(x + math.cos(t) * sz * 0.55), Y(y + math.sin(t) * sz * 0.55), sz * 0.36 * PX, sz * 0.18 * PX, -t, white)
        cv.fill_circle(X(x), Y(y), sz * 0.2 * PX, red)
        cv.stroke(kk.arc_points(X(x), Y(y), sz * 0.66 * PX, 0, kk.TAU, 32), px(1), black)

    def panel(xa, xb, y0, y1):
        x0, x1 = min(xa, xb), max(xa, xb)
        cx, w = (x0 + x1) / 2, (x1 - x0) / 2
        waves = max(2, round((y1 - y0) / 0.8))
        stroke_rect(cv, X(x0), Y(y1), (x1 - x0) * PX, (y1 - y0) * PX, px(3), red)
        vine = []
        for i in range(91):
            t = i / 90
            vine.append((X(cx + math.sin(t * math.pi * waves) * w * 0.45), Y(kk.lerp(y0 + 0.2, y1 - 0.2, t))))
        cv.stroke(vine, px(4), white)
        for i in range(waves * 2):
            t = (i + 0.5) / (waves * 2)
            sx = 1 if i % 2 else -1
            cv.fill_ellipse(X(cx + sx * w * 0.55), Y(kk.lerp(y0 + 0.2, y1 - 0.2, t)), 0.12 * PX, 0.055 * PX, sx * 0.7, white)
        for i in range(waves):
            rosette(cx, kk.lerp(y0 + 0.2, y1 - 0.2, (i + 0.5) / waves), min(0.4, w * 0.85))

    def cornice(y0, y1, z):
        cv.fill_rect(X(-12), Y(y1), 24 * PX, (y1 - y0) * PX, white)
        x = -12.0
        while x < 12:
            cv.fill_rect(X(x + 0.08), Y(y0 + 0.17), 0.13 * PX, 0.1 * PX, dark)
            x += 0.3
        cv.fill_rect(X(-12), Y(y0) - px(3), 24 * PX, px(3), red)
        cv.fill_rect(X(-12), Y(y1), 24 * PX, px(2), red)
        for k in (z, 3):
            zones[k].fill_rect(X(-12), Y(y1), 24 * PX, px(4), "#FFFFFF")

    def column(x, y0, y1, z):
        w = 0.32
        cv.fill_rect(X(x - w), Y(y1), 2 * w * PX, (y1 - y0) * PX, white)
        y = y0
        while y < y1 - 0.2:
            cv.stroke(kk.quad_points((X(x - w), Y(y)), (X(x), Y(y + 0.1)), (X(x + w), Y(y + 0.32))), px(4), red)
            y += 0.45
        stroke_rect(cv, X(x - w), Y(y1), 2 * w * PX, (y1 - y0) * PX, px(1.5), black)
        for f in (0.33, 0.66):
            yy = kk.lerp(y0, y1, f)
            cv.fill_rect(X(x - w - 0.06), Y(yy + 0.12), (2 * w + 0.12) * PX, 0.24 * PX, white)
            stroke_rect(cv, X(x - w - 0.06), Y(yy + 0.12), (2 * w + 0.12) * PX, 0.24 * PX, px(1.5), black)
        zones[z].fill_rect(X(x - w - 0.02), Y(y1), px(4), (y1 - y0) * PX, "#FFFFFF")
        zones[z].fill_rect(X(x + w - 0.08), Y(y1), px(4), (y1 - y0) * PX, "#FFFFFF")

    def arch_pts(x, y0, y1, w):
        return ([(X(x - w / 2), Y(y0)), (X(x - w / 2), Y(y1 - w / 2))]
                + kk.arc_points(X(x), Y(y1 - w / 2), w / 2 * PX, math.pi, 2 * math.pi, 40)
                + [(X(x + w / 2), Y(y0))])

    def arch_fill(canvas, x, y0, y1, w, colour):
        canvas.fill_poly(arch_pts(x, y0, y1, w), colour)

    def arch_stroke(canvas, x, y0, y1, w, width, colour):
        canvas.stroke(arch_pts(x, y0, y1, w), width, colour)

    for sd in (-1, 1):
        for y0, y1 in ((1.0, 5.7), (6.9, 10.9)):
            panel(sd * 3.4, sd * 4.0, y0, y1)
            panel(sd * 10.05, sd * 11.05, y0, y1)
    cornice(6.0, 6.5, 0)
    cornice(11.2, 11.7, 1)
    cornice(13.6, 14.0, 2)
    for sd in (-1, 1):
        for x in (3.0, 4.4, 9.6):
            column(sd * x, 0.9, 6.0, 0)
            column(sd * x, 6.8, 11.2, 1)
        column(sd * 11.5, 0.3, 13.6, 3)
    # the portal and its carved doors
    arch_fill(cv, 0, 0, 5.6, 4.0, white)
    arch_fill(cv, 0, 0, 5.25, 3.4, "#5A3A1E")
    arch_fill(cv, 0, 0, 5.0, 3.1, "#3B2414")
    for sx in (-1, 1):
        for j in range(4):
            stroke_rect(cv, X(sx * 0.775 - 0.55), Y(0.35 + j * 0.92 + 0.78), 1.1 * PX, 0.78 * PX, px(3), "#6A4626")
    for sx in (-1, 1):
        for j in range(4):
            for i in range(3):
                cv.fill_circle(X(sx * 0.775 - 0.35 + i * 0.35), Y(0.35 + j * 0.92 + 0.39), px(3), "#C99A3A")
    arch_stroke(zones[0], 0, 0, 5.6, 4.0, px(5), "#FFFFFF")
    arch_stroke(zones[0], 0, 0, 5.25, 3.4, px(5), "#FFFFFF")
    # the niches with their shells
    for sd in (-1, 1):
        for x, y0, y1, z in ((sd * 7.0, 1.4, 4.9, 0), (sd * 7.0, 7.3, 10.6, 1)):
            arch_fill(cv, x, y0 - 0.2, y1 + 0.25, 1.9, white)
            arch_fill(cv, x, y0, y1, 1.4, "#6A3E16")
            cv.fill_poly(kk.arc_points(X(x), Y(y1 - 0.7), 0.62 * PX, math.pi, 2 * math.pi, 32), white)
            for a in range(9):
                t = math.pi + a * math.pi / 8
                cv.stroke([(X(x), Y(y1 - 0.7)), (X(x + math.cos(t) * 0.6), Y(y1 - 0.7 - math.sin(t) * 0.6))], px(2), "#C9B48F")
            cv.fill_rect(X(x - 0.55), Y(y0 + 0.28), 1.1 * PX, 0.28 * PX, white)
            arch_stroke(cv, x, y0 - 0.2, y1 + 0.25, 1.9, px(2), red)
            arch_stroke(zones[z], x, y0 - 0.2, y1 + 0.25, 1.9, px(4), "#FFFFFF")
    # the choir window
    arch_fill(cv, 0, 7.0, 10.9, 2.5, white)
    arch_fill(cv, 0, 7.2, 10.6, 2.0, "#3A2412")
    cv.stroke([(X(0), Y(7.2)), (X(0), Y(10.6))], px(3), "#6A4626")
    for y in (8.0, 8.9, 9.7):
        cv.stroke([(X(-1), Y(y)), (X(1), Y(y))], px(3), "#6A4626")
    arch_stroke(zones[1], 0, 7.0, 10.9, 2.5, px(5), "#FFFFFF")
    # rosettes scattered over the argamasa
    for _ in range(90):
        x, y = -11 + r() * 22, 0.9 + r() * 12.4
        if abs(x) < 2.5 and y < 11:
            continue
        if any(abs(abs(x) - c) < 0.75 for c in (3.0, 4.4, 9.6, 11.5, 7.0, 3.7, 10.55)):
            continue
        rosette(x, y, 0.22)
    # the remate's scrolls
    for canvas, width in ((cv, px(9)), (zones[2], px(4))):
        for sd in (-1, 1):
            canvas.stroke(kk.bezier_points((X(sd * 6.2), Y(14.1)), (X(sd * 6.2), Y(16.2)), (X(sd * 4.4), Y(16.6)), (X(sd * 3.6), Y(17.1))),
                          width, white if canvas is cv else "#FFFFFF")
            curl = []
            for i in range(31):
                t = i / 30
                a = -t * kk.TAU * 1.2 if sd > 0 else math.pi + t * kk.TAU * 1.2
                rr = 0.55 * (1 - 0.75 * t)
                curl.append((X(sd * 5.35 + math.cos(a) * rr), Y(14.9 + math.sin(a) * rr)))
            canvas.stroke(curl, width, white if canvas is cv else "#FFFFFF")
    # the óculo
    cv.fill_circle(X(0), Y(16.0), 1.15 * PX, white)
    cv.fill_circle(X(0), Y(16.0), 0.8 * PX, "#3A2412")
    for a in range(16):
        t = a * kk.TAU / 16
        cv.stroke([(X(math.cos(t) * 0.86), Y(16 + math.sin(t) * 0.86)), (X(math.cos(t) * 1.12), Y(16 + math.sin(t) * 1.12))], px(3), red)
    for sd in (-1, 1):
        panel(sd * 2.0, sd * 3.1, 14.3, 16.3)
    zones[2].stroke(kk.arc_points(X(0), Y(16.0), 1.15 * PX, 0, kk.TAU, 64), px(5), "#FFFFFF")
    zones[3].stroke(outline_pts, px(5), "#FFFFFF", closed=True)

    # The clip to the outline (outside: the ochre, so the mipmaps don't pull in black).
    drawn = cv.linear()
    ochre = np.array(kk.lin("#E3A536"))
    albedo = drawn * mask[..., None] + ochre * (1.0 - mask[..., None])
    zone_map = np.stack([z.coverage() for z in zones], axis=2)

    # Relief: the white argamasa and the columns stand proud of the ochre, the doors, niches and window are recessed,
    # and the stucco has its own fine grain (beta 3: smooth) and a few hairline cracks.
    texel = 1000.0 / PX
    lum = albedo @ np.array([0.2126, 0.7152, 0.0722])
    proud = np.clip((lum - 0.35) / 0.4, 0.0, 1.0)
    recess = np.clip((0.04 - lum) / 0.04, 0.0, 1.0) * mask
    grain = kk.noise((n, n), SEED + 1, beta=3.0, low_cut=8.0)
    cracks = np.clip(1.0 - np.abs(kk.noise((n, n), SEED + 2, beta=3.2, low_cut=3.0) - 0.5) * 60.0, 0.0, 1.0)
    height = 18.0 * proud - 60.0 * recess + 3.0 * (grain - 0.5) - 1.5 * cracks
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.55, wrap=False)
    albedo = albedo * (1.0 - 0.18 * cracks[..., None] * mask[..., None])
    roughness = np.clip(0.95 - 0.05 * proud + 0.02 * (grain - 0.5), 0.0, 1.0)
    kk.save_set(ctx, "KioscoCathedral", albedo, height, occlusion, roughness, texel_mm=(texel, texel), wrap=False, zones=zone_map)


def ochre_maps(ctx):
    """Ochre stucco (the standalone's ochre with the stucco normal), 2 m a repeat: a smooth lime render, a little
    darker in broad patches, grime run down from the cornices, hairline cracks, a few chips showing the paler render."""
    n = 512
    texel = 2000.0 / n
    big = kk.noise((n, n), SEED + 3, beta=3.2, low_cut=1.0)
    grain = kk.noise((n, n), SEED + 4, beta=2.6, low_cut=12.0)
    streak = kk.noise((n, n), SEED + 5, beta=3.0, low_cut=2.0, stretch=(1.0, 6.0))
    chips = kk.paint_chips((n, n), SEED + 6, coverage=0.03)
    cracks = np.clip(1.0 - np.abs(kk.noise((n, n), SEED + 7, beta=3.2, low_cut=2.0) - 0.5) * 50.0, 0.0, 1.0)
    colour = np.array(kk.lin("#E3A536"))
    k = 0.92 + 0.16 * (big - 0.5) + 0.05 * (grain - 0.5) - 0.18 * np.clip(streak - 0.55, 0, 1) * 2.0
    albedo = colour * k[..., None]
    albedo = albedo * (1.0 - chips[..., None]) + np.array(kk.lin("#EADBB8")) * chips[..., None]
    height = 1.2 * (grain - 0.5) + 0.8 * (big - 0.5) - 0.8 * chips - 0.6 * cracks
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo)
    albedo = albedo * (1.0 - 0.2 * cracks[..., None])
    kk.save_set(ctx, "KioscoOchre", albedo, height, occlusion, 0.93 - 0.04 * chips, texel_mm=(texel, texel))


def clay_maps(ctx):
    """plaza.js's roofTileTex at 512² (1.4 m a repeat): rows of barrel tiles, each with its own fired tint and a rounded
    crown (a height the standalone only shaded), their lower edges overlapping the row below in shadow; lichen and
    soot here and there."""
    n = 512
    s = n / 256.0
    texel = 1400.0 / n
    cv = kk.Canvas(n, n, "#5A2418")
    height = np.zeros((n, n))
    r = kk.rng(41)
    rows, cols = 8, 6
    for row in range(rows):
        for col in range(cols):
            x = col * n / cols + (row % 2) * n / (cols * 2)
            y = row * n / rows
            w = n / cols
            tint = 0.85 + 0.3 * r()
            mid = np.array([150 * tint, 68 * tint, 44 * tint]) / 255.0
            edge = np.array([0x3A, 0x16, 0x0E]) / 255.0
            for dx in (0.0, -n, n):
                x0 = x + dx + 1 * s
                cover = cv.rect(x0, y, w - 2 * s, n / rows - 3 * s)
                if not cover.arr.size:
                    continue
                cols_x = np.arange(cover.i0, cover.i0 + cover.arr.shape[1]) + 0.5
                t = np.clip((cols_x - (x + dx)) / w, 0.0, 1.0)
                across = 1.0 - np.abs(2.0 * t - 1.0)            # 0 at the edges, 1 at the crown
                shade = edge[None, :] + (mid - edge)[None, :] * across[:, None]
                colour = np.zeros((n, n, 3))
                rows_sl = slice(cover.j0, cover.j0 + cover.arr.shape[0])
                cols_sl = slice(cover.i0, cover.i0 + cover.arr.shape[1])
                colour[rows_sl, cols_sl] = shade[None, :, :]
                cv.paint(cover, colour)
                crown = np.sqrt(np.clip(1.0 - (2.0 * t - 1.0) ** 2, 0.0, 1.0)) * 22.0
                rise = (np.arange(cover.j0, cover.j0 + cover.arr.shape[0]) + 0.5 - y) / (n / rows) * 6.0
                h = (crown[None, :] + rise[:, None]) * cover.arr
                window = height[rows_sl, cols_sl]
                np.maximum(window, h, out=window)
            cv.fill_rect(x, y + n / rows - 4 * s, w, 3 * s, "#000000", 0.35)
            cv.fill_rect(x - n, y + n / rows - 4 * s, w, 3 * s, "#000000", 0.35)
    albedo = cv.linear()
    lichen = kk.paint_chips((n, n), SEED + 8, coverage=0.03, beta=3.4)
    albedo = albedo * (1.0 - 0.3 * lichen[..., None]) + np.array(kk.lin("#4F5238")) * 0.3 * lichen[..., None]
    grain = kk.noise((n, n), SEED + 9, beta=2.6, low_cut=16.0)
    height = height + 1.0 * (grain - 0.5)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.7)
    kk.save_set(ctx, "KioscoClayTiles", albedo, height, occlusion, 0.85 + 0.08 * lichen + 0.04 * (grain - 0.5),
                texel_mm=(texel, texel))
