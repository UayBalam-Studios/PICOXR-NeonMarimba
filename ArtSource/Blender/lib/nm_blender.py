"""Neon Marimba Blender helpers (PRD 5.7): scene reset, mesh and UV building, procedural bake materials, baking,
PNG and FBX export. bpy, bmesh and mathutils only; no network, no other programs. Every API used here was checked
against the Blender Lab MCP's API reference (docs/ART_PIPELINE.md)."""

import math
import os
import random

import bmesh
import bpy

REPO_ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
MODELS_ROOT = os.path.join(REPO_ROOT, "Assets", "Art", "Models")
TEXTURES_ROOT = os.path.join(REPO_ROOT, "Assets", "Art", "Textures")
RENDERS_ROOT = os.path.join(REPO_ROOT, "ArtSource", "Blender", "renders")
PIN_ATTRIBUTE = ".pn.UVMap"


class BuildContext:
    """What a kit script's build(ctx) gets: its names, a seeded RNG and where its exports go."""

    def __init__(self, area, asset, seed, render=False):
        self.area = area
        self.asset = asset
        self.rng = random.Random(seed)
        self.render = render
        self.outputs = []

    def model_path(self):
        return os.path.join(MODELS_ROOT, self.area, f"{self.asset}.fbx")

    def texture_path(self, suffix):
        return os.path.join(TEXTURES_ROOT, self.area, f"{self.asset}_{suffix}.png")

    def record(self, path):
        self.outputs.append(os.path.relpath(path, REPO_ROOT).replace("\\", "/"))


# ---------------------------------------------------------------- scene

