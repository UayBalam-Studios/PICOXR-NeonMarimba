"""Kiosco de Jovel's lower body and plinth (PRD GM-35; the Kiosco feature, part 2), after the standalone's "lower body",
"plinth" and "the kiosk dressed for the fiesta": the café's lime-washed octagon under the bandstand (r 4.3, y −3.3 to
−0.35) with its red base and pilasters, a white cornice under the deck, doors on the four axes and windows on the
diagonals lit warm, and two PEJEL medallions in red frames on every face; the octagonal plinth (r 8.2, 1 m high) with its
red base, cope, flagstone top, steps on the four axes and an iron fence; and the fiesta's giant paper flowers along the
plinth, round the café's doors, and in a festoon of small flowers and leaf balls under the bandstand's rim.

Texture sets: KioscoPlaster (lime-wash over render, 2 m per repeat, 1024²: trowel undulation, brush marks, a fine craquelure
in places, chips down to the grey render, grime running down) and KioscoRed (the red trim's paint over plaster, 2 m per
repeat, 512²: chipped to the white beneath).
Modules: Plaster (AR_KioscoPlaster), Red (AR_KioscoRed), Wood (AR_KioscoTrim, wood band), Windows (AR_KioscoLamps, slot
WINDOW, the window band), Medallions (AR_KioscoBrocade, slot PRESENCE, the medallion region), Paving (AR_KioscoFlagstone:
the plinth's top and steps), Rails (AR_KioscoIron: the fence), FenceLattice (AR_KioscoLattice, slot FENCE: probe-lit,
two-sided) and Fiesta (AR_KioscoPaper: the paper flowers in their colour cells, the festoon's leaf balls). All lightmapped
but the lattice.

The petals face their flowers' front (+z, the cup's inside), as kk.crepe_flower builds them: the standalone draws them
two-sided; NM_Lit culls, and one side is half the triangles. The Kiosco realism feature (part 3) folds them as the
garland's are, in crepe paper (rounded, cupped, creased petals, every one its own): three rings for the plinth's large
flowers, two for the doors' and the festoon's, at about the triangles the simple flowers had."""

import math

import numpy as np

import _kiosco as kk
import _selva as selva
import nm_blender as nm

SEED = 6111
BUDGETS = {"Plaster": 1500, "Red": 1500, "Wood": 400, "Windows": 300, "Medallions": 100, "Paving": 400, "Rails": 3000,
           "FenceLattice": 300, "Fiesta": 19000}
PLASTER_MAP = 1024
RED_MAP = 512
SHEET_M = 2.0
FIESTA_COLOURS = ("rosa", "cempasuchil", "turquesa", "ambar", "violeta", "dome")   # plaza.js's festMats
# The crepe flowers (_kiosco.crepe_flower's rings: petals, length, cup, twist, lift, width): large (along the plinth, round
# the doors) and small (the festoon).
CREPE_LARGE = ((10, 1.0, 0.26, 0.0, 0.0, 1.15), (7, 0.72, 0.45, 0.5, 0.014, 1.15), (5, 0.46, 0.7, 0.25, 0.03, 1.05))
CREPE_SMALL = ((7, 1.0, 0.3, 0.0, 0.0, 1.15), (5, 0.62, 0.6, 0.5, 0.02, 1.05))   # (the visual-quality pass: broader,
# fewer petals, the triangles to the cathedral)


def build(ctx):
    nm.reset_scene(SEED)
    plaster_maps(ctx)
    red_maps(ctx)
    L = kk.L_()
    K = L["kiosk"]
    PL = kk.PL()
    parts = {
        "Plaster": kk.KPart("Plaster", tile=SHEET_M),
        "Red": kk.KPart("Red", tile=SHEET_M),
        "Wood": kk.KPart("Wood"),
        "Windows": kk.KPart("Windows"),
        "Medallions": kk.KPart("Medallions"),
        "Paving": kk.KPart("Paving", tile=2.0),
        "Rails": kk.KPart("Rails"),
        "FenceLattice": kk.KPart("FenceLattice", double=True),
        "Fiesta": kk.KPart("Fiesta"),
    }
    body(parts, K)
    plinth(parts, K, PL)
    fiesta(parts["Fiesta"], K, PL)
    entries = []
    for name, part in parts.items():
        entries.append(kk.export(ctx, part, name, BUDGETS[name], lightmapped=name != "FenceLattice"))
    kk.write_sidecar(ctx, entries)


# ---------------------------------------------------------------- geometry

