"""Selva hardware (PRD GM-20, Phase 10): the industrial pieces around the deck, from the reference demo, on one 2048²
trim atlas (SelvaHardware); every piece's front faces Blender +Y (Unity +Z, toward the deck when placed).

- Speaker / SpeakerMirror (AR_Hardware, slot 1 AR_SpeakerRings, low): the demo's 3.2 m stack, three tolex cabinets
  with rounded edges, perforated grille fronts in steel frames, corner protectors and handles; five woofers (cast flange,
  rolled surround glowing magenta, curved paper cone pumping with the low strikes, domed cap), an exponential horn with a
  glowing lip and two bass ports. Seen from a few metres, so they're smooth: true-scale textures, 28–40-sided woofers,
  every cabinet edge rounded (bmesh bevel, the flat faces kept flat); beside it a column of tzolk'in day
  signs (the calendar wheel's, SelvaCalendar) in cartouches with amber LED ticks between them (slot 2, AR_SodiumLamps,
  rms), on the stack's right as seen from the deck (SpeakerMirror: its left, so each column stands toward the deck's
  axis); beside each stack a pole flies a woven banner, the mallets' grip brocade (PEPEN, PEJEL,
  XPOCOC, the stars and SAT seeds, _brocade.py) in the weavers' threads, its figures faintly lit (slot 3, AR_Banner) and
  swaying in the wind (COLOR.a).
- SignBoardA / SignBoardB (AR_Signs, slots AR_Sign_Lacandona / AR_Sign_CeibaNet): a 6 × 1.5 m board framed above and
  below by the marimba's frieze (BE CHON around PEJEL) in its own colours; Unity sets the text (TextMeshPro) in front.
  The boards hang from the machinery's gantries (SelvaMachinery), and its street lamps light the deck."""

import math

import bmesh
import numpy as np
from mathutils import Matrix, Vector, geometry

import _brocade as brocade
import _selva as selva
import nm_blender as nm
import SelvaCalendar as calendar

DEPENDS = ["Selva/SelvaCalendar.py"]

SEED = 3105
MAP = 2048

# The atlas: (u0, u1, v0, v1).
CABINET = (0.000, 0.500, 0.500, 1.000)    # tolex, TOLEX_M square at true scale
GRILLE = (0.500, 1.000, 0.500, 1.000)     # a cabinet's perforated front, GRILLE_M square at true scale
WOOFER = (0.625, 1.000, 0.250, 0.500)     # u once round a woofer; v from the flange's edge to the cap's tip
HORN = (0.250, 0.500, 0.000, 0.375)       # moulded plastic: the horn's walls and flange, the ports
BANNER = (0.500, 0.625, 0.000, 0.500)
METAL = (0.625, 1.000, 0.000, 0.250)
SIGN = (0.000, 0.500, 0.375, 0.500)
GLYPHS = [(0.000, 0.125, 0.000, 0.375), (0.125, 0.250, 0.000, 0.375)]   # the glyph column: its lower and upper panels

RINGS = (1.0, 0.0, 0.0)       # AR_SpeakerRings
AMBER = (0.0, 1.0, 0.0)       # AR_SodiumLamps: the glyph column
WOVEN = (0.0, 0.0, 1.0)       # AR_Banner
NONE = (0.0, 0.0, 0.0)

SIGN_SIZE = (6.0, 0.12, 1.5)
SIGN_FRIEZE = 0.17            # the frieze bands' height on the board
SIGN_TILES = 10               # frieze tiles across the board
BANNER_SIZE = (0.36, 1.30)
GLYPH_DAYS = ["Imix", "Ik'", "Ak'bal", "K'an", "Chikchan", "Kimi", "Lamat", "Muluk"]   # bottom to top
GLYPH_PANEL_MM = (2000.0, 6000.0)   # a panel's drawing, at the wheel's scale (its line widths): the glyphs, 640 mm
BUDGETS = {"Speaker": 8000, "SpeakerMirror": 8000, "SignBoardA": 2000, "SignBoardB": 2000}

TOLEX_M = 1.5                 # metres the tolex and grille regions span (the largest face, 1.4 m, fits)
GRILLE_M = 1.5
STEEL_M = 0.6                 # the steel's projection (frames, protectors, handles, the column's cap)
GRILLE_PITCH = 0.014          # perforation: holes 9 mm across, 14 mm apart, staggered
CABINET_ROUND = 0.03          # the cabinets' rounded edges (m), in three steps
FRAME = 0.025                 # the grille's steel frame, inside the rounds
PORT_RADIUS = 0.055           # the bass ports' tubes
# The stack's cabinets (lo, hi), bottom to top, and its woofers: (x, z, radius, sides); the top one's x is × hand.
CABINETS = [((-0.70, -0.45, -0.05), (0.70, 0.45, 1.30)), ((-0.65, -0.42, 1.30), (0.65, 0.45, 2.40)),
            ((-0.55, -0.40, 2.40), (0.55, 0.45, 3.20))]
WOOFERS = [(-0.33, 0.62, 0.27, 40), (0.33, 0.62, 0.27, 40), (-0.30, 1.85, 0.22, 36), (0.30, 1.85, 0.22, 36),
           (0.24, 2.80, 0.15, 28)]


