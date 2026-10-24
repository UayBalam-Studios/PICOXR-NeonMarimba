"""Marimba lights (GM-11b): the Chiapas marquetry frieze along the back board, the mandala emblem at its center, the
small display and the status LEDs at its ends, and the LED strip along the front fascia, on one 1024² set.

Every module is masked (vertex colour R = 1); Unity's _NM_INLAY lights each one through its reactive table row:
frieze lowmid, emblem mid, LED strip low, status LEDs rms, display presence (PRD Phase 9). The emissive map carries
the pattern (the frieze in the six band colours, the rest white) and the row tints it. The frieze and LED strip tile
in u along their length; Unity stretches them along x only."""

import math

import _marimba as kit
import nm_blender as nm

SEED = 6606
MAP_SIZE = 1024

FRIEZE = kit.Band(0.00, 0.25, 0.36)              # six diamonds per tile, one per band colour
LED = kit.Band(0.25, 0.30, 0.10)                 # an LED every 2 cm
EMBLEM = kit.Band(0.30, 0.80, 0.0, 0.0, 0.5)
DISPLAY = kit.Band(0.30, 0.55, 0.0, 0.5, 1.0)
STATUS = kit.Band(0.55, 0.65, 0.0, 0.5, 1.0)
BEZEL = kit.Band(0.66, 0.70, 0.0, 0.5, 1.0)      # plain dark metal for the sides
DIAMONDS = 6

SPAN = 0.72
# On the back board's front (y = 0 is its face; z = 0 the accidentals' top; MarimbaHardware.back_board).
FRIEZE_Z = (0.028, 0.082)
EMBLEM_RADIUS = 0.065
EMBLEM_Z = 0.055
DISPLAY_SIZE = (0.16, 0.06)
STATUS_SIZE = (0.16, 0.024)
# On the front fascia's slope (MarimbaHardware.front_fascia).
SLOPE = ((-0.010, -0.024), (-0.030, -0.040))
LED_HALF = 0.004

# The six band colours (linear; the demo's AR_Sap_* emission): low, lowmid, mid, presence, brilliance, click.
BAND_COLOURS = ((1.0, 0.0273, 0.3095), (1.0, 0.1946, 0.0232), (0.3813, 1.0, 0.0), (0.0409, 0.9131, 0.7454),
                (0.0742, 0.2016, 1.0), (0.4342, 0.107, 1.0))
BUDGET = 120


def build(ctx):
    nm.reset_scene(SEED)
    images = kit.bake_sheet(ctx, "Emissive", MAP_SIZE, emissive_graph, ("Albedo", "ORM", "Emissive", "Normal"))

    entries, objects = [], []
    for name, builder, stretch in (
            ("FriezeSpan", frieze_span, dict(axis="X", sign=1, length=SPAN, tile=FRIEZE.tile)),
            ("LedStrip", led_strip, dict(axis="X", sign=1, length=SPAN, tile=LED.tile)),
            ("Emblem", emblem, dict(radius=EMBLEM_RADIUS, height=EMBLEM_Z)),
            ("Display", lambda: panel("Display", DISPLAY_SIZE, DISPLAY), dict(width=DISPLAY_SIZE[0])),
            ("StatusLeds", lambda: panel("StatusLeds", STATUS_SIZE, STATUS), dict(width=STATUS_SIZE[0]))):
        module = builder()
        obj, triangles = kit.export_module(ctx, module)
        if triangles > BUDGET:
            raise RuntimeError(f"{ctx.asset}: {name} has {triangles} triangles > budget {BUDGET}")
        entries.append(kit.module_entry(ctx, name, triangles, **stretch))
        objects.append(obj)
        print(f"[MarimbaEmissive] {name}: {triangles} triangles")

    kit.write_kit_json(ctx, "Emissive", entries)
    if ctx.render:
        kit.render_modules(ctx, objects, images, glow=(1.0, 1.0, 1.0))


# ---------------------------------------------------------------- modules

