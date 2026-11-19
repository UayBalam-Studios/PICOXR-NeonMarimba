"""Maya numeral stela (GM-20): a weathered limestone monolith on a stepped plinth, with a recessed front panel of ten
dots-and-bars numerals, each carved in a raised cartouche, and relief glyph columns on its sides. Only the numerals glow
(channel onset in Unity).

Game mesh: a tapered, beveled monolith with an arched crown, ≤ 2k triangles, pivot at the base center, the panel toward
Blender +Y (Unity +Z, the deck). Detail comes from a high-poly bake source built here and never exported: the game mesh
voxel-remeshed (softened edges) and eroded, its relief carved by bump maps. Every map is baked from it, selected to
active, onto UV0, where the panel has its own region (u 0–0.34, the full height) so the numerals stay crisp."""

import math

import bmesh
import bpy
from mathutils import Vector

import nm_blender as nm

SEED = 2007
TRIANGLE_BUDGET = 2000
MAP_SIZE = 1024

# Shape (m, Blender axes: x across, y depth with +Y the front, z up). Boxes are (center, size).
BASE = ((0.0, 0.0, -0.02), (1.62, 0.78, 0.14))   # sunk 9 cm into the ground
STEP_1 = ((0.0, 0.0, 0.10), (1.46, 0.66, 0.10))
STEP_2 = ((0.0, 0.0, 0.21), (1.30, 0.54, 0.12))
BODY_BOTTOM = 0.27
BODY_TOP = 2.85
BODY_WIDTH = (1.10, 1.00)   # bottom, top
BODY_DEPTH = (0.38, 0.34)
CROWN_HEIGHT = 0.22
CROWN_SEGMENTS = 10
BEVEL = 0.015
JITTER = 0.008
PANEL_INSET = 0.11
PANEL_DEPTH = 0.025

# The panel's image rectangle in object x/z (inside the tapered recess).
PANEL_HALF_WIDTH = 0.39
PANEL_MIN_Z = 0.40
PANEL_MAX_Z = 2.72
PANEL_WIDTH = 2 * PANEL_HALF_WIDTH
PANEL_HEIGHT = PANEL_MAX_Z - PANEL_MIN_Z

# Numerals: 2 columns × 5 rows of cartouches; each numeral 1–19 as bars (5) under dots (1).
COLUMNS = 2
ROWS = 5
CARTOUCHE_INSET = (0.03, 0.035)
CARTOUCHE_RADIUS = 0.05
CARTOUCHE_RIM = 0.018
BAR_HALF = (0.12, 0.019)
BAR_STEP = 0.06
DOT_RADIUS = 0.027
DOT_STEP = 0.072
BORDER_INSET = 0.012
BORDER_WIDTH = 0.012

# Side glyph columns (relief only), mapped from object y/z on the ±X faces.
SIDE_DEPTH = 0.38
SIDE_MIN_Z = 0.35
SIDE_HEIGHT = 2.42
SIDE_ROWS = 8

PANEL_PIXELS = (400, 1190)
SIDE_PIXELS = (192, 1220)
RELIEF_RANGE = 0.04   # the height images map 0..1 to ±2 cm


