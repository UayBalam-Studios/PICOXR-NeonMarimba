"""Tumba de Pakal's door (PRD GM-30, Phase 15): the triangular stone slab that sealed the crypt until 1952, propped
upright in steel supports beside the stairway, after the standalone's.

Modules, lightmapped, in place: Door (AR_PakalStone), Supports (AR_PakalIndustrial: brushed props, hull feet, hazard)."""

import math

import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5113
BUDGETS = {"Door": 50, "Supports": 1200}
YAW = -math.pi * 0.5 + 0.2   # crypt.js's


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    at = L["door"]
    dw, dh, dt = 1.05, 2.4, 0.18
    door, steel = pk.Part("Door"), pk.Part("Supports")
    for p in (door, steel):
        p.push(at, pk.qy(YAW))
    door.face([[-dw, 0, dt], [dw, 0, dt], [0, dh, dt]], [(0, 0), (1.4, 0), (0.7, 1.6)])
    door.face([[dw, 0, -dt], [-dw, 0, -dt], [0, dh, -dt]], [(0, 0), (1.4, 0), (0.7, 1.6)])
    door.face([[-dw, 0, -dt], [-dw, 0, dt], [0, dh, dt], [0, dh, -dt]], [(0, 0), (0.24, 0), (0.24, 1.7), (0, 1.7)])
    door.face([[dw, 0, dt], [dw, 0, -dt], [0, dh, -dt], [0, dh, dt]], [(0, 0), (0.24, 0), (0.24, 1.7), (0, 1.7)])
    for sz in (-1, 1):
        steel.tbox(-1.3, 0.0, min(sz * dt, sz * (dt + 0.12)), 1.3, 0.12, max(sz * dt, sz * (dt + 0.12)), "hull")
        steel.tbox(-1.3, 0.12, min(sz * dt, sz * (dt + 0.12)), 1.3, 0.16, max(sz * dt, sz * (dt + 0.12)), "hazard")
        with steel.band("brushed"):
            for sx in (-1, 1):
                steel.cyl([sx * 1.15, 0.1, sz * (dt + 0.5)], [sx * 0.45, 1.5, sz * (dt + 0.03)], 0.03, 0.03, 8, caps=True)
    for p in (door, steel):
        p.pop()
    selva.write_sidecar(ctx, "PakalStone", [pk.export(ctx, door, "Door", BUDGETS["Door"]),
                                             pk.export(ctx, steel, "Supports", BUDGETS["Supports"])])
