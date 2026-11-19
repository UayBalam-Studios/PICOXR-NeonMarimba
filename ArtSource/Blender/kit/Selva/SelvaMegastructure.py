"""Selva temple-megastructure and skyline (PRD GM-20, Phase 10). The temple at (0, 0, 60), 40 × 40 m at its base and
45 m tall, takes the form of the Lacandon region's temples (Yaxchilán, Bonampak): nine stepped terraces with a broad
central stairway up the front, and on the summit a temple of three doorways under a tall roof comb (crestería). It is
built as the reference demo's megastructure: every tier wall a steel frame (columns every 1.5 m, floor slabs) packed
with rows of small window slits, some lit cyan or warm; pilasters and ledges standing out of the walls; magenta edges
along every tier; glowing blocks up the stairway; air-conditioning units and vents on the terraces; a screen on the
lowest tiers (CEIBA·NET, its text drawn in Unity); and, on the upper terraces, two lattice tower cranes with hanging
loads and antenna masts with beacons. A Chiapas brocade frieze (the marimba's BE CHON and PEJEL, _brocade.py) runs along
each tier's upper band, and the roof comb is an openwork of rhombi. The skyline's towers stand 150–260 m out all
around, the ones behind the temple lower, with the same window slits, magenta crowns and beacons; temple and skyline are
seen through the demo's thinner megastructure fog (× 0.4).

Modules (one 2048² atlas, SelvaMegastructure):
- Temple (lightmapped; AR_Megastructure: slots 1 windows and the screen (rms, safe), 2 edges, stair blocks and
  beacons (low, safe; Surge floods them in the KeyColor), 3 the frieze (presence, safe)), front toward Blender +Y;
  Unity turns it to face the deck. Anchors: the roof comb's top centre, where the Surge lasers start; the screen's
  front centre, where Unity sets its text.
- TempleRig (probe-lit, same material and frame as the Temple): the cranes, masts and their beacons, thin members that
  would only crowd the lightmap.
- Skyline (AR_Skyline: slots 1 windows (rms, safe), 2 beacons (onset), 3 crowns (low, safe)), in world space around the
  origin."""

import math

import numpy as np
from mathutils import Matrix

import _brocade as brocade
import _selva as selva
import nm_blender as nm

SEED = 3108
MAP = 2048

# The atlas: (u0, u1, v0, v1). Whatever tiles along a wall spans the full width, so u can run on past 1.
FACADE = (0.000, 1.000, 0.625, 1.000)     # tier walls: frame and window slits, PLATE_TILE m per repeat, WALL_H m tall
FRIEZE = (0.000, 1.000, 0.5625, 0.625)    # the brocade band: FRIEZE_REPEAT tiles of the frieze per repeat
EDGE = (0.000, 1.000, 0.53125, 0.5625)    # the glowing edge strip
LEDGE = (0.000, 1.000, 0.500, 0.53125)    # galvanized decking with seams and bolts (ledges, terraces), LEDGE_TILE m
TOWER = (0.000, 1.000, 0.250, 0.500)      # skyline facades: one band of floors, TOWER_TILE m per repeat, STOREY m tall
STAIR = (0.000, 0.125, 0.000, 0.250)      # stair treads
COMB = (0.125, 0.375, 0.000, 0.250)       # the roof comb's openwork
DOOR = (0.375, 0.500, 0.000, 0.250)       # the summit temple's doorways (lit)
ROOF = (0.500, 0.625, 0.000, 0.250)       # plain steel
VENT = (0.625, 0.750, 0.000, 0.250)       # an air-conditioning unit's side: louvres and a fan grille
STEEL = (0.750, 0.875, 0.000, 0.250)      # painted structural steel (pilasters, cranes, masts)
SCREEN = (0.875, 0.9375, 0.000, 0.250)    # the screen: dark glass in a lit frame
BEACON = (0.9375, 1.000, 0.000, 0.250)    # a beacon's lamp

WINDOWS, EDGES, FRIEZE_SLOT, BEACONS = (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0), (0.0, 1.0, 0.0)
CROWNS = (0.0, 0.0, 1.0)
NONE = (0.0, 0.0, 0.0)

TIERS = 9
TIER_HEIGHT = 3.0
TIER_STEP = 1.6              # each tier's inset on every side
FRIEZE_HEIGHT = 0.9          # the brocade band at the top of each tier wall
EDGE_HEIGHT = 0.18
WALL_H = TIER_HEIGHT - FRIEZE_HEIGHT - EDGE_HEIGHT + 0.2   # the framed wall below the frieze (from 0.2 m below the tread)
STAIR_WIDTH = 8.0
PLATE_TILE = 6.0             # meters of wall per FACADE repeat
BAY = 1.5                    # the frame's column spacing
# The slits' centre heights on a wall, 0.17 m apart (the slab at 1.0–1.12). From the deck the tier below hides the
# lower part of each wall, so the rows are packed tight to read as the demo's dense facades.
FACADE_ROWS = [0.30, 0.47, 0.64, 0.81, 1.24, 1.41, 1.58, 1.75, 1.92]
SLIT_H = 0.1
LEDGE_TILE = 2.0
PILASTER_STEP = 3.0
FRIEZE_REPEAT = 4            # frieze tiles per atlas width (512 × 128 px each)
FRIEZE_TILE = FRIEZE_REPEAT * FRIEZE_HEIGHT * brocade.TILE_MM[0] / brocade.TILE_MM[1]
TOWER_TILE = 40.0            # meters of facade per TOWER repeat
STOREY = 12.0                # meters of facade per TOWER band (vertically): four 3 m floors
TEMPLE = (14.0, 8.0, 6.0)    # the summit temple: width, depth, height
COMB_SIZE = (12.0, 1.2, 10.0)
SCREEN_RECT = (-14.4, -5.4, 3.15, 6.25)    # the screen: x from, x to (Blender −X reads on the right from the deck), z
CRANE_TIER = 5               # the cranes stand on this tier's terrace
CRANE_HEIGHT = 20.0          # mast height above its terrace
BUDGETS = {"Temple": 40000, "TempleRig": 12000, "Skyline": 25000}


