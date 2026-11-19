"""Selva tower ceibas (PRD GM-20, Phase 10): the Yaxché, the Maya world tree, as the reference demo builds them: industrial
towers 28–32 m tall on a flared, ribbed base, their plated trunks ringed with collars, a ring platform or two with a
railing and sodium bulbs, a copper pipe climbing the trunk, crown arms holding a canopy of hexagonal solar panels that
roofs the clearing, and neon sap lines running up the trunk in the tree's band. Cables sag between the towers with
sensor pods; band-coloured fibres arc high over the clearing; cables snake over the ground to the deck.

Modules (towers and cables on the shared industrial trim, SelvaTrim / _trim.py; the rest on one 2048² atlas, SelvaCeiba):
- CeibaTower0, CeibaTower1 (AR_Industrial, lightmapped): two tower variants around their own origin. Anchors: where
  epiphytes grow on the trunk (bromeliads and shelf fungi alternate).
- CeibaCanopy{k} (AR_CanopyA for the low, lowmid and mid trees, AR_CanopyB for presence, brilliance and click; the slots
  carry the band; large areas, safe channels): tree k's solar panels on their struts, around the tower's origin. No
  panel stands in the player's view of the temple's apex or the calendar wheel.
- CeibaGlow{k} (AR_LianaFiber, probe-lit; per-vertex channel = the tree's band): its sap lines and the lianas hanging
  from its crown arms.
- Cables (AR_IndustrialProbe), Fibres{b} for each band b (AR_LianaFiber), GroundCables (AR_IndustrialProbe): world space.
- Bromeliad (click) and ShelfFungus (brilliance), placed by Unity at the anchors.
Blender +Y is Unity +Z; a tower is modelled around its own origin (Unity places it at its layout position, unturned)."""

import math

import numpy as np
from mathutils import Vector

import _selva as selva
import _trim as trim
import nm_blender as nm

SEED = 3106
MAP = 2048

SOLAR = (0.000, 0.500, 0.500, 1.000)      # a solar panel's glass: a cell grid, lit lines (planar across the hexagon)
SOLAR_TAN = (0.000, 0.500, 0.000, 0.500)  # the bronze panels among them
BACK = (0.500, 0.750, 0.500, 1.000)       # a panel's ribbed backing
RIM = (0.750, 1.000, 0.500, 1.000)        # its aluminium frame (and the struts)
GLOW = (0.500, 0.750, 0.000, 0.500)       # sap lines (u < 0.25) and liana cables (u ≥ 0.25), v along
EPI = (0.750, 1.000, 0.000, 0.500)        # bromeliad leaves (v < 0.5) and fungus shelves (v ≥ 0.5)

BUDGETS = {"CeibaTower": 9000, "CeibaCanopy": 2600, "CeibaGlow": 2400, "Cables": 9000, "Fibres": 1600,
           "GroundCables": 6000, "Bromeliad": 300, "ShelfFungus": 200}
GROUP_A = (0, 1, 2)                       # bands on AR_CanopyA (low, lowmid, mid); 3, 4, 5 on AR_CanopyB
EYE = Vector((0.0, 0.0, 1.65))            # the player's eye at the deck's centre (Blender axes)
TEMPLE_CONE = (16.0, 27.0, 52.0)          # keep clear: azimuth ± 16° of the temple's bearing, elevation 27–52°


def region(r, s, t):
    return r[0] + (r[1] - r[0]) * min(max(s, 0.0), 1.0), r[2] + (r[3] - r[2]) * min(max(t, 0.0), 1.0)


def canopy_slots(band):
    weights = [0.0, 0.0, 0.0]
    weights[band if band in GROUP_A else band - 3] = 1.0
    return tuple(weights)


def in_temple_cone(point, margin=0.0):
    """Whether a world point (Blender axes) lies in the player's view of the temple's apex and the wheel."""
    d = Vector(point) - EYE
    flat = math.hypot(d.x, d.y)
    if flat < 1e-3:
        return False
    azimuth = math.degrees(math.atan2(d.x, d.y))
    elevation = math.degrees(math.atan2(d.z, flat))
    spread = math.degrees(math.asin(min(1.0, margin / max(d.length, 1e-3))))
    half, low, high = TEMPLE_CONE
    return abs(azimuth) < half + spread and low - spread < elevation < high + spread


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    ceiba_maps(ctx, rng)
    layout = selva.layout()
    trees = [(Vector(selva.to_blender(p)), p["kind"]) for p in layout["ceibas"]]

    entries = []

    def emit(name, b, budget, anchors=(), lightmapped=True):
        triangles = b.finish(sharp_angle=math.radians(50.0))
        obj = b.to_object(ctx)
        if lightmapped:
            selva.lightmap_unwrap(obj)
        mesh, _ = selva.export_module(ctx, obj, name)
        entries.append(selva.module_entry(name, mesh, triangles, budget, anchors=anchors, is_static=lightmapped))
        print(f"[SelvaCeiba] {name}: {triangles} triangles")

    towers = [Tower(v, np.random.default_rng(SEED + 101 * (v + 1))) for v in (0, 1)]
    for v, tower in enumerate(towers):
        emit(f"CeibaTower{v}", tower.body(), BUDGETS["CeibaTower"], tower.anchors)
    for k, (position, band) in enumerate(trees):
        tower = towers[k % 2]
        tree_rng = np.random.default_rng(SEED + 17 * (k + 1))
        emit(f"CeibaCanopy{k}", canopy(tower, position, band, tree_rng), BUDGETS["CeibaCanopy"])
        emit(f"CeibaGlow{k}", tower.glow(tree_rng), BUDGETS["CeibaGlow"], lightmapped=False)

    world_rng = np.random.default_rng(SEED + 999)
    emit("Cables", cables(trees, towers, world_rng), BUDGETS["Cables"], lightmapped=False)
    for band in range(6):
        emit(f"Fibres{band}", fibres(trees, towers, band, world_rng), BUDGETS["Fibres"], lightmapped=False)
    emit("GroundCables", ground_cables(layout, trees, world_rng), BUDGETS["GroundCables"], lightmapped=False)
    emit("Bromeliad", bromeliad(), BUDGETS["Bromeliad"])
    emit("ShelfFungus", shelf_fungus(), BUDGETS["ShelfFungus"])
    selva.write_sidecar(ctx, "SelvaCeiba", entries)


