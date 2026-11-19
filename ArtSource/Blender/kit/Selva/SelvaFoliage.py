"""Selva foliage (PRD GM-20, Phase 10): the plants around the deck, from the reference demo, on one 2048² atlas
(SelvaFoliage). Every leaf is geometry, two-sided (no alpha testing on mobile). Corner colour Slots: rgb picks the
emission slot, a the wind weight (0 at the root, 1 at the tips; NM_Lit _NM_WIND sways ≤ 5 cm in Idle).

Modules (Unity merges the placed copies per material, StaticCombiner):
- Heliconia (material AR_Heliconia, per-vertex channel): a pseudostem, four paddle leaves turned away from the deck,
  and an upright inflorescence: boat-shaped bracts alternating up a zigzag rachis, in the plane facing the deck (+Y).
  The bracts glow in their pitch class's sonochromatic colour (Unity writes the channel into each copy).
- Monstera, Fern, Palm and their LOD1s (…Lod1), Mushroom (AR_Understory, slots): the demo's PCB-vein leaves. Monstera leaves
  (the demo's broadleaf) are large, split like Monstera deliciosa and veined with circuit traces (slot 1, presence), on
  long petioles with chrome joints; fern pinnae and palm leaflets glow along their midveins (fern slot 2, palm slot 1);
  the palm is the demo's tall one, 9 m on a ringed trunk; the mushrooms' purple caps and gills glow (slot 3,
  brilliance).
- BeaconStalk (1 m, scaled to each lantern's height) and BeaconPod (AR_NoteBeacon, note mode): the note lanterns, a
  faceted crystal in a chrome cage on a curved cane with chrome bands, a chrome cap with a cross finial; the crystal
  lights in its note's colour, whitening when that note is struck (Unity writes the note per copy).
Fronts face Blender +Y (Unity +Z, toward the deck when placed)."""

import math

import numpy as np
from mathutils import Matrix, Vector

import _selva as selva
import nm_blender as nm

SEED = 3104
MAP = 2048

# The atlas: (u0, u1, v0, v1).
LEAF = (0.000, 0.250, 0.500, 1.000)      # heliconia blade, along v
BRACT = (0.250, 0.375, 0.750, 1.000)
STEM = (0.375, 0.500, 0.750, 1.000)
CRYSTAL = (0.250, 0.500, 0.500, 0.750)   # a lantern's faceted crystal
MONSTERA = (0.500, 1.000, 0.500, 1.000)
PINNA = (0.000, 0.250, 0.000, 0.500)     # fern pinna and palm leaflet: a lanceolate leaflet, along v
ROSETTE = (0.250, 0.500, 0.000, 0.250)   # bromeliad strap leaves
CHROME = (0.250, 0.500, 0.250, 0.500)    # chrome joints, bands, caps
CAP = (0.500, 0.750, 0.000, 0.500)       # mushroom cap: top (v 0–0.25), gills (v 0.25–0.5)
BARK = (0.750, 1.000, 0.000, 0.500)      # petioles, palm trunk, pole

SLOT_VEINS = (1.0, 0.0, 0.0)             # AR_Understory
SLOT_FERN = (0.0, 1.0, 0.0)              # AR_Fern
SLOT_FUNGI = (0.0, 0.0, 1.0)             # AR_Fungi
NONE = (0.0, 0.0, 0.0)

BUDGETS = {"Heliconia": 1300, "Monstera": 1400, "MonsteraLod1": 400, "Fern": 1300, "FernLod1": 420, "Palm": 2600,
           "PalmLod1": 800, "Mushroom": 900, "BeaconStalk": 200, "BeaconPod": 600}


def region(r, s, t):
    """A point in an atlas region from fractions (s across u, t along v)."""
    return r[0] + (r[1] - r[0]) * min(max(s, 0.0), 1.0), r[2] + (r[3] - r[2]) * min(max(t, 0.0), 1.0)


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    foliage_maps(ctx, rng)

    builders = {
        "Heliconia": heliconia(),
        "Monstera": monstera(leaves=6, rows=7, cols=6, seed=1), "MonsteraLod1": monstera(leaves=4, rows=3, cols=4, seed=1),
        "Fern": fern(fronds=8, pairs=12, seed=2), "FernLod1": fern(fronds=5, pairs=5, seed=2),
        "Palm": palm(fronds=10, pairs=12, seed=3), "PalmLod1": palm(fronds=6, pairs=5, seed=3),
        "Mushroom": mushrooms(seed=4),
        "BeaconStalk": beacon_stalk(), "BeaconPod": beacon_pod(),
    }
    meshes = {}
    triangles = {}
    for name, b in builders.items():
        triangles[name] = b.finish(sharp_angle=math.radians(70.0))
        obj = b.to_object(ctx)
        selva.lightmap_unwrap(obj)
        meshes[name], _ = selva.export_module(ctx, obj, name)
        print(f"[SelvaFoliage] {name}: {triangles[name]} triangles")

    entries = []
    for name in ("Heliconia", "Monstera", "Fern", "Palm", "Mushroom", "BeaconStalk", "BeaconPod"):
        lod1 = meshes.get(f"{name}Lod1", "")
        if lod1 and triangles[f"{name}Lod1"] > BUDGETS[f"{name}Lod1"]:
            raise RuntimeError(f"{lod1}: {triangles[name + 'Lod1']} triangles > budget {BUDGETS[name + 'Lod1']}")
        entries.append(selva.module_entry(name, meshes[name], triangles[name], BUDGETS[name], lod1=lod1))
    selva.write_sidecar(ctx, "SelvaFoliage", entries)


