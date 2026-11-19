"""Selva Lacandona kit helpers (PRD GM-20, 5.7, Phase 10), shared by the Selva scripts. Not an asset: build_all hashes
kit/Selva/_*.py, the helpers declared in DEPENDS and the files in INPUTS into every Selva asset.

- The world's layout comes from ArtSource/selva_layout.json, written by Unity from SelvaLacandonaLayout (the single
  source; a test keeps it current). Its positions are Unity world space; `to_blender` converts.
- Vertex streams (TECH-10). Blender writes geometry and tags; Unity writes every reactive channel:
  * UV0 "UVMap": the texture set; UV1 "Lightmap": Lightmap Pack, per asset (Unity re-grids it when it merges copies).
  * Corner colour "Slots": rgb = the weights of NM_Lit's three emission slots (_NM_EMISSIVE_SLOTS), a = the wind
    weight (_NM_WIND: 0 at the root, 1 at the tips).
  * UV2 "Motion" (only modules that move with the music): u = the audio-motion weight (NM_Lit _NM_REACT: 1 moves
    fully, 0 stays; signed for a flutter's tilt), v = a phase 0..1. Faces built inside `with Builder.moving(...)` write
    it; export_module puts it behind the lightmap UVs so Unity reads it as UV2.
  * TEXCOORD3 (the per-vertex channel) is written in Unity by StaticCombiner.
- Each module exports as <Asset>_<Module>[_LOD1].fbx; the sidecar <Asset>.json lists them with their budgets, whether
  they're lightmapped and their anchor points (Unity world axes), for ArtMeshBaker.BakeKit.

Axes: Blender x = Unity x, Blender y = Unity z (toward the temple), Blender z = Unity y (up). Every bpy and bmesh call
here was checked against the Blender Lab MCP's API reference."""

import contextlib
import json
import math
import os

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

import nm_blender as nm

DEPENDS = ["Marimba/_marimba.py", "Marimba/_brocade.py"]
INPUTS = ["ArtSource/selva_layout.json"]

LAYOUT_PATH = os.path.join(nm.REPO_ROOT, "ArtSource", "selva_layout.json")
SLOTS = "Slots"
MOTION = "Motion"

_layout = None


def layout():
    """The world's layout (selva_layout.json), read once per build."""
    global _layout
    if _layout is None:
        with open(LAYOUT_PATH, encoding="utf-8") as f:
            _layout = json.load(f)
    return _layout


def to_blender(point):
    """A layout point (Unity x, y, z) in Blender axes."""
    return point["x"], point["z"], point["y"]


def to_unity(co):
    """A Blender coordinate in Unity axes (for anchors)."""
    return co[0], co[2], co[1]


# ---------------------------------------------------------------- meshes