def region(r, s, t):
    return r[0] + (r[1] - r[0]) * s, r[2] + (r[3] - r[2]) * t


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    megastructure_maps(ctx, rng)
    layout = selva.layout()

    temple, anchors = build_temple(layout["templeBase"], rng)
    rig = build_rig(layout["templeBase"])
    skyline = build_skyline(rng)
    entries = []
    for name, b, module_anchors in (("Temple", temple, anchors), ("TempleRig", rig, []), ("Skyline", skyline, [])):
        triangles = b.finish(sharp_angle=math.radians(30.0))
        obj = b.to_object(ctx)
        if name == "Temple":
            selva.lightmap_unwrap(obj)
        mesh, _ = selva.export_module(ctx, obj, name)
        entries.append(selva.module_entry(name, mesh, triangles, BUDGETS[name], is_static=name == "Temple",
                                          anchors=module_anchors))
        print(f"[SelvaMegastructure] {name}: {triangles} triangles")
    selva.write_sidecar(ctx, "SelvaMegastructure", entries)


def wall(b, p0, p1, z0, z1, band, slots, outward, u_tile, u_start=0.0):
    """A vertical wall quad from p0 to p1 (x, y) between heights z0 and z1, mapped onto a band region with u tiling
    every `u_tile` meters (the band spans the atlas's full u, or its own u range repeated by tiling)."""
    length = math.dist(p0, p1)
    verts = [b.vert((p0[0], p0[1], z0)), b.vert((p1[0], p1[1], z0)), b.vert((p1[0], p1[1], z1)), b.vert((p0[0], p0[1], z1))]
    u0, u1 = u_start / u_tile, (u_start + length) / u_tile
    uvs = [(band[0] + u0 * (band[1] - band[0]), band[2]), (band[0] + u1 * (band[1] - band[0]), band[2]),
           (band[0] + u1 * (band[1] - band[0]), band[3]), (band[0] + u0 * (band[1] - band[0]), band[3])]
    b.face(verts, uvs, slots, facing=outward)


def on_wall(p0, p1, u, out, z):
    """The point `u` meters along the wall from p0, `out` meters in front of it, at height z; and the wall's frame
    (along, outward) as unit 2-vectors."""
    length = math.dist(p0, p1)
    d = ((p1[0] - p0[0]) / length, (p1[1] - p0[1]) / length)
    n = (d[1], -d[0])
    return (p0[0] + d[0] * u + n[0] * out, p0[1] + d[1] * u + n[1] * out, z), d, n


def frame_matrix(center, along, outward):
    """A matrix whose local x runs along the wall, y out of it and z up, at `center`."""
    return Matrix(((along[0], outward[0], 0.0, center[0]), (along[1], outward[1], 0.0, center[1]),
                   (0.0, 0.0, 1.0, center[2]), (0.0, 0.0, 0.0, 1.0)))


def build_temple(base, rng):
    """Nine terraces of framed walls (the facade, the frieze band and a glowing edge on top of each) with pilasters and
    a ledge, their terraces with air-conditioning units, the stairway up the front (+Y) with its glowing blocks, the
    summit temple and its roof comb, and the screen. Origin at the base's centre."""
    b = selva.Builder("Temple")
    for tier in range(TIERS):
        half = base * 0.5 - tier * TIER_STEP
        z0, z1 = tier * TIER_HEIGHT, (tier + 1) * TIER_HEIGHT
        top = z1 - FRIEZE_HEIGHT - EDGE_HEIGHT
        corners = [(-half, -half), (half, -half), (half, half), (-half, half)]
        for k in range(4):
            p0, p1 = corners[k], corners[(k + 1) % 4]
            # The wall's outward normal: this square is walked counter-clockwise, so the right of travel is outside.
            front = k == 2                     # the side at +Y
            if front:
                # The stairway splits the front wall into two halves.
                segments = [(p0, (STAIR_WIDTH * 0.5, half)), ((-STAIR_WIDTH * 0.5, half), p1)]
            else:
                segments = [(p0, p1)]
            for a, c in segments:
                mid = ((a[0] + c[0]) * 0.5, (a[1] + c[1]) * 0.5)
                outward = (mid[0], mid[1], 0.0) if not front else (0.0, 1.0, 0.0)
                u_start = math.dist(p0, a)
                wall(b, a, c, z0 - 0.2, top, FACADE, WINDOWS, outward, PLATE_TILE, u_start)
                wall(b, a, c, top, z1 - EDGE_HEIGHT, FRIEZE, FRIEZE_SLOT, outward, FRIEZE_TILE, u_start)
                wall(b, a, c, z1 - EDGE_HEIGHT, z1, EDGE, EDGES, outward, 2.0, u_start)
                frame_wall(b, a, c, z0, top, u_start)
        # The terrace on top of this tier, up to the next tier's wall, and what stands on it (the cranes' terrace keeps
        # its sides clear).
        inner = half - TIER_STEP if tier < TIERS - 1 else 0.0
        tread(b, half, inner, z1)
        if 1 <= tier < TIERS - 1:
            terrace_units(b, rng, half, inner, z1, sides=tier != CRANE_TIER)

    stairway(b, base)
    anchors = summit(b)
    screen_anchor = screen(b, base)
    return b, [anchors, screen_anchor]


def frame_wall(b, a, c, z0, top, u_start):
    """The frame standing out of a wall: a pilaster every PILASTER_STEP m (on the facade's columns) and a ledge along
    the middle slab."""
    # The tiers' squares are walked counter-clockwise, so on_wall's normal (right of travel) is always the outside.
    length = math.dist(a, c)
    u = math.ceil(u_start / PILASTER_STEP - 1e-6) * PILASTER_STEP - u_start
    height = top - (z0 - 0.2)
    while u <= length + 1e-6:
        center, d, n = on_wall(a, c, u, 0.15, z0 - 0.2 + height * 0.5)
        b.box(None, (0.32, 0.3, height), selva.stretch(STEEL), NONE, skip=("-y", "-z"), matrix=frame_matrix(center, d, n))
        u += PILASTER_STEP
    # The ledge at the middle slab (the facade draws it at 1.0–1.12 m above the wall's foot).
    z = z0 - 0.2 + 1.06
    start, d, n = on_wall(a, c, 0.0, 0.11, z)
    end = (start[0] + d[0] * length, start[1] + d[1] * length, z)
    b.beam(start, end, 0.22, 0.12, selva.along(LEDGE, LEDGE_TILE), NONE)