# ---------------------------------------------------------------- geometry helpers

def two_sided_strip(b, rows, uv, slots, wind):
    """A sheet over rows of points (each a list of Vectors), front and back: the back's verts are its own, so each side
    keeps its normal. uv(r, c) and wind(r, c) per point."""
    for side in (1.0, -1.0):
        verts = [[b.vert(tuple(p)) for p in row] for row in rows]
        for r in range(len(rows) - 1):
            for c in range(len(rows[r]) - 1):
                quad = [verts[r][c], verts[r][c + 1], verts[r + 1][c + 1], verts[r + 1][c]]
                if side < 0.0:
                    quad.reverse()
                uvs = [uv(r, c), uv(r, c + 1), uv(r + 1, c + 1), uv(r + 1, c)]
                if side < 0.0:
                    uvs.reverse()
                weights = [wind(r, c), wind(r, c + 1), wind(r + 1, c + 1), wind(r + 1, c)]
                if side < 0.0:
                    weights.reverse()
                face = b.bm.faces.new(quad)
                for loop, uv_, w in zip(face.loops, uvs, weights):
                    loop[b.uv].uv = uv_
                    loop[b.slots] = (slots[0], slots[1], slots[2], w)
                face.smooth = True


def two_sided_poly(b, points, uvs, slots, winds):
    """One flat polygon (a leaflet), front and back."""
    for side in (1.0, -1.0):
        order = range(len(points)) if side > 0.0 else range(len(points) - 1, -1, -1)
        verts = [b.vert(tuple(points[i])) for i in order]
        face = b.bm.faces.new(verts)
        for loop, i in zip(face.loops, order):
            loop[b.uv].uv = uvs[i]
            loop[b.slots] = (slots[0], slots[1], slots[2], winds[i])
        face.smooth = True


def curve(points, t):
    """A point along a polyline of Vectors at fraction t (by length)."""
    lengths = [(points[i + 1] - points[i]).length for i in range(len(points) - 1)]
    target = t * sum(lengths)
    for i, length in enumerate(lengths):
        if target <= length or i == len(lengths) - 1:
            f = target / length if length > 0.0 else 0.0
            return points[i].lerp(points[i + 1], min(f, 1.0))
        target -= length
    return points[-1]


def arch(origin, direction, length, rise, droop, steps):
    """A leaf's midrib: from `origin` along horizontal `direction`, rising then drooping (a quadratic)."""
    d = Vector((direction[0], direction[1], 0.0)).normalized()
    return [origin + d * (length * t) + Vector((0.0, 0.0, rise * t - droop * t * t)) for t in (i / steps for i in range(steps + 1))]


def stem(b, base, top, radius_base, radius_top, sides, band, wind_base=0.0, wind_top=1.0, slots=NONE):
    """A tapered tube from base to top (Vectors), UV around × along in `band`."""
    axis = (top - base)
    length = axis.length
    rotation = axis.to_track_quat("Z", "Y").to_matrix().to_4x4()
    rings = []
    for k, (radius, w) in enumerate(((radius_base, wind_base), (radius_top, wind_top))):
        ring = []
        for s in range(sides + 1):
            a = 2.0 * math.pi * s / sides
            local = Vector((radius * math.cos(a), radius * math.sin(a), length * k))
            ring.append(base + rotation @ local)
        rings.append((ring, w))
    verts = [[b.vert(tuple(p)) for p in ring] for ring, _ in rings]
    for s in range(sides):
        quad = [verts[0][s], verts[0][s + 1], verts[1][s + 1], verts[1][s]]
        uvs = [region(band, s / sides, 0.0), region(band, (s + 1) / sides, 0.0), region(band, (s + 1) / sides, 1.0),
               region(band, s / sides, 1.0)]
        mid = (Vector(quad[0].co) + Vector(quad[1].co)) * 0.5
        out = mid - (base + axis * 0.0)
        out -= axis.normalized() * out.dot(axis.normalized())
        face = b.face(quad, uvs, slots, wind=0.0, facing=tuple(out))
        for loop in face.loops:
            t = (Vector(loop.vert.co) - base).dot(axis) / (length * length)
            loop[b.slots] = (slots[0], slots[1], slots[2], wind_base + (wind_top - wind_base) * t)


# ---------------------------------------------------------------- heliconia

HELICONIA_STEM = 1.25
BRACTS = 9
RACHIS = 0.95