class Builder:
    """A Selva module's bmesh: UV0 ("UVMap"), the Slots corner colour and, for modules that move, the Motion UVs."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.slots = self.bm.loops.layers.float_color.new(SLOTS)
        self.motion = None
        self._moving = None

    @contextlib.contextmanager
    def moving(self, weight=1.0, phase=0.0):
        """Faces built inside `with b.moving(weight, phase):` carry audio motion (the Motion UV layer, made on first use):
        weight is a constant or weight(co) -> -1..1 (a woofer cone 1, its surround 0.5; a panel's tilt signed across it),
        phase 0..1 (it delays the bounce by phase × the material's lag). Faces built outside stay still (0, 0)."""
        if self.motion is None:
            self.motion = self.bm.loops.layers.uv.new(MOTION)
        previous = self._moving
        self._moving = (weight, phase)
        try:
            yield
        finally:
            self._moving = previous

    def vert(self, co):
        return self.bm.verts.new(co)

    def face(self, verts, uvs, slots=(0.0, 0.0, 0.0), wind=0.0, facing=None):
        """A face over existing verts with a UV per corner; wind is a constant or wind(co) -> 0..1. With `facing`, the
        face is flipped if its normal points away from it."""
        face = self.bm.faces.new(verts)
        for loop, uv in zip(face.loops, uvs):
            loop[self.uv].uv = uv
            w = wind(loop.vert.co) if callable(wind) else wind
            loop[self.slots] = (slots[0], slots[1], slots[2], w)
            if self._moving is not None:
                weight, phase = self._moving
                loop[self.motion].uv = (weight(loop.vert.co) if callable(weight) else weight, phase)
        face.normal_update()
        if facing is not None and face.normal.dot(Vector(facing)) < 0.0:
            face.normal_flip()
            face.normal_update()
        face.smooth = True
        return face

    def grid(self, rows, uv, slots=(0.0, 0.0, 0.0), wind=0.0, facing=None):
        """Quads between consecutive rows of verts (each a list of the same length); uv(r, c) -> (u, v) per vertex;
        slots per quad as a tuple or slots(r, c) -> tuple."""
        for r in range(len(rows) - 1):
            for c in range(len(rows[r]) - 1):
                quad = [rows[r][c], rows[r][c + 1], rows[r + 1][c + 1], rows[r + 1][c]]
                uvs = [uv(r, c), uv(r, c + 1), uv(r + 1, c + 1), uv(r + 1, c)]
                weights = slots(r, c) if callable(slots) else slots
                self.face(quad, uvs, weights, wind, facing(r, c) if callable(facing) else facing)

    def lathe(self, center, profile, sides, bands, slots=None, u_range=(0.0, 1.0), matrix=None):
        """A surface of revolution around a vertical axis through `center` (Blender x, y, z of the profile's z = 0):
        profile [(radius, z)] from bottom to top with the outside on its right, bands [(v0, v1)] per profile segment
        (v runs along it), u across u_range around. slots(seg) -> weights. A profile ending at radius 0 closes its tip.
        Each face's outside comes from its profile segment's normal, so flat rings (a cap's gills) face the right way.
        With `matrix` (a mathutils Matrix), the surface is built around the local z axis and transformed by it (a speaker
        cone facing forward); `center` is then ignored."""
        cx, cy, cz = (0.0, 0.0, 0.0) if matrix is not None else center
        rings = []
        for radius, z in profile:
            ring = []
            for s in range(sides + 1):
                angle = 2.0 * math.pi * (s % sides) / sides
                ring.append((cx + radius * math.cos(angle), cy + radius * math.sin(angle), cz + z))
            rings.append(ring)
        if matrix is not None:
            rings = [[tuple(matrix @ Vector(co)) for co in ring] for ring in rings]
        verts = [[self.vert(co) for co in ring[:-1]] for ring in rings]
        for seg in range(len(profile) - 1):
            v0, v1 = bands[seg]
            weights = slots(seg) if slots else (0.0, 0.0, 0.0)
            a, b = verts[seg], verts[seg + 1]
            dr, dz = profile[seg + 1][0] - profile[seg][0], profile[seg + 1][1] - profile[seg][1]
            for s in range(sides):
                t = (s + 1) % sides
                u0 = u_range[0] + (u_range[1] - u_range[0]) * s / sides
                u1 = u_range[0] + (u_range[1] - u_range[0]) * (s + 1) / sides
                angle = 2.0 * math.pi * (s + 0.5) / sides
                out = Vector((math.cos(angle) * dz, math.sin(angle) * dz, -dr))
                if matrix is not None:
                    out = matrix.to_3x3() @ out
                if profile[seg + 1][0] == 0.0:
                    self.face([a[s], a[t], b[0]], [(u0, v0), (u1, v0), ((u0 + u1) * 0.5, v1)], weights, facing=out)
                    continue
                self.face([a[s], a[t], b[t], b[s]], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], weights, facing=out)
            if profile[seg + 1][0] == 0.0:
                break
        return verts

    # A box's faces seen from outside: (corner signs from bottom-left, counter-clockwise; outward normal). Sides read
    # with +z up, the top and bottom with +y up.
    BOX_FACES = {
        "+x": (((1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)), (1, 0, 0), (1, 2)),
        "-x": (((-1, 1, -1), (-1, -1, -1), (-1, -1, 1), (-1, 1, 1)), (-1, 0, 0), (1, 2)),
        "+y": (((1, 1, -1), (-1, 1, -1), (-1, 1, 1), (1, 1, 1)), (0, 1, 0), (0, 2)),
        "-y": (((-1, -1, -1), (1, -1, -1), (1, -1, 1), (-1, -1, 1)), (0, -1, 0), (0, 2)),
        "+z": (((-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)), (0, 0, 1), (0, 1)),
        "-z": (((1, -1, -1), (-1, -1, -1), (-1, 1, -1), (1, 1, -1)), (0, 0, -1), (0, 1)),
    }

    def box(self, center, size, uvs_for, slots=(0.0, 0.0, 0.0), skip=(), matrix=None):
        """A box of `size` (x, y, z) at `center`, or around the origin transformed by `matrix` (a mathutils Matrix; then
        `center` is ignored): one quad per face, each with its own corners (hard edges). uvs_for(key, width, height) ->
        four UVs from the face's bottom-left, counter-clockwise seen from outside; faces named in `skip` ("+x", "-z", …)
        are left out (a box against a wall or on the ground). Returns the triangles added."""
        half = [s * 0.5 for s in size]
        added = 0
        for key, (corners, normal, (a, b)) in self.BOX_FACES.items():
            if key in skip:
                continue
            local = [Vector((sx * half[0], sy * half[1], sz * half[2])) for sx, sy, sz in corners]
            if matrix is None:
                points = [tuple(Vector(center) + p) for p in local]
                outward = normal
            else:
                points = [tuple(matrix @ p) for p in local]
                outward = tuple(matrix.to_3x3() @ Vector(normal))
            self.face([self.vert(p) for p in points], uvs_for(key, size[a], size[b]), slots, facing=outward)
            added += 2
        return added

    def bevel_box(self, size, bevel, tile, matrix, jitter=None, uv_offset=(0.0, 0.0), slots=(0.0, 0.0, 0.0)):
        """A worn block of `size` around the origin transformed by `matrix`: a chamfered box (6 faces, 12 edge chamfers
        `bevel` wide, 8 corner triangles) sharing its corners' verts, so finish() with a wide sharp angle shades it
        rounded. jitter[(sx, sy, sz)] moves a corner (weathering). UVs project each face onto its two widest axes,
        `tile` metres per repeat (a texture that tiles both ways), from `uv_offset`. Returns the triangles added."""
        half = [s * 0.5 for s in size]
        b = min(bevel, 0.45 * min(half))
        signs = [(sx, sy, sz) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
        local, verts = {}, {}
        for s in signs:
            corner = Vector((s[0] * half[0], s[1] * half[1], s[2] * half[2])) + Vector((jitter or {}).get(s, (0.0, 0.0, 0.0)))
            for a in range(3):
                p = corner.copy()
                for o in range(3):
                    if o != a:
                        p[o] -= s[o] * b
                local[(s, a)] = p
                verts[(s, a)] = self.vert(tuple(matrix @ p))

        def add(keys, normal):
            points = [local[k] for k in keys]
            axis = max(range(3), key=lambda i: abs(normal[i]))
            u_axis, v_axis = (1, 2) if axis == 0 else ((0, 2) if axis == 1 else (0, 1))
            uvs = [(uv_offset[0] + p[u_axis] / tile, uv_offset[1] + p[v_axis] / tile) for p in points]
            self.face([verts[k] for k in keys], uvs, slots, facing=tuple(matrix.to_3x3() @ Vector(normal)))

        added = 0
        for a in range(3):
            for t in (-1, 1):
                ring = [s for s in signs if s[a] == t]
                o1, o2 = [i for i in range(3) if i != a]
                ring.sort(key=lambda s: math.atan2(s[o2], s[o1]))
                normal = [0.0, 0.0, 0.0]
                normal[a] = float(t)
                add([(s, a) for s in ring], normal)
                added += 2
        for e in range(3):
            a, c = [i for i in range(3) if i != e]
            for sa in (-1, 1):
                for sc in (-1, 1):
                    ends = [s for s in signs if s[a] == sa and s[c] == sc]
                    ends.sort(key=lambda s: s[e])
                    normal = [0.0, 0.0, 0.0]
                    normal[a], normal[c] = float(sa), float(sc)
                    add([(ends[0], a), (ends[1], a), (ends[1], c), (ends[0], c)], normal)
                    added += 2
        for s in signs:
            add([(s, 0), (s, 1), (s, 2)], [float(x) for x in s])
            added += 1
        return added

    def beam(self, p0, p1, width, depth, uvs_for, slots=(0.0, 0.0, 0.0), caps=False, up=(0.0, 0.0, 1.0)):
        """A straight member of section width × depth from p0 to p1 (a truss chord, a brace, a pipe run): the box's four
        long faces (and its ends with `caps`), its width across `up` where it can be. uvs_for as in box, with the
        length as each long face's height."""
        start, end = Vector(p0), Vector(p1)
        axis = end - start
        length = axis.length
        if length < 1e-6:
            return 0
        z = axis / length
        x = Vector(up).cross(z)
        if x.length < 1e-4:
            x = Vector((1.0, 0.0, 0.0)).cross(z)
        x.normalize()
        y = z.cross(x)
        matrix = Matrix(((x[0], y[0], z[0], 0.0), (x[1], y[1], z[1], 0.0), (x[2], y[2], z[2], 0.0), (0.0, 0.0, 0.0, 1.0)))
        matrix = Matrix.Translation((start + end) * 0.5) @ matrix
        return self.box(None, (width, depth, length), uvs_for, slots, skip=() if caps else ("+z", "-z"), matrix=matrix)

    def finish(self, sharp_angle=math.radians(40.0)):
        """Removes the duplicate tip verts lathes leave, splits edges sharper than `sharp_angle` and returns the
        triangle count."""
        loose = [v for v in self.bm.verts if not v.link_faces]
        bmesh.ops.delete(self.bm, geom=loose, context="VERTS")
        for edge in self.bm.edges:
            if len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > sharp_angle:
                edge.smooth = False
        return sum(len(face.verts) - 2 for face in self.bm.faces)

    def to_object(self, ctx):
        return nm.object_from_bmesh(f"{ctx.asset}_{self.name}", self.bm)


def stretch(rect):
    """uvs_for a box or beam: every face covers the whole atlas rect (u0, u1, v0, v1)."""
    u0, u1, v0, v1 = rect
    return lambda key, w, h: [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]


def along(rect, tile):
    """uvs_for a beam on a full-width band (u0 = 0, u1 = 1) that tiles in u: u runs along the member (each long face's
    height), `tile` meters per repeat, and v spans the band across it."""
    u0, u1, v0, v1 = rect
    return lambda key, w, h: [(0.0, v0), (0.0, v1), (h / tile, v1), (h / tile, v0)]


def lightmap_unwrap(obj, planar=False, margin=0.01):
    """UV1 "Lightmap" for Unity's bake, keeping UV0 as built. A height field (the deck's top, the terrain) projects
    straight down into 0..1 (one island, no seams); anything else gets Smart UV Project islands, packed apart."""
    mesh = obj.data
    if "Lightmap" not in mesh.uv_layers:
        mesh.uv_layers.new(name="Lightmap")
    if planar:
        xs = [v.co.x for v in mesh.vertices]
        ys = [v.co.y for v in mesh.vertices]
        size = max(max(xs) - min(xs), max(ys) - min(ys))
        x0 = (min(xs) + max(xs) - size) * 0.5
        y0 = (min(ys) + max(ys) - size) * 0.5
        scale = (1.0 - 2.0 * margin) / size
        lightmap = mesh.uv_layers["Lightmap"]
        for loop in mesh.loops:
            co = mesh.vertices[loop.vertex_index].co
            lightmap.uv[loop.index].vector = (margin + (co.x - x0) * scale, margin + (co.y - y0) * scale)
        return

    nm.make_active(obj)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    mesh.uv_layers.active = mesh.uv_layers["Lightmap"]
    bpy.ops.uv.smart_project(angle_limit=1.15192, island_margin=0.03, correct_aspect=True)
    bpy.ops.object.mode_set(mode="OBJECT")
    mesh.uv_layers.active = mesh.uv_layers["UVMap"]


# ---------------------------------------------------------------- texture sets (numpy; row 0 at the bottom)

def linear_to_srgb(values):
    values = np.clip(values, 0.0, 1.0)
    return np.where(values <= 0.0031308, values * 12.92, 1.055 * np.power(values, 1.0 / 2.4) - 0.055)


def save_map(ctx, texture_set, kind, values):
    """Saves Assets/Art/Textures/Selva/<set>_<kind>.png from an array (height, width, 3 or 4) or (height, width) in
    0..1, linear: colour maps (Albedo, AlbedoA, Sky) are encoded to sRGB on the way out (a byte image's pixels are
    stored as given), data maps stay raw (ArtTextureImporter imports by suffix). Alpha stays linear."""
    values = np.clip(values, 0.0, 1.0)
    if values.ndim == 2:
        values = np.repeat(values[..., None], 3, axis=2)
    height, width, channels = values.shape
    colour = kind in ("Albedo", "AlbedoA", "Sky")
    if colour:
        values = np.concatenate([linear_to_srgb(values[..., :3]), values[..., 3:]], axis=2)
    if channels == 3:
        values = np.concatenate([values, np.ones((height, width, 1))], axis=2)
    image = bpy.data.images.new(f"{texture_set}_{kind}", width, height, alpha=channels == 4, is_data=not colour)
    image.pixels.foreach_set(values.astype(np.float32).ravel())
    path = os.path.join(nm.TEXTURES_ROOT, ctx.area, f"{texture_set}_{kind}.png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    ctx.record(path)
    bpy.data.images.remove(image)
    return path


def normal_map(height, texel_mm, wrap=True):
    """A tangent-space normal map (OpenGL, +Y up, as Unity reads it) from a height field in mm: central differences,
    wrapping at the edges of a tiling sheet."""
    if wrap:
        dx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) / (2.0 * texel_mm[0])
        dy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) / (2.0 * texel_mm[1])
    else:
        dy, dx = np.gradient(height, texel_mm[1], texel_mm[0])
    n = np.stack([-dx, -dy, np.ones_like(height)], axis=2)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def value_noise(shape, cells, rng, octaves=4, persistence=0.5):
    """Tileable fractal value noise in 0..1 of shape (height, width): `cells` (x, y) lattice cells at the first octave,
    smoothstep-interpolated, each octave twice as fine. Seeded by `rng` (numpy Generator), so builds repeat."""
    height, width = shape
    total = np.zeros(shape)
    amplitude, norm = 1.0, 0.0
    cx, cy = cells
    for _ in range(octaves):
        lattice = rng.random((cy, cx))
        u = np.arange(width) * cx / width
        v = np.arange(height) * cy / height
        i0, j0 = np.floor(u).astype(int), np.floor(v).astype(int)
        fu, fv = u - i0, v - j0
        fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv)
        i1, j1 = (i0 + 1) % cx, (j0 + 1) % cy
        a = lattice[np.ix_(j0, i0)] * (1 - fu) + lattice[np.ix_(j0, i1)] * fu
        b = lattice[np.ix_(j1, i0)] * (1 - fu) + lattice[np.ix_(j1, i1)] * fu
        total += amplitude * (a * (1 - fv)[:, None] + b * fv[:, None])
        norm += amplitude
        amplitude *= persistence
        cx, cy = cx * 2, cy * 2
    return total / norm