def build(ctx):
    scene = nm.reset_scene(SEED)
    stela = build_mesh(ctx)
    # The bake source needs the closed volume; the game mesh then drops the faces nobody can see.
    high = nm.high_poly(stela, f"{ctx.asset}_High", voxel_size=0.01, erosion_strength=0.014, erosion_scale=0.22)
    remove_hidden_faces(stela)
    nm.unwrap(stela, fixed_island=panel_uvs)
    check_panel_island(stela)
    triangles = nm.triangle_count(stela)
    if triangles > TRIANGLE_BUDGET:
        raise RuntimeError(f"{ctx.asset}: {triangles} triangles > budget {TRIANGLE_BUDGET}")

    glow, panel_height = panel_images(ctx)
    side_height = side_image(ctx)
    source, graph, sockets = source_material(ctx.asset, glow, panel_height, side_height)
    high.data.materials.append(source)

    target_material = bpy.data.materials.new(f"{ctx.asset}_Target")
    target_graph = nm.NodeGraph(target_material)
    target = target_graph.target(None)
    stela.data.materials.append(target_material)

    scene.cycles.samples = 12      # the AO and the pits' bump bake clean (4 left speckle in the cavities)
    maps = {}
    for suffix in ("Albedo", "ORM", "Emissive", "Normal"):
        image = nm.new_image(f"{ctx.asset}_{suffix}", MAP_SIZE, MAP_SIZE, data=suffix != "Albedo")
        target.image = image
        target_graph.nodes.active = target
        if suffix == "Normal":
            graph.link(sockets["BSDF"], graph.output.inputs["Surface"])
            nm.bake(stela, "NORMAL", source=high)
        else:
            graph.link(sockets[suffix], sockets["EmissionColor"])
            graph.link(sockets["Emission"], graph.output.inputs["Surface"])
            nm.bake(stela, "EMIT", source=high)
        nm.save_png(ctx, image, suffix)
        maps[suffix] = image

    high.hide_render = True
    if ctx.render:
        stela.data.materials[0] = nm.preview_material(f"{ctx.asset}_Preview", maps["Albedo"], maps["Normal"], maps["ORM"],
                                                      maps["Emissive"], (1.0, 0.45, 0.063, 1.0), 4.0)
        nm.render_review(ctx, stela, views=(("front", 0.0), ("three_quarter", 38.0)))

    stela.data.materials.clear()
    nm.export_fbx(ctx, stela)
    print(f"[MayaStela] {triangles} triangles; high-poly {len(high.data.polygons)} faces")


# ---------------------------------------------------------------- game mesh

def build_mesh(ctx):
    bm = bmesh.new()
    for center, size in (BASE, STEP_1, STEP_2):
        verts = nm.box(bm, center, size)
        if center == BASE[0]:
            jitter(ctx, verts, JITTER * 2)
        bevel(bm, verts)

    body = body_verts(bm)
    bevel(bm, body)
    crown = crown_verts(bm, ctx)
    bevel(bm, crown)

    # The recessed panel: the body's front (+Y) face, inset and pushed in.
    bm.normal_update()
    front = max((f for f in bm.faces if f.normal.y > 0.95 and BODY_BOTTOM < f.calc_center_median().z < BODY_TOP),
                key=lambda f: f.calc_area())
    bmesh.ops.inset_individual(bm, faces=[front], thickness=PANEL_INSET - BEVEL, depth=-PANEL_DEPTH, use_even_offset=True)
    return nm.object_from_bmesh(ctx.asset, bm)


