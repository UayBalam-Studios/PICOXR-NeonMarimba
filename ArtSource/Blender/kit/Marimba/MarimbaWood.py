"""Marimba bars (GM-11b): one bar module and the hormiguillo wood atlas.

The bar is authored at BAR_LENGTH × BAR_WIDTH × BAR_THICKNESS, its top at z = 0, running from y = 0 (the player's end)
to y = BAR_LENGTH. A neon inlay sits flush in the top: a lengthwise strip and two cross strips, its faces masked
(vertex colour R = 1) so Unity's _NM_INLAY lights them in the bar's note colour with its glow. Unity fits the module to
every bar: the end zones (with the cross strips) and the side zones keep their size, the core stretches.

The atlas holds COLUMNS plank variants side by side (Unity offsets each bar's u into one of them); each column ends in a
dark lacquer pad the inlay faces map to."""

import math

import _marimba as kit
import nm_blender as nm

SEED = 4404
MAP_SIZE = 2048
COLUMNS = 8
TRIANGLE_BUDGET = 400

BAR_LENGTH = 0.30
BAR_WIDTH = 0.048
BAR_THICKNESS = 0.020         # = InstrumentConfig.BarThickness
FRONT_ZONE = 0.095            # rigid at the player's end: the front cross strip and the note label's wood (GM-28)
BACK_ZONE = 0.045             # rigid at the far end: the back cross strip
SIDE_ZONE = 0.0075            # rigid at each side
TOP_RADIUS = 0.0035
TOP_SEGMENTS = 3
STRIP_HALF = 0.0028           # the lengthwise strip, either side of the center line
STRIP_START = 0.092           # the lengthwise strip starts after the label (InstrumentConfig.LabelFrontInset 0.064)
CROSS = (0.030, 0.036)        # a cross strip's start and end, from each end
CROSS_HALF = BAR_WIDTH * 0.5 - SIDE_ZONE
END_CHAMFER = (0.0015, 0.92)  # length and profile scale of the chamfer at each end

# Atlas layout (fractions of the image).
COLUMN_MARGIN = 0.05          # of a column's width, each side
WOOD_V = (0.012, 0.940)
CAP_V = (0.943, 0.951)
PAD_V = 0.972                 # the inlay faces' v (the pad spans 0.955 – 1)


def build(ctx):
    nm.reset_scene(SEED)
    images = kit.bake_sheet(ctx, "Wood", MAP_SIZE, wood_graph, ("Albedo", "ORM", "Normal"))

    bar = build_bar()
    obj, triangles = kit.export_module(ctx, bar)
    if triangles > TRIANGLE_BUDGET:
        raise RuntimeError(f"{ctx.asset}: bar has {triangles} triangles > budget {TRIANGLE_BUDGET}")

    kit.write_kit_json(ctx, "Wood", [kit.module_entry(
        ctx, "Bar", triangles, axis="Y", sign=1, length=BAR_LENGTH, start=FRONT_ZONE, end=BACK_ZONE,
        width=BAR_WIDTH, side=SIDE_ZONE, thickness=BAR_THICKNESS, columns=COLUMNS)])
    if ctx.render:
        kit.render_modules(ctx, [obj], images)
    print(f"[MarimbaWood] bar {triangles} triangles")


# ---------------------------------------------------------------- bar

def build_bar():
    m = kit.Module("Bar")
    splits = (-CROSS_HALF, -STRIP_HALF, STRIP_HALF, CROSS_HALF)
    profile = kit.rounded_rect(BAR_WIDTH, BAR_THICKNESS, TOP_RADIUS, TOP_SEGMENTS, bottom=-BAR_THICKNESS, splits=splits)
    length = BAR_LENGTH
    chamfer, scale = END_CHAMFER
    stations = [(0.0, scale), (chamfer, 1.0), (CROSS[0], 1.0), (CROSS[1], 1.0), (STRIP_START, 1.0),
                (length - CROSS[1], 1.0), (length - CROSS[0], 1.0), (length - chamfer, 1.0), (length, scale)]
    cross_segments = (2, 5)
    strip_segment = 4
    top = top_edges(profile)

    def mask(seg, edge):
        if edge not in top:
            return 0.0
        a0, a1 = profile[edge][0], profile[(edge + 1) % len(profile)][0]
        mid = (a0 + a1) * 0.5
        if seg in cross_segments and abs(mid) < CROSS_HALF:
            return 1.0
        if seg == strip_segment and abs(mid) < STRIP_HALF:
            return 1.0
        return 0.0

    def uv(t, a, b, seg, edge):
        u = u_of(a)
        if seg >= 0 and mask(seg, edge) > 0.0:
            return u, PAD_V
        if seg < 0:   # end caps
            return u, CAP_V[0] + (b + BAR_THICKNESS) / BAR_THICKNESS * (CAP_V[1] - CAP_V[0])
        return u, WOOD_V[0] + t / length * (WOOD_V[1] - WOOD_V[0])

    caps = kit.Band(0.0, 1.0)
    m.loft("Y", profile, stations, kit.Band(0.0, 1.0), mask=mask, pivot=(0.0, -BAR_THICKNESS * 0.5),
           caps=(caps, caps), uv=uv)
    return m