def spectral_noise(shape, rng, beta=3.0, low_cut=1.0, stretch=(1.0, 1.0)):
    """Tileable noise in 0..1 (mean 0.5) of shape (height, width), without a lattice's square artifacts: random phases
    under a 1 / f^beta power spectrum, inverse-FFT'd (so it wraps both ways). Frequencies below `low_cut` cycles per
    sheet are dropped; stretch (x, y) > 1 elongates features along that axis (its frequencies count higher)."""
    height, width = shape
    fy = np.fft.fftfreq(height)[:, None] * height
    fx = np.fft.rfftfreq(width)[None, :] * width
    f = np.hypot(fx * stretch[0], fy * stretch[1])
    amplitude = np.where(f >= low_cut, np.power(np.maximum(f, 1e-6), -beta * 0.5), 0.0)
    phase = rng.random(amplitude.shape) * 2.0 * math.pi
    field = np.fft.irfft2(amplitude * np.exp(1j * phase), s=shape)
    return np.clip(0.5 + 0.18 * field / (field.std() or 1.0), 0.0, 1.0)


def strokes(shape, sheet_mm, segments, wrap=True):
    """Antialiased coverage (height, width) of line segments [(x0, y0, x1, y1, half_width, value)] in mm on a sheet
    of `sheet_mm` (x, y), row 0 at the bottom; each pixel keeps the brightest value covering it. Wraps at the edges."""
    height, width = shape
    mm_x, mm_y = sheet_mm[0] / width, sheet_mm[1] / height
    aa = 0.5 * (mm_x + mm_y)
    out = np.zeros(shape)
    shifts = [(sx, sy) for sx in (-sheet_mm[0], 0.0, sheet_mm[0]) for sy in (-sheet_mm[1], 0.0, sheet_mm[1])] if wrap \
        else [(0.0, 0.0)]
    for x0, y0, x1, y1, half, value in segments:
        reach = half + aa
        for sx, sy in shifts:
            ax, ay, bx, by = x0 + sx, y0 + sy, x1 + sx, y1 + sy
            i0, i1 = max(0, int((min(ax, bx) - reach) / mm_x)), min(width, int((max(ax, bx) + reach) / mm_x) + 2)
            j0, j1 = max(0, int((min(ay, by) - reach) / mm_y)), min(height, int((max(ay, by) + reach) / mm_y) + 2)
            if i0 >= i1 or j0 >= j1:
                continue
            px, py = np.meshgrid((np.arange(i0, i1) + 0.5) * mm_x, (np.arange(j0, j1) + 0.5) * mm_y)
            dx, dy = bx - ax, by - ay
            length = dx * dx + dy * dy
            t = np.clip(((px - ax) * dx + (py - ay) * dy) / length, 0.0, 1.0) if length > 0.0 else 0.0
            d = np.hypot(px - (ax + t * dx), py - (ay + t * dy))
            window = out[j0:j1, i0:i1]
            np.maximum(window, value * np.clip(0.5 + (half - d) / aa, 0.0, 1.0), out=window)
    return out


