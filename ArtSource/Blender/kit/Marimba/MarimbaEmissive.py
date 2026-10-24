"""Marimba lights (GM-11b): the Chiapas brocade frieze along the back board, the brocade emblem at its center, the
small display and the status LEDs at its ends, and the LED strip along the front fascia, on one 1024² set.

Every module is masked (vertex colour R = 1); Unity's _NM_INLAY lights each one through its reactive table row:
frieze lowmid, emblem mid, LED strip low, status LEDs rms, display presence (PRD Phase 9). The emissive map carries
the pattern and the row tints it: the frieze, emblem and display are brocade in the weavers' colours (their rows are
white); the status LEDs (SAT seeds) and the LED strip's rhombi are white, for their rows' teal and orange (_brocade.py).
The frieze and LED strip tile in u along their length; Unity stretches them along x only."""

import math

import _brocade as brocade
import _marimba as kit
import nm_blender as nm

SEED = 6606
MAP_SIZE = 1024

FRIEZE = kit.Band(0.00, 0.25, 0.19)              # one brocade tile (_brocade.TILE_MM) per 0.19 m
LED = kit.Band(0.25, 0.30, 0.10)                 # an LED every 2 cm
EMBLEM = kit.Band(0.30, 0.80, 0.0, 0.0, 0.5)
DISPLAY = kit.Band(0.30, 0.55, 0.0, 0.5, 1.0)
STATUS = kit.Band(0.55, 0.65, 0.0, 0.5, 1.0)
BEZEL = kit.Band(0.66, 0.70, 0.0, 0.5, 1.0)      # plain dark metal for the sides

SPAN = 0.72
# On the back board's front (y = 0 is its face; z = 0 the accidentals' top; MarimbaHardware.back_board), high enough
# that the emblem's bottom clears the accidentals in front of it.
FRIEZE_Z = (0.053, 0.107)
EMBLEM_RADIUS = 0.065
EMBLEM_Z = 0.080
DISPLAY_SIZE = (0.16, 0.06)
STATUS_SIZE = (0.16, 0.024)
# On the front fascia's slope (MarimbaHardware.front_fascia).
SLOPE = ((-0.010, -0.024), (-0.030, -0.040))
LED_HALF = 0.004

BUDGET = 120


def build(ctx):
    nm.reset_scene(SEED)
    half = MAP_SIZE // 2
    patterns = {
        "Frieze": pattern_images("Frieze", *brocade.draw(MAP_SIZE, band_pixels(FRIEZE))),
        "Emblem": pattern_images("Emblem", *brocade.draw_emblem(half)),
        "Display": pattern_images("Display", *brocade.draw_display(half, band_pixels(DISPLAY))),
        "Status": pattern_images("Status", *brocade.draw_status(half, band_pixels(STATUS))),
    }
    images = kit.bake_sheet(ctx, "Emissive", MAP_SIZE, lambda g, uv: emissive_graph(g, uv, patterns),
                            ("Albedo", "ORM", "Emissive", "Normal"))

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

def band_pixels(band):
    return round(MAP_SIZE * (band.v1 - band.v0))


def pattern_images(name, glow, cover):
    """A brocade pattern as the two images its band samples: its glow (rgb) and its coverage (grey)."""
    return kit.array_image(name + "Glow", glow), kit.array_image(name + "Cover", cover)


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
    """A disc standing proud of the board's front at its center; the brocade on its face, a dark rim around it."""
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

def sample_pattern(g, images, coords, extension):
    """A pattern's glow colour and coverage at `coords`."""
    glow_image, cover_image = images
    return kit.sample(g, glow_image, coords, extension), kit.red(g, kit.sample(g, cover_image, coords, extension))


