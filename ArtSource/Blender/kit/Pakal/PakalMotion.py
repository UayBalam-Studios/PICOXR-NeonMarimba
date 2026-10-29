"""Tumba de Pakal's moving lights (PRD GM-30, Phase 16), after the standalone's: the motes drifting over the sarcophagus,
the copal smoke over the incensarios, the jade scan ring round the stucco head; and the Ascension Surge's lights, the
lords' beams up the corbels and the column of light that climbs the stairway. All NM_Glow, none lightmapped.

- Motes and Smoke (NM_Glow _Drift): crypt.js's octahedra from its own seeded sequences (mulberry32: rng(4), rng(17)), each
  with every corner on one UV = (its phase, its speed). The standalone sets them on the floor and lifts them by their
  phase in its shader; here each already stands phase × the drift's height above its base, so the mesh fills the space it
  drifts through (its bounds) and NM_Glow lifts it from there. HEIGHTS must match PakalConfig's MotesDrift and SmokeDrift
  (PakalMotionTests).
- BustScan: the ring, squashed to an ellipse (0.6 across), round its own pivot (anchor 0), for SinusoidSlide to raise.
- SurgeBeams: one strip per lord, its UV v from 0 at the lord to 1 at the top: G1–G8 step up their wall's corbels (up
  each course's face and in under the next one's lip, 1.5 cm off the stone) to the capstone; G9 rises up the near wall
  over the door. NM_Glow fills them to the Surge envelope (_SurgeRise).
- Ascent: two crossed quads, a column 1.5 m wide and 3 m tall round its foot (anchor 0, the stairway's foot), its UV v up
  the column; StairAscent carries it to the landing.

Modules: Motes, Smoke, BustScan, SurgeBeams, Ascent."""

import math

import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5116
BUDGETS = {"Motes": 3400, "Smoke": 1500, "BustScan": 150, "SurgeBeams": 400, "Ascent": 8}
HEIGHTS = {"Motes": 9.0, "Smoke": 2.6}
OFF = 0.015
BEAM = 0.07


def rng(seed):
    """crypt.js's rng (mulberry32), on unsigned 32-bit integers."""
    mask = 0xFFFFFFFF
    state = [seed & mask]

    def draw():
        a = state[0] = (state[0] + 0x6D2B79F5) & mask
        t = ((a ^ (a >> 15)) * (1 | a)) & mask
        t = ((t + (((t ^ (t >> 7)) * (61 | t)) & mask)) & mask) ^ t
        return ((t ^ (t >> 14)) & mask) / 4294967296.0

    return draw


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    C, S = L["crypt"], L["sarcophagus"]

    motes, r = pk.Part("Motes", glow=True), rng(4)
    for _ in range(420):
        x, z = (r() - 0.5) * 9.0, S["z"] - 5.0 + r() * 9.0
        size, uv = 0.012 + 0.012 * r(), (r(), r())
        motes.octa([x, C["floor"] + uv[0] * HEIGHTS["Motes"], z], size, uv)

    smoke, r = pk.Part("Smoke", glow=True), rng(17)
    puffs = []
    for _ in range(46):
        a, radius = r() * pk.TAU, 0.12 * r()
        size, uv = 0.012 + 0.014 * r(), (r(), r())
        puffs.append(([radius * math.cos(a), 1.1 + uv[0] * HEIGHTS["Smoke"], radius * math.sin(a)], size, uv))
    for at in L["incensarios"]:
        smoke.push([at[0], C["floor"], at[2]], pk.qy(0.0 if at[2] > S["z"] else math.pi))
        for centre, size, uv in puffs:
            smoke.octa(centre, size, uv)
        smoke.pop()

    B = L["bust"]
    yaw = B["yaw"]
    local = [0.0, B["plinth"] + 0.1, 0.03]
    scan_at = [B["at"][0] + local[0] * math.cos(yaw) + local[2] * math.sin(yaw), C["floor"] + local[1],
               B["at"][1] - local[0] * math.sin(yaw) + local[2] * math.cos(yaw)]
    scan = pk.Part("BustScan", glow=True)
    scan.push(None, pk.qy(yaw), (0.6, 1.0, 1.0)).push(None, pk.qx(-math.pi * 0.5)).ring(0.31, 0.325, 72).pop().pop()

    beams = pk.Part("SurgeBeams", glow=True)
    for at in L["lords"]["at"]:
        if abs(at[0]) > 1.0:
            corbel_beam(beams, C, at)
        else:
            wall_beam(beams, C, at)

    ST = L["stair"]
    foot = [0.0, C["floor"], ST["z0"]]
    ascent = pk.Part("Ascent", glow=True)
    for across in ((1.0, 0.0), (0.0, 1.0)):
        a = [0.75 * across[0], 0.0, 0.75 * across[1]]
        ascent.face([[-a[0], 0.0, -a[2]], [a[0], 0.0, a[2]], [a[0], 3.0, a[2]], [-a[0], 3.0, -a[2]]],
                    [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)])

    entries = [pk.export(ctx, motes, "Motes", BUDGETS["Motes"], lightmapped=False),
               pk.export(ctx, smoke, "Smoke", BUDGETS["Smoke"], lightmapped=False),
               pk.export(ctx, scan, "BustScan", BUDGETS["BustScan"], lightmapped=False, anchors=[scan_at]),
               pk.export(ctx, beams, "SurgeBeams", BUDGETS["SurgeBeams"], lightmapped=False),
               pk.export(ctx, ascent, "Ascent", BUDGETS["Ascent"], lightmapped=False, anchors=[foot])]
    selva.write_sidecar(ctx, "PakalMotion", entries)


def strip(p, path, across):
    """A strip along `path` (points), BEAM either side along `across`, its v the length so far over the whole."""
    lengths = [0.0]
    for a, b in zip(path, path[1:]):
        lengths.append(lengths[-1] + math.dist(a, b))
    total = lengths[-1]
    w = pk.vscale(across, BEAM)
    for k in range(len(path) - 1):
        a, b = path[k], path[k + 1]
        v0, v1 = lengths[k] / total, lengths[k + 1] / total
        p.face([pk.vsub(a, w), pk.vadd(a, w), pk.vadd(b, w), pk.vsub(b, w)], [(0.0, v0), (1.0, v0), (1.0, v1), (0.0, v1)])


def corbel_beam(p, C, lord):
    """Up the side wall from the lord's niche crown (4.83 m over its base), then up the corbels: in under each course's
    lip and up its face, to the capstone."""
    side, z = math.copysign(1.0, lord[0]), lord[2]

    def at(x, y):
        return [side * (x - OFF), y, z]

    course, up, half = C["courseIn"], C["courseUp"], C["halfWidth"]
    x = half
    path = [at(x, lord[1] + 4.85)]
    for k in range(1, C["courses"] + 1):
        y = C["wall"] + up * (k - 1) - OFF
        path.append(at(x, y))
        x = half - course * k
        path.append(at(x, y))
    path.append(at(x, C["wall"] + up * C["courses"] - OFF))
    strip(p, path, [0.0, 0.0, 1.0])


def wall_beam(p, C, at):
    """Up the near wall from the ninth lord's niche crown to the capstone."""
    z = C["near"] - OFF
    top = C["wall"] + C["courseUp"] * C["courses"] - OFF
    strip(p, [[at[0], at[1] + 4.85, z], [at[0], top, z]], [1.0, 0.0, 0.0])