def region(r, s, t):
    return r[0] + (r[1] - r[0]) * min(max(s, 0.0), 1.0), r[2] + (r[3] - r[2]) * min(max(t, 0.0), 1.0)


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    hardware_maps(ctx, rng)

    builders = {"Speaker": speaker("Speaker", 1.0), "SpeakerMirror": speaker("SpeakerMirror", -1.0), "SignBoardA": sign_board("SignBoardA", (1.0, 0.0, 0.0)),
                "SignBoardB": sign_board("SignBoardB", (0.0, 1.0, 0.0))}
    entries = []
    for name, b in builders.items():
        # The speakers' rounds and rolls turn in steps of up to 45°: smooth below 50° (their flat faces are marked sharp).
        triangles = b.finish(sharp_angle=math.radians(50.0 if name.startswith("Speaker") else 40.0))
        obj = b.to_object(ctx)
        selva.lightmap_unwrap(obj)
        mesh, _ = selva.export_module(ctx, obj, name)
        entries.append(selva.module_entry(name, mesh, triangles, BUDGETS[name]))
        print(f"[SelvaHardware] {name}: {triangles} triangles")
    selva.write_sidecar(ctx, "SelvaHardware", entries)


# ---------------------------------------------------------------- geometry

def box(b, lo, hi, faces, slots=NONE):
    """An axis-aligned box from lo to hi (x, y, z); faces {"+y": region, …} maps each face onto its whole region (a
    missing face is left out; "*" covers the rest). slots per face: a tuple or {face: tuple}."""
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    quads = {
        "+y": [(x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)],
        "-y": [(x1, y0, z0), (x0, y0, z0), (x0, y0, z1), (x1, y0, z1)],
        "+x": [(x1, y1, z0), (x1, y0, z0), (x1, y0, z1), (x1, y1, z1)],
        "-x": [(x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)],
        "+z": [(x0, y1, z1), (x1, y1, z1), (x1, y0, z1), (x0, y0, z1)],
        "-z": [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)],
    }
    normals = {"+y": (0, 1, 0), "-y": (0, -1, 0), "+x": (1, 0, 0), "-x": (-1, 0, 0), "+z": (0, 0, 1), "-z": (0, 0, -1)}
    for name, corners in quads.items():
        r = faces.get(name, faces.get("*"))
        if r is None:
            continue
        weights = slots.get(name, NONE) if isinstance(slots, dict) else slots
        verts = [b.vert(c) for c in corners]
        uvs = [region(r, 0.0, 0.0), region(r, 1.0, 0.0), region(r, 1.0, 1.0), region(r, 0.0, 1.0)]
        b.face(verts, uvs, weights, facing=normals[name])


def facing_forward(center):
    """A lathe's local z turned to Blender +Y, at `center`."""
    return Matrix.Translation(Vector(center)) @ Matrix.Rotation(math.radians(-90.0), 4, "X")


def projected(rect, span, center):
    """uv_of for shell(): a point on its face's two in-plane axes (y, z on ±X; x, z on ±Y; x, y on ±Z), in metres from
    `center`, over `span` metres of rect: true scale (no face stretched), every face centred on the region."""
    def uv(co, normal, rounded):
        axis = max(range(3), key=lambda i: abs(normal[i]))
        a, c = (1, 2) if axis == 0 else ((0, 2) if axis == 1 else (0, 1))
        return region(rect, 0.5 + (co[a] - center[a]) / span, 0.5 + (co[c] - center[c]) / span)
    return uv


def shell(b, lo, hi, bevel, segments, uv_of, slots_of=lambda normal, rounded: NONE):
    """A box from lo to hi with every edge rounded (bmesh.ops.bevel: `segments` steps of a `bevel` m round): the flat
    faces stay flat (the edges to the rounds marked sharp) and the rounds smooth, so it reads as one rounded block.
    uv_of(co, normal, rounded) and slots_of(normal, rounded) give every corner's UV and slot weights after the bevel.
    Returns its flat faces."""
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    before = set(b.bm.faces)
    v = {(i, j, k): b.vert((x1 if i else x0, y1 if j else y0, z1 if k else z0)) for i in (0, 1) for j in (0, 1) for k in (0, 1)}
    sides = [((0, 1, 0), [(0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1)]), ((0, -1, 0), [(1, 0, 0), (0, 0, 0), (0, 0, 1), (1, 0, 1)]),
             ((1, 0, 0), [(1, 1, 0), (1, 0, 0), (1, 0, 1), (1, 1, 1)]), ((-1, 0, 0), [(0, 0, 0), (0, 1, 0), (0, 1, 1), (0, 0, 1)]),
             ((0, 0, 1), [(0, 1, 1), (1, 1, 1), (1, 0, 1), (0, 0, 1)]), ((0, 0, -1), [(0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0)])]
    for normal, keys in sides:
        b.face([v[k] for k in keys], [(0.0, 0.0)] * 4, facing=normal)
    edges = list({e for vert in v.values() for e in vert.link_edges})
    rounds = set(bmesh.ops.bevel(b.bm, geom=edges, offset=bevel, offset_type="OFFSET", segments=segments, profile=0.5,
                                 affect="EDGES", clamp_overlap=True)["faces"])
    flat = []
    for face in b.bm.faces:
        if face in before:
            continue
        rounded = face in rounds
        face.normal_update()
        face.smooth = True
        weights = slots_of(face.normal, rounded)
        for loop in face.loops:
            loop[b.uv].uv = uv_of(loop.vert.co, face.normal, rounded)
            loop[b.slots] = (weights[0], weights[1], weights[2], 0.0)
        if rounded:
            for edge in face.edges:
                if any(other not in rounds for other in edge.link_faces):
                    edge.smooth = False
        else:
            flat.append(face)
    return flat


