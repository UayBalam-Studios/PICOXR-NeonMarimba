"""Selva temple-megastructure and skyline (PRD GM-20, Phase 10). The temple at (0, 0, 60), 40 × 40 m at its base and
45 m tall, takes the form of the Lacandon region's temples (Yaxchilán, Bonampak): nine stepped terraces with a broad
central stairway up the front, and on the summit a temple of three doorways under a tall roof comb (crestería) — built
as an industrial megastructure from the reference demo: steel plating, rows of lit windows, magenta edges along every
tier. A Chiapas brocade frieze (the marimba's BE CHON and PEJEL, _brocade.py) runs along each tier's upper band, and the
roof comb is an openwork of rhombi. The skyline's towers stand 150–230 m out, ±60° behind the temple, 30–75 m tall, with
sparse window grids and red beacons; the temple is seen through the demo's thinner megastructure fog (× 0.4), the
skyline through the full fog, so it stays a silhouette.

Modules (one 2048² atlas, SelvaMegastructure):
- Temple (AR_Megastructure: slots 1 windows (rms, safe), 2 edges (low, safe; Surge floods them in the KeyColor),
  3 the frieze (presence, safe)), front toward Blender +Y; Unity turns it to face the deck. Its anchor is the roof
  comb's top centre, where the Surge lasers start.
- Skyline (AR_Skyline: slots 1 windows (rms, safe), 2 beacons (onset)), in world space around the origin."""

import math

import numpy as np

import _brocade as brocade
import _selva as selva
import nm_blender as nm

SEED = 3108
MAP = 2048

# The atlas: (u0, u1, v0, v1). Whatever tiles along a wall spans the full width, so u can run on past 1.
PLATE = (0.000, 1.000, 0.625, 1.000)      # tier walls: plating with a row of windows, PLATE_TILE m per repeat
FRIEZE = (0.000, 1.000, 0.5625, 0.625)    # the brocade band: FRIEZE_REPEAT tiles of the frieze per repeat
EDGE = (0.000, 1.000, 0.53125, 0.5625)    # the glowing edge strip
TOWER = (0.000, 1.000, 0.250, 0.53125)    # skyline facades: one storey band of windows, TOWER_TILE m per repeat
STAIR = (0.000, 0.250, 0.000, 0.250)      # stair treads
COMB = (0.250, 0.500, 0.000, 0.250)       # the roof comb's openwork
DOOR = (0.500, 0.625, 0.000, 0.250)       # the summit temple's doorways (lit)
ROOF = (0.625, 0.875, 0.000, 0.250)       # plain steel
BEACON = (0.875, 1.000, 0.000, 0.250)     # a beacon's lamp

WINDOWS, EDGES, FRIEZE_SLOT, BEACONS = (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0), (0.0, 1.0, 0.0)
NONE = (0.0, 0.0, 0.0)

TIERS = 9
TIER_HEIGHT = 3.0
TIER_STEP = 1.6              # each tier's inset on every side
FRIEZE_HEIGHT = 0.9          # the brocade band at the top of each tier wall
EDGE_HEIGHT = 0.18
STAIR_WIDTH = 8.0
PLATE_TILE = 6.0             # meters of wall per PLATE repeat
FRIEZE_REPEAT = 4            # frieze tiles per atlas width (512 × 128 px each)
FRIEZE_TILE = FRIEZE_REPEAT * FRIEZE_HEIGHT * brocade.TILE_MM[0] / brocade.TILE_MM[1]
TOWER_TILE = 40.0            # meters of facade per TOWER repeat
STOREY = 12.0                # meters of facade per TOWER band (vertically)
TEMPLE = (14.0, 8.0, 6.0)    # the summit temple: width, depth, height
COMB_SIZE = (12.0, 1.2, 10.0)
BUDGETS = {"Temple": 25000, "Skyline": 15000}


