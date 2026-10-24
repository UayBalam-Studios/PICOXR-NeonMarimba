"""Selva hero ceibas (PRD GM-20, Phase 10): the five Yaxché, the Maya world tree, around the clearing at 16 m, from the
reference demo: steel-banded bark trunks on plank buttresses, branches spreading level high up, and flat canopy pads
whose rims glow. Each tree has one band (selva_layout.json: presence, mid, low, lowmid, brilliance) for its canopy and
its sap alike. On one 2048² atlas (SelvaCeiba).

Modules, per tree k (0–4), each built from its own seed:
- Ceiba{k} (AR_CanopyA for the low, lowmid and mid trees, AR_CanopyB for presence and brilliance; slots pick the band):
  trunk, buttresses, branches and canopy; only the canopy rims glow, and they are large areas (safe channels, GM-15).
  Its anchors are where epiphytes grow: first one on each branch (bromeliads sit there), then six on the trunk.
- CeibaGlow{k} (AR_LianaFiber, per-vertex channel = the tree's band): sap lines up the trunk and lianas hanging from the
  branches, their fibre strands lit.
And Bromeliad (click) and ShelfFungus (brilliance), placed by Unity at the anchors under AR_LianaFiber.
Blender +Y is Unity +Z; a tree is modelled around its own origin (Unity places it at its layout position)."""

import math

import numpy as np
from mathutils import Matrix, Vector

import _selva as selva
import nm_blender as nm

SEED = 3106
MAP = 2048

BARK = (0.000, 1.000, 0.000, 0.250)       # u tiles up the trunk (1 per BARK_TILE m), v around
CANOPY = (0.000, 0.500, 0.250, 1.000)     # a pad: v 0 top centre … RIM … 1 bottom centre, u around
GLOW = (0.500, 0.750, 0.250, 1.000)       # sap lines (u < 0.25) and liana cables (u ≥ 0.25), v along
EPI = (0.750, 1.000, 0.250, 1.000)        # bromeliad leaves (v < 0.5) and fungus shelves (v ≥ 0.5)
BARK_TILE = 3.0
RIM = (0.55, 0.66)                        # the canopy rim band within CANOPY's v (fractions)

BUDGETS = {"Ceiba": 10000, "CeibaGlow": 2400, "Bromeliad": 300, "ShelfFungus": 200}
GROUP_A = (0, 1, 2)                       # bands on AR_CanopyA (low, lowmid, mid); 3 and 4 on AR_CanopyB


def region(r, s, t):
    return r[0] + (r[1] - r[0]) * s, r[2] + (r[3] - r[2]) * min(max(t, 0.0), 1.0)


def canopy_slots(band):
    weights = [0.0, 0.0, 0.0]
    weights[band if band in GROUP_A else band - 3] = 1.0
    return tuple(weights)


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    ceiba_maps(ctx, rng)
    layout = selva.layout()

    entries = []
    for k, point in enumerate(layout["ceibas"]):
        tree_rng = np.random.default_rng(SEED + 17 * (k + 1))
        tree = Tree(tree_rng, point["kind"])
        for name, b, budget, anchors in ((f"Ceiba{k}", tree.body(), BUDGETS["Ceiba"], tree.anchors),
                                         (f"CeibaGlow{k}", tree.glow(), BUDGETS["CeibaGlow"], [])):
            triangles = b.finish(sharp_angle=math.radians(60.0))
            obj = b.to_object(ctx)
            selva.lightmap_unwrap(obj)
            mesh, _ = selva.export_module(ctx, obj, name)
            entries.append(selva.module_entry(name, mesh, triangles, budget, anchors=anchors))
            print(f"[SelvaCeiba] {name}: {triangles} triangles, band {point['kind']}")

    for name, b in (("Bromeliad", bromeliad()), ("ShelfFungus", shelf_fungus())):
        triangles = b.finish(sharp_angle=math.radians(60.0))
        obj = b.to_object(ctx)
        selva.lightmap_unwrap(obj)
        mesh, _ = selva.export_module(ctx, obj, name)
        entries.append(selva.module_entry(name, mesh, triangles, BUDGETS[name]))
        print(f"[SelvaCeiba] {name}: {triangles} triangles")
    selva.write_sidecar(ctx, "SelvaCeiba", entries)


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


