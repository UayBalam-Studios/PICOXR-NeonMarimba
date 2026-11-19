"""Selva machinery (PRD GM-20, Phase 10 follow-up): the reference demo's industrial pieces around the clearing, on the
shared industrial trim (SelvaTrim, _trim.py; AR_Industrial: slot 1 displays and status LEDs, slot 2 hazard lamps and
beacons, slot 3 sodium lamps). Fronts face Blender +Y (Unity +Z, toward the deck when placed); long pieces run along
+Y from their origin.

Modules:
- Machine0 (a generator: hull, fan grille, display, LEDs, exhaust stack), Machine1 (a transformer: tank, radiator fins,
  insulators), Machine2 (a server cabinet: a display door, LED rows, vents).
- PipeRack: a 30 m rack of H-frames carrying four pipes, a hazard lamp on every other frame.
- Catwalk: a 14 m grating walkway on posts, railings both sides, amber lamps along its edges.
- StreetLamp: a 5.4 m sodium street lamp, its arm reaching 1.6 m forward (+Y).
- Gantry: the signs' truss frame, two lattice legs and a top truss 6.6 m wide with a spot lamp at each end; the sign
  board hangs at its middle (Unity places it).
- Sluice: a concrete weir across the river, three copper spools on their axles, a grating walk with a railing, hazard
  lamps at its ends; 10.5 m along X.
- River (world space, AR_River on its own SelvaRiver set): the water strip along the layout's river path.
- The props the layout scatters in clusters (follow-up F5; SelvaLacandonaLayout.PropKind): Crate (a steel-framed case
  with hazard straps), Barrel (a ribbed rusty drum with a hazard band), Spool (a cable drum on its side), JunctionBox (a
  grey box on a post, its conduit into the ground and a status LED); Ruin0 (a tumbled wall) and Ruin1 (a stepped
  platform's corner), old Maya ruins after Palenque's: weathered limestone blocks with worn, rounded edges, set a little
  askew and sunk into the ground, on their own tileable stone (SelvaRuins, AR_Ruins: faint lichen glowing with
  brilliance)."""

import math

import numpy as np
from mathutils import Matrix, Vector

import _selva as selva
import _trim as trim
import nm_blender as nm

SEED = 3114
RIVER_MAP = 512
RIVER_TILE = 4.0
RIVER_LEVEL = -0.45            # the water's height (Unity y): below the banks
RUIN_MAP = 1024
RUIN_TILE = 1.6                # metres of stone per repeat of SelvaRuins
RUIN_SHARP = 70.0              # the ruins shade smooth across their bevels: worn, rounded edges
BUDGETS = {"Machine0": 1600, "Machine1": 1800, "Machine2": 1200, "PipeRack": 5000, "Catwalk": 3000, "StreetLamp": 500,
           "Gantry": 3000, "Sluice": 2600, "River": 2000, "Crate": 300, "Barrel": 300, "Spool": 300, "JunctionBox": 200,
           "Ruin0": 600, "Ruin1": 700}

hull, galv, steel, hazard, grate = (trim.box_uvs(n) for n in ("hull", "galvanized", "anodized", "hazard", "grating"))


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    river_maps(ctx, rng)
    ruin_maps(ctx, rng)
    layout = selva.layout()
    builders = {"Machine0": generator(), "Machine1": transformer(), "Machine2": cabinet(), "PipeRack": pipe_rack(rng),
                "Catwalk": catwalk(), "StreetLamp": street_lamp(), "Gantry": gantry(), "Sluice": sluice(), "River": river(layout),
                "Crate": crate(), "Barrel": barrel(), "Spool": spool(), "JunctionBox": junction_box(),
                "Ruin0": ruin_wall(rng), "Ruin1": ruin_platform(rng)}
    entries = []
    for name, b in builders.items():
        triangles = b.finish(sharp_angle=math.radians(RUIN_SHARP if name.startswith("Ruin") else 40.0))
        obj = b.to_object(ctx)
        if name != "River":
            selva.lightmap_unwrap(obj)
        else:
            selva.lightmap_unwrap(obj, planar=True)
        mesh, _ = selva.export_module(ctx, obj, name)
        entries.append(selva.module_entry(name, mesh, triangles, BUDGETS[name]))
        print(f"[SelvaMachinery] {name}: {triangles} triangles")
    selva.write_sidecar(ctx, "SelvaMachinery", entries)