# ---------------------------------------------------------------- shapes

def tube(b, spine, radii, sides, u_of, band, slots=(0.0, 0.0, 0.0)):
    """A tube along a spine of Vectors with a radius per point; u_of(i) along it, v around within `band` (v0, v1)."""
    rings = []
    for i, p in enumerate(spine):
        ahead = (spine[min(i + 1, len(spine) - 1)] - spine[max(i - 1, 0)]).normalized()
        side = ahead.cross(Vector((0.0, 0.0, 1.0)))
        side = side.normalized() if side.length > 1e-4 else Vector((1.0, 0.0, 0.0))
        up = side.cross(ahead).normalized()
        ring = []
        for s in range(sides + 1):
            a = 2.0 * math.pi * s / sides
            ring.append(p + (side * math.cos(a) + up * math.sin(a)) * radii[i])
        rings.append(ring)
    verts = [[b.vert(tuple(c)) for c in ring] for ring in rings]
    for i in range(len(spine) - 1):
        for s in range(sides):
            quad = [verts[i][s], verts[i + 1][s], verts[i + 1][s + 1], verts[i][s + 1]]
            uvs = [(u_of(i), band[0] + (band[1] - band[0]) * s / sides), (u_of(i + 1), band[0] + (band[1] - band[0]) * s / sides),
                   (u_of(i + 1), band[0] + (band[1] - band[0]) * (s + 1) / sides),
                   (u_of(i), band[0] + (band[1] - band[0]) * (s + 1) / sides)]
            centre = (spine[i] + spine[i + 1]) * 0.5
            out = (Vector(quad[0].co) + Vector(quad[3].co)) * 0.5 - centre
            b.face(quad, uvs, slots, facing=tuple(out))
    return rings


def catenary(a, b, sag, count):
    """Points from a to b hanging `sag` m at the middle (a parabola, close to a cable's catenary at these spans)."""
    return [a.lerp(b, t) - Vector((0.0, 0.0, sag * 4.0 * t * (1.0 - t))) for t in np.linspace(0.0, 1.0, count)]


def trim_tube(b, spine, radius, sides, band_name, slots=trim.NONE):
    v0, v1 = trim.rows(band_name)
    tile = trim.BANDS[band_name][2]
    lengths = [0.0]
    for i in range(1, len(spine)):
        lengths.append(lengths[-1] + (spine[i] - spine[i - 1]).length)
    tube(b, spine, [radius] * len(spine), sides, lambda i: lengths[i] / tile, (v0, v1), slots)


