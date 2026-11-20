"""Kiosco de Jovel's bandstand (PRD GM-35; the Kiosco feature, part 2), after the standalone's: the octagonal deck of
cement tiles (mosaicos de pasta: a SAT rhombus in every 20 cm tile, iron-green rhombi where the corners meet) with the
PEJEL frieze round its fascia; the railing (a rounded iron handrail, a mid rail, a base rail, posts, the PEJEL lattice in
two leaves 2.4 cm apart); eight cast-iron columns at the octagon's corners (a moulded base, a fluted shaft with a collar,
a capital of curling iron leaves, a scrolled arm with a globe lamp, an LED strip up the inner face); the eave beam with
the brocade frieze on its inner face; the lace arches between the columns; the roof's scalloped valance round the eave.

Texture sets (all canvas rows, row 0 = v 0):
- KioscoTiles (1024², 0.8 m per repeat: 4 × 4 tiles of 20 cm): plaza.js's cementTiles and groutNormal, the tiles a
  little uneven and worn, the grout sunk and dirty, a wet sheen in patches.
- KioscoIron (1024², 1 m per repeat): green paint (#1f4634) over cast iron, sand-cast pitting, chips to bare iron with
  rust in them and streaks running from them.
- KioscoLattice (512², one repeat across a panel bay): ironLattice: the PEJEL lattice's bars (AlbedoA: alpha clip) and the
  inner rhombi that glow (Emissive).
- KioscoLace (1024 × 512): archTex in the top 224 rows (u across a face, v down from the beam), valanceTex twice across
  rows 256–480 (0.6 m a repeat, so u = repeats / 2); AlbedoA bars and Emissive lines.
- KioscoBrocade (1024²): the PEJEL frieze tile (_brocade.draw, the weavers' colours) across the top 292 rows, tiling in u;
  medallionTex in its region (kk.BROCADE_MEDALLION); dark stone round the inlay.
- KioscoLeds (512²): kk.LEDS's bands: an LED strip, a neon core, frosted lens (bright and dim), a window's warm panes
  behind glazing bars, the vane's N S E O.

Modules (standalone frame through KPart):
- Deck (AR_KioscoTiles): the top fan (UV p / 0.8) and the soffit (one plain spot of a tile's field), lightmapped.
- Brocade (AR_KioscoBrocade): the fascia's frieze (slot FASCIA, 0.915 m a tile) and the eave beam's (slot EAVE, inner
  face, 0.563 m a tile).
- Iron (AR_KioscoIron): the deck's edge bars, the railing's rails and posts, the columns (base, fluted shaft, collar,
  capital and its leaves, the arm and lamp cup), the eave beam. True-scale UVs (1 m a repeat).
- Lattice (AR_KioscoLattice, two-sided, probe-lit): the railing's two leaves (slot RAILING).
- Lace (AR_KioscoLace, two-sided, probe-lit): the eight arches (slot ARCH), the valance (slot VALANCE).
- Leds (AR_KioscoFlow, slot COLUMNS): the columns' strips; u is metres from the marimba along the pulses' path (from
  colR + 0.42 up the column), v across the strip band.
- Globes (AR_KioscoLamps, slot STEADY): the globe lamps on the lens's bright stretch.
- Halos (AR_KioscoHalo glow, Round): a 1 m card behind each globe, facing the middle; vertex colour #ffd9a0 (linear; the
  standalone draws it at strength 0.35)."""

import math

import numpy as np

import _brocade as brocade
import _kiosco as kk
import _selva as selva
import nm_blender as nm

SEED = 6101
BUDGETS = {"Deck": 600, "Brocade": 200, "Iron": 30000, "Lattice": 300, "Lace": 400, "Leds": 100, "Globes": 3000,
           "Halos": 50}
IRON_TILE = 1.0
FRIEZE_H = 0.16          # the eave frieze's height (plaza.js fH)
ARCH_H = 0.77


def build(ctx):
    nm.reset_scene(SEED)
    tile_maps(ctx)
    iron_maps(ctx)
    lattice_maps(ctx)
    lace_maps(ctx)
    brocade_maps(ctx)
    led_maps(ctx)

    L = kk.L_()
    K = L["kiosk"]
    entries = [kk.export(ctx, deck(K), "Deck", BUDGETS["Deck"])]
    entries.append(kk.export(ctx, brocade_part(K), "Brocade", BUDGETS["Brocade"]))
    entries.append(kk.export(ctx, iron(K), "Iron", BUDGETS["Iron"]))
    entries.append(kk.export(ctx, lattice(K), "Lattice", BUDGETS["Lattice"], lightmapped=False))
    entries.append(kk.export(ctx, lace(K), "Lace", BUDGETS["Lace"], lightmapped=False))
    entries.append(kk.export(ctx, leds(K), "Leds", BUDGETS["Leds"]))
    entries.append(kk.export(ctx, globes(K), "Globes", BUDGETS["Globes"]))
    entries.append(kk.export(ctx, halos(K), "Halos", BUDGETS["Halos"], lightmapped=False))
    kk.write_sidecar(ctx, entries, "KioscoTiles")