def point_noise(x, y, frequency, seed, octaves=4, persistence=0.5):
    """Fractal value noise in 0..1 at arbitrary points (numpy arrays, meters), for heights: a hashed integer lattice
    (no tiling), smoothstep-interpolated, each octave twice as fine."""
    total = np.zeros(np.shape(x))
    amplitude, norm = 1.0, 0.0
    for octave in range(octaves):
        fx, fy = np.asarray(x) * frequency, np.asarray(y) * frequency
        ix, iy = np.floor(fx).astype(np.int64), np.floor(fy).astype(np.int64)
        tx, ty = fx - ix, fy - iy
        tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)

        def lattice(i, j):
            h = (i * 374761393 + j * 668265263 + (seed + octave * 1013) * 2147483647) & 0xFFFFFFFF
            h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535.0

        a = lattice(ix, iy) * (1 - tx) + lattice(ix + 1, iy) * tx
        b = lattice(ix, iy + 1) * (1 - tx) + lattice(ix + 1, iy + 1) * tx
        total += amplitude * (a * (1 - ty) + b * ty)
        norm += amplitude
        amplitude *= persistence
        frequency *= 2.0
    return total / norm


def smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


# ---------------------------------------------------------------- surface detail (the texture-quality pass)
#
# NM_Lit lights static scenery from a non-directional lightmap (or light probes), so a set's relief reaches the diffuse
# light only through its albedo and its occlusion channel; the normal map shapes the specular (the reflection probe and
# the key light). These helpers derive the occlusion, the worn edges and the grime from the height field each set
# already paints, so its relief shows in the game. numpy only.

