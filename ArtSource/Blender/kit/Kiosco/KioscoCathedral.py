"""Kiosco de Jovel's cathedral (PRD GM-35; the Kiosco feature, part 2), after the standalone's "the cathedral": San
Cristóbal's ochre baroque façade across the plaza at z 44 (Unity), 24 m wide and 19 m to the cross, framed by the
bandstand's front face: the stone zócalo; three storeys of paired Solomonic columns with their bases and capitals;
argamasa reliefs (vines, leaves, rosettes) framed in red; shell niches with candles for the fiesta; the portal's mouldings
and carved doors ajar onto the lit nave; cornices with dentils; the choir window; the remate's scrolls, óculo, panels
and pinnacles; the nave and the tower with its lit belfry and cupola behind; the atrium with its railing; the
floodlight washing up the façade from its foot.

Texture sets:
- KioscoCathedral (1024², a zones set): the façade at 42.7 px a metre (1024 px across the 24 m; the 19 m of height fill
  rows 0–811, the rest ochre): a weathered ochre lime render with the argamasa's white vines, leaves and rosettes and
  their oxblood frames standing proud (the realism feature, part 3: no outlines; the relief's own shading draws it), the
  relief in the normal map and occlusion, and its light in four zones: floodlight washes from below, each storey
  brightest at its foot, on the white and on the relief's undersides (r: storey 1, low; g: storey 2, lowmid; b: the upper
  band and the remate, mid), and a: what is lit from within (the choir window's and óculo's glass, the niches'
  candlelight, the doors' crack: presence). UVs project the façade: u = (x + 12) / 24, v = (19 − y) / 24 (canvas v).
- KioscoOchre (512²): ochre stucco #e3a536, 2 m a repeat (the nave and the tower).
- KioscoClayTiles (512²): plaza.js's roofTileTex, barrel tiles in rows, 1.4 m a repeat (the nave's roof; the portales'
  roofs share it).
Modules: Facade (AR_KioscoCathedral: the outline, plus the cornices' and pilasters' boxes, and the cornices' crown and
bed mouldings, projected onto the same art so their light shows in front of the façade), White (AR_KioscoPlaster: the
paired Solomonic columns, their twisted shafts on turned bases under bell capitals, the arches' mouldings, the four saints
in the niches, pinnacles, the tower's white bands, the cupola, the cross, the atrium's wall), Ochre (AR_KioscoOchre), Wood
(AR_KioscoTrim: the doors on the wood band, the belfry's two bronze bells and their yokes on the gilt band), Roof
(AR_KioscoClayTiles), Windows (AR_KioscoLamps: the belfry and the doors' crack, slot WINDOW; the atrium's floodlights'
lenses, slot STEADY), Atrium (AR_KioscoFlagstone), Rails (AR_KioscoIron: the atrium's railing, the floodlights' housings),
Flood (AR_KioscoFlood, NM_Glow: one quad, v 0 at its foot and 1 at its top: the light in the air), Candles
(AR_KioscoLights, NM_Glow: the niches' candles at the saints' feet)."""

import math

import numpy as np

import _kiosco as kk
import nm_blender as nm

SEED = 6122
BUDGETS = {"Facade": 300, "White": 10000, "Ochre": 200, "Wood": 400, "Roof": 50, "Windows": 300, "Atrium": 50, "Rails": 1000,
           "Flood": 10, "Candles": 300}