# ---------------------------------------------------------------- geometry

UP = [0.0, 1.0, 0.0]


def lathe_true(p, profile, seg, tile=IRON_TILE):
    """A lathe with true-scale UVs: u round the widest circumference, v along the profile, `tile` m a repeat."""
    rmax = max(r for r, _ in profile)
    length = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(profile[:-1], profile[1:]))
    with p.using(lambda u, v: (u, v * length / tile)):
        p.lathe(profile, seg, u_range=(0.0, kk.TAU * rmax / tile))


def deck(K):
    p = kk.KPart("Deck")
    p.fan(kk.octagon(K["deckR"], 0.0), UP, lambda q: (q[0] / 0.8, q[2] / 0.8))
    # The soffit isn't seen from the bandstand: one plain spot of a tile's cream field (away from its rhombi and lines).
    p.fan(kk.octagon(K["deckR"], -K["deckT"]), [0.0, -1.0, 0.0], lambda q: (0.0625, 0.03))
    return p


def brocade_part(K):
    p = kk.KPart("Brocade", uv=kk.frieze_uv())
    fascia_len = (K["deckT"] - 0.06) * 190.0 / 54.0
    hw, a = kk.half_w(K["deckR"]), kk.apo(K["deckR"])
    with p.slot(kk.BROCADE_FASCIA):
        for k in range(8):
            az = kk.f_az(k)
            with p.frame(kk.at_az(az, a, 0.0), kk.out_q(az)):
                u1 = 2 * hw / fascia_len
                p.quad_out([[-hw, -K["deckT"] + 0.03, 0], [hw, -K["deckT"] + 0.03, 0], [hw, -0.03, 0], [-hw, -0.03, 0]],
                           [(0, 1), (u1, 1), (u1, 0), (0, 0)], [0, 0, 1])
    f_len = FRIEZE_H * 190.0 / 54.0
    hw, a = kk.half_w(K["colR"]), kk.apo(K["colR"])
    with p.slot(kk.BROCADE_EAVE):
        for k in range(8):
            az = kk.f_az(k)
            with p.frame(kk.at_az(az, a, 0.0), kk.out_q(az)):
                y0, y1, z = K["colH"] + 0.015, K["colH"] + 0.015 + FRIEZE_H, -0.092
                u1 = 2 * hw / f_len
                p.quad_out([[-hw, y0, z], [hw, y0, z], [hw, y1, z], [-hw, y1, z]], [(u1, 1), (0, 1), (0, 0), (u1, 0)], [0, 0, -1])
    return p