def heliconia():
    b = selva.Builder("Heliconia")
    top = Vector((0.0, 0.0, HELICONIA_STEM))
    stem(b, Vector((0.0, 0.0, -0.05)), top, 0.035, 0.026, 6, STEM, 0.0, 0.55)

    # Four paddle leaves on petioles, off the sides and back, so the inflorescence shows from the deck.
    for k, (azimuth, height, length) in enumerate(((60.0, 0.45, 1.2), (125.0, 0.70, 1.3), (-60.0, 0.55, 1.25),
                                                   (-135.0, 0.80, 1.15))):
        a = math.radians(azimuth)
        direction = (math.sin(a), math.cos(a))
        origin = Vector((0.0, 0.0, height))
        midrib = arch(origin, direction, length, 0.55, 0.45, 9)
        side = Vector((math.cos(a), -math.sin(a), 0.0))
        rows = []
        for i, p in enumerate(midrib):
            t = i / (len(midrib) - 1)
            blade = 0.0 if t < 0.22 else math.sin(math.pi * min((t - 0.22) / 0.78, 1.0)) ** 0.7
            half = 0.17 * blade + 0.008
            rows.append([p + side * (-half) + Vector((0, 0, 0.02 * blade)), p, p + side * half + Vector((0, 0, 0.02 * blade))])
        two_sided_strip(b, rows, lambda r, c: region(LEAF, c / 2.0, r / (len(rows) - 1)), NONE,
                        lambda r, c: min(1.0, 0.45 + 0.55 * r / (len(rows) - 1)))

    # The inflorescence: a zigzag rachis up from the stem with bracts alternating left and right (x), facing +Y.
    nodes = [top]
    for i in range(BRACTS):
        t = (i + 1) / BRACTS
        nodes.append(Vector((0.022 * (1 if i % 2 == 0 else -1), 0.0, HELICONIA_STEM + RACHIS * t)))
    for i in range(len(nodes) - 1):
        w0, w1 = 0.55 + 0.45 * i / BRACTS, 0.55 + 0.45 * (i + 1) / BRACTS
        stem(b, nodes[i], nodes[i + 1], 0.016, 0.013, 4, STEM, w0, w1)
    for i in range(BRACTS):
        side = 1.0 if i % 2 == 0 else -1.0
        size = 0.34 - 0.02 * i
        bract(b, nodes[i + 1], side, size, 0.6 + 0.4 * (i + 1) / BRACTS)
    return b


def bract(b, base, side, length, wind):
    """A boat-shaped bract from a rachis node, pointing up and out to one side, open upward: U-shaped sections along it."""
    direction = Vector((side * math.sin(math.radians(58.0)), 0.0, math.cos(math.radians(58.0))))
    across = Vector((0.0, 1.0, 0.0))
    up = direction.cross(across).normalized() * side       # perpendicular to the bract, upward: the lips are up
    stations = 5
    rows = []
    for j in range(stations + 1):
        t = j / stations
        width = 0.055 * math.sin(math.pi * min(t * 0.92 + 0.08, 1.0)) ** 0.6
        depth = 0.040 * math.sin(math.pi * min(t * 0.9 + 0.1, 1.0))
        centre = base + direction * (length * t) + Vector((0.0, 0.0, 0.03 * t * t))
        row = []
        for k in range(5):
            angle = math.pi * k / 4.0                     # a half-circle across: lip, keel, lip
            row.append(centre + across * (-math.cos(angle) * width) + up * (-math.sin(angle) * depth + depth * 0.5))
        rows.append(row)
    two_sided_strip(b, rows, lambda r, c: region(BRACT, c / 4.0, r / stations), NONE, lambda r, c: wind)


# ---------------------------------------------------------------- understory

def monstera(leaves, rows, cols, seed):
    """Monstera deliciosa: leaves on long petioles from a central base, split in from the edges between the lobes."""
    rng = np.random.default_rng(SEED + seed)
    b = selva.Builder("Monstera" if rows > 3 else "MonsteraLod1")
    for k in range(leaves):
        azimuth = math.radians(-150.0 + 300.0 * (k + 0.5) / leaves + rng.uniform(-12.0, 12.0))
        direction = Vector((math.sin(azimuth), math.cos(azimuth), 0.0))
        size = rng.uniform(0.8, 1.15)
        petiole_top = direction * rng.uniform(0.4, 0.8) + Vector((0.0, 0.0, rng.uniform(0.9, 1.5)))
        stem(b, Vector((0.0, 0.0, -0.03)), petiole_top, 0.02, 0.014, 5, BARK, 0.0, 0.5)
        if rows > 3:                                       # a chrome joint where the blade meets the petiole
            b.box(tuple(petiole_top), (0.06, 0.06, 0.06), selva.stretch(CHROME), NONE)
        side = Vector((direction.y, -direction.x, 0.0))
        grid = []
        for i in range(rows + 1):
            t = i / rows
            # A heart-shaped blade: widest a third of the way, a notch at the base.
            half = size * 0.48 * math.sin(math.pi * (0.12 + 0.88 * t)) ** 0.7 * (1.0 - 0.25 * t)
            along = petiole_top + direction * (size * t * 0.95) + Vector((0.0, 0.0, size * (0.18 * t - 0.42 * t * t)))
            grid.append([along + side * (half * (2.0 * c / cols - 1.0)) + Vector((0.0, 0.0, 0.05 * size * (2.0 * c / cols - 1.0) ** 2))
                         for c in range(cols + 1)])
        splits = set()
        if rows > 3:
            for i in (2, 4, 6):
                if i < rows:
                    for c in (0, cols - 1):
                        splits.add((i, c))
        for side_sign in (1.0, -1.0):
            verts = [[b.vert(tuple(p)) for p in row] for row in grid]
            for i in range(rows):
                for c in range(cols):
                    if (i, c) in splits:
                        continue
                    quad = [verts[i][c], verts[i][c + 1], verts[i + 1][c + 1], verts[i + 1][c]]
                    uvs = [region(MONSTERA, c / cols, i / rows), region(MONSTERA, (c + 1) / cols, i / rows),
                           region(MONSTERA, (c + 1) / cols, (i + 1) / rows), region(MONSTERA, c / cols, (i + 1) / rows)]
                    winds = [0.5 + 0.5 * i / rows, 0.5 + 0.5 * i / rows, 0.5 + 0.5 * (i + 1) / rows, 0.5 + 0.5 * (i + 1) / rows]
                    if side_sign < 0.0:
                        quad.reverse()
                        uvs.reverse()
                        winds.reverse()
                    face = b.bm.faces.new(quad)
                    for loop, uv, w in zip(face.loops, uvs, winds):
                        loop[b.uv].uv = uv
                        loop[b.slots] = (*SLOT_VEINS, w)
                    face.smooth = True
    return b


