"""Tumba de Pakal's dais (PRD GM-30, Phase 15): the marimba's stone platform, 5.6 × 4.8 m, its top at the deck's y = 0
and its foot on the crypt floor; the PEJEL brocade frieze (the marimba's, _brocade.py, coloured as the weavers do) on
its three sides toward the lid, and jade edge lines round its top. The player stands on it, so its edges are rounded
(2.5 cm) rather than knife-sharp.

Texture sets: PakalBasalt (dark polished stone, 2 m per repeat, also the sarcophagus box, the lid's edges, the plinths
and pedestals) and PakalFrieze (one frieze tile, 190 × 54 mm in the marimba's proportions, the weavers' colours in its
emissive map; the lords' bands share it).
Modules, all lightmapped: DaisTop (AR_PakalDais: the deck's ripples, GM-19), DaisFrieze (AR_PakalFrieze: lowmid),
DaisEdges (AR_PakalLines slot 1: mid)."""

import numpy as np

import _brocade as brocade
import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5103
BASALT_MAP = 1024
FRIEZE_MAP = (1024, 292)
BUDGETS = {"DaisTop": 600, "DaisFrieze": 100, "DaisEdges": 100}


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    basalt_maps(ctx)
    frieze_maps(ctx)
    C, D = L["crypt"], L["dais"]
    top = pk.Part("DaisTop", tile=2.0)
    top.rbox(-D["halfX"], C["floor"] - 0.05, D["z0"], D["halfX"], D["top"], D["z1"], 0.025, 2)
    entries = [pk.export(ctx, top, "DaisTop", BUDGETS["DaisTop"])]
    entries.append(pk.export(ctx, frieze(C, D), "DaisFrieze", BUDGETS["DaisFrieze"]))
    entries.append(pk.export(ctx, edges(D), "DaisEdges", BUDGETS["DaisEdges"]))
    selva.write_sidecar(ctx, "PakalBasalt", entries)


def frieze(C, D):
    """The frieze band on the near side (toward the lid) and both ends, 8 cm in from the top and the floor, one tile
    every band-height × 190/54 along."""
    p = pk.Part("DaisFrieze")
    y0, y1 = C["floor"] + 0.08, D["top"] - 0.08
    tile = (y1 - y0) * brocade.TILE_MM[0] / brocade.TILE_MM[1]
    hx = D["halfX"] + 0.004
    for a, b in (((-hx, D["z0"] - 0.004), (hx, D["z0"] - 0.004)), ((hx, D["z0"]), (hx, D["z1"])),
                 ((-hx, D["z1"]), (-hx, D["z0"]))):
        length = ((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2) ** 0.5
        p.face([[a[0], y1, a[1]], [b[0], y1, b[1]], [b[0], y0, b[1]], [a[0], y0, a[1]]],
               [(0, 1), (length / tile, 1), (length / tile, 0), (0, 0)])
    return p


def edges(D):
    """Jade lines just under the top's rounded edge, all four sides (u: metres along)."""
    p = pk.Part("DaisEdges", uv=pk.led_uv())
    hx, z0, z1, y = D["halfX"] + 0.002, D["z0"] - 0.002, D["z1"] + 0.002, D["top"] - 0.045
    h = 0.012
    with p.slot(pk.SLOT1):
        for (xa, za), (xb, zb) in (((-hx, z0), (hx, z0)), ((hx, z0), (hx, z1)), ((hx, z1), (-hx, z1)), ((-hx, z1), (-hx, z0))):
            length = ((xb - xa) ** 2 + (zb - za) ** 2) ** 0.5
            out = [(xa + xb) * 0.5, 0.0, (za + zb) * 0.5]
            p.face([[xa, y - h, za], [xb, y - h, zb], [xb, y + h, zb], [xa, y + h, za]],
                   [(0, 0), (length, 0), (length, 1), (0, 1)], facing=[out[0] if abs(out[0]) > 1 else 0.0, 0.0,
                                                                         out[2] if abs(out[0]) <= 1 else 0.0])
    return p


def basalt_maps(ctx):
    """crypt.js's dark set: one polished slab per repeat, faint pale veins."""
    n = BASALT_MAP
    albedo, height, occlusion, roughness = pk.stone_set(n, 31, 2.0, 1, (0.12, 0.13, 0.115), 0.5, 0.0, 0.55, 0.3, 2.5,
                                                         grid=1, joint=0.004, bevel=0.01, veins=6.0, vein_light=0.25,
                                                         scuffs=0.5)
    pk.save_set(ctx, "PakalBasalt", albedo, height, occlusion, roughness, texel_mm=(0.5 * 1024 / n,) * 2)


def frieze_maps(ctx):
    """The marimba's PEJEL frieze tile, glowing in the weavers' colours on dark stone (the row emits white)."""
    w, h = FRIEZE_MAP
    glow, cover = brocade.draw(w, h)
    # Dark stone with a fine grain round the inlay, the inlay's edges in shadow (the texture-quality pass).
    grain = selva.spectral_noise((h, w), np.random.default_rng(SEED + 1), beta=0.8, low_cut=40.0)
    albedo = (np.full((h, w, 3), 0.02) * (0.8 + 0.4 * grain[..., None]) * (1.0 - cover[..., None])
              + cover[..., None] * (0.04 + glow * 0.25))
    height = -0.4 * cover + 0.06 * grain
    occlusion = selva.occlusion(height, (1.0, 1.0), radii_mm=(1.5, 4.0), strength=0.5, wrap=(True, False))
    orm = np.stack([occlusion, 0.4 - 0.1 * cover + 0.08 * (grain - 0.5), np.zeros((h, w))], axis=2)
    selva.save_map(ctx, "PakalFrieze", "Albedo", albedo)
    selva.save_map(ctx, "PakalFrieze", "Normal", selva.normal_map(height, (190.0 / w, 54.0 / h)))
    selva.save_map(ctx, "PakalFrieze", "ORM", orm)
    selva.save_map(ctx, "PakalFrieze", "Emissive", glow)
