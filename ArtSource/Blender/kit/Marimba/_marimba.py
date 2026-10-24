"""Marimba kit helpers (PRD GM-11b, 5.7), shared by MarimbaWood, MarimbaHardware and MarimbaEmissive. Not an asset:
build_all hashes kit/<Area>/_*.py into every asset of its area.

- Modules are built from profile lofts: a 2D cross-section swept along a straight axis through stations. Every face
  gets UV0 in a band of its texture set and an emission mask in vertex colour R (1 = glows; Unity's NM_Lit _NM_INLAY
  reads it). Edges sharper than SHARP_ANGLE are split, so boxes stay crisp and tubes stay smooth.
- Texture sets are baked on a 1 × 1 plane whose UVs cover the image, from one node graph per set.
- Each module exports as <Asset>_<Module>.fbx; <Asset>.json tells Unity how each one stretches: along one axis, with
  rigid end zones and a core that maps linearly (u shifts with it where the core tiles).

Axes: Blender x = instrument x (low → high), Blender y = Unity z (away from the player), Blender z = Unity y (up).
Every bpy and bmesh call here was checked against the Blender Lab MCP's API reference."""

import json
import math
import os

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

import nm_blender as nm

SHARP_ANGLE = math.radians(40.0)
UNITY_AXIS = {"X": "X", "Y": "Z", "Z": "Y"}


class Band:
    """A region of a texture set: v0..v1 (and u0..u1). With tile > 0, u runs along the loft at 1 per `tile` meters
    (the sheet repeats in u); otherwise the loft's length maps to u0..u1."""

    def __init__(self, v0, v1, tile=0.0, u0=0.0, u1=1.0):
        self.v0, self.v1, self.tile, self.u0, self.u1 = v0, v1, tile, u0, u1

    def u(self, t, t_first, t_last):
        if self.tile > 0.0:
            return self.u0 + t / self.tile
        span = (t_last - t_first) or 1.0
        return self.u0 + (t - t_first) / span * (self.u1 - self.u0)

    def v(self, fraction):
        return self.v0 + fraction * (self.v1 - self.v0)

    def at(self, fu, fv):
        """A point inside the band from fractions (for caps and flat parts)."""
        return self.u0 + fu * (self.u1 - self.u0), self.v(fv)


def point(axis, t, a, b):
    """A loft point: t along `axis`; (a, b) are (y, z) for X, (x, z) for Y and (x, y) for Z."""
    if axis == "X":
        return Vector((t, a, b))
    if axis == "Y":
        return Vector((a, t, b))
    return Vector((a, b, t))