def pinnate(b, origin, direction, length, rise, droop, pairs, leaflet, slots, rng, steps=8):
    """A pinnate frond: a rachis strip and `pairs` pairs of lanceolate leaflets (two triangles each), two-sided."""
    midrib = arch(origin, direction, length, rise, droop, steps)
    side = Vector((direction[1], -direction[0], 0.0)).normalized()
    rows = [[p - side * 0.006, p + side * 0.006] for p in midrib]
    two_sided_strip(b, rows, lambda r, c: region(BARK, c, r / steps), NONE, lambda r, c: r / steps)
    for i in range(pairs):
        t = 0.15 + 0.82 * (i + 0.5) / pairs
        p = curve(midrib, t)
        ahead = (curve(midrib, min(t + 0.02, 1.0)) - curve(midrib, max(t - 0.02, 0.0))).normalized()
        span = leaflet[0] * (1.0 - 0.55 * t) * rng.uniform(0.9, 1.1)
        width = leaflet[1] * (1.0 - 0.4 * t)
        for s in (1.0, -1.0):
            out = (side * s * 0.85 + ahead * 0.5).normalized() + Vector((0.0, 0.0, -0.15))
            tip = p + out * span
            mid = p + out * (span * 0.45)
            normal = out.cross(Vector((0.0, 0.0, 1.0))).normalized()
            points = [p, mid + normal * width, tip, mid - normal * width]
            uvs = [region(PINNA, 0.5, 0.0), region(PINNA, 1.0, 0.45), region(PINNA, 0.5, 1.0), region(PINNA, 0.0, 0.45)]
            two_sided_poly(b, points, uvs, slots, [t, t + 0.1, min(1.0, t + 0.2), t + 0.1])


def fern(fronds, pairs, seed):
    rng = np.random.default_rng(SEED + seed)
    b = selva.Builder("Fern" if pairs > 5 else "FernLod1")
    for k in range(fronds):
        azimuth = math.radians(360.0 * k / fronds + rng.uniform(-15.0, 15.0))
        direction = (math.sin(azimuth), math.cos(azimuth))
        leaflet = (0.17, 0.03) if pairs > 5 else (0.22, 0.04)
        pinnate(b, Vector((0.0, 0.0, 0.02)), direction, rng.uniform(0.85, 1.15), 0.6, 0.75, pairs, leaflet, SLOT_FERN, rng,
                steps=8 if pairs > 5 else 4)
    return b


def palm(fronds, pairs, seed):
    """The demo's tall palm: a 9 m trunk of stacked rings, leaning a little, a crown of long arching pinnate fronds
    whose midribs glow (slot 1)."""
    rng = np.random.default_rng(SEED + seed)
    b = selva.Builder("Palm" if pairs > 5 else "PalmLod1")
    height = 9.0
    lean = Vector((rng.uniform(-0.5, 0.5), rng.uniform(-0.5, 0.5), 0.0))
    rings = 12 if pairs > 5 else 6
    points = [Vector((0.0, 0.0, -0.1)) + lean * (t * t) + Vector((0.0, 0.0, height * t)) for t in np.linspace(0.0, 1.0, rings + 1)]
    for i in range(rings):
        r0, r1 = 0.2 - 0.07 * i / rings, 0.2 - 0.07 * (i + 1) / rings
        stem(b, points[i], points[i + 1], r0, r1 * 0.92, 8 if pairs > 5 else 6, BARK, 0.3 * i / rings, 0.3 * (i + 1) / rings)
        if pairs > 5 and i % 2 == 1:                       # a chrome band at every other joint
            stem(b, points[i + 1] - Vector((0.0, 0.0, 0.06)), points[i + 1] + Vector((0.0, 0.0, 0.06)), r1 + 0.02, r1 + 0.02, 8,
                 CHROME, 0.3, 0.3)
    top = points[-1]
    for k in range(fronds):
        azimuth = math.radians(360.0 * k / fronds + rng.uniform(-12.0, 12.0))
        direction = (math.sin(azimuth), math.cos(azimuth))
        leaflet = (0.48, 0.05) if pairs > 5 else (0.6, 0.07)
        pinnate(b, top, direction, rng.uniform(2.6, 3.4), 1.1, 2.4, pairs, leaflet, SLOT_VEINS, rng, steps=10 if pairs > 5 else 5)
    return b


def mushrooms(seed):
    """A cluster of glowing mushrooms (the demo's purple caps): six slim stems and domed caps, the caps and their gills
    glowing (slot 3)."""
    rng = np.random.default_rng(SEED + seed)
    b = selva.Builder("Mushroom")
    for k in range(6):
        a = rng.uniform(0.0, 2.0 * math.pi)
        r = 0.0 if k == 0 else rng.uniform(0.1, 0.3)
        height = rng.uniform(0.14, 0.32) * (1.4 if k == 0 else 1.0)
        cap = rng.uniform(0.07, 0.12) * (1.3 if k == 0 else 1.0)
        x, y = r * math.cos(a), r * math.sin(a)
        b.lathe((x, y, -0.02), [(0.016, 0.0), (0.012, height)], 6, [(BARK[2], BARK[2] + 0.1)],
                slots=lambda seg: NONE, u_range=BARK[:2])
        profile = [(0.012, height - 0.004), (cap, height - 0.006), (cap * 0.92, height + cap * 0.25),
                   (cap * 0.55, height + cap * 0.55), (0.0, height + cap * 0.65)]
        bands = [(CAP[2] + 0.25, CAP[2] + 0.5), (CAP[2] + 0.0, CAP[2] + 0.08), (CAP[2] + 0.08, CAP[2] + 0.18),
                 (CAP[2] + 0.18, CAP[2] + 0.25)]
        b.lathe((x, y, -0.02), profile, 10, bands, slots=lambda seg: SLOT_FUNGI, u_range=CAP[:2])
    return b