def iron(K):
    p = kk.KPart("Iron", tile=IRON_TILE)
    # The deck's edge: two rounded bars framing the fascia.
    hw = kk.half_w(K["deckR"])
    for k in range(8):
        az = kk.f_az(k)
        with p.frame(kk.at_az(az, kk.apo(K["deckR"]) + 0.005, 0.0), kk.out_q(az)):
            p.rbox(-hw - 0.02, -K["deckT"], -0.03, hw + 0.02, -K["deckT"] + 0.03, 0.03, 0.008, 1)
            p.rbox(-hw - 0.02, -0.03, -0.03, hw + 0.02, 0.0, 0.03, 0.008, 1)
    # The railing: handrail, mid rail, base rail and posts on each face.
    rh = K["railH"]
    for k in range(8):
        az = kk.f_az(k)
        hw = kk.half_w(K["railR"]) - 0.06
        with p.frame(kk.at_az(az, kk.apo(K["railR"]), 0.0), kk.out_q(az)):
            p.rbox(-hw - 0.08, rh - 0.035, -0.045, hw + 0.08, rh + 0.025, 0.045, 0.016, 2)
            p.rbox(-hw, rh - 0.1, -0.02, hw, rh - 0.065, 0.02, 0.008, 1)
            p.rbox(-hw, 0.06, -0.032, hw, 0.13, 0.032, 0.01, 1)
            reps = max(1, round(2 * hw / 0.82))
            for r2 in range(1, reps):
                x = -hw + 2 * hw * r2 / reps
                p.rbox(x - 0.024, 0.13, -0.024, x + 0.024, rh - 0.035, 0.024, 0.007, 1)
    # The columns.
    base = [(0.19, 0.0), (0.19, 0.07), (0.165, 0.09), (0.165, 0.15), (0.135, 0.18), (0.14, 0.22), (0.11, 0.27), (0.1, 0.33),
            (0.082, 0.4)]
    cap = [(0.07, 2.84), (0.09, 2.88), (0.09, 2.93), (0.075, 2.96), (0.085, 3.06), (0.11, 3.18), (0.14, 3.27), (0.175, 3.3),
           (0.175, 3.37), (0.155, 3.39), (0.155, K["colH"])]
    collar = [(0.074, 1.14), (0.09, 1.17), (0.09, 1.23), (0.074, 1.26)]
    for k in range(8):
        az = kk.v_az(k)
        p0 = kk.at_az(az, K["colR"], 0.0)
        with p.frame(p0, kk.qx(-math.pi / 2)):
            lathe_true(p, base, 24)
            lathe_true(p, cap, 24)
            lathe_true(p, collar, 24)

        def shaft(s, t, p0=p0):
            a = s * kk.TAU
            y = kk.lerp(0.4, 2.84, t)
            r = (0.074 - 0.006 * t) * (1 - 0.08 * max(0.0, math.cos(a * 16)) ** 2)
            return kk.vadd(p0, [r * math.cos(a), y, r * math.sin(a)]), (s * kk.TAU * 0.074 / IRON_TILE, t * 2.44 / IRON_TILE)
        p.surface(64, 2, shaft, flip=True)
        # The capital's eight curling leaves: thin cast sheets, seen from below and from the side, so two-sided.
        p.double = True
        for i in range(8):
            a0 = i * kk.TAU / 8 + kk.TAU / 16

            def leaf(s, t, a0=a0, p0=p0):
                a = a0 + (s - 0.5) * 0.6 * math.sin(math.pi * (0.12 + 0.8 * t))
                r = 0.08 + 0.085 * t + 0.05 * (max(0.0, t - 0.7) / 0.3) ** 2
                y = 2.96 + 0.3 * t - 0.06 * (max(0.0, t - 0.75) / 0.25) ** 2
                return kk.vadd(p0, [r * math.cos(a), y, r * math.sin(a)]), (s * 0.12, t * 0.32)
            p.surface(3, 5, leaf)
        p.double = False
        # The scrolled arm and the lamp's cup.
        p.tube(kk.spline([kk.at_az(az, K["colR"] + 0.06, 2.7), kk.at_az(az, K["colR"] + 0.17, 2.74),
                          kk.at_az(az, K["colR"] + 0.25, 2.84), kk.at_az(az, K["colR"] + 0.27, 2.96)], 5), 0.02, 6)
        with p.frame(kk.at_az(az, K["colR"] + 0.27, 2.94), kk.qx(-math.pi / 2)):
            lathe_true(p, [(0.0, 0.0), (0.06, 0.02), (0.07, 0.06), (0.05, 0.075)], 14)
    # The eave beam over the columns.
    hw = kk.half_w(K["colR"])
    for k in range(8):
        az = kk.f_az(k)
        with p.frame(kk.at_az(az, kk.apo(K["colR"]), 0.0), kk.out_q(az)):
            p.rbox(-hw - 0.05, K["colH"], -0.09, hw + 0.05, K["colH"] + 0.19, 0.09, 0.012, 1)
    return p


def lattice(K):
    p = kk.KPart("Lattice", double=True)
    rh = K["railH"]
    with p.slot(kk.LATTICE_RAILING):
        for k in range(8):
            az = kk.f_az(k)
            hw = kk.half_w(K["railR"]) - 0.06
            reps = max(1, round(2 * hw / 0.82))
            with p.frame(kk.at_az(az, kk.apo(K["railR"]), 0.0), kk.out_q(az)):
                for z in (-0.012, 0.012):
                    p.quad_out([[-hw, 0.13, z], [hw, 0.13, z], [hw, rh - 0.065, z], [-hw, rh - 0.065, z]],
                               [(0, 1), (reps, 1), (reps, 0), (0, 0)], [0, 0, 1])
    return p


