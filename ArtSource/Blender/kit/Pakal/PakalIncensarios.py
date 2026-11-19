"""Tumba de Pakal's incense burners (PRD GM-30, Phase 15): four Palenque incensarios at the plinth's corners, after the
standalone's: a tall clay stand with flanges down both sides (three bosses each) and three stacked masks on its front
(eyes, ear flares, nose and mouth), a bowl of glowing copal on top. Phase 16 adds the smoke.

Texture set: PakalClay (256 × 160, canvas rows: the standalone's painted clay, a wine band with cream diamonds between
dark lines, in rows 0–127; glowing copal embers in rows 128–159). The offering vessels (PakalRelics) share it.
Module: Incensarios (AR_PakalClay: the clay, and the embers on slot 1, low), lightmapped, in place."""

import math

import numpy as np

import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5114
BUDGET = 14000
CLAY_V = 128.0 / 160.0


def clay_uv(u, v):
    return u, CLAY_V * min(1.0, max(0.0, v % 1.0 if v > 1.0 or v < 0.0 else v))


def ember_uv(u, v):
    return u, CLAY_V + (1.0 - CLAY_V) * (0.2 + 0.6 * min(1.0, max(0.0, v)))


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    clay_maps(ctx)
    C, S = L["crypt"], L["sarcophagus"]
    p = pk.Part("Incensarios", tile=0.6, uv=clay_uv)
    for at in L["incensarios"]:
        yaw = 0.0 if at[2] > S["z"] else math.pi
        p.push([at[0], C["floor"], at[2]], pk.qy(yaw))
        incensario(p)
        p.pop()
    selva.write_sidecar(ctx, "PakalClay", [pk.export(ctx, p, "Incensarios", BUDGET)])


def incensario(p):
    p.push([0.0, 0.0, 0.0], pk.qx(-math.pi * 0.5))
    p.lathe([(0, 0), (0.24, 0), (0.25, 0.04), (0.2, 0.08), (0.17, 0.12), (0.17, 0.95), (0.2, 1.0), (0.26, 1.08), (0.27, 1.12),
             (0.23, 1.12), (0.2, 1.07), (0, 1.05)], 28)
    p.pop()
    for sx in (-1, 1):
        p.rbox(0.16 if sx > 0 else -0.25, 0.15, -0.1, 0.25 if sx > 0 else -0.16, 0.95, 0.1, 0.02, 1)
        for y in (0.3, 0.55, 0.8):
            p.sphere([sx * 0.27, y, 0.0], 0.035, 8, 6)
    for y in (0.3, 0.55, 0.8):
        p.rbox(-0.13, y + 0.05, 0.12, 0.13, y + 0.085, 0.2, 0.012, 1)
        for sx in (-1, 1):
            p.sphere([sx * 0.055, y + 0.015, 0.175], 0.026, 8, 6)
            p.push([sx * 0.14, y, 0.15], pk.qy(sx * 0.6)).ring(0.015, 0.045, 16).pop()
        p.rbox(-0.016, y - 0.045, 0.16, 0.016, y + 0.03, 0.2, 0.008, 1)
        p.rbox(-0.07, y - 0.09, 0.15, 0.07, y - 0.065, 0.19, 0.008, 1)
    previous = p.uv
    p.uv = ember_uv
    with p.slot(pk.SLOT1):
        p.push([0.0, 1.068, 0.0], pk.qx(-math.pi * 0.5)).ring(0.0, 0.2, 24).pop()
    p.uv = previous


CLAY_SCALE = 2   # the texture-quality pass paints crypt.js's 256 × 160 canvas at twice its size (the same layout)


def clay_maps(ctx):
    """crypt.js's painted clay (256 × 128: terracotta, a wine band at rows 70–92 between dark lines, cream diamonds),
    with a grain; below it the copal's embers. Painted at CLAY_SCALE × its size, the clay is porous and burnished in
    places, its paint chipped back to the terracotta at the high spots, a hairline crack or two, and soot from the copal
    blackens it toward the rim (row 0 is the foot, row 128 the rim: the lathe's v runs up its profile)."""
    s = CLAY_SCALE
    w, h, top = 256 * s, 160 * s, 128 * s
    albedo = np.zeros((h, w, 3))
    albedo[:top] = pk.lin("#9a5634")
    painted = np.zeros((h, w))
    painted[70 * s:92 * s] = 1.0
    albedo[70 * s:92 * s] = pk.lin("#6e1f14")
    for r0, r1 in ((66, 69), (93, 96)):
        albedo[r0 * s:r1 * s] = pk.lin("#1c0f0a")
        painted[r0 * s:r1 * s] = 1.0
    yy, xx = (np.mgrid[0:h, 0:w] + 0.5) / s
    for k in range(8):
        x = k * 32 + 16
        diamond = ((np.abs(xx - x) + np.abs(yy - 81)) < 8) & (yy < 128)
        albedo[diamond] = pk.lin("#e8d2a8")
        painted[diamond] = 1.0
    grain = pk.fbm((h, w), (32, 20), 71, octaves=3)
    detail = np.random.default_rng(SEED + 1)
    pores_f1, _, pore_id = selva.cells((h, w), (160, 100), detail)
    pores = (1.0 - selva.smoothstep(0.06, 0.18, pores_f1)) * (selva.ids_random(pore_id, detail) < 0.25)
    fine = selva.spectral_noise((h, w), detail, beta=1.0, low_cut=60.0)
    flaking = selva.spectral_noise((h, w), detail, beta=3.0, low_cut=10.0)
    chips = painted * selva.smoothstep(0.66, 0.72, flaking + 0.06 * fine)
    albedo = albedo * (1.0 - chips[..., None]) + np.array(pk.lin("#9a5634")) * 0.9 * chips[..., None]
    crack = selva.strokes((h, w), (w, h), [(x0, y0, x0 + 30 * s * np.cos(a), y0 + 30 * s * np.sin(a), 0.5, 1.0)
                                           for x0, y0, a in zip(detail.uniform(0, w, 5), detail.uniform(0, top, 5),
                                                                detail.uniform(1.2, 1.9, 5))])
    soot = selva.smoothstep(0.55, 1.0, yy / 128.0) * (0.55 + 0.45 * grain) * (yy < 128)
    albedo[:top] *= (0.85 + 0.3 * grain[:top])[..., None]
    albedo[:top] *= (1.0 - 0.45 * pores[:top] - 0.6 * crack[:top])[..., None]
    albedo[:top] = albedo[:top] * (1.0 - 0.75 * soot[:top, :, None]) + np.array([0.012, 0.010, 0.009]) * 0.75 * soot[:top, :, None]
    emissive = np.zeros((h, w, 3))
    embers = pk.fbm((h, w), (16, 8), 72, octaves=3)
    emissive[top:] = (0.4 + 0.6 * embers[top:])[..., None] * np.array(pk.lin("#ff7a2a"))
    albedo[top:] = np.array([0.05, 0.02, 0.01])
    rough = np.clip(0.8 - 0.25 * selva.smoothstep(0.6, 0.8, grain) * (1.0 - painted) + 0.1 * soot - 0.1 * painted, 0.05, 1.0)
    height = grain * 2.0 - 1.2 * pores - 1.5 * crack - 0.4 * chips + 0.3 * fine
    occlusion = selva.occlusion(height, (1.0, 1.0), radii_mm=(2.0, 6.0), strength=0.6, wrap=(True, False))
    pk.save_set(ctx, "PakalClay", albedo, height, occlusion, rough, emissive=emissive, canvas=True)