def generator():
    """A diesel generator on a skid: a gunmetal hull with seams, a fan grille on its side, a display and status LEDs on
    its front, hazard-striped corners, an exhaust stack."""
    b = selva.Builder("Machine0")
    w, d, h = 2.6, 1.5, 1.6
    b.box((0.0, 0.0, 0.12), (w + 0.2, d + 0.2, 0.24), steel, skip=("-z",))                    # the skid
    b.box((0.0, 0.0, 0.24 + h * 0.5), (w, d, h), hull, skip=("-z",))
    b.box((0.0, 0.0, 0.24 + h + 0.06), (w + 0.06, d + 0.06, 0.12), galv, skip=("-z",))      # the lid's lip
    for sx in (-1, 1):                                                                        # hazard corners
        for sy in (-1, 1):
            b.box((sx * (w * 0.5 - 0.04), sy * (d * 0.5 - 0.04), 0.24 + h * 0.5), (0.1, 0.1, h), hazard)
    b.box((w * 0.5 + 0.02, 0.0, 0.24 + h * 0.55), (0.04, d * 0.7, h * 0.6), trim.box_uvs("grille"))  # the fan grille
    b.box((-0.6, d * 0.5 + 0.02, 0.24 + h * 0.62), (0.7, 0.04, 0.42), trim.box_uvs("display"), trim.DISPLAYS)
    for k in range(4):
        b.box((0.1 + 0.16 * k, d * 0.5 + 0.02, 0.24 + h * 0.8), (0.07, 0.04, 0.07), trim.lens_uvs("teal"), trim.DISPLAYS)
    b.box((0.7, d * 0.5 + 0.03, 0.24 + h * 0.4), (0.6, 0.06, 0.3), trim.box_uvs("grille"))      # an intake
    stack = [Vector((-w * 0.3, -d * 0.2, 0.24 + h)), Vector((-w * 0.3, -d * 0.2, 0.24 + h + 1.2))]
    trim_tube(b, stack, 0.13, 10, "rust")
    b.box((-w * 0.3, -d * 0.2, 0.24 + h + 1.25), (0.36, 0.36, 0.1), steel)
    b.box((w * 0.3, -d * 0.25, 0.24 + h + 0.25), (0.5, 0.4, 0.5), trim.box_uvs("hull"), skip=("-z",))  # a filter box
    return b


def transformer():
    """A transformer: a cylindrical tank on a plinth, radiator fins all round, three insulators on its lid, a hazard
    plate and a status lamp."""
    b = selva.Builder("Machine1")
    b.box((0.0, 0.0, 0.15), (2.2, 2.2, 0.3), trim.box_uvs("concrete"), skip=("-z",))
    v0, v1 = trim.rows("hull")
    b.lathe((0.0, 0.0, 0.3), [(0.8, 0.0), (0.8, 1.9), (0.7, 2.05), (0.0, 2.1)], 16, [(v0, v1)] * 3, u_range=(0.0, 2.5))
    for k in range(12):
        a = 2.0 * math.pi * k / 12.0
        c = Vector((math.cos(a) * 0.95, math.sin(a) * 0.95, 1.2))
        m = Matrix.Translation(c) @ Matrix.Rotation(a, 4, "Z")
        b.box(None, (0.32, 0.05, 1.4), galv, matrix=m)
    for k in range(3):
        base = Vector(((k - 1) * 0.4, 0.0, 2.38))
        c0, c1 = trim.rows("copper")
        b.lathe(tuple(base), [(0.09, 0.0), (0.12, 0.08), (0.08, 0.16), (0.12, 0.24), (0.08, 0.32), (0.11, 0.4), (0.0, 0.46)],
                8, [(c0, c1)] * 6, u_range=(0.0, 1.0))
    b.box((0.0, 0.83, 1.0), (0.5, 0.04, 0.35), hazard)
    b.box((0.0, 0.83, 1.5), (0.1, 0.06, 0.1), trim.lens_uvs("white"), trim.HAZARD)
    return b


def cabinet():
    """A server cabinet: a dark anodized box, its door a display, rows of status LEDs, vents on its sides."""
    b = selva.Builder("Machine2")
    w, d, h = 1.2, 0.9, 2.2
    b.box((0.0, 0.0, 0.05), (w + 0.1, d + 0.1, 0.1), trim.box_uvs("concrete"), skip=("-z",))
    b.box((0.0, 0.0, 0.1 + h * 0.5), (w, d, h), trim.box_uvs("anodized"), skip=("-z",))
    b.box((0.0, d * 0.5 + 0.01, 0.1 + h * 0.62), (w * 0.8, 0.02, h * 0.5), trim.box_uvs("display"), trim.DISPLAYS)
    for row in range(5):
        for k in range(6):
            b.box((-w * 0.32 + k * w * 0.13, d * 0.5 + 0.015, 0.4 + row * 0.12), (0.05, 0.02, 0.03),
                  trim.lens_uvs("teal" if (row + k) % 3 else "red"), trim.DISPLAYS)
    for sx in (-1, 1):
        b.box((sx * (w * 0.5 + 0.01), 0.0, 0.1 + h * 0.5), (0.02, d * 0.7, h * 0.7), trim.box_uvs("grille"))
    b.box((0.0, 0.0, 0.1 + h + 0.06), (w * 0.5, d * 0.5, 0.12), trim.box_uvs("galvanized"), skip=("-z",))  # a fan top
    return b