def emissive_graph(g, uv, patterns):
    xyz = g.add("ShaderNodeSeparateXYZ")
    g.link(uv, xyz.inputs["Vector"])
    u, v = xyz.outputs["X"], xyz.outputs["Y"]
    in_frieze = kit.inside(g, v, FRIEZE.v0, FRIEZE.v1)
    in_led = kit.inside(g, v, LED.v0, LED.v1)
    in_right = g.math("GREATER_THAN", u, 0.5)
    in_emblem = g.math("MULTIPLY", kit.inside(g, v, EMBLEM.v0, EMBLEM.v1), g.math("SUBTRACT", 1.0, in_right))
    in_display = g.math("MULTIPLY", kit.inside(g, v, DISPLAY.v0, DISPLAY.v1), in_right)
    in_status = g.math("MULTIPLY", kit.inside(g, v, STATUS.v0, STATUS.v1), in_right)

    # Frieze: the brocade tile (_brocade.py) in the weavers' colours; pale wood inlay on dark wood where it's drawn.
    fy = kit.map_range(g, v, FRIEZE.v0, FRIEZE.v1)
    frieze_glow, motif = sample_pattern(g, patterns["Frieze"], kit.vector(g, u, fy), "REPEAT")
    grain = kit.noise(g, kit.vector(g, g.math("MULTIPLY", u, 3.0), g.math("MULTIPLY", v, 40.0)), 6.0, 4.0, 0.5)
    frieze_albedo = kit.blend(g, kit.blend(g, kit.colour(g, (0.045, 0.020, 0.012)), (0.08, 0.035, 0.02), grain),
                              (0.50, 0.38, 0.24), motif)

    # LED strip: a lit channel with a rhombus LED every 2 cm.
    led_y = kit.map_range(g, v, LED.v0, LED.v1)
    led_x = g.math("ABSOLUTE", g.math("SUBTRACT", g.math("FRACT", g.math("MULTIPLY", u, 5.0)), 0.5))
    led_dot = g.math("LESS_THAN", g.math("ADD", g.math("DIVIDE", led_x, 0.16),
                                         g.math("DIVIDE", g.math("ABSOLUTE", g.math("SUBTRACT", led_y, 0.5)), 0.40)), 1.0)
    led_glow = g.math("ADD", g.math("MULTIPLY", led_dot, 0.85), 0.15)

    # Emblem: the brocade emblem (XOCOM BALUMIL) inlaid in a dark disc with a lighter rim.
    ex = g.math("DIVIDE", u, 0.5)
    ey = kit.map_range(g, v, EMBLEM.v0, EMBLEM.v1)
    r = g.math("SQRT", g.math("ADD", g.math("POWER", g.math("SUBTRACT", ex, 0.5), 2.0),
                              g.math("POWER", g.math("SUBTRACT", ey, 0.5), 2.0)))
    face = g.math("LESS_THAN", r, 0.46)
    emblem_colour, emblem_cover = sample_pattern(g, patterns["Emblem"], kit.vector(g, ex, ey), "EXTEND")
    emblem_glow = g.math("MULTIPLY", emblem_cover, face)
    emblem_colour = kit.scale_colour(g, emblem_colour, face)
    rim = g.math("GREATER_THAN", r, 0.46)
    emblem_albedo = kit.blend(g, kit.blend(g, kit.colour(g, (0.012, 0.012, 0.016)), (0.25, 0.26, 0.28), rim),
                              (0.50, 0.38, 0.24), emblem_glow)

    # Display (C'ANALETIC, stars over the water) and status LEDs (SAT seeds), on dark glass.
    dxl = g.math("DIVIDE", g.math("SUBTRACT", u, 0.5), 0.5)
    display_colour, _ = sample_pattern(g, patterns["Display"], kit.vector(g, dxl, kit.map_range(g, v, DISPLAY.v0, DISPLAY.v1)),
                                       "EXTEND")
    status_colour, _ = sample_pattern(g, patterns["Status"], kit.vector(g, dxl, kit.map_range(g, v, STATUS.v0, STATUS.v1)),
                                      "EXTEND")

    glow = kit.colour(g, (0.0, 0.0, 0.0))
    glow = kit.blend(g, glow, frieze_glow, in_frieze)
    glow = kit.blend(g, glow, kit.grey(g, led_glow), in_led)
    glow = kit.blend(g, glow, emblem_colour, in_emblem)
    glow = kit.blend(g, glow, display_colour, in_display)
    glow = kit.blend(g, glow, status_colour, in_status)

    dark = kit.colour(g, (0.014, 0.015, 0.018))
    albedo = kit.blend(g, dark, frieze_albedo, in_frieze)
    albedo = kit.blend(g, albedo, emblem_albedo, in_emblem)
    albedo = kit.blend(g, albedo, (0.006, 0.007, 0.009), g.math("ADD", in_display, in_status))
    roughness = kit.select(g, in_frieze, 0.30, 0.42)
    metallic = kit.select(g, g.math("MULTIPLY", in_emblem, rim), 0.0, 0.9)
    height = g.math("MULTIPLY", g.math("ADD", g.math("MULTIPLY", motif, in_frieze), g.math("MULTIPLY", emblem_glow, in_emblem)), 0.0006)
    return {"Albedo": albedo, "ORM": kit.orm(g, 1.0, roughness, metallic), "Emissive": glow, "Height": height}