def lace(K):
    p = kk.KPart("Lace", double=True)
    a0, a1 = kk.LACE_ARCH_ROWS
    hw = kk.half_w(K["colR"])
    with p.slot(kk.LACE_ARCH), p.using(lambda u, v: (u, a0 + (a1 - a0) * v)):
        for k in range(8):
            az = kk.f_az(k)
            with p.frame(kk.at_az(az, kk.apo(K["colR"]), 0.0), kk.out_q(az)):
                y0, y1, z = K["colH"] - ARCH_H, K["colH"], -0.01
                p.quad_out([[-hw + 0.07, y0, z], [hw - 0.07, y0, z], [hw - 0.07, y1, z], [-hw + 0.07, y1, z]],
                           [(0, 1), (1, 1), (1, 0), (0, 0)], [0, 0, 1])
    v0, v1 = kk.LACE_VALANCE_ROWS
    scallop = (66.0 + 118.0) / 224.0            # valanceTex's v1: the scallops' lowest point
    with p.slot(kk.LACE_VALANCE), p.using(lambda u, v: (u / 2.0, v0 + (v1 - v0) * v)):
        for k in range(8):
            A, B = kk.at_az(kk.v_az(k - 1), K["roofR"], 0.0), kk.at_az(kk.v_az(k), K["roofR"], 0.0)
            reps = round(math.hypot(B[0] - A[0], B[2] - A[2]) / 0.6)
            out = [math.sin(kk.f_az(k)), 0.0, -math.cos(kk.f_az(k))]
            yb, yt = K["eaveY"] - K["valance"], K["eaveY"] + 0.02
            p.quad_out([[A[0], yb, A[2]], [B[0], yb, B[2]], [B[0], yt, B[2]], [A[0], yt, A[2]]],
                       [(0, scallop), (reps, scallop), (reps, 0), (0, 0)], out)
    return p


def leds(K):
    s0, s1, _, _ = kk.LEDS["strip"]
    p = kk.KPart("Leds", uv=lambda u, v: (u, s0 + (s1 - s0) * v))
    with p.slot(kk.FLOW_COLUMNS):
        for k in range(8):
            p.vstrip(kk.v_az(k), K["colR"] - 0.084, 0.42, 2.82, 0.03, K["colR"] + 0.42)
    return p


def globes(K):
    p = kk.KPart("Globes", uv=kk.lens_uv())
    with p.slot(kk.LAMP_STEADY):
        for k in range(8):
            p.sphere(kk.at_az(kk.v_az(k), K["colR"] + 0.27, 3.1), 0.13, 16, 10)
    return p


def halos(K):
    p = kk.KPart("Halos", glow=True)
    p.slots = tuple(kk.lin("#ffd9a0"))
    for k in range(8):
        az = kk.v_az(k)
        with p.frame(kk.at_az(az, K["colR"] + 0.2, 3.1), kk.in_q(az)):
            p.face([[-0.5, -0.5, 0], [0.5, -0.5, 0], [0.5, 0.5, 0], [-0.5, 0.5, 0]], [(0, 1), (1, 1), (1, 0), (0, 0)])
    return p


# ---------------------------------------------------------------- maps


def lin_hex(colour):
    return np.array(kk.lin(colour))