def _pair(value):
    return (float(value), float(value)) if np.isscalar(value) else (float(value[0]), float(value[1]))


def blur(values, sigma, wrap=True):
    """A Gaussian blur of an (h, w) or (h, w, c) array, sigma in pixels (a number, or (x, y) for a streak), by FFT: it
    wraps at the edges as a tiling sheet does; without `wrap` the edges are mirrored first, so an atlas region doesn't
    take its far side's values. `wrap` may be (x, y): a trim band tiles across (x) but not up (y)."""
    sx, sy = _pair(sigma)
    if sx <= 0.0 and sy <= 0.0:
        return np.array(values, dtype=np.float64)
    h, w = values.shape[:2]
    wx, wy = (wrap, wrap) if isinstance(wrap, bool) else (bool(wrap[0]), bool(wrap[1]))
    if not (wx and wy):
        py = 0 if wy else min(h - 1, int(3.0 * sy) + 1)
        px = 0 if wx else min(w - 1, int(3.0 * sx) + 1)
        pad = ((py, py), (px, px)) + ((0, 0),) * (values.ndim - 2)
        return blur(np.pad(values, pad, mode="reflect"), (sx, sy))[py:py + h, px:px + w]
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.rfftfreq(w)[None, :]
    kernel = np.exp(-2.0 * math.pi ** 2 * ((fx * sx) ** 2 + (fy * sy) ** 2))
    if values.ndim == 3:
        return np.stack([np.fft.irfft2(np.fft.rfft2(values[..., c]) * kernel, s=(h, w)) for c in range(values.shape[2])],
                        axis=2)
    return np.fft.irfft2(np.fft.rfft2(values) * kernel, s=(h, w))