class Tower:
    """A tower variant: its sizes, its body (on the trim) and, per tree, its glow."""

    def __init__(self, variant, rng):
        self.variant = variant
        self.rng = rng
        self.height = (32.0, 28.5)[variant]
        self.radius = (1.3, 1.15)[variant]
        self.platforms = ((10.0, 19.5), (14.0,))[variant]
        self.platform_width = 2.6
        self.crown = self.height - 6.0
        self.arms = []           # (start, end) of each crown arm, for lianas
        self.anchors = []

    def radius_at(self, z):
        z = max(z, 0.0)
        return self.radius * (1.0 - 0.1 * z / self.height) + 3.0 * math.exp(-z / 1.6) + 0.35 * math.exp(-z / 5.0)

    def surface(self, azimuth, z, out=0.0):
        r = self.radius_at(z) + out
        return Vector((math.cos(azimuth) * r, math.sin(azimuth) * r, z))

    def body(self):
        b = selva.Builder("CeibaTower")
        rng = self.rng
        sides = 20
        # The trunk: flared at the foot, plated, closed at the top.
        heights = [-0.6, 0.0, 0.4, 0.9, 1.5, 2.2, 3.0, 4.0, 5.2, 6.6]
        z = 8.0
        while z < self.height - 0.1:
            heights.append(z)
            z += 1.5
        heights.append(self.height)
        profile = [(self.radius_at(h), h) for h in heights] + [(0.0, self.height + 0.4)]
        v0, v1 = trim.rows("plating")
        circumference = 2.0 * math.pi * self.radius
        b.lathe((0.0, 0.0, 0.0), profile, sides, [(v0, v1)] * (len(profile) - 1), slots=None,
                u_range=(0.0, circumference / trim.BANDS["plating"][2]))
        # Collars every 4 m above the flare.
        g0, g1 = trim.rows("galvanized")
        z = 6.0
        while z < self.height - 1.5:
            r = self.radius_at(z)
            b.lathe((0.0, 0.0, 0.0), [(r - 0.01, z - 0.14), (r + 0.08, z - 0.11), (r + 0.08, z + 0.11), (r - 0.01, z + 0.14)],
                    sides, [(g0, g1)] * 3, u_range=(0.0, circumference / 2.0))
            z += 4.0
        # Ribs down the flare.
        for j in range(6):
            a = 2.0 * math.pi * (j + 0.5) / 6.0
            top = self.surface(a, 5.5, 0.05)
            foot = self.surface(a, 0.05, 0.0) + Vector((math.cos(a), math.sin(a), 0.0)) * 0.6
            b.beam(foot - Vector((0.0, 0.0, 0.3)), top, 0.2, 0.45, trim.beam_uvs("hull"), trim.NONE,
                   up=(math.cos(a), math.sin(a), 0.0))
        # The copper pipe up the trunk, on brackets.
        pa = 2.0 * math.pi * rng.uniform(0.0, 1.0)
        pipe = [self.surface(pa, z, 0.32) for z in np.linspace(5.0, self.height - 3.0, 6)]
        trim_tube(b, pipe, 0.13, 8, "copper")
        for p in pipe[1:-1]:
            b.box(tuple(p - Vector((math.cos(pa), math.sin(pa), 0.0)) * 0.16), (0.3, 0.3, 0.12), trim.box_uvs("galvanized"))
        # The platforms.
        for zp in self.platforms:
            self.platform(b, zp, sides=24)
        # Crown arms reaching out under the canopy.
        count = 6 if self.variant == 0 else 5
        for j in range(count):
            a = 2.0 * math.pi * (j + rng.uniform(-0.2, 0.2)) / count
            start = self.surface(a, self.crown + rng.uniform(-0.5, 1.5), 0.0)
            reach = rng.uniform(6.0, 9.0)
            mid = Vector((math.cos(a) * reach * 0.55, math.sin(a) * reach * 0.55, self.crown + 3.0))
            end = Vector((math.cos(a) * reach, math.sin(a) * reach, self.crown + 4.5 + rng.uniform(0.0, 1.5)))
            b.beam(start, mid, 0.3, 0.3, trim.beam_uvs("hull"), up=(math.cos(a), math.sin(a), 0.0))
            b.beam(mid, end, 0.22, 0.22, trim.beam_uvs("hull"), up=(math.cos(a), math.sin(a), 0.0))
            b.beam(self.surface(a, self.crown - 2.5), mid, 0.14, 0.14, trim.beam_uvs("galvanized"))
            self.arms.append((mid, end))
        # A red beacon on the top.
        b.box((0.0, 0.0, self.height + 0.55), (0.3, 0.3, 0.3), trim.lens_uvs("red"), trim.HAZARD, skip=("-z",))
        # Epiphytes on the trunk between the flare and the crown.
        for j in range(4):
            z = rng.uniform(4.0, self.crown - 3.0)
            a = 2.0 * math.pi * (j + rng.uniform(-0.3, 0.3)) / 4.0
            self.anchors.append(tuple(self.surface(a, z, 0.03)))
        return b

    def platform(self, b, zp, sides):
        """A ring platform at height zp: a grating floor out to the railing, a hazard-striped edge, struts beneath,
        posts and two rails, a sodium bulb on every post."""
        r_in = self.radius_at(zp) + 0.02
        r_out = r_in + self.platform_width
        circumference = 2.0 * math.pi * r_out
        gv0, gv1 = trim.rows("grating")
        hv0, hv1 = trim.rows("hull")
        zv0, zv1 = trim.rows("hazard")
        ring = lambda r, z: [Vector((math.cos(2 * math.pi * s / sides) * r, math.sin(2 * math.pi * s / sides) * r, z))
                             for s in range(sides + 1)]
        top_in, top_out = ring(r_in, zp), ring(r_out, zp)
        bot_in, bot_out = ring(r_in, zp - 0.12), ring(r_out, zp - 0.12)
        edge_low = ring(r_out, zp - 0.3)
        for s in range(sides):
            u0, u1 = s / sides * circumference, (s + 1) / sides * circumference
            b.face([b.vert(tuple(top_out[s])), b.vert(tuple(top_out[s + 1])), b.vert(tuple(top_in[s + 1])), b.vert(tuple(top_in[s]))],
                   [(u0, gv0), (u1, gv0), (u1, gv1), (u0, gv1)], facing=(0, 0, 1))
            b.face([b.vert(tuple(bot_in[s])), b.vert(tuple(bot_in[s + 1])), b.vert(tuple(bot_out[s + 1])), b.vert(tuple(bot_out[s]))],
                   [(u0 / 2.0, hv0), (u1 / 2.0, hv0), (u1 / 2.0, hv1), (u0 / 2.0, hv1)], facing=(0, 0, -1))
            mid = (top_out[s] + top_out[s + 1]) * 0.5
            b.face([b.vert(tuple(edge_low[s])), b.vert(tuple(edge_low[s + 1])), b.vert(tuple(top_out[s + 1])), b.vert(tuple(top_out[s]))],
                   [(u0, zv0), (u1, zv0), (u1, zv1), (u0, zv1)], facing=(mid.x, mid.y, 0.0))
        # Struts from the trunk to the floor's underside.
        for j in range(6):
            a = 2.0 * math.pi * j / 6.0
            b.beam(self.surface(a, zp - 2.4), Vector((math.cos(a) * (r_out - 0.4), math.sin(a) * (r_out - 0.4), zp - 0.12)),
                   0.12, 0.12, trim.beam_uvs("galvanized"))
        # The railing: a post and a bulb every 30°, two rails between.
        posts = 12
        for j in range(posts):
            a = 2.0 * math.pi * j / posts
            foot = Vector((math.cos(a) * (r_out - 0.06), math.sin(a) * (r_out - 0.06), zp))
            b.beam(foot, foot + Vector((0.0, 0.0, 1.1)), 0.05, 0.05, trim.beam_uvs("galvanized"))
            b.box(tuple(foot + Vector((0.0, 0.0, 1.22))), (0.2, 0.2, 0.2), trim.lens_uvs("white"), trim.SODIUM)
        for h in (0.55, 1.1):
            rail = ring(r_out - 0.06, zp + h)
            for s in range(sides):
                b.beam(rail[s], rail[s + 1], 0.045, 0.045, trim.beam_uvs("galvanized"))

    def glow(self, rng):
        """Sap lines up the trunk (from the flare to the crown) and lianas hanging from the crown arms, lit in the tree's
        band (Unity writes the channel per vertex)."""
        b = selva.Builder("CeibaGlow")
        for j in range(4):
            a0 = 2.0 * math.pi * (j + 0.25) / 4.0 + rng.uniform(-0.15, 0.15)
            for a in (a0 - 0.09, a0 + 0.09):                      # a pair of lines, as on the demo's trunks
                zs = list(np.linspace(0.2, 6.0, 10)) + list(np.linspace(7.0, self.crown - 1.0, 12))
                rows, normals = [], []
                for z in zs:
                    out = Vector((math.cos(a), math.sin(a), 0.0))
                    p = self.surface(a, z, 0.03)
                    side = out.cross(Vector((0.0, 0.0, 1.0))).normalized()
                    rows.append([p - side * 0.09, p + side * 0.09])
                    normals.append(out)
                b.grid([[b.vert(tuple(c)) for c in row] for row in rows],
                       lambda r, c: region(GLOW, 0.0 if c == 0 else 0.25, r / (len(rows) - 1)),
                       facing=lambda r, c, normals=normals: tuple(normals[r]))
        for start, end in self.arms:
            anchor = start.lerp(end, rng.uniform(0.4, 0.95))
            drop = rng.uniform(5.0, 11.0)
            sway = Vector((rng.uniform(-0.8, 0.8), rng.uniform(-0.8, 0.8), 0.0))
            cable = [anchor + sway * (t * t) - Vector((0.0, 0.0, drop * t)) for t in np.linspace(0.0, 1.0, 12)]
            tube(b, cable, [0.04] * len(cable), 5, lambda i: GLOW[0] + (GLOW[1] - GLOW[0]) * (0.25 + 0.75 * i / 11.0),
                 (GLOW[2], GLOW[3]))
        return b