def tile_maps(ctx):
    """cementTiles at twice the standalone's canvas (1024 over 0.8 m: 0.78 mm a texel), groutNormal's sunk joints, and
    the texture-quality pass: each tile its own tint and a slight tilt, the pigment worn pale where feet go, the grout
    dirty, scuffs, and a wet sheen in patches (the fiesta night after rain)."""
    n = 1024
    s = n / 4
    texel = 800.0 / n
    cv = kk.Canvas(n, n, "#cdbfa2")

    def dia(x, y, a, b, colour):
        cv.fill_poly([(x - a, y), (x, y - b), (x + a, y), (x, y + b)], colour)

    for i in range(4):
        for j in range(4):
            x, y = i * s, j * s
            dia(x + s / 2, y + s / 2, s * 0.4, s * 0.4, "#6c3426")
            dia(x + s / 2, y + s / 2, s * 0.27, s * 0.27, "#1d1a17")
            dia(x + s / 2, y + s / 2, s * 0.17, s * 0.17, "#c58a2e")
            dia(x + s / 2, y + s / 2, s * 0.07, s * 0.07, "#1d1a17")
            cv.stroke([(x + 10, y + 10), (x + s - 10, y + 10), (x + s - 10, y + s - 10), (x + 10, y + s - 10)], 5, "#b39f7d",
                      closed=True)
    for i in range(5):
        for j in range(5):
            dia(i * s, j * s, s * 0.14, s * 0.14, "#2b5a44")
    grout = kk.Canvas(n, n)
    for k in range(5):
        for c in (cv, grout):
            c.stroke([(k * s, -4), (k * s, n + 4)], 6, "#5e564a" if c is cv else "#ffffff")
            c.stroke([(-4, k * s), (n + 4, k * s)], 6, "#5e564a" if c is cv else "#ffffff")
    joint = grout.coverage()
    albedo = cv.linear()

    rng = np.random.default_rng(SEED + 1)
    X, Y = np.meshgrid(np.arange(n), np.arange(n))
    ids = (np.minimum(Y // int(s), 3) * 4 + np.minimum(X // int(s), 3)).astype(np.int64)
    tint = selva.ids_random(ids, rng, 16)
    tilt_x, tilt_y = selva.ids_random(ids, rng, 16) - 0.5, selva.ids_random(ids, rng, 16) - 0.5
    wear = kk.noise((n, n), SEED + 2, beta=3.2, low_cut=2.0)
    grain = selva.blur(kk.noise((n, n), SEED + 3, beta=2.4, low_cut=12.0), 1.2)
    wet = selva.smoothstep(0.55, 0.62, kk.noise((n, n), SEED + 4, beta=3.4, low_cut=2.0))
    scuffs = selva.scratches((n, n), (800.0, 800.0), rng, 140, (15.0, 90.0), half_mm=1.0, value=(0.2, 0.7))
    worn = selva.smoothstep(0.5, 0.75, wear)

    joint_soft = selva.blur(joint, 1.5)
    face = 1.0 - joint_soft
    albedo = albedo * (0.94 + 0.12 * tint)[..., None]
    albedo = albedo * (1.0 - 0.18 * worn[..., None]) + 0.18 * worn[..., None] * np.array([0.52, 0.47, 0.39])
    albedo = albedo * (1.0 + 0.12 * scuffs[..., None])
    albedo = albedo * (1.0 - 0.35 * joint_soft[..., None] * (0.6 + 0.4 * grain[..., None]))
    albedo = albedo * (1.0 - 0.12 * wet[..., None])
    height = (face * (0.6 + 0.25 * (tilt_x * (X % s - s / 2) + tilt_y * (Y % s - s / 2)) / s) - 1.2 * joint_soft
              + 0.05 * (grain - 0.5) - 0.04 * scuffs)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.55)
    roughness = np.clip(0.48 + 0.12 * worn + 0.08 * (grain - 0.5) + 0.35 * joint_soft - 0.32 * wet * face, 0.06, 1.0)
    kk.save_set(ctx, "KioscoTiles", albedo, height, occlusion, roughness, texel_mm=(texel, texel))


def iron_maps(ctx):
    """Green paint over sand-cast iron, true scale (about 1 mm a texel): the casting's pitting under the paint, the paint
    chipped to bare iron in smooth flakes (beta 3.2) with rust in the chips and in the deeper pits, and rust streaks
    running down from the chips; a faint unevenness in the paint's tone."""
    n = 1024
    texel = IRON_TILE * 1000.0 / n
    paint = lin_hex("#1f4634")
    bare = lin_hex("#2b2a28")
    rust = lin_hex("#5a2e18")
    casting = selva.blur(kk.noise((n, n), SEED + 11, beta=2.6, low_cut=6.0), 1.2)
    f1, _, _ = selva.cells((n, n), (40, 40), np.random.default_rng(SEED + 12))
    pits = selva.smoothstep(0.16, 0.05, f1) * selva.smoothstep(0.45, 0.6, kk.noise((n, n), SEED + 13, beta=3.0, low_cut=3.0))
    chips = kk.paint_chips((n, n), SEED + 14, coverage=0.05)
    rusty = chips * selva.smoothstep(0.4, 0.6, kk.noise((n, n), SEED + 15, beta=3.0, low_cut=4.0))
    # Rust weeps down from the rusty chips only (box-mapped faces have v up the world, so gravity is toward row 0),
    # softened across so no streak is finer than a few texels.
    streaks = selva.blur(selva.run_down(rusty, 90.0, down=-1), (3.0, 1.0)) * (1.0 - chips) * 0.7
    tone = kk.noise((n, n), SEED + 16, beta=3.5, low_cut=2.0)

    albedo = paint[None, None, :] * (0.92 + 0.16 * (tone - 0.5))[..., None] * np.ones((n, n, 1))
    albedo = albedo * (1.0 - 0.35 * streaks[..., None]) + 0.35 * streaks[..., None] * rust
    albedo = albedo * (1.0 - chips[..., None]) + chips[..., None] * (bare * (1.0 - rusty[..., None]) + rust * rusty[..., None])
    albedo = albedo * (1.0 - 0.5 * pits[..., None]) + 0.5 * pits[..., None] * rust
    height = 0.15 * (1.0 - chips) - 0.3 * pits + 0.05 * (casting - 0.5)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5)
    roughness = np.clip(0.45 + 0.06 * (tone - 0.5) + 0.12 * chips + 0.3 * rusty + 0.25 * pits, 0.05, 1.0)
    metallic = np.clip(0.4 * (1.0 - chips) + 0.85 * chips * (1.0 - rusty) + 0.1 * rusty, 0.0, 1.0)
    kk.save_set(ctx, "KioscoIron", albedo, height, occlusion, roughness, metallic=metallic, texel_mm=(texel, texel))