def trim_tube(b, spine, radius, sides, band_name, slots=trim.NONE):
    """A tube along spine points on a trim band: u along its length, v around."""
    v0, v1 = trim.rows(band_name)
    tile = trim.BANDS[band_name][2]
    rings = []
    for i, p in enumerate(spine):
        ahead = (spine[min(i + 1, len(spine) - 1)] - spine[max(i - 1, 0)]).normalized()
        side = ahead.cross(Vector((0.0, 0.0, 1.0)))
        side = side.normalized() if side.length > 1e-4 else Vector((1.0, 0.0, 0.0))
        up = side.cross(ahead).normalized()
        rings.append([p + (side * math.cos(2 * math.pi * s / sides) + up * math.sin(2 * math.pi * s / sides)) * radius
                      for s in range(sides + 1)])
    length = 0.0
    lengths = [0.0]
    for i in range(1, len(spine)):
        length += (spine[i] - spine[i - 1]).length
        lengths.append(length)
    verts = [[b.vert(tuple(c)) for c in ring] for ring in rings]
    for i in range(len(spine) - 1):
        for s in range(sides):
            quad = [verts[i][s], verts[i + 1][s], verts[i + 1][s + 1], verts[i][s + 1]]
            vs, vt = v0 + (v1 - v0) * s / sides, v0 + (v1 - v0) * (s + 1) / sides
            uvs = [(lengths[i] / tile, vs), (lengths[i + 1] / tile, vs), (lengths[i + 1] / tile, vt), (lengths[i] / tile, vt)]
            out = (Vector(quad[0].co) + Vector(quad[3].co)) * 0.5 - (spine[i] + spine[i + 1]) * 0.5
            b.face(quad, uvs, slots, facing=tuple(out))


def pipe_rack(rng):
    """A pipe rack 30 m along +Y: an H-frame every 5 m (two posts, crossbeams at 2.6 and 3.6 m), four pipes riding on
    them (copper, rust, galvanized), elbows down into the ground at the near end, a hazard lamp on every other frame."""
    b = selva.Builder("PipeRack")
    length, half = 30.0, 1.4
    for k in range(7):
        y = k * 5.0
        for sx in (-1, 1):
            b.box((sx * half, y, 1.9), (0.22, 0.22, 3.8), trim.box_uvs("hazard" if k == 0 else "hull"), skip=("-z",))
            b.box((sx * half, y, 0.05), (0.5, 0.5, 0.1), trim.box_uvs("concrete"), skip=("-z",))
        for z in (2.6, 3.6):
            b.beam((-half, y, z), (half, y, z), 0.16, 0.2, trim.beam_uvs("galvanized"), caps=True)
        if k % 2 == 0:
            b.box((half + 0.12, y, 3.2), (0.12, 0.16, 0.16), trim.lens_uvs("white"), trim.HAZARD)
    pipes = [(-0.8, 2.6 + 0.2, 0.18, "copper"), (-0.25, 2.6 + 0.16, 0.14, "rust"), (0.35, 2.6 + 0.22, 0.2, "galvanized"),
             (0.0, 3.6 + 0.14, 0.12, "copper")]
    for x, z, r, band in pipes:
        spine = [Vector((x, -0.6, 0.0)), Vector((x, -0.6, z - 0.4)), Vector((x, -0.2, z)), Vector((x, length, z))]
        trim_tube(b, spine, r, 8, band)
    return b


def catwalk():
    """A grating walkway 14 m along +Y and 1.2 m wide, 0.45 m up on posts, railings and toe boards both sides, an
    amber lamp every 2 m along its edges (sodium)."""
    b = selva.Builder("Catwalk")
    length, half, z = 14.0, 0.5, 0.45
    v0, v1 = trim.rows("grating")
    for k in range(int(length)):                       # 1 m quads: the grating's bars run along the walk, u along it
        y0, y1 = float(k), float(k + 1)
        quad = [b.vert((-half, y0, z)), b.vert((half, y0, z)), b.vert((half, y1, z)), b.vert((-half, y1, z))]
        b.face(quad, [(y0, v0), (y0, v1), (y1, v1), (y1, v0)], facing=(0, 0, 1))
    for side in (-1, 1):
        x = side * half
        b.beam((x, 0.0, z - 0.06), (x, length, z - 0.06), 0.08, 0.14, trim.beam_uvs("hazard"), caps=True)    # the stringer
        b.beam((x, 0.0, z + 0.06), (x, length, z + 0.06), 0.02, 0.12, trim.beam_uvs("galvanized"))           # the toe board
        for k in range(int(length / 1.75) + 1):
            y = min(k * 1.75, length)
            b.beam((x, y, 0.0), (x, y, z), 0.08, 0.08, trim.beam_uvs("galvanized"))                         # a leg
            b.beam((x, y, z), (x, y, z + 1.1), 0.05, 0.05, trim.beam_uvs("galvanized"))                     # a post
        for h in (0.55, 1.1):
            b.beam((x, 0.0, z + h), (x, length, z + h), 0.045, 0.045, trim.beam_uvs("galvanized"))
        for k in range(int(length / 2.0)):
            b.box((x + side * 0.05, 1.0 + 2.0 * k, z + 0.04), (0.06, 0.14, 0.06), trim.lens_uvs("white"), trim.SODIUM)
    return b


