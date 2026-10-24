"""Marimba hardware (GM-11b): resonators with their charleo membrane nubs, the frame (rails, the back board, the end
frames with hazard-striped sides, legs, cable runs, the front fascia), the mallets (an aluminium shaft with a rubber grip;
a rubber head with a teal rim ring) and the looper console stand, on one 1024² trim sheet.

Every module is drawn by Unity with one material (Marimba_Hardware). Masked faces (vertex colour R = 1) glow through
_NM_INLAY: a membrane in its bar's note colour with the bar's glow, a mallet rim in teal that flashes in the struck note's
colour. Unity stretches the frame modules, resonators, legs and stand along their length axis only: the end zones keep
their shape and u shifts with the stretch (the sheet tiles in u every TILE meters)."""

import math

import _marimba as kit
import nm_blender as nm

SEED = 5505
MAP_SIZE = 1024
TILE = 0.40   # meters per u on every band

ALUMINIUM = kit.Band(0.00, 0.20, TILE)
ANODIZED = kit.Band(0.20, 0.34, TILE)
COPPER = kit.Band(0.34, 0.46, TILE)
GUNMETAL = kit.Band(0.46, 0.72, TILE)
HAZARD = kit.Band(0.72, 0.84, TILE)
RUBBER = kit.Band(0.84, 0.94, TILE)
GLOW = kit.Band(0.94, 1.00, TILE)          # dark glass under the masked (glowing) faces
BANDS = (ALUMINIUM, ANODIZED, COPPER, GUNMETAL, HAZARD, RUBBER, GLOW)

# Resonator (hangs from z = 0 down to −RESONATOR_LENGTH; Unity clips it above the floor).
RESONATOR_LENGTH = 0.40
RESONATOR_RADIUS = 0.019
RESONATOR_SIDES = 12
RESONATOR_TOP_ZONE = 0.045
RESONATOR_BOTTOM_ZONE = 0.06
MEMBRANE_RADIUS = 0.008
MEMBRANE_HEIGHT = 0.035      # above the resonator's bottom

RAIL_SIZE = 0.030            # = InstrumentConfig.FrameRailSize
SPAN = 0.60                  # authored length of the stretched spans
STAND_LENGTH = 0.90

SHAFT_LENGTH = 0.36          # = StrikeConfig.ShaftLength (grip to head center)
HEAD_RADIUS = 0.016          # = StrikeConfig.HeadRadius
SHAFT_RADIUS = 0.0045

BUDGETS = {"Resonator": 340, "RailSpan": 80, "BackBoard": 40, "EndFrame": 40, "Leg": 200, "CableRun": 240,
           "FrontFascia": 40, "MalletShaft": 200, "MalletHead": 400, "LooperStand": 400}


def build(ctx):
    nm.reset_scene(SEED)
    images = kit.bake_sheet(ctx, "Hardware", MAP_SIZE, trim_graph, ("Albedo", "ORM", "Normal"))

    entries, objects = [], []
    for name, builder, stretch in (
            ("Resonator", resonator, dict(axis="Z", sign=-1, length=RESONATOR_LENGTH, start=RESONATOR_TOP_ZONE,
                                          end=RESONATOR_BOTTOM_ZONE, radius=RESONATOR_RADIUS)),
            ("RailSpan", rail_span, dict(axis="X", sign=1, length=SPAN, start=0.003, end=0.003)),
            ("BackBoard", back_board, dict(axis="X", sign=1, length=SPAN)),
            ("EndFrame", end_frame, dict(axis="Y", sign=1, length=SPAN)),
            ("Leg", leg, dict(axis="Z", sign=-1, length=SPAN, start=0.016, end=0.03)),
            ("CableRun", cable_run, dict(axis="X", sign=1, length=SPAN)),
            ("FrontFascia", front_fascia, dict(axis="X", sign=1, length=SPAN)),
            ("MalletShaft", mallet_shaft, dict()),
            ("MalletHead", mallet_head, dict()),
            ("LooperStand", looper_stand, dict(axis="Z", sign=1, length=STAND_LENGTH, start=0.035, end=0.05))):
        module = builder()
        obj, triangles = kit.export_module(ctx, module)
        if triangles > BUDGETS[name]:
            raise RuntimeError(f"{ctx.asset}: {name} has {triangles} triangles > budget {BUDGETS[name]}")
        tile = TILE if stretch.get("axis") else 0.0
        entries.append(kit.module_entry(ctx, name, triangles, tile=tile, **stretch))
        objects.append(obj)
        print(f"[MarimbaHardware] {name}: {triangles} triangles")

    kit.write_kit_json(ctx, "Hardware", entries)
    if ctx.render:
        kit.render_modules(ctx, objects, images)


# ---------------------------------------------------------------- modules

