"""Maya numeral stela (GM-20): a carved concrete slab on a plinth, with a recessed panel of dots-and-bars numerals whose
carving glows (channel onset in Unity). Low-poly game mesh (≤ 2k triangles) with the detail baked into albedo, normal,
ORM and an emissive glyph mask. Pivot at the base center; the panel faces Blender +Y (Unity +Z, toward the deck)."""

import math

import bmesh
import bpy
from mathutils import Vector

import nm_blender as nm

SEED = 2007
TRIANGLE_BUDGET = 2000

# Shape (m).
PLINTH = ((0.0, 0.0, 0.125), (1.40, 0.62, 0.25))
BODY = ((0.0, 0.0, 1.625), (1.10, 0.38, 2.75))
CAP = ((0.0, 0.0, 3.06), (1.22, 0.48, 0.12))
BEVEL = 0.012
PANEL_INSET = 0.12
PANEL_DEPTH = 0.025

# The glyph panel in object space: the recessed face of the body's front.
PANEL_MIN_X = -BODY[1][0] / 2 + PANEL_INSET
PANEL_WIDTH = BODY[1][0] - 2 * PANEL_INSET
PANEL_MIN_Z = BODY[0][2] - BODY[1][2] / 2 + PANEL_INSET
PANEL_HEIGHT = BODY[1][2] - 2 * PANEL_INSET
FRONT_Y = BODY[1][1] / 2

# Numerals: 2 columns × 5 rows; each 1–19 as bars (5) stacked under dots (1), Maya style.
COLUMNS = 2
ROWS = 5
BAR_HALF = (0.14, 0.022)
BAR_STEP = 0.07
DOT_RADIUS = 0.032
DOT_STEP = 0.085
FRAME_INSET = 0.025
FRAME_WIDTH = 0.014

GLYPH_PIXELS = (352, 1024)
SIZES = {"Albedo": 1024, "Normal": 1024, "ORM": 512, "Emissive": 512}


def build(ctx):
    nm.reset_scene(SEED)
    stela = build_mesh(ctx.asset)
    nm.unwrap(stela)
    triangles = nm.triangle_count(stela)
    if triangles > TRIANGLE_BUDGET:
        raise RuntimeError(f"{ctx.asset}: {triangles} triangles > budget {TRIANGLE_BUDGET}")

    glyphs = glyph_image(ctx)
    material, graph, sockets = bake_material(ctx.asset, glyphs)
    stela.data.materials.append(material)
    target = graph.target(None)

    maps = {}
    for suffix in ("Albedo", "ORM", "Emissive", "Normal"):
        image = nm.new_image(f"{ctx.asset}_{suffix}", SIZES[suffix], SIZES[suffix], data=suffix != "Albedo")
        target.image = image
        graph.nodes.active = target
        if suffix == "Normal":
            graph.link(sockets["BSDF"], graph.output.inputs["Surface"])
            nm.bake(stela, "NORMAL")
        else:
            graph.link(sockets[suffix], sockets["EmissionColor"])
            graph.link(sockets["Emission"], graph.output.inputs["Surface"])
            nm.bake(stela, "EMIT")
        nm.save_png(ctx, image, suffix)
        maps[suffix] = image

    if ctx.render:
        stela.data.materials[0] = nm.preview_material(f"{ctx.asset}_Preview", maps["Albedo"], maps["Normal"], maps["ORM"],
                                                      maps["Emissive"], (1.0, 0.45, 0.063, 1.0), 4.0)
        nm.render_review(ctx, stela)

    stela.data.materials.clear()
    nm.export_fbx(ctx, stela)
    print(f"[MayaStela] {triangles} triangles")