class Module:
    """One kit module: a bmesh with UV0 ("UVMap") and the emission mask ("Mask", a corner colour)."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.mask = self.bm.loops.layers.float_color.new("Mask")

    def face(self, verts, uvs, mask, facing=None):
        face = self.bm.faces.new(verts)
        for loop, uv in zip(face.loops, uvs):
            loop[self.uv].uv = uv
            loop[self.mask] = (mask, mask, mask, 1.0)
        face.normal_update()
        if facing is not None and face.normal.dot(facing) < 0.0:
            face.normal_flip()
            face.normal_update()
        face.smooth = True
        return face

    def loft(self, axis, profile, stations, band, mask=0.0, closed=True, pivot=(0.0, 0.0), facing=None, caps=(None, None),
             cap_mask=0.0, uv=None):
        """Sweeps `profile` [(a, b)] along `axis` through `stations` [(t, scale)] or [(t, scale, (da, db))]; the profile
        scales about `pivot`. band: a Band, or band(seg, edge) -> Band. mask: a float or mask(seg, edge) -> float.
        Closed profiles face away from the pivot; open ones toward `facing`. caps: Bands for the first and last station
        (closed profiles). uv(t, a, b, seg, edge) -> (u, v) overrides the band mapping per corner."""
        band_at = band if callable(band) else (lambda s, e: band)
        mask_at = mask if callable(mask) else (lambda s, e: mask)
        n = len(profile)
        edge_count = n if closed else n - 1
        lengths = [(Vector(profile[(e + 1) % n]) - Vector(profile[e])).length for e in range(edge_count)]
        t_first, t_last = stations[0][0], stations[-1][0]

        rings = []
        for station in stations:
            t, scale = station[0], station[1]
            da, db = station[2] if len(station) > 2 else (0.0, 0.0)
            coords = [(pivot[0] + (a - pivot[0]) * scale + da, pivot[1] + (b - pivot[1]) * scale + db) for a, b in profile]
            rings.append((t, coords, [self.bm.verts.new(point(axis, t, a, b)) for a, b in coords]))

        for s in range(len(stations) - 1):
            ta, ca, ra = rings[s]
            tb, cb, rb = rings[s + 1]
            e = 0
            while e < edge_count:
                current = band_at(s, e)
                last = e
                while last + 1 < edge_count and band_at(s, last + 1) is current:
                    last += 1
                total = sum(lengths[e:last + 1]) or 1.0
                position = 0.0
                for k in range(e, last + 1):
                    j = (k + 1) % n
                    v_start = current.v(position / total)
                    position += lengths[k]
                    v_end = current.v(position / total)
                    corners = ((ta, ca[k], k, v_start), (ta, ca[j], k, v_end), (tb, cb[j], k, v_end), (tb, cb[k], k, v_start))
                    if uv is not None:
                        uvs = [uv(t, ab[0], ab[1], s, edge) for t, ab, edge, _ in corners]
                    else:
                        uvs = [(current.u(t, t_first, t_last), v) for t, _, _, v in corners]
                    out = facing
                    if out is None:
                        mid_a = (ca[k][0] + ca[j][0]) * 0.5 - pivot[0]
                        mid_b = (ca[k][1] + ca[j][1]) * 0.5 - pivot[1]
                        out = point(axis, 0.0, mid_a, mid_b)
                    self.face([ra[k], ra[j], rb[j], rb[k]], uvs, mask_at(s, k), out)
                e = last + 1

        sign = 1.0 if t_last >= t_first else -1.0
        for index, cap_band in ((0, caps[0]), (len(rings) - 1, caps[1])):
            if cap_band is None or not closed:
                continue
            t, coords, ring = rings[index]
            a_min = min(c[0] for c in coords)
            a_max = max(c[0] for c in coords)
            b_min = min(c[1] for c in coords)
            b_max = max(c[1] for c in coords)
            if uv is not None:
                uvs = [uv(t, a, b, -1, -1) for a, b in coords]
            else:
                uvs = [cap_band.at((a - a_min) / ((a_max - a_min) or 1.0), (b - b_min) / ((b_max - b_min) or 1.0)) for a, b in coords]
            facing_cap = point(axis, -sign if index == 0 else sign, 0.0, 0.0)
            self.face(ring, uvs, cap_mask, facing_cap)
        return rings

    def finish(self):
        """Splits edges sharper than SHARP_ANGLE (flat-shaded corners) and returns the mesh's triangle count."""
        for edge in self.bm.edges:
            if len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > SHARP_ANGLE:
                edge.smooth = False
        return sum(len(face.verts) - 2 for face in self.bm.faces)


def rounded_rect(width, height, radius, segments, bottom=0.0, splits=()):
    """A closed (a, b) profile: a rectangle centered on a = 0 from b = bottom to bottom + height, its top corners rounded
    with `radius` (segments steps) and its bottom corners chamfered by radius / 3. `splits` adds points on the top edge."""
    w = width * 0.5
    c = radius / 3.0
    top = bottom + height
    points = [(-w + c, bottom), (w - c, bottom), (w, bottom + c), (w, top - radius)]
    for i in range(1, segments):
        angle = math.pi * 0.5 * i / segments
        points.append((w - radius + radius * math.cos(angle), top - radius + radius * math.sin(angle)))
    points.append((w - radius, top))
    for a in sorted(splits, reverse=True):
        if -w + radius < a < w - radius:
            points.append((a, top))
    points.append((-w + radius, top))
    for i in range(1, segments):
        angle = math.pi * 0.5 + math.pi * 0.5 * i / segments
        points.append((-w + radius + radius * math.cos(angle), top - radius + radius * math.sin(angle)))
    points.append((-w, top - radius))
    points.append((-w, bottom + c))
    return points


def circle(radius, sides, start=0.0):
    return [(radius * math.cos(start + 2.0 * math.pi * i / sides), radius * math.sin(start + 2.0 * math.pi * i / sides))
            for i in range(sides)]