def remove_hidden_faces(obj):
    """Every flat underside (resting on the step below, or underground) and the body's top under the crown."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    hidden = [f for f in bm.faces if f.normal.z < -0.9 or
              (f.normal.z > 0.99 and abs(f.calc_center_median().z - BODY_TOP) < 0.02)]
    bmesh.ops.delete(bm, geom=hidden, context="FACES_ONLY")
    bm.to_mesh(obj.data)
    bm.free()


def check_panel_island(obj):
    """The panel island must keep its hand-laid region after packing: u 0–0.38 (wider at the tapered bottom), v 0–1."""
    mesh = obj.data
    uv_map = mesh.uv_layers["UVMap"]
    pins = mesh.attributes[nm.PIN_ATTRIBUTE]
    pinned = [uv_map.uv[i].vector.copy() for i in range(len(mesh.loops)) if pins.data[i].value]
    us = [uv.x for uv in pinned]
    vs = [uv.y for uv in pinned]
    if not pinned or min(us) < 0.0 or max(us) > 0.38 or max(vs) - min(vs) < 0.95:
        raise RuntimeError(f"Panel island moved: u {min(us, default=0):.3f}–{max(us, default=0):.3f}, "
                           f"v span {max(vs, default=0) - min(vs, default=0):.3f}")


def body_verts(bm):
    """The tapered monolith: a box whose top is narrower and thinner."""
    center = (0.0, 0.0, (BODY_BOTTOM + BODY_TOP) / 2)
    verts = nm.box(bm, center, (BODY_WIDTH[0], BODY_DEPTH[0], BODY_TOP - BODY_BOTTOM))
    for v in verts:
        if v.co.z > center[2]:
            v.co.x *= BODY_WIDTH[1] / BODY_WIDTH[0]
            v.co.y *= BODY_DEPTH[1] / BODY_DEPTH[0]
    return verts


def crown_verts(bm, ctx):
    """The arched crown: a half-ellipse profile across the body's top, extruded through its depth, slightly irregular."""
    half_width = BODY_WIDTH[1] / 2
    half_depth = BODY_DEPTH[1] / 2
    profile = []
    for i in range(CROWN_SEGMENTS + 1):
        angle = math.pi * i / CROWN_SEGMENTS
        wobble = 0.0 if i in (0, CROWN_SEGMENTS) else ctx.rng.uniform(-JITTER, JITTER)
        profile.append((half_width * math.cos(angle), BODY_TOP + CROWN_HEIGHT * math.sin(angle) + wobble))

    back = [bm.verts.new((x, -half_depth, z)) for x, z in profile]
    front = [bm.verts.new((x, half_depth, z)) for x, z in profile]
    bm.faces.new(list(reversed(back)))
    bm.faces.new(front)
    for i in range(CROWN_SEGMENTS):
        bm.faces.new((back[i], back[i + 1], front[i + 1], front[i]))
    bm.faces.new((back[0], front[0], front[-1], back[-1]))
    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=list({f for v in back + front for f in v.link_faces}))
    return back + front


def jitter(ctx, verts, amount):
    for v in verts:
        v.co.x += ctx.rng.uniform(-amount, amount)
        v.co.y += ctx.rng.uniform(-amount, amount)


def bevel(bm, verts):
    edges = list({e for v in verts for e in v.link_edges})
    bmesh.ops.bevel(bm, geom=edges, offset=BEVEL, segments=2, profile=0.5, affect="EDGES", clamp_overlap=True)


def panel_uvs(face):
    """UV0 for the recessed panel: its own region, u 0–0.34 at the full height, by object x/z. None for other faces."""
    center = face.calc_center_median()
    if face.normal.y < 0.95 or center.y > BODY_DEPTH[0] / 2 - 0.01 or face.calc_area() < 1.0:
        return None

    xs = [loop.vert.co.x for loop in face.loops]
    zs = [loop.vert.co.z for loop in face.loops]
    scale = 0.99 / (max(zs) - min(zs))
    return [(0.005 + (loop.vert.co.x - min(xs)) * scale, 0.005 + (loop.vert.co.z - min(zs)) * scale) for loop in face.loops]


# ---------------------------------------------------------------- relief and glyph images

def numeral_shapes(value, cx, cy):
    """Rounded bars (5 each) from the bottom, dots (1 each) above them, centered on (cx, cy)."""
    bars = value // 5
    dots = value % 5
    height = bars * BAR_STEP + (DOT_STEP if dots else 0.0)
    y = cy - height / 2 + BAR_STEP / 2
    shapes = []
    for _ in range(bars):
        shapes.append(("bar", cx, y))
        y += BAR_STEP
    if dots:
        y += (DOT_STEP - BAR_STEP) / 2
        for d in range(dots):
            shapes.append(("dot", cx + (d - (dots - 1) / 2) * DOT_STEP, y))
    return shapes


def rounded_box(px, py, cx, cy, hx, hy, r):
    """Signed distance to a rounded rectangle (negative inside)."""
    qx = abs(px - cx) - (hx - r)
    qy = abs(py - cy) - (hy - r)
    return math.hypot(max(qx, 0.0), max(qy, 0.0)) + min(max(qx, qy), 0.0) - r