FLOODS = (-10.3, -7.0, -3.7, -1.3, 1.3, 3.7, 7.0, 10.3)   # the atrium's floodlights (x), as the façade's storey-1 wash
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
        projected_box(facade, -12.45, y1 - 0.09, cz, 12.45, y1 + 0.03, cz + 0.62, base, cz, uv_c)   # the crown's drip
        projected_box(facade, -12.35, y0 - 0.1, cz, 12.35, y0, cz + 0.3, base, cz, uv_c)             # the bed moulding
    for s in (-1, 1):
        projected_box(facade, s * 11.5 - 0.35, 0.0, cz, s * 11.5 + 0.35, 13.6, cz + 0.4, base, cz, uv_c)

    # --- the white stone: columns, bases and capitals, mouldings, pinnacles, the tower's bands, cupola, cross
    white = kk.KPart("White", tile=2.0)
    for s in (-1, 1):
        for x in (3.0, 4.4, 9.6):
            for y0, y1, r in ((0.6, 6.0, 0.3), (6.5, 11.2, 0.28)):
                c = [s * x, 0.0, cz + 0.35]
                white.box(s * x - r - 0.08, fy(y0), cz, s * x + r + 0.08, fy(y0 + 0.14), cz + 0.35 + r + 0.08, skip=("-z",))  # plinth
                kk.lathe_at(white, [c[0], fy(y0 + 0.14), c[2]], [(r + 0.06, 0.0), (r + 0.07, 0.05), (r + 0.02, 0.1), (r - 0.02, 0.13),
                                                             (r + 0.03, 0.17), (r, 0.2)], 8, tile=2.0)                    # torus, scotia, torus
                solomonic(white, [c[0], 0.0, c[2]], fy(y0 + 0.34), fy(y1 - 0.42), r * 0.86, turns=3.0)
                kk.lathe_at(white, [c[0], fy(y1 - 0.42), c[2]], [(r * 0.86, 0.0), (r * 0.95, 0.04), (r * 0.92, 0.07), (r + 0.02, 0.2),
                                                             (r + 0.1, 0.28)], 8, tile=2.0)                               # astragal, bell
                white.box(s * x - r - 0.12, fy(y1 - 0.14), cz, s * x + r + 0.12, fy(y1), cz + 0.35 + r + 0.12, skip=("-z",))  # abacus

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
            saint(white, [s * 7.0, fy(y0 + 0.56), cz + 0.05], 1.62)
            for k in range(6):
                side = -1 if k < 3 else 1
                candles.octa([s * 7.0 + side * (0.3 + 0.1 * (k % 3)), fy(y0 + 0.6 + 0.05 * (k % 2)), cz + 0.3], 0.04, (0.5, 0.5))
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

    # the doors ajar, set back in the portal; the belfry's bronze bells
    wood = kk.KPart("Wood")
    band_box(wood, kk.TRIM, "wood", -1.65, fy(0), cz - 0.9, 1.65, fy(3.55), cz + 0.02)
    bell = [(0.0, 0.0), (0.42, 0.0), (0.4, 0.06), (0.31, 0.26), (0.27, 0.52), (0.23, 0.66), (0.12, 0.72), (0.0, 0.73)]
    with wood.band("gilt", kk.TRIM):
        for s in (-1, 1):
            with wood.frame([15.4 + s * 1.1, fy(19.35), cz - 0.12], kk.qx(-math.pi / 2)):
                wood.lathe(bell, 10)
            wood.cyl([15.4 + s * 1.1 - 0.5, fy(20.2), cz - 0.12], [15.4 + s * 1.1 + 0.5, fy(20.2), cz - 0.12], 0.07, 0.07, 6, caps=True)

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
    # the floodlights on the atrium, angled up at the façade (their housings; the lenses on the lamps)
    with windows.slot(kk.LAMP_STEADY):
        for x in FLOODS:
            rails.box(x - 0.16, PL + 0.6, cz + 1.0, x + 0.16, PL + 0.82, cz + 1.3)
            unit_box(windows, kk.lens_uv(), x - 0.12, PL + 0.8, cz + 1.04, x + 0.12, PL + 0.84, cz + 1.26, skip=("-y",))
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


# ---------------------------------------------------------------- the carved stone


def solomonic(part, base, y0, y1, r, turns, around=8, per_turn=6):
    """A Solomonic shaft from y0 to y1 round `base` (x, z): its axis winds round a helix a quarter of its radius out,
    `turns` times, so the shaft twists like a rope, with two shallow grooves wound with it; true-scale UVs (2 m)."""
    rows = max(2, int(round(turns * per_turn)))

    def f(s, t):
        a = s * kk.TAU
        th = kk.TAU * turns * t
        rr = r * (1.0 + 0.07 * math.cos(2.0 * (a - th)))
        e = 0.25 * r
        return ([base[0] + e * math.cos(th) + rr * math.cos(a), kk.lerp(y0, y1, t), base[2] + e * math.sin(th) + rr * math.sin(a)],
                (s * kk.TAU * r / 2.0, t * (y1 - y0) / 2.0))
    part.surface(around, rows, f, flip=True)