def region(r, s, t):
    return r[0] + (r[1] - r[0]) * s, r[2] + (r[3] - r[2]) * t


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    megastructure_maps(ctx, rng)
    layout = selva.layout()

    temple, comb_top = build_temple(layout["templeBase"])
    skyline = build_skyline(rng)
    entries = []
    for name, b, anchors in (("Temple", temple, [comb_top]), ("Skyline", skyline, [])):
        triangles = b.finish(sharp_angle=math.radians(30.0))
        obj = b.to_object(ctx)
        if name == "Temple":
            selva.lightmap_unwrap(obj)
        mesh, _ = selva.export_module(ctx, obj, name)
        entries.append(selva.module_entry(name, mesh, triangles, BUDGETS[name], is_static=name == "Temple", anchors=anchors))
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


def build_temple(base):
    """Nine terraces of steel walls (plating with windows, the frieze band and a glowing edge on top of each), their
    treads, the stairway up the front (+Y), the summit temple and its roof comb. Origin at the base's centre."""
    b = selva.Builder("Temple")
    for tier in range(TIERS):
        half = base * 0.5 - tier * TIER_STEP
        z0, z1 = tier * TIER_HEIGHT, (tier + 1) * TIER_HEIGHT
        corners = [(-half, -half), (half, -half), (half, half), (-half, half)]
        for k in range(4):
            p0, p1 = corners[k], corners[(k + 1) % 4]
            mid = ((p0[0] + p1[0]) * 0.5, (p0[1] + p1[1]) * 0.5)
            outward = (mid[0], mid[1], 0.0)
            front = k == 2                     # the side at +Y
            if front:
                # The stairway splits the front wall into two halves.
                segments = [(p0, (STAIR_WIDTH * 0.5, half)), ((-STAIR_WIDTH * 0.5, half), p1)]
            else:
                segments = [(p0, p1)]
            for a, c in segments:
                wall(b, a, c, z0 - 0.2, z1 - FRIEZE_HEIGHT - EDGE_HEIGHT, PLATE, WINDOWS, outward, PLATE_TILE)
                wall(b, a, c, z1 - FRIEZE_HEIGHT - EDGE_HEIGHT, z1 - EDGE_HEIGHT, FRIEZE, FRIEZE_SLOT, outward, FRIEZE_TILE)
                wall(b, a, c, z1 - EDGE_HEIGHT, z1, EDGE, EDGES, outward, 2.0)
        # The tread on top of this tier, up to the next tier's wall (a frame of four quads around the next tier).
        inner = half - TIER_STEP if tier < TIERS - 1 else 0.0
        tread(b, half, inner, z1)

    # The stairway: a sloped flight of treads on the front, from the ground to the top terrace.
    top_half = base * 0.5 - (TIERS - 1) * TIER_STEP
    run = base * 0.5 - top_half
    steps = TIERS * 6
    for i in range(steps):
        z0, z1 = TIERS * TIER_HEIGHT * i / steps, TIERS * TIER_HEIGHT * (i + 1) / steps
        y0, y1 = base * 0.5 + 0.6 - run * i / steps, base * 0.5 + 0.6 - run * (i + 1) / steps
        riser = [b.vert((-STAIR_WIDTH * 0.5, y0, z0)), b.vert((STAIR_WIDTH * 0.5, y0, z0)), b.vert((STAIR_WIDTH * 0.5, y0, z1)),
                 b.vert((-STAIR_WIDTH * 0.5, y0, z1))]
        b.face(riser, [region(STAIR, 0, 0), region(STAIR, 1, 0), region(STAIR, 1, 0.3), region(STAIR, 0, 0.3)], NONE, facing=(0, 1, 0))
        tread_ = [b.vert((-STAIR_WIDTH * 0.5, y0, z1)), b.vert((STAIR_WIDTH * 0.5, y0, z1)), b.vert((STAIR_WIDTH * 0.5, y1, z1)),
                  b.vert((-STAIR_WIDTH * 0.5, y1, z1))]
        b.face(tread_, [region(STAIR, 0, 0.3), region(STAIR, 1, 0.3), region(STAIR, 1, 1), region(STAIR, 0, 1)], NONE, facing=(0, 0, 1))
    for side in (-1.0, 1.0):                   # the stair's side walls (balustrades), glowing edges on top
        x = side * STAIR_WIDTH * 0.5
        rail = [b.vert((x, base * 0.5 + 0.6, 0.0)), b.vert((x, top_half, TIERS * TIER_HEIGHT)),
                b.vert((x, top_half, TIERS * TIER_HEIGHT + 0.5)), b.vert((x, base * 0.5 + 0.6, 0.5))]
        b.face(rail, [region(EDGE, 0, 0), region(EDGE, 4, 0), region(EDGE, 4, 1), region(EDGE, 0, 1)], EDGES, facing=(side, 0, 0))

    # The summit temple: three lit doorways in its front, a plain roof, and the roof comb on its ridge.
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
    return b, (0.0, 0.0, comb_z + ch)


