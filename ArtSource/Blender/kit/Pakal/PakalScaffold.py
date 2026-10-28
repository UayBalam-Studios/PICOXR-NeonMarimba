"""Tumba de Pakal's restoration scaffold (PRD GM-30, Phase 15), after the standalone's: a three-deck scaffold beside the
lid (galvanized tubes, gunmetal decks with hazard toe boards, a ladder), two work lamps on top aimed at the lid with
their cones of light, and the scanner that sweeps its laser fan over the carving (Phase 16 turns it, ±6° at 0.05 Hz).

Modules: Scaffold (AR_PakalIndustrial: tubes, decks, hazard boards, ladder, the lamps' bodies; the lamps' lenses on slot
1, steady), lightmapped; Shafts (NM_Glow), not lightmapped; Scanner (AR_PakalIndustrialProbe: its body and post), ScannerLens
(NM_Glow: click) and ScannerBeam (NM_Glow: presence), built round the scanner's pivot with its front at the
standalone's +Z (Unity −Z), not lightmapped; their anchor is where it stands (Unity turns it toward the lid)."""

import math

import _pakal as pk
import _selva as selva
import _trim as trim
import nm_blender as nm

SEED = 5110
BUDGETS = {"Scaffold": 9000, "Shafts": 200, "Scanner": 600, "ScannerLens": 100, "ScannerBeam": 4}


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    C, SC, LD = L["crypt"], L["scaffold"], L["lid"]
    (x0, x1), (z0, z1) = SC["x"], SC["z"]
    top = C["floor"] + SC["levels"] * SC["levelHeight"]
    scf = pk.Part("Scaffold")
    shafts = pk.Part("Shafts", glow=True)
    with scf.band("galvanized"):
        for x in (x0, x1):
            for z in (z0, z1):
                scf.cyl([x, C["floor"], z], [x, top + 0.9, z], 0.035, 0.035, 8, caps=True)
        for level in range(1, SC["levels"] + 1):
            y = C["floor"] + level * SC["levelHeight"]
            for z in (z0, z1):
                scf.cyl([x0, y + 0.9, z], [x1, y + 0.9, z], 0.03, 0.03, 8)
                scf.cyl([x0, y - SC["levelHeight"] + 0.1, z], [x1, y - 0.1, z], 0.025, 0.025, 6)
            for x in (x0, x1):
                scf.cyl([x, y + 0.9, z0], [x, y + 0.9, z1], 0.03, 0.03, 8)
        for k in range(18):   # the ladder's rungs
            scf.cyl([x1 + 0.05, C["floor"] + 0.3 + k * 0.33, z1 - 0.5], [x1 + 0.05, C["floor"] + 0.3 + k * 0.33, z1 - 0.1], 0.02, 0.02, 5)
    for level in range(1, SC["levels"] + 1):
        y = C["floor"] + level * SC["levelHeight"]
        scf.tbox(x0, y - 0.05, z0, x1, y, z1, "grating")
        scf.tbox(x0, y, z0, x1, y + 0.12, z0 + 0.03, "hazard")
    aim = [0.0, 4.2, LD["pivot"][2] - 1.0]
    lens_v = trim.BANDS["lens"]
    for p in ([x1 - 0.2, top + 0.95, z1 - 0.3], [x1 - 0.2, top + 0.95, z0 + 0.3]):
        d = pk.vnorm(pk.vsub(aim, p))
        q = pk.vadd(p, pk.vscale(d, 0.3))
        with scf.band("galvanized"):
            scf.cyl([p[0], p[1] - 0.5, p[2]], p, 0.02, 0.02, 6)
        with scf.band("hull"):
            scf.cyl(p, pk.vadd(p, pk.vscale(d, 0.28)), 0.12, 0.16, 14)
        scf.uv = lambda u, v: (0.05 + 0.4 * (u % 1.0), lens_v[0] + (lens_v[1] - lens_v[0]) * min(1.0, max(0.0, v)))
        with scf.slot(pk.SLOT1):
            scf.cyl(pk.vadd(p, pk.vscale(d, 0.28)), q, 0.16, 0.16, 14, caps=True)
        scf.uv = lambda u, v: (u, v)
        shafts.cyl(q, pk.vadd(p, pk.vscale(d, 4.5)), 0.16, 1.3, 18, around=True)

    # The scanner, built round its pivot (front +z, turned toward the lid in Unity).
    scan_at = [x1 - 0.25, top + 1.0, z0 + 0.5]
    scanner, lens, beam = pk.Part("Scanner"), pk.Part("ScannerLens", glow=True), pk.Part("ScannerBeam", glow=True)
    hull = trim.BANDS["hull"]
    scanner.uv = lambda u, v: (u, hull[0] + (hull[1] - hull[0]) * (0.1 + 0.8 * (v % 1.0)))
    scanner.rbox(-0.12, -0.1, -0.15, 0.12, 0.1, 0.12, 0.03, 2, tile=0.3)
    with scanner.band("galvanized"):
        scanner.cyl([0.0, -0.1, 0.0], [0.0, -0.5, 0.0], 0.03, 0.03, 8, caps=True)
    lens.push([0.0, 0.0, 0.121]).ring(0.035, 0.07, 24).pop()
    beam.face([[0.0, 0.0, 0.13], [0.0, -2.6, 4.6], [0.0, 1.4, 4.6]], [(0.5, 0.0), (0.0, 1.0), (1.0, 1.0)])
    entries = [pk.export(ctx, scf, "Scaffold", BUDGETS["Scaffold"]),
               pk.export(ctx, shafts, "Shafts", BUDGETS["Shafts"], lightmapped=False)]
    for part, name in ((scanner, "Scanner"), (lens, "ScannerLens"), (beam, "ScannerBeam")):
        entries.append(pk.export(ctx, part, name, BUDGETS[name], lightmapped=False, anchors=[scan_at]))
    selva.write_sidecar(ctx, "PakalScaffold", entries)