def street_lamp():
    """A sodium street lamp 5.4 m tall: a tapered pole on a plinth, an arm curving 1.6 m forward (+Y), the lamp head
    with its lens beneath, a status LED on the pole."""
    b = selva.Builder("StreetLamp")
    b.box((0.0, 0.0, 0.15), (0.45, 0.45, 0.3), trim.box_uvs("concrete"), skip=("-z",))
    g0, g1 = trim.rows("galvanized")
    b.lathe((0.0, 0.0, 0.3), [(0.1, 0.0), (0.075, 4.6), (0.06, 5.0), (0.0, 5.05)], 10, [(g0, g1)] * 3, u_range=(0.0, 0.4))
    arm = [Vector((0.0, 0.0, 5.0)), Vector((0.0, 0.5, 5.35)), Vector((0.0, 1.1, 5.45)), Vector((0.0, 1.6, 5.4))]
    trim_tube(b, arm, 0.045, 8, "galvanized")
    b.box((0.0, 1.6, 5.32), (0.32, 0.6, 0.16), trim.box_uvs("anodized"))
    b.box((0.0, 1.6, 5.23), (0.26, 0.5, 0.03), trim.lens_uvs("white"), trim.SODIUM)
    b.box((0.0, 0.11, 1.6), (0.06, 0.04, 0.1), trim.lens_uvs("teal"), trim.DISPLAYS)
    return b


def gantry():
    """The signs' gantry: two square lattice legs 6 m tall 6.6 m apart, a top truss between them, a catwalk plate on
    top with a railing, and a spot lamp at each end (sodium)."""
    b = selva.Builder("Gantry")
    span, height, w = 6.6, 6.0, 0.45
    beam = trim.beam_uvs("hull")
    for sx in (-1, 1):
        cx = sx * span * 0.5
        corners = [(cx - w * 0.5, -w * 0.5), (cx + w * 0.5, -w * 0.5), (cx + w * 0.5, w * 0.5), (cx - w * 0.5, w * 0.5)]
        for x, y in corners:
            b.beam((x, y, -0.3), (x, y, height), 0.07, 0.07, beam)
        for level in range(9):
            z0, z1 = level * height / 9.0, (level + 1) * height / 9.0
            for k in range(4):
                (ax, ay), (bx, by) = corners[k], corners[(k + 1) % 4]
                b.beam((ax, ay, z0), (bx, by, z1), 0.04, 0.04, beam)
        b.box((cx, 0.0, 0.05), (0.8, 0.8, 0.1), trim.box_uvs("concrete"), skip=("-z",))
    for z in (height - 0.6, height):
        for y in (-w * 0.5, w * 0.5):
            b.beam((-span * 0.5, y, z), (span * 0.5, y, z), 0.07, 0.07, beam)
    for k in range(12):
        x0, x1 = -span * 0.5 + span * k / 12.0, -span * 0.5 + span * (k + 1) / 12.0
        b.beam((x0, -w * 0.5, height - 0.6), (x1, -w * 0.5, height), 0.04, 0.04, beam)
        b.beam((x0, w * 0.5, height), (x1, w * 0.5, height - 0.6), 0.04, 0.04, beam)
    b.box((0.0, 0.0, height + 0.04), (span + 0.6, 0.9, 0.06), trim.box_uvs("grating"))
    for y in (-0.45, 0.45):
        b.beam((-span * 0.5 - 0.3, y, height + 1.1), (span * 0.5 + 0.3, y, height + 1.1), 0.04, 0.04, trim.beam_uvs("galvanized"))
        for k in range(5):
            x = -span * 0.5 - 0.3 + (span + 0.6) * k / 4.0
            b.beam((x, y, height + 0.07), (x, y, height + 1.1), 0.04, 0.04, trim.beam_uvs("galvanized"))
    for sx in (-1, 1):
        b.box((sx * span * 0.5, 0.35, height + 0.35), (0.3, 0.3, 0.25), trim.box_uvs("anodized"))
        b.box((sx * span * 0.5, 0.51, height + 0.35), (0.22, 0.03, 0.18), trim.lens_uvs("white"), trim.SODIUM)
    return b