def shape_distance(shape, x, y):
    kind, cx, cy = shape
    if kind == "dot":
        return math.hypot(x - cx, y - cy) - DOT_RADIUS
    return rounded_box(x, y, cx, cy, BAR_HALF[0], BAR_HALF[1], BAR_HALF[1])


def coverage(distance, pixel):
    return min(max(0.5 - distance / pixel, 0.0), 1.0)


def panel_images(ctx):
    """The glow mask (the numerals) and the panel height (carved numerals in raised cartouches, a border band)."""
    values = [ctx.rng.randint(1, 19) for _ in range(COLUMNS * ROWS)]
    cell_w = PANEL_WIDTH / COLUMNS
    cell_h = PANEL_HEIGHT / ROWS
    cells = {}
    for i, value in enumerate(values):
        col, row = i % COLUMNS, i // COLUMNS
        center = ((col + 0.5) * cell_w, (row + 0.5) * cell_h)
        cells[(col, row)] = (center, numeral_shapes(value, *center))

    width, height = PANEL_PIXELS
    px = PANEL_WIDTH / width
    half = (cell_w / 2 - CARTOUCHE_INSET[0], cell_h / 2 - CARTOUCHE_INSET[1])

    def sample(ix, iy):
        x = (ix + 0.5) * px
        y = (iy + 0.5) * (PANEL_HEIGHT / height)
        (cx, cy), shapes = cells[(min(int(x / cell_w), COLUMNS - 1), min(int(y / cell_h), ROWS - 1))]
        glyph = coverage(min(shape_distance(s, x, y) for s in shapes), px)
        box = rounded_box(x, y, cx, cy, half[0], half[1], CARTOUCHE_RADIUS)
        rim = coverage(abs(box) - CARTOUCHE_RIM / 2, px)
        inside = coverage(box, px)
        border = rounded_box(x, y, PANEL_WIDTH / 2, PANEL_HEIGHT / 2, PANEL_WIDTH / 2 - BORDER_INSET,
                             PANEL_HEIGHT / 2 - BORDER_INSET, 0.02)
        band = coverage(abs(border) - BORDER_WIDTH / 2, px)
        # Heights (m): the rim and band stand 6 mm proud, the cartouche floor sits 3 mm deep, the numerals 12 mm deep.
        h = 0.006 * max(rim, band) - 0.003 * inside * (1 - rim) - 0.012 * glyph
        return glyph, 0.5 + h / RELIEF_RANGE

    glow = nm.new_image(f"{ctx.asset}_GlowMask", width, height, data=True)
    relief = nm.new_image(f"{ctx.asset}_PanelHeight", width, height, data=True)
    samples = [[sample(ix, iy) for ix in range(width)] for iy in range(height)]
    nm.fill_image(glow, lambda ix, iy: samples[iy][ix][0])
    nm.fill_image(relief, lambda ix, iy: samples[iy][ix][1])
    return glow, relief


def side_image(ctx):
    """Relief glyph blocks down each side: rounded blocks with a raised rim around small seeded dot-and-bar motifs."""
    width, height = SIDE_PIXELS
    px = SIDE_DEPTH / width
    cell_h = SIDE_HEIGHT / SIDE_ROWS
    motifs = [numeral_shapes(ctx.rng.randint(1, 14), SIDE_DEPTH / 2, (row + 0.5) * cell_h) for row in range(SIDE_ROWS)]
    scale = 0.6

    def value_at(ix, iy):
        x = (ix + 0.5) * px
        y = (iy + 0.5) * (SIDE_HEIGHT / height)
        row = min(int(y / cell_h), SIDE_ROWS - 1)
        cy = (row + 0.5) * cell_h
        box = rounded_box(x, y, SIDE_DEPTH / 2, cy, SIDE_DEPTH / 2 - 0.035, cell_h / 2 - 0.02, 0.03)
        rim = coverage(abs(box) - 0.008, px)
        # The motif at 60 % size around the block's center.
        mx = SIDE_DEPTH / 2 + (x - SIDE_DEPTH / 2) / scale
        my = cy + (y - cy) / scale
        motif = coverage(min(shape_distance(s, mx, my) for s in motifs[row]) * scale, px)
        h = 0.004 * rim - 0.006 * motif
        return 0.5 + h / RELIEF_RANGE

    image = nm.new_image(f"{ctx.asset}_SideHeight", width, height, data=True)
    nm.fill_image(image, value_at)
    return image