def circle(x, z, radius, sides=24):
    """An outline for baffle(): a circle of `sides` points in Blender x, z."""
    return [(x + radius * math.cos(2.0 * math.pi * k / sides), z + radius * math.sin(2.0 * math.pi * k / sides)) for k in range(sides)]


def baffle(b, face, holes, uv_of):
    """Replaces a cabinet's flat front `face` (+Y) with a baffle cut for its drivers (`holes`: outlines in x, z), so the
    cones, the horn's flare and the ports show their depth; each driver's flange or lip covers its cut's edge."""
    corners = [loop.vert for loop in face.loops]
    y = corners[0].co.y
    bmesh.ops.delete(b.bm, geom=[face], context="FACES_ONLY")
    outlines = [[(v.co.x, v.co.z) for v in corners]] + holes
    verts = corners + [b.vert((x, y, z)) for hole in holes for x, z in hole]
    front = Vector((0.0, 1.0, 0.0))
    for tri in geometry.tessellate_polygon(outlines):
        tri_verts = [verts[i] for i in tri]
        b.face(tri_verts, [uv_of(v.co, front, False) for v in tri_verts], NONE, facing=tuple(front))


def woofer(b, center, radius, sides):
    """A woofer facing +Y: a cast flange (its bolts painted), a rolled surround glowing in the speaker's colour, a curved
    paper cone and a domed dust cap. The cone pumps toward the deck with the low strikes (Motion: 1 inside the surround,
    easing to 0 at the flange, by radius so split verts move together), the big woofers most."""
    r = radius
    cx, cz, roll = r - 0.017, 0.016, 0.025
    arc = [(cx + roll * math.cos(math.pi * k / 4.0), cz + roll * math.sin(math.pi * k / 4.0)) for k in (1, 2, 3)]
    depth = 0.31 * r
    cone = [(r - 0.042 + (0.24 * r - (r - 0.042)) * f, cz - depth * f ** 1.25) for f in (0.5, 1.0)]
    base = cone[-1][1]
    profile = ([(r + 0.040, -0.010), (r + 0.040, 0.012), (r + 0.008, cz)] + arc + [(r - 0.042, cz)] + cone
               + [(0.235 * r, base + 0.006), (0.15 * r, base + 0.06 * r), (0.0, base + 0.085 * r)])
    bands = [(0.0, 0.06), (0.06, 0.2), (0.2, 0.2625), (0.2625, 0.325), (0.325, 0.3875), (0.3875, 0.45), (0.45, 0.65),
             (0.65, 0.85), (0.85, 0.88), (0.88, 0.95), (0.95, 1.0)]
    scale = radius / 0.27

    def weight(co):
        rr = math.hypot(co.x - center[0], co.z - center[2])
        return scale * min(1.0, max(0.0, (r + 0.008 - rr) / 0.05))

    with b.moving(weight):
        # The surround glows (segments 2–5); the cone's outer part (6) takes its light, through its map's emission.
        b.lathe(None, profile, sides, bands, slots=lambda seg: RINGS if 2 <= seg <= 6 else NONE, u_range=WOOFER[:2],
                matrix=facing_forward(center))