def occlusion(height, texel_mm, radii_mm=(3.0, 12.0, 48.0), strength=1.0, wrap=True):
    """Ambient occlusion from a height field in mm on a sheet of `texel_mm` (x, y) mm per pixel: at each radius, how far
    the surface sits below the mean of its surroundings is the slope that hides the sky (a joint, a pit, the foot of a
    rivet); 1 in the open, toward 0 deep in a crevice. `strength` scales the loss."""
    tx, ty = _pair(texel_mm)
    visible = np.ones(height.shape)
    for r in radii_mm:
        depth = np.clip(blur(height, (r / tx, r / ty), wrap) - height, 0.0, None)
        visible *= 1.0 / np.sqrt(1.0 + (2.0 * depth / r) ** 2)
    return np.clip(1.0 - strength * (1.0 - visible), 0.0, 1.0)


def convexity(height, texel_mm, radius_mm, wrap=True):
    """How far the surface stands above the mean of its surroundings over `radius_mm`, as 0..1 (1 at its sharpest ridges
    and arrises): where edges wear bright, paint chips and dust doesn't settle."""
    tx, ty = _pair(texel_mm)
    proud = height - blur(height, (radius_mm / tx, radius_mm / ty), wrap)
    positive = proud[proud > 0.0]
    scale = float(np.percentile(positive, 98.0)) if positive.size else 1.0
    return np.clip(proud / max(scale, 1e-6), 0.0, 1.0)