class Tree:
    def __init__(self, rng, band):
        self.rng = rng
        self.band = band
        self.height = rng.uniform(21.0, 25.0)
        lean = rng.uniform(0.0, 2.0 * math.pi)
        self.lean = Vector((math.cos(lean), math.sin(lean), 0.0)) * rng.uniform(0.3, 0.8)
        self.anchors = []
        self.branches = []

    def spine_at(self, z):
        return Vector((0.0, 0.0, z)) + self.lean * (max(z, 0.0) / self.height) ** 2

    def radius_at(self, z):
        return 0.55 + 0.35 * (1.0 - z / self.height) + 0.9 * math.exp(-max(z, 0.0) / 1.4)

    def body(self):
        b = selva.Builder("Ceiba")
        rng = self.rng
        heights = [-0.6, 0.0, 0.4, 0.9, 1.5, 2.3, 3.3, 4.6, 6.0, 7.6, 9.3, 11.0, 12.8, 14.5, 16.0]
        heights = [z for z in heights if z < self.height - 1.0] + [self.height - 0.6, self.height]
        spine = [self.spine_at(z) for z in heights]
        radii = [self.radius_at(z) for z in heights]
        radii[-1] *= 0.6
        tube(b, spine, radii, 20, lambda i: heights[i] / BARK_TILE, (BARK[2], BARK[3]))

        # Plank buttresses: thin fins from the trunk down and out to the ground.
        for j in range(5):
            azimuth = 2.0 * math.pi * j / 5.0 + rng.uniform(-0.25, 0.25)
            self.buttress(b, azimuth, rng.uniform(3.6, 5.2), rng.uniform(2.6, 3.6))

        # Branches spreading level from high on the trunk, each ending under a canopy pad.
        slots = canopy_slots(self.band)
        count = 6
        for j in range(count):
            z = self.height * rng.uniform(0.72, 0.95)
            azimuth = 2.0 * math.pi * (j + rng.uniform(-0.25, 0.25)) / count
            direction = Vector((math.cos(azimuth), math.sin(azimuth), 0.0))
            reach = rng.uniform(4.0, 6.5)
            start = self.spine_at(z)
            points = [start + direction * (reach * t) + Vector((0.0, 0.0, rng.uniform(1.0, 2.2) * math.sin(t * 1.4)))
                      for t in np.linspace(0.0, 1.0, 7)]
            tube(b, points, [0.42 * (1.0 - 0.75 * t) + 0.06 for t in np.linspace(0.0, 1.0, 7)], 8,
                 lambda i: i * reach / 6.0 / BARK_TILE, (BARK[2], BARK[3]))
            self.branches.append(points)
            self.pad(b, points[-1] + Vector((0.0, 0.0, 0.35)), rng.uniform(2.2, 3.2), slots)
            self.pad(b, points[3] + Vector((0.0, 0.0, 0.6)), rng.uniform(1.6, 2.2), slots)
            self.anchors.append(tuple(points[2] + Vector((0.0, 0.0, 0.3))))
        self.pad(b, self.spine_at(self.height + 0.3), rng.uniform(2.6, 3.4), slots)

        # Epiphytes on the trunk, all round it, between the buttresses and the crown.
        for j in range(6):
            z = rng.uniform(3.5, self.height * 0.65)
            azimuth = 2.0 * math.pi * (j + rng.uniform(-0.3, 0.3)) / 6.0
            out = Vector((math.cos(azimuth), math.sin(azimuth), 0.0))
            self.anchors.append(tuple(self.spine_at(z) + out * (self.radius_at(z) + 0.03)))
        return b

    def buttress(self, b, azimuth, top, reach):
        """A plank fin in the vertical plane at `azimuth`: from `top` m up the trunk down to `reach` m out."""
        out = Vector((math.cos(azimuth), math.sin(azimuth), 0.0))
        side = Vector((-out.y, out.x, 0.0))
        stations = 8
        for sign in (1.0, -1.0):
            rows = []
            for i in range(stations + 1):
                t = i / stations
                z = top * (1.0 - t) - 0.5 * t
                inner = self.radius_at(max(z, 0.0)) * 0.85
                outer = inner + (reach - inner) * math.sin(t * math.pi * 0.5) ** 0.8
                thickness = 0.16 * (1.0 - 0.6 * t) + 0.05
                rows.append([self.spine_at(max(z, 0.0)) + out * (inner + (outer - inner) * f) + Vector((0.0, 0.0, z - max(z, 0.0)))
                             + side * (sign * thickness * (1.0 - 0.7 * f)) for f in (0.0, 0.33, 0.66, 1.0)])
            verts = [[b.vert(tuple(p)) for p in row] for row in rows]
            for i in range(stations):
                for c in range(3):
                    quad = [verts[i][c], verts[i][c + 1], verts[i + 1][c + 1], verts[i + 1][c]]
                    uvs = [region(BARK, 0.1 * i, c / 3.0), region(BARK, 0.1 * i, (c + 1) / 3.0),
                           region(BARK, 0.1 * (i + 1), (c + 1) / 3.0), region(BARK, 0.1 * (i + 1), c / 3.0)]
                    b.face(quad, uvs, facing=tuple(side * sign))
        # The fin's outer edge, closing the two sides.
        edge_rows = []
        for sign in (1.0, -1.0):
            row = []
            for i in range(stations + 1):
                t = i / stations
                z = top * (1.0 - t) - 0.5 * t
                inner = self.radius_at(max(z, 0.0)) * 0.85
                outer = inner + (reach - inner) * math.sin(t * math.pi * 0.5) ** 0.8
                thickness = (0.16 * (1.0 - 0.6 * t) + 0.05) * 0.3
                row.append(b.vert(tuple(self.spine_at(max(z, 0.0)) + out * outer + Vector((0.0, 0.0, z - max(z, 0.0)))
                                        + side * (sign * thickness))))
            edge_rows.append(row)
        for i in range(stations):
            quad = [edge_rows[0][i], edge_rows[1][i], edge_rows[1][i + 1], edge_rows[0][i + 1]]
            b.face(quad, [region(BARK, 0.1 * i, 0.0), region(BARK, 0.1 * i, 0.1), region(BARK, 0.1 * (i + 1), 0.1),
                          region(BARK, 0.1 * (i + 1), 0.0)], facing=tuple(out + Vector((0.0, 0.0, 0.3))))

    def pad(self, b, centre, radius, slots):
        """A flat canopy pad: a lumpy dome on top, its rim (glowing), a shallow underside."""
        rng = self.rng
        sides = 20
        phase = rng.uniform(0.0, 6.3)
        lumps = [1.0 + 0.09 * math.sin(3.0 * a + phase) + 0.05 * math.sin(7.0 * a + 2.0 * phase)
                 for a in np.linspace(0.0, 2.0 * math.pi, sides, endpoint=False)]
        # (radius fraction, height, v): top centre → rim → bottom centre.
        profile = [(0.0, 0.9, 0.0), (0.45, 0.8, 0.22), (0.8, 0.55, 0.42), (1.0, 0.2, RIM[0]), (1.0, 0.0, RIM[1]),
                   (0.7, -0.35, 0.82), (0.0, -0.45, 1.0)]
        rings = []
        for fr, h, v in profile:
            ring = []
            for s in range(sides + 1):
                a = 2.0 * math.pi * s / sides
                r = radius * fr * lumps[s % sides]
                ring.append((centre + Vector((math.cos(a) * r, math.sin(a) * r, h * radius * 0.35)), v))
            rings.append(ring)
        verts = [[b.vert(tuple(p)) for p, _ in ring] for ring in rings]
        for i in range(len(profile) - 1):
            for s in range(sides):
                quad = [verts[i][s], verts[i][s + 1], verts[i + 1][s + 1], verts[i + 1][s]]
                uvs = [region(CANOPY, s / sides, rings[i][s][1]), region(CANOPY, (s + 1) / sides, rings[i][s + 1][1]),
                       region(CANOPY, (s + 1) / sides, rings[i + 1][s + 1][1]), region(CANOPY, s / sides, rings[i + 1][s][1])]
                mid = (rings[i][s][0] + rings[i + 1][s][0]) * 0.5 - centre
                if i == 0 or i == len(profile) - 2:
                    tri = [quad[0], quad[2], quad[3]] if i == 0 else [quad[0], quad[1], quad[2]]
                    tri_uvs = [uvs[0], uvs[2], uvs[3]] if i == 0 else [uvs[0], uvs[1], uvs[2]]
                    b.face(tri, tri_uvs, slots, facing=(0.0, 0.0, 1.0) if i == 0 else (0.0, 0.0, -1.0))
                    continue
                b.face(quad, uvs, slots, facing=tuple(mid))

    def glow(self):
        """Sap lines up the trunk and lianas hanging from the branches (fibre strands lit, the tree's band)."""
        b = selva.Builder("CeibaGlow")
        rng = self.rng
        for j in range(4):
            azimuth = 2.0 * math.pi * j / 4.0 + rng.uniform(-0.3, 0.3)
            spin = rng.uniform(-0.25, 0.25)
            points, normals = [], []
            for z in np.linspace(0.6, self.height * 0.78, 22):
                a = azimuth + spin * z / self.height * 2.0 * math.pi
                out = Vector((math.cos(a), math.sin(a), 0.0))
                points.append(self.spine_at(z) + out * (self.radius_at(z) + 0.025))
                normals.append(out)
            rows = []
            for p, n in zip(points, normals):
                side = n.cross(Vector((0.0, 0.0, 1.0))).normalized()
                rows.append([p - side * 0.03, p + side * 0.03])
            b.grid([[b.vert(tuple(c)) for c in row] for row in rows],
                   lambda r, c: region(GLOW, 0.0 if c == 0 else 0.25, r / (len(rows) - 1)), facing=lambda r, c: tuple(normals[r]))
        for points in self.branches[:5]:
            anchor = points[int(rng.integers(3, 6))]
            drop = rng.uniform(6.0, 11.0)
            sway = Vector((rng.uniform(-0.6, 0.6), rng.uniform(-0.6, 0.6), 0.0))
            cable = [anchor + sway * (t * t) - Vector((0.0, 0.0, drop * t)) for t in np.linspace(0.0, 1.0, 12)]
            # u along the cable within the cable part of GLOW, v around.
            tube(b, cable, [0.035] * len(cable), 5, lambda i: GLOW[0] + (GLOW[1] - GLOW[0]) * (0.25 + 0.75 * i / 11.0),
                 (GLOW[2], GLOW[3]))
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
    b.lathe((0.0, 0.0, 0.0), [(0.04, 0.0), (0.05, 0.08), (0.0, 0.14)], 8, [(0.25 + 0.75 * 0.25, 0.25 + 0.75 * 0.45)] * 2,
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
    fibres = selva.spectral_noise((n, n), rng, beta=2.0, low_cut=6.0, stretch=(1.0, 12.0))
    mottle = selva.spectral_noise((n, n), rng, beta=2.6, low_cut=3.0)

    def local(r):
        mask = (U >= r[0]) & (U < r[1]) & (V >= r[2]) & (V < r[3])
        return mask, (U - r[0]) / (r[1] - r[0]), (V - r[2]) / (r[3] - r[2])

    # Bark: grey-brown ceiba bark in long fibres (along u, up the trunk), with a riveted steel collar every tile.
    m, s, t = local(BARK)
    collar = m & (np.mod(s, 1.0) > 0.93)
    rivets = collar & (np.abs(np.mod(t * 24.0, 1.0) - 0.5) < 0.15) & (np.abs(np.mod(s, 1.0) - 0.965) < 0.012)
    albedo[m] = np.array([0.045, 0.038, 0.030])[None, :] * (0.6 + 0.8 * fibres[m][:, None]) * (0.8 + 0.4 * mottle[m][:, None])
    height[m] = 2.0 * fibres[m]
    albedo[collar] = np.array([0.12, 0.12, 0.13])
    metallic[collar] = 1.0
    roughness[collar] = 0.35
    height[collar] = 2.5
    height[rivets] = 3.2

    # Canopy pads: dark leaf clusters on top, the rim lit, a darker underside.
    m, s, t = local(CANOPY)
    leaves = selva.spectral_noise((n, n), rng, beta=1.6, low_cut=20.0)
    albedo[m] = np.array([0.028, 0.065, 0.030])[None, :] * (0.6 + 0.8 * leaves[m][:, None])
    height[m] = 3.0 * leaves[m]
    rim_centre = (RIM[0] + RIM[1]) * 0.5
    rim = np.exp(-((t - rim_centre) / ((RIM[1] - RIM[0]) * 0.5)) ** 2)
    emissive[m] = rim[m] * (0.75 + 0.25 * leaves[m])
    under = m & (t > RIM[1])
    albedo[under] *= 0.5
    roughness[m] = 0.7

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
    albedo[leaves] = np.array([0.05, 0.012, 0.025])
    albedo[leaves & (np.mod(t * 40.0, 1.0) < 0.3)] = np.array([0.02, 0.045, 0.015])
    heart = m & (t >= 0.25) & (t < 0.5)
    albedo[heart] = np.array([0.4, 0.12, 0.25])
    emissive[heart] = 1.0
    gills = m & (t >= 0.5) & (t < 0.75)
    albedo[gills] = np.array([0.3, 0.26, 0.2])
    emissive[gills] = (0.6 + 0.4 * (np.abs(np.mod(s * 30.0, 1.0) - 0.5) < 0.2))[gills]
    shelf = m & (t >= 0.75)
    albedo[shelf] = np.array([0.08, 0.05, 0.03]) * (0.7 + 0.6 * mottle[shelf][:, None])

    texel = (1.0, 1.0)
    selva.save_map(ctx, "SelvaCeiba", "Albedo", albedo)
    selva.save_map(ctx, "SelvaCeiba", "Normal", selva.normal_map(height, texel, wrap=False))
    selva.save_map(ctx, "SelvaCeiba", "ORM", np.stack([np.ones((n, n)), np.clip(roughness, 0.05, 1.0), metallic], axis=2))
    selva.save_map(ctx, "SelvaCeiba", "Emissive", emissive)
