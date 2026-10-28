"""Tumba de Pakal's sky (PRD GM-30, Phase 15): the night over the Temple of the Inscriptions at the top of the stairway,
after the standalone's: a deep blue gradient, 260 stars and the moon's glow; and the moon's shaft of light down the
steps.

Texture set: PakalSky (512 × 256, canvas rows; its emissive map is the sky itself).
Modules: Sky (AR_PakalSky: steady, not fogged, not lightmapped), MoonShaft (NM_Glow, not lightmapped)."""

import math

import numpy as np

import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5109
BUDGETS = {"Sky": 2, "MoonShaft": 2}


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    sky_maps(ctx)
    C, ST = L["crypt"], L["stair"]
    rise = (ST["z1"] - ST["z0"]) / ST["steps"] * math.tan(math.radians(31.5))
    top_y = C["floor"] + rise * ST["steps"]
    landing = ST["z1"] + ST["landing"]
    sh, hr = ST["width"] * 0.5, ST["headroom"]
    sky = pk.Part("Sky")
    sky.face([[-sh, top_y + hr + 0.8, landing], [sh, top_y + hr + 0.8, landing], [sh, top_y, landing], [-sh, top_y, landing]],
             [(1, 0), (0, 0), (0, 1), (1, 1)], facing=[0, 0, -1])
    shaft = pk.Part("MoonShaft", glow=True)
    shaft.face([[-1.1, top_y + 2.8, landing - 0.2], [1.1, top_y + 2.8, landing - 0.2], [1.3, C["floor"] + 1.0, ST["z0"] + 2.0],
                [-1.3, C["floor"] + 1.0, ST["z0"] + 2.0]], [(0, 0), (1, 0), (1, 1), (0, 1)])
    entries = [pk.export(ctx, sky, "Sky", BUDGETS["Sky"], lightmapped=False),
               pk.export(ctx, shaft, "MoonShaft", BUDGETS["MoonShaft"], lightmapped=False)]
    selva.write_sidecar(ctx, "PakalSky", entries)


def sky_maps(ctx):
    w, h = 512, 256
    rng = np.random.default_rng(9)
    t = (np.arange(h) + 0.5)[:, None] / h * np.ones((1, w))
    top, bottom = np.array(pk.lin("#071022")), np.array(pk.lin("#1a2a3a"))
    sky = top * (1.0 - t[..., None]) + bottom * t[..., None]
    for _ in range(260):
        b = rng.random() ** 3
        x, y = int(rng.random() * w), int(rng.random() * 220)
        size = 2 if b > 0.6 else 1
        sky[y:y + size, x:x + size] = np.maximum(sky[y:y + size, x:x + size], (0.3 + 0.7 * b) ** 2.2)
    yy, xx = np.mgrid[0:h, 0:w] + 0.5
    r = np.hypot(xx - 380, yy - 60) / 60.0
    glow = np.interp(r, [0.0, 0.15, 1.0], [0.9, 0.35, 0.0])
    sky = sky + glow[..., None] * np.array(pk.lin("#e6f0ff"))
    pk.save_set(ctx, "PakalSky", np.zeros((h, w, 3)), np.zeros((h, w)), np.ones((h, w)), np.ones((h, w)), emissive=sky,
                wrap=False)