def sluice():
    """A weir across the river (10.5 m along X): a concrete wall with buttresses, three copper spools on axles above it,
    a grating walk with a railing, a hazard lamp at each end."""
    b = selva.Builder("Sluice")
    length = 10.5
    b.box((0.0, 0.0, 0.2), (length, 1.6, 2.2), trim.box_uvs("concrete"), skip=("-z",))
    for k in range(5):
        x = -length * 0.5 + 0.6 + k * (length - 1.2) / 4.0
        b.box((x, -1.1, 0.0), (0.5, 0.7, 1.6), trim.box_uvs("concrete"), skip=("-z",))
    b.box((0.0, 0.0, 1.38), (length + 0.2, 1.8, 0.12), trim.box_uvs("grating"))
    for y in (-0.85, 0.85):
        b.beam((-length * 0.5, y, 2.45), (length * 0.5, y, 2.45), 0.045, 0.045, trim.beam_uvs("galvanized"))
        for k in range(8):
            x = -length * 0.5 + length * k / 7.0
            b.beam((x, y, 1.44), (x, y, 2.45), 0.045, 0.045, trim.beam_uvs("galvanized"))
    for k in range(3):
        x = -2.8 + 2.8 * k
        c0, c1 = trim.rows("copper")
        matrix = Matrix.Translation((x - 0.55, 0.0, 2.1)) @ Matrix.Rotation(math.radians(90.0), 4, "Y")
        b.lathe(None, [(0.0, 0.0), (0.62, 0.0), (0.62, 0.08), (0.48, 0.1), (0.48, 1.0), (0.62, 1.02), (0.62, 1.1), (0.0, 1.1)],
                14, [(c0, c1)] * 7, u_range=(0.0, 2.0), matrix=matrix)
        b.box((x, 0.0, 1.62), (0.2, 0.4, 0.4), trim.box_uvs("hull"))
    for sx in (-1, 1):
        b.box((sx * (length * 0.5 + 0.1), 0.0, 1.6), (0.3, 0.3, 0.4), trim.box_uvs("hazard"))
        b.box((sx * (length * 0.5 + 0.1), 0.0, 1.9), (0.16, 0.16, 0.16), trim.lens_uvs("white"), trim.HAZARD)
    return b


def crate():
    """A 1.0 × 0.8 × 0.7 m steel case: a gunmetal shell, galvanized edge rails, two hazard straps over it."""
    b = selva.Builder("Crate")
    w, d, h = 1.0, 0.8, 0.7
    b.box((0.0, 0.0, h * 0.5), (w, d, h), hull, skip=("-z",))
    rail = trim.beam_uvs("galvanized")
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.beam((sx * w * 0.5, sy * d * 0.5, 0.0), (sx * w * 0.5, sy * d * 0.5, h), 0.05, 0.05, rail)
        b.beam((sx * w * 0.5, -d * 0.5, h), (sx * w * 0.5, d * 0.5, h), 0.05, 0.05, rail)
    for sy in (-1, 1):
        b.beam((-w * 0.5, sy * d * 0.5, h), (w * 0.5, sy * d * 0.5, h), 0.05, 0.05, rail)
    for x in (-0.25, 0.25):
        b.box((x, 0.0, h + 0.004), (0.08, d + 0.01, 0.01), hazard)
        for sy in (-1, 1):
            b.box((x, sy * (d * 0.5 + 0.004), h * 0.5), (0.08, 0.01, h), hazard)
    return b


def barrel():
    """A 0.9 m drum: rusty, ribbed twice, a hazard band round its middle, its lid with a bung."""
    b = selva.Builder("Barrel")
    r0, r1 = trim.rows("rust")
    h0, h1 = trim.rows("hazard")
    profile = [(0.29, 0.0), (0.3, 0.02), (0.3, 0.27), (0.312, 0.3), (0.3, 0.33), (0.3, 0.57), (0.312, 0.6), (0.3, 0.63),
               (0.3, 0.88), (0.285, 0.9), (0.0, 0.9)]
    bands = [(r0, r1)] * 4 + [(h0, h1)] + [(r0, r1)] * 5
    b.lathe((0.0, 0.0, 0.0), profile, 10, bands, u_range=(0.0, 1.0))
    b.box((0.12, 0.0, 0.915), (0.06, 0.06, 0.03), trim.box_uvs("galvanized"), skip=("-z",))
    return b


def spool():
    """A cable drum on its side (axis along X): two plywood-dark steel flanges, the black cable wound between them."""
    b = selva.Builder("Spool")
    turn = Matrix.Translation((-0.3, 0.0, 0.55)) @ Matrix.Rotation(math.radians(90.0), 4, "Y")
    g0, g1 = trim.rows("galvanized")
    c0, c1 = trim.rows("rubber")
    profile = [(0.004, 0.0), (0.55, 0.0), (0.55, 0.05), (0.42, 0.05), (0.42, 0.55), (0.55, 0.55), (0.55, 0.6), (0.0, 0.6)]
    bands = [(g0, g1), (g0, g1), (g0, g1), (c0, c1), (g0, g1), (g0, g1), (g0, g1)]
    b.lathe(None, profile, 12, bands, u_range=(0.0, 2.0), matrix=turn)
    return b