def rect(a0, a1, b0, b1):
    return [(a0, b0), (a1, b0), (a1, b1), (a0, b1)]


# ---------------------------------------------------------------- texture sets

def bake_sheet(ctx, name, size, build_graph, maps):
    """Bakes a texture set on a 1 × 1 plane: build_graph(g, uv) returns {"Albedo", "ORM", "Emissive": colour sockets,
    "Height": a float socket for the normal map}. Saves <Asset>_<map>.png for each map in `maps`."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    verts = [bm.verts.new(v) for v in ((0.0, 0.0, 0.0), (1.0, 0.0, 0.0), (1.0, 1.0, 0.0), (0.0, 1.0, 0.0))]
    face = bm.faces.new(verts)
    for loop, uv in zip(face.loops, ((0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0))):
        loop[uv_layer].uv = uv
    plane = nm.object_from_bmesh(f"{name}_Sheet", bm)

    material = bpy.data.materials.new(f"{name}_Sheet")
    g = nm.NodeGraph(material)
    sockets = build_graph(g, g.add("ShaderNodeTexCoord").outputs["UV"])
    emission = g.add("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = 1.0
    bump = g.add("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 1.0
    bump.inputs["Distance"].default_value = 1.0
    g.link(sockets["Height"], bump.inputs["Height"])
    bsdf = g.add("ShaderNodeBsdfPrincipled")
    g.link(bump.outputs["Normal"], bsdf.inputs["Normal"])
    target = g.target(None)
    plane.data.materials.append(material)

    bpy.context.scene.cycles.samples = 4
    images = {}
    for suffix in maps:
        image = nm.new_image(f"{ctx.asset}_{suffix}", size, size, data=suffix != "Albedo")
        target.image = image
        g.nodes.active = target
        if suffix == "Normal":
            g.link(bsdf.outputs["BSDF"], g.output.inputs["Surface"])
            nm.bake(plane, "NORMAL", margin=0)
        else:
            g.link(sockets[suffix], emission.inputs["Color"])
            g.link(emission.outputs["Emission"], g.output.inputs["Surface"])
            nm.bake(plane, "EMIT", margin=0)
        nm.save_png(ctx, image, suffix)
        images[suffix] = image
    bpy.data.objects.remove(plane)
    return images


def array_image(name, values):
    """A raw (data) image from a numpy array of shape (height, width, 3) or (height, width), row 0 at the bottom, for
    a graph to sample (_brocade's patterns)."""
    rgb = values if values.ndim == 3 else np.repeat(values[..., None], 3, axis=2)
    height, width = rgb.shape[:2]
    image = nm.new_image(name, width, height, data=True)
    image.pixels.foreach_set(np.concatenate([rgb, np.ones((height, width, 1))], axis=2).astype(np.float32).ravel())
    return image


def sample(g, image, coords, extension="REPEAT"):
    """An image's colour at `coords` (a vector socket in its 0..1 space)."""
    node = g.add("ShaderNodeTexImage", image=image, interpolation="Linear", extension=extension)
    g.link(coords, node.inputs["Vector"])
    return node.outputs["Color"]


def red(g, colour_socket):
    """A colour socket's red channel (coverage images are grey)."""
    split = g.add("ShaderNodeSeparateColor")
    g.link(colour_socket, split.inputs["Color"])
    return split.outputs["Red"]


def noise(g, vector, scale, detail, roughness, distortion=0.0):
    node = g.add("ShaderNodeTexNoise")
    node.inputs["Scale"].default_value = scale
    node.inputs["Detail"].default_value = detail
    node.inputs["Roughness"].default_value = roughness
    node.inputs["Distortion"].default_value = distortion
    g.link(vector, node.inputs["Vector"])
    return node.outputs["Factor"]


def map_range(g, value, from_min, from_max, to_min=0.0, to_max=1.0):
    node = g.add("ShaderNodeMapRange", clamp=True)
    node.inputs["From Min"].default_value = from_min
    node.inputs["From Max"].default_value = from_max
    node.inputs["To Min"].default_value = to_min
    node.inputs["To Max"].default_value = to_max
    g.link(value, node.inputs["Value"])
    return node.outputs["Result"]


def vector(g, x, y, z=0.0):
    """A vector socket from three float sockets or numbers."""
    node = g.add("ShaderNodeCombineXYZ")
    for socket, value in zip(("X", "Y", "Z"), (x, y, z)):
        if isinstance(value, (int, float)):
            node.inputs[socket].default_value = value
        else:
            g.link(value, node.inputs[socket])
    return node.outputs["Vector"]


def colour(g, rgb):
    """A constant colour socket."""
    node = g.add("ShaderNodeRGB")
    node.outputs["Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    return node.outputs["Color"]


def blend(g, a, b, factor):
    """lerp(a, b, factor) for colour sockets (or constant tuples for b)."""
    node = g.add("ShaderNodeMix", data_type="RGBA", blend_type="MIX")
    if isinstance(factor, (int, float)):
        node.inputs["Factor"].default_value = factor
    else:
        g.link(factor, node.inputs["Factor"])
    g.link(a, g.rgba(node, "A"))
    if isinstance(b, tuple):
        g.rgba(node, "B").default_value = (b[0], b[1], b[2], 1.0)
    else:
        g.link(b, g.rgba(node, "B"))
    return g.rgba(node, "Result")


def scale_colour(g, color, factor):
    node = g.add("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
    node.inputs["Factor"].default_value = 1.0
    g.link(color, g.rgba(node, "A"))
    g.link(grey(g, factor), g.rgba(node, "B"))
    return g.rgba(node, "Result")


def grey(g, value):
    """A colour socket (v, v, v) from a float socket or number."""
    node = g.add("ShaderNodeCombineColor")
    for channel in ("Red", "Green", "Blue"):
        if isinstance(value, (int, float)):
            node.inputs[channel].default_value = value
        else:
            g.link(value, node.inputs[channel])
    return node.outputs["Color"]


def orm(g, occlusion, roughness, metallic):
    node = g.add("ShaderNodeCombineColor")
    for channel, value in (("Red", occlusion), ("Green", roughness), ("Blue", metallic)):
        if isinstance(value, (int, float)):
            node.inputs[channel].default_value = value
        else:
            g.link(value, node.inputs[channel])
    return node.outputs["Color"]


def inside(g, value, low, high):
    """1 where low <= value < high, else 0 (a band selector)."""
    return g.math("MULTIPLY", g.math("GREATER_THAN", value, low - 1e-6), g.math("LESS_THAN", value, high))


def select(g, factor, a, b):
    """lerp(a, b, factor) for float sockets or numbers."""
    return g.math("ADD", g.math("MULTIPLY", g.math("SUBTRACT", 1.0, factor), a), g.math("MULTIPLY", factor, b))


# ---------------------------------------------------------------- export

def export_module(ctx, module):
    """Exports a module as <Asset>_<Module>.fbx (mesh, UV0, the Mask colour) and returns its triangle count."""
    triangles = module.finish()
    obj = nm.object_from_bmesh(f"{ctx.asset}_{module.name}", module.bm)
    mesh = obj.data
    mesh.color_attributes.active_color = mesh.color_attributes["Mask"]
    path = os.path.join(nm.MODELS_ROOT, ctx.area, f"{ctx.asset}_{module.name}.fbx")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    nm.make_active(obj)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=True, mesh_smooth_type="FACE", colors_type="LINEAR", prioritize_active_color=True,
        use_tspace=False, use_triangles=False, add_leaf_bones=False, bake_anim=False, path_mode="STRIP",
        embed_textures=False, use_custom_props=False, use_metadata=False)
    ctx.record(path)
    return obj, triangles


def module_entry(ctx, name, triangles, axis=None, sign=1, length=0.0, start=0.0, end=0.0, tile=0.0, **extra):
    """One module's row in the sidecar. axis is the Blender stretch axis (None = rigid); Unity gets its own axis name."""
    entry = {"name": name, "mesh": f"{ctx.asset}_{name}", "triangles": triangles,
             "axis": UNITY_AXIS[axis] if axis else "", "sign": sign, "length": round(length, 6),
             "start": round(start, 6), "end": round(end, 6), "tile": round(tile, 6)}
    entry.update({k: round(v, 6) if isinstance(v, float) else v for k, v in extra.items()})
    return entry


def write_kit_json(ctx, texture_set, entries):
    path = os.path.join(nm.MODELS_ROOT, ctx.area, f"{ctx.asset}.json")
    data = {"asset": ctx.asset, "set": texture_set, "modules": entries}
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=2)
        f.write("\n")
    ctx.record(path)


# ---------------------------------------------------------------- review

def render_modules(ctx, objects, images, glow=(0.2, 1.0, 0.9), size=768):
    """A review render (git-ignored) of the modules side by side under a dim night world, with the baked maps and the
    mask glowing in `glow`."""
    scene = bpy.context.scene
    material = bpy.data.materials.new(f"{ctx.asset}_Review")
    g = nm.NodeGraph(material)
    bsdf = g.add("ShaderNodeBsdfPrincipled")
    g.link(bsdf.outputs["BSDF"], g.output.inputs["Surface"])
    g.link(g.add("ShaderNodeTexImage", image=images["Albedo"]).outputs["Color"], bsdf.inputs["Base Color"])
    split = g.add("ShaderNodeSeparateColor")
    g.link(g.add("ShaderNodeTexImage", image=images["ORM"]).outputs["Color"], split.inputs["Color"])
    g.link(split.outputs["Green"], bsdf.inputs["Roughness"])
    g.link(split.outputs["Blue"], bsdf.inputs["Metallic"])
    normal = g.add("ShaderNodeNormalMap")
    g.link(g.add("ShaderNodeTexImage", image=images["Normal"]).outputs["Color"], normal.inputs["Color"])
    g.link(normal.outputs["Normal"], bsdf.inputs["Normal"])
    mask = g.add("ShaderNodeVertexColor", layer_name="Mask")
    tint = g.add("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
    tint.inputs["Factor"].default_value = 1.0
    g.link(mask.outputs["Color"], g.rgba(tint, "A"))
    g.rgba(tint, "B").default_value = (glow[0], glow[1], glow[2], 1.0)
    if "Emissive" in images:
        emissive = g.add("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
        emissive.inputs["Factor"].default_value = 1.0
        g.link(g.rgba(tint, "Result"), g.rgba(emissive, "A"))
        g.link(g.add("ShaderNodeTexImage", image=images["Emissive"]).outputs["Color"], g.rgba(emissive, "B"))
        g.link(g.rgba(emissive, "Result"), bsdf.inputs["Emission Color"])
    else:
        g.link(g.rgba(tint, "Result"), bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = 3.0

    x = 0.0
    for obj in objects:
        obj.data.materials.clear()
        obj.data.materials.append(material)
        xs = [v.co.x for v in obj.data.vertices]
        obj.location.x = x - min(xs)
        x += (max(xs) - min(xs)) + 0.08
    width = x
    heights = [v.co.z for obj in objects for v in obj.data.vertices]
    depths = [v.co.y for obj in objects for v in obj.data.vertices]
    center = Vector((width * 0.5, (min(depths) + max(depths)) * 0.5, (min(heights) + max(heights)) * 0.5))
    reach = max(width, max(heights) - min(heights), max(depths) - min(depths))

    scene.cycles.samples = 32
    scene.render.resolution_x = size
    scene.render.resolution_y = size // 2
    world = bpy.data.worlds.new("Review")
    scene.world = world
    background = next(n for n in world.node_tree.nodes if n.bl_idname == "ShaderNodeBackground")
    background.inputs["Color"].default_value = (0.020, 0.014, 0.040, 1.0)
    for energy, colour_rgb, rotation in ((3.0, (0.25, 0.95, 0.88), (-0.9, 0.0, -0.5)), (1.5, (1.0, 0.45, 0.6), (-0.6, 0.0, 2.4))):
        light = bpy.data.objects.new("Key", bpy.data.lights.new("Key", type="SUN"))
        light.data.energy = energy
        light.data.color = colour_rgb
        light.rotation_euler = rotation
        scene.collection.objects.link(light)
    camera = bpy.data.objects.new("Review", bpy.data.cameras.new("Review"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.location = center + Vector((0.0, -1.9 * reach, 1.2 * reach))
    camera.rotation_euler = (center - camera.location).to_track_quat("-Z", "Y").to_euler()
    os.makedirs(nm.RENDERS_ROOT, exist_ok=True)
    scene.render.filepath = os.path.join(nm.RENDERS_ROOT, f"{ctx.asset}.png")
    bpy.ops.render.render(write_still=True)
    return scene.render.filepath