def saint(part, foot, height):
    """A saint in a niche, carved in stone: a robed body (a lathe, broad at the hem, narrowing to the shoulders), a
    hooded head, hands joined at the chest."""
    k = height / 1.62
    robe = [(0.0, 0.0), (0.25, 0.0), (0.26, 0.08), (0.22, 0.5), (0.2, 0.95), (0.21, 1.2), (0.17, 1.33), (0.08, 1.38), (0.0, 1.38)]
    with part.frame(foot, kk.qx(-math.pi / 2)):
        with part.using(lambda u, v: (u * 0.8, v * 0.7)):
            part.lathe([(r * k, y * k) for r, y in robe], 8)
    part.sphere([foot[0], foot[1] + 1.48 * k, foot[2] + 0.02], 0.11 * k, 8, 6)
    part.sphere([foot[0], foot[1] + 1.12 * k, foot[2] + 0.2 * k], 0.07 * k, 6, 4)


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
    """The façade as San Cristóbal's is (the realism feature, part 3): an ochre lime render, weathered (a patchy wash,
    grime run down from every cornice and sill, the splash and salts at its foot, hairline cracks), the argamasa's vines,
    leaves and rosettes in white and their frames in oxblood standing proud of it, the doors, niches and windows set back;
    no outlines: the relief's own shading draws it. Its light is four zones: three floodlight washes, each storey lit from
    below and brightest at its foot, on the white and on the relief's undersides (r: storey 1 from the atrium's floods, low;
    g: storey 2 from uplights on the first cornice, lowmid; b: the upper band and the remate from the upper cornices, mid),
    and a: what is lit from within (the choir window's and the óculo's glass, the niches' candlelight, the doors' crack:
    presence)."""
    selva = kk.selva
    n = MAP
    cv = kk.Canvas(n, n, "#000000")
    H = np.zeros((n, n))        # relief, mm proud of the render (negative: set back)
    glow = np.zeros((n, n))     # zone a: lit from within
    outline_pts = ([(X(-12), Y(0)), (X(-12), Y(14)), (X(-6.2), Y(14))]
                   + kk.quad_points((X(-6.2), Y(14)), (X(-6.2), Y(16.6)), (X(-3.6), Y(17.2)))[1:]
                   + [(X(-1.6), Y(19)), (X(1.6), Y(19)), (X(3.6), Y(17.2))]
                   + kk.quad_points((X(3.6), Y(17.2)), (X(6.2), Y(16.6)), (X(6.2), Y(14)))[1:]
                   + [(X(12), Y(14)), (X(12), Y(0))])
    mask = cv.poly(outline_pts).full()
    OCHRE, WHITE, RED, STONE, WOOD = "#D29A3E", "#ECE2C9", "#8C2E20", "#958B7B", "#4A2E18"
    cv.fill_poly(outline_pts, OCHRE)

    def put(cover, colour=None, mm=None, alpha=1.0):
        """Paints a shape and sets the relief under it (toward mm by its coverage)."""
        if colour is not None:
            cv.paint(cover, colour, alpha)
        if mm is not None and cover.arr.size:
            rows, cols = cover.arr.shape
            win = H[cover.j0:cover.j0 + rows, cover.i0:cover.i0 + cols]
            k = np.clip(cover.arr * alpha, 0.0, 1.0)
            win[...] = win * (1.0 - k) + mm * k

    def lit(cover, value):
        if cover.arr.size:
            rows, cols = cover.arr.shape
            win = glow[cover.j0:cover.j0 + rows, cover.i0:cover.i0 + cols]
            np.maximum(win, cover.arr * value, out=win)

    def rect_m(x0, y0, x1, y1):
        return cv.rect(X(x0), Y(y1), (x1 - x0) * PX, (y1 - y0) * PX)

    def frame(x0, y0, x1, y1, width_m, colour, mm):
        for a, b, c, d in ((x0, y1 - width_m, x1, y1), (x0, y0, x1, y0 + width_m), (x0, y0, x0 + width_m, y1),
                           (x1 - width_m, y0, x1, y1)):
            put(rect_m(a, b, c, d), colour, mm)

    # the zócalo: cantera blocks with their joints
    put(rect_m(-12, 0, 12, 0.6), STONE, 20.0)
    x = -12.0
    while x < 12.0:
        put(rect_m(x, 0, x + 0.012, 0.6), "#5E574C", 14.0)
        x += 0.55
    put(rect_m(-12, 0.57, 12, 0.6), "#B7AE9C", 28.0)

    def rosette(x, y, sz, mm=20.0):
        for a in range(8):
            t = a * kk.TAU / 8
            put(cv.ellipse(X(x + math.cos(t) * sz * 0.55), Y(y + math.sin(t) * sz * 0.55), sz * 0.34 * PX, sz * 0.17 * PX, -t),
                WHITE, mm)
            put(cv.ellipse(X(x + math.cos(t + kk.TAU / 16) * sz * 0.3), Y(y + math.sin(t + kk.TAU / 16) * sz * 0.3),
                           sz * 0.16 * PX, sz * 0.08 * PX, -t - kk.TAU / 16), "#E2D6B9", mm + 4.0)
        put(cv.circle(X(x), Y(y), sz * 0.2 * PX), RED, mm + 8.0)
        put(cv.circle(X(x), Y(y), sz * 0.09 * PX), "#6E2318", mm + 11.0)

    def panel(xa, xb, y0, y1):
        x0, x1 = min(xa, xb), max(xa, xb)
        cx, w = (x0 + x1) / 2, (x1 - x0) / 2
        waves = max(2, round((y1 - y0) / 0.8))
        frame(x0, y0, x1, y1, 0.07, RED, 9.0)
        vine = [(X(cx + math.sin(i / 90 * math.pi * waves) * w * 0.45), Y(kk.lerp(y0 + 0.2, y1 - 0.2, i / 90))) for i in range(91)]
        put(cv.line(vine, px(4.5)), WHITE, 18.0)
        for i in range(waves * 2):
            t = (i + 0.5) / (waves * 2)
            sx = 1 if i % 2 else -1
            yy = kk.lerp(y0 + 0.2, y1 - 0.2, t)
            for k, (dx, dy, rot) in enumerate(((0.55, 0.0, 0.7), (0.4, 0.09, 0.2), (0.4, -0.09, 1.2))):
                put(cv.ellipse(X(cx + sx * w * dx), Y(yy + dy), 0.11 * PX, 0.05 * PX, sx * rot), WHITE, 16.0 - 2 * k)
            put(cv.line([(X(cx + sx * w * 0.5), Y(yy + 0.04)), (X(cx + sx * w * 0.62), Y(yy - 0.02))], px(1.2)), "#C9BC9C", 12.0)
        for i in range(waves):
            rosette(cx, kk.lerp(y0 + 0.2, y1 - 0.2, (i + 0.5) / waves), min(0.4, w * 0.85))

    def cornice(y0, y1):
        put(rect_m(-12, y0, 12, y1), WHITE, 40.0)
        x = -12.0
        while x < 12:   # dentils
            put(rect_m(x + 0.08, y0 + 0.07, x + 0.21, y0 + 0.17), "#DDD2B6", 52.0)
            x += 0.3
        put(rect_m(-12, y0 - 0.06, 12, y0), RED, 26.0)
        put(rect_m(-12, y1 - 0.05, 12, y1), "#D8CCAE", 48.0)

    def column(x, y0, y1):
        w = 0.32
        put(rect_m(x - w, y0, x + w, y1), WHITE, 34.0)
        y = y0
        while y < y1 - 0.2:   # the Solomonic vine wound round it
            put(cv.line(kk.quad_points((X(x - w), Y(y)), (X(x), Y(y + 0.1)), (X(x + w), Y(y + 0.32))), px(4)), RED, 40.0)
            y += 0.45
        for f in (0.33, 0.66):
            yy = kk.lerp(y0, y1, f)
            put(rect_m(x - w - 0.06, yy - 0.12, x + w + 0.06, yy + 0.12), WHITE, 44.0)

    def arch_pts(x, y0, y1, w):
        return ([(X(x - w / 2), Y(y0)), (X(x - w / 2), Y(y1 - w / 2))]
                + kk.arc_points(X(x), Y(y1 - w / 2), w / 2 * PX, math.pi, 2 * math.pi, 40)
                + [(X(x + w / 2), Y(y0))])

    for sd in (-1, 1):
        for y0, y1 in ((1.0, 5.7), (6.9, 10.9)):
            panel(sd * 3.4, sd * 4.0, y0, y1)
            panel(sd * 10.05, sd * 11.05, y0, y1)
    cornice(6.0, 6.5)
    cornice(11.2, 11.7)
    cornice(13.6, 14.0)
    for sd in (-1, 1):
        for x in (3.0, 4.4, 9.6):
            column(sd * x, 0.9, 6.0)
            column(sd * x, 6.8, 11.2)
        column(sd * 11.5, 0.3, 13.6)

    # the portal: its moulded white arch, the carved doors set back, ajar onto the lit nave
    put(cv.poly(arch_pts(0, 0, 5.6, 4.0)), WHITE, 30.0)
    put(cv.poly(arch_pts(0, 0, 5.42, 3.7)), "#DCCFB2", 22.0)
    put(cv.poly(arch_pts(0, 0, 5.25, 3.4)), "#5A3A1E", -60.0)
    put(cv.poly(arch_pts(0, 0, 5.0, 3.1)), WOOD, -90.0)
    for sx in (-1, 1):
        for j in range(4):
            x0, y0 = sx * 0.775 - 0.5, 0.35 + j * 0.92
            put(rect_m(x0, y0, x0 + 1.0, y0 + 0.74), "#5A3920", -82.0)
            put(rect_m(x0 + 0.12, y0 + 0.12, x0 + 0.88, y0 + 0.62), "#3E2614", -86.0)
            for i in range(3):
                put(cv.circle(X(sx * 0.775 - 0.35 + i * 0.35), Y(y0 + 0.37), px(2.6)), "#B58B3A", -76.0)
    crack = rect_m(-0.035, 0.0, 0.035, 3.6)
    put(crack, "#FFD9A0", -95.0)
    lit(crack, 1.0)
    # the niches: a white surround, a shell, the saint's alcove lit by the candles at its foot
    for sd in (-1, 1):
        for x, y0, y1 in ((sd * 7.0, 1.4, 4.9), (sd * 7.0, 7.3, 10.6)):
            put(cv.poly(arch_pts(x, y0 - 0.2, y1 + 0.25, 1.9)), WHITE, 26.0)
            put(cv.poly(arch_pts(x, y0 - 0.08, y1 + 0.12, 1.62)), "#DCCFB2", 18.0)
            alcove = cv.poly(arch_pts(x, y0, y1, 1.4))
            put(alcove, "#7A4A20", -120.0)
            # candlelight on the alcove's back: brightest at the candles, fading up
            rows = np.arange(alcove.j0, alcove.j0 + alcove.arr.shape[0]) + 0.5
            ym_rows = (FACADE_H - rows) / PX
            fade = np.exp(-np.maximum(ym_rows - (y0 + 0.6), 0.0) / 1.1)[:, None]
            lit(kk.Cover(alcove.arr * fade, alcove.i0, alcove.j0, n, n), 0.85)
            shell = cv.poly(kk.arc_points(X(x), Y(y1 - 0.7), 0.62 * PX, math.pi, 2 * math.pi, 32))
            put(shell, "#E6DBC0", -40.0)
            for a in range(9):
                t = math.pi + a * math.pi / 8
                put(cv.line([(X(x), Y(y1 - 0.7)), (X(x + math.cos(t) * 0.6), Y(y1 - 0.7 - math.sin(t) * 0.6))], px(2.4)),
                    "#C3B08A", -30.0)
            put(rect_m(x - 0.6, y0 + 0.28, x + 0.6, y0 + 0.56), WHITE, 36.0)   # the sill the candles stand on
    # the choir window: its white frame, the leaded glass lit from the nave
    put(cv.poly(arch_pts(0, 7.0, 10.9, 2.5)), WHITE, 28.0)
    glass = cv.poly(arch_pts(0, 7.2, 10.6, 2.0))
    put(glass, "#3A2A1C", -70.0)
    lit(glass, 0.9)
    lead = np.zeros((n, n))
    for xx in (-0.5, 0.0, 0.5):
        lead = np.maximum(lead, cv.line([(X(xx), Y(7.2)), (X(xx), Y(10.6))], px(2.2)).full())
    for yy in np.arange(7.55, 10.5, 0.42):
        lead = np.maximum(lead, cv.line([(X(-1), Y(yy)), (X(1), Y(yy))], px(2.2)).full())
    lead *= glass.full()
    cv.paint(lead, "#1E1712")
    glow *= 1.0 - 0.85 * lead
    # rosettes scattered over the argamasa
    r = kk.rng(1528)
    for _ in range(90):
        x, y = -11 + r() * 22, 0.9 + r() * 12.4
        if abs(x) < 2.5 and y < 11:
            continue
        if any(abs(abs(x) - c) < 0.75 for c in (3.0, 4.4, 9.6, 11.5, 7.0, 3.7, 10.55)):
            continue
        rosette(x, y, 0.22, 14.0)
    # the remate's scrolls
    for sd in (-1, 1):
        put(cv.line(kk.bezier_points((X(sd * 6.2), Y(14.1)), (X(sd * 6.2), Y(16.2)), (X(sd * 4.4), Y(16.6)), (X(sd * 3.6), Y(17.1))),
                    px(9)), WHITE, 32.0)
        curl = []
        for i in range(31):
            t = i / 30
            a = -t * kk.TAU * 1.2 if sd > 0 else math.pi + t * kk.TAU * 1.2
            rr = 0.55 * (1 - 0.75 * t)
            curl.append((X(sd * 5.35 + math.cos(a) * rr), Y(14.9 + math.sin(a) * rr)))
        put(cv.line(curl, px(9)), WHITE, 32.0)
    # the óculo: a white ring with oxblood rays round its glass
    put(cv.circle(X(0), Y(16.0), 1.15 * PX), WHITE, 30.0)
    oculus = cv.circle(X(0), Y(16.0), 0.8 * PX)
    put(oculus, "#3A2A1C", -70.0)
    lit(oculus, 0.8)
    for a in range(16):
        t = a * kk.TAU / 16
        put(cv.line([(X(math.cos(t) * 0.86), Y(16 + math.sin(t) * 0.86)), (X(math.cos(t) * 1.12), Y(16 + math.sin(t) * 1.12))], px(3)),
            RED, 36.0)
        spoke = cv.line([(X(0), Y(16)), (X(math.cos(t) * 0.8), Y(16 + math.sin(t) * 0.8))], px(1.6))
        put(spoke, "#1E1712", -66.0)
        if spoke.arr.size:
            rows, cols = spoke.arr.shape
            glow[spoke.j0:spoke.j0 + rows, spoke.i0:spoke.i0 + cols] *= 1.0 - 0.85 * spoke.arr
    for sd in (-1, 1):
        panel(sd * 2.0, sd * 3.1, 14.3, 16.3)

    # ---- the render's weathering, in linear colour
    drawn = cv.linear()
    yy_px, xx_px = np.mgrid[0:n, 0:n]
    xm = (xx_px + 0.5) / PX - 12.0
    ym = (FACADE_H - (yy_px + 0.5)) / PX
    big = kk.noise((n, n), SEED + 3, beta=3.2, low_cut=2.0)
    patch = selva.smoothstep(0.6, 0.66, kk.noise((n, n), SEED + 4, beta=3.6, low_cut=3.0))
    wash = 0.9 + 0.2 * (big - 0.5) + 0.05 * patch
    streaks = kk.noise((n, n), SEED + 5, beta=2.8, low_cut=4.0, stretch=(1.0, 10.0))
    grime = np.zeros((n, n))
    for ledge in (0.6, 6.0, 11.2, 13.6, 1.68, 7.58, 7.0):
        below = ledge - ym
        grime = np.maximum(grime, np.where(below > 0.0, np.exp(-below / 1.4), 0.0) * selva.smoothstep(0.45, 0.7, streaks))
    foot = np.exp(-np.maximum(ym, 0.0) / 0.55) * (0.6 + 0.4 * kk.noise((n, n), SEED + 6, beta=2.4, low_cut=12.0))
    salts = selva.smoothstep(0.66, 0.74, kk.noise((n, n), SEED + 7, beta=3.0, low_cut=8.0)) * selva.smoothstep(1.6, 0.4, ym) * \
        selva.smoothstep(0.0, 0.3, ym)
    cracks = np.clip(1.0 - np.abs(kk.noise((n, n), SEED + 2, beta=3.2, low_cut=3.0) - 0.5) * 60.0, 0.0, 1.0)
    shade = wash * (1.0 - 0.28 * grime) * (1.0 - 0.3 * foot)
    albedo = drawn * shade[..., None]
    albedo = albedo * (1.0 - 0.18 * salts[..., None]) + np.array(kk.lin("#E9E2D2")) * 0.18 * salts[..., None]
    ochre = np.array(kk.lin(OCHRE))
    albedo = albedo * mask[..., None] + ochre * (1.0 - mask[..., None])   # outside the outline: ochre (clean mipmaps)

    # Relief: the stucco's fine grain (beta 3: smooth), the cracks, softened a little so the edges read as moulded.
    texel = 1000.0 / PX
    grain = kk.noise((n, n), SEED + 1, beta=3.0, low_cut=8.0)
    H = selva.blur(H, 0.6, wrap=False) + 3.0 * (grain - 0.5) - 1.5 * cracks
    albedo, occlusion = kk.surface_detail(H, (texel, texel), albedo, strength=0.6, wrap=False)
    albedo = albedo * (1.0 - 0.18 * cracks[..., None] * mask[..., None])
    recess = selva.smoothstep(-10.0, -60.0, H)
    roughness = np.clip(0.94 - 0.06 * selva.smoothstep(10.0, 30.0, H) - 0.55 * selva.smoothstep(0.3, 0.8, glow) * recess
                        + 0.02 * (grain - 0.5), 0.05, 1.0)

    # ---- the light: floodlight washes from below, storey by storey
    def flood(sources, y0, y1, reach, spread0, spread):
        dy = np.maximum(ym - y0, 0.0)
        out = np.zeros((n, n))
        for xs in sources:
            sig = spread0 + spread * dy
            out += np.exp(-((xm - xs) / sig) ** 2) / (1.0 + (dy / reach) ** 2)
        out = np.clip(out / out[(ym > y0) & (ym < y0 + 0.4) & (np.abs(xm) < 11.5)].max(), 0.0, 1.0)
        out = 0.15 / (1.0 + (dy / (2.0 * reach)) ** 2) + 0.85 * out    # the spill between the beams
        return out * selva.smoothstep(y0 - 0.15, y0 + 0.2, ym) * (1.0 - selva.smoothstep(y1 - 0.2, y1 + 0.05, ym))

    lum_w = float(np.dot(np.array(kk.lin(WHITE)), [0.2126, 0.7152, 0.0722]))
    light = np.clip((albedo @ np.array([0.2126, 0.7152, 0.0722])) / lum_w, 0.0, 1.0)
    gy = np.gradient(H, axis=0)                 # rows run down: < 0 on a proud shape's lower edge, which faces the light
    under = np.clip(-gy / 6.0, 0.0, 1.0)
    over = np.clip(gy / 6.0, 0.0, 1.0)
    relief = (0.3 + 0.7 * light) * (1.0 + 0.7 * under - 0.45 * over) * (1.0 - 0.9 * recess) * occlusion
    relief = selva.blur(relief, 0.6, wrap=False)
    storey1 = flood(FLOODS, 0.0, 6.5, 3.6, 0.45, 0.3)
    storey2 = flood((-10.3, -7.0, -3.7, -1.5, 1.5, 3.7, 7.0, 10.3), 6.5, 11.7, 2.8, 0.35, 0.4)
    remate = np.maximum(flood((-9.6, -6.0, -3.0, 3.0, 6.0, 9.6), 11.7, 14.0, 1.8, 0.35, 0.45),
                        flood((-5.2, -2.4, 2.4, 5.2), 14.0, 19.2, 2.6, 0.3, 0.42))
    zone_map = np.stack([storey1 * relief * mask, storey2 * relief * mask, remate * relief * mask,
                         np.clip(glow, 0.0, 1.0) * mask], axis=2)
    kk.save_set(ctx, "KioscoCathedral", albedo, H, occlusion, roughness, texel_mm=(texel, texel), wrap=False, zones=zone_map)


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