def lattice_draw(p, full):
    """plaza.js's ironLattice draw(): the PEJEL lattice in one repeat (u across, v up)."""
    p.line([(-1.1, -0.94), (1.1, -0.94)])
    p.line([(-1.1, 0.94), (1.1, 0.94)])
    if full:
        p.rhombus(0, 0, 1.0, 0.94)
        for s in (-1, 1):
            for t in (-1, 1):
                p.spiral(s * 0.64, t * 0.6, 0.25, 1.15, s * t)
    p.rhombus(0, 0, 0.6, 0.56)
    p.rhombus(0, 0, 0.2, 0.19)
    p.line([(-1, 0), (-0.6, 0)])
    p.line([(0.6, 0), (1, 0)])
    p.line([(0, 0.56), (0, 0.94)])
    p.line([(0, -0.56), (0, -0.94)])


def lattice_maps(ctx):
    """ironLattice at 512²: the bars (alpha, rounded in the normal map) and the inner rhombi's glowing lines."""
    n = 512
    texel = 890.0 / n
    bars = kk.Canvas(n, n, "#000000", alpha=0.0)
    lattice_draw(kk.Pen(bars, n / 2, n / 2, n / 2, half=0.045), True)
    glow = kk.Canvas(n, n)
    lattice_draw(kk.Pen(glow, n / 2, n / 2, n / 2, half=0.013), False)
    cover = bars.a
    tone = kk.noise((n, n), SEED + 21, beta=3.4, low_cut=2.0)
    chips = kk.paint_chips((n, n), SEED + 22, coverage=0.04)
    albedo = lin_hex("#1f4634") * (0.92 + 0.16 * (tone - 0.5))[..., None] * np.ones((n, n, 1))
    albedo = albedo * (1.0 - chips[..., None]) + chips[..., None] * lin_hex("#2b2a28")
    height = 6.0 * selva.blur(cover, 3.0)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.4)
    roughness = np.clip(0.45 + 0.15 * chips, 0.05, 1.0)
    kk.save_set(ctx, "KioscoLattice", albedo, height, occlusion, roughness, metallic=np.clip(0.45 + 0.4 * chips, 0, 1),
                emissive=glow.coverage() * np.clip(cover * 1.5, 0, 1), texel_mm=(texel, texel), alpha=cover)