def frieze_span():
    m = kit.Module("FriezeSpan")
    profile = [(-0.0012, FRIEZE_Z[0]), (-0.0012, FRIEZE_Z[1])]
    m.loft("X", profile, [(0.0, 1.0), (SPAN, 1.0)], FRIEZE, mask=1.0, closed=False, facing=kit.point("X", 0.0, -1.0, 0.0))
    return m


def led_strip():
    m = kit.Module("LedStrip")
    (y0, z0), (y1, z1) = SLOPE
    length = math.hypot(y1 - y0, z1 - z0)
    dy, dz = (y1 - y0) / length, (z1 - z0) / length
    ny, nz = dz, -dy                       # the slope's normal, up and toward the player
    if nz < 0.0:
        ny, nz = -ny, -nz
    cy, cz = (y0 + y1) * 0.5 + ny * 0.0008, (z0 + z1) * 0.5 + nz * 0.0008
    profile = [(cy - dy * LED_HALF, cz - dz * LED_HALF), (cy + dy * LED_HALF, cz + dz * LED_HALF)]
    m.loft("X", profile, [(0.0, 1.0), (SPAN, 1.0)], LED, mask=1.0, closed=False, facing=kit.point("X", 0.0, ny, nz))
    return m


def emblem():
    """A disc standing proud of the board's front at its center; the mandala on its face, a dark rim around it."""
    m = kit.Module("Emblem")
    profile = [(a, EMBLEM_Z + b) for a, b in kit.circle(EMBLEM_RADIUS, 24)]
    m.loft("Y", profile, [(-0.006, 1.0), (-0.0005, 1.0)], BEZEL, pivot=(0.0, EMBLEM_Z), caps=(EMBLEM, None), cap_mask=1.0)
    return m


def panel(name, size, band):
    """A thin panel on the board's front, centered on x = 0 at EMBLEM_Z, its face showing `band`."""
    m = kit.Module(name)
    w, h = size[0] * 0.5, size[1] * 0.5
    m.loft("Y", kit.rect(-w, w, EMBLEM_Z - h, EMBLEM_Z + h), [(-0.004, 1.0), (-0.0005, 1.0)], BEZEL,
           pivot=(0.0, EMBLEM_Z), caps=(band, None), cap_mask=1.0)
    return m


# ---------------------------------------------------------------- emissive set