def tread(b, outer, inner, z):
    """The flat top of a tier: the ring between its edge (outer) and the next tier's wall (inner), galvanized decking
    running along each side; a full square of plain steel on top."""
    if inner <= 0.0:
        quad = [b.vert((-outer, -outer, z)), b.vert((outer, -outer, z)), b.vert((outer, outer, z)), b.vert((-outer, outer, z))]
        b.face(quad, [region(ROOF, 0, 0), region(ROOF, 1, 0), region(ROOF, 1, 1), region(ROOF, 0, 1)], NONE, facing=(0, 0, 1))
        return
    o, i = outer, inner
    for quad in (((-o, -o), (o, -o), (i, -i), (-i, -i)), ((o, -o), (o, o), (i, i), (i, -i)),
                 ((o, o), (-o, o), (-i, i), (i, i)), ((-o, o), (-o, -o), (-i, -i), (-i, i))):
        verts = [b.vert((x, y, z)) for x, y in quad]
        # u along the side (from its outer corner), v from the outer edge (0) to the inner (1).
        (ax, ay), (bx, by) = quad[0], quad[1]
        length = math.hypot(bx - ax, by - ay)
        dx, dy = (bx - ax) / length, (by - ay) / length
        uvs = []
        for k, (x, y) in enumerate(quad):
            along = (x - ax) * dx + (y - ay) * dy
            uvs.append((along / LEDGE_TILE, LEDGE[2] if k < 2 else LEDGE[3]))
        b.face(verts, uvs, NONE, facing=(0, 0, 1))


def terrace_units(b, rng, outer, inner, z, sides=True):
    """Air-conditioning units and vent stacks along the sides and back of a terrace (the front terraces stay clear)."""
    depth = outer - inner
    for side in (((1, 0), (-1, 0)) if sides else ()) + ((0, -1),):   # +X, −X, the back
        count = int(rng.integers(2, 5))
        for _ in range(count):
            along = rng.uniform(-inner + 1.0, inner - 1.0)
            w, d, h = rng.uniform(1.3, 2.2), rng.uniform(0.8, min(1.2, depth - 0.25)), rng.uniform(0.7, 1.1)
            across = outer - depth * 0.5
            if side[0] != 0:
                center = (side[0] * across, along, z + h * 0.5)
                size = (d, w, h)
            else:
                center = (along, side[1] * across, z + h * 0.5)
                size = (w, d, h)
            b.box(center, size, selva.stretch(VENT), NONE, skip=("-z",))
            if rng.random() < 0.5:                                  # a vent stack beside it
                stack = (center[0] + rng.uniform(-0.4, 0.4), center[1] + rng.uniform(-0.4, 0.4), z)
                b.beam(stack, (stack[0], stack[1], z + h + rng.uniform(0.5, 1.4)), 0.22, 0.22, selva.stretch(STEEL), NONE,
                       caps=True)


def stairway(b, base):
    """A sloped flight of treads on the front, from the ground to the top terrace; balustrades with glowing tops, and a
    glowing block either side of the stair at every tier's edge (the demo's magenta blocks)."""
    top_half = base * 0.5 - (TIERS - 1) * TIER_STEP
    run = base * 0.5 - top_half
    steps = TIERS * 6
    for i in range(steps):
        z0, z1 = TIERS * TIER_HEIGHT * i / steps, TIERS * TIER_HEIGHT * (i + 1) / steps
        y0, y1 = base * 0.5 + 0.6 - run * i / steps, base * 0.5 + 0.6 - run * (i + 1) / steps
        riser = [b.vert((-STAIR_WIDTH * 0.5, y0, z0)), b.vert((STAIR_WIDTH * 0.5, y0, z0)), b.vert((STAIR_WIDTH * 0.5, y0, z1)),
                 b.vert((-STAIR_WIDTH * 0.5, y0, z1))]
        if i % 3 == 2:                         # every third riser lit: lines of light up the flight
            b.face(riser, [region(EDGE, 0, 0.2), region(EDGE, 4, 0.2), region(EDGE, 4, 0.8), region(EDGE, 0, 0.8)], EDGES,
                   facing=(0, 1, 0))
        else:
            b.face(riser, [region(STAIR, 0, 0), region(STAIR, 1, 0), region(STAIR, 1, 0.3), region(STAIR, 0, 0.3)], NONE,
                   facing=(0, 1, 0))
        tread_ = [b.vert((-STAIR_WIDTH * 0.5, y0, z1)), b.vert((STAIR_WIDTH * 0.5, y0, z1)), b.vert((STAIR_WIDTH * 0.5, y1, z1)),
                  b.vert((-STAIR_WIDTH * 0.5, y1, z1))]
        b.face(tread_, [region(STAIR, 0, 0.3), region(STAIR, 1, 0.3), region(STAIR, 1, 1), region(STAIR, 0, 1)], NONE, facing=(0, 0, 1))
    for side in (-1.0, 1.0):                   # the stair's side walls (balustrades), glowing edges on top
        x = side * STAIR_WIDTH * 0.5
        rail = [b.vert((x, base * 0.5 + 0.6, 0.0)), b.vert((x, top_half, TIERS * TIER_HEIGHT)),
                b.vert((x, top_half, TIERS * TIER_HEIGHT + 0.5)), b.vert((x, base * 0.5 + 0.6, 0.5))]
        b.face(rail, [region(EDGE, 0, 0), region(EDGE, 4, 0), region(EDGE, 4, 1), region(EDGE, 0, 1)], EDGES, facing=(side, 0, 0))
    for tier in range(TIERS - 1):
        half = base * 0.5 - tier * TIER_STEP
        z = (tier + 1) * TIER_HEIGHT
        for side in (-1.0, 1.0):
            b.box((side * (STAIR_WIDTH * 0.5 + 0.9), half - 0.45, z + 0.3), (1.2, 0.7, 0.6), selva.stretch(EDGE), EDGES,
                  skip=("-z",))


def summit(b):
    """The summit temple (three lit doorways in its front, a plain roof) and the roof comb on its ridge; returns the
    comb's top centre."""
    z = TIERS * TIER_HEIGHT
    w, d, h = TEMPLE
    box_walls(b, (-w * 0.5, -d * 0.5, z), (w * 0.5, d * 0.5, z + h), front_band=DOOR)
    roof = [b.vert((-w * 0.5 - 0.4, -d * 0.5 - 0.4, z + h)), b.vert((w * 0.5 + 0.4, -d * 0.5 - 0.4, z + h)),
            b.vert((w * 0.5 + 0.4, d * 0.5 + 0.4, z + h)), b.vert((-w * 0.5 - 0.4, d * 0.5 + 0.4, z + h))]
    b.face(roof, [region(ROOF, 0, 0), region(ROOF, 1, 0), region(ROOF, 1, 1), region(ROOF, 0, 1)], NONE, facing=(0, 0, 1))
    cw, cd, ch = COMB_SIZE
    comb_z = z + h
    for sign in (1.0, -1.0):
        y = sign * cd * 0.5
        face = [b.vert((-cw * 0.5 * sign, y, comb_z)), b.vert((cw * 0.5 * sign, y, comb_z)),
                b.vert((cw * 0.5 * sign * 0.7, y, comb_z + ch)), b.vert((-cw * 0.5 * sign * 0.7, y, comb_z + ch))]
        b.face(face, [region(COMB, 0, 0), region(COMB, 1, 0), region(COMB, 0.85, 1), region(COMB, 0.15, 1)], EDGES,
               facing=(0, sign, 0))
    return (0.0, 0.0, comb_z + ch)