def lace_maps(ctx):
    """archTex (top 224 rows) and valanceTex twice (rows 256–480): cut steel (alpha) and its glowing lines."""
    W, H = 1024, 512
    cut = kk.Canvas(W, H, "#000000", alpha=0.0)
    glow = kk.Canvas(W, H)
    white = "#ffffff"
    # -- the arch (plaza.js archTex, W 1024 × H 224 at the top)
    AH = 224.0

    def va(u):
        return 1 - 0.72 * math.sqrt(max(0.0, 1 - (2 * u - 1) ** 2))

    def curve(c, off, lw):
        c.stroke([(i / 160 * W, (va(i / 160) - off) * AH) for i in range(161)], lw, white)

    def spiral(cx, cy, r, turns, d, lw):
        m = round(40 * turns)
        pts = []
        for k in range(m + 1):
            t = k / m
            a = d * kk.TAU * turns * t
            rr = r * (1 - 0.8 * t)
            pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
        cut.stroke(pts, lw, white)

    def dia(x, y, a, b, lw):
        cut.stroke([(x - a, y), (x, y - b), (x + a, y), (x, y + b), (x - a, y)], lw, white)

    cut.fill_rect(0, 0, W, 0.07 * AH, white)
    cut.fill_rect(0, 0, 0.02 * W, AH, white)
    cut.fill_rect(W - 0.02 * W, 0, 0.02 * W, AH, white)
    curve(cut, 0, 13)
    curve(cut, 0.13, 7)
    for i in range(1, 26):
        u = i / 26
        dia(u * W, (va(u) - 0.065) * AH, 8, 8, 3)
    for sd in (-1, 1):
        def X(u, sd=sd):
            return (u if sd < 0 else 1 - u) * W
        spiral(X(0.11), 0.26 * AH, 0.15 * AH, 1.35, sd, 6)
        spiral(X(0.28), 0.145 * AH, 0.07 * AH, 1.2, -sd, 5)
        spiral(X(0.045), 0.45 * AH, 0.085 * AH, 1.15, -sd, 4)
        cut.stroke(kk.quad_points((X(0.03), 0.07 * AH), (X(0.06), 0.2 * AH), (X(0.11), 0.11 * AH)), 5, white)
        cut.stroke(kk.quad_points((X(0.2), 0.07 * AH), (X(0.22), 0.2 * AH), (X(0.28), 0.215 * AH)), 5, white)
        cut.stroke(kk.quad_points((X(0.36), 0.07 * AH), (X(0.4), 0.16 * AH), (X(0.44), 0.13 * AH)), 5, white)
    dia(W / 2, 0.15 * AH, 0.055 * W, 0.1 * AH, 6)
    dia(W / 2, 0.15 * AH, 0.028 * W, 0.05 * AH, 4)
    cut.stroke([(W / 2, va(0.5) * AH), (W / 2, (va(0.5) + 0.05) * AH)], 4, white)
    dia(W / 2, (va(0.5) + 0.12) * AH, 0.012 * W, 0.07 * AH, 4)
    curve(glow, 0, 5)
    curve(glow, 0.13, 3)
    # -- the valance (plaza.js valanceTex, 512 × 224, twice from row 256)
    band, R, y0 = 66.0, 118.0, 256.0
    for x0 in (0.0, 512.0):
        cut.fill_rect(x0, y0, 512, band, white)
        for x in (128.0, 384.0):
            cut.paint(cut.poly(kk.arc_points(x0 + x, y0 + band, R, 0.0, math.pi, 48)), white)
        for x in (128.0, 384.0):
            cx = x0 + x
            cut.cut(cut.poly([(cx, y0 + band + 22), (cx + 30, y0 + band + 58), (cx, y0 + band + 94), (cx - 30, y0 + band + 58)]))
            for s in (-1, 1):
                cut.cut(cut.circle(cx + s * 62, y0 + band + 28, 9))
        for i in range(16):
            cut.cut(cut.circle(x0 + 16 + i * 32, y0 + band * 0.5, 6))
        for x in (128.0, 384.0):
            glow.stroke(kk.arc_points(x0 + x, y0 + band, R - 9, 0.04, math.pi - 0.04, 48), 8, white)
        glow.fill_rect(x0, y0 + band - 5, 512, 5, white)
    cover = cut.a
    texel = 3.6
    tone = kk.noise((H, W), SEED + 31, beta=3.4, low_cut=2.0)
    albedo = lin_hex("#1f4634") * (0.92 + 0.16 * (tone - 0.5))[..., None] * np.ones((H, W, 1))
    height = 4.0 * selva.blur(cover, 2.0)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.4)
    kk.save_set(ctx, "KioscoLace", albedo, height, occlusion, 0.45, metallic=0.5, emissive=glow.coverage() * np.clip(cover * 1.5, 0, 1),
                texel_mm=(texel, texel), alpha=cover)


def brocade_maps(ctx):
    """The PEJEL frieze tile (the marimba's, _brocade.draw) across the top band, glowing in the weavers' colours on dark
    stone; the kiosk's rhombic medallion (plaza.js medallionTex) in its region, its lines white."""
    n = 1024
    f0, f1 = kk.BROCADE_FRIEZE
    fh = int(round(f1 * n))
    glow_f, cover_f = brocade.draw(n, fh)
    glow_f, cover_f = glow_f[::-1], cover_f[::-1]          # row 0 at the bottom -> canvas rows
    emissive = np.zeros((n, n, 3))
    cover = np.zeros((n, n))
    emissive[:fh] = glow_f
    cover[:fh] = cover_f
    u0, v0, u1, v1 = kk.BROCADE_MEDALLION
    mx, my, mw, mh = int(u0 * n), int(round(v0 * n)), int((u1 - u0) * n), int(round((v1 - v0) * n))
    med = kk.Canvas(mw, mh)
    p = kk.Pen(med, mw / 2, mh / 2, 118 * mw / 256, half=0.028)
    p.rhombus(0, 0, 0.98, 1.5)
    p.rhombus(0, 0, 0.74, 1.13)
    p.rhombus(0, 0, 0.26, 0.4)
    p.line([(0, 0.4), (0, 1.13)])
    p.line([(0, -0.4), (0, -1.13)])
    for s in (-1, 1):
        for t in (-1, 1):
            p.spiral(s * 0.3, t * 0.55, 0.2, 1.2, s * t)
    mc = med.coverage()
    emissive[my:my + mh, mx:mx + mw] = mc[..., None]
    cover[my:my + mh, mx:mx + mw] = mc
    grain = kk.noise((n, n), SEED + 41, beta=1.0, low_cut=40.0)
    albedo = (np.full((n, n, 3), 0.02) * (0.8 + 0.4 * grain[..., None]) * (1.0 - cover[..., None])
              + cover[..., None] * (0.04 + emissive * 0.25))
    height = -0.4 * selva.blur(cover, 0.8) + 0.06 * grain
    texel = 0.8
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5)
    roughness = np.clip(0.4 - 0.1 * cover + 0.08 * (grain - 0.5), 0.05, 1.0)
    kk.save_set(ctx, "KioscoBrocade", albedo, height, occlusion, roughness, emissive=emissive, texel_mm=(texel, texel))