def canopy(tower, position, band, rng):
    """About 40 hexagonal solar panels around tree k's crown, 2.5–13 m out and up to the tower's top, tilted every way,
    each on a strut back to the trunk; none in the player's view of the temple (in_temple_cone, world space)."""
    b = selva.Builder("CeibaCanopy")
    slots = canopy_slots(band)
    placed = []
    attempts = 0
    while len(placed) < 40 and attempts < 4000:
        attempts += 1
        rho = math.sqrt(rng.uniform(2.5 ** 2, 13.0 ** 2))
        a = rng.uniform(0.0, 2.0 * math.pi)
        z = tower.height - rng.uniform(0.0, 8.5) + 1.0
        R = rng.uniform(1.3, 2.2)
        centre = Vector((math.cos(a) * rho, math.sin(a) * rho, z))
        if in_temple_cone(position + centre, margin=R + 0.5):
            continue
        if any((Vector((c.x, c.y, 0)) - Vector((centre.x, centre.y, 0))).length < 0.85 * (R + r) and abs(c.z - centre.z) < 1.4
               for c, r in placed):
            continue
        placed.append((centre, R))
        tilt = math.radians(rng.uniform(6.0, 28.0))
        tilt_dir = rng.uniform(0.0, 2.0 * math.pi)
        normal = Vector((math.sin(tilt) * math.cos(tilt_dir), math.sin(tilt) * math.sin(tilt_dir), math.cos(tilt))).normalized()
        panel(b, centre, normal, R, rng.uniform(0.0, math.pi / 3.0), rng.random() < 0.3, slots, (len(placed) * 0.618034) % 1.0)
        anchor = Vector((0.0, 0.0, max(tower.crown - 2.0, centre.z - rho * 0.75)))
        anchor += Vector((math.cos(a), math.sin(a), 0.0)) * tower.radius_at(anchor.z)
        b.beam(anchor, centre - normal * 0.1, 0.12, 0.12, selva.stretch(RIM))
    return b


