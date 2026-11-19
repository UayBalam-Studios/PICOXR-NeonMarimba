"""Tumba de Pakal's vault (PRD GM-30, Phase 15), after the standalone's: limestone walls to 4.5 m, then ten corbel
courses stepping 0.7 m in and 0.75 m up to the capstone at 12 m; the far wall whole, the near wall open 3 m wide and 3.4 m
high onto the stairway; the ledge Lord G9 stands on over the door; a polished floor of dark slabs with a jade circuit
inlay; cable trays with LED strips along both walls. Each course's lip is chamfered so the light catches it.

Texture sets: PakalStone (ashlar limestone, 4 m per repeat, shared by every stone part of the crypt) and PakalFloor
(polished slabs, 4 m per repeat; the inlay is its emissive map, lit jade on the low band's safe channel).
Modules, all lightmapped: Walls (AR_PakalStone), Floor (AR_PakalFloor), Trays (AR_PakalIndustrial: SelvaTrim's hull),
TrayLeds (AR_PakalFlow slot 1: lowmid, with the strikes' pulses running out along them; u is metres from the marimba)."""

import math

import numpy as np

import _pakal as pk
import _selva as selva
import _trim as trim
import nm_blender as nm

SEED = 5101
STONE_MAP = 1024
FLOOR_MAP = 1024
CHAMFER = 0.05
BUDGETS = {"Walls": 1600, "Floor": 200, "Trays": 600, "TrayLeds": 200}


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    C = L["crypt"]
    stone_maps(ctx)
    floor_maps(ctx)

    entries = [pk.export(ctx, walls(L), "Walls", BUDGETS["Walls"]),
               pk.export(ctx, floor(C), "Floor", BUDGETS["Floor"], planar=True)]
    tray, leds = trays(C)
    entries.append(pk.export(ctx, tray, "Trays", BUDGETS["Trays"]))
    entries.append(pk.export(ctx, leds, "TrayLeds", BUDGETS["TrayLeds"]))
    selva.write_sidecar(ctx, "PakalStone", entries)


def profile(C, chamfer=CHAMFER):
    """The vault's half profile from the floor up (x >= 0, crypt.js's vaultProfile), each course's lip chamfered."""
    pts = [(C["halfWidth"], C["floor"]), (C["halfWidth"], C["wall"])]
    for k in range(1, C["courses"] + 1):
        x = C["halfWidth"] - C["courseIn"] * k
        y = C["wall"] + C["courseUp"] * (k - 1)
        pts += [(x + chamfer, y), (x, y + chamfer), (x, y + C["courseUp"])]
    return pts


def walls(L):
    C = L["crypt"]
    p = pk.Part("Walls", tile=4.0)
    prof = profile(C)
    p.extrude_z(prof, C["far"], C["near"], 1)                                   # the right wall (faces −x)
    p.extrude_z([(-a, b) for a, b in prof], C["far"], C["near"], -1)            # the left wall (faces +x)
    top = C["wall"] + C["courseUp"] * C["courses"]
    cap = C["halfWidth"] - C["courseIn"] * C["courses"]
    p.face([[-cap, top, C["far"]], [cap, top, C["far"]], [cap, top, C["near"]], [-cap, top, C["near"]]],
           [(-cap / 4, C["far"] / 4), (cap / 4, C["far"] / 4), (cap / 4, C["near"] / 4), (-cap / 4, C["near"] / 4)])
    p.box(-1.3, C["door"][1] + 0.05, C["near"] - 1.45, 1.3, C["door"][1] + 0.35, C["near"])   # the ledge G9 stands on

    def end_wall(z, facing, hole):
        rects = [(-C["halfWidth"], C["floor"], C["halfWidth"], C["wall"])]
        for k in range(1, C["courses"] + 1):
            hw = C["halfWidth"] - C["courseIn"] * k
            rects.append((-hw, C["wall"] + C["courseUp"] * (k - 1), hw, C["wall"] + C["courseUp"] * k))
        out = []
        for r in rects:
            if hole and r[1] < hole[1]:
                out += [(r[0], r[1], -hole[0], min(r[3], hole[1])), (hole[0], r[1], r[2], min(r[3], hole[1]))]
                if r[3] > hole[1]:
                    out.append((r[0], hole[1], r[2], r[3]))
            else:
                out.append(r)
        for x0, y0, x1, y1 in out:
            pts = ([[x0, y0, z], [x1, y0, z], [x1, y1, z], [x0, y1, z]] if facing > 0
                   else [[x1, y0, z], [x0, y0, z], [x0, y1, z], [x1, y1, z]])
            p.face(pts, [(x * facing / 4, y / 4) for x, y, _ in pts])

    end_wall(C["far"], 1, None)
    end_wall(C["near"], -1, C["door"])
    return p


def floor(C):
    p = pk.Part("Floor", tile=4.0)
    p.box(-C["halfWidth"], C["floor"] - 0.3, C["far"], C["halfWidth"], C["floor"], C["near"],
          skip=("-y", "+x", "-x", "+z", "-z"))
    return p