def body(parts, K):
    """plaza.js's lower body: per face, the wall, the red base and pilasters, the white cornice, a door (axes) or a window
    (diagonals) in a wood frame, and two medallions in red frames."""
    by0, by1 = K["bodyY"]
    hw, a = kk.half_w(K["bodyR"]), kk.apo(K["bodyR"])
    win_v0, win_v1 = kk.LEDS["window"][0], kk.LEDS["window"][1]
    m0 = kk.BROCADE_MEDALLION
    medallion_uv = kk.region_uv(m0[0], m0[1], m0[2], m0[3])
    for k in range(8):
        az = kk.f_az(k)
        door = k % 2 == 0
        frame = (kk.at_az(az, a, 0.0), kk.out_q(az))
        wall, red, wood, win, med = (parts[n] for n in ("Plaster", "Red", "Wood", "Windows", "Medallions"))
        for p in (wall, red, wood, win, med):
            p.push(*frame)
        wall.quad_out([[-hw, by0, 0], [hw, by0, 0], [hw, by1, 0], [-hw, by1, 0]],
                      [(-hw / 2, by0 / 2), (hw / 2, by0 / 2), (hw / 2, by1 / 2), (-hw / 2, by1 / 2)], [0, 0, 1])
        red.box(-hw, by0, -0.02, hw, by0 + 0.42, 0.04)
        red.box(-hw - 0.02, by0, -0.02, -hw + 0.16, by1, 0.1)
        red.box(hw - 0.16, by0, -0.02, hw + 0.02, by1, 0.1)
        wall.box(-hw - 0.05, by1 - 0.3, -0.02, hw + 0.05, by1, K["corniceR"] - a)
        wall.box(-hw - 0.02, by1 - 0.42, -0.02, hw + 0.02, by1 - 0.3, 0.12)
        ow, oy0, oy1 = (1.3, by0, by0 + 2.45) if door else (1.1, by0 + 1.0, by0 + 2.35)
        kk.band_box(wood, -ow / 2 - 0.1, oy0, -0.01, ow / 2 + 0.1, oy1 + 0.1, 0.06, kk.TRIM, "wood")
        wy0 = oy0 + (0.0 if door else 0.02)
        with win.slot(kk.LAMP_WINDOW):
            win.quad_out([[-ow / 2, wy0, 0.065], [ow / 2, wy0, 0.065], [ow / 2, oy1, 0.065], [-ow / 2, oy1, 0.065]],
                         [(0, win_v1), (1, win_v1), (1, win_v0), (0, win_v0)], [0, 0, 1])
        for s in (-1, 1):
            mx = s * (hw - 0.45)
            with med.slot(kk.BROCADE_PRESENCE), med.using(medallion_uv):
                med.quad_out([[mx - 0.24, by0 + 1.15, 0.012], [mx + 0.24, by0 + 1.15, 0.012], [mx + 0.24, by0 + 1.9, 0.012],
                              [mx - 0.24, by0 + 1.9, 0.012]], [(0, 1), (1, 1), (1, 0), (0, 0)], [0, 0, 1])
            red.box(mx - 0.28, by0 + 1.1, -0.01, mx + 0.28, by0 + 1.13, 0.03)
            red.box(mx - 0.28, by0 + 1.92, -0.01, mx + 0.28, by0 + 1.95, 0.03)
            red.box(mx - 0.28, by0 + 1.13, -0.01, mx - 0.25, by0 + 1.92, 0.03)
            red.box(mx + 0.25, by0 + 1.13, -0.01, mx + 0.28, by0 + 1.92, 0.03)
        for p in (wall, red, wood, win, med):
            p.pop()