def horn(b, center, mouth, throat, depth):
    """A horn tweeter facing +Y: an exponential flare in four steps from the throat back in the cabinet to the mouth,
    framed by a flange whose inner lip glows (slot 1)."""
    cx, cy, cz = center
    front = cy + 0.008
    steps = 4
    rings = []
    for k in range(steps + 1):
        f = k / steps
        g = (math.exp(2.2 * f) - 1.0) / (math.exp(2.2) - 1.0)
        hx, hz = throat[0] + (mouth[0] - throat[0]) * g, throat[1] + (mouth[1] - throat[1]) * g
        y = front - depth * (1.0 - f)
        rings.append([(cx - hx, y, cz - hz), (cx + hx, y, cz - hz), (cx + hx, y, cz + hz), (cx - hx, y, cz + hz)])
    verts = [[b.vert(q) for q in ring] for ring in rings]
    for k in range(steps):
        for w in range(4):
            j = (w + 1) % 4
            quad = [verts[k][w], verts[k][j], verts[k + 1][j], verts[k + 1][w]]
            mid = sum((Vector(v.co) for v in quad), Vector()) / 4.0
            uvs = [region(HORN, w / 4.0, 0.8 * k / steps), region(HORN, (w + 1) / 4.0, 0.8 * k / steps),
                   region(HORN, (w + 1) / 4.0, 0.8 * (k + 1) / steps), region(HORN, w / 4.0, 0.8 * (k + 1) / steps)]
            b.face(quad, uvs, NONE, facing=(cx - mid.x, 0.0, cz - mid.z))
    b.face(verts[0], [region(HORN, 0.45, 0.8), region(HORN, 0.55, 0.8), region(HORN, 0.55, 0.82), region(HORN, 0.45, 0.82)],
           NONE, facing=(0.0, 1.0, 0.0))
    # The flange: a frame round the mouth, its inner lip on the region's glowing top edge, its outer sides back to the front.
    lip = 0.03
    outer = [(cx - mouth[0] - lip, cz - mouth[1] - lip), (cx + mouth[0] + lip, cz - mouth[1] - lip),
             (cx + mouth[0] + lip, cz + mouth[1] + lip), (cx - mouth[0] - lip, cz + mouth[1] + lip)]
    out_front = [b.vert((x, front, z)) for x, z in outer]
    out_back = [b.vert((x, cy - 0.004, z)) for x, z in outer]
    for w in range(4):
        j = (w + 1) % 4
        b.face([verts[steps][w], out_front[w], out_front[j], verts[steps][j]],
               [region(HORN, w / 4.0, 0.99), region(HORN, w / 4.0, 0.88), region(HORN, (w + 1) / 4.0, 0.88),
                region(HORN, (w + 1) / 4.0, 0.99)], RINGS, facing=(0.0, 1.0, 0.0))
        side = Vector((outer[w][0] + outer[j][0] - 2.0 * cx, 0.0, outer[w][1] + outer[j][1] - 2.0 * cz))
        b.face([out_back[w], out_back[j], out_front[j], out_front[w]],
               [region(HORN, w / 4.0, 0.84), region(HORN, (w + 1) / 4.0, 0.84), region(HORN, (w + 1) / 4.0, 0.87),
                region(HORN, w / 4.0, 0.87)], NONE, facing=tuple(side))


def port(b, center, radius):
    """A bass port facing +Y: a rounded lip into a dark tube."""
    profile = [(radius + 0.016, 0.0), (radius + 0.004, 0.006), (radius, -0.006), (radius, -0.16), (0.0, -0.16)]
    b.lathe(None, profile, 20, [(0.0, 0.05), (0.05, 0.1), (0.1, 0.6), (0.6, 0.65)], u_range=HORN[:2],
            matrix=facing_forward(center))


def cabinet(b, lo, hi, hand, protect_bottom, handle, holes):
    """A cabinet: a tolex shell with rounded edges, its front a perforated grille baffle cut for its drivers (`holes`,
    baffle()) inside a steel frame, steel protectors on its front corners (the top ones; the bottom ones too on the
    floor), a steel handle on the side away from the glyph column when `handle`."""
    x0, y0, z0 = lo
    x1, y1, z1 = hi
    center = ((x0 + x1) * 0.5, (y0 + y1) * 0.5, (z0 + z1) * 0.5)
    tolex = projected(CABINET, TOLEX_M, center)
    grille = projected(GRILLE, GRILLE_M, center)
    steel = projected(METAL, STEEL_M, center)
    flat = shell(b, lo, hi, CABINET_ROUND, 3,
                 lambda co, n, rounded: grille(co, n, rounded) if not rounded and n.y > 0.9 else tolex(co, n, rounded))
    baffle(b, next(face for face in flat if face.normal.y > 0.9), holes, grille)
    i0, i1 = x0 + CABINET_ROUND, x1 - CABINET_ROUND
    k0, k1 = z0 + CABINET_ROUND, z1 - CABINET_ROUND
    proud = y1 + 0.012
    for blo, bhi in (((i0, y1 - 0.004, k0), (i1, proud, k0 + FRAME)), ((i0, y1 - 0.004, k1 - FRAME), (i1, proud, k1)),
                     ((i0, y1 - 0.004, k0 + FRAME), (i0 + FRAME, proud, k1 - FRAME)),
                     ((i1 - FRAME, y1 - 0.004, k0 + FRAME), (i1, proud, k1 - FRAME))):
        shell(b, blo, bhi, 0.004, 1, steel)
    for x, sx in ((x0, -1.0), (x1, 1.0)):
        for z, sz in ((z1, 1.0),) + (((z0, -1.0),) if protect_bottom else ()):
            corner_lo = (min(x - sx * 0.06, x + sx * 0.012), y1 - 0.06, min(z - sz * 0.06, z + sz * 0.012))
            corner_hi = (max(x - sx * 0.06, x + sx * 0.012), y1 + 0.016, max(z - sz * 0.06, z + sz * 0.012))
            shell(b, corner_lo, corner_hi, 0.01, 2, steel)
    if handle:
        side = x1 if hand > 0.0 else x0
        zc = (z0 + z1) * 0.5 + 0.1
        shell(b, (min(side, side + hand * 0.022), -0.13, zc - 0.045), (max(side, side + hand * 0.022), 0.13, zc + 0.045), 0.008,
              2, steel)