# ---------------------------------------------------------------- the bake source's material

def source_material(name, glow, panel_height, side_height):
    """Every map as a socket of one node graph on the high-poly. Albedo, ORM and Emissive are routed through an
    Emission shader for EMIT bakes; the BSDF, with all the relief as bump, gives the NORMAL bake. Colours are linear."""
    material = bpy.data.materials.new(f"{name}_Source")
    g = nm.NodeGraph(material)
    coords = g.add("ShaderNodeTexCoord").outputs["Object"]
    geometry = g.add("ShaderNodeNewGeometry")
    xyz = g.add("ShaderNodeSeparateXYZ")
    g.link(coords, xyz.inputs["Vector"])
    normal = g.add("ShaderNodeSeparateXYZ")
    g.link(geometry.outputs["True Normal"], normal.inputs["Vector"])

    fine = noise(g, coords, 9.0, 10.0, 0.6)
    large = noise(g, coords, 1.2, 4.0, 0.5)
    streak_coords = g.add("ShaderNodeMapping")
    streak_coords.inputs["Scale"].default_value = (14.0, 14.0, 0.7)
    g.link(coords, streak_coords.inputs["Vector"])
    streaks = noise(g, streak_coords.outputs["Vector"], 1.0, 6.0, 0.55)

    # The panel images on the front (+Y facing), the side image on the ±X faces.
    panel_uv = planar(g, xyz.outputs["X"], xyz.outputs["Z"], -1.0 / PANEL_WIDTH, 0.5, 1.0 / PANEL_HEIGHT, -PANEL_MIN_Z / PANEL_HEIGHT)
    front = g.math("GREATER_THAN", normal.outputs["Y"], 0.7)
    glyph = g.math("MULTIPLY", image(g, glow, panel_uv), front)
    panel_relief = g.math("MULTIPLY", g.math("SUBTRACT", image(g, panel_height, panel_uv), 0.5), front)
    side_uv = planar(g, xyz.outputs["Y"], xyz.outputs["Z"], 1.0 / SIDE_DEPTH, 0.5, 1.0 / SIDE_HEIGHT, -SIDE_MIN_Z / SIDE_HEIGHT)
    side = g.math("GREATER_THAN", g.math("ABSOLUTE", normal.outputs["X"]), 0.8)
    side_relief = g.math("MULTIPLY", g.math("SUBTRACT", image(g, side_height, side_uv), 0.5), side)

    # Cavities (the object's own AO), worn edges (pointiness), lichen on upward faces and near the ground.
    occlusion = g.add("ShaderNodeAmbientOcclusion", only_local=True, samples=16)
    occlusion.inputs["Distance"].default_value = 0.2
    ao = occlusion.outputs["AO"]
    edges = map_range(g, geometry.outputs["Pointiness"], 0.5, 0.56)
    upward = map_range(g, normal.outputs["Z"], 0.4, 0.9)
    low = map_range(g, xyz.outputs["Z"], 0.9, 0.2)
    lichen = g.math("MINIMUM", g.math("MULTIPLY", g.math("MAXIMUM", upward, g.math("MULTIPLY", low, 0.8)),
                                      map_range(g, large, 0.45, 0.65)), 1.0)

    # Limestone's solution pits (a few millimetres, here and there), lichen rosettes (pale grey-green and a few
    # orange, a couple of centimetres across) and moss deep in the low cavities (the texture-quality pass).
    pit_distance, pit_color = voronoi(g, coords, 70.0)
    pits = g.math("MULTIPLY", g.math("SUBTRACT", 1.0, map_range(g, pit_distance, 0.06, 0.18)),
                  g.math("GREATER_THAN", separate(g, pit_color, "Red"), 0.82))
    pits = g.math("MULTIPLY", pits, map_range(g, large, 0.42, 0.62))      # in patches, not a regular perforation
    rosette_distance, rosette_color = voronoi(g, coords, 9.0)
    rosettes = g.math("MULTIPLY", g.math("SUBTRACT", 1.0, map_range(g, rosette_distance, 0.18, 0.32)),
                      g.math("GREATER_THAN", separate(g, rosette_color, "Green"), 0.55))
    rosettes = g.math("MULTIPLY", rosettes, g.math("ADD", 0.25, g.math("MULTIPLY", lichen, 0.75)))
    orange = g.math("GREATER_THAN", separate(g, rosette_color, "Blue"), 0.8)
    moss = g.math("MULTIPLY", g.math("MULTIPLY", map_range(g, ao, 0.75, 0.4), low), map_range(g, large, 0.35, 0.55))

    # Albedo: weathered limestone, stained and streaked, dirty in the cavities, worn pale on the edges, lichen, dark carving.
    ramp = g.add("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.055, 0.057, 0.052, 1.0)
    ramp.color_ramp.elements[1].color = (0.150, 0.148, 0.135, 1.0)
    g.link(fine, ramp.inputs["Factor"])
    color = ramp.outputs["Color"]
    color = multiply(g, color, g.math("SUBTRACT", 1.0, g.math("MULTIPLY", large, 0.45)))
    color = multiply(g, color, g.math("SUBTRACT", 1.0, g.math("MULTIPLY", map_range(g, streaks, 0.5, 0.75), 0.35)))
    color = multiply(g, color, g.math("ADD", 0.45, g.math("MULTIPLY", ao, 0.55)))
    color = multiply(g, color, g.math("SUBTRACT", 1.0, g.math("MULTIPLY", pits, 0.3)))
    color = mix(g, color, (0.045, 0.070, 0.035, 1.0), g.math("MULTIPLY", lichen, 0.75))
    color = mix(g, color, (0.160, 0.170, 0.130, 1.0), g.math("MULTIPLY", rosettes, g.math("SUBTRACT", 1.0, orange)))
    color = mix(g, color, (0.300, 0.150, 0.050, 1.0), g.math("MULTIPLY", rosettes, orange))
    color = mix(g, color, (0.030, 0.060, 0.020, 1.0), g.math("MULTIPLY", moss, 0.85))
    color = mix(g, color, (0.220, 0.210, 0.190, 1.0), g.math("MULTIPLY", edges, 0.6))
    color = mix(g, color, (0.020, 0.015, 0.012, 1.0), glyph)

    # ORM: AO darkened in the carving; rough stone, rougher with lichen, smoother on worn edges; no metal.
    orm = g.add("ShaderNodeCombineColor")
    g.link(g.math("MULTIPLY", ao, g.math("SUBTRACT", 1.0, g.math("MULTIPLY", glyph, 0.4))), orm.inputs["Red"])
    roughness = g.math("ADD", g.math("ADD", 0.70, g.math("MULTIPLY", fine, 0.2)), g.math("MULTIPLY", lichen, 0.1))
    g.link(g.math("MAXIMUM", g.math("SUBTRACT", roughness, g.math("MULTIPLY", edges, 0.25)), 0.3), orm.inputs["Green"])
    orm.inputs["Blue"].default_value = 0.0

    emissive = g.add("ShaderNodeCombineColor")
    for channel in ("Red", "Green", "Blue"):
        g.link(glyph, emissive.inputs[channel])

    # Normal: the panel and side relief plus 2 mm of grain, the pits and the lichen's crust, as bump on top of the
    # eroded geometry.
    height = g.math("ADD", g.math("MULTIPLY", g.math("ADD", panel_relief, side_relief), RELIEF_RANGE),
                    g.math("MULTIPLY", fine, 0.002))
    height = g.math("ADD", height, g.math("SUBTRACT", g.math("MULTIPLY", rosettes, 0.0006), g.math("MULTIPLY", pits, 0.001)))
    bump = g.add("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 1.0
    bump.inputs["Distance"].default_value = 1.0
    g.link(height, bump.inputs["Height"])
    bsdf = g.add("ShaderNodeBsdfPrincipled")
    g.link(bump.outputs["Normal"], bsdf.inputs["Normal"])

    emission = g.add("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = 1.0
    sockets = {
        "Albedo": color,
        "ORM": orm.outputs["Color"],
        "Emissive": emissive.outputs["Color"],
        "BSDF": bsdf.outputs["BSDF"],
        "Emission": emission.outputs["Emission"],
        "EmissionColor": emission.inputs["Color"],
    }
    return material, g, sockets


def noise(g, vector, scale, detail, roughness):
    node = g.add("ShaderNodeTexNoise")
    node.inputs["Scale"].default_value = scale
    node.inputs["Detail"].default_value = detail
    node.inputs["Roughness"].default_value = roughness
    g.link(vector, node.inputs["Vector"])
    return node.outputs["Factor"]


def voronoi(g, vector, scale):
    """Worley cells (F1, 3D) over `vector`: (the distance to the nearest point, its random colour)."""
    node = g.add("ShaderNodeTexVoronoi", voronoi_dimensions="3D", feature="F1")
    node.inputs["Scale"].default_value = scale
    g.link(vector, node.inputs["Vector"])
    return node.outputs["Distance"], node.outputs["Color"]


def separate(g, color, channel):
    node = g.add("ShaderNodeSeparateColor")
    g.link(color, node.inputs["Color"])
    return node.outputs[channel]


def map_range(g, value, from_min, from_max):
    node = g.add("ShaderNodeMapRange", clamp=True)
    node.inputs["From Min"].default_value = from_min
    node.inputs["From Max"].default_value = from_max
    g.link(value, node.inputs["Value"])
    return node.outputs["Result"]


def planar(g, u_value, v_value, u_scale, u_offset, v_scale, v_offset):
    """A UV vector (u_value × u_scale + u_offset, v_value × v_scale + v_offset) for an image lookup."""
    uv = g.add("ShaderNodeCombineXYZ")
    g.link(g.math("ADD", g.math("MULTIPLY", u_value, u_scale), u_offset), uv.inputs["X"])
    g.link(g.math("ADD", g.math("MULTIPLY", v_value, v_scale), v_offset), uv.inputs["Y"])
    return uv.outputs["Vector"]


def image(g, img, vector):
    node = g.add("ShaderNodeTexImage", image=img, extension="CLIP", interpolation="Linear")
    g.link(vector, node.inputs["Vector"])
    return node.outputs["Color"]


def multiply(g, color, factor):
    node = g.add("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
    node.inputs["Factor"].default_value = 1.0
    g.link(color, g.rgba(node, "A"))
    combine = g.add("ShaderNodeCombineColor")
    for channel in ("Red", "Green", "Blue"):
        g.link(factor, combine.inputs[channel])
    g.link(combine.outputs["Color"], g.rgba(node, "B"))
    return g.rgba(node, "Result")


def mix(g, color, other, factor):
    node = g.add("ShaderNodeMix", data_type="RGBA", blend_type="MIX")
    g.link(factor, node.inputs["Factor"])
    g.link(color, g.rgba(node, "A"))
    g.rgba(node, "B").default_value = other
    return g.rgba(node, "Result")