def top_edges(profile):
    """Indices of the profile edges lying on the top face (z = 0)."""
    n = len(profile)
    return {e for e in range(n) if abs(profile[e][1]) < 1e-9 and abs(profile[(e + 1) % n][1]) < 1e-9}


def u_of(x):
    """Column 0's u for an x across the bar (Unity adds column × 1 / COLUMNS per bar)."""
    width = 1.0 / COLUMNS
    return width * (COLUMN_MARGIN + (x + BAR_WIDTH * 0.5) / BAR_WIDTH * (1.0 - 2.0 * COLUMN_MARGIN))


# ---------------------------------------------------------------- atlas

def wood_graph(g, uv):
    """Hormiguillo: warm reddish-brown wood with tight wavy grain along the bar, darker figure, ray flecks and a satin
    lacquer; each column a different plank. The pad at the top of each column is dark lacquer."""
    xyz = g.add("ShaderNodeSeparateXYZ")
    g.link(uv, xyz.inputs["Vector"])
    column = g.math("FLOOR", g.math("MULTIPLY", xyz.outputs["X"], COLUMNS))
    local = g.math("SUBTRACT", g.math("MULTIPLY", xyz.outputs["X"], COLUMNS), column)
    seed = g.math("MULTIPLY", column, 7.31)
    # Meters on the plank: across ≈ the bar's width, along ≈ its length.
    across = g.math("ADD", g.math("MULTIPLY", local, BAR_WIDTH), seed)
    along = g.math("MULTIPLY", xyz.outputs["Y"], BAR_LENGTH * 1.25)
    coords = kit.vector(g, across, along, g.math("MULTIPLY", seed, 0.37))

    # Long, nearly straight grain lines; broad darker streaks (figure) running with them; sparse pale ray flecks.
    grain = g.add("ShaderNodeTexWave", wave_type="BANDS", bands_direction="X", wave_profile="SAW")
    grain.inputs["Scale"].default_value = 70.0
    grain.inputs["Distortion"].default_value = 2.2
    grain.inputs["Detail"].default_value = 2.0
    grain.inputs["Detail Scale"].default_value = 0.8
    grain.inputs["Detail Roughness"].default_value = 0.5
    g.link(coords, grain.inputs["Vector"])
    stretched = g.add("ShaderNodeMapping")
    stretched.inputs["Scale"].default_value = (45.0, 0.9, 45.0)
    g.link(coords, stretched.inputs["Vector"])
    figure = kit.map_range(g, kit.noise(g, stretched.outputs["Vector"], 1.3, 4.0, 0.5), 0.3, 0.75)
    flecks_coords = g.add("ShaderNodeMapping")
    flecks_coords.inputs["Scale"].default_value = (700.0, 25.0, 700.0)
    g.link(coords, flecks_coords.inputs["Vector"])
    flecks = kit.map_range(g, kit.noise(g, flecks_coords.outputs["Vector"], 1.0, 2.0, 0.5), 0.70, 0.78)
    plank_tone = kit.map_range(g, kit.noise(g, kit.vector(g, seed, 0.0), 1.7, 1.0, 0.5), 0.25, 0.75, 0.72, 1.18)

    ramp = g.add("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.105, 0.032, 0.014, 1.0)
    ramp.color_ramp.elements[1].color = (0.300, 0.105, 0.045, 1.0)
    dark_lines = kit.map_range(g, grain.outputs["Factor"], 0.55, 0.95)
    tone = g.math("SUBTRACT", 1.0, g.math("ADD", g.math("MULTIPLY", dark_lines, 0.35), g.math("MULTIPLY", figure, 0.45)))
    g.link(tone, ramp.inputs["Factor"])
    wood = ramp.outputs["Color"]
    wood = kit.blend(g, wood, (0.40, 0.18, 0.085), g.math("MULTIPLY", flecks, 0.4))
    wood = kit.scale_colour(g, wood, plank_tone)

    pad = g.math("GREATER_THAN", xyz.outputs["Y"], 0.955)
    albedo = kit.blend(g, wood, (0.012, 0.012, 0.016), pad)
    roughness = kit.select(g, pad, g.math("ADD", 0.42, g.math("MULTIPLY", figure, 0.16)), 0.22)
    occlusion = kit.select(g, pad, g.math("SUBTRACT", 1.0, g.math("MULTIPLY", g.math("SUBTRACT", 1.0, dark_lines), 0.12)), 1.0)
    height = g.math("MULTIPLY", g.math("SUBTRACT", 1.0, pad),
                    g.math("ADD", g.math("MULTIPLY", dark_lines, 0.0008), g.math("MULTIPLY", flecks, 0.0004)))
    return {"Albedo": albedo, "ORM": kit.orm(g, occlusion, roughness, 0.0), "Height": height}
