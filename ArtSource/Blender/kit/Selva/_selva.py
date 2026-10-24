"""Selva Lacandona kit helpers (PRD GM-20, 5.7, Phase 10), shared by the Selva scripts. Not an asset: build_all hashes
kit/Selva/_*.py, the helpers declared in DEPENDS and the files in INPUTS into every Selva asset.

- The world's layout comes from ArtSource/selva_layout.json, written by Unity from SelvaLacandonaLayout (the single
  source; a test keeps it current). Its positions are Unity world space; `to_blender` converts.
- Vertex streams (TECH-10). Blender writes geometry and tags; Unity writes every reactive channel:
  * UV0 "UVMap": the texture set; UV1 "Lightmap": Lightmap Pack, per asset (Unity re-grids it when it merges copies).
  * Corner colour "Slots": rgb = the weights of NM_Lit's three emission slots (_NM_EMISSIVE_SLOTS), a = the wind
    weight (_NM_WIND: 0 at the root, 1 at the tips).
  * TEXCOORD3 (the per-vertex channel) is written in Unity by StaticCombiner.
- Each module exports as <Asset>_<Module>[_LOD1].fbx; the sidecar <Asset>.json lists them with their budgets, whether
  they're lightmapped and their anchor points (Unity world axes), for ArtMeshBaker.BakeKit.

Axes: Blender x = Unity x, Blender y = Unity z (toward the temple), Blender z = Unity y (up). Every bpy and bmesh call
here was checked against the Blender Lab MCP's API reference."""

import json
import math
import os

import bmesh
import bpy
import numpy as np
from mathutils import Vector

import nm_blender as nm

DEPENDS = ["Marimba/_marimba.py", "Marimba/_brocade.py"]
INPUTS = ["ArtSource/selva_layout.json"]

LAYOUT_PATH = os.path.join(nm.REPO_ROOT, "ArtSource", "selva_layout.json")
SLOTS = "Slots"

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
    """A Selva module's bmesh: UV0 ("UVMap") and the Slots corner colour, face by face."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.slots = self.bm.loops.layers.float_color.new(SLOTS)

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

    def lathe(self, center, profile, sides, bands, slots=None, u_span=1.0, cap=None):
        """A surface of revolution around a vertical axis through `center` (Blender x, y, z of the profile's z = 0):
        profile [(radius, z)], bands [(v0, v1)] per profile segment (v runs along it), u 0..u_span around. slots(seg)
        -> weights. A profile ending at radius 0 closes its tip; `cap` (u, v) closes an open top with a fan."""
        cx, cy, cz = center
        rings = []
        for radius, z in profile:
            ring = []
            for s in range(sides + 1):
                angle = 2.0 * math.pi * (s % sides) / sides
                ring.append((cx + radius * math.cos(angle), cy + radius * math.sin(angle), cz + z))
            rings.append(ring)
        verts = [[self.vert(co) for co in ring[:-1]] for ring in rings]
        for seg in range(len(profile) - 1):
            v0, v1 = bands[seg]
            weights = slots(seg) if slots else (0.0, 0.0, 0.0)
            a, b = verts[seg], verts[seg + 1]
            for s in range(sides):
                t = (s + 1) % sides
                u0, u1 = u_span * s / sides, u_span * (s + 1) / sides
                mid = Vector(((rings[seg][s][0] + rings[seg][s + 1][0]) * 0.5 - cx,
                              (rings[seg][s][1] + rings[seg][s + 1][1]) * 0.5 - cy, 0.0))
                out = mid if mid.length > 1e-6 else Vector((0.0, 0.0, 1.0 if profile[seg + 1][1] > profile[seg][1] else -1.0))
                if profile[seg + 1][0] == 0.0:
                    self.face([a[s], a[t], b[0]], [(u0, v0), (u1, v0), ((u0 + u1) * 0.5, v1)], weights,
                              facing=(0.0, 0.0, 1.0) if profile[seg + 1][1] >= profile[seg][1] else (0.0, 0.0, -1.0))
                    continue
                self.face([a[s], a[t], b[t], b[s]], [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], weights, facing=out)
            if profile[seg + 1][0] == 0.0:
                break
        return verts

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


def lightmap_unwrap(obj, margin_div=0.2):
    """UV1 "Lightmap" by Lightmap Pack (non-overlapping, for Unity's bake), keeping UV0 as built."""
    nm.make_active(obj)
    mesh = obj.data
    if "Lightmap" not in mesh.uv_layers:
        mesh.uv_layers.new(name="Lightmap")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    mesh.uv_layers.active = mesh.uv_layers["Lightmap"]
    bpy.ops.uv.lightmap_pack(PREF_CONTEXT="ALL_FACES", PREF_PACK_IN_ONE=True, PREF_NEW_UVLAYER=False,
                             PREF_MARGIN_DIV=margin_div)
    bpy.ops.object.mode_set(mode="OBJECT")
    mesh.uv_layers.active = mesh.uv_layers["UVMap"]


# ---------------------------------------------------------------- texture sets (numpy; row 0 at the bottom)

def save_map(ctx, texture_set, kind, values):
    """Saves Assets/Art/Textures/Selva/<set>_<kind>.png from an array (height, width, 3 or 4) or (height, width) in
    0..1: sRGB colour for Albedo, AlbedoA and Sky, raw data for the others (ArtTextureImporter imports by suffix)."""
    values = np.clip(values, 0.0, 1.0)
    if values.ndim == 2:
        values = np.repeat(values[..., None], 3, axis=2)
    height, width, channels = values.shape
    if channels == 3:
        values = np.concatenate([values, np.ones((height, width, 1))], axis=2)
    colour = kind in ("Albedo", "AlbedoA", "Sky")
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


def smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


# ---------------------------------------------------------------- export

def export_module(ctx, obj, name):
    """Exports obj as <Asset>_<Name>.fbx (mesh, UV0, UV1, the Slots colour) and returns (mesh name, triangles)."""
    mesh = obj.data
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