def emissive_graph(g, uv):
    xyz = g.add("ShaderNodeSeparateXYZ")
    g.link(uv, xyz.inputs["Vector"])
    u, v = xyz.outputs["X"], xyz.outputs["Y"]
    in_frieze = kit.inside(g, v, FRIEZE.v0, FRIEZE.v1)
    in_led = kit.inside(g, v, LED.v0, LED.v1)
    in_right = g.math("GREATER_THAN", u, 0.5)
    in_emblem = g.math("MULTIPLY", kit.inside(g, v, EMBLEM.v0, EMBLEM.v1), g.math("SUBTRACT", 1.0, in_right))
    in_display = g.math("MULTIPLY", kit.inside(g, v, DISPLAY.v0, DISPLAY.v1), in_right)
    in_status = g.math("MULTIPLY", kit.inside(g, v, STATUS.v0, STATUS.v1), in_right)

    # Frieze: a row of diamonds (outline, inner diamond, center dot) between zigzag borders, each diamond in its band
    # colour; pale wood inlay on dark wood where the motif is.
    fx = g.math("MULTIPLY", u, DIAMONDS)
    cell = g.math("FRACT", fx)
    index = g.math("FLOOR", fx)
    fy = kit.map_range(g, v, FRIEZE.v0, FRIEZE.v1)
    dx = g.math("ABSOLUTE", g.math("SUBTRACT", cell, 0.5))
    dy = g.math("ABSOLUTE", g.math("SUBTRACT", fy, 0.5))
    diamond = g.math("ADD", g.math("DIVIDE", dx, 0.46), g.math("DIVIDE", dy, 0.30))
    line = 0.07
    outline = g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", diamond, 1.0)), line)
    inner = g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", diamond, 0.55)), line)
    dot = g.math("LESS_THAN", diamond, 0.16)
    zig_phase = g.math("ABSOLUTE", g.math("SUBTRACT", g.math("FRACT", g.math("MULTIPLY", u, DIAMONDS * 2)), 0.5))
    zig_low = g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", fy, g.math("ADD", 0.04, g.math("MULTIPLY", zig_phase, 0.12)))), 0.022)
    zig_high = g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", fy, g.math("SUBTRACT", 0.96, g.math("MULTIPLY", zig_phase, 0.12)))), 0.022)
    motif = g.math("MINIMUM", g.math("ADD", g.math("ADD", outline, inner), g.math("ADD", dot, g.math("ADD", zig_low, zig_high))), 1.0)
    ramp = g.add("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    ramp.color_ramp.elements[0].color = (*BAND_COLOURS[0], 1.0)
    ramp.color_ramp.elements[1].position = 1.0 / 6.0
    ramp.color_ramp.elements[1].color = (*BAND_COLOURS[1], 1.0)
    for i in range(2, 6):
        element = ramp.color_ramp.elements.new(i / 6.0)
        element.color = (*BAND_COLOURS[i], 1.0)
    g.link(g.math("ADD", g.math("DIVIDE", g.math("MODULO", index, 6.0), 6.0), 1.0 / 12.0), ramp.inputs["Factor"])
    borders = g.math("ADD", zig_low, zig_high)
    frieze_glow = kit.blend(g, kit.scale_colour(g, ramp.outputs["Color"], g.math("SUBTRACT", motif, g.math("MINIMUM", borders, 1.0))),
                            (1.0, 1.0, 1.0), g.math("MINIMUM", borders, 1.0))
    grain = kit.noise(g, kit.vector(g, g.math("MULTIPLY", u, 3.0), g.math("MULTIPLY", v, 40.0)), 6.0, 4.0, 0.5)
    frieze_albedo = kit.blend(g, kit.blend(g, kit.colour(g, (0.045, 0.020, 0.012)), (0.08, 0.035, 0.02), grain),
                              (0.50, 0.38, 0.24), motif)

    # LED strip: a lit channel with an LED every 2 cm.
    led_y = kit.map_range(g, v, LED.v0, LED.v1)
    led_dot = g.math("LESS_THAN", g.math("ADD", g.math("POWER", g.math("SUBTRACT", g.math("FRACT", g.math("MULTIPLY", u, 5.0)), 0.5), 2.0),
                                         g.math("POWER", g.math("SUBTRACT", led_y, 0.5), 2.0)), 0.06)
    led_glow = g.math("ADD", g.math("MULTIPLY", led_dot, 0.85), 0.15)

    # Emblem: a mandala of rings, sixteen petals and an eight-point star, on a dark disc with a lighter rim.
    ex = g.math("SUBTRACT", g.math("DIVIDE", u, 0.5), 0.5)
    ey = g.math("SUBTRACT", kit.map_range(g, v, EMBLEM.v0, EMBLEM.v1), 0.5)
    r = g.math("SQRT", g.math("ADD", g.math("POWER", ex, 2.0), g.math("POWER", ey, 2.0)))
    theta = g.math("ARCTAN2", ey, ex)
    rings = g.math("ADD", g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", r, 0.43)), 0.012),
                   g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", r, 0.20)), 0.010))
    petal_r = g.math("ADD", 0.27, g.math("MULTIPLY", g.math("ABSOLUTE", g.math("COSINE", g.math("MULTIPLY", theta, 8.0))), 0.12))
    petals = g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", r, petal_r)), 0.012)
    star_r = g.math("ADD", 0.07, g.math("MULTIPLY", g.math("POWER", g.math("ABSOLUTE", g.math("COSINE", g.math("MULTIPLY", theta, 4.0))), 6.0), 0.11))
    star = g.math("LESS_THAN", r, star_r)
    emblem_glow = g.math("MULTIPLY", g.math("MINIMUM", g.math("ADD", g.math("ADD", rings, petals), star), 1.0),
                         g.math("LESS_THAN", r, 0.46))
    rim = g.math("GREATER_THAN", r, 0.46)
    emblem_albedo = kit.blend(g, kit.colour(g, (0.012, 0.012, 0.016)), (0.25, 0.26, 0.28), rim)

    # Display: a framed screen with a spectrum (twelve bars) and a waveform.
    dxl = g.math("DIVIDE", g.math("SUBTRACT", u, 0.5), 0.5)
    dyl = kit.map_range(g, v, DISPLAY.v0, DISPLAY.v1)
    frame = g.math("MAXIMUM", g.math("LESS_THAN", g.math("MINIMUM", dxl, g.math("SUBTRACT", 1.0, dxl)), 0.02),
                   g.math("LESS_THAN", g.math("MINIMUM", dyl, g.math("SUBTRACT", 1.0, dyl)), 0.04))
    bar_cell = g.math("FRACT", g.math("MULTIPLY", dxl, 12.0))
    bar_index = g.math("FLOOR", g.math("MULTIPLY", dxl, 12.0))
    bar_noise = kit.map_range(g, kit.noise(g, kit.vector(g, g.math("MULTIPLY", bar_index, 0.83), 0.4), 1.0, 1.0, 0.5), 0.3, 0.7)
    bar_height = g.math("ADD", 0.18, g.math("MULTIPLY", bar_noise, 0.42))
    bars = g.math("MULTIPLY", g.math("MULTIPLY", g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", bar_cell, 0.5)), 0.32),
                                     g.math("LESS_THAN", dyl, bar_height)), g.math("GREATER_THAN", dyl, 0.10))
    wave = g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", dyl, g.math("ADD", 0.78, g.math("MULTIPLY", g.math("SINE", g.math("MULTIPLY", dxl, 31.4)), 0.1)))), 0.025)
    display_glow = g.math("MINIMUM", g.math("ADD", g.math("ADD", frame, g.math("MULTIPLY", bars, 0.7)), wave), 1.0)

    # Status LEDs: eight round lamps.
    sxl = g.math("FRACT", g.math("MULTIPLY", dxl, 8.0))
    syl = kit.map_range(g, v, STATUS.v0, STATUS.v1)
    lamps = g.math("LESS_THAN", g.math("ADD", g.math("POWER", g.math("SUBTRACT", sxl, 0.5), 2.0),
                                       g.math("POWER", g.math("MULTIPLY", g.math("SUBTRACT", syl, 0.5), 0.8), 2.0)), 0.07)

    glow = kit.colour(g, (0.0, 0.0, 0.0))
    glow = kit.blend(g, glow, frieze_glow, in_frieze)
    glow = kit.blend(g, glow, kit.grey(g, led_glow), in_led)
    glow = kit.blend(g, glow, kit.grey(g, emblem_glow), in_emblem)
    glow = kit.blend(g, glow, kit.grey(g, display_glow), in_display)
    glow = kit.blend(g, glow, kit.grey(g, lamps), in_status)

    dark = kit.colour(g, (0.014, 0.015, 0.018))
    albedo = kit.blend(g, dark, frieze_albedo, in_frieze)
    albedo = kit.blend(g, albedo, emblem_albedo, in_emblem)
    albedo = kit.blend(g, albedo, (0.006, 0.007, 0.009), g.math("ADD", in_display, in_status))
    roughness = kit.select(g, in_frieze, 0.30, 0.42)
    metallic = kit.select(g, g.math("MULTIPLY", in_emblem, rim), 0.0, 0.9)
    height = g.math("MULTIPLY", g.math("ADD", g.math("MULTIPLY", motif, in_frieze), g.math("MULTIPLY", emblem_glow, in_emblem)), 0.0006)
    return {"Albedo": albedo, "ORM": kit.orm(g, 1.0, roughness, metallic), "Emissive": glow, "Height": height}