def speaker(name, hand):
    """The demo's stack, 3.2 m: a bass cabinet with two 15-inch woofers and two ports, a mid cabinet with two 12-inch, a
    top cabinet with a small woofer and a horn, every surround glowing; the glyph column on its right as seen from the
    deck (Blender −X; hand −1 mirrors it to the left) and the banner pole on the other side."""
    b = selva.Builder(name)
    woofers = [(x * (hand if radius < 0.2 else 1.0), z, radius, sides) for x, z, radius, sides in WOOFERS]
    horn_at, mouth = (-0.22 * hand, 2.80), (0.22, 0.12)
    ports = [(-0.42, 0.12), (0.42, 0.12)]
    for k, (lo, hi) in enumerate(CABINETS):
        inside = lambda z: lo[2] < z < hi[2]
        holes = [circle(x, z, radius + 0.02) for x, z, radius, _ in woofers if inside(z)]
        holes += [circle(x, z, PORT_RADIUS + 0.01, 16) for x, z in ports if inside(z)]
        if inside(horn_at[1]):
            hx, hz = mouth[0] + 0.015, mouth[1] + 0.015
            x, z = horn_at
            holes.append([(x - hx, z - hz), (x + hx, z - hz), (x + hx, z + hz), (x - hx, z + hz)])
        cabinet(b, lo, hi, hand, protect_bottom=k == 0, handle=k < 2, holes=holes)
    front = CABINETS[0][1][1] + 0.001
    for x, z, radius, sides in woofers:
        woofer(b, (x, front, z), radius, sides)
    horn(b, (horn_at[0], front, horn_at[1]), mouth, (0.05, 0.03), 0.14)
    for x, z in ports:
        port(b, (x, front, z), PORT_RADIUS)

    # The glyph column: two panels of four day signs, read from the deck (u runs toward the viewer's right, −X), each a
    # rounded block like the cabinets, and a steel cap.
    x0, x1 = sorted((-0.74 * hand, -1.22 * hand))
    for k, (z0, z1) in enumerate(((-0.05, 1.30), (1.30, 2.65))):
        u0, u1, v0, v1 = GLYPHS[k]
        picture = (u1, u0, v0, v1)
        tolex = projected(CABINET, TOLEX_M, ((x0 + x1) * 0.5, 0.0, (z0 + z1) * 0.5))

        def uv(co, n, rounded, picture=picture, z0=z0, z1=z1, tolex=tolex):
            if rounded or n.y < 0.9:
                return tolex(co, n, rounded)
            r = CABINET_ROUND
            return region(picture, (co.x - x0 - r) / (x1 - x0 - 2.0 * r), (co.z - z0 - r) / (z1 - z0 - 2.0 * r))

        shell(b, (x0, -0.36, z0), (x1, 0.36, z1), CABINET_ROUND, 3, uv,
              slots_of=lambda n, rounded: AMBER if not rounded and n.y > 0.9 else NONE)
    shell(b, (x0 - 0.03, -0.39, 2.65), (x1 + 0.03, 0.39, 2.71), 0.01, 2, projected(METAL, STEEL_M, ((x0 + x1) * 0.5, 0.0, 2.68)))

    # The banner pole at the back, on the stack's other side, its crossbar out to the side, the banner hanging from it.
    pole = 0.80 * hand
    b.lathe((pole, -0.40, -0.05), [(0.032, 0.0), (0.028, 3.60), (0.0, 3.64)], 12,
            [(METAL[2], METAL[2] + 0.2), (METAL[2] + 0.2, METAL[2] + 0.25)], u_range=METAL[:2])
    box(b, (min(pole, 1.22 * hand), -0.415, 3.45), (max(pole, 1.22 * hand), -0.385, 3.48), {"*": METAL})
    banner(b, x0=0.83 if hand > 0 else -0.83 - BANNER_SIZE[0], top=3.45, y=-0.40)
    return b


def banner(b, x0, top, y):
    """The woven banner: a sheet with a gentle wave, two-sided, its weight for the wind growing toward the hem."""
    width, height = BANNER_SIZE
    rows, cols = 10, 3
    for side in (1.0, -1.0):
        verts = []
        for r in range(rows + 1):
            t = r / rows
            row = []
            for c in range(cols + 1):
                s = c / cols
                wave = 0.025 * math.sin(t * 5.0 + s * 2.5) * t
                row.append(b.vert((x0 + s * width, y + wave + side * 0.0015, top - t * height)))
            verts.append(row)
        for r in range(rows):
            for c in range(cols):
                quad = [verts[r + 1][c], verts[r + 1][c + 1], verts[r][c + 1], verts[r][c]]
                uvs = [region(BANNER, c / cols, 1.0 - (r + 1) / rows), region(BANNER, (c + 1) / cols, 1.0 - (r + 1) / rows),
                       region(BANNER, (c + 1) / cols, 1.0 - r / rows), region(BANNER, c / cols, 1.0 - r / rows)]
                winds = [(r + 1) / rows, (r + 1) / rows, r / rows, r / rows]
                if side < 0.0:
                    quad.reverse()
                    uvs.reverse()
                    winds.reverse()
                face = b.bm.faces.new(quad)
                for loop, uv, w in zip(face.loops, uvs, winds):
                    loop[b.uv].uv = uv
                    loop[b.slots] = (*WOVEN, w)
                face.smooth = True