def build_mesh(name):
    bm = bmesh.new()
    for center, size in (PLINTH, BODY, CAP):
        verts = nm.box(bm, center, size)
        edges = list({e for v in verts for e in v.link_edges})
        bmesh.ops.bevel(bm, geom=edges, offset=BEVEL, segments=1, affect="EDGES", clamp_overlap=True)

    # The recessed panel: the body's largest front-facing (+Y) face, inset and pushed in.
    bm.normal_update()
    front = max((f for f in bm.faces if f.normal.y > 0.99 and abs(f.calc_center_median().y - FRONT_Y) < 1e-3),
                key=lambda f: f.calc_area())
    bmesh.ops.inset_individual(bm, faces=[front], thickness=PANEL_INSET - BEVEL, depth=-PANEL_DEPTH, use_even_offset=True)
    return nm.object_from_bmesh(name, bm)


# ---------------------------------------------------------------- glyphs

def numeral_shapes(value, cx, cy):
    """Rounded bars (5 each) from the bottom, dots (1 each) above them, centered in a cell at (cx, cy)."""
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


def signed_distance(shape, x, y):
    kind, cx, cy = shape
    if kind == "dot":
        return math.hypot(x - cx, y - cy) - DOT_RADIUS
    r = BAR_HALF[1]
    qx = max(abs(x - cx) - (BAR_HALF[0] - r), 0.0)
    qy = max(abs(y - cy) - (BAR_HALF[1] - r), 0.0)
    return math.hypot(qx, qy) - r


def glyph_image(ctx):
    """The panel's glyph mask (1 = carved and glowing), in panel meters: numerals and a frame, antialiased."""
    values = [ctx.rng.randint(1, 19) for _ in range(COLUMNS * ROWS)]
    cell_w = PANEL_WIDTH / COLUMNS
    cell_h = PANEL_HEIGHT / ROWS
    cells = {}
    for i, value in enumerate(values):
        col, row = i % COLUMNS, i // COLUMNS
        cells[(col, row)] = numeral_shapes(value, (col + 0.5) * cell_w, (row + 0.5) * cell_h)

    width, height = GLYPH_PIXELS
    px = PANEL_WIDTH / width
    half_w = PANEL_WIDTH / 2 - FRAME_INSET
    half_h = PANEL_HEIGHT / 2 - FRAME_INSET

    def value_at(ix, iy):
        x = (ix + 0.5) * px
        y = (iy + 0.5) * (PANEL_HEIGHT / height)
        # The frame: a thin outline FRAME_INSET inside the panel edge.
        dx = abs(x - PANEL_WIDTH / 2) - half_w
        dy = abs(y - PANEL_HEIGHT / 2) - half_h
        outside = math.hypot(max(dx, 0.0), max(dy, 0.0)) + min(max(dx, dy), 0.0)
        d = abs(outside) - FRAME_WIDTH / 2
        cell = (min(int(x / cell_w), COLUMNS - 1), min(int(y / cell_h), ROWS - 1))
        for shape in cells[cell]:
            d = min(d, signed_distance(shape, x, y))
        return min(max(0.5 - d / px, 0.0), 1.0)

    image = nm.new_image(f"{ctx.asset}_GlyphMask", width, height, data=True)
    nm.fill_image(image, value_at)
    return image


# ---------------------------------------------------------------- bake material