def reset_scene(seed=0):
    """An empty scene in meters, with Cycles set up for quick, deterministic bakes on the CPU."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 1
    scene.cycles.use_denoising = False
    scene.cycles.seed = seed
    return scene


def object_from_bmesh(name, bm):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def make_active(obj):
    for other in bpy.context.scene.objects:
        other.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def box(bm, center, size):
    """An axis-aligned box: center (x, y, z) and size (x, y, z) in meters. Returns its verts."""
    from mathutils import Matrix

    matrix = Matrix.Translation(center) @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
    return bmesh.ops.create_cube(bm, size=1.0, matrix=matrix)["verts"]


def unwrap(obj, island_margin=0.02, lightmap_margin_div=0.2, fixed_island=None):
    """UV0 by Smart UV Project (textures); UV1 "Lightmap" by Lightmap Pack (non-overlapping, for Unity's bake).

    fixed_island(face) -> [(u, v) per loop] or None lays out one island by hand (the detail that needs the most texels,
    e.g. a glyph panel); its UVs are pinned and every other island is packed around it."""
    make_active(obj)
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    if "Lightmap" not in mesh.uv_layers:
        mesh.uv_layers.new(name="Lightmap")

    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    mesh.uv_layers.active = mesh.uv_layers["UVMap"]
    bpy.ops.uv.smart_project(angle_limit=1.15192, island_margin=island_margin, correct_aspect=True)
    if fixed_island is not None:
        bpy.ops.object.mode_set(mode="OBJECT")
        bm = bmesh.new()
        bm.from_mesh(mesh)
        layout = {}
        for face in bm.faces:
            uvs = fixed_island(face)
            if uvs is not None:
                layout[face.index] = uvs
        bm.free()
        if not layout:
            raise RuntimeError(f"{obj.name}: fixed_island matched no face")

        # Pins live in the boolean corner attribute ".pn.UVMap". In Blender 5.2, MeshUVLoopLayer.pin returns the UV
        # values instead, and bmesh's pin flag doesn't create the attribute, so write it directly. Adding an attribute
        # or switching modes invalidates earlier uv_layers references: fetch them again afterwards.
        if PIN_ATTRIBUTE not in mesh.attributes:
            mesh.attributes.new(PIN_ATTRIBUTE, "BOOLEAN", "CORNER")
        uv_map = mesh.uv_layers["UVMap"]
        pins = mesh.attributes[PIN_ATTRIBUTE]
        for index, uvs in layout.items():
            polygon = mesh.polygons[index]
            for corner, (u, v) in zip(polygon.loop_indices, uvs):
                uv_map.uv[corner].vector = (u, v)
                pins.data[corner].value = True
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.context.scene.tool_settings.use_uv_select_sync = True
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.pack_islands(rotate=True, scale=True, margin=island_margin, pin=True, pin_method="LOCKED")
    mesh.uv_layers.active = mesh.uv_layers["Lightmap"]  # fetched again: the pin attribute invalidates older references
    bpy.ops.uv.lightmap_pack(PREF_CONTEXT="ALL_FACES", PREF_PACK_IN_ONE=True, PREF_NEW_UVLAYER=False,
                             PREF_MARGIN_DIV=lightmap_margin_div)
    bpy.ops.object.mode_set(mode="OBJECT")
    mesh.uv_layers.active = mesh.uv_layers["UVMap"]


def high_poly(low, name, voxel_size, erosion_strength, erosion_scale):
    """A bake source, never exported: the low-poly's volume voxel-remeshed into even faces (softening every edge like
    weathered stone), then eroded along its normals by cloud noise. Same object space as the low-poly."""
    obj = bpy.data.objects.new(name, low.data.copy())
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.clear()
    remesh = obj.modifiers.new("Remesh", "REMESH")
    remesh.mode = "VOXEL"
    remesh.voxel_size = voxel_size
    clouds = bpy.data.textures.new(f"{name}_Erosion", type="CLOUDS")
    clouds.noise_scale = erosion_scale
    clouds.noise_depth = 4
    erosion = obj.modifiers.new("Erosion", "DISPLACE")
    erosion.texture = clouds
    erosion.texture_coords = "LOCAL"
    erosion.direction = "NORMAL"
    erosion.mid_level = 0.5
    erosion.strength = erosion_strength
    make_active(obj)
    bpy.ops.object.modifier_apply(modifier="Remesh")
    bpy.ops.object.modifier_apply(modifier="Erosion")
    return obj


def triangle_count(obj):
    return sum(len(polygon.vertices) - 2 for polygon in obj.data.polygons)


# ---------------------------------------------------------------- images

def new_image(name, width, height, data):
    """A bake target or a generated mask. data=True stores raw values (normal, ORM); False is sRGB colour."""
    image = bpy.data.images.new(name, width, height, alpha=False, is_data=data)
    image.file_format = "PNG"
    return image


def fill_image(image, value_at):
    """Writes value_at(x, y) -> float (grey) for every pixel; x, y from the bottom-left."""
    width, height = image.size
    pixels = [0.0] * (width * height * 4)
    i = 0
    for y in range(height):
        for x in range(width):
            v = value_at(x, y)
            pixels[i] = v
            pixels[i + 1] = v
            pixels[i + 2] = v
            pixels[i + 3] = 1.0
            i += 4
    image.pixels.foreach_set(pixels)


def save_png(ctx, image, suffix):
    path = ctx.texture_path(suffix)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    ctx.record(path)
    return path


# ---------------------------------------------------------------- bake materials

class NodeGraph:
    """Small helper over a material's node tree: add nodes, link sockets by name."""

    def __init__(self, material):
        self.tree = material.node_tree
        self.nodes = self.tree.nodes
        self.links = self.tree.links
        self.nodes.clear()
        self.output = self.add("ShaderNodeOutputMaterial")

    def add(self, idname, **props):
        node = self.nodes.new(idname)
        for key, value in props.items():
            setattr(node, key, value)
        return node

    def link(self, from_socket, to_socket):
        self.links.new(from_socket, to_socket)

    @staticmethod
    def rgba(node, which):
        """The colour (RGBA) input or output named 'A'/'B'/'Result' of a Mix node in RGBA mode."""
        sockets = node.outputs if which == "Result" else node.inputs
        return next(s for s in sockets if s.name == which and s.type == "RGBA")

    def math(self, operation, a, b=None):
        node = self.add("ShaderNodeMath", operation=operation)
        for index, value in enumerate((a, b)):
            if value is None:
                continue
            if isinstance(value, (int, float)):
                node.inputs[index].default_value = value
            else:
                self.link(value, node.inputs[index])
        return node.outputs["Value"]

    def emit(self, color_socket):
        """Routes a colour to the output through an Emission shader (for EMIT bakes)."""
        emission = self.add("ShaderNodeEmission")
        emission.inputs["Strength"].default_value = 1.0
        self.link(color_socket, emission.inputs["Color"])
        self.link(emission.outputs["Emission"], self.output.inputs["Surface"])

    def target(self, image):
        """The active Image Texture node is where Cycles writes the bake."""
        node = self.add("ShaderNodeTexImage", image=image)
        self.nodes.active = node
        return node