def trays(C):
    """Cable trays along both walls under the first course, an LED strip on each tray's face toward the room."""
    tray = pk.Part("Trays")
    leds = pk.Part("TrayLeds", uv=pk.led_uv())
    z0, z1 = C["far"] + 0.3, C["near"] - 0.3
    for s in (-1, 1):
        x, y = s * (C["halfWidth"] - 0.25), C["wall"] - 0.12
        tray.beam([x, y - 0.03, z0], [x, y - 0.03, z1], 0.4, 0.06, "hull")
        for b in (-1, 1):   # the tray's lips
            tray.beam([x + b * 0.2, y + 0.025, z0], [x + b * 0.2, y + 0.025, z1], 0.02, 0.05, "hull")
        with leds.slot(pk.SLOT1):
            # u: metres from the marimba (z = 0), so each strike's pulse runs out along the strip both ways.
            face_x = x - s * 0.201
            cuts = sorted(set([z0 + (z1 - z0) * i / 12 for i in range(13)] + [0.0]))
            for za, zb in zip(cuts[:-1], cuts[1:]):
                pts = [[face_x, y - 0.05, za], [face_x, y - 0.05, zb], [face_x, y - 0.01, zb], [face_x, y - 0.01, za]]
                if s < 0:
                    pts = [pts[1], pts[0], pts[3], pts[2]]
                leds.face(pts, [(abs(q[2]), 0.0 if q[1] < y - 0.03 else 1.0) for q in pts])
    return tray, leds


# ---------------------------------------------------------------- maps

def stone_maps(ctx):
    """Ashlar limestone (crypt.js's wall set): courses of blocks 0.7–1.5 m long, tinted, chamfered, pitted; dressed with
    the chisel, and damp: mould along the joints, calcite weeping from them."""
    n = STONE_MAP
    albedo, height, occlusion, roughness = pk.stone_set(n, 11, 4.0, 8, (0.36, 0.33, 0.27), 0.45, 0.22, 0.85, 0.2, 6.0,
                                                         weathering=0.8, tooling=0.7, damp=0.55)
    pk.save_set(ctx, "PakalStone", albedo, height, occlusion, roughness, texel_mm=(0.5 * 1024 / n,) * 2)  # 4 mm per texel


def floor_maps(ctx):
    """Polished dark slabs with pale veins (crypt.js's floor set) and the jade circuit traces along some joints: PCB
    traces with vias at their ends, on 35 % of the slabs left dark."""
    n = FLOOR_MAP
    albedo, height, occlusion, roughness = pk.stone_set(n, 23, 4.0, 4, (0.075, 0.08, 0.075), 0.3, 0.08, 0.3, 0.45, 3.0,
                                                         grid=4, joint=0.008, bevel=0.012, veins=9.0, vein_light=0.5,
                                                         scuffs=0.8)
    rng = np.random.default_rng(5)
    slabs, sheet = 4, 4000.0
    s = sheet / slabs
    inset = s * 0.09
    segments = []
    half = 2.2 * 4000.0 / 1024.0 * 0.5 * 1.1
    for i in range(slabs):
        for j in range(slabs):
            if rng.random() < 0.35:
                continue
            x0, y0, x1, y1 = i * s + inset, j * s + inset, (i + 1) * s - inset, (j + 1) * s - inset
            pts = [(x0, y0 + (y1 - y0) * (0.2 + 0.6 * rng.random())), (x0, y1), (x0 + (x1 - x0) * (0.3 + 0.5 * rng.random()), y1)]
            if rng.random() < 0.5:
                pts += [(pts[2][0] + s * 0.08, y1 - s * 0.08), (x1, y1 - s * 0.08)]
            for a, b in zip(pts[:-1], pts[1:]):
                segments.append((a[0], a[1], b[0], b[1], half, 1.0))
            for cx, cy in (pts[0], pts[-1]):   # a via: a ring
                r = 5.0 * 4000.0 / 1024.0
                ring = [(cx + r * math.cos(math.tau * k / 12), cy + r * math.sin(math.tau * k / 12)) for k in range(13)]
                for a, b in zip(ring[:-1], ring[1:]):
                    segments.append((a[0], a[1], b[0], b[1], half, 1.0))
    # The traces are drawn at twice the size: the emissive map keeps their thin lines, the others take the mean.
    fine = selva.strokes((2 * n, 2 * n), (sheet, sheet), segments)
    glow = np.clip(fine + 0.25 * selva.strokes((2 * n, 2 * n), (sheet, sheet), [(*g[:4], g[4] * 3.0, 1.0) for g in segments]), 0, 1)
    inlay = pk.half(fine)
    albedo = albedo * (1.0 - inlay[..., None]) + inlay[..., None] * np.array([0.05, 0.12, 0.09])
    height = height - 0.6 * inlay
    roughness = roughness * (1.0 - inlay) + 0.2 * inlay
    pk.save_set(ctx, "PakalFloor", albedo, height, occlusion, roughness, emissive=glow, texel_mm=(0.5 * 1024 / n,) * 2)