def tread(b, outer, inner, z):
    """The flat top of a tier: the ring between its edge (outer) and the next tier's wall (inner); a full square on top."""
    if inner <= 0.0:
        quad = [b.vert((-outer, -outer, z)), b.vert((outer, -outer, z)), b.vert((outer, outer, z)), b.vert((-outer, outer, z))]
        b.face(quad, [region(ROOF, 0, 0), region(ROOF, 1, 0), region(ROOF, 1, 1), region(ROOF, 0, 1)], NONE, facing=(0, 0, 1))
        return
    o, i = outer, inner
    for quad in (((-o, -o), (o, -o), (i, -i), (-i, -i)), ((o, -o), (o, o), (i, i), (i, -i)),
                 ((o, o), (-o, o), (-i, i), (i, i)), ((-o, o), (-o, -o), (-i, -i), (-i, i))):
        verts = [b.vert((x, y, z)) for x, y in quad]
        b.face(verts, [region(ROOF, 0, 0), region(ROOF, 1, 0), region(ROOF, 0.9, 0.1), region(ROOF, 0.1, 0.1)], NONE, facing=(0, 0, 1))


def box_walls(b, lo, hi, front_band):
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    sides = [((x0, y1), (x1, y1), (0, 1, 0), front_band), ((x1, y1), (x1, y0), (1, 0, 0), ROOF),
             ((x1, y0), (x0, y0), (0, -1, 0), ROOF), ((x0, y0), (x0, y1), (-1, 0, 0), ROOF)]
    for p0, p1, outward, band in sides:
        verts = [b.vert((p0[0], p0[1], z0)), b.vert((p1[0], p1[1], z0)), b.vert((p1[0], p1[1], z1)), b.vert((p0[0], p0[1], z1))]
        b.face(verts, [region(band, 0, 0), region(band, 1, 0), region(band, 1, 1), region(band, 0, 1)],
               WINDOWS if band is DOOR else NONE, facing=outward)