def junction_box():
    """A 1.3 m galvanized post with a grey box on it, a conduit down into the ground and a status LED."""
    b = selva.Builder("JunctionBox")
    b.beam((0.0, 0.0, 0.0), (0.0, 0.0, 1.3), 0.08, 0.08, trim.beam_uvs("galvanized"))
    b.box((0.0, 0.06, 0.95), (0.4, 0.2, 0.5), trim.box_uvs("galvanized"))
    b.box((0.0, 0.165, 1.12), (0.05, 0.02, 0.05), trim.lens_uvs("teal"), trim.DISPLAYS)
    b.box((0.0, 0.165, 0.85), (0.22, 0.01, 0.12), hazard)
    trim_tube(b, [Vector((0.12, 0.06, 0.7)), Vector((0.12, 0.06, 0.15)), Vector((0.12, 0.25, -0.05))], 0.025, 6, "rubber")
    return b


def stone(b, rng, center, size, yaw=0.0, tilt=(0.0, 0.0)):
    """One worn limestone block: bevelled 8–14 cm, its corners pushed a few centimetres off true, turned `yaw` degrees
    and tipped `tilt` (degrees about x and y), its texture offset at random."""
    bevel = rng.uniform(0.08, 0.14) * min(1.0, min(size) / 0.4)
    jitter = {(sx, sy, sz): tuple(rng.uniform(-0.035, 0.035, 3)) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)}
    matrix = (Matrix.Translation(center) @ Matrix.Rotation(math.radians(yaw), 4, "Z")
              @ Matrix.Rotation(math.radians(tilt[0]), 4, "X") @ Matrix.Rotation(math.radians(tilt[1]), 4, "Y"))
    b.bevel_box(size, bevel, RUIN_TILE, matrix, jitter, uv_offset=tuple(rng.random(2)))


def ruin_wall(rng):
    """A tumbled wall, 2 m long: a course of three blocks sunk into the ground, two more on top in running bond (one
    slid askew), and two that have fallen in front, one on its side."""
    b = selva.Builder("Ruin0")
    x = -1.0
    for k in range(3):
        length = rng.uniform(0.6, 0.72)
        stone(b, rng, (x + length * 0.5, rng.uniform(-0.03, 0.03), 0.14), (length, 0.5, 0.4), yaw=rng.uniform(-3.0, 3.0))
        x += length + 0.02
    stone(b, rng, (-0.55, 0.0, 0.53), (0.66, 0.46, 0.36), yaw=rng.uniform(-4.0, 4.0))
    stone(b, rng, (0.2, 0.08, 0.5), (0.62, 0.44, 0.34), yaw=14.0, tilt=(6.0, -9.0))
    stone(b, rng, (0.55, 0.7, 0.12), (0.58, 0.42, 0.34), yaw=38.0, tilt=(0.0, 12.0))
    stone(b, rng, (-0.35, 0.85, 0.15), (0.34, 0.4, 0.5), yaw=-22.0, tilt=(78.0, 0.0))
    return b


def ruin_platform(rng):
    """A stepped platform's corner (Palenque's terraces): an L of lower-step blocks, two upper-step blocks set back
    0.35 m, and a block that has slid off the corner."""
    b = selva.Builder("Ruin1")
    h = 0.32
    for k in range(3):
        stone(b, rng, (k * 0.66, 0.0, h * 0.5 - 0.04), (0.64, 0.6, h), yaw=rng.uniform(-2.0, 2.0))
    for k in range(1, 3):
        stone(b, rng, (0.0, -k * 0.62, h * 0.5 - 0.04), (0.6, 0.6, h), yaw=rng.uniform(-2.0, 2.0))
    stone(b, rng, (0.66, -0.35, h * 1.5 - 0.04), (0.64, 0.6, h), yaw=rng.uniform(-3.0, 3.0))
    stone(b, rng, (0.0, -0.98, h * 1.5 - 0.04), (0.6, 0.62, h), yaw=rng.uniform(-3.0, 3.0))
    stone(b, rng, (1.35, 0.75, 0.16), (0.6, 0.52, 0.3), yaw=27.0, tilt=(8.0, 14.0))
    return b