def bake(obj, bake_type, margin=8, source=None, cage_extrusion=0.03, max_ray_distance=0.06):
    """Bakes into obj's active Image Texture node: from obj itself, or from a high-poly source (selected to active)."""
    make_active(obj)
    if source is not None:
        source.select_set(True)
    bpy.ops.object.bake(type=bake_type, margin=margin, use_clear=True, normal_space="TANGENT", target="IMAGE_TEXTURES",
                        use_selected_to_active=source is not None, cage_extrusion=cage_extrusion,
                        max_ray_distance=max_ray_distance)


# ---------------------------------------------------------------- export

def export_fbx(ctx, obj):
    """Mesh only, meters, +Y up, −Z forward; Unity computes tangents. With these axes Blender +Y becomes Unity +Z, so kit
    scripts model an asset's front (the side that faces the deck) toward Blender +Y."""
    path = ctx.model_path()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    make_active(obj)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=True, mesh_smooth_type="FACE", use_tspace=False, use_triangles=False, add_leaf_bones=False,
        bake_anim=False, path_mode="STRIP", embed_textures=False, use_custom_props=False, use_metadata=False)
    ctx.record(path)
    return path


def preview_material(name, albedo, normal, orm, emissive, emission_color, emission_strength):
    """The baked maps on a Principled BSDF, for the review render only (Unity uses NM_Lit)."""
    material = bpy.data.materials.new(name)
    g = NodeGraph(material)
    bsdf = g.add("ShaderNodeBsdfPrincipled")
    g.link(bsdf.outputs["BSDF"], g.output.inputs["Surface"])
    g.link(g.add("ShaderNodeTexImage", image=albedo).outputs["Color"], bsdf.inputs["Base Color"])
    orm_split = g.add("ShaderNodeSeparateColor")
    g.link(g.add("ShaderNodeTexImage", image=orm).outputs["Color"], orm_split.inputs["Color"])
    g.link(orm_split.outputs["Green"], bsdf.inputs["Roughness"])
    g.link(orm_split.outputs["Blue"], bsdf.inputs["Metallic"])
    normal_map = g.add("ShaderNodeNormalMap")
    g.link(g.add("ShaderNodeTexImage", image=normal).outputs["Color"], normal_map.inputs["Color"])
    g.link(normal_map.outputs["Normal"], bsdf.inputs["Normal"])
    tint = g.add("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
    tint.inputs["Factor"].default_value = 1.0
    g.link(g.add("ShaderNodeTexImage", image=emissive).outputs["Color"], g.rgba(tint, "A"))
    g.rgba(tint, "B").default_value = emission_color
    g.link(g.rgba(tint, "Result"), bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = emission_strength
    return material


def render_review(ctx, obj, size=512, samples=32, views=(("", 0.0),)):
    """Cycles renders of the asset under a dim night world and a cyan key, for review (git-ignored): one per view,
    (name, azimuth in degrees around the asset's front, Blender +Y)."""
    from mathutils import Euler, Vector

    scene = bpy.context.scene
    scene.cycles.samples = samples
    scene.render.resolution_x = size
    scene.render.resolution_y = size
    world = bpy.data.worlds.new("Review")
    scene.world = world
    background = next(n for n in world.node_tree.nodes if n.bl_idname == "ShaderNodeBackground")
    background.inputs["Color"].default_value = (0.020, 0.014, 0.040, 1.0)
    key = bpy.data.objects.new("Key", bpy.data.lights.new("Key", type="SUN"))
    key.data.energy = 2.5
    key.data.color = (0.25, 0.95, 0.88)
    key.rotation_euler = Euler((-0.7, 0.0, -0.4))  # from the front (+Y), high and to the left
    scene.collection.objects.link(key)
    camera = bpy.data.objects.new("Review", bpy.data.cameras.new("Review"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    height = max(v.co.z for v in obj.data.vertices)
    os.makedirs(RENDERS_ROOT, exist_ok=True)
    paths = []
    for name, azimuth in views:
        a = math.radians(azimuth)
        camera.location = Vector((-5.7 * math.sin(a), 5.7 * math.cos(a), height * 0.55))
        direction = Vector((0.0, 0.0, height * 0.5)) - camera.location
        camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDERS_ROOT, f"{ctx.asset}{'_' + name if name else ''}.png")
        bpy.ops.render.render(write_still=True)
        paths.append(scene.render.filepath)
    return paths
