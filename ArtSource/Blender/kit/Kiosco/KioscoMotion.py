"""Kiosco de Jovel's moving lights (PRD GM-35; the Kiosco feature, part 3), after the standalone's: the globos de cantoya
drifting up from the plaza into the mist (46 always, 80 more in the Surge) and the highland mist sheets that close in
when the player stops (Idle).

The globos are NM_Glow meshes the shader moves (`_Drift`, as the crypt's motes): plaza.js's paper lanterns from its own
seeded sequences (rng 31 and 47, a mulberry32 port), each with every corner on one UV0 = (its phase, its speed) and
standing its phase × the drift's height above its base, so the mesh fills the space it drifts through; the heights
match KioscoConfig's GlobosDrift and GlobosSurgeDrift. A globo is a six-sided lantern of 24 triangles (plaza.js's has
ten sides and a finer profile; they're 8–53 m out). The mist is plaza.js's 38 cards (rng 31415): 26 round the plaza, 12
over the valley, each facing the kiosk, UV 0..1 across it for NM_Glow's round shape.

Paints nothing. Modules (NM_Glow, not lightmapped, colours in the vertices):
- Globos (AR_KioscoGlobos: rms, rising always), GlobosSurge (AR_KioscoGlobosSurge: only in the Surge), Mist
  (AR_KioscoMist: the Idle channel thickens it)."""

import math

import _kiosco as kk
import nm_blender as nm

SEED = 6126
BUDGETS = {"Globos": 1500, "GlobosSurge": 2500, "Mist": 100}
HEIGHTS = {"Globos": 75.0, "GlobosSurge": 60.0}   # KioscoConfig.GlobosDrift.y and GlobosSurgeDrift.y
LANTERN = ((0.0, 0.0), (0.3, 0.25), (0.37, 0.75), (0.0, 1.04))


def build(ctx):
    nm.reset_scene(SEED)
    PL = kk.PL()
    entries = [kk.export(ctx, globos("Globos", 46, 31, "#FF9A40", PL), "Globos", BUDGETS["Globos"], lightmapped=False),
               kk.export(ctx, globos("GlobosSurge", 80, 47, "#FFB060", PL), "GlobosSurge", BUDGETS["GlobosSurge"], lightmapped=False),
               kk.export(ctx, mist(PL), "Mist", BUDGETS["Mist"], lightmapped=False)]
    kk.write_sidecar(ctx, entries, "")


def globos(name, count, seed, colour, PL):
    """plaza.js's globos(): lanterns round the plaza 8–53 m out, 1.5–7.5 m over the flagstones, each raised by its phase."""
    r = kk.rng(seed)
    part = kk.KPart(name, glow=True)
    part.slots = tuple(kk.lin(colour))
    for _ in range(count):
        a = r() * kk.TAU
        d = 8.0 + r() * 45.0
        y = PL + 1.5 + r() * 6.0
        phase, speed = r(), r()
        base = [math.sin(a) * d, y + phase * HEIGHTS[name], -math.cos(a) * d]
        with part.using(lambda u, v, phase=phase, speed=speed: (phase, speed)), part.frame(base, kk.qx(-math.pi / 2)):
            part.lathe(list(LANTERN), 6)
    return part


def mist(PL):
    """plaza.js's mist sheets: 26 round the plaza and 12 over the valley, each facing the kiosk (their slow sway is left
    out: they stand far off, and the fog does the closing in)."""
    r = kk.rng(31415)
    part = kk.KPart("Mist", glow=True)
    part.slots = tuple(kk.lin("#7D8BB8"))
    for k in range(38):
        far = k >= 26
        a = r() * kk.TAU
        d = 120.0 + r() * 150.0 if far else 13.0 + r() * 24.0
        w = 90.0 + r() * 80.0 if far else 12.0 + r() * 14.0
        h = 16.0 + r() * 18.0 if far else 3.5 + r() * 4.0
        y = PL + 4.0 + r() * 22.0 if far else PL + 0.8 + r() * 6.5
        pos = kk.at_az(a, d, y)
        r()
        r()   # plaza.js's sway phase and speed
        with part.frame(pos, kk.qy(kk.yaw_to(-pos[0], -pos[2]))):
            part.quad_out([[-w / 2, -h / 2, 0.0], [w / 2, -h / 2, 0.0], [w / 2, h / 2, 0.0], [-w / 2, h / 2, 0.0]],
                          [(0, 1), (1, 1), (1, 0), (0, 0)], [0.0, 0.0, 1.0])
    return part