def box_walls(b, lo, hi, front_band):
    """The summit temple's walls: the doorways in front, framed facade with windows on the sides and back (two
    storeys of the facade's height)."""
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    front = [b.vert((x0, y1, z0)), b.vert((x1, y1, z0)), b.vert((x1, y1, z1)), b.vert((x0, y1, z1))]
    b.face(front, [region(front_band, 0, 0), region(front_band, 1, 0), region(front_band, 1, 1), region(front_band, 0, 1)],
           WINDOWS, facing=(0, 1, 0))
    for p0, p1, outward in (((x1, y1), (x1, y0), (1, 0, 0)), ((x1, y0), (x0, y0), (0, -1, 0)), ((x0, y0), (x0, y1), (-1, 0, 0))):
        storeys = max(1, round((z1 - z0) / WALL_H))
        for k in range(storeys):
            za, zb = z0 + (z1 - z0) * k / storeys, z0 + (z1 - z0) * (k + 1) / storeys
            wall(b, p0, p1, za, zb, FACADE, WINDOWS, outward, PLATE_TILE)


def screen(b, base):
    """The screen on the lowest tiers, right of the stair as seen from the deck: a steel case on the first terrace
    against the second tier's wall, its front dark glass in a lit frame. Returns its front centre (Unity sets the
    text there)."""
    x0, x1, z0, z1 = SCREEN_RECT
    wall_y = base * 0.5 - TIER_STEP
    depth = 0.35
    center = ((x0 + x1) * 0.5, wall_y + depth * 0.5, (z0 + z1) * 0.5)
    size = (x1 - x0, depth, z1 - z0)
    b.box(center, size, lambda key, w, h: selva.stretch(SCREEN)(key, w, h) if key == "+y" else selva.stretch(STEEL)(key, w, h),
          WINDOWS, skip=("-y",))
    return (center[0], wall_y + depth + 0.02, center[2])


# ---------------------------------------------------------------- the rig: cranes, masts, beacons

def build_rig(base):
    """Two lattice tower cranes on the sixth terrace, their jibs reaching out to the sides with loads hanging; four
    antenna masts on the top terrace's corners; a red beacon on every tier's outer corners."""
    b = selva.Builder("TempleRig")
    half = base * 0.5 - CRANE_TIER * TIER_STEP
    inner = half - TIER_STEP
    z = (CRANE_TIER + 1) * TIER_HEIGHT
    for side in (-1.0, 1.0):
        crane(b, (side * (inner + TIER_STEP * 0.5), -inner * 0.35, z), side)
    top_half = base * 0.5 - (TIERS - 1) * TIER_STEP
    top_z = TIERS * TIER_HEIGHT
    for sx, sy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        foot = (sx * (top_half - 0.6), sy * (top_half - 0.6), top_z)
        height = 7.0 if sy < 0 else 5.0
        b.beam(foot, (foot[0], foot[1], top_z + height), 0.14, 0.14, selva.stretch(STEEL), NONE)
        for k in range(3):                                      # guy-wire collars
            zc = top_z + height * (0.3 + 0.25 * k)
            b.box((foot[0], foot[1], zc), (0.3, 0.3, 0.08), selva.stretch(STEEL), NONE)
        b.box((foot[0], foot[1], top_z + height + 0.15), (0.3, 0.3, 0.3), selva.stretch(BEACON), BEACONS)
    for tier in range(TIERS):
        h = base * 0.5 - tier * TIER_STEP
        zt = (tier + 1) * TIER_HEIGHT
        for sx, sy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
            b.box((sx * (h - 0.15), sy * (h - 0.15), zt + 0.14), (0.24, 0.24, 0.24), selva.stretch(BEACON), BEACONS,
                  skip=("-z",))
    return b