def river(layout):
    """The water: a strip along the layout's river path (points with widths, Unity world space), at RIVER_LEVEL, u
    along it and v across (SelvaRiver tiles RIVER_TILE m)."""
    b = selva.Builder("River")
    path = layout.get("river", [])
    if len(path) < 2:
        raise RuntimeError("selva_layout.json has no river path")
    centre = [Vector(selva.to_blender(p)) for p in path]
    widths = [p["scale"] for p in path]
    dense, dense_w = [], []
    for i in range(len(centre) - 1):
        steps = max(2, int((centre[i + 1] - centre[i]).length / 1.5))
        for k in range(steps):
            t = k / steps
            dense.append(centre[i].lerp(centre[i + 1], t))
            dense_w.append(widths[i] + (widths[i + 1] - widths[i]) * t)
    dense.append(centre[-1])
    dense_w.append(widths[-1])
    travelled = 0.0
    rows = []
    for i, p in enumerate(dense):
        if i:
            travelled += (p - dense[i - 1]).length
        ahead = (dense[min(i + 1, len(dense) - 1)] - dense[max(i - 1, 0)])
        side = Vector((-ahead.y, ahead.x, 0.0)).normalized()
        level = Vector((p.x, p.y, RIVER_LEVEL))
        rows.append(([level - side * dense_w[i] * 0.5, level, level + side * dense_w[i] * 0.5], travelled))
    verts = [[b.vert(tuple(c)) for c in row] for row, _ in rows]
    for i in range(len(rows) - 1):
        for c in range(2):
            quad = [verts[i][c], verts[i][c + 1], verts[i + 1][c + 1], verts[i + 1][c]]
            u0, u1 = rows[i][1] / RIVER_TILE, rows[i + 1][1] / RIVER_TILE
            uvs = [(u0, c * 0.5), (u0, (c + 1) * 0.5), (u1, (c + 1) * 0.5), (u1, c * 0.5)]
            b.face(quad, uvs, facing=(0, 0, 1))
    return b


def ruin_maps(ctx, rng):
    """SelvaRuins: Palenque's weathered limestone, tiling both ways: pale grey-cream stone, darker weathering and black
    crusts, pits, fine cracks, moss in the hollows, lichen rosettes; a few lichen specks glow teal (AR_Ruins, brilliance)."""
    n = RUIN_MAP
    broad = selva.spectral_noise((n, n), rng, beta=3.0, low_cut=2.0)
    mid = selva.spectral_noise((n, n), rng, beta=2.2, low_cut=6.0)
    grain = selva.spectral_noise((n, n), rng, beta=1.2, low_cut=40.0)
    crust = np.clip((selva.spectral_noise((n, n), rng, beta=2.8, low_cut=3.0) - 0.55) * 6.0, 0.0, 1.0)
    moss = np.clip((selva.spectral_noise((n, n), rng, beta=2.6, low_cut=3.0) - 0.5) * 5.0, 0.0, 1.0)
    cracks = np.clip(1.0 - np.abs(selva.spectral_noise((n, n), rng, beta=2.0, low_cut=5.0) - 0.5) * 40.0, 0.0, 1.0)
    pits = (grain > 0.82).astype(float)

    cream = np.array([0.34, 0.32, 0.27])
    grey = np.array([0.20, 0.205, 0.20])
    albedo = cream * (1.0 - broad[..., None]) + grey * broad[..., None]
    albedo *= (0.85 + 0.3 * mid)[..., None]
    albedo = albedo * (1.0 - 0.75 * crust[..., None]) + np.array([0.03, 0.03, 0.028]) * 0.75 * crust[..., None]
    albedo = albedo * (1.0 - moss[..., None]) + np.array([0.035, 0.07, 0.025]) * moss[..., None]
    albedo *= (1.0 - 0.6 * cracks - 0.5 * pits)[..., None]

    # The texture-quality pass draws from its own generator: `rng` goes on to build the pipe rack and the ruins.
    detail = np.random.default_rng(SEED + 1)
    texel = (RUIN_TILE * 1000.0 / n,) * 2
    lobes = selva.spectral_noise((n, n), detail, beta=1.6, low_cut=30.0)
    fleck = selva.spectral_noise((n, n), detail, beta=0.6, low_cut=200.0)

    # Lichen: pale lobed rosettes with a paler growing rim, every tenth one glowing; crustose specks of orange and grey.
    emissive = np.zeros((n, n, 3))
    yy, xx = np.mgrid[0:n, 0:n]
    lichen = np.zeros((n, n))
    for k in range(260):
        cx, cy, r = rng.uniform(0, n), rng.uniform(0, n), rng.uniform(3.0, 9.0)
        dx = (xx - cx + n / 2) % n - n / 2
        dy = (yy - cy + n / 2) % n - n / 2
        reach = np.hypot(dx, dy) / (r * (0.8 + 0.5 * lobes))
        spot = np.clip(1.0 - reach, 0.0, 1.0) ** 0.5
        rim = np.exp(-((reach - 0.85) / 0.1) ** 2) * (reach < 1.0)
        if k % 10 == 0:
            emissive = np.maximum(emissive, spot[..., None] * np.array([0.25, 1.0, 0.75]))
            albedo = albedo * (1.0 - spot[..., None]) + np.array([0.12, 0.30, 0.24]) * spot[..., None]
        else:
            colour = np.array([0.40, 0.36, 0.22]) * (1.0 + 0.25 * rim[..., None])
            albedo = albedo * (1.0 - 0.8 * spot[..., None]) + colour * 0.8 * spot[..., None]
        lichen = np.maximum(lichen, spot)
    specks = selva.smoothstep(0.78, 0.86, fleck) * (1.0 - moss) * (1.0 - crust)
    speck_colour = np.where((lobes > 0.5)[..., None], np.array([0.42, 0.20, 0.05]), np.array([0.30, 0.30, 0.28]))
    albedo = albedo * (1.0 - 0.7 * specks[..., None]) + speck_colour * 0.7 * specks[..., None]

    height = 1.6 * broad + 0.8 * mid + 0.3 * grain - 1.2 * cracks - 0.8 * pits - 0.4 * crust + 0.25 * lichen
    # Moss gathers where the stone is hollow (the relief's occlusion), cushioned, its tips catching a yellower green;
    # rain runs down from the black crusts in dark streaks.
    hollow = 1.0 - selva.occlusion(height, texel, radii_mm=(6.0, 20.0, 60.0), strength=1.0)
    c1, _, cid = selva.cells((n, n), (90, 90), detail)
    cushion = (1.0 - selva.smoothstep(0.0, 0.75, c1)) * (0.6 + 0.4 * selva.ids_random(cid, detail))
    more_moss = np.clip(selva.smoothstep(0.08, 0.25, hollow) * (0.4 + 0.8 * lobes) - lichen, 0.0, 1.0) * (1.0 - moss)
    moss_colour = np.array([0.030, 0.062, 0.020]) * (1.0 - cushion[..., None]) + np.array([0.06, 0.095, 0.025]) * cushion[..., None]
    albedo = albedo * (1.0 - more_moss[..., None]) + moss_colour * more_moss[..., None]
    stain = selva.run_down(crust * 0.7, 40.0, down=-1, wrap=True) * (1.0 - crust) * (0.5 + 0.5 * mid)
    albedo *= (1.0 - 0.45 * stain)[..., None]
    height = height + 0.5 * more_moss * (0.5 + cushion)
    roughness = np.clip(0.82 + 0.12 * grain - 0.1 * moss - 0.08 * more_moss + 0.05 * stain, 0.0, 1.0)
    occlusion = np.minimum(np.clip(1.0 - 0.5 * cracks - 0.4 * pits, 0.0, 1.0),
                           selva.occlusion(height, texel, radii_mm=(3.0, 12.0, 40.0), strength=0.85))
    albedo *= (0.85 + 0.15 * occlusion)[..., None]
    selva.save_map(ctx, "SelvaRuins", "Albedo", albedo)
    selva.save_map(ctx, "SelvaRuins", "Normal", selva.normal_map(height, (RUIN_TILE * 1000.0 / n,) * 2))
    selva.save_map(ctx, "SelvaRuins", "ORM", np.stack([occlusion, roughness, np.zeros((n, n))], axis=2))
    selva.save_map(ctx, "SelvaRuins", "Emissive", emissive)