def build_skyline(rng):
    """Towers 120–230 m out within ±60° of the temple's bearing, each a stack of setback blocks with window grids and a
    beacon on top."""
    b = selva.Builder("Skyline")
    for k in range(16):
        azimuth = math.radians(rng.uniform(-60.0, 60.0))
        distance = rng.uniform(150.0, 230.0)
        cx, cy = distance * math.sin(azimuth), distance * math.cos(azimuth)
        height = rng.uniform(30.0, 75.0)
        half = rng.uniform(6.0, 12.0)
        z = -2.0
        for block in range(int(rng.integers(1, 4))):
            top = z + height / (block + 1.5)
            if block == 0:
                top = z + height * rng.uniform(0.45, 0.7)
            corners = [(cx - half, cy - half), (cx + half, cy - half), (cx + half, cy + half), (cx - half, cy + half)]
            for j in range(4):
                p0, p1 = corners[j], corners[(j + 1) % 4]
                mid = ((p0[0] + p1[0]) * 0.5 - cx, (p0[1] + p1[1]) * 0.5 - cy, 0.0)
                storey = z
                while storey < top - 0.01:                 # one quad per storey band, so the windows keep their size
                    upper = min(storey + STOREY, top)
                    verts = [b.vert((p0[0], p0[1], storey)), b.vert((p1[0], p1[1], storey)), b.vert((p1[0], p1[1], upper)),
                             b.vert((p0[0], p0[1], upper))]
                    w, h = 2.0 * half / TOWER_TILE, (upper - storey) / STOREY
                    b.face(verts, [region(TOWER, 0, 0), region(TOWER, w, 0), region(TOWER, w, h), region(TOWER, 0, h)],
                           WINDOWS, facing=mid)
                    storey = upper
            z = top
            half *= rng.uniform(0.6, 0.85)
        # The roof and its beacon: a small lit box.
        roof = [b.vert((cx - half, cy - half, z)), b.vert((cx + half, cy - half, z)), b.vert((cx + half, cy + half, z)),
                b.vert((cx - half, cy + half, z))]
        b.face(roof, [region(ROOF, 0, 0), region(ROOF, 1, 0), region(ROOF, 1, 1), region(ROOF, 0, 1)], NONE, facing=(0, 0, 1))
        s = 0.8
        for j, (dx, dy) in enumerate(((-s, -s), (s, -s), (s, s), (-s, s))):
            nx, ny = ((s, -s), (s, s), (-s, s), (-s, -s))[j]
            verts = [b.vert((cx + dx, cy + dy, z)), b.vert((cx + nx, cy + ny, z)), b.vert((cx + nx, cy + ny, z + 2.0)),
                     b.vert((cx + dx, cy + dy, z + 2.0))]
            b.face(verts, [region(BEACON, 0, 0), region(BEACON, 1, 0), region(BEACON, 1, 1), region(BEACON, 0, 1)], BEACONS,
                   facing=((dx + nx) * 0.5, (dy + ny) * 0.5, 0.0))
    return b


# ---------------------------------------------------------------- the SelvaMegastructure atlas