def crane(b, foot, side):
    """A tower crane: a square lattice mast CRANE_HEIGHT m tall, a cab and an apex, a triangular jib reaching out on
    `side` (±X) and a counter-jib with its weights, tie bars, a trolley and a load hanging on its line."""
    steel = selva.stretch(STEEL)
    w = 1.4                                       # the mast's width
    panel = 1.6
    fx, fy, fz = foot
    chords = [(fx + sx * w * 0.5, fy + sy * w * 0.5) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for cx, cy in chords:
        b.beam((cx, cy, fz), (cx, cy, fz + CRANE_HEIGHT), 0.16, 0.16, steel, NONE)
    levels = int(CRANE_HEIGHT / panel)
    for level in range(levels + 1):
        zl = fz + min(level * panel, CRANE_HEIGHT)
        for k in range(4):
            (ax, ay), (bx, by) = chords[k], chords[(k + 1) % 4]
            b.beam((ax, ay, zl), (bx, by, zl), 0.08, 0.08, steel, NONE)
            if level < levels:
                zn = fz + min((level + 1) * panel, CRANE_HEIGHT)
                if (level + k) % 2 == 0:
                    b.beam((ax, ay, zl), (bx, by, zn), 0.07, 0.07, steel, NONE)
                else:
                    b.beam((bx, by, zl), (ax, ay, zn), 0.07, 0.07, steel, NONE)
    top = fz + CRANE_HEIGHT
    b.box((fx, fy, top + 0.6), (w + 0.4, w + 0.4, 1.2), steel, NONE)                  # the slewing ring and cab
    b.box((fx - side * 0.2, fy + w * 0.5 + 0.6, top + 0.9), (1.6, 1.1, 1.4), selva.stretch(VENT), WINDOWS)
    apex = (fx, fy, top + 6.0)
    for cx, cy in chords:
        b.beam((cx, cy, top + 1.2), apex, 0.12, 0.12, steel, NONE)
    b.box((apex[0], apex[1], apex[2] + 0.2), (0.35, 0.35, 0.35), selva.stretch(BEACON), BEACONS)

    # The jib: a triangular truss (two bottom chords, one top) out to `side`.
    jib = 24.0
    jz = top + 1.2
    y0, y1 = fy - 0.5, fy + 0.5
    end_x = fx + side * jib
    b.beam((fx, y0, jz), (end_x, y0, jz), 0.1, 0.1, steel, NONE)
    b.beam((fx, y1, jz), (end_x, y1, jz), 0.1, 0.1, steel, NONE)
    b.beam((fx, fy, jz + 1.0), (end_x, fy, jz + 0.4), 0.1, 0.1, steel, NONE)
    segments = int(jib / panel)
    for s in range(segments):
        xa, xb = fx + side * s * panel, fx + side * (s + 1) * panel
        za, zb = jz + 1.0 - 0.6 * s / segments, jz + 1.0 - 0.6 * (s + 1) / segments
        b.beam((xa, y0, jz), (xb, y1, jz), 0.06, 0.06, steel, NONE)                    # the floor's zigzag
        b.beam((xa, y0, jz), (xb, fy, zb), 0.06, 0.06, steel, NONE)                    # the sides' zigzags
        b.beam((xa, y1, jz), (xb, fy, zb), 0.06, 0.06, steel, NONE)
        b.beam((xb, y0, jz), (xb, y1, jz), 0.05, 0.05, steel, NONE)
    # The counter-jib, its weights and the tie bars from the apex.
    counter = -side * 8.0
    b.beam((fx, y0, jz), (fx + counter, y0, jz), 0.12, 0.12, steel, NONE)
    b.beam((fx, y1, jz), (fx + counter, y1, jz), 0.12, 0.12, steel, NONE)
    for k in range(5):
        xk = fx + counter * (k + 1) / 5.0
        b.beam((xk, y0, jz), (xk, y1, jz), 0.08, 0.08, steel, NONE)
    b.box((fx + counter * 0.85, fy, jz - 0.9), (2.2, 1.6, 1.8), selva.stretch(ROOF), NONE)
    b.beam(apex, (end_x, fy, jz + 0.4), 0.05, 0.05, steel, NONE)
    b.beam(apex, (fx + side * jib * 0.55, fy, jz + 0.7), 0.05, 0.05, steel, NONE)
    b.beam(apex, (fx + counter, fy, jz), 0.05, 0.05, steel, NONE)
    b.box((end_x, fy, jz + 0.6), (0.3, 0.3, 0.3), selva.stretch(BEACON), BEACONS)
    for k in range(1, 4):                                          # obstruction lights along the jib's top chord
        xk = fx + side * jib * k / 4.0
        b.box((xk, fy, jz + 1.0 - 0.6 * k / 4.0 + 0.2), (0.22, 0.22, 0.22), selva.stretch(BEACON), BEACONS)
    # The trolley, the line and the load: a container swinging over the terrace below.
    tx = fx + side * jib * 0.7
    b.box((tx, fy, jz - 0.25), (1.0, 1.2, 0.4), steel, NONE)
    hook = jz - 9.0
    b.beam((tx, fy, jz - 0.45), (tx, fy, hook), 0.04, 0.04, steel, NONE)
    b.box((tx, fy, hook - 0.75), (3.0, 1.3, 1.4), selva.stretch(VENT), NONE)


# ---------------------------------------------------------------- the skyline

def build_skyline(rng):
    """About 32 towers 150–260 m out all around: lower ones (55–95 m) within ±40° of the temple's bearing so the temple
    keeps the sky, taller ones (80–150 m) elsewhere. Each is a stack of setback blocks with window bands, a glowing crown
    at the top of every block, neon strips on some corners, and a mast with a beacon on the roof."""
    b = selva.Builder("Skyline")
    placed = []
    while len(placed) < 28:
        azimuth = rng.uniform(-180.0, 180.0)
        if abs(azimuth) > 150.0 and rng.random() < 0.5:
            continue                                           # thinner behind the player
        front = abs(azimuth) < 40.0
        distance = rng.uniform(190.0, 260.0) if front else rng.uniform(150.0, 260.0)
        cx, cy = distance * math.sin(math.radians(azimuth)), distance * math.cos(math.radians(azimuth))
        half = rng.uniform(7.0, 14.0)
        if any(math.hypot(cx - px, cy - py) < half + ph + 10.0 for px, py, ph in placed):
            continue
        placed.append((cx, cy, half))
        height = rng.uniform(35.0, 65.0) if front else rng.uniform(70.0, 140.0)
        tower(b, rng, cx, cy, half, height)
    return b


def tower(b, rng, cx, cy, half, height):
    """One skyline tower from 2 m below the ground: 1–3 setback blocks (the first about 60 % of the height), each
    with window bands and a crown; a neon strip down the first block's corners on some."""
    z = -2.0
    blocks = int(rng.integers(1, 4))
    tops = {1: [1.0], 2: [rng.uniform(0.55, 0.7), 1.0], 3: [rng.uniform(0.5, 0.6), rng.uniform(0.72, 0.85), 1.0]}[blocks]
    strips = rng.random() < 0.4
    for block in range(blocks):
        top = -2.0 + height * tops[block]
        corners = [(cx - half, cy - half), (cx + half, cy - half), (cx + half, cy + half), (cx - half, cy + half)]
        offset = rng.uniform(0.0, TOWER_TILE)
        for j in range(4):
            p0, p1 = corners[j], corners[(j + 1) % 4]
            outward = ((p0[0] + p1[0]) * 0.5 - cx, (p0[1] + p1[1]) * 0.5 - cy, 0.0)
            out_len = math.hypot(outward[0], outward[1])
            nx, ny = outward[0] / out_len, outward[1] / out_len
            storey = z
            while storey < top - 1.01:                 # one quad per storey band, so the windows keep their size
                upper = min(storey + STOREY, top - 1.0)
                verts = [b.vert((p0[0], p0[1], storey)), b.vert((p1[0], p1[1], storey)), b.vert((p1[0], p1[1], upper)),
                         b.vert((p0[0], p0[1], upper))]
                u0, u1 = offset / TOWER_TILE, (offset + 2.0 * half) / TOWER_TILE
                h = (upper - storey) / STOREY
                b.face(verts, [region(TOWER, u0, 0), region(TOWER, u1, 0), region(TOWER, u1, h), region(TOWER, u0, h)],
                       WINDOWS, facing=outward)
                storey = upper
            wall(b, p0, p1, top - 1.0, top, EDGE, CROWNS, outward, 2.0)        # the crown: a glowing band
            if strips and block == 0:
                # A neon strip down this corner, a hand's width proud of the facade.
                ox, oy = nx * 0.15, ny * 0.15
                k = 0.6 / math.dist(p0, p1)
                q0 = (p0[0] + ox, p0[1] + oy)
                q1 = (p0[0] + (p1[0] - p0[0]) * k + ox, p0[1] + (p1[1] - p0[1]) * k + oy)
                strip = [b.vert((q0[0], q0[1], z)), b.vert((q1[0], q1[1], z)), b.vert((q1[0], q1[1], top - 1.0)),
                         b.vert((q0[0], q0[1], top - 1.0))]
                b.face(strip, [region(EDGE, 0, 0.5), region(EDGE, 0.1, 0.5), region(EDGE, 0.1, 0.5), region(EDGE, 0, 0.5)],
                       CROWNS, facing=outward)
        roof = [b.vert((cx - half, cy - half, top)), b.vert((cx + half, cy - half, top)), b.vert((cx + half, cy + half, top)),
                b.vert((cx - half, cy + half, top))]
        b.face(roof, [region(ROOF, 0, 0), region(ROOF, 1, 0), region(ROOF, 1, 1), region(ROOF, 0, 1)], NONE, facing=(0, 0, 1))
        z = top
        half *= rng.uniform(0.6, 0.85)
    mast = rng.uniform(6.0, 16.0)
    b.beam((cx, cy, z), (cx, cy, z + mast), 0.5, 0.5, selva.stretch(STEEL), NONE)
    b.box((cx, cy, z + mast + 0.6), (1.2, 1.2, 1.2), selva.stretch(BEACON), BEACONS)
    for k in range(int(rng.integers(0, 3))):                     # rooftop beacons at corners
        sx, sy = (-1, 1)[k % 2], (-1, 1)[(k // 2) % 2]
        b.box((cx + sx * half * 0.8, cy + sy * half * 0.8, z + 0.5), (0.9, 0.9, 0.9), selva.stretch(BEACON), BEACONS)


# ---------------------------------------------------------------- the SelvaMegastructure atlas

def megastructure_maps(ctx, rng):
    n = MAP
    albedo = np.full((n, n, 3), 0.03)
    emissive = np.zeros((n, n, 3))
    height = np.zeros((n, n))
    roughness = np.full((n, n), 0.45)
    metallic = np.full((n, n), 0.9)
    grime = selva.spectral_noise((n, n), rng, beta=2.4, low_cut=4.0)
    streaks = selva.spectral_noise((n, n), rng, beta=2.2, low_cut=3.0, stretch=(1.0, 10.0))
    # The weathering's own generator: `rng` goes on to build the temple and the skyline, so its sequence stays as it was.
    detail = np.random.default_rng(SEED + 1)
    fine = selva.spectral_noise((n, n), detail, beta=1.2, low_cut=24.0)
    blotch = selva.spectral_noise((n, n), detail, beta=1.8, low_cut=10.0)

    def area(r):
        """The region's pixel window (rows, cols) and its local s (across) and t (up) in 0..1."""
        j0, j1 = int(round(r[2] * n)), int(round(r[3] * n))
        i0, i1 = int(round(r[0] * n)), int(round(r[1] * n))
        s = (np.arange(i1 - i0) + 0.5) / (i1 - i0)
        t = (np.arange(j1 - j0) + 0.5) / (j1 - j0)
        S, T = np.meshgrid(s, t)
        return (slice(j0, j1), slice(i0, i1)), S, T

    warm, cyan = np.array([1.0, 0.72, 0.42]), np.array([0.38, 0.86, 1.0])

    def slits(maps, xs, ys, rows, bays, bay_width, slit_h, lengths, gaps, lit_share):
        """Rows of short window slits inside each bay of a facade, after the demo's windows_emissive: xs and ys are the
        region's column and row positions in meters; rows the slits' centre heights; random lengths and gaps, some lit
        cyan or warm at varied brightness, the rest dark glass; now and then a bay's row louvred instead."""
        a, e, rgh, met, hgt = maps
        for yc in rows:
            r0, r1 = np.searchsorted(ys, yc - slit_h * 0.5), np.searchsorted(ys, yc + slit_h * 0.5)
            for bay in range(bays):
                x = bay * bay_width + 0.12
                end = (bay + 1) * bay_width - 0.12
                if rng.random() < 0.12:                          # a louvred bay: no glass on this row
                    c0, c1 = np.searchsorted(xs, x), np.searchsorted(xs, end)
                    lines = (np.mod(ys[r0:r1] * 40.0, 1.0) < 0.5)[:, None]
                    a[r0:r1, c0:c1] = np.where(lines[..., None], 0.06, a[r0:r1, c0:c1])
                    hgt[r0:r1, c0:c1] = np.where(lines, 0.3, hgt[r0:r1, c0:c1])
                    continue
                while x < end - 0.1:
                    x += rng.uniform(*gaps)
                    length = min(rng.uniform(*lengths), end - x)
                    if length < 0.1:
                        break
                    c0, c1 = np.searchsorted(xs, x), np.searchsorted(xs, x + length)
                    window = (slice(r0, r1), slice(c0, c1))
                    a[window] = 0.012
                    rgh[window] = 0.08
                    met[window] = 0.0
                    hgt[window] = -0.4
                    if rng.random() < lit_share:
                        colour = warm if rng.random() < 0.6 else cyan
                        e[window] = colour * rng.uniform(0.55, 1.0)
                        a[window] = colour * 0.08
                    x += length

    # Tier walls (FACADE): a steel frame (columns every BAY m, three slabs), six rows of slits between, grime streaks
    # below the slabs. X across PLATE_TILE m, Y up WALL_H m.
    win, S, T = area(FACADE)
    X, Y = S * PLATE_TILE, T * WALL_H
    a = (0.014 + 0.012 * grime[win])[..., None] * np.array([1.0, 1.0, 1.08])
    a = a * (0.75 + 0.5 * streaks[win])[..., None]
    e = np.zeros(a.shape)
    rgh = np.full(X.shape, 0.55)
    met = np.full(X.shape, 0.6)
    hgt = np.zeros(X.shape)
    slits((a, e, rgh, met, hgt), X[0], Y[:, 0], FACADE_ROWS, int(PLATE_TILE / BAY), BAY, SLIT_H,
          (0.15, 0.6), (0.03, 0.1), 0.55)
    column = np.abs(np.mod(X + 0.07, BAY) - 0.07) < 0.07
    slab = (Y < 0.2) | (np.abs(Y - 1.06) < 0.06) | (Y > WALL_H - 0.06)
    frame = column | slab
    a[frame] = (0.15 + 0.06 * grime[win][frame])[:, None] * np.array([1.0, 1.0, 1.04])
    e[frame] = 0.0
    rgh[frame] = 0.5
    met[frame] = 0.85
    hgt[frame] = 0.8
    seams = (np.abs(np.mod(X, 0.75) - 0.375) > 0.37) & ~frame
    hgt[seams] -= 0.3
    # Weathering: each cladding panel its own shade, soot and water running down from the slits' sills and the slabs,
    # rust weeping from the slabs' bolts, the frame's arrises worn bright.
    panel = (np.floor(X / 0.75) * 7.0 + np.floor(Y / 1.06) * 3.0).astype(np.int64)
    shade = selva.ids_random(panel, detail, 64)
    sills = ((hgt < -0.2) & ~frame).astype(np.float64)
    sills = sills - np.roll(sills, 1, axis=0) * sills       # a slit's bottom row
    soot = selva.run_down(np.clip(sills, 0.0, 1.0) + 0.6 * (slab & (Y > 0.2)), 70.0, wrap=False)
    soot = soot * (0.4 + 0.8 * fine[win]) * (~frame)
    bolts = slab & (np.abs(np.mod(X, 0.375) - 0.19) < 0.012) & (np.abs(np.mod(Y, 1.06) - 1.06) < 0.05)
    weep = selva.run_down(bolts.astype(np.float64) * (shade > 0.5), 90.0, wrap=False) * (1.0 - frame) * 0.8
    wear = np.clip(selva.convexity(hgt, (1.0, 1.0), 3.0, wrap=(True, False)) * (0.4 + 0.8 * fine[win]) - 0.35, 0.0, 1.0)
    glass = (e.max(axis=2) > 0.0) | (rgh < 0.1)
    cladding = ~frame & ~glass
    a[cladding] *= (0.85 + 0.3 * shade[cladding])[:, None]
    a = a * (1.0 - 0.5 * soot[..., None] * ~glass[..., None])
    a = a * (1.0 - weep[..., None] * 0.6) + np.array([0.12, 0.05, 0.02]) * weep[..., None] * 0.6
    a = a * (1.0 - wear[..., None]) + np.array([0.32, 0.33, 0.35]) * wear[..., None]
    rgh = np.where(glass, rgh, rgh + 0.2 * soot + 0.2 * weep - 0.15 * wear)
    albedo[win], emissive[win], roughness[win], metallic[win], height[win] = a, e, rgh, met, hgt

    # The frieze band: the marimba's brocade in its own colours.
    win, S, T = area(FRIEZE)
    rows, cols = S.shape
    glow, cover = brocade.draw(n // FRIEZE_REPEAT, rows)
    glow, cover = np.tile(glow, (1, FRIEZE_REPEAT, 1)), np.tile(cover, (1, FRIEZE_REPEAT))
    emissive[win] = glow
    albedo[win] = 0.03 * (1.0 - cover[..., None]) + cover[..., None] * (0.04 + glow * 0.2)
    height[win] = -0.3 * cover

    # The edge strip: a glowing core between steel lips.
    win, S, T = area(EDGE)
    core = np.exp(-((T - 0.5) / 0.22) ** 2)
    emissive[win] = core[..., None] * np.ones(3)
    albedo[win] = 0.08

    # Ledges and terraces (LEDGE): galvanized decking, plates LEDGE_TILE m long with bolts, scuffed.
    win, S, T = area(LEDGE)
    X = S * LEDGE_TILE
    plate = np.abs(np.mod(X, 1.0) - 0.5) > 0.49
    bolt = (np.hypot(np.mod(X, 0.25) - 0.125, (T - 0.5) * 0.3) < 0.02)
    f1, f2, index = selva.cells(S.shape, (int(LEDGE_TILE / 0.02), 4), detail)
    spangle = selva.ids_random(index, detail)
    scuff = selva.smoothstep(0.6, 0.85, blotch[win])
    albedo[win] = ((0.11 + 0.06 * grime[win] + 0.03 * streaks[win] + 0.025 * (spangle - 0.5) + 0.04 * scuff)[..., None]
                   * np.array([1.0, 1.02, 1.04]))
    roughness[win] = 0.42 + 0.2 * grime[win] + 0.08 * (spangle - 0.5) - 0.12 * scuff
    metallic[win] = 0.9
    height[win] = -0.5 * plate + 0.4 * bolt + 0.06 * spangle

    # Skyline facades (TOWER): floors every 3 m with a slab line, mullions every 4 m, rows of slits between.
    win, S, T = area(TOWER)
    X, Y = S * TOWER_TILE, T * STOREY
    a = (0.022 + 0.015 * grime[win])[..., None] * np.ones(3)
    e = np.zeros(a.shape)
    rgh = np.full(X.shape, 0.5)
    met = np.full(X.shape, 0.6)
    hgt = np.zeros(X.shape)
    rows_ = [f * 3.0 + y for f in range(4) for y in (0.95, 1.85)]
    slits((a, e, rgh, met, hgt), X[0], Y[:, 0], rows_, int(TOWER_TILE / 4.0), 4.0, 0.42, (0.6, 1.8), (0.1, 0.4), 0.33)
    frame = (np.abs(np.mod(X + 0.15, 4.0) - 0.15) < 0.15) | (np.abs(np.mod(Y, 3.0) - 0.15) < 0.15)
    a[frame] = 0.05
    e[frame] = 0.0
    hgt[frame] = 0.6
    albedo[win], emissive[win], roughness[win], metallic[win], height[win] = a, e, rgh, met, hgt

    # Stair treads: worn steel with tread grooves.
    win, S, T = area(STAIR)
    grooves = np.abs(np.mod(T * 12.0, 1.0) - 0.5) < 0.12
    trodden = selva.smoothstep(0.35, 0.05, np.abs(S - 0.5)) * (0.6 + 0.4 * fine[win])   # worn down the middle
    albedo[win] = ((0.06 + 0.03 * grime[win]) * (1.0 + 0.8 * trodden * ~grooves))[..., None] * np.ones(3)
    albedo[win] = albedo[win] * (1.0 - 0.4 * grooves)[..., None]
    roughness[win] = 0.55 - 0.2 * trodden
    height[win] = -0.3 * grooves

    # The roof comb: an openwork of nested rhombi (dark where open, the lattice lit).
    win, S, T = area(COMB)
    q = np.abs(np.mod(S * 6.0, 1.0) - 0.5) + np.abs(np.mod(T * 5.0, 1.0) - 0.5)
    lattice = (np.abs(q - 0.45) < 0.05) | (np.abs(q - 0.25) < 0.04) | (q < 0.06)
    a = np.full(S.shape + (3,), 0.01)
    a[lattice] = 0.12
    e = np.zeros(S.shape + (3,))
    e[lattice] = 0.8
    albedo[win], emissive[win] = a, e

    # Doorways: three warm-lit openings in the summit temple's front.
    win, S, T = area(DOOR)
    door = (np.abs(np.mod(S * 3.0, 1.0) - 0.5) < 0.18) & (T < 0.62)
    a = np.full(S.shape + (3,), 0.05)
    a[door] = 0.02
    e = np.zeros(S.shape + (3,))
    e[door] = np.array([1.0, 0.75, 0.45])
    albedo[win], emissive[win] = a, e

    # Plain steel for roofs.
    win, S, T = area(ROOF)
    roof_seam = (np.abs(np.mod(S * 4.0, 1.0) - 0.5) > 0.485) | (np.abs(np.mod(T * 4.0, 1.0) - 0.5) > 0.485)
    rust = selva.smoothstep(0.62, 0.8, blotch[win]) * (0.5 + 0.5 * fine[win])
    pond = selva.smoothstep(0.55, 0.75, grime[win])            # where rain has stood and dried
    roof = (0.05 + 0.03 * grime[win])[..., None] * np.ones(3) * (1.0 - 0.3 * pond[..., None])
    roof = roof * (1.0 - rust[..., None]) + np.array([0.11, 0.05, 0.022]) * rust[..., None]
    albedo[win] = roof * (1.0 - 0.5 * roof_seam)[..., None]
    roughness[win] = 0.55 + 0.25 * rust - 0.2 * pond
    metallic[win] = 0.9 - 0.6 * rust
    height[win] = -0.4 * roof_seam + 0.15 * rust

    # An air-conditioning unit's side: a panel with louvres in its lower half and a round fan grille above, bolted
    # corners, grime.
    win, S, T = area(VENT)
    louvre = (T < 0.45) & (T > 0.08) & (S > 0.08) & (S < 0.92) & (np.mod(T * 30.0, 1.0) < 0.45)
    r = np.hypot(S - 0.5, (T - 0.72) * 1.0)
    grille = (r < 0.2) & (np.mod(r * 60.0, 1.0) < 0.5)
    rim = np.abs(r - 0.2) < 0.015
    edge = (S < 0.03) | (S > 0.97) | (T < 0.03) | (T > 0.97)
    a = (0.14 + 0.05 * grime[win] - 0.05 * streaks[win])[..., None] * np.array([0.95, 1.0, 1.0])
    a[louvre | grille] *= 0.35
    soot = selva.run_down((louvre | grille).astype(np.float64), 30.0, wrap=False) * ~(louvre | grille) * (0.5 + 0.5 * fine[win])
    a = a * (1.0 - 0.45 * soot[..., None])
    albedo[win] = a
    roughness[win] = 0.5 + 0.2 * soot
    metallic[win] = 0.7
    height[win] = -0.5 * (louvre | grille) + 0.5 * (rim | edge)

    # Painted structural steel: dark grey paint chipped through grey primer to bright metal, the bigger chips rusting
    # and their rust running down the paint.
    win, S, T = area(STEEL)
    chip_field = 0.7 * grime[win] + 0.3 * fine[win]
    primer = chip_field > 0.66
    chips = chip_field > 0.70
    rusty = chips & (blotch[win] > 0.5)
    run = selva.run_down(rusty.astype(np.float64), 80.0, wrap=False) * (0.5 + 0.5 * streaks[win]) * ~chips
    rust = ((streaks[win] > 0.62) & (grime[win] > 0.45)) | (run > 0.35)
    a = np.full(S.shape + (3,), 0.075) * (0.9 + 0.2 * fine[win])[..., None]
    a[primer] = 0.14
    a[chips] = 0.22
    a[rust] = np.array([0.16, 0.07, 0.03])
    a[rusty] = np.array([0.12, 0.05, 0.02])
    albedo[win] = a
    roughness[win] = np.where(chips & ~rusty, 0.3, np.where(rust | rusty, 0.8, 0.6))
    metallic[win] = np.where(chips & ~rusty, 1.0, 0.3)
    height[win] = -0.2 * chips - 0.05 * primer + 0.1 * rusty

    # The screen: dark glass with faint scan lines, a lit chartreuse frame (the demo's CEIBA·NET sign).
    win, S, T = area(SCREEN)
    frame = (S < 0.05) | (S > 0.95) | (T < 0.05) | (T > 0.95)
    inner = ((S > 0.07) & (S < 0.93) & ((np.abs(T - 0.07) < 0.008) | (np.abs(T - 0.93) < 0.008)))
    a = np.full(S.shape + (3,), 0.01)
    e = np.zeros(S.shape + (3,))
    e[~frame] = np.array([0.02, 0.03, 0.02]) * (np.mod(T[~frame] * 160.0, 1.0) < 0.5)[:, None]
    e[frame | inner] = np.array([0.82, 0.95, 0.25])
    a[frame] = 0.1
    albedo[win], emissive[win] = a, e
    roughness[win] = np.where(frame, 0.5, 0.08)
    metallic[win] = 0.0

    # Beacons: red lamps.
    win, S, T = area(BEACON)
    emissive[win] = np.array([1.0, 0.1, 0.05])
    albedo[win] = np.array([0.3, 0.05, 0.03])

    # Occlusion from the relief, region by region (the bands tile across, the corner regions don't).
    occlusion = np.ones((n, n))
    for r in (FACADE, FRIEZE, EDGE, LEDGE, TOWER, STAIR, COMB, DOOR, ROOF, VENT, STEEL, SCREEN, BEACON):
        win, _, _ = area(r)
        tiles = (True, False) if r[0] == 0.0 and r[1] == 1.0 else False
        occlusion[win] = selva.occlusion(height[win], (1.0, 1.0), radii_mm=(2.0, 6.0, 18.0), strength=0.75, wrap=tiles)
    albedo *= (0.85 + 0.15 * occlusion)[..., None]

    texel = (1.0, 1.0)
    selva.save_map(ctx, "SelvaMegastructure", "Albedo", albedo)
    selva.save_map(ctx, "SelvaMegastructure", "Normal", selva.normal_map(height, texel, wrap=False))
    selva.save_map(ctx, "SelvaMegastructure", "ORM", np.stack([occlusion, np.clip(roughness, 0.05, 1.0), metallic], axis=2))
    selva.save_map(ctx, "SelvaMegastructure", "Emissive", emissive)