def cells(shape, count, rng):
    """Tileable cellular (Worley) noise: a sheet of `count` (x, y) cells with one jittered point each. Returns F1 and F2
    (the distances to the nearest and the second-nearest point, in cell widths) and the nearest point's index: pebbles,
    moss cushions, spangle crystals, lichen rosettes, pores."""
    h, w = shape
    cx, cy = count
    points = rng.random((cy, cx, 2))
    X, Y = np.meshgrid((np.arange(w) + 0.5) / w * cx, (np.arange(h) + 0.5) / h * cy)
    ix, iy = np.floor(X).astype(np.int64), np.floor(Y).astype(np.int64)
    f1 = np.full(shape, 9.0)
    f2 = np.full(shape, 9.0)
    index = np.zeros(shape, np.int64)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            nx, ny = ix + dx, iy + dy
            wx, wy = np.mod(nx, cx), np.mod(ny, cy)
            d = np.hypot(X - (nx + points[wy, wx, 0]), Y - (ny + points[wy, wx, 1]))
            closer = d < f1
            f2 = np.where(closer, f1, np.minimum(f2, d))
            index = np.where(closer, wy * cx + wx, index)
            f1 = np.where(closer, d, f1)
    return f1, f2, index


def run_down(source, length_px, down=-1, wrap=True):
    """Smears a 0..1 map down the sheet, as water, rust and soot run from where they start (a sill, a bolt, a seam): each
    row keeps the larger of itself and its upper neighbour faded by exp(−1 / length_px). `down` is the direction of
    gravity in rows: −1 when row 0 is the sheet's bottom (selva.save_map), +1 for canvas-style arrays."""
    out = np.array(source, dtype=np.float64)
    fade = math.exp(-1.0 / max(length_px, 1e-3))
    order = range(out.shape[0] - 2, -1, -1) if down < 0 else range(1, out.shape[0])
    for _ in range(2 if wrap else 1):
        for r in order:
            np.maximum(out[r], out[r - down] * fade, out=out[r])
        if wrap:
            top, bottom = (out.shape[0] - 1, 0) if down < 0 else (0, out.shape[0] - 1)
            np.maximum(out[top], out[bottom] * fade, out=out[top])
    return out