def resonator():
    m = kit.Module("Resonator")
    L = RESONATOR_LENGTH
    stations = [(0.0, 0.80), (-0.004, 1.12), (-0.016, 1.12), (-0.020, 1.0), (-0.032, 1.0), (-0.034, 1.08),
                (-0.040, 1.08), (-0.042, 1.0), (-L + RESONATOR_BOTTOM_ZONE, 1.0), (-L + 0.030, 1.0),
                (-L + 0.012, 0.86), (-L, 0.45)]
    copper_segments = {0, 1, 2, 4, 5, 6}
    m.loft("Z", kit.circle(RESONATOR_RADIUS, RESONATOR_SIDES), stations,
           lambda s, e: COPPER if s in copper_segments else ANODIZED, caps=(ANODIZED, ANODIZED))

    # The charleo membrane: a nub on the player's side (−Y) near the bottom; it glows with its bar.
    z = -L + MEMBRANE_HEIGHT
    profile = [(a, z + b) for a, b in kit.circle(MEMBRANE_RADIUS, 8)]
    m.loft("Y", profile, [(-RESONATOR_RADIUS - 0.004, 1.0), (-RESONATOR_RADIUS + 0.003, 1.0)], GLOW, mask=1.0,
           pivot=(0.0, z), caps=(GLOW, None), cap_mask=1.0)
    return m


def rail_span():
    m = kit.Module("RailSpan")
    profile = kit.rounded_rect(RAIL_SIZE, RAIL_SIZE, 0.005, 2, bottom=-RAIL_SIZE * 0.5)
    m.loft("X", profile, [(0.0, 0.85), (0.003, 1.0), (SPAN - 0.003, 1.0), (SPAN, 0.85)], ALUMINIUM,
           caps=(ALUMINIUM, ALUMINIUM))
    return m


def back_board():
    """The back board behind the accidentals (its front at y = 0 faces the player): gunmetal with an aluminium top
    edge; the frieze, emblem, display and status LEDs (MarimbaEmissive) sit on its front. z = 0 is the accidentals'
    top."""
    m = kit.Module("BackBoard")
    profile = [(0.0, -0.17), (0.022, -0.17), (0.022, 0.095), (0.004, 0.095), (0.0, 0.091)]
    bands = (GUNMETAL, GUNMETAL, ALUMINIUM, ALUMINIUM, GUNMETAL)
    m.loft("X", profile, [(0.0, 1.0), (SPAN, 1.0)], lambda s, e: bands[e], pivot=(0.011, -0.04),
           caps=(GUNMETAL, GUNMETAL))
    return m


def end_frame():
    """A low end frame (its outer side toward −X, hazard-striped below); Unity mirrors it for the high end. It runs
    from the front rail (y = 0) to the back board. z = 0 is the naturals' top."""
    m = kit.Module("EndFrame")
    profile = [(-0.012, -0.20), (0.012, -0.20), (0.012, -0.022), (-0.008, -0.022), (-0.012, -0.026), (-0.012, -0.13)]
    bands = (GUNMETAL, GUNMETAL, ALUMINIUM, ALUMINIUM, GUNMETAL, HAZARD)
    m.loft("Y", profile, [(0.0, 1.0), (SPAN, 1.0)], lambda s, e: bands[e], pivot=(0.0, -0.11),
           caps=(GUNMETAL, GUNMETAL))
    return m


def leg():
    """A leg from under a rail (z = 0) down to the floor: an aluminium bracket, an anodized post, a rubber foot."""
    m = kit.Module("Leg")
    profile = kit.rounded_rect(0.028, 0.028, 0.005, 2, bottom=-0.014)
    L = SPAN
    stations = [(0.0, 1.3), (-0.012, 1.3), (-0.016, 1.0), (-L + 0.030, 1.0), (-L + 0.012, 1.5), (-L, 1.6)]
    m.loft("Z", profile, stations, lambda s, e: ALUMINIUM if s < 2 else (RUBBER if s >= 3 else ANODIZED),
           caps=(ALUMINIUM, RUBBER))
    return m


def cable_run():
    """Two cables along the back board's foot, sagging between their ends."""
    m = kit.Module("CableRun")
    steps = 8
    for offset, sag, radius in (((0.006, 0.0), 0.022, 0.0055), ((-0.007, -0.006), 0.016, 0.0045)):
        stations = [(SPAN * i / steps, 1.0, (offset[0], offset[1] - sag * math.sin(math.pi * i / steps)))
                    for i in range(steps + 1)]
        m.loft("X", kit.circle(radius, 6), stations, RUBBER, caps=(RUBBER, RUBBER))
    return m