def panel(b, centre, normal, radius, spin, tan, slots, phase):
    """One hexagonal panel: glass on top (the grid lit, the tree's band), a ribbed backing beneath, an aluminium frame.
    It flutters with its band (Motion: signed across the panel toward its first corner, 0 at the centre where the strut
    meets it, so it tilts; `phase` keeps the panels out of step)."""
    u = normal.cross(Vector((0.0, 0.0, 1.0)) if abs(normal.z) < 0.99 else Vector((1.0, 0.0, 0.0))).normalized()
    v = normal.cross(u).normalized()
    axis = u * math.cos(spin) + v * math.sin(spin)
    with b.moving(lambda co: (Vector(co) - centre).dot(axis) / radius, phase):
        thickness = 0.09
        corners = []
        for k in range(6):
            t = spin + math.pi / 3.0 * k
            corners.append((math.cos(t), math.sin(t)))
        top = [centre + (u * cx + v * cy) * radius for cx, cy in corners]
        bottom = [p - normal * thickness for p in top]
        glass = SOLAR_TAN if tan else SOLAR
        c_top = b.vert(tuple(centre))
        c_bot = b.vert(tuple(centre - normal * thickness))
        top_v = [b.vert(tuple(p)) for p in top]
        bot_v = [b.vert(tuple(p)) for p in bottom]
        for k in range(6):
            n = (k + 1) % 6
            (ax, ay), (bx, by) = corners[k], corners[n]
            b.face([c_top, top_v[k], top_v[n]], [region(glass, 0.5, 0.5), region(glass, 0.5 + 0.5 * ax, 0.5 + 0.5 * ay),
                                                 region(glass, 0.5 + 0.5 * bx, 0.5 + 0.5 * by)], slots, facing=tuple(normal))
            b.face([c_bot, bot_v[n], bot_v[k]], [region(BACK, 0.5, 0.5), region(BACK, 0.5 + 0.5 * bx, 0.5 + 0.5 * by),
                                                 region(BACK, 0.5 + 0.5 * ax, 0.5 + 0.5 * ay)], facing=tuple(-normal))
            mid = (top[k] + top[n]) * 0.5 - centre
            b.face([bot_v[k], bot_v[n], top_v[n], top_v[k]], [region(RIM, 0, 0), region(RIM, 1, 0), region(RIM, 1, 1), region(RIM, 0, 1)],
                   slots, facing=tuple(mid))


# ---------------------------------------------------------------- world: cables, fibres, ground cables

def tower_points(trees, towers, k):
    """Where cables fix on tree k in world space: on its platforms' rails and its crown."""
    position = trees[k][0]
    tower = towers[k % 2]
    points = []
    for zp in tower.platforms:
        points.append((position, zp, tower.radius_at(zp) + tower.platform_width - 0.1))
    points.append((position, tower.crown, tower.radius_at(tower.crown)))
    return points


def fix(position, z, radius, toward):
    flat = Vector((toward.x - position.x, toward.y - position.y, 0.0)).normalized()
    return position + flat * radius + Vector((0.0, 0.0, z))


def clear_of_temple(points):
    return not any(in_temple_cone(p, margin=0.4) for p in points)


def cables(trees, towers, rng):
    """Thick black cables sagging between neighbouring towers (and a few across the clearing, high over the deck), a
    sensor pod hanging every 4–6 m (a red lamp, onset)."""
    b = selva.Builder("Cables")
    near = sorted(range(len(trees)), key=lambda k: math.atan2(trees[k][0].x, trees[k][0].y))
    pairs = [(near[i], near[(i + 1) % len(near)]) for i in range(len(near))]
    pairs += [(0, 3), (1, 4), (2, 5), (3, 6), (0, 2), (1, 3), (2, 4)]
    made = 0
    for ka, kb in pairs:
        for _ in range(2):
            pa = tower_points(trees, towers, ka)[int(rng.integers(0, len(towers[ka % 2].platforms) + 1))]
            pb = tower_points(trees, towers, kb)[int(rng.integers(0, len(towers[kb % 2].platforms) + 1))]
            a = fix(pa[0], pa[1], pa[2], pb[0])
            c = fix(pb[0], pb[1], pb[2], pa[0])
            span = (c - a).length
            if span < 4.0 or span > 48.0:
                continue
            sag = span * rng.uniform(0.08, 0.16)
            points = catenary(a, c, sag, max(10, int(span / 1.6)))
            if not clear_of_temple(points) or min(p.z for p in points) < 4.0:
                continue
            trim_tube(b, points, rng.uniform(0.07, 0.12), 6, "rubber")
            made += 1
            step = rng.uniform(5.0, 8.0)
            travelled = step * 0.5
            for i in range(1, len(points)):
                seg = (points[i] - points[i - 1]).length
                travelled += seg
                if travelled >= step:
                    travelled = 0.0
                    top = points[i]
                    hang = rng.uniform(0.3, 0.9)
                    b.beam(top, top - Vector((0.0, 0.0, hang)), 0.02, 0.02, trim.beam_uvs("anodized"))
                    b.box(tuple(top - Vector((0.0, 0.0, hang + 0.16))), (0.16, 0.16, 0.3), trim.box_uvs("anodized"))
                    b.box(tuple(top - Vector((0.0, 0.0, hang + 0.36))), (0.1, 0.1, 0.1), trim.lens_uvs("red"), trim.HAZARD)
    print(f"[SelvaCeiba] {made} cables")
    return b


def fibres(trees, towers, band, rng):
    """Two glowing fibres of `band` arcing high between tower crowns over the clearing."""
    b = selva.Builder("Fibres")
    made, tries = 0, 0
    while made < 2 and tries < 200:
        tries += 1
        ka, kb = rng.choice(len(trees), 2, replace=False)
        ta, tb = towers[ka % 2], towers[kb % 2]
        a = fix(trees[ka][0], ta.crown + rng.uniform(-1.0, 3.0), ta.radius_at(ta.crown) + 0.3, trees[kb][0])
        c = fix(trees[kb][0], tb.crown + rng.uniform(-1.0, 3.0), tb.radius_at(tb.crown) + 0.3, trees[ka][0])
        span = (c - a).length
        if span < 12.0:
            continue
        points = catenary(a, c, span * rng.uniform(0.12, 0.22), int(span / 1.2))
        if not clear_of_temple(points) or min(p.z for p in points) < 8.0:
            continue
        tube(b, points, [0.05] * len(points), 5, lambda i: GLOW[0] + (GLOW[1] - GLOW[0]) * 0.12, (GLOW[2], GLOW[3]))
        made += 1
    return b