def plinth(parts, K, PL):
    """plaza.js's plinth: the flagstone top, then per face the wall, the red base, the cope, the steps on the axes and the
    fence (a rounded rail, a base bar, posts every 0.6 m, the lattice between)."""
    p_top = PL + K["plinthH"]
    pa, phw = kk.apo(K["plinthR"]), kk.half_w(K["plinthR"])
    pave = parts["Paving"]
    pave.fan(kk.octagon(K["plinthR"], p_top), [0, 1, 0], lambda q: (q[0] / 4, q[2] / 4))
    wall, red, rails, panel = parts["Plaster"], parts["Red"], parts["Rails"], parts["FenceLattice"]
    step_h = K["plinthH"] / K["steps"]
    for k in range(8):
        az = kk.f_az(k)
        axis = k % 2 == 0
        frame = (kk.at_az(az, pa, 0.0), kk.out_q(az))
        for p in (wall, red, pave, rails, panel):
            p.push(*frame)
        wall.quad_out([[-phw, PL, 0], [phw, PL, 0], [phw, p_top, 0], [-phw, p_top, 0]],
                      [(-phw / 2, PL / 2), (phw / 2, PL / 2), (phw / 2, p_top / 2), (-phw / 2, p_top / 2)], [0, 0, 1])
        red.box(-phw, PL, -0.02, phw, PL + 0.32, 0.03)
        wall.box(-phw - 0.03, p_top - 0.12, -0.05, phw + 0.03, p_top + 0.02, 0.06)
        if axis:
            for i in range(K["steps"]):
                pave.box(-K["stepW"] / 2, PL, -0.05, K["stepW"] / 2, PL + (i + 1) * step_h, (K["steps"] - i) * 0.3,
                         skip=("-y",))
        segs = ([(-phw + 0.1, -K["stepW"] / 2 - 0.1), (K["stepW"] / 2 + 0.1, phw - 0.1)] if axis else [(-phw + 0.1, phw - 0.1)])
        for x0, x1 in segs:
            for p in (rails, panel):
                p.push([0.0, p_top, -0.12])
            rails.cyl([x0, 0.85, 0], [x1, 0.85, 0], 0.025, 0.025, 8, caps=True)
            rails.box(x0, 0.05, -0.012, x1, 0.09, 0.012)
            n = max(1, round((x1 - x0) / 0.6))
            for i in range(n + 1):
                x = kk.lerp(x0, x1, i / n)
                rails.box(x - 0.025, 0, -0.025, x + 0.025, 0.9, 0.025, skip=("-y",))
            with panel.slot(kk.LATTICE_FENCE):
                panel.quad_out([[x0, 0.09, 0], [x1, 0.09, 0], [x1, 0.83, 0], [x0, 0.83, 0]], [(0, 1), (n, 1), (n, 0), (0, 0)],
                               [0, 0, 1])
            for p in (rails, panel):
                p.pop()
        for p in (wall, red, pave, rails, panel):
            p.pop()


def flower(part, r0, large, colour, seed):
    """A crepe flower (_kiosco.crepe_flower) mapped onto a KioscoPaper colour cell: large (three rings) or small (two),
    2 × 2 a petal."""
    with part.using(kk.paper_uv(colour)):
        if large:
            kk.crepe_flower(part, r0, CREPE_LARGE, nu=2, nv=2, seed=seed)
        else:
            kk.crepe_flower(part, r0, CREPE_SMALL, nu=2, nv=2, seed=seed)


def fiesta(p, K, PL):
    """plaza.js's fiesta dressing: giant flowers along the plinth (nu 3, nv 2) and round the café's doors and windows (nu 2,
    nv 2), and under the bandstand's rim a festoon of leaf balls (every other point) with a small flower at every fourth
    point (the standalone: a ball at every point, a flower at every second)."""
    by0 = K["bodyY"][0]
    fn = 0
    for k in range(8):
        az = kk.f_az(k)
        axis = k % 2 == 0
        for x in ((-2.75, -2.05, 2.05, 2.75) if axis else (-2.5, -1.25, 0.0, 1.25, 2.5)):
            colour = FIESTA_COLOURS[fn % len(FIESTA_COLOURS)]
            fn += 1
            with p.frame(kk.at_az(az, kk.apo(K["plinthR"]) + 0.02, PL + 0.6), kk.out_q(az)), p.frame([x, 0.0, 0.03]):
                flower(p, 0.3 + 0.06 * math.sin(fn * 2.1), True, colour, 300 + fn)
        for x, y, size in ((-0.95, by0 + 2.25, 0.2), (0.95, by0 + 2.25, 0.2), (0.0, by0 + 2.72, 0.17)):
            colour = FIESTA_COLOURS[fn % len(FIESTA_COLOURS)]
            fn += 1
            with p.frame(kk.at_az(az, kk.apo(K["bodyR"]) + 0.06, 0.0), kk.out_q(az)), p.frame([x, y, 0.0]):
                flower(p, size, False, colour, 300 + fn)
        A = kk.at_az(kk.v_az(k - 1), K["deckR"] + 0.06, -0.06)
        B = kk.at_az(kk.v_az(k), K["deckR"] + 0.06, -0.06)
        for i, pt in enumerate(kk.catenary(A, B, 0.32, 16)):
            if i % 2 == 0:   # a leaf ball at every other point (the standalone: every point), a little larger
                with p.using(kk.paper_uv("leaf")):
                    p.sphere(pt, 0.045, 4, 2)
            if i % 2 == 0 and 0 < i < 16:
                colour = FIESTA_COLOURS[fn % len(FIESTA_COLOURS)]
                fn += 1
                if i % 4 == 0:
                    with p.frame(pt, kk.out_q(az)):
                        flower(p, 0.1, False, colour, 300 + fn)