def front_fascia():
    """A lip in front of the naturals' front ends (y < 0), its sloped top facing the player; the LED strip
    (MarimbaEmissive) runs along the slope. z = 0 is the naturals' top."""
    m = kit.Module("FrontFascia")
    profile = [(-0.030, -0.065), (0.0, -0.065), (0.0, -0.024), (-0.010, -0.024), (-0.030, -0.040)]
    bands = (ANODIZED, ANODIZED, ALUMINIUM, GUNMETAL, ANODIZED)
    m.loft("X", profile, [(0.0, 1.0), (SPAN, 1.0)], lambda s, e: bands[e], pivot=(-0.015, -0.045),
           caps=(ANODIZED, ANODIZED))
    return m


def mallet_shaft():
    """Along +Y from the grip end (y = 0) into the head (head center at SHAFT_LENGTH): a rubber grip, an aluminium
    shaft and a copper ferrule under the head."""
    m = kit.Module("MalletShaft")
    L = SHAFT_LENGTH - HEAD_RADIUS + 0.003
    stations = [(0.0, 1.4), (0.004, 2.0), (0.10, 2.0), (0.108, 1.0), (L - 0.012, 1.0), (L - 0.010, 1.4),
                (L - 0.004, 1.4), (L, 1.1)]
    bands = {0: RUBBER, 1: RUBBER, 2: RUBBER, 3: ALUMINIUM, 4: COPPER, 5: COPPER, 6: COPPER}
    m.loft("Y", kit.circle(SHAFT_RADIUS, 8), stations, lambda s, e: bands[s], caps=(RUBBER, COPPER))
    return m


def mallet_head():
    """A rubber sphere (radius HEAD_RADIUS, centered at the origin) with a teal rim ring where the shaft enters (−Y)."""
    m = kit.Module("MalletHead")
    r = HEAD_RADIUS
    stations = []
    for i in range(9):
        angle = math.radians(-80.0 + 160.0 * i / 8)
        stations.append((r * math.sin(angle), math.cos(angle)))
    m.loft("Y", kit.circle(r, 14), stations, RUBBER, caps=(RUBBER, RUBBER))

    # The rim: a short ring just outside the sphere around the shaft's entry.
    y0, y1 = -0.0128, -0.0090
    ring = [(y, math.sqrt(max(r * r - y * y, 0.0)) * 1.04 / r) for y in (y0, (y0 + y1) * 0.5, y1)]
    ring[1] = (ring[1][0], ring[1][1] * 1.03)
    m.loft("Y", kit.circle(r, 14), ring, GLOW, mask=1.0)
    return m


def looper_stand():
    """The looper console's stand (Phase 11 puts the console on it): a weighted base on the floor (z = 0), an anodized
    post, an aluminium collar and a bracket tilted 20° back toward the player (−Y). Unity turns it to face the player."""
    m = kit.Module("LooperStand")
    L = STAND_LENGTH
    stations = [(0.0, 7.5), (0.004, 8.0), (0.016, 8.0), (0.020, 1.6), (0.035, 1.0), (L - 0.05, 1.0), (L - 0.045, 1.5),
                (L - 0.035, 1.5), (L - 0.030, 1.0), (L, 1.0)]
    bands = {0: RUBBER, 1: GUNMETAL, 2: GUNMETAL, 3: GUNMETAL, 5: ALUMINIUM, 6: ALUMINIUM, 7: ALUMINIUM}
    m.loft("Z", kit.circle(0.02, 10), stations, lambda s, e: bands.get(s, ANODIZED), caps=(RUBBER, ALUMINIUM))

    tilt = math.radians(20.0)
    plate = []
    for y, z in kit.rect(-0.045, 0.045, -0.006, 0.006):
        plate.append((y * math.cos(tilt) - z * math.sin(tilt), L + 0.012 + y * math.sin(tilt) + z * math.cos(tilt)))
    m.loft("X", plate, [(-0.15, 1.0), (0.15, 1.0)], ALUMINIUM, pivot=(0.0, L + 0.012), caps=(ALUMINIUM, ALUMINIUM))
    return m


# ---------------------------------------------------------------- trim sheet

def periodic(g, u, v, repeats, v_scale):
    """A noise vector that repeats in u (every 1 / repeats), so the sheet tiles along its bands."""
    angle = g.math("MULTIPLY", u, 2.0 * math.pi * repeats)
    radius = repeats / (2.0 * math.pi)
    return kit.vector(g, g.math("MULTIPLY", g.math("COSINE", angle), radius),
                      g.math("MULTIPLY", g.math("SINE", angle), radius), g.math("MULTIPLY", v, v_scale))