def river_maps(ctx, rng):
    """SelvaRiver: dark teal water, ripples in its normals, glowing caustic veins (AR_River, band mid)."""
    n = RIVER_MAP
    ripples = selva.spectral_noise((n, n), rng, beta=2.8, low_cut=3.0, stretch=(2.5, 1.0))
    fine = selva.spectral_noise((n, n), rng, beta=1.6, low_cut=12.0)
    veins = np.clip(1.0 - np.abs(selva.spectral_noise((n, n), rng, beta=2.2, low_cut=4.0) - 0.5) * 14.0, 0.0, 1.0) ** 3
    albedo = np.stack([0.010 + 0.01 * fine, 0.030 + 0.015 * fine, 0.034 + 0.015 * fine], axis=2)
    height = 3.0 * ripples + 0.6 * fine
    # Silt clouding the water in drifts and a film of pollen in the slack places, which dulls its gloss (from its own
    # generator: `rng` goes on to the ruins and the pipe rack).
    detail = np.random.default_rng(SEED + 2)
    silt = selva.spectral_noise((n, n), detail, beta=2.4, low_cut=3.0, stretch=(2.5, 1.0))
    film = selva.smoothstep(0.62, 0.8, selva.spectral_noise((n, n), detail, beta=2.0, low_cut=6.0)) * (1.0 - veins)
    albedo = albedo * (0.85 + 0.3 * silt[..., None]) + film[..., None] * np.array([0.02, 0.022, 0.012])
    selva.save_map(ctx, "SelvaRiver", "Albedo", albedo)
    selva.save_map(ctx, "SelvaRiver", "Normal", selva.normal_map(height * (1.0 - 0.6 * film), (1.0, 1.0)))
    selva.save_map(ctx, "SelvaRiver", "ORM", np.stack([np.ones((n, n)), 0.05 + 0.25 * film, np.zeros((n, n))], axis=2))
    selva.save_map(ctx, "SelvaRiver", "Emissive", veins * 0.8)