def bake_material(name, glyphs):
    """One node graph with every map as a socket: Albedo, ORM and Emissive are routed through an Emission shader for
    EMIT bakes; the BSDF (with the carved bump) is used for the NORMAL bake. Colours are linear."""
    material = bpy.data.materials.new(f"{name}_Bake")
    g = nm.NodeGraph(material)
    coords = g.add("ShaderNodeTexCoord").outputs["Object"]

    fine = g.add("ShaderNodeTexNoise")
    fine.inputs["Scale"].default_value = 6.0
    fine.inputs["Detail"].default_value = 8.0
    fine.inputs["Roughness"].default_value = 0.55
    g.link(coords, fine.inputs["Vector"])
    large = g.add("ShaderNodeTexNoise")
    large.inputs["Scale"].default_value = 0.8
    large.inputs["Detail"].default_value = 3.0
    g.link(coords, large.inputs["Vector"])

    # The glyph mask, mapped from object x/z onto the panel as seen from the front (+Y, so u runs along −x); only on
    # the front (object y > the panel's face − 1 cm).
    mapping = g.add("ShaderNodeMapping")
    mapping.inputs["Location"].default_value = ((PANEL_MIN_X + PANEL_WIDTH) / PANEL_WIDTH, -PANEL_MIN_Z / PANEL_HEIGHT, 0.0)
    mapping.inputs["Scale"].default_value = (-1.0 / PANEL_WIDTH, 1.0 / PANEL_HEIGHT, 1.0)
    swizzle = g.add("ShaderNodeSeparateXYZ")
    g.link(coords, swizzle.inputs["Vector"])
    panel_uv = g.add("ShaderNodeCombineXYZ")
    g.link(swizzle.outputs["X"], panel_uv.inputs["X"])
    g.link(swizzle.outputs["Z"], panel_uv.inputs["Y"])
    g.link(panel_uv.outputs["Vector"], mapping.inputs["Vector"])
    glyph_tex = g.add("ShaderNodeTexImage", image=glyphs, extension="CLIP", interpolation="Linear")
    g.link(mapping.outputs["Vector"], glyph_tex.inputs["Vector"])
    front = g.math("GREATER_THAN", swizzle.outputs["Y"], FRONT_Y - PANEL_DEPTH - 0.01)
    glyph = g.math("MULTIPLY", glyph_tex.outputs["Color"], front)

    # Albedo: weathered concrete, darker in the carving.
    ramp = g.add("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.030, 0.034, 0.032, 1.0)
    ramp.color_ramp.elements[1].color = (0.105, 0.110, 0.100, 1.0)
    g.link(fine.outputs["Factor"], ramp.inputs["Factor"])
    stain = g.add("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
    g.link(g.math("MULTIPLY", large.outputs["Factor"], 0.6), stain.inputs["Factor"])
    g.link(ramp.outputs["Color"], g.rgba(stain, "A"))
    g.rgba(stain, "B").default_value = (0.55, 0.58, 0.52, 1.0)
    carve = g.add("ShaderNodeMix", data_type="RGBA", blend_type="MIX")
    g.link(glyph, carve.inputs["Factor"])
    g.link(g.rgba(stain, "Result"), g.rgba(carve, "A"))
    g.rgba(carve, "B").default_value = (0.020, 0.012, 0.008, 1.0)

    # ORM: carved cavities occlude; rough concrete, smoother in the carving; no metal.
    orm = g.add("ShaderNodeCombineColor")
    g.link(g.math("SUBTRACT", 1.0, g.math("MULTIPLY", glyph, 0.45)), orm.inputs["Red"])
    roughness = g.math("ADD", 0.74, g.math("MULTIPLY", fine.outputs["Factor"], 0.18))
    g.link(g.math("SUBTRACT", roughness, g.math("MULTIPLY", glyph, 0.3)), orm.inputs["Green"])
    orm.inputs["Blue"].default_value = 0.0

    # Emissive mask: the carving.
    emissive = g.add("ShaderNodeCombineColor")
    for channel in ("Red", "Green", "Blue"):
        g.link(glyph, emissive.inputs[channel])

    # Normal: 8 mm deep carving plus 2 mm of surface grain, through a bump on the BSDF.
    height = g.math("SUBTRACT", g.math("MULTIPLY", fine.outputs["Factor"], 0.002), g.math("MULTIPLY", glyph, 0.008))
    bump = g.add("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 1.0
    bump.inputs["Distance"].default_value = 1.0
    g.link(height, bump.inputs["Height"])
    bsdf = g.add("ShaderNodeBsdfPrincipled")
    g.link(bump.outputs["Normal"], bsdf.inputs["Normal"])

    emission = g.add("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = 1.0
    sockets = {
        "Albedo": g.rgba(carve, "Result"),
        "ORM": orm.outputs["Color"],
        "Emissive": emissive.outputs["Color"],
        "BSDF": bsdf.outputs["BSDF"],
        "Emission": emission.outputs["Emission"],
        "EmissionColor": emission.inputs["Color"],
    }
    return material, g, sockets