def trim_graph(g, uv):
    xyz = g.add("ShaderNodeSeparateXYZ")
    g.link(uv, xyz.inputs["Vector"])
    u, v = xyz.outputs["X"], xyz.outputs["Y"]

    fine = kit.noise(g, periodic(g, u, v, 24, 60.0), 4.0, 6.0, 0.55)
    coarse = kit.noise(g, periodic(g, u, v, 4, 10.0), 2.0, 4.0, 0.5)
    brushed = kit.noise(g, periodic(g, u, v, 2, 900.0), 1.0, 3.0, 0.5)   # streaks along u

    # Gunmetal panels: a seam every quarter of the sheet, rivets beside each seam.
    quarter = g.math("FRACT", g.math("MULTIPLY", u, 4.0))
    seam = g.math("LESS_THAN", g.math("ABSOLUTE", g.math("SUBTRACT", quarter, 0.5)), 0.006)
    local_v = kit.map_range(g, v, GUNMETAL.v0, GUNMETAL.v1)
    rivet_u = g.math("ABSOLUTE", g.math("SUBTRACT", quarter, 0.5))
    rivet_v = g.math("ABSOLUTE", g.math("SUBTRACT", g.math("FRACT", g.math("MULTIPLY", local_v, 5.0)), 0.5))
    rivet = g.math("LESS_THAN", g.math("ADD", g.math("POWER", g.math("SUBTRACT", rivet_u, 0.03), 2.0),
                                       g.math("POWER", g.math("MULTIPLY", rivet_v, 0.2), 2.0)), 0.00012)

    # Hazard: diagonal yellow/black stripes, eight per tile, worn by the coarse noise.
    hazard_v = kit.map_range(g, v, HAZARD.v0, HAZARD.v1)
    stripe = g.math("LESS_THAN", g.math("FRACT", g.math("ADD", g.math("MULTIPLY", u, 8.0), hazard_v)), 0.5)
    wear = kit.map_range(g, coarse, 0.62, 0.70)

    layers = [
        # band, albedo, roughness, metallic, height
        (ALUMINIUM, kit.blend(g, kit.colour(g, (0.55, 0.57, 0.60)), (0.72, 0.74, 0.77), brushed),
         g.math("ADD", 0.24, g.math("MULTIPLY", brushed, 0.14)), 1.0, g.math("MULTIPLY", brushed, 0.0006)),
        (ANODIZED, kit.blend(g, kit.colour(g, (0.030, 0.034, 0.040)), (0.055, 0.060, 0.070), fine),
         g.math("ADD", 0.40, g.math("MULTIPLY", fine, 0.12)), 0.85, g.math("MULTIPLY", fine, 0.0004)),
        (COPPER, kit.blend(g, kit.colour(g, (0.62, 0.22, 0.08)), (0.80, 0.36, 0.15), g.math("MULTIPLY", brushed, 0.7)),
         g.math("ADD", 0.28, g.math("MULTIPLY", coarse, 0.18)), 1.0, g.math("MULTIPLY", brushed, 0.0005)),
        (GUNMETAL, kit.blend(g, kit.blend(g, kit.colour(g, (0.085, 0.092, 0.105)), (0.13, 0.14, 0.155), coarse),
                             (0.02, 0.02, 0.025), g.math("MAXIMUM", seam, g.math("MULTIPLY", rivet, 0.6))),
         g.math("ADD", 0.34, g.math("MULTIPLY", fine, 0.16)), 0.9,
         g.math("SUBTRACT", g.math("MULTIPLY", rivet, 0.0015), g.math("MULTIPLY", seam, 0.002))),
        (HAZARD, kit.blend(g, kit.blend(g, kit.colour(g, (0.020, 0.020, 0.022)), (0.80, 0.50, 0.02), stripe),
                           (0.10, 0.10, 0.11), wear),
         g.math("ADD", 0.52, g.math("MULTIPLY", wear, 0.2)), 0.0, g.math("MULTIPLY", stripe, 0.0003)),
        (RUBBER, kit.blend(g, kit.colour(g, (0.008, 0.008, 0.010)), (0.022, 0.022, 0.026), fine),
         g.math("ADD", 0.78, g.math("MULTIPLY", fine, 0.12)), 0.0, g.math("MULTIPLY", fine, 0.0008)),
        (GLOW, kit.colour(g, (0.018, 0.022, 0.026)), 0.18, 0.0, 0.0),
    ]
    albedo = kit.colour(g, (0.0, 0.0, 0.0))
    roughness, metallic, height = 0.5, 0.0, 0.0
    for band, colour_socket, rough, metal, bump in layers:
        on = kit.inside(g, v, band.v0, band.v1 if band is not GLOW else 1.01)
        albedo = kit.blend(g, albedo, colour_socket, on)
        roughness = kit.select(g, on, roughness, rough)
        metallic = kit.select(g, on, metallic, metal)
        height = kit.select(g, on, height, bump)
    occlusion = g.math("SUBTRACT", 1.0, g.math("MULTIPLY", seam, 0.5))
    return {"Albedo": albedo, "ORM": kit.orm(g, occlusion, roughness, metallic), "Height": height}