# ---------------------------------------------------------------- maps

def plaster_maps(ctx):
    """plaza.js's plasterSet (cal) with the texture-quality pass: a trowelled render's slow undulation and fine grain
    (the standalone's big and fine noise), lime-wash brush marks, a fine craquelure in patches, chips down to the grey
    render, and grime running down (rows run up the walls: the walls' and boxes' v grows with height)."""
    n = PLASTER_MAP
    texel = SHEET_M * 1000.0 / n
    big = kk.fbm((n, n), (4, 4), SEED + 1)
    fine = kk.fbm((n, n), (48, 48), SEED + 6, octaves=2, gain=0.6)
    brush = kk.noise((n, n), SEED + 2, beta=3.0, low_cut=6.0, stretch=(1.0, 5.0))
    grime_src = kk.noise((n, n), SEED + 3, beta=3.2, low_cut=3.0, stretch=(1.0, 6.0))
    grime = selva.smoothstep(0.55, 0.72, grime_src)
    rng = np.random.default_rng(SEED + 4)
    f1, f2, _ = selva.cells((n, n), (10, 10), rng)
    patch = selva.smoothstep(0.62, 0.7, kk.noise((n, n), SEED + 5, beta=3.4, low_cut=2.0))
    broken = selva.smoothstep(0.45, 0.6, kk.noise((n, n), SEED + 8, beta=2.6, low_cut=12.0))   # hairlines break and fade
    crack = (1.0 - selva.smoothstep(0.0, 0.03, f2 - f1)) * patch * broken
    crack = 0.6 * selva.blur(crack, 0.8)
    chips = kk.paint_chips((n, n), SEED + 7, coverage=0.035)
    height = 1.4 * big + 0.45 * fine + 0.12 * brush - 0.35 * crack - 0.6 * chips
    k = 0.9 + 0.16 * (big - 0.5) + 0.07 * (fine - 0.5) + 0.03 * (brush - 0.5) - 0.1 * grime
    cal = np.array([0.88, 0.85, 0.78])
    render = np.array([0.5, 0.48, 0.45])
    albedo = cal[None, None, :] * k[..., None]
    albedo = albedo * (1.0 - chips[..., None]) + render[None, None, :] * (0.9 + 0.2 * fine[..., None]) * chips[..., None]
    albedo = albedo * (1.0 - 0.3 * crack[..., None])
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.6)
    occlusion = occlusion * (0.9 + 0.1 * fine)
    roughness = np.clip(0.9 + 0.06 * (fine - 0.5) + 0.04 * chips, 0.0, 1.0)
    kk.save_set(ctx, "KioscoPlaster", albedo, height, occlusion, roughness, texel_mm=(texel, texel))


def red_maps(ctx):
    """The red trim's paint (#a8321f) over the plaster: a little uneven in tone, brushed, a thin paint layer proud of the
    plaster, chipped to the white lime-wash, grime running down."""
    n = RED_MAP
    texel = SHEET_M * 1000.0 / n
    big = kk.fbm((n, n), (4, 4), SEED + 11)
    fine = kk.fbm((n, n), (24, 24), SEED + 12, octaves=2, gain=0.6)
    brush = kk.noise((n, n), SEED + 13, beta=3.0, low_cut=6.0, stretch=(1.0, 5.0))
    grime = selva.smoothstep(0.56, 0.74, kk.noise((n, n), SEED + 14, beta=3.2, low_cut=3.0, stretch=(1.0, 6.0)))
    chips = kk.paint_chips((n, n), SEED + 15, coverage=0.05)
    red = np.array(kk.lin("#a8321f"))
    cal = np.array([0.82, 0.79, 0.72])
    k = 0.92 + 0.14 * (big - 0.5) + 0.06 * (fine - 0.5) + 0.05 * (brush - 0.5) - 0.12 * grime
    albedo = red[None, None, :] * k[..., None] * (1.0 - chips[..., None]) + cal[None, None, :] * chips[..., None]
    height = 1.0 * big + 0.3 * fine + 0.15 * brush + 0.3 * (1.0 - chips)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5)
    roughness = np.clip(0.68 + 0.08 * (fine - 0.5) + 0.22 * chips + 0.08 * grime, 0.0, 1.0)
    kk.save_set(ctx, "KioscoRed", albedo, height, occlusion, roughness, texel_mm=(texel, texel))
