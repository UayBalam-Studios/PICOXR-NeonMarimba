"""Tumba de Pakal's beams (PRD GM-30, Phase 15), after the standalone's: four stone beams across the vault at 8.6 m, each
in steel brackets with a jade LED strip underneath; catenary cables between the middle beams; cage lamps hanging from
the second and fourth, each with a halo and a cone of light to the floor.

Modules: Stone (AR_PakalStone), Steel (AR_PakalIndustrial: the brackets, the cables, the lamps' shades and cages, their
lenses on slot 1, steady warm), Leds (AR_PakalLines slot 1: mid), all lightmapped; Halos and Shafts (NM_Glow, not
lightmapped)."""

import math

import _pakal as pk
import _selva as selva
import _trim as trim
import nm_blender as nm

SEED = 5107
BUDGETS = {"Stone": 200, "Steel": 6000, "Leds": 100, "Halos": 200, "Shafts": 200}


def vault_half(C, y):
    if y <= C["wall"]:
        return C["halfWidth"]
    k = min(C["courses"], math.floor((y - C["wall"]) / C["courseUp"]) + 1)
    return C["halfWidth"] - C["courseIn"] * k


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    C, B = L["crypt"], L["beams"]
    stone, steel = pk.Part("Stone", tile=2.0), pk.Part("Steel")
    leds = pk.Part("Leds", uv=pk.led_uv())
    halos, shafts = pk.Part("Halos", glow=True), pk.Part("Shafts", glow=True)
    y = B["y"]
    bhw = vault_half(C, y + 0.3) + 0.2
    zs = B["z"]
    for k, z in enumerate(zs):
        stone.box(-bhw, y, z - 0.3, bhw, y + 0.62, z + 0.3)
        with leds.slot(pk.SLOT1):
            leds.face([[-bhw + 0.3, y - 0.012, z + 0.04], [bhw - 0.3, y - 0.012, z + 0.04], [bhw - 0.3, y - 0.012, z - 0.04],
                       [-bhw + 0.3, y - 0.012, z - 0.04]], [(0, 0), (2 * bhw, 0), (2 * bhw, 1), (0, 1)], facing=[0, -1, 0])
        for s in (-1, 1):
            for x in (s * (bhw - 0.6), s * 1.2):
                steel.tbox(x - 0.12, y - 0.08, z - 0.34, x + 0.12, y + 0.7, z + 0.34, "hull")
        if 0 < k < len(zs) - 1:
            with steel.band("rubber"):
                for x in (-3.0, -1.7, 1.9, 3.1):
                    steel.tube(pk.catenary([x, y - 0.02, z], [x + 0.3, y - 0.02, zs[k + 1]], 0.7 + 0.2 * abs(x) / 2, 14), 0.035, 6)
        if k % 2 == 1:
            for x in (-2.4, 2.4):
                ly = y - 2.3
                with steel.band("rubber"):
                    steel.tube([[x, y, z], [x, ly + 0.25, z]], 0.02, 5)
                with steel.band("hull"):
                    steel.cyl([x, ly + 0.25, z], [x, ly + 0.12, z], 0.05, 0.22, 12, caps=True)
                    for j in range(4):
                        a = j * pk.TAU / 4
                        steel.cyl([x + 0.2 * math.cos(a), ly + 0.13, z + 0.2 * math.sin(a)],
                                  [x + 0.15 * math.cos(a), ly - 0.1, z + 0.15 * math.sin(a)], 0.012, 0.012, 4)
                lens_v = trim.BANDS["lens"]
                steel.uv = lambda u, v: (0.05 + 0.4 * (u % 1.0), lens_v[0] + (lens_v[1] - lens_v[0]) * min(1.0, max(0.0, v)))
                with steel.slot(pk.SLOT1):
                    steel.cyl([x, ly + 0.12, z], [x, ly - 0.06, z], 0.14, 0.1, 12, caps=True)
                steel.uv = lambda u, v: (u, v)
                halos.push([x, ly, z]).ring(0.0, 0.9, 20).pop()
                shafts.cyl([x, ly - 0.05, z], [x, C["floor"] + 0.2, z], 0.15, 1.6, 20, around=True)
    entries = [pk.export(ctx, stone, "Stone", BUDGETS["Stone"]), pk.export(ctx, steel, "Steel", BUDGETS["Steel"]),
               pk.export(ctx, leds, "Leds", BUDGETS["Leds"]),
               pk.export(ctx, halos, "Halos", BUDGETS["Halos"], lightmapped=False),
               pk.export(ctx, shafts, "Shafts", BUDGETS["Shafts"], lightmapped=False)]
    selva.write_sidecar(ctx, "PakalStone", entries)
