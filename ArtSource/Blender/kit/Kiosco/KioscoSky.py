"""Kiosco de Jovel's sky (PRD GM-35; the Kiosco feature, part 2), after the standalone's "night over Jovel": a highland
night in añil, darkest overhead, with a warm band of the town's glow along the horizon, 2200 stars in the upper sky (the
brightest a little larger), the haze of the valley's lights low in the sky, and the moon to the front-right.

Texture set: KioscoSky. The sky itself is its _Sky map (2048 × 1024, sRGB, so the dark gradient keeps its precision;
KioscoWorldBuilder puts it in AR_KioscoSky's emission slot), v 0 at the nadir as plaza.js's sky canvas (its row 0); the
Albedo, Normal, ORM and Emissive maps are small placeholders the material's build requires.
Module: Sky (AR_KioscoSky: steady, not fogged, not lightmapped), a sphere of radius 800 m facing inward."""

import math

import numpy as np

import _kiosco as kk
import nm_blender as nm

SEED = 6109
BUDGETS = {"Sky": 1100}
RADIUS = 800.0


def build(ctx):
    nm.reset_scene(SEED)
    sky_maps(ctx)
    sky = kk.KPart("Sky")

    def f(s, t):
        az, el = kk.TAU * s, -math.pi / 2.0 + math.pi * t
        p = [RADIUS * math.cos(el) * math.cos(az), RADIUS * math.sin(el), RADIUS * math.cos(el) * math.sin(az)]
        return p, (s, t)

    sky.surface(32, 16, f)  # (d/ds × d/dt) points inward: the sky faces the player
    kk.write_sidecar(ctx, [kk.export(ctx, sky, "Sky", BUDGETS["Sky"], lightmapped=False)], "KioscoSky")


def srgb(r, g, b):
    return kk.srgb_to_linear(np.array([r, g, b]) / 255.0)


def sky_maps(ctx):
    """plaza.js's sky canvas, composited in linear light."""
    w, h = 2048, 1024
    t = (np.arange(h) + 0.5) / h
    stops = [(0.0, kk.hex_srgb("#03040a")), (0.47, kk.hex_srgb("#0a0c1c")), (0.5, kk.hex_srgb("#4a2c34")),
             (0.53, kk.hex_srgb("#22244a")), (0.68, kk.hex_srgb("#0f1438")), (1.0, kk.hex_srgb("#03050f"))]
    sky = kk.srgb_to_linear(np.repeat(kk.linear_ramp(t, stops)[:, None, :], w, axis=1))
    r = kk.rng(1897)
    for _ in range(2200):
        b = r() ** 3
        y = int(560 + r() ** 0.7 * 464)
        colour = srgb(255, 235 + 20 * r(), 215 + 40 * r())
        a = 0.25 + 0.75 * b
        x = int(r() * w)
        size = 2 if b > 0.55 else 1
        window = sky[y:y + size, x:x + size]
        window[:] = window * (1.0 - a) + colour * a
    haze = srgb(120, 90, 110)
    for _ in range(26):
        x, y, rad = r() * w, 540 + r() * 90, 120 + r() * 300
        j0, j1 = max(0, int(y - rad)), min(h, int(y + rad) + 1)
        k = kk.radial(w, j1 - j0, x, y - j0, 4, rad, [(0.0, 0.18), (1.0, 0.0)])
        # The town's haze wraps round the horizon (the sky's u goes round once).
        k = np.maximum(k, np.maximum(kk.radial(w, j1 - j0, x - w, y - j0, 4, rad, [(0.0, 0.18), (1.0, 0.0)]),
                                     kk.radial(w, j1 - j0, x + w, y - j0, 4, rad, [(0.0, 0.18), (1.0, 0.0)])))
        sky[j0:j1] = sky[j0:j1] * (1.0 - k[..., None]) + haze * k[..., None]
    moon = kk.radial(w, h, 1260, 790, 2, 120, [(0.0, 1.0), (0.1, 0.9), (0.16, 0.25), (1.0, 0.0)])
    tone = kk.radial(w, h, 1260, 790, 2, 120, [(0.0, srgb(240, 244, 255)), (0.1, srgb(225, 232, 255)),
                                               (0.16, srgb(160, 180, 240)), (1.0, srgb(160, 180, 240))])
    sky = sky * (1.0 - moon[..., None]) + tone * moon[..., None]
    kk.save_canvas(ctx, "KioscoSky", "Sky", sky)
    kk.save_set(ctx, "KioscoSky", np.zeros((8, 8, 3)), np.zeros((8, 8)), np.ones((8, 8)), np.ones((8, 8)))