def megastructure_maps(ctx, rng):
    n = MAP
    U, V = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n)
    albedo = np.full((n, n, 3), 0.03)
    emissive = np.zeros((n, n, 3))
    height = np.zeros((n, n))
    roughness = np.full((n, n), 0.45)
    metallic = np.full((n, n), 0.9)
    grime = selva.spectral_noise((n, n), rng, beta=2.4, low_cut=4.0)
    lights = rng.random(4096)

    def local(r):
        mask = (U >= r[0]) & (U < r[1]) & (V >= r[2]) & (V < r[3])
        return mask, (U - r[0]) / (r[1] - r[0]), (V - r[2]) / (r[3] - r[2])

    # Tier walls: riveted plates (6 per repeat across, 3 up), a band of windows, some lit.
    m, s, t = local(PLATE)
    seams = (np.abs(np.mod(s * 6.0, 1.0) - 0.5) > 0.485) | (np.abs(np.mod(t * 3.0, 1.0) - 0.5) > 0.48)
    albedo[m] = (0.035 + 0.03 * grime[m])[:, None] * np.array([1.0, 1.0, 1.06])
    height[m] = -0.5 * seams[m]
    columns = np.floor(s * 8.0)
    window = (np.abs(np.mod(s * 8.0, 1.0) - 0.5) < 0.32) & (t > 0.42) & (t < 0.68)
    lit = lights[(columns.astype(int) * 7) % 4096] > 0.45
    albedo[m & window] = 0.02
    metallic[m & window] = 0.0
    roughness[m & window] = 0.1
    warm = np.where(lights[(columns.astype(int) * 13) % 4096][..., None] > 0.5, np.array([1.0, 0.85, 0.6]), np.array([0.7, 0.95, 1.0]))
    sel = m & window & lit
    emissive[sel] = warm[sel]

    # The frieze band: the marimba's brocade in its own colours.
    m, s, t = local(FRIEZE)
    rows = int(m[:, 0].sum())
    j0 = int(np.argmax(m[:, 0]))
    glow, cover = brocade.draw(n // FRIEZE_REPEAT, rows)
    glow, cover = np.tile(glow, (1, FRIEZE_REPEAT, 1)), np.tile(cover, (1, FRIEZE_REPEAT))
    emissive[j0:j0 + rows] = glow
    albedo[j0:j0 + rows] = 0.03 * (1.0 - cover[..., None]) + cover[..., None] * (0.04 + glow * 0.2)
    height[j0:j0 + rows] = -0.3 * cover

    # The edge strip: a glowing core between steel lips.
    m, s, t = local(EDGE)
    core = np.exp(-((t - 0.5) / 0.22) ** 2)
    emissive[m] = core[m][:, None] * np.ones(3)
    albedo[m] = 0.08

    # Stair treads: worn steel with tread grooves.
    m, s, t = local(STAIR)
    grooves = np.abs(np.mod(t * 12.0, 1.0) - 0.5) < 0.12
    albedo[m] = 0.06 + 0.03 * grime[m][:, None]
    height[m] = -0.3 * grooves[m]

    # The roof comb: an openwork of nested rhombi (dark where open, the lattice lit).
    m, s, t = local(COMB)
    a = np.abs(np.mod(s * 6.0, 1.0) - 0.5) + np.abs(np.mod(t * 5.0, 1.0) - 0.5)
    lattice = (np.abs(a - 0.45) < 0.05) | (np.abs(a - 0.25) < 0.04) | (a < 0.06)
    albedo[m] = 0.01
    emissive[m & lattice] = 0.8
    albedo[m & lattice] = 0.12

    # Doorways: three warm-lit openings in the summit temple's front.
    m, s, t = local(DOOR)
    door = (np.abs(np.mod(s * 3.0, 1.0) - 0.5) < 0.18) & (t < 0.62)
    albedo[m] = 0.05
    emissive[m & door] = np.array([1.0, 0.75, 0.45])
    albedo[m & door] = 0.02

    # Plain steel for roofs and treads.
    m, s, t = local(ROOF)
    albedo[m] = (0.05 + 0.03 * grime[m])[:, None] * np.ones(3)
    roughness[m] = 0.55

    # Skyline facades: windows 2 m apart, three storeys per band, a scattering lit.
    m, s, t = local(TOWER)
    across, up = TOWER_TILE / 2.0, 3.0
    cell = (np.floor(s * across) * 31 + np.floor(t * up) * 17).astype(int) % 4096
    pane = (np.abs(np.mod(s * across, 1.0) - 0.5) < 0.3) & (np.abs(np.mod(t * up, 1.0) - 0.5) < 0.25)
    albedo[m] = 0.025
    tower_lit = m & pane & (lights[cell] > 0.78)
    emissive[tower_lit] = np.where((lights[(cell * 3) % 4096] > 0.5)[tower_lit][:, None], np.array([1.0, 0.85, 0.6]), np.array([0.6, 0.9, 1.0]))

    # Beacons: red lamps.
    m, s, t = local(BEACON)
    emissive[m] = np.array([1.0, 0.1, 0.05])
    albedo[m] = np.array([0.3, 0.05, 0.03])

    texel = (1.0, 1.0)
    selva.save_map(ctx, "SelvaMegastructure", "Albedo", albedo)
    selva.save_map(ctx, "SelvaMegastructure", "Normal", selva.normal_map(height, texel, wrap=False))
    selva.save_map(ctx, "SelvaMegastructure", "ORM", np.stack([np.ones((n, n)), np.clip(roughness, 0.05, 1.0), metallic], axis=2))
    selva.save_map(ctx, "SelvaMegastructure", "Emissive", emissive)