def ground_cables(layout, trees, rng):
    """Cables snaking over the ground from the deck's skirt out to the towers, the speakers and the signs."""
    b = selva.Builder("GroundCables")
    targets = [Vector(selva.to_blender(p)) for p in layout.get("speakers", [])] + [t[0] for t in trees[:5]]
    for target in targets:
        bearing = math.degrees(math.atan2(target.x, target.y))
        if abs(bearing) < 60.0:
            continue                                   # nothing crosses the ground in front of the player
        for _ in range(2):
            start_a = math.atan2(target.y, target.x) + rng.uniform(-0.2, 0.2)
            start = Vector((math.cos(start_a) * 3.8, math.sin(start_a) * 3.8, 0.0))
            end = Vector((target.x, target.y, 0.0)) - Vector((target.x, target.y, 0.0)).normalized() * rng.uniform(1.0, 3.0)
            count = max(12, int((end - start).length / 0.4))
            side = Vector((-(end - start).y, (end - start).x, 0.0)).normalized()
            phase, amp, freq = rng.uniform(0, 6.3), rng.uniform(0.15, 0.45), rng.uniform(0.8, 1.6)
            points = [start.lerp(end, t) + side * amp * math.sin(phase + freq * math.pi * t) * math.sin(math.pi * t)
                      for t in np.linspace(0.0, 1.0, count)]
            trim_tube(b, points, rng.uniform(0.04, 0.06), 6, "rubber")
    return b


# ---------------------------------------------------------------- epiphytes

def bromeliad():
    """A tank bromeliad: strap leaves in a rosette, cupped upward, a glowing heart (click)."""
    b = selva.Builder("Bromeliad")
    for k in range(9):
        a = 2.0 * math.pi * k / 9.0
        direction = Vector((math.cos(a), math.sin(a), 0.0))
        side = Vector((-direction.y, direction.x, 0.0))
        rows = []
        for i in range(5):
            t = i / 4.0
            p = direction * (0.32 * t) + Vector((0.0, 0.0, 0.05 + 0.3 * t - 0.22 * t * t))
            half = 0.035 * (1.0 - 0.7 * t)
            rows.append([p - side * half, p + side * half])
        for sign in (1.0, -1.0):
            verts = [[b.vert(tuple(c)) for c in row] for row in rows]
            for i in range(4):
                quad = [verts[i][0], verts[i][1], verts[i + 1][1], verts[i + 1][0]]
                uvs = [region(EPI, 0.0, 0.25 * i / 4.0), region(EPI, 0.5, 0.25 * i / 4.0),
                       region(EPI, 0.5, 0.25 * (i + 1) / 4.0), region(EPI, 0.0, 0.25 * (i + 1) / 4.0)]
                if sign < 0.0:
                    quad.reverse()
                    uvs.reverse()
                b.face(quad, uvs, facing=(0.0, 0.0, sign))
    b.lathe((0.0, 0.0, 0.0), [(0.04, 0.0), (0.05, 0.08), (0.0, 0.14)], 8, [(EPI[2] + 0.25 * (EPI[3] - EPI[2]),
                                                                          EPI[2] + 0.45 * (EPI[3] - EPI[2]))] * 2,
            u_range=(EPI[0] + 0.125, EPI[1]))
    return b


def shelf_fungus():
    """Bracket fungi: three half-discs stacked out from the bark, their undersides glowing (brilliance)."""
    b = selva.Builder("ShelfFungus")
    for k, (z, r) in enumerate(((0.0, 0.16), (0.13, 0.12), (0.24, 0.09))):
        sides = 8
        for under in (False, True):
            centre = b.vert((0.0, 0.0, z))
            ring = []
            for s in range(sides + 1):
                a = math.pi * s / sides
                ring.append(b.vert((math.cos(a) * r, math.sin(a) * r, z + (-0.02 if under else 0.03))))
            for s in range(sides):
                v0 = 0.5 if under else 0.75
                tri = [centre, ring[s], ring[s + 1]]
                uvs = [region(EPI, 0.5, v0 + 0.0), region(EPI, s / sides, v0 + 0.25), region(EPI, (s + 1) / sides, v0 + 0.25)]
                b.face(tri, uvs, facing=(0.0, 0.0, -1.0 if under else 1.0))
    return b


# ---------------------------------------------------------------- the SelvaCeiba atlas