# ---------------------------------------------------------------- note lanterns

def beacon_stalk():
    """A 1 m cane (Unity scales it to the lantern's height), bowing a little toward the deck, two chrome bands on it."""
    b = selva.Builder("BeaconStalk")
    points = [Vector((0.0, 0.06 * math.sin(math.pi * t), t)) for t in np.linspace(-0.08, 1.0, 6)]
    for i in range(len(points) - 1):
        stem(b, points[i], points[i + 1], 0.024 - 0.006 * i / 5.0, 0.024 - 0.006 * (i + 1) / 5.0, 6, BARK, 0.0, 0.0)
    for z in (0.3, 0.72):
        p = Vector((0.0, 0.06 * math.sin(math.pi * z), z))
        stem(b, p - Vector((0.0, 0.0, 0.025)), p + Vector((0.0, 0.0, 0.025)), 0.03, 0.03, 6, CHROME, 0.0, 0.0)
    return b


def beacon_pod():
    """The lantern, 0.47 m from its foot (0.25 m below the origin) to the cross: an eight-sided crystal, faceted (wide at
    its waist, pointed below and above), caged by four chrome ribs with a band round its waist, in a chrome cap with a
    cross finial; the crystal glows in its note's colour."""
    b = selva.Builder("BeaconPod")
    crystal = [(0.004, -0.25), (0.05, -0.19), (0.09, -0.08), (0.10, 0.01), (0.08, 0.12), (0.04, 0.20), (0.03, 0.215)]
    bands = [(CRYSTAL[2] + (CRYSTAL[3] - CRYSTAL[2]) * k / 6.0, CRYSTAL[2] + (CRYSTAL[3] - CRYSTAL[2]) * (k + 1) / 6.0)
             for k in range(6)]
    b.lathe((0.0, 0.0, 0.0), crystal, 8, bands, u_range=CRYSTAL[:2])
    for k in range(4):                                    # the cage's ribs, just proud of the crystal
        a = math.radians(90.0 * k)
        out = Vector((math.cos(a), math.sin(a), 0.0))
        ribs = [out * (r + 0.008) + Vector((0.0, 0.0, z)) for r, z in crystal[1:]]
        for p0, p1 in zip(ribs, ribs[1:]):
            stem(b, p0, p1, 0.005, 0.005, 4, CHROME, 0.0, 0.0)
    band = [(0.104, -0.014), (0.111, -0.006), (0.111, 0.006), (0.104, 0.014)]
    b.lathe((0.0, 0.0, 0.01), band, 8, [(CHROME[2], CHROME[3])] * (len(band) - 1), u_range=CHROME[:2])
    cap = [(0.04, 0.20), (0.055, 0.22), (0.05, 0.26), (0.022, 0.285), (0.008, 0.29), (0.006, 0.42), (0.0, 0.43)]
    b.lathe((0.0, 0.0, 0.0), cap, 8, [(CHROME[2], CHROME[3])] * (len(cap) - 1), u_range=CHROME[:2])
    b.box((0.0, 0.0, 0.375), (0.07, 0.012, 0.012), selva.stretch(CHROME), NONE)      # the cross
    return b


# ---------------------------------------------------------------- the SelvaFoliage atlas