def sign_board(name, slots):
    """The board, centred on its origin; its face (+Y) carries the frame and the frieze bands."""
    b = selva.Builder(name)
    w, d, h = SIGN_SIZE
    box(b, (-w * 0.5, -d * 0.5, -h * 0.5), (w * 0.5, d * 0.5, h * 0.5), {"+y": SIGN, "*": METAL}, slots={"+y": slots})
    # A shallow hood over the board.
    box(b, (-w * 0.5 - 0.05, -d * 0.5 - 0.02, h * 0.5), (w * 0.5 + 0.05, d * 0.5 + 0.12, h * 0.5 + 0.04), {"*": METAL})
    return b


# ---------------------------------------------------------------- the SelvaHardware atlas

def woven(ink, width, height):
    """A woven cell grid (rows along v, -1 = ground) at width × height pixels: (albedo, coverage), row 0 at the bottom,
    each row a float of weft with a thin gap, supersampled (as the mallets' grips, _brocade.draw_grip)."""
    rows, cols = ink.shape
    s = 4
    fx = (np.arange(width * s) + 0.5) / (width * s) * cols
    fy = (np.arange(height * s) + 0.5) / (height * s) * rows
    i = np.minimum(fx.astype(int), cols - 1)
    j = np.minimum(fy.astype(int), rows - 1)
    in_row = np.abs(fy - j - 0.5) < 0.5 - brocade.ROW_GAP * 0.5
    cells = ink[j[:, None], i[None, :]]
    covered = ((cells >= 0) & in_row[:, None]).astype(float)
    threads = np.array(brocade.GRIP_THREADS)
    rgb = threads[np.maximum(cells, 0)] * covered[..., None] + np.array(brocade.GRIP_GROUND) * (1.0 - covered[..., None])
    return rgb.reshape(height, s, width, s, 3).mean(axis=(1, 3)), covered.reshape(height, s, width, s).mean(axis=(1, 3))