def led_maps(ctx):
    """The emissive bands (kk.LEDS), white so their rows colour them: an LED strip (a diffused line with a hotspot every
    6 cm at u = 1 m a repeat), a neon tube's core, frosted lens glass (bright, then dim for the candles' wax), a window's
    six warm panes behind glazing bars, and the vane's N S E O in neon letters."""
    n = 512
    emissive = np.zeros((n, n))
    albedo = np.zeros((n, n, 3))
    rough = np.full((n, n), 0.4)
    X = (np.arange(n) + 0.5) / n

    def rows(name):
        v0, v1, _, _ = kk.LEDS[name]
        return int(round(v0 * n)), int(round(v1 * n))

    # The strip: an aluminium channel, a milky diffuser, the LEDs' hotspots (16 a metre: 32 px apart).
    j0, j1 = rows("strip")
    t = (np.arange(j1 - j0) + 0.5) / (j1 - j0)
    across = np.clip(1.0 - np.abs(t - 0.5) / 0.32, 0.0, 1.0) ** 0.6
    along = 0.8 + 0.2 * np.cos(kk.TAU * X * 16) ** 2
    emissive[j0:j1] = across[:, None] * along[None, :]
    albedo[j0:j1] = (0.06 + 0.7 * across[:, None, None]) * np.ones((1, n, 3))
    rough[j0:j1] = 0.35
    # The neon: a glowing core in a glass tube.
    j0, j1 = rows("neon")
    t = (np.arange(j1 - j0) + 0.5) / (j1 - j0)
    core = np.exp(-((t - 0.5) / 0.18) ** 2)
    emissive[j0:j1] = core[:, None] * np.ones((1, n))
    albedo[j0:j1] = (0.1 + 0.6 * core[:, None, None]) * np.ones((1, n, 3))
    rough[j0:j1] = 0.15
    # The lens: frosted glass, bright (u < 0.5) and dim (u > 0.5), a faint mottle.
    j0, j1 = rows("lens")
    mottle = kk.noise((j1 - j0, n), SEED + 51, beta=3.2, low_cut=2.0)
    level = np.where(X < 0.5, 1.0, 0.18)
    emissive[j0:j1] = (0.9 + 0.2 * (mottle - 0.5)) * level[None, :]
    albedo[j0:j1] = np.array([0.85, 0.82, 0.76]) * np.ones((j1 - j0, n, 1))
    rough[j0:j1] = 0.25
    # The window: warm panes behind a frame and glazing bars (2 across, 3 up), curtains' folds.
    j0, j1 = rows("window")
    win = kk.Canvas(n, j1 - j0, "#ffffff")
    hgt = j1 - j0
    win.stroke([(0, 0), (n, 0), (n, hgt), (0, hgt)], 22, "#000000", closed=True)
    win.fill_rect(n / 2 - 5, 0, 10, hgt, "#000000")
    for k in (1, 2):
        win.fill_rect(0, k * hgt / 3 - 4, n, 8, "#000000")
    folds = 0.82 + 0.18 * np.cos(kk.TAU * X * 9)[None, :] * np.ones((hgt, 1))
    emissive[j0:j1] = win.coverage() * folds
    albedo[j0:j1] = np.array([0.07, 0.05, 0.035]) * np.ones((hgt, n, 1)) + 0.1 * win.coverage()[..., None]
    rough[j0:j1] = 0.2
    # The letters: N S E O in neon on a dark plate.
    j0, j1 = rows("letters")
    letters = kk.Canvas(n, j1 - j0)
    for k, ch in enumerate("NSEO"):
        kk.neon_text(letters, ch, k * n / 4 + 8, 4, (k + 1) * n / 4 - 8, j1 - j0 - 4, width_frac=0.14)
    emissive[j0:j1] = letters.coverage()
    albedo[j0:j1] = 0.03 + 0.2 * letters.coverage()[..., None]
    rough[j0:j1] = 0.5
    height = 0.3 * selva.blur(emissive, 1.0)
    texel = 1.0
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.3)
    kk.save_set(ctx, "KioscoLeds", albedo, height, occlusion, rough, emissive=emissive, texel_mm=(texel, texel))