def foliage_maps(ctx, rng):
    """The atlas, region by region. Each region paints a height field (mm, about 1 mm per pixel) with its colours; the
    occlusion comes from that height region by region (selva.occlusion), so veins, rings and grooves darken the lightmap's
    light as they would the sky's. The emission masks are the slots' and stay as the reactive look expects."""
    n = MAP
    u = (np.arange(n) + 0.5) / n
    v = (np.arange(n) + 0.5) / n
    U, V = np.meshgrid(u, v)
    albedo = np.zeros((n, n, 3))
    emissive = np.zeros((n, n))
    height = np.zeros((n, n))
    roughness = np.full((n, n), 0.6)
    metallic = np.zeros((n, n))
    occlusion = np.ones((n, n))
    mottle = selva.spectral_noise((n, n), rng, beta=2.4, low_cut=4.0)
    blotch = selva.spectral_noise((n, n), rng, beta=2.0, low_cut=12.0)
    fine = selva.spectral_noise((n, n), rng, beta=1.0, low_cut=96.0)
    fibre = selva.spectral_noise((n, n), rng, beta=1.6, low_cut=24.0, stretch=(1.0, 16.0))   # along v: stems, veins

    def local(r):
        mask = (U >= r[0]) & (U < r[1]) & (V >= r[2]) & (V < r[3])
        s = (U - r[0]) / (r[1] - r[0])
        t = (V - r[2]) / (r[3] - r[2])
        return mask, s, t

    def window(r):
        return slice(int(round(r[2] * n)), int(round(r[3] * n))), slice(int(round(r[0] * n)), int(round(r[1] * n)))

    def mix(base, colour, amount):
        return base * (1.0 - amount[..., None]) + np.asarray(colour) * amount[..., None]

    # Heliconia blade (1.2 m × 0.34 m on 512 × 1024 px): a pale raised midrib; parallel lateral veins sweeping out toward
    # the tip with the blade corrugated between them, finer veins between those; deeper green toward the margin, which
    # is dry and brown in places, and torn along a few veins, as a heliconia's blades are.
    m, s, t = local(LEAF)
    across = np.abs(s - 0.5) * 2.0
    phase = (t - across * 0.18) * 60.0
    lateral = np.abs(np.mod(phase, 1.0) - 0.5)                  # 0 midway between two veins, 0.5 on one
    vein = selva.smoothstep(0.40, 0.48, lateral)
    minor = selva.smoothstep(0.38, 0.47, np.abs(np.mod(phase * 4.0, 1.0) - 0.5)) * 0.4
    midrib = 1.0 - selva.smoothstep(0.015, 0.035, across)
    corrugation = np.cos(lateral * 2.0 * np.pi) * 0.5 + 0.5      # each panel between two veins bulges
    lamina = np.array([0.014, 0.052, 0.020]) * (0.75 + 0.5 * mottle[..., None]) * (1.0 + 0.25 * (1.0 - across))[..., None]
    lamina = lamina * (0.92 + 0.16 * blotch[..., None])
    leaf = mix(lamina, (0.075, 0.105, 0.040), midrib)
    leaf = leaf * (1.0 + 0.15 * vein + 0.06 * minor)[..., None]
    vein_index = np.floor(phase)
    torn = (np.mod(vein_index * 0.6180339, 1.0) < 0.07) & (across > 0.55 - 0.3 * blotch) & (lateral > 0.36)
    dry = selva.smoothstep(0.86, 0.97, across + 0.12 * (blotch - 0.5)) + torn * 1.0
    dry = np.clip(dry, 0.0, 1.0)
    leaf = mix(leaf, np.array([0.11, 0.065, 0.022]) * (0.7 + 0.6 * fine[..., None]), dry * 0.9)
    edge_line = selva.smoothstep(0.955, 0.99, across)
    leaf = leaf * (1.0 - 0.6 * edge_line)[..., None]
    albedo[m] = leaf[m]
    # Gentle relief: a strong corrugation reads as fluted metal under a point light.
    height[m] = (0.9 * midrib + 0.12 * corrugation - 0.12 * vein - 0.04 * minor + 0.12 * fine - 0.4 * torn)[m]
    roughness[m] = (0.42 + 0.08 * blotch - 0.06 * midrib + 0.35 * dry)[m]

    # Bracts: pale and waxy so the emission's colour carries them, brightest at the lip, a darker keel; fine ribs run
    # along each bract and its lip is a little translucent.
    m, s, t = local(BRACT)
    lip = np.abs(s - 0.5) * 2.0
    ribs = 0.5 + 0.5 * np.cos(s * 2.0 * np.pi * 14.0 + 1.5 * fibre)
    waxy = 0.92 + 0.08 * ribs
    albedo[m] = (np.array([0.30, 0.28, 0.26])[None, :] * (0.7 + 0.3 * lip[m][:, None])) * waxy[m][:, None]
    emissive[m] = (0.45 + 0.55 * lip[m]) * (0.6 + 0.4 * np.sin(np.pi * np.clip(t[m], 0.0, 1.0))) * (0.9 + 0.1 * ribs[m])
    roughness[m] = (0.30 + 0.08 * ribs + 0.05 * fine)[m]
    height[m] = (0.35 * ribs + 0.8 * lip ** 3)[m]

    # Stems and the rachis: green-brown and fibrous, darker in the grooves between the fibres, a node now and then.
    m, s, t = local(STEM)
    grooves = 0.5 + 0.5 * np.cos(s * 2.0 * np.pi * 18.0 + 3.0 * fibre)
    node = np.exp(-((np.mod(t * 3.0, 1.0) - 0.5) / 0.03) ** 2)
    stem_colour = mix(np.array([0.028, 0.040, 0.016]) * (0.8 + 0.4 * fibre[..., None]), (0.050, 0.045, 0.022), 0.5 * node)
    albedo[m] = (stem_colour * (0.78 + 0.3 * grooves[..., None]))[m]
    roughness[m] = (0.55 + 0.1 * grooves)[m]
    height[m] = (0.5 * grooves + 0.6 * node)[m]

    # Bark: the palm trunk's leaf-scar rings, the petioles and the lanterns' canes. Between the raised scars the trunk is
    # fibrous, weathered grey-brown, with pale lichen rosettes and moss low in the grooves.
    m, s, t = local(BARK)
    ring_phase = np.mod(t * 24.0 + 0.15 * (blotch - 0.5), 1.0)
    scar = np.exp(-((ring_phase - 0.5) / 0.07) ** 2)
    scar_lip = np.exp(-((ring_phase - 0.42) / 0.035) ** 2)
    fibres = 0.5 + 0.5 * np.cos(s * 2.0 * np.pi * 40.0 + 4.0 * fibre)
    w = window(BARK)
    f1, _, index = selva.cells((w[0].stop - w[0].start, w[1].stop - w[1].start), (20, 40), rng)
    radius = 0.08 + 0.22 * selva.ids_random(index, rng) ** 2
    lichen_on = selva.ids_random(index, rng) < 0.3
    rosette = 1.0 - selva.smoothstep(radius * 0.55, radius, f1 + 0.22 * (blotch[w] - 0.5) + 0.12 * (fine[w] - 0.5))
    lichen = np.zeros((n, n))
    lichen[w] = lichen_on * rosette * (0.45 + 0.55 * selva.ids_random(index, rng)) * (0.7 + 0.3 * fine[w])
    bark = np.array([0.040, 0.032, 0.022]) * (0.7 + 0.5 * mottle[..., None]) * (0.8 + 0.3 * fibres[..., None])
    bark = mix(bark, (0.065, 0.052, 0.034), 0.6 * scar)
    bark = bark * (1.0 - 0.45 * scar_lip)[..., None]
    bark = mix(bark, (0.16, 0.17, 0.14), lichen * 0.85)
    albedo[m] = bark[m]
    roughness[m] = (0.82 + 0.08 * fibres - 0.1 * lichen)[m]
    height[m] = (1.2 * scar - 0.8 * scar_lip + 0.35 * fibres + 0.3 * lichen + 0.2 * fine)[m]

    # Monstera: a glossy dark leaf veined with circuit traces (the demo's PCB veins): a midrib, lateral traces
    # running out at right angles then stepping 45° toward the tip, and round pads at their ends. Under the traces the
    # leaf's own veins curve out from the midrib, its blade darkens to the margin and its gloss varies like a waxed leaf.
    m, s, t = local(MONSTERA)
    centre = np.abs(s - 0.5)
    leaf_veins = np.abs(np.mod((t - 1.6 * centre ** 1.4) * 22.0, 1.0) - 0.5)
    leaf_vein = selva.smoothstep(0.40, 0.48, leaf_veins) * selva.smoothstep(0.02, 0.06, centre)
    blade = np.array([0.008, 0.030, 0.020]) * (0.8 + 0.4 * mottle[..., None]) * (1.15 - 0.5 * centre)[..., None]
    blade = blade * (1.0 + 0.18 * leaf_vein + 0.08 * (blotch - 0.5))[..., None]
    albedo[m] = blade[m]
    roughness[m] = (0.26 + 0.12 * blotch + 0.05 * leaf_vein)[m]
    height[m] = (0.06 * np.cos(leaf_veins * 2.0 * np.pi) - 0.1 * leaf_vein + 0.6 * (0.5 - centre) + 0.1 * fine)[m]
    traces = np.zeros((n, n))
    traces = np.maximum(traces, (centre < 0.006) * 1.0)
    for k in range(9):
        t0 = 0.08 + 0.1 * k
        step = 0.2 + 0.04 * (k % 3)
        horizontal = (np.abs(t - t0) < 0.0045) & (centre < step)
        diagonal = (np.abs((t - t0) - (centre - step)) < 0.0045) & (centre >= step) & (centre < step + 0.18)
        pad_at = (centre - (step + 0.18)) ** 2 + (t - (t0 + 0.18)) ** 2 < 0.012 ** 2
        traces = np.maximum(traces, (horizontal | diagonal | pad_at) * 1.0)
    traces *= m
    emissive = np.maximum(emissive, traces * 0.9)
    albedo[traces > 0] = np.array([0.20, 0.32, 0.26])
    height -= 0.25 * traces

    # Pinnae and leaflets: a glowing midvein, oblique side veins, the blade paler toward the tip and darker at its
    # serrated margin (the kite's edge: half-width 0.5 × t / 0.45 below its widest point, then tapering to the tip).
    m, s, t = local(PINNA)
    off = np.abs(s - 0.5)
    vein = off < 0.03
    half_width = 0.5 * np.where(t < 0.45, t / 0.45, (1.0 - t) / 0.55)
    margin = selva.smoothstep(0.72, 0.98, off / np.maximum(half_width, 1e-3))
    teeth = 0.5 + 0.5 * np.cos(t * 2.0 * np.pi * 26.0)
    side = selva.smoothstep(0.38, 0.47, np.abs(np.mod((t - off * 0.9) * 18.0, 1.0) - 0.5)) * (off > 0.04)
    pinna = np.array([0.012, 0.045, 0.014]) * (0.8 + 0.4 * mottle[..., None]) * (0.85 + 0.35 * t)[..., None]
    pinna = pinna * (1.0 + 0.35 * side - 0.35 * margin * (0.6 + 0.4 * teeth))[..., None]
    albedo[m] = pinna[m]
    emissive[m & vein] = 0.8
    albedo[m & vein] = np.array([0.10, 0.18, 0.08])
    roughness[m] = (0.48 + 0.06 * blotch + 0.1 * margin)[m]
    height[m] = (0.6 * vein - 0.25 * side + 0.3 * (1.0 - margin) + 0.1 * fine)[m]

    # Bromeliad strap leaves: banded wine and green, fine lengthwise striations, pale scurfy cross-bands, glossy.
    m, s, t = local(ROSETTE)
    band = 1.0 - selva.smoothstep(0.16, 0.20, np.abs(np.mod(t * 9.0, 1.0) - 0.5))   # 1 on a green band
    striation = 0.5 + 0.5 * np.cos(s * 2.0 * np.pi * 30.0 + 2.0 * fibre)
    scurf = selva.smoothstep(0.6, 0.8, fine) * (1.0 - band) * 0.5
    rosette = mix(np.full((n, n, 3), 1.0) * np.array([0.04, 0.012, 0.02]), (0.02, 0.04, 0.015), band)
    rosette = mix(rosette * (0.85 + 0.25 * striation[..., None]), (0.12, 0.11, 0.10), scurf)
    albedo[m] = rosette[m]
    roughness[m] = (0.38 + 0.08 * striation + 0.3 * scurf)[m]
    height[m] = (0.3 * striation + 0.2 * scurf)[m]

    # The lantern's crystal: pale glass lit from within, brightest at its waist and down each facet's middle, the facets
    # parted by dark seams; faint fractures and frosting inside it. The note's colour comes from the emission.
    m, s, t = local(CRYSTAL)
    facet = np.abs(np.mod(s * 8.0, 1.0) - 0.5) * 2.0          # 0 at a facet's middle, 1 at its edges
    seam = (facet > 0.9) | (np.abs(np.mod(t * 6.0, 1.0) - 0.5) > 0.46)
    waist = np.sin(np.pi * np.clip(t, 0.0, 1.0))
    w = window(CRYSTAL)
    f1, f2, _ = selva.cells((w[0].stop - w[0].start, w[1].stop - w[1].start), (10, 8), rng)
    fracture = np.zeros((n, n))
    fracture[w] = 1.0 - selva.smoothstep(0.0, 0.03, f2 - f1)
    albedo[m] = (np.array([0.30, 0.31, 0.35]) * (1.0 + 0.25 * fracture[..., None]))[m]
    emissive[m] = np.clip((0.35 + 0.65 * waist[m]) * (1.0 - 0.45 * facet[m] ** 2) * (0.92 + 0.16 * fracture[m]), 0.0, 1.0)
    albedo[m & seam] = np.array([0.04, 0.04, 0.05])
    emissive[m & seam] = 0.12
    roughness[m] = (0.06 + 0.12 * selva.smoothstep(0.5, 0.8, blotch))[m]
    height[m] = (-0.6 * seam - 0.15 * fracture)[m]

    # Chrome: bright metal with fingerprint smudges (rougher, a touch duller) and fine scratches.
    m, s, t = local(CHROME)
    w = window(CHROME)
    shape = (w[0].stop - w[0].start, w[1].stop - w[1].start)
    scratch = np.zeros((n, n))
    scratch[w] = selva.scratches(shape, (shape[1] * 0.5, shape[0] * 0.5), rng, 220, (4.0, 40.0), half_mm=0.25)
    smudge = selva.smoothstep(0.55, 0.8, blotch)
    albedo[m] = ((0.62 + 0.08 * mottle - 0.06 * smudge + 0.05 * scratch)[..., None] * np.array([0.95, 0.97, 1.0]))[m]
    roughness[m] = (0.10 + 0.14 * smudge + 0.12 * scratch)[m]
    metallic[m] = 1.0
    height[m] = (-0.2 * scratch)[m]

    # Mushroom caps: violet-grey tops with radial fibrils and pale scales toward the apex, glowing gills underneath.
    m, s, t = local(CAP)
    top = m & (t < 0.5)
    gills = m & (t >= 0.5)
    fibrils = 0.5 + 0.5 * np.cos(s * 2.0 * np.pi * 40.0 + 3.0 * fibre)
    w = window(CAP)
    f1, _, index = selva.cells((w[0].stop - w[0].start, w[1].stop - w[1].start), (24, 16), rng)
    scales = np.zeros((n, n))
    scales[w] = (1.0 - selva.smoothstep(0.12, 0.28, f1)) * (selva.ids_random(index, rng) < 0.5)
    scales *= selva.smoothstep(0.1, 0.45, t)
    cap = np.array([0.22, 0.08, 0.38]) * (0.7 + 0.6 * mottle[..., None]) * (0.85 + 0.25 * fibrils[..., None])
    cap = mix(cap, (0.42, 0.34, 0.48), scales * 0.7)
    albedo[top] = cap[top]
    emissive[top] = (0.35 + 0.25 * mottle[top]) * (0.88 + 0.2 * fibrils[top]) * (1.0 - 0.35 * scales[top])
    gill_lines = np.abs(np.mod(s * 64.0, 1.0) - 0.5) < 0.25
    albedo[gills] = np.array([0.30, 0.22, 0.40])
    emissive[gills] = np.where(gill_lines[gills], 1.0, 0.5)
    roughness[m] = 0.4
    roughness[top] = (0.38 + 0.15 * scales + 0.05 * fibrils)[top]
    height[top] = (0.15 * fibrils + 0.4 * scales)[top]
    height[gills] = np.where(gill_lines[gills], 0.3, -0.3)

    # Occlusion from the height, region by region (no region darkens its neighbour's edge).
    for r, strength in ((LEAF, 0.7), (BRACT, 0.5), (STEM, 0.7), (BARK, 0.9), (MONSTERA, 0.6), (PINNA, 0.6),
                        (ROSETTE, 0.6), (CRYSTAL, 0.3), (CHROME, 0.3), (CAP, 0.7)):
        w = window(r)
        occlusion[w] = selva.occlusion(height[w], (1.0, 1.0), radii_mm=(2.0, 6.0, 18.0), strength=strength, wrap=False)
    albedo *= (0.85 + 0.15 * occlusion)[..., None]

    texel = (0.4, 0.4)
    selva.save_map(ctx, "SelvaFoliage", "Albedo", albedo)
    selva.save_map(ctx, "SelvaFoliage", "Normal", selva.normal_map(height, texel, wrap=False))
    selva.save_map(ctx, "SelvaFoliage", "ORM", np.stack([occlusion, np.clip(roughness, 0.05, 1.0), metallic], axis=2))
    selva.save_map(ctx, "SelvaFoliage", "Emissive", emissive)