def ceiba_maps(ctx, rng):
    n = MAP
    U, V = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n)
    albedo = np.zeros((n, n, 3))
    emissive = np.zeros((n, n))
    height = np.zeros((n, n))
    roughness = np.full((n, n), 0.8)
    metallic = np.zeros((n, n))
    mottle = selva.spectral_noise((n, n), rng, beta=2.6, low_cut=3.0)
    grit = selva.spectral_noise((n, n), rng, beta=1.2, low_cut=24.0)
    blotch_c = selva.spectral_noise((n, n), rng, beta=1.8, low_cut=10.0)
    fine = selva.spectral_noise((n, n), rng, beta=0.6, low_cut=200.0)

    def local(r):
        mask = (U >= r[0]) & (U < r[1]) & (V >= r[2]) & (V < r[3])
        return mask, (U - r[0]) / (r[1] - r[0]), (V - r[2]) / (r[3] - r[2])

    def window(r):
        return slice(int(round(r[2] * n)), int(round(r[3] * n))), slice(int(round(r[0] * n)), int(round(r[1] * n)))

    # Solar glass (the demo's solar maps): deep indigo cells in a fine grid, the grid lines lit (the band tints them),
    # a few dead cells, dust toward the edges.
    m, s, t = local(SOLAR)
    cell_x, cell_y = np.mod(s * 14.0, 1.0), np.mod(t * 14.0, 1.0)
    lines = (np.abs(cell_x - 0.5) > 0.44) | (np.abs(cell_y - 0.5) > 0.44)
    sub = (np.abs(np.mod(s * 56.0, 1.0) - 0.5) > 0.47)
    dead = np.mod(np.floor(s * 14.0) * 7.0 + np.floor(t * 14.0) * 13.0, 11.0) < 1.0
    radial = np.hypot(s - 0.5, t - 0.5) * 2.0
    # Each cell its own shade of indigo, two silver busbars down it, a crystalline sparkle under the glass; dust and
    # pollen settle toward the panel's rim, and a few cells are cracked.
    cell_id = (np.floor(s * 14.0) * 14.0 + np.floor(t * 14.0)).astype(np.int64)
    shade = selva.ids_random(cell_id, rng, 196)
    busbar = (np.abs(cell_x - 0.33) < 0.012) | (np.abs(cell_x - 0.67) < 0.012)
    sparkle = selva.smoothstep(0.7, 0.95, fine)
    cracked = (np.mod(cell_id * 0.381966, 1.0) < 0.05) & (np.abs(np.mod((cell_x + 0.6 * cell_y) * 3.0 + 0.3 * mottle, 1.0) - 0.5) < 0.03)
    dust = selva.smoothstep(0.55, 1.0, radial + 0.25 * (mottle - 0.5))
    glass = np.array([0.03, 0.02, 0.09]) * (0.7 + 0.6 * mottle[..., None]) * (0.85 + 0.3 * shade[..., None])
    glass = glass + 0.04 * (radial ** 3)[..., None] + 0.02 * sparkle[..., None] + dust[..., None] * np.array([0.05, 0.045, 0.035])
    glass = np.where(busbar[..., None], np.array([0.22, 0.22, 0.24]), glass)
    glass = np.where(cracked[..., None], np.array([0.12, 0.12, 0.16]), glass)
    albedo[m] = glass[m]
    albedo[m & dead] *= 0.5
    albedo[m & lines] = np.array([0.18, 0.16, 0.22])
    emissive[m & lines] = 0.9
    emissive[m & sub & ~lines] = 0.25
    roughness[m] = (0.10 + 0.35 * dust + 0.1 * cracked)[m]
    metallic[m] = 0.3
    roughness[m & lines] = 0.45
    height[m] = (0.2 * busbar - 0.3 * cracked)[m]
    height[m & lines] = 1.0

    # Bronze panels: diagonal ribs, seams, darker where water stands and runs, scratched along the ribs' crowns.
    m, s, t = local(SOLAR_TAN)
    rib_phase = np.abs(np.mod((s + t) * 10.0, 1.0) - 0.5)
    ribs = rib_phase < 0.08
    rib_round = np.clip(1.0 - rib_phase / 0.12, 0.0, 1.0) ** 0.5
    seams = (np.abs(np.mod(s * 4.0, 1.0) - 0.5) > 0.47) | (np.abs(np.mod(t * 4.0, 1.0) - 0.5) > 0.47)
    patina = selva.smoothstep(0.6, 0.8, blotch_c) * (1.0 - rib_round)
    bronze = np.array([0.32, 0.22, 0.13]) * (0.65 + 0.6 * mottle[..., None]) * (1.0 + 0.25 * rib_round[..., None])
    bronze = bronze * (1.0 - patina[..., None]) + np.array([0.10, 0.12, 0.08]) * patina[..., None]
    albedo[m] = bronze[m]
    albedo[m & seams] *= 0.5
    emissive[m & seams] = 0.5
    roughness[m] = (0.5 - 0.15 * rib_round + 0.25 * patina)[m]
    metallic[m] = (0.7 - 0.5 * patina)[m]
    height[m] = (0.8 * rib_round - 0.6 * seams + 0.1 * grit)[m]

    # The backing: grey steel with ribs, rust starting in the ribs' roots and running down them.
    m, s, t = local(BACK)
    rib_phase = np.abs(np.mod(s * 8.0, 1.0) - 0.5)
    ribs = rib_phase < 0.1
    root = (np.abs(rib_phase - 0.1) < 0.025) * selva.smoothstep(0.55, 0.75, blotch_c)
    w = window(BACK)
    rust = np.zeros((n, n))
    rust[w] = selva.run_down(root[w], 60.0, wrap=False) * (0.5 + 0.5 * grit[w])
    steel = (0.11 + 0.05 * mottle + 0.03 * grit)[..., None] * np.ones(3) * (1.0 + 0.3 * ribs)[..., None]
    steel = steel * (1.0 - rust[..., None] * 0.7) + np.array([0.15, 0.065, 0.025]) * rust[..., None] * 0.7
    albedo[m] = steel[m]
    roughness[m] = (0.55 + 0.25 * rust)[m]
    metallic[m] = (0.8 - 0.5 * rust)[m]
    height[m] = (1.2 * ribs + 0.15 * rust)[m]

    # The frame: brushed aluminium, a lit strip along the middle (the panel's edge glow in its band), scratches across
    # the brushing, oxidised dull in patches.
    m, s, t = local(RIM)
    strip = np.abs(t - 0.5) < 0.12
    w = window(RIM)
    scratch = np.zeros((n, n))
    scratch[w] = selva.scratches((w[0].stop - w[0].start, w[1].stop - w[1].start), (512.0, 512.0), rng, 140, (8.0, 60.0),
                                 half_mm=0.5)
    brushed = selva.spectral_noise((n, n), rng, beta=1.2, low_cut=40.0, stretch=(12.0, 1.0))
    oxide = selva.smoothstep(0.62, 0.85, blotch_c)
    albedo[m] = ((0.4 + 0.08 * grit + 0.05 * brushed + 0.06 * scratch - 0.08 * oxide)[..., None] * np.array([0.92, 0.96, 1.0]))[m]
    emissive[m & strip] = 0.55
    roughness[m] = (0.28 + 0.06 * brushed + 0.25 * oxide + 0.08 * scratch)[m]
    metallic[m] = 1.0
    height[m] = (0.05 * brushed - 0.2 * scratch)[m]

    # Glow: sap lines (a bright core in a dark groove) and liana cables (dark with spiralling lit fibres).
    m, s, t = local(GLOW)
    sap = m & (s < 0.25)
    core = np.exp(-((s * 4.0 - 0.5) / 0.18) ** 2)
    albedo[sap] = 0.03
    emissive[sap] = core[sap]
    cable = m & (s >= 0.25)
    strands = np.abs(np.mod(s * 6.0 + t * 40.0, 1.0) - 0.5) < 0.08
    albedo[cable] = np.array([0.03, 0.028, 0.025])
    emissive[cable & strands] = 0.9
    roughness[cable] = 0.6

    # Epiphytes: bromeliad leaves (wine and green bands) with a glowing heart; fungus shelves, gills glowing beneath.
    m, s, t = local(EPI)
    leaves = m & (t < 0.25) & (s < 0.5)
    band = np.mod(t * 40.0, 1.0) < 0.3
    striation = 0.5 + 0.5 * np.cos(s * 2.0 * np.pi * 24.0 + 2.0 * grit)
    scurf = selva.smoothstep(0.65, 0.85, fine) * (1.0 - band) * 0.4
    leaf = np.where(band[..., None], np.array([0.02, 0.045, 0.015]), np.array([0.05, 0.012, 0.025]))
    leaf = leaf * (0.85 + 0.25 * striation[..., None]) * (1.0 - scurf[..., None]) + scurf[..., None] * np.array([0.13, 0.12, 0.11])
    albedo[leaves] = leaf[leaves]
    roughness[leaves] = (0.4 + 0.08 * striation + 0.3 * scurf)[leaves]
    height[leaves] = (0.3 * striation)[leaves]
    heart = m & (t >= 0.25) & (t < 0.5)
    albedo[heart] = np.array([0.4, 0.12, 0.25])
    emissive[heart] = 1.0
    gills = m & (t >= 0.5) & (t < 0.75)
    gill = np.abs(np.mod(s * 30.0, 1.0) - 0.5) < 0.2
    albedo[gills] = np.array([0.3, 0.26, 0.2])
    emissive[gills] = (0.6 + 0.4 * gill)[gills]
    height[gills] = np.where(gill[gills], 0.4, -0.4)
    # The bracket's top: concentric growth zones (bands in t: the fan maps its centre to t = 0.75 and its rim to 1),
    # darker and lighter, velvety, a pale growing margin.
    shelf = m & (t >= 0.75)
    radius = np.clip((t - 0.75) / 0.25, 0.0, 1.0)
    zones = 0.5 + 0.5 * np.cos(radius * 2.0 * np.pi * 7.0 + 1.5 * mottle)
    margin = selva.smoothstep(0.88, 0.97, radius)
    bracket = np.array([0.08, 0.05, 0.03]) * (0.7 + 0.6 * mottle[..., None]) * (0.75 + 0.5 * zones[..., None])
    bracket = bracket * (1.0 - margin[..., None]) + np.array([0.22, 0.18, 0.12]) * margin[..., None]
    albedo[shelf] = bracket[shelf]
    roughness[shelf] = (0.8 + 0.1 * zones)[shelf]
    height[shelf] = (0.4 * zones + 0.2 * grit)[shelf]

    # Occlusion from the relief, region by region.
    occlusion = np.ones((n, n))
    for r in (SOLAR, SOLAR_TAN, BACK, RIM, GLOW, EPI):
        w = window(r)
        occlusion[w] = selva.occlusion(height[w], (1.0, 1.0), radii_mm=(2.0, 6.0, 18.0), strength=0.7, wrap=False)
    albedo *= (0.85 + 0.15 * occlusion)[..., None]

    texel = (1.0, 1.0)
    selva.save_map(ctx, "SelvaCeiba", "Albedo", albedo)
    selva.save_map(ctx, "SelvaCeiba", "Normal", selva.normal_map(height, texel, wrap=False))
    selva.save_map(ctx, "SelvaCeiba", "ORM", np.stack([occlusion, np.clip(roughness, 0.05, 1.0), metallic], axis=2))
    selva.save_map(ctx, "SelvaCeiba", "Emissive", emissive)