def hardware_maps(ctx, rng):
    n = MAP
    U, V = np.meshgrid((np.arange(n) + 0.5) / n, (np.arange(n) + 0.5) / n)
    albedo = np.full((n, n, 3), 0.02)
    emissive = np.zeros((n, n, 3))
    height = np.zeros((n, n))
    roughness = np.full((n, n), 0.6)
    metallic = np.zeros((n, n))
    grain = selva.spectral_noise((n, n), rng, beta=1.2, low_cut=64.0)
    mottle = selva.spectral_noise((n, n), rng, beta=2.6, low_cut=4.0)

    def local(r):
        mask = (U >= r[0]) & (U < r[1]) & (V >= r[2]) & (V < r[3])
        return mask, (U - r[0]) / (r[1] - r[0]), (V - r[2]) / (r[3] - r[2])

    # Cabinets: black tolex at true scale (TOLEX_M across the region): a pebbled grain, worn smoother and a little lighter
    # in patches. The edges, frames and corners are geometry now (steel).
    m, s, t = local(CABINET)
    pebble = selva.spectral_noise((n, n), rng, beta=0.5, low_cut=400.0)
    wear = np.clip((selva.spectral_noise((n, n), rng, beta=2.4, low_cut=3.0) - 0.62) * 4.0, 0.0, 1.0)
    albedo[m] = (0.017 + 0.010 * pebble[m] + 0.020 * wear[m])[:, None] * np.ones(3)
    roughness[m] = 0.72 + 0.12 * pebble[m] - 0.25 * wear[m]
    metallic[m] = 0.0
    height[m] = 0.9 * pebble[m] * (1.0 - 0.6 * wear[m])

    # Grille fronts: black perforated steel at true scale (GRILLE_M across), round holes GRILLE_PITCH apart, staggered,
    # antialiased; the cabinet's dark inside shows through them.
    m, s, t = local(GRILLE)
    pitch = GRILLE_PITCH / GRILLE_M
    gy = t / (pitch * 0.866)
    row = np.floor(gy)
    hx = np.mod(s / pitch + 0.5 * (row % 2), 1.0) - 0.5
    hy = (np.mod(gy, 1.0) - 0.5) * 0.866
    hole = 1.0 - selva.smoothstep(0.0042, 0.0050, np.hypot(hx, hy) * GRILLE_PITCH)
    plate = 1.0 - hole
    albedo[m] = ((0.030 + 0.012 * mottle[m]) * plate[m] + 0.003 * hole[m])[:, None] * np.ones(3)
    metallic[m] = 0.75 * plate[m]
    roughness[m] = 0.42 * plate[m] + 0.9 * hole[m]
    height[m] = 0.8 * plate[m]

    # The glyph column's panels: four day signs each in their cartouches (the wheel's drawing, SelvaCalendar), LED ticks
    # between them; white here, amber in AR_SodiumLamps' colour.
    for k, rect in enumerate(GLYPHS):
        i0, i1, j0, j1 = (int(round(c * n)) for c in rect)
        d = brocade.Drawing(*GLYPH_PANEL_MM)
        for g in range(4):
            cy = -2250.0 + 1500.0 * g
            place = calendar.Placed(d, "glyphs", 0.0, cy, 640.0, math.pi * 0.5)
            calendar.cartouche(place)
            calendar.day_sign(place, GLYPH_DAYS[4 * k + g])
            if g:
                tick = cy - 720.0
                for x in ((-560.0, -200.0), (200.0, 560.0)):
                    d.line("leds", [(x[0], tick), (x[1], tick)], 45.0)
        glow, cover = brocade.paint(d, i1 - i0, j1 - j0, {"glyphs": brocade.WHITE, "leds": brocade.WHITE})
        panel = (slice(j0, j1), slice(i0, i1))
        albedo[panel] = 0.018 * (1.0 - cover[..., None]) + cover[..., None] * (0.05 + glow * 0.2)
        emissive[panel] = glow * 0.5         # lit like a sign, not a lamp
        height[panel] = 0.3 * cover
        roughness[panel] = 0.4
        metallic[panel] = 0.0

    # Woofers (v from the flange's edge to the cap's tip, u once round): a cast flange with eight bolts, the rolled rubber
    # surround glowing along its crest, a paper cone with radial fibres and two ribs, a glossy domed cap.
    m, s, t = local(WOOFER)
    flange = m & (t < 0.2)
    surround = m & (t >= 0.2) & (t < 0.45)
    cone = m & (t >= 0.45) & (t < 0.85)
    cap = m & (t >= 0.85)
    albedo[flange] = (0.09 + 0.04 * mottle[flange])[:, None] * np.ones(3)
    metallic[flange] = 1.0
    roughness[flange] = 0.45
    height[flange] = 0.4 * grain[flange]
    bolts = flange & (((np.mod(s * 8.0, 1.0) - 0.5) / 0.09) ** 2 + ((t - 0.13) / 0.035) ** 2 < 1.0)
    albedo[bolts] = 0.28
    roughness[bolts] = 0.3
    height[bolts] = 1.2
    groove = flange & (np.abs(t - 0.075) < 0.008)
    albedo[groove] = 0.03
    across = np.sin(np.clip((t - 0.2) / 0.25, 0.0, 1.0) * np.pi)
    albedo[surround] = np.array([0.10, 0.04, 0.07])
    roughness[surround] = 0.3
    emissive[surround] = (0.3 + 0.7 * across[surround] ** 1.5)[:, None] * np.ones(3)
    fibres = selva.spectral_noise((n, n), rng, beta=2.2, low_cut=16.0, stretch=(1.0, 6.0))   # smooth: no aliasing
    ribs = np.exp(-((t - 0.58) / 0.012) ** 2) + np.exp(-((t - 0.72) / 0.012) ** 2)
    # The cone (the speaker pass): charcoal paper, felted and faintly streaked along its radius, pressed rings near its
    # rim, glue lines at the surround and the cap; satin, so its curve catches the light; the glowing surround's light
    # falls on its outer edge (emission, AR_SpeakerRings). The cap: glossy black, spun rings, an embossed ring.
    speaker = np.random.default_rng(SEED + 2)
    felt = selva.spectral_noise((n, n), speaker, beta=1.0, low_cut=60.0)
    tc = np.clip((t - 0.45) / 0.40, 0.0, 1.0)
    pressed = sum(np.exp(-((tc - r0) / 0.012) ** 2) for r0 in (0.08, 0.15, 0.22))
    glue = np.exp(-(tc / 0.025) ** 2) + np.exp(-((1.0 - tc) / 0.03) ** 2)
    paper = (0.032 + 0.008 * (felt - 0.5) + 0.005 * (fibres - 0.5) + 0.006 * (pressed + ribs)) * (1.0 - 0.45 * glue)
    albedo[cone] = (paper[..., None] * np.array([1.0, 0.98, 0.96]))[cone]
    roughness[cone] = (0.56 + 0.08 * (felt - 0.5) - 0.06 * pressed - 0.2 * glue)[cone]
    height[cone] = (0.3 * fibres + 0.6 * (pressed + ribs) + 0.1 * felt - 0.2 * glue)[cone]
    emissive[cone] = ((0.12 * np.exp(-tc / 0.12))[..., None] * np.ones(3))[cone]
    tp = np.clip((t - 0.85) / 0.15, 0.0, 1.0)
    spun = 0.5 + 0.5 * np.cos(tp * 2.0 * np.pi * 20.0)
    emboss = np.exp(-((tp - 0.55) / 0.04) ** 2)
    fillet = np.exp(-(tp / 0.08) ** 2)
    albedo[cap] = ((0.016 + 0.012 * np.exp(-((tp - 0.64) / 0.015) ** 2) - 0.006 * fillet)[..., None] * np.ones(3))[cap]
    roughness[cap] = (0.2 + 0.04 * spun + 0.25 * fillet)[cap]
    height[cap] = (0.04 * spun + 0.5 * emboss + 0.3 * fillet)[cap]

    # Moulded plastic (the horn, its flange, the ports): fine ribs along the flare, the flange's inner lip glowing.
    m, s, t = local(HORN)
    rib = np.abs(np.mod(s * 48.0, 1.0) - 0.5) < 0.12
    albedo[m] = (0.014 + 0.006 * mottle[m])[:, None] * np.ones(3)
    roughness[m] = 0.5
    height[m] = 0.4 * (rib[m] & (t[m] < 0.8))
    rim = m & (t > 0.95)
    emissive[rim] = 0.9

    # The banner: the grips' woven brocade, upright (the first grip panel turned to hang), its threads faintly lit.
    m, s, t = local(BANNER)
    ink = brocade.grip_ink()[:, :brocade.GRIP_PANEL[1]].T[::-1].copy()
    rows = int(m[:, int(n * (BANNER[0] + BANNER[1]) * 0.5)].sum())
    cols = int(m[int(n * (BANNER[2] + BANNER[3]) * 0.5)].sum())
    art, coverage = woven(ink, cols, rows)
    j0, i0 = int(np.argmax(m[:, int(n * BANNER[0]) + 1])), int(n * BANNER[0])
    albedo[j0:j0 + rows, i0:i0 + cols] = art
    emissive[j0:j0 + rows, i0:i0 + cols] = art * coverage[..., None] * 0.9
    height[j0:j0 + rows, i0:i0 + cols] = 0.4 * coverage
    roughness[m] = 0.85

    # Steel: dark brushed, tiling along u.
    m, s, t = local(METAL)
    brushed = selva.spectral_noise((n, n), rng, beta=2.0, low_cut=8.0, stretch=(8.0, 1.0))
    albedo[m] = (0.06 + 0.05 * brushed[m])[:, None] * np.array([1.0, 1.0, 1.04])
    metallic[m] = 1.0
    roughness[m] = 0.32 + 0.15 * mottle[m]

    # The sign's face: dark panel, a faint hex grid, the frieze in bands along its top and bottom.
    m, s, t = local(SIGN)
    j0 = int(np.argmax(m[:, 1]))
    rows = int(m[:, 1].sum())
    cols = int(m[j0].sum())
    albedo[m] = 0.014 + 0.006 * mottle[m][:, None]
    roughness[m] = 0.55
    hx = np.abs(np.mod(s * 60.0, 1.0) - 0.5) < 0.03
    hy = np.abs(np.mod(t * 15.0, 1.0) - 0.5) < 0.03
    grid = m & (hx | hy)
    emissive[grid] = 0.05
    band = int(round(rows * SIGN_FRIEZE / SIGN_SIZE[2]))
    tile = int(round(cols / SIGN_TILES))
    glow, cover = brocade.draw(tile, band)
    strip_glow = np.tile(glow, (1, SIGN_TILES + 1, 1))[:, :cols]
    strip_cover = np.tile(cover, (1, SIGN_TILES + 1))[:, :cols]
    for start in (j0, j0 + rows - band):
        sl = (slice(start, start + band), slice(0, cols))
        emissive[sl] = strip_glow
        albedo[sl] = albedo[sl] * (1.0 - strip_cover[..., None]) + strip_cover[..., None] * (0.04 + strip_glow * 0.2)

    # Road wear (the texture-quality pass, from its own generator so the maps above keep their noise): scuffs and
    # scratches on the tolex and the steel, dust settled on the grilles and in the woofers' surrounds.
    detail = np.random.default_rng(SEED + 1)
    dust = selva.smoothstep(0.55, 0.85, selva.spectral_noise((n, n), detail, beta=2.0, low_cut=8.0))

    def window(r):
        return slice(int(round(r[2] * n)), int(round(r[3] * n))), slice(int(round(r[0] * n)), int(round(r[1] * n)))

    for r, count, length, half, value in ((CABINET, 260, (20.0, 140.0), 0.6, 0.035), (METAL, 200, (10.0, 90.0), 0.35, 0.10)):
        w = window(r)
        shape = (w[0].stop - w[0].start, w[1].stop - w[1].start)
        span_mm = (TOLEX_M if r is CABINET else STEEL_M) * 1000.0
        scratch = selva.scratches(shape, (span_mm, span_mm * shape[0] / shape[1]), detail, count, length, half_mm=half)
        albedo[w] += (scratch * value)[..., None]
        roughness[w] -= 0.12 * scratch
        height[w] -= 0.3 * scratch
    m, s, t = local(GRILLE)
    albedo[m] += (dust[m] * 0.025 * (1.0 - 0.8 * hole[m]))[:, None]
    roughness[m] += 0.2 * dust[m]
    m, s, t = local(WOOFER)
    settled = m & (t >= 0.2) & (t < 0.85)
    albedo[settled] += (dust[settled] * 0.02)[:, None]

    occlusion = np.ones((n, n))
    for r in (CABINET, GRILLE, WOOFER, HORN, BANNER, METAL, SIGN) + tuple(GLYPHS):
        w = window(r)
        occlusion[w] = np.minimum(occlusion[w], selva.occlusion(height[w], (1.0, 1.0), radii_mm=(2.0, 6.0, 18.0),
                                                                strength=0.7, wrap=False))
    albedo *= (0.85 + 0.15 * occlusion)[..., None]

    texel = (1.0, 1.0)
    selva.save_map(ctx, "SelvaHardware", "Albedo", albedo)
    selva.save_map(ctx, "SelvaHardware", "Normal", selva.normal_map(height, texel, wrap=False))
    selva.save_map(ctx, "SelvaHardware", "ORM", np.stack([occlusion, np.clip(roughness, 0.05, 1.0), metallic], axis=2))
    selva.save_map(ctx, "SelvaHardware", "Emissive", emissive)