def scratches(shape, sheet_mm, rng, count, length_mm, half_mm=0.12, angle=None, value=(0.4, 1.0), wrap=True):
    """Fine scratches: `count` antialiased segments `length_mm` (low, high) long, at random angles or angle() radians,
    each of a random value in `value`. Coverage (h, w), 0..1."""
    segments = []
    for _ in range(count):
        x0, y0 = rng.uniform(0.0, sheet_mm[0]), rng.uniform(0.0, sheet_mm[1])
        a = rng.uniform(0.0, math.pi) if angle is None else angle()
        length = rng.uniform(*length_mm)
        segments.append((x0, y0, x0 + math.cos(a) * length, y0 + math.sin(a) * length, half_mm, rng.uniform(*value)))
    return strokes(shape, sheet_mm, segments, wrap=wrap)


def ids_random(index, rng, count=None):
    """A random value 0..1 per id of an integer map (a block's, a plate's, a cell's own tint)."""
    table = rng.random(int(index.max()) + 1 if count is None else count)
    return table[np.mod(index, len(table))]


# ---------------------------------------------------------------- export

def _motion_last(mesh):
    """Unity reads UV sets in order: UV0 the texture set, UV1 the lightmap, UV2 the audio motion. Moves "Motion" (when a
    module has it) behind the lightmap UVs, adding an empty lightmap set to a dynamic module so Motion still lands in UV2."""
    if MOTION not in mesh.uv_layers:
        return
    data = [tuple(item.vector) for item in mesh.uv_layers[MOTION].uv]
    mesh.uv_layers.remove(mesh.uv_layers[MOTION])
    if "Lightmap" not in mesh.uv_layers:
        mesh.uv_layers.new(name="Lightmap")
    layer = mesh.uv_layers.new(name=MOTION)
    for i, uv in enumerate(data):
        layer.uv[i].vector = uv
    mesh.uv_layers.active = mesh.uv_layers["UVMap"]
    if [layer.name for layer in mesh.uv_layers] != ["UVMap", "Lightmap", MOTION]:
        raise RuntimeError(f"{mesh.name}: UV sets {[layer.name for layer in mesh.uv_layers]}, expected UVMap, Lightmap, Motion")


def export_module(ctx, obj, name):
    """Exports obj as <Asset>_<Name>.fbx (mesh, UV0, UV1, UV2 Motion when it moves, the Slots colour) and returns (mesh
    name, triangles)."""
    mesh = obj.data
    _motion_last(mesh)
    if SLOTS in mesh.color_attributes:
        mesh.color_attributes.active_color = mesh.color_attributes[SLOTS]
    path = os.path.join(nm.MODELS_ROOT, ctx.area, f"{ctx.asset}_{name}.fbx")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    nm.make_active(obj)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=True, mesh_smooth_type="FACE", colors_type="LINEAR", prioritize_active_color=True,
        use_tspace=False, use_triangles=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP",
        embed_textures=False, use_custom_props=False, use_metadata=False)
    ctx.record(path)
    return f"{ctx.asset}_{name}", nm.triangle_count(obj)


def module_entry(name, mesh, triangles, budget, lod1="", is_static=True, anchors=()):
    """One module's row in the sidecar (ArtMeshBaker.KitSidecarModule). Anchors are Blender points, written in Unity axes."""
    if triangles > budget:
        raise RuntimeError(f"{mesh}: {triangles} triangles > budget {budget}")
    flat = [round(c, 4) for a in anchors for c in to_unity(a)]
    return {"name": name, "mesh": mesh, "lod1": lod1, "triangles": triangles, "budget": budget, "isStatic": is_static,
            "anchors": flat}


def write_sidecar(ctx, texture_set, entries):
    path = os.path.join(nm.MODELS_ROOT, ctx.area, f"{ctx.asset}.json")
    data = {"asset": ctx.asset, "set": texture_set, "modules": entries}
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=2)
        f.write("\n")
    ctx.record(path)
