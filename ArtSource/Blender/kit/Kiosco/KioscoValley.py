"""Kiosco de Jovel's valley (PRD GM-35; the Kiosco feature, part 2), after the standalone's "the valley": the Jovel
valley's ridges in two rings (r 300 and 480), the town's lights scattered up the near ridge's foot; El Cerrito (left)
and Guadalupe (right) on their hills, their churches facing the plaza with their long stairways lit; three radio masts
on the far ridge with red beacons; and the valley floor under it all, 0.4 m below the plaza.

Texture set: KioscoHills (1024 × 512): the top half (v 0–0.5) is the near ridge's sheet, tiling in u (14 repeats
round the valley): a dark mountainside with plaza.js's hillsTex town lights (warm and a few cold, soft 3 px dots, more
toward the foot) in the emissive map; the bottom half (v 0.5–1) is plain dark ground for the far ridge, the hills' lower
slopes and the valley floor. (The spec's u split can't tile round the ridge, so the halves are stacked in v.)
Modules: Hills (AR_KioscoHills, slot LIGHTS: the ridges, the two hills, the valley floor; not lightmapped: they lie
beyond the baked lights), Churches (AR_KioscoPlaster: the hill churches), Masts (AR_KioscoTrim, steel band), Lights
(AR_KioscoLights, NM_Glow: the churches' and stairways' lights and the beacons, tetrahedra)."""

import math

import numpy as np

import _kiosco as kk
import nm_blender as nm

SEED = 6125
BUDGETS = {"Hills": 3000, "Churches": 100, "Masts": 100, "Lights": 1200}
W, H = 1024, 512


def lit_uv(u, v):
    """The near ridge's sheet: v 0..1 into the top half."""
    return u, 0.5 * min(1.0, max(0.0, v)) * 0.996 + 0.001


def dark_uv(u, v):
    """The plain dark ground: v into the bottom half."""
    return u, 0.55 + 0.4 * min(1.0, max(0.0, v))


def build(ctx):
    nm.reset_scene(SEED)
    hills_maps(ctx)
    L = kk.L_()
    PL = kk.PL()

    hills = kk.KPart("Hills")
    hills.slots = kk.HILL_LIGHTS   # the map lights only the town's dots

    def ridge(R, h0, h1, seed, near):
        r = kk.rng(seed)
        ph = [r() * kk.TAU, r() * kk.TAU, r() * kk.TAU]

        def f(s, t):
            a = s * kk.TAU
            h = h0 + (h1 - h0) * (0.5 + 0.25 * math.sin(a * 3 + ph[0]) + 0.15 * math.sin(a * 7 + ph[1]) + 0.1 * math.sin(a * 17 + ph[2]))
            rad = R + t * 60
            return [math.sin(a) * rad, PL - 2 + t * (h + 2), -math.cos(a) * rad], (s * 14, 1 - t if near else t)
        with hills.using(lit_uv if near else dark_uv):
            hills.surface(256, 1, f)   # (d/ds × d/dt) faces the plaza and up

    ridge(L["mountains"]["near"], 22, 70, 5, True)
    ridge(L["mountains"]["far"], 70, 150, 9, False)

    churches = kk.KPart("Churches", tile=2.0)
    masts = kk.KPart("Masts")
    lights = kk.KPart("Lights", glow=True)
    warm = tuple(c * 0.9 for c in kk.palette("warm"))
    for x, z, height in (L["cerrito"], L["guadalupe"]):
        c = [x, PL + height, z]
        face = kk.yaw_to(-x, -z)
        with hills.frame([x, PL - 2, z], kk.qx(-math.pi / 2)), hills.using(lit_uv):
            hills.lathe([(70, 0), (45, height * 0.55), (16, height * 0.95), (0, height + 2)], 24)
        with churches.frame(c, kk.qy(face)):
            churches.box(-3, 0, -6, 3, 7, 6)
            churches.box(-1.4, 7, 3.6, 1.4, 13, 6.4)
        lights.slots = warm
        for k in range(6):
            kk.tetra(lights, kk.vadd(c, kk.rot_y([((k % 3) - 1) * 1.6, 3 + (2.4 if k > 2 else 0), 6.05], face)), 0.35)
        for k in range(40):
            t = k / 40
            kk.tetra(lights, kk.vadd([x, PL - 2, z], kk.rot_y([((k % 2) - 0.5) * 2.2, t * (height + 1.5), 48 - t * 42], face)), 0.42)

    lights.slots = tuple(kk.lin("#FF2020"))
    for a in (-1.9, 0.6, 2.4):
        R2 = L["mountains"]["far"] + 30
        p = [math.sin(a) * R2, PL + 120 + 25 * math.sin(a * 3), -math.cos(a) * R2]
        with masts.band("steel", kk.TRIM):
            masts.cyl(kk.vadd(p, [0, -10, 0]), kk.vadd(p, [0, 28, 0]), 0.6, 0.2, 4)
        kk.tetra(lights, kk.vadd(p, [0, 28.5, 0]), 1.6)
        kk.tetra(lights, kk.vadd(p, [0, 16, 0]), 1.1)

    # The valley floor, 0.4 m below the plaza, out to the ridges.
    with hills.using(lambda u, v: (0.5, 0.75)):
        hills.quad_out([[-900, PL - 0.4, -900], [900, PL - 0.4, -900], [900, PL - 0.4, 900], [-900, PL - 0.4, 900]],
                       [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 0])

    entries = [kk.export(ctx, hills, "Hills", BUDGETS["Hills"], lightmapped=False),
               kk.export(ctx, churches, "Churches", BUDGETS["Churches"]),
               kk.export(ctx, masts, "Masts", BUDGETS["Masts"]),
               kk.export(ctx, lights, "Lights", BUDGETS["Lights"], lightmapped=False)]
    kk.write_sidecar(ctx, entries, "KioscoHills")


def hills_maps(ctx):
    """plaza.js's hillsTex (520 lights, more toward the foot) in the top half, at 3 px soft dots so they don't shimmer;
    a dark mountainside of scrub and pine below them in both halves."""
    half = H // 2
    cv = kk.Canvas(W, half, "#000000")
    r = kk.rng(31)
    for _ in range(520):
        y = half - r() ** 1.8 * 170 * (half / 256.0)
        b = r()
        colour = np.array([255, 190, 110]) / 255.0 if b < 0.75 else np.array([230, 240, 255]) / 255.0
        a = 0.5 + 0.5 * r()
        x = r() * W
        for dx in (0.0, -W, W):
            cv.paint(cv.circle(x + dx, y, 1.6), colour, a)
    lights = np.zeros((H, W, 3))
    lights[:half] = cv.linear()
    scrub = kk.noise((H, W), SEED + 1, beta=3.0, low_cut=6.0)
    near, far = np.array(kk.lin("#0A1216")), np.array(kk.lin("#0B1520"))
    albedo = np.zeros((H, W, 3))
    albedo[:half] = near * (0.8 + 0.4 * scrub[:half, :, None])
    albedo[half:] = far * (0.8 + 0.4 * scrub[half:, :, None])
    texel = 135000.0 / W   # one near-ridge repeat is about 135 m round
    height = 4000.0 * (scrub - 0.5)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.3, wrap=(True, False))
    kk.save_set(ctx, "KioscoHills", albedo, height, occlusion, 0.95, emissive=lights, texel_mm=(texel, texel), wrap=(True, False))
