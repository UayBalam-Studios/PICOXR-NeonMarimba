"""Kiosco de Jovel kit helpers (PRD GM-35, 5.7; the Kiosco feature, part 2), shared by the Kiosco scripts. Not an asset:
build_all hashes kit/Kiosco/_*.py, the helpers declared in DEPENDS and the files in INPUTS into every Kiosco asset.

The plaza is the reference standalone's (Reference/kiosco_de_jovel_src/plaza.js), rebuilt here part by part, its
geometry written the standalone's way so it ports line by line:
- `KPart` is plaza.js's Mesh: `_pakal.Part` (crypt.js's Mesh, the same API as the standalone's common.js) plus plaza.js's
  own builders (`surface`, `quad_out`, `fan`, `card`, `vstrip`) and two-sided faces (`double`: the standalone draws its
  lattice, lace, papel picado and leaves with culling off; NM_Lit culls, so they're built twice, back to back). Points are
  in the standalone's frame (metres, +Y up, the player faces −Z with the marimba at the origin and the bandstand's deck
  top at y = 0); each vertex lands in Blender as (x, −z, y), so Unity +Z (toward the cathedral) is the standalone's −Z
  (KioscoLayout).
- `L_()` is the standalone's LAYOUT, read from ArtSource/kiosco_layout.json (Unity's KioscoLayout, the single source; a
  test keeps it current) and turned back into the standalone's frame (z negated).
- The octagon's frames are plaza.js's: azimuth clockwise from −Z seen from above (the player's right is positive), the
  flat faces along az = 45k (face 0 straight ahead), the corners (the columns) at az = 22.5 + 45k.
- UVs are the standalone's: v = 0 is a canvas's top row. `Canvas` paints canvas-style (row 0 at the top, y down, as the
  standalone's 2D canvases do), saved as they are (`save_canvas`).
- Emission slots (vertex colour rgb) per material are named below; NM_Glow parts write their linear colour there
  (`KPart(glow=True)`, `part.slots = lin(...)`). Unity writes every reactive channel (TEXCOORD3, the glows' UV1).

Every bpy and bmesh call the kit makes goes through _pakal and _selva, whose calls were checked against the Blender Lab
MCP's API reference; this module adds only numpy and mathutils."""

import contextlib
import json
import math
import os

import numpy as np
from mathutils import Quaternion, Vector

import _pakal as pk
import _selva as selva
import nm_blender as nm

DEPENDS = ["Pakal/_pakal.py", "Selva/_selva.py", "Selva/_trim.py", "Marimba/_brocade.py", "Marimba/_marimba.py"]
INPUTS = ["ArtSource/kiosco_layout.json"]

LAYOUT_PATH = os.path.join(nm.REPO_ROOT, "ArtSource", "kiosco_layout.json")
TAU = 2.0 * math.pi
DEG = math.pi / 180.0

lin = pk.lin
qx, qy, qz = pk.qx, pk.qy, pk.qz
vadd, vsub, vscale, vdot, vcross, vnorm = pk.vadd, pk.vsub, pk.vscale, pk.vdot, pk.vcross, pk.vnorm
lerp, smooth, spline, catenary = pk.lerp, pk.smooth, pk.spline, pk.catenary
to_blender = pk.to_blender
SLOT1, SLOT2, SLOT3, NONE = pk.SLOT1, pk.SLOT2, pk.SLOT3, pk.NONE

# ---------------------------------------------------------------- the layout

_layout = None
_L = None


def layout():
    """kiosco_layout.json (Unity's KioscoLayout), read once per build."""
    global _layout
    if _layout is None:
        with open(LAYOUT_PATH, encoding="utf-8") as f:
            _layout = json.load(f)
    return _layout


def L_():
    """plaza.js's LAYOUT from the layout file: lengths as they are, z negated (Unity +Z is the standalone's −Z)."""
    global _L
    if _L is None:
        j = layout()
        k, b, p = j["kiosk"], j["body"], j["plaza"]
        _L = {
            "kiosk": {"deckR": k["deckR"], "deckT": k["deckT"], "railR": k["railR"], "railH": k["railH"], "colR": k["colR"],
                      "colH": k["colH"], "eaveY": k["eaveY"], "roofR": k["roofR"], "roofCurve": k["roofCurve"], "drumR": k["drumR"],
                      "drumY": [k["drumY0"], k["drumY1"]], "domeTop": k["domeTop"], "spireTop": k["spireTop"], "vaneY": k["vaneY"],
                      "valance": k["valance"], "bodyR": b["bodyR"], "bodyY": [b["y0"], b["y1"]], "corniceR": b["corniceR"],
                      "plinthR": b["plinthR"], "plinthH": b["plinthH"], "steps": b["steps"], "stepW": b["stepW"],
                      "chandelierY": k["chandelierY"]},
            "plaza": {"floor": p["floor"], "half": p["half"], "street": p["street"], "front": p["front"], "ringWalk": p["ringWalk"],
                      "orthWalk": p["orthWalk"], "diagWalk": p["diagWalk"], "bedH": p["bedH"], "perimeter": p["perimeter"]},
            "garland": {"count": len(j["flowers"]), "az": [j["garland"]["az0"], j["garland"]["az1"]], "y": j["garland"]["y"],
                        "size": j["garland"]["size"], "inset": j["garland"]["inset"],
                        # every flower round the eave (the garland-ring feature): (azimuth in degrees, pitch class)
                        "ring": [(f["yaw"], f["kind"]) for f in j.get("ringFlowers", [])]},
            "papel": {"poleR": j["papel"]["poleR"], "poleH": j["papel"]["poleH"], "flag": [j["papel"]["flagW"], j["papel"]["flagH"]],
                      "spacing": j["papel"]["spacing"]},
            "lights": {"strings": j["lights"]["strings"], "from": [j["lights"]["fromR"], j["lights"]["fromY"]], "to": j["lights"]["to"],
                       "toY": j["lights"]["toY"], "spacing": j["lights"]["spacing"]},
            "cathedral": {"z": -j["cathedral"]["z"], "width": j["cathedral"]["width"], "body": j["cathedral"]["body"],
                          "height": j["cathedral"]["height"], "atrium": j["cathedral"]["atrium"]},
            "castillo": {"at": [j["castillo"]["x"], j["castillo"]["y"], -j["castillo"]["z"]], "height": j["castillo"]["scale"],
                         "wheels": [[w["y"], w["radius"]] for w in j["castilloWheels"]]},
            "stalls": {"x": j["stallX"], "z": [-z for z in j["stallZ"]]},
            "balloons": {"at": [j["balloons"]["x"], j["balloons"]["y"], -j["balloons"]["z"]]},
            "mountains": {"near": j["ridges"]["near"], "far": j["ridges"]["far"]},
            "cerrito": [j["cerrito"]["x"], -j["cerrito"]["z"], j["cerrito"]["height"]],
            "guadalupe": [j["guadalupe"]["x"], -j["guadalupe"]["z"], j["guadalupe"]["height"]],
            "stillRadius": j["stillRadius"],
            # Where the player stands on the bandstand (the Kiosco realism feature: 1.5 m toward the cathedral).
            "spot": ([j["player"]["x"], j["player"]["y"], -j["player"]["z"]] if "player" in j else [0.0, 0.0, -1.5]),
            "palette": {name: value for name, value in j["palette"].items()},
            "bands": list(j["bandColors"]),
        }
        _L["palette"].setdefault("warm", "#FFE2B0")
    return _L


def PL():
    """The plaza floor, 4.3 m below the bandstand's deck."""
    return L_()["plaza"]["floor"]


def palette(name):
    """A palette colour in linear RGB."""
    return lin(L_()["palette"][name])


# The six bands' colours, low to click (the lampposts' collars): plaza.js's BANDS6.
BAND_NAMES = ("dome", "cempasuchil", "ambar", "hierro", "turquesa", "rosa")

# ---------------------------------------------------------------- frames on the octagon (plaza.js)


def dir_az(az):
    return [math.sin(az), -math.cos(az)]


def at_az(az, d, y):
    return [d * math.sin(az), y, -d * math.cos(az)]


def out_q(az):
    """Local +z points outward along az, local +x to the right seen from outside."""
    return qy(math.pi - az)


def in_q(az):
    """Local +z points back toward the centre."""
    return qy(-az)


def yaw_to(dx, dz):
    """qy(yaw_to(d)) turns local +z toward d."""
    return math.atan2(dx, dz)


def v_az(k):
    return (22.5 + 45.0 * k) * DEG


def f_az(k):
    return 45.0 * k * DEG


def apo(r):
    return r * math.cos(22.5 * DEG)


def half_w(r):
    return r * math.sin(22.5 * DEG)


def rot_y(p, a):
    return [p[0] * math.cos(a) + p[2] * math.sin(a), p[1], -p[0] * math.sin(a) + p[2] * math.cos(a)]


def az_of(x, z):
    return math.atan2(x, -z)


def octagon(r, y):
    """The octagon's corners (the columns' azimuths) at radius r."""
    return [at_az(v_az(k), r, y) for k in range(8)]


def closed_circle(r, n, y=0.0):
    return [[r * math.cos(TAU * k / n), y, r * math.sin(TAU * k / n)] for k in range(n + 1)]


def to_world(q, uw):
    """plaza.js's toWorld: a planter's local (u across, w out) in quadrant q to world (x, z)."""
    u, w = uw
    az = q * math.pi / 2.0
    a, b = dir_az(az), dir_az(az + math.pi / 2.0)
    return [w * a[0] + u * b[0], w * a[1] + u * b[1]]


def rng(seed):
    """plaza.js's rng (common.js: mulberry32), so the standalone's random placements come out the same."""
    state = [seed & 0xFFFFFFFF]

    def next_value():
        state[0] = (state[0] + 0x6D2B79F5) & 0xFFFFFFFF
        t = state[0]
        t = ((t ^ (t >> 15)) * (t | 1)) & 0xFFFFFFFF
        t ^= (t + (((t ^ (t >> 7)) * (t | 61)) & 0xFFFFFFFF)) & 0xFFFFFFFF
        return ((t ^ (t >> 14)) & 0xFFFFFFFF) / 4294967296.0
    return next_value


def in_poly(p, poly):
    c = False
    j = len(poly) - 1
    for i in range(len(poly)):
        (xi, zi), (xj, zj) = poly[i], poly[j]
        if (zi > p[1]) != (zj > p[1]) and p[0] < (xj - xi) * (p[1] - zi) / (zj - zi) + xi:
            c = not c
        j = i
    return c


# ---------------------------------------------------------------- meshes


class KPart(pk.Part):
    """plaza.js's Mesh (see the module's notes). `double` builds every face twice, back to back (two-sided)."""

    def __init__(self, name, tile=1.0, uv=None, channel_layer=False, glow=False, double=False):
        super().__init__(name, tile=tile, uv=uv, channel_layer=channel_layer, glow=glow)
        self.double = double
        self.wash = None

    def _face(self, verts, uvs, normal):
        face = super()._face(verts, uvs, normal)
        self._apply_wash(face)
        if self.double:
            twins = [self.b.vert(tuple(v.co)) for v in verts]
            self._apply_wash(super()._face(twins[::-1], list(uvs)[::-1], [-normal[0], -normal[1], -normal[2]]))
        return face

    def _apply_wash(self, face):
        """With a wash set, each corner's slot weights come from wash(point) (standalone frame) instead of the constant
        slots: a fixture's light falling off across what it lights."""
        if self.wash is None or face is None:
            return
        layer = self.b.slots
        for loop in face.loops:
            co = loop.vert.co
            w = self.wash([co.x, co.z, -co.y])
            loop[layer] = (w[0], w[1], w[2], loop[layer][3])

    @contextlib.contextmanager
    def washing(self, wash):
        """Faces built inside take their slot weights per corner from wash(point) -> (w1, w2, w3), the point in the
        standalone frame (world, not the local frame)."""
        previous = self.wash
        self.wash = wash
        try:
            yield self
        finally:
            self.wash = previous

    @contextlib.contextmanager
    def frame(self, t=None, q=None, s=None):
        """plaza.js's frame(): one local frame (a translation, a rotation, a scale) around the faces built inside."""
        self.push(t, q, s)
        try:
            yield self
        finally:
            self.pop()

    @contextlib.contextmanager
    def using(self, uv):
        """Faces built inside map their UVs through uv(u, v) -> (u, v) (an atlas region, a band)."""
        previous = self.uv
        self.uv = uv
        try:
            yield self
        finally:
            self.uv = previous

    def surface(self, nu, nv, f, flip=False, normal=None):
        """plaza.js's surface: a grid f(s, t) -> (position, uv) over s, t in 0..1, its normals from the grid (or `normal`);
        `flip` turns it over."""
        pts = [[f(i / nu, j / nv) for i in range(nu + 1)] for j in range(nv + 1)]

        def at(i, j):
            return pts[min(max(j, 0), nv)][min(max(i, 0), nu)][0]

        rows, uvs, normals = [], [], []
        for j in range(nv + 1):
            rows.append([pts[j][i][0] for i in range(nu + 1)])
            uvs.append([pts[j][i][1] for i in range(nu + 1)])
            n_row = []
            for i in range(nu + 1):
                if normal is not None:
                    n = normal
                else:
                    n = vnorm(vcross(vsub(at(i + 1, j), at(i - 1, j)), vsub(at(i, j + 1), at(i, j - 1))))
                    if flip:
                        n = vscale(n, -1.0)
                n_row.append(n)
            normals.append(n_row)
        quad_n = [[vadd(vadd(normals[j][i], normals[j][i + 1]), vadd(normals[j + 1][i], normals[j + 1][i + 1]))
                   for i in range(nu)] for j in range(nv)]
        self.grid(rows, uvs, quad_n)
        return self

    def quad_out(self, pts, uvs, out):
        """plaza.js's quadOut: a flat quad whose front faces `out` (a local direction)."""
        return self.face(pts, uvs, facing=out)

    def fan(self, pts, n, uvf):
        """plaza.js's fan: a polygon fanned from its centroid, facing n; uvf(point) -> uv."""
        c = [sum(p[i] for p in pts) / len(pts) for i in range(3)]
        for k in range(len(pts)):
            a, b = pts[k], pts[(k + 1) % len(pts)]
            self.face([c, a, b], [uvf(c), uvf(a), uvf(b)], facing=n)
        return self

    def card(self, c, nrm, size, r, uv=((0, 1), (1, 1), (1, 0), (0, 0))):
        """plaza.js's card: a leaf card of `size` m at c facing about nrm, turned and tilted by the rng r."""
        a = vnorm(vcross(nrm, [0, 1, 0] if abs(nrm[1]) < 0.9 else [1, 0, 0]))
        b = vcross(nrm, a)
        rot = r() * TAU
        A = vadd(vscale(a, math.cos(rot)), vscale(b, math.sin(rot)))
        B = vadd(vscale(a, -math.sin(rot)), vscale(b, math.cos(rot)))
        h = size / 2.0
        tilt = vnorm(vadd(nrm, [(r() - 0.5) * 0.8, (r() - 0.5) * 0.8, (r() - 0.5) * 0.8]))
        n = vnorm(vadd(vscale(nrm, 0.75), vscale(tilt, 0.25)))
        pts = [vadd(c, vadd(vscale(A, x * h), vscale(B, y * h))) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        return self.face(pts, list(uv), facing=n)

    def vstrip(self, az, r, y0, y1, w, u0):
        """plaza.js's vstrip: a vertical strip of light on a column's inner face, u running up from u0 (metres along the
        pulses' path), v across."""
        n = [-math.sin(az), 0.0, math.cos(az)]
        t = [math.cos(az), 0.0, math.sin(az)]
        c0, c1 = at_az(az, r, y0), at_az(az, r, y1)

        def p(c, s):
            return vadd(c, vscale(t, s * w / 2.0))
        return self.face([p(c0, -1), p(c0, 1), p(c1, 1), p(c1, -1)], [(u0, 0), (u0, 1), (u0 + y1 - y0, 1), (u0 + y1 - y0, 0)],
                         facing=n)

    def beam_path(self, pts, ns, w, h):
        """The roof's rafters (plaza.js's beam): a member of width w and depth h hanging below a path, its local 'down' from
        the normals ns; three faces (the two sides and the underside), u in metres along."""
        rings = []
        for i, pt in enumerate(pts):
            T = vnorm(vsub(pts[min(len(pts) - 1, i + 1)], pts[max(0, i - 1)]))
            S = vnorm(vcross(T, ns[i]))
            D = vcross(S, T)
            rings.append({"a": vadd(pt, vscale(S, w / 2)), "b": vadd(pt, vscale(S, -w / 2)),
                          "c": vadd(pt, vadd(vscale(S, -w / 2), vscale(D, h))), "d": vadd(pt, vadd(vscale(S, w / 2), vscale(D, h))),
                          "S": S, "D": D})
        u = 0.0
        for i in range(len(rings) - 1):
            A, B = rings[i], rings[i + 1]
            du = math.sqrt(vdot(vsub(pts[i + 1], pts[i]), vsub(pts[i + 1], pts[i])))
            for p0, p1, n in (("a", "d", A["S"]), ("c", "b", vscale(A["S"], -1.0)), ("d", "c", A["D"])):
                self.face([A[p0], B[p0], B[p1], A[p1]], [(u, 0), (u + du, 0), (u + du, 1), (u, 1)], facing=n)
            u += du
        return self


def paper_flower(part, r0, rings, nu, nv):
    """plaza.js's paperFlower: a paper flower in the local XY plane facing +z, rings of rounded, ruffled petals, each ring
    smaller and more cupped. rings: [(petals, length (of r0), cup, twist, lift)]. UVs: s across a petal, t out along it.
    The standalone draws them two-sided; here each petal faces the flower's front (NM_Lit culls its back)."""
    for n, len0, cup, twist, lift in rings:
        length = r0 * len0
        for k in range(n):
            a0, w = (k + twist) * TAU / n, TAU / n * 1.25

            def f(s, t, a0=a0, w=w, length=length, cup=cup, lift=lift):
                a = a0 + (s - 0.5) * w * math.sin(math.pi * (0.18 + 0.72 * t))
                rr = r0 * 0.11 + t * length
                ruffle = r0 * 0.045 * math.sin(s * math.pi * 4 + t * 5) * t
                return [rr * math.cos(a), rr * math.sin(a), cup * length * t * t + ruffle + lift * r0 / 0.27], (s, t)
            part.surface(nu, nv, f, flip=True)  # the petals' fronts (the cup's inside) toward +z
    return part


DAHLIA = ((15, 1.0, 0.3, 0.0, 0.0), (13, 0.8, 0.45, 0.5, 0.015), (11, 0.58, 0.6, 0.25, 0.03), (8, 0.36, 0.75, 0.6, 0.045))
SIMPLE = ((12, 1.0, 0.35, 0.0, 0.0), (9, 0.58, 0.65, 0.5, 0.03))

# The realism feature's crepe dahlia (part 2): five rings of broad, cupped petals, each ring shorter, more cupped, turned
# half a petal and lifted toward the front: (petals, length (of r0), cup, twist, lift (m at r0 0.27), width).
CREPE_DAHLIA = ((18, 1.0, 0.24, 0.0, 0.0, 1.0), (15, 0.84, 0.36, 0.5, 0.012, 1.0), (13, 0.68, 0.5, 0.25, 0.026, 0.95),
                (10, 0.52, 0.64, 0.6, 0.04, 0.95), (8, 0.36, 0.8, 0.3, 0.052, 0.9))


def crepe_flower(part, r0, rings, nu=4, nv=5, seed=1, rounding=0.22):
    """A Mexican crepe-paper flower in the local XY plane facing +z: rings of broad, oval petals with rounded tips, each
    cupped along its length and curled up at its edges (the stretched crepe), its midline creased, a gentle wave across
    it; every petal its own length, turn and cup (seeded). UVs: s across the petal, t from its heart to its tip (the crepe
    and the glow are in the texture). Faces turn toward the flower's front, as paper_flower's do."""
    r = rng(seed)
    for n, len0, cup, twist, lift, width in rings:
        for k in range(n):
            length = r0 * len0 * (0.92 + 0.16 * r())
            a0 = (k + twist + (r() - 0.5) * 0.3) * TAU / n
            span = TAU / n * 0.62 * width
            cupk = cup + (r() - 0.5) * 0.12
            phase = r() * TAU

            def f(s, t, a0=a0, span=span, length=length, cupk=cupk, phase=phase, lift=lift):
                u = 2.0 * s - 1.0
                shape = 0.3 + 0.7 * math.sqrt(max(0.0, 1.0 - ((t - 0.58) / 0.62) ** 2))
                a = a0 + u * span * shape
                rr = r0 * 0.1 + t * length * (1.0 - rounding * u * u * t ** 3)    # the tip's edges shorter: a round tip
                z = (cupk * length * t * t                          # the cup along the petal
                     + length * 0.13 * u * u * t                     # the edges curl up
                     - length * 0.025 * (1.0 - abs(u)) * t           # the crease along the midline
                     + r0 * 0.028 * math.sin(math.pi * 1.5 * u + phase) * t * t   # a gentle wave across
                     + lift * r0 / 0.27)
                return [rr * math.cos(a), rr * math.sin(a), z], (s, t)
            part.surface(nu, nv, f, flip=True)
    return part


def fringe_centre(part, r0, strips, height, rings=2):
    """A crepe flower's fringed centre: `rings` rows of narrow strips standing round its heart, the outer row taller
    and flaring out, the inner leaning in; a domed button under them. Local XY plane, facing +z; UVs across and up a strip."""
    for ring in range(rings):
        rr = r0 * (1.0 - 0.38 * ring)
        h = height * (1.0 - 0.25 * ring)
        flare = 0.35 if ring == 0 else -0.1
        n = max(6, int(strips * (1.0 - 0.35 * ring)))
        for k in range(n):
            a = (k + 0.5 * ring) * TAU / n
            w = TAU * rr / n * 0.36
            d, side = [math.cos(a), math.sin(a), 0.0], [-math.sin(a), math.cos(a), 0.0]

            def f(s, t, d=d, side=side, rr=rr, h=h, flare=flare, w=w):
                reach = rr + flare * h * t * t
                return vadd(vscale(d, reach), vadd(vscale(side, (s - 0.5) * w), [0.0, 0.0, h * t])), (s, t)
            part.surface(1, 2, f, flip=True)
    part.lathe([(r0 * 1.05, 0.0), (r0 * 0.8, height * 0.25), (r0 * 0.4, height * 0.38), (0.0, height * 0.42)], 10)
    return part


def bulb(part, c, r, eye=None):
    """A small light as a soft round card (NM_Glow's Round shape reads UV 0..1 across it) turned to the player's eyes on
    the bandstand: a point of light, two triangles. `c` is in the part's local frame; the card is built in the world
    and brought back into the frame."""
    if eye is None:
        spot = L_()["spot"]
        eye = [spot[0], spot[1] + 1.6, spot[2]]
    w = list(part.m @ Vector(c))
    n = vnorm(vsub(eye, w))
    a = vnorm(vcross([0.0, 1.0, 0.0], n)) if abs(n[1]) < 0.95 else vnorm(vcross([1.0, 0.0, 0.0], n))
    b = vcross(n, a)
    inv = part.m.inverted()
    pts = [list(inv @ Vector(vadd(w, vadd(vscale(a, x * r), vscale(b, y * r))))) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    facing = list(inv.to_3x3() @ Vector(n))
    part.face(pts, [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)], facing=facing)
    return part


def export(ctx, part, name, budget, lightmapped=True, anchors=(), planar=False):
    """_pakal.export: finishes, unwraps (UV1 when lightmapped) and exports <Asset>_<Name>.fbx; returns its sidecar entry."""
    return pk.export(ctx, part, name, budget, lightmapped=lightmapped, anchors=anchors, planar=planar)


def write_sidecar(ctx, entries, texture_set=""):
    selva.write_sidecar(ctx, texture_set, entries)


def tetra(part, c, r, uv=(0.5, 0.5)):
    """A small light or floret as a tetrahedron (four triangles; NM_Glow's flat shape), every corner on one UV."""
    s = r / math.sqrt(3.0)
    v = [vadd(c, [s * x, s * y, s * z]) for x, y, z in ((1, 1, 1), (1, -1, -1), (-1, 1, -1), (-1, -1, 1))]
    for a, b, d in ((0, 1, 2), (0, 3, 1), (0, 2, 3), (1, 3, 2)):
        out = [(v[a][i] + v[b][i] + v[d][i]) / 3.0 - c[i] for i in range(3)]
        part.face([v[a], v[b], v[d]], [uv, uv, uv], facing=out)
    return part


def band_box(part, x0, y0, z0, x1, y1, z1, bands, name):
    """A box on a band that tiles in u (`_pakal.Part.tbox` knows only SelvaTrim's bands): each face runs u (metres / the
    band's tile) along its longer side and spans the band across its shorter one."""
    v0, v1, tile, _ = bands[name]
    faces = (
        [[x1, y0, z1], [x1, y0, z0], [x1, y1, z0], [x1, y1, z1]], [[x0, y0, z0], [x0, y0, z1], [x0, y1, z1], [x0, y1, z0]],
        [[x0, y1, z1], [x1, y1, z1], [x1, y1, z0], [x0, y1, z0]], [[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]],
        [[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], [[x1, y0, z0], [x0, y0, z0], [x0, y1, z0], [x1, y1, z0]],
    )
    for pts in faces:
        e1 = math.dist(pts[0], pts[1])
        e2 = math.dist(pts[1], pts[2])
        if e1 >= e2:
            uvs = [(0, v0), (e1 / tile, v0), (e1 / tile, v1), (0, v1)]
        else:
            uvs = [(0, v0), (0, v1), (e2 / tile, v1), (e2 / tile, v0)]
        part.face(pts, uvs)
    return part


# ---------------------------------------------------------------- the realism pass: ironwork and mouldings
#
# The Kiosco realism feature replaces the standalone's cards with real geometry: profiles swept along paths (`sweep`),
# the scrolls of cast and wrought iron (`scroll_path`: a body with an eye curling at each end), mouldings mitred round
# the octagon (`moulding`), fluted shafts (`fluted`), cast leaves (`leaf`), and rosettes. Sections and profiles are in
# metres; UVs are true scale (u along, v round the section, in metres), so a part's `tile` maps them onto a sheet.

BAR = [(-0.006, -0.008), (0.006, -0.008), (0.006, 0.008), (-0.006, 0.008)]          # a 12 × 16 mm scroll bar
SQUARE = [(-0.01, -0.01), (0.01, -0.01), (0.01, 0.01), (-0.01, 0.01)]               # a 20 mm square baluster


def rect(w, d, chamfer=0.0):
    """A w × d section (x across, y deep), counter-clockwise, its corners chamfered by `chamfer` (eight sides)."""
    x, y, c = w / 2.0, d / 2.0, chamfer
    if c <= 0.0:
        return [(-x, -y), (x, -y), (x, y), (-x, y)]
    return [(-x + c, -y), (x - c, -y), (x, -y + c), (x, y - c), (x - c, y), (-x + c, y), (-x, y - c), (-x, -y + c)]


def circle2(r, n):
    return [(r * math.cos(TAU * k / n), r * math.sin(TAU * k / n)) for k in range(n)]


def _n2(v):
    length = math.hypot(v[0], v[1]) or 1.0
    return (v[0] / length, v[1] / length)


def eye(p, t, side, r0, turns, n):
    """A scroll's eye after point p (2D), heading along the unit tangent t and curling to the left of travel (side +1)
    or the right (−1): a spiral round a fixed centre from radius r0, tightening smoothly to a quarter of it."""
    nrm = (-t[1] * side, t[0] * side)
    c = (p[0] + nrm[0] * r0, p[1] + nrm[1] * r0)
    a0 = math.atan2(p[1] - c[1], p[0] - c[0])
    out = []
    for k in range(1, n + 1):
        s = k / n
        r = r0 * (1.0 - 0.75 * s * s * (3.0 - 2.0 * s))
        a = a0 + side * TAU * turns * s
        out.append((c[0] + r * math.cos(a), c[1] + r * math.sin(a)))
    return out


def _turn(a, b, c):
    """+1 when a -> b -> c turns left (counter-clockwise), −1 when it turns right."""
    cross = (b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0])
    return 1 if cross >= 0.0 else -1


def scroll_path(body, r0, r1, turns0=1.1, turns1=1.1, n_eye=14):
    """A scroll: the 2D `body` points with an eye at each end that carries on the body's own turn (r0 at the start,
    r1 at the end; 0 for a plain end)."""
    pts = list(body)
    if r1 > 0.0:
        t = _n2((pts[-1][0] - pts[-2][0], pts[-1][1] - pts[-2][1]))
        pts = pts + eye(pts[-1], t, _turn(pts[-3], pts[-2], pts[-1]), r1, turns1, n_eye)
    if r0 > 0.0:
        t = _n2((pts[0][0] - pts[1][0], pts[0][1] - pts[1][1]))
        pts = eye(pts[0], t, _turn(pts[2], pts[1], pts[0]), r0, turns0, n_eye)[::-1] + pts
    return pts


def c_body(p0, p1, bulge, n=10):
    """A C-scroll's body: a quadratic arc from p0 to p1 bowing `bulge` m to the left of p0 -> p1 (right when negative)."""
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    length = math.hypot(dx, dy) or 1.0
    c = ((p0[0] + p1[0]) / 2.0 - dy / length * bulge * 2.0, (p0[1] + p1[1]) / 2.0 + dx / length * bulge * 2.0)
    return quad_points(p0, c, p1, n)


def s_body(p0, p1, bulge, n=12):
    """An S-scroll's body: a cubic from p0 to p1 bowing left of the chord first, then right."""
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    length = math.hypot(dx, dy) or 1.0
    q = (-dy / length * bulge * 1.5, dx / length * bulge * 1.5)
    c1 = (p0[0] + dx / 3.0 + q[0], p0[1] + dy / 3.0 + q[1])
    c2 = (p0[0] + 2.0 * dx / 3.0 - q[0], p0[1] + 2.0 * dy / 3.0 - q[1])
    return bezier_points(p0, c1, c2, p1, n)


def plane(origin, a, b):
    """2D (x, y) -> 3D: origin + a·x + b·y (a, b unit vectors in the standalone frame)."""
    return lambda q: [origin[i] + a[i] * q[0] + b[i] * q[1] for i in range(3)]


def sweep(part, path, section, up, closed=False, caps=True, u0=0.0):
    """`section` [(x, y)] (counter-clockwise) swept along `path` (standalone-frame points, local to the part's frame):
    x along S = T × up, y along D = S × T, so with `up` a plane's normal a planar path's section keeps its x in the
    plane (what's seen face on) and its y out of it (its depth). Sharp corners are mitred. u is metres along, v metres
    round the section; flat caps on an open path. Returns the length."""
    n = len(path)
    pts = list(path) + ([path[0]] if closed else [])
    m = len(pts)
    edges = [vnorm(vsub(pts[k + 1], pts[k])) for k in range(m - 1)]
    rings, sides = [], []
    for k in range(m):
        if closed and (k == 0 or k == m - 1):
            e0, e1 = edges[-1], edges[0]
        else:
            e0 = edges[max(0, k - 1)]
            e1 = edges[min(m - 2, k)]
        T = vnorm(vadd(e0, e1)) if vdot(vadd(e0, e1), vadd(e0, e1)) > 1e-12 else e1
        S = vnorm(vcross(T, up))
        D = vcross(S, T)
        se = vnorm(vcross(e1, up))
        scale = 1.0 / max(0.35, vdot(S, se))
        rings.append([vadd(pts[k], vadd(vscale(S, x * scale), vscale(D, y))) for x, y in section])
        sides.append((S, D))
    along = [0.0]
    for k in range(1, m):
        along.append(along[-1] + math.dist(pts[k], pts[k - 1]))
    perim = [0.0]
    loop = list(section) + [section[0]]
    for j in range(1, len(loop)):
        perim.append(perim[-1] + math.dist(loop[j], loop[j - 1]))
    rows, uvs, normals = [], [], []
    for k in range(m):
        rows.append(rings[k] + [rings[k][0]])
        uvs.append([(u0 + along[k], perim[j]) for j in range(len(loop))])
        S, D = sides[k]
        n_row = []
        for j in range(len(section)):
            (x0, y0), (x1, y1) = loop[j], loop[j + 1]
            nx, ny = y1 - y0, -(x1 - x0)
            n_row.append(vadd(vscale(S, nx), vscale(D, ny)))
        normals.append(n_row)
    # grid() takes the rows as its outer index: rings along the path, corners round the section.
    part.grid(rows, uvs, normals[:-1])
    if caps and not closed:
        for k, sign in ((0, -1.0), (m - 1, 1.0)):
            ring = rings[k]
            c = [sum(p[i] for p in ring) / len(ring) for i in range(3)]
            T = vscale(edges[0] if k == 0 else edges[-1], sign)
            for j in range(len(ring)):
                part.face([c, ring[j], ring[(j + 1) % len(ring)]], [(u0, 0.0), (u0 + 0.01, 0.0), (u0, 0.01)], facing=T)
    return along[-1]


def bar2d(part, to3d, pts2d, up, section=BAR, caps=True):
    """A bar along 2D points through a plane (`plane`), its section's depth along `up` (the plane's normal)."""
    return sweep(part, [to3d(q) for q in pts2d], section, up, caps=caps)


def moulding(part, profile, poly, closed=True, u0=0.0):
    """A moulding: `profile` [(x, y)] (x out from the polygon's middle, y up; listed so its exposed side is to the right
    of travel) swept round the horizontal polygon `poly` (standalone points) with mitred corners. u is metres along
    the polygon, v metres along the profile."""
    m = len(poly)
    cx = sum(p[0] for p in poly) / m
    cz = sum(p[2] for p in poly) / m

    def outward(a, b):
        d = vnorm([b[0] - a[0], 0.0, b[2] - a[2]])
        o = [d[2], 0.0, -d[0]]
        mid = [(a[0] + b[0]) / 2.0 - cx, 0.0, (a[2] + b[2]) / 2.0 - cz]
        return o if vdot(o, mid) >= 0.0 else vscale(o, -1.0)

    pts = list(poly) + ([poly[0]] if closed else [])
    k_edges = len(pts) - 1
    outs = [outward(pts[k], pts[k + 1]) for k in range(k_edges)]
    rows, uvs = [], []
    along = 0.0
    prof_len = [0.0]
    for j in range(1, len(profile)):
        prof_len.append(prof_len[-1] + math.dist(profile[j], profile[j - 1]))
    for k in range(len(pts)):
        if closed:
            o0, o1 = outs[(k - 1) % k_edges], outs[k % k_edges]
        else:
            o0, o1 = outs[max(0, k - 1)], outs[min(k_edges - 1, k)]
        mdir = vnorm(vadd(o0, o1))
        scale = 1.0 / max(0.35, vdot(mdir, o1))
        if k:
            along += math.dist(pts[k], pts[k - 1])
        rows.append([vadd(pts[k], vadd(vscale(mdir, x * scale), [0.0, y, 0.0])) for x, y in profile])
        uvs.append([(u0 + along, prof_len[j]) for j in range(len(profile))])
    normals = []
    for k in range(k_edges):
        o = outs[k]
        n_row = []
        for j in range(len(profile) - 1):
            (x0, y0), (x1, y1) = profile[j], profile[j + 1]
            n_row.append(vadd(vscale(o, y1 - y0), [0.0, -(x1 - x0), 0.0]))
        normals.append(n_row)
    part.grid(rows, uvs, normals)
    return along


def fluted(part, base, y0, y1, r0, r1, flutes, around, up_rows, depth=0.1, entasis=0.004, tile=1.0):
    """A fluted shaft standing at `base` (standalone point) from y0 to y1: radius r0 to r1 with a slight swell (entasis),
    `flutes` concave flutes `depth` of the radius deep; true-scale UVs at `tile` m a repeat."""
    def f(s, t):
        a = s * TAU
        r = lerp(r0, r1, t) + entasis * math.sin(math.pi * min(1.0, t * 1.4))
        phase = (s * flutes) % 1.0 if flutes else 0.0
        x = (phase - 0.5) / 0.42
        groove = math.sqrt(max(0.0, 1.0 - x * x)) if flutes else 0.0
        rr = r * (1.0 - depth * groove)
        return vadd(base, [rr * math.cos(a), lerp(y0, y1, t), rr * math.sin(a)]), (s * TAU * r0 / tile, t * (y1 - y0) / tile)
    part.surface(around, up_rows, f, flip=True)


def leaf(part, base, out, width, length, curl, n_w=2, n_l=5, tile=1.0, lobes=3, lean=0.12):
    """A cast acanthus leaf rising from `base` (standalone point) against its bell, leaning out along the horizontal unit
    `out` by `lean` and rolling its tip over and down (`curl`: the tip's turn in half turns): a broad, slightly cupped
    blade with a rounded, lobed edge; two-sided by the part's `double`."""
    side = [-out[2], 0.0, out[0]]
    steps = 24

    def spine(t):
        x = y = 0.0
        for i in range(int(round(t * steps))):
            ti = (i + 0.5) / steps
            a = lean + curl * math.pi * max(0.0, (ti - 0.5) / 0.5) ** 1.6
            x += math.sin(a) * length / steps
            y += math.cos(a) * length / steps
        return x, y

    def f(s, t):
        u = 2.0 * s - 1.0
        w = width * math.sqrt(max(0.0, math.sin(math.pi * (0.06 + 0.92 * t)))) * (1.0 + 0.1 * math.sin(t * math.pi * 2 * lobes) * abs(u))
        x, y = spine(t)
        cup = 0.22 * w * (1.0 - u * u)
        p = vadd(base, vadd(vscale(side, u * w), vadd([0.0, y, 0.0], vscale(out, x + cup))))
        return p, ((u * w) / tile, t * length / tile)
    part.surface(n_w, n_l, f)


def lathe_at(part, base, profile, seg, tile=1.0, axis_q=None):
    """A lathe standing up at `base` (its axis +y unless axis_q turns it), true-scale UVs (u round the widest
    circumference, v along the profile, `tile` m a repeat)."""
    rmax = max(r for r, _ in profile)
    length = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(profile[:-1], profile[1:]))
    with part.frame(base, axis_q if axis_q is not None else qx(-math.pi / 2)):
        with part.using(lambda u, v, prev=part.uv: prev(u, v * length / tile)):
            part.lathe(profile, seg, u_range=(0.0, TAU * rmax / tile))


def rhombus_path(c, half_w, half_h):
    """A rhombus's corners round a 2D point c: left, top, right, bottom."""
    return [(c[0] - half_w, c[1]), (c[0], c[1] + half_h), (c[0] + half_w, c[1]), (c[0], c[1] - half_h)]


# ---------------------------------------------------------------- atlases and bands shared by several scripts
#
# A band is (v0, v1, tile, span) as _trim.BANDS: its rows on the sheet (canvas v: 0 at the top), the metres one u repeat
# covers, and the metres its height stands for. Bands tile in u only; `KPart.band(name, BANDS)` maps tubes, cylinders
# and lathes onto one (u in metres along / tile, v across the band).

# KioscoTrim (1024², KioscoChandelier paints it): the kiosk's small materials, dark to light.
TRIM = {
    "wire": (0.000, 0.0625, 1.0, 0.05),     # black cable and wire
    "wood": (0.0625, 0.1875, 1.0, 0.3),     # dark varnished wood: doors, the café's tables, the stalls' counters
    "canvas": (0.1875, 0.3125, 1.0, 0.5),   # the café umbrellas' green canvas
    "cane": (0.3125, 0.4375, 1.0, 0.15),    # the castillo's cane, lashed
    "steel": (0.4375, 0.5625, 1.0, 0.2),    # brushed steel: poles, the stalls' frames, masts
    "gilt": (0.5625, 0.6875, 0.5, 0.1),     # gilt brass: the chandelier, the lantern ring, the spire, the vane
    "awning": (0.6875, 0.875, 1.1, 1.0),    # the stalls' striped awnings (rosa and cream), along u
    "white": (0.875, 1.0, 1.0, 0.3),        # white painted metal (the castillo's frame ends, the hill churches' crosses)
}

# KioscoLeds (512², KioscoBandstand paints it): emissive bands, white or warm; their colours come from the slots' rows.
LEDS = {
    "strip": (0.0, 0.2, 0.5, 0.03),         # an LED strip behind a diffuser
    "neon": (0.2, 0.4, 0.5, 0.03),          # a neon tube's glowing core
    "lens": (0.4, 0.6, 0.25, 0.1),          # frosted lamp glass: u 0–0.5 bright, 0.5–1 dim (candles' wax) (`lens_uv`)
    "window": (0.6, 0.8, 1.2, 1.2),         # a window's warm light behind glazing bars (stretched over a window, u 0..1)
    "letters": (0.8, 1.0, 1.0, 0.24),       # the vane's N S E O, one per quarter of u (`letter_uv`)
}


def lens_uv(dim=False):
    """(u, v) -> the lens band, every corner on its bright (or dim) stretch: lamp glass, globes, candles."""
    v0, v1, _, _ = LEDS["lens"]
    u0, u1 = (0.55, 0.95) if dim else (0.05, 0.45)
    return lambda u, v: (u0 + (u1 - u0) * min(1.0, max(0.0, u)), v0 + (v1 - v0) * min(1.0, max(0.0, v)))


def letter_uv(k):
    """(u, v) in 0..1 -> the vane's letter k (0 N, 1 S, 2 E, 3 O) on the letters band (canvas v: 0 at the top)."""
    v0, v1, _, _ = LEDS["letters"]
    return region_uv(k / 4.0, v0, (k + 1) / 4.0, v1)


# KioscoBrocade (1024², KioscoBandstand paints it): the PEJEL frieze tile across the full width at the top (tiles in u:
# one tile per u, v 0..1 across its height), the kiosk's rhombic medallion below it (u, v 0..1 in its region).
BROCADE_FRIEZE = (0.0, 0.285)
BROCADE_MEDALLION = (0.0, 0.30, 0.25, 0.675)


def frieze_uv(u_offset=0.0):
    """(u, v) -> the frieze band: u in tiles (a tile is fH × 190 / 54 m long at a frieze fH m tall), v 0..1 across."""
    v0, v1 = BROCADE_FRIEZE
    return lambda u, v: (u_offset + u, v0 + (v1 - v0) * min(1.0, max(0.0, v)))


# KioscoLace (1024 × 512, KioscoBandstand paints it): the valance's pressed sheet, four scallops across, v from the eave
# down to the scallops' lowest points.

# KioscoPaper (1024², KioscoGarland paints it): crepe paper and latex in 8 columns × 2 rows. Row 0: the fiesta's paper
# colours (the last, neutral, for the garland's flowers, which take their pitch class's colour from NM_Lit's per-vertex
# channel). Row 1: the garland rope's leaves, the balloons' latex.
PAPER_COLUMNS = (("rosa", "cempasuchil", "hierro", "turquesa", "ambar", "violeta", "dome", "neutral"),
                 ("leaf", "latex_rosa", "latex_turquesa", "latex_ambar", "latex_hierro", "latex_violeta", "latex_cempasuchil", "soil"))


def paper_uv(name):
    """(u, v) -> the KioscoPaper cell `name` (its own 0..1, inset so mipmaps don't bleed)."""
    for row, names in enumerate(PAPER_COLUMNS):
        if name in names:
            col = names.index(name)
            u0, v0 = col / 8.0 + 0.004, row * 0.5 + 0.004
            du, dv = 1.0 / 8.0 - 0.008, 0.5 - 0.008
            return lambda u, v: (u0 + du * min(1.0, max(0.0, u)), v0 + dv * min(1.0, max(0.0, v)))
    raise KeyError(name)


# KioscoPapel (1024 × 512, KioscoPapel paints it): the four designs (rows) × six colours (columns), 128 px cells (the
# last two columns spare).
PAPEL_COLOURS = ("rosa", "cempasuchil", "hierro", "turquesa", "ambar", "violeta")


def papel_cell(design, colour):
    """The KioscoPapel cell (u0, v0, du, dv) of a design (0..3) in a colour (0..5)."""
    return colour / 8.0, design / 4.0, 1.0 / 8.0, 1.0 / 4.0


# KioscoFoliage (1024² AlbedoA, KioscoTrees paints it): the leaf atlas's regions (u0, v0, u1, v1), canvas v.
FOLIAGE = {
    "ash": (0.0, 0.0, 0.5, 0.5),             # the ash's leaf cluster (leafTex 5)
    "laurel": (0.0, 0.5, 0.5, 1.0),          # the Indian laurel's denser, darker cluster
    "shrub": (0.5, 0.0, 0.75, 0.25),         # the planters' shrubs (leafTex 9)
    "poinsettia": (0.75, 0.0, 1.0, 0.25),    # a nochebuena seen from above
    "fan": (0.5, 0.25, 0.75, 0.5),           # a Washingtonia's fan leaf
    "frond": (0.875, 0.25, 1.0, 0.75),       # a Canary palm's frond: v 0 at the crown, 1 at the tip
}


def foliage_uv(name):
    """(u, v) in 0..1 -> a KioscoFoliage region, inset half a texel's worth so mipmaps don't bleed."""
    u0, v0, u1, v1 = FOLIAGE[name]
    e = 0.002
    return region_uv(u0 + e, v0 + e, u1 - e, v1 - e)


# Emission slots (vertex colour rgb) on the plaza's NM_Lit slot materials.
FLOW_COLUMNS, FLOW_RIBS, FLOW_CHASE = SLOT1, SLOT2, SLOT3            # AR_KioscoFlow: rms, mid, onset (pulses along u)
NEON_CURB, NEON_DOME, NEON_STALL = SLOT1, SLOT2, SLOT3              # AR_KioscoNeon: low (safe), low, lowmid (pulses by distance)
LAMP_LANTERN, LAMP_WINDOW, LAMP_STEADY = SLOT1, SLOT2, SLOT3        # AR_KioscoLamps: rms, rms (windows), steady
BROCADE_FASCIA, BROCADE_EAVE, BROCADE_PRESENCE = SLOT1, SLOT2, SLOT3  # AR_KioscoBrocade: lowmid, mid, presence
LATTICE_FENCE = NONE                                                 # AR_KioscoLattice: the fences don't light
LACE_VALANCE = SLOT1                                                 # AR_KioscoLace: the valance (brilliance)
IRON_RAIL, IRON_COLUMN, IRON_BRACKET = SLOT1, SLOT2, SLOT3          # AR_KioscoIron's washes: lowmid, rms, mid
FACADE_LIGHTS, FACADE_SIGN = SLOT1, SLOT2                            # AR_KioscoFacades: steady, rms
HILL_LIGHTS = SLOT1                                                   # AR_KioscoHills: steady


def band_uv(bands, name, u_offset=0.0):
    """(u, v) -> a band: u (metres) / tile from u_offset, v (0..1 across) into the band's rows."""
    v0, v1, tile, _ = bands[name]
    return lambda u, v: (u_offset + u / tile, v0 + (v1 - v0) * min(1.0, max(0.0, v)))


def band_quad(bands, name, width, u_offset=0.0):
    """Four UVs for a quad `width` m wide on a band, from its bottom-left counter-clockwise (canvas v)."""
    v0, v1, tile, _ = bands[name]
    return [(u_offset, v1), (u_offset + width / tile, v1), (u_offset + width / tile, v0), (u_offset, v0)]


def region_uv(u0, v0, u1, v1):
    """(u, v) in 0..1 -> an atlas region (canvas v)."""
    return lambda u, v: (u0 + (u1 - u0) * u, v0 + (v1 - v0) * v)


# ---------------------------------------------------------------- canvases (numpy, row 0 at the top, y down)


def srgb_to_linear(c):
    c = np.clip(np.asarray(c, dtype=np.float64), 0.0, 1.0)
    return np.where(c <= 0.04045, c / 12.92, np.power((c + 0.055) / 1.055, 2.4))


def hex_srgb(colour):
    """'#rrggbb' as sRGB floats (a canvas's own space)."""
    return np.array([int(colour[i:i + 2], 16) / 255.0 for i in (1, 3, 5)])


class Cover:
    """A shape's antialiased coverage (0..1) over a window of its canvas: `arr` (rows, cols) with its top-left pixel at
    (i0, j0). Compositing touches only the window, so thousands of small shapes stay cheap."""

    __slots__ = ("arr", "i0", "j0", "w", "h")

    def __init__(self, arr, i0, j0, w, h):
        self.arr, self.i0, self.j0, self.w, self.h = arr, i0, j0, w, h

    def full(self):
        out = np.zeros((self.h, self.w))
        if self.arr.size:
            out[self.j0:self.j0 + self.arr.shape[0], self.i0:self.i0 + self.arr.shape[1]] = self.arr
        return out

    def scaled(self, k):
        return Cover(self.arr * k, self.i0, self.j0, self.w, self.h)


class Canvas:
    """A 2D canvas like the standalone's: rgb in sRGB (as the canvas stores it) and alpha, row 0 at the top, x right,
    y down, in pixels. Shapes are antialiased coverages (`Cover` windows; the *_cover methods return them as full
    (h, w) arrays for data maps) composited source-over (`paint`), or cut out (`cut`: destination-out)."""

    def __init__(self, w, h, fill="#000000", alpha=1.0):
        self.w, self.h = w, h
        self.rgb = np.tile(hex_srgb(fill), (h, w, 1)).astype(np.float64)
        self.a = np.full((h, w), float(alpha))

    # -- coverage of shapes
    def _window(self, x0, y0, x1, y1, pad=2):
        i0, i1 = max(0, int(math.floor(x0)) - pad), min(self.w, int(math.ceil(x1)) + pad)
        j0, j1 = max(0, int(math.floor(y0)) - pad), min(self.h, int(math.ceil(y1)) + pad)
        return i0, i1, j0, j1

    def _empty(self):
        return Cover(np.zeros((0, 0)), 0, 0, self.w, self.h)

    def poly(self, pts, ss=3):
        """A filled polygon (even-odd), supersampled ss × ss per pixel."""
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        i0, i1, j0, j1 = self._window(min(xs), min(ys), max(xs), max(ys))
        if i0 >= i1 or j0 >= j1:
            return self._empty()
        offsets = (np.arange(ss) + 0.5) / ss
        px = (np.arange(i0, i1)[:, None] + offsets[None, :]).ravel()
        py = (np.arange(j0, j1)[:, None] + offsets[None, :]).ravel()
        X, Y = np.meshgrid(px, py)
        inside = np.zeros(X.shape, dtype=bool)
        n = len(pts)
        for k in range(n):
            (xa, ya), (xb, yb) = pts[k], pts[(k + 1) % n]
            if ya == yb:
                continue
            crosses = (ya > Y) != (yb > Y)
            xc = xa + (Y - ya) * (xb - xa) / (yb - ya)
            inside ^= crosses & (X < xc)
        return Cover(inside.reshape(j1 - j0, ss, i1 - i0, ss).mean(axis=(1, 3)), i0, j0, self.w, self.h)

    def line(self, pts, width, closed=False):
        """A polyline `width` px wide with round joins and caps."""
        half = max(0.5, width * 0.5)
        pts = list(pts)
        segs = list(zip(pts[:-1], pts[1:])) + ([(pts[-1], pts[0])] if closed else [])
        if not segs:
            segs = [(pts[0], pts[0])]
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]
        I0, I1, J0, J1 = self._window(min(xs) - half, min(ys) - half, max(xs) + half, max(ys) + half)
        if I0 >= I1 or J0 >= J1:
            return self._empty()
        out = np.zeros((J1 - J0, I1 - I0))
        for (ax, ay), (bx, by) in segs:
            i0, i1, j0, j1 = self._window(min(ax, bx) - half, min(ay, by) - half, max(ax, bx) + half, max(ay, by) + half)
            if i0 >= i1 or j0 >= j1:
                continue
            X, Y = np.meshgrid(np.arange(i0, i1) + 0.5, np.arange(j0, j1) + 0.5)
            dx, dy = bx - ax, by - ay
            length = dx * dx + dy * dy
            t = np.clip(((X - ax) * dx + (Y - ay) * dy) / length, 0.0, 1.0) if length > 0.0 else 0.0
            d = np.hypot(X - (ax + t * dx), Y - (ay + t * dy))
            window = out[j0 - J0:j1 - J0, i0 - I0:i1 - I0]
            np.maximum(window, np.clip(0.5 + half - d, 0.0, 1.0), out=window)
        return Cover(out, I0, J0, self.w, self.h)

    def ellipse(self, cx, cy, rx, ry, rotation=0.0):
        r = max(rx, ry)
        i0, i1, j0, j1 = self._window(cx - r, cy - r, cx + r, cy + r)
        if i0 >= i1 or j0 >= j1:
            return self._empty()
        X, Y = np.meshgrid(np.arange(i0, i1) + 0.5 - cx, np.arange(j0, j1) + 0.5 - cy)
        c, s = math.cos(rotation), math.sin(rotation)
        u, v = X * c + Y * s, -X * s + Y * c
        d = np.sqrt((u / max(rx, 1e-6)) ** 2 + (v / max(ry, 1e-6)) ** 2)
        return Cover(np.clip(0.5 + (1.0 - d) * min(rx, ry), 0.0, 1.0), i0, j0, self.w, self.h)

    def circle(self, cx, cy, r):
        return self.ellipse(cx, cy, r, r)

    def rect(self, x, y, w, h):
        i0, i1, j0, j1 = self._window(x, y, x + w, y + h, pad=1)
        if i0 >= i1 or j0 >= j1:
            return self._empty()
        cols, rows = np.arange(i0, i1), np.arange(j0, j1)
        xs = np.clip(np.minimum(cols + 1.0, x + w) - np.maximum(cols, x), 0.0, 1.0)
        ys = np.clip(np.minimum(rows + 1.0, y + h) - np.maximum(rows, y), 0.0, 1.0)
        return Cover(ys[:, None] * xs[None, :], i0, j0, self.w, self.h)

    # full-array versions (data maps: zones, glow masks, heights)
    def poly_cover(self, pts, ss=3):
        return self.poly(pts, ss).full()

    def stroke_cover(self, pts, width, closed=False):
        return self.line(pts, width, closed).full()

    def ellipse_cover(self, cx, cy, rx, ry, rotation=0.0):
        return self.ellipse(cx, cy, rx, ry, rotation).full()

    def circle_cover(self, cx, cy, r):
        return self.circle(cx, cy, r).full()

    def rect_cover(self, x, y, w, h):
        return self.rect(x, y, w, h).full()

    # -- compositing
    def paint(self, cover, colour, alpha=1.0):
        """Source-over: `colour` ('#rrggbb' or sRGB floats, or an (h, w, 3) array) at `alpha` × coverage (a Cover or a
        full (h, w) array)."""
        col = hex_srgb(colour) if isinstance(colour, str) else np.asarray(colour, dtype=np.float64)
        if isinstance(cover, Cover):
            if not cover.arr.size:
                return self
            rows, cols = cover.arr.shape
            sl = (slice(cover.j0, cover.j0 + rows), slice(cover.i0, cover.i0 + cols))
            k = np.clip(cover.arr * alpha, 0.0, 1.0)
            c = col[sl] if col.ndim == 3 else col[None, None, :]
        else:
            sl = (slice(None), slice(None))
            k = np.clip(cover * alpha, 0.0, 1.0)
            c = col if col.ndim == 3 else col[None, None, :]
        a = self.a[sl]
        out_a = k + a * (1.0 - k)
        mix = np.where(out_a > 1e-6, k / np.maximum(out_a, 1e-6), 0.0)
        self.rgb[sl] = self.rgb[sl] * (1.0 - mix[..., None]) + c * mix[..., None]
        self.a[sl] = out_a
        return self

    def cut(self, cover):
        """Destination-out: the shape's coverage is cut away."""
        if isinstance(cover, Cover):
            if cover.arr.size:
                rows, cols = cover.arr.shape
                sl = (slice(cover.j0, cover.j0 + rows), slice(cover.i0, cover.i0 + cols))
                self.a[sl] = self.a[sl] * (1.0 - np.clip(cover.arr, 0.0, 1.0))
        else:
            self.a = self.a * (1.0 - np.clip(cover, 0.0, 1.0))
        return self

    def fill_rect(self, x, y, w, h, colour, alpha=1.0):
        return self.paint(self.rect(x, y, w, h), colour, alpha)

    def fill_poly(self, pts, colour, alpha=1.0):
        return self.paint(self.poly(pts), colour, alpha)

    def stroke(self, pts, width, colour, alpha=1.0, closed=False):
        return self.paint(self.line(pts, width, closed), colour, alpha)

    def fill_circle(self, cx, cy, r, colour, alpha=1.0):
        return self.paint(self.circle(cx, cy, r), colour, alpha)

    def fill_ellipse(self, cx, cy, rx, ry, rotation, colour, alpha=1.0):
        return self.paint(self.ellipse(cx, cy, rx, ry, rotation), colour, alpha)

    # -- reading it back
    def linear(self):
        """The colours in linear RGB (for save_canvas, which encodes colour maps to sRGB)."""
        return srgb_to_linear(self.rgb)

    def coverage(self):
        """common.js's coverage(): the red channel as data (white shapes on black)."""
        return np.clip(self.rgb[..., 0] * self.a, 0.0, 1.0)


def arc_points(cx, cy, r, a0, a1, n=32, anticlockwise=False):
    """A canvas arc (y down: angles turn clockwise on screen, as ctx.arc's do)."""
    if anticlockwise and a1 > a0:
        a1 -= TAU
    steps = max(2, int(math.ceil(n * abs(a1 - a0) / TAU)))
    return [(cx + r * math.cos(a0 + (a1 - a0) * k / steps), cy + r * math.sin(a0 + (a1 - a0) * k / steps)) for k in range(steps + 1)]


def quad_points(p0, p1, p2, n=16):
    """ctx.quadraticCurveTo flattened."""
    return [((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0], (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1])
            for t in (k / n for k in range(n + 1))]


def bezier_points(p0, p1, p2, p3, n=24):
    """ctx.bezierCurveTo flattened."""
    out = []
    for k in range(n + 1):
        t = k / n
        s = 1 - t
        out.append((s ** 3 * p0[0] + 3 * s * s * t * p1[0] + 3 * s * t * t * p2[0] + t ** 3 * p3[0],
                    s ** 3 * p0[1] + 3 * s * s * t * p1[1] + 3 * s * t * t * p2[1] + t ** 3 * p3[1]))
    return out


def radial(w, h, cx, cy, r0, r1, stops):
    """A radial gradient's values (h, w): stops [(t, value)] from r0 to r1 (values may be arrays of rgb)."""
    X, Y = np.meshgrid(np.arange(w) + 0.5, np.arange(h) + 0.5)
    t = np.clip((np.hypot(X - cx, Y - cy) - r0) / max(r1 - r0, 1e-6), 0.0, 1.0)
    return _ramp(t, stops)


def linear_ramp(t, stops):
    return _ramp(t, stops)


def _ramp(t, stops):
    ts = [s[0] for s in stops]
    first = np.asarray(stops[0][1], dtype=np.float64)
    if first.ndim == 0:
        return np.interp(t, ts, [float(s[1]) for s in stops])
    return np.stack([np.interp(t, ts, [float(np.asarray(s[1])[c]) for s in stops]) for c in range(first.shape[0])], axis=-1)


class Pen:
    """common.js's Pen: draws in a local frame like SelvaCalendar.Placed: (u, v) scaled by `size` px, +v turned toward
    angle `up`, centred at (cx, cy) px on a canvas whose y runs down; `half` is half a line's width in units. Strokes and
    dots go onto `canvas` in `colour` (or are cut, with cut=True: the standalone's destination-out)."""

    def __init__(self, canvas, cx, cy, size, up=math.pi / 2.0, half=0.037, colour="#FFFFFF", cut=False, alpha=1.0):
        self.canvas, self.cx, self.cy, self.size, self.half = canvas, cx, cy, size, half
        self.colour, self.cut, self.alpha = colour, cut, alpha
        a = up - math.pi / 2.0
        self.cos, self.sin = math.cos(a), math.sin(a)

    def at(self, u, v):
        x, y = u * self.size, v * self.size
        return self.cx + x * self.cos - y * self.sin, self.cy - (x * self.sin + y * self.cos)

    def sub(self, u, v, size, up=math.pi / 2.0, half=None):
        x, y = self.at(u, v)
        a = math.atan2(self.sin, self.cos) + up
        return Pen(self.canvas, x, y, size * self.size, a, self.half if half is None else half, self.colour, self.cut, self.alpha)

    def _apply(self, cover):
        if self.cut:
            self.canvas.cut(cover)
        else:
            self.canvas.paint(cover, self.colour, self.alpha)

    def line(self, pts, half=None):
        width = max(1.0, 2.0 * (self.half if half is None else half) * self.size)
        self._apply(self.canvas.line([self.at(u, v) for u, v in pts], width))
        return self

    def circle(self, u, v, r, half=None, start=0.0, end=TAU, steps=32):
        n = max(4, int(round(steps * (end - start) / TAU)))
        return self.line([(u + r * math.cos(start + (end - start) * k / n), v + r * math.sin(start + (end - start) * k / n))
                          for k in range(n + 1)], half)

    def dot(self, u, v, r):
        x, y = self.at(u, v)
        self._apply(self.canvas.circle(x, y, max(0.8, r * self.size)))
        return self

    def rounded(self, u0, v0, u1, v1, radius, half=None):
        pts = []
        for cu, cv, a0 in ((u1 - radius, v1 - radius, 0.0), (u0 + radius, v1 - radius, math.pi / 2), (u0 + radius, v0 + radius, math.pi),
                           (u1 - radius, v0 + radius, 1.5 * math.pi)):
            for k in range(7):
                a = a0 + math.pi / 2 * k / 6
                pts.append((cu + radius * math.cos(a), cv + radius * math.sin(a)))
        pts.append(pts[0])
        return self.line(pts, half)

    def rhombus(self, u, v, a, c, half=None):
        return self.line([(u - a, v), (u, v + c), (u + a, v), (u, v - c), (u - a, v)], half)

    def spiral(self, u, v, r, turns, direction=1, half=None):
        n = int(round(28 * turns))
        pts = []
        for k in range(n + 1):
            t = k / n
            a = (direction or 1) * TAU * turns * t
            rr = r * (1 - 0.82 * t)
            pts.append((u + rr * math.cos(a), v + rr * math.sin(a)))
        return self.line(pts, half)

    def curve(self, p0, p1, p2, p3, half=None, n=24):
        pts = bezier_points(p0, p1, p2, p3, n)
        self.line(pts, half)
        return pts


def star(p):
    """common.js's star: the brocade's four-point star with its seed."""
    p.line([(0, 0.9), (0.18, 0.18), (0.9, 0), (0.18, -0.18), (0, -0.9), (-0.18, -0.18), (-0.9, 0), (-0.18, 0.18), (0, 0.9)])
    p.dot(0, 0, 0.14)


# ---------------------------------------------------------------- neon lettering (the signs, the vane's N S E O)
#
# The standalone sets its signs in Chakra Petch; a font can't be rasterized here, so the signs are drawn as neon tube
# letters (they are tubes on the real fronts too): strokes on a 0.6 × 1 cell, y up from the baseline.

NEON_FONT = {
    "A": [[(0, 0), (0, 0.75), (0.15, 1), (0.45, 1), (0.6, 0.75), (0.6, 0)], [(0, 0.45), (0.6, 0.45)]],
    "B": [[(0, 0), (0, 1), (0.42, 1), (0.55, 0.88), (0.55, 0.62), (0.42, 0.52), (0, 0.52)], [(0.42, 0.52), (0.6, 0.4), (0.6, 0.12), (0.47, 0), (0, 0)]],
    "C": [[(0.6, 0.85), (0.45, 1), (0.15, 1), (0, 0.85), (0, 0.15), (0.15, 0), (0.45, 0), (0.6, 0.15)]],
    "D": [[(0, 0), (0, 1), (0.38, 1), (0.6, 0.78), (0.6, 0.22), (0.38, 0), (0, 0)]],
    "E": [[(0.6, 1), (0, 1), (0, 0), (0.6, 0)], [(0, 0.52), (0.45, 0.52)]],
    "F": [[(0.6, 1), (0, 1), (0, 0)], [(0, 0.52), (0.45, 0.52)]],
    "H": [[(0, 0), (0, 1)], [(0.6, 0), (0.6, 1)], [(0, 0.52), (0.6, 0.52)]],
    "I": [[(0.3, 0), (0.3, 1)], [(0.12, 1), (0.48, 1)], [(0.12, 0), (0.48, 0)]],
    "J": [[(0.6, 1), (0.6, 0.18), (0.42, 0), (0.15, 0), (0, 0.18)]],
    "L": [[(0, 1), (0, 0), (0.6, 0)]],
    "M": [[(0, 0), (0, 1), (0.3, 0.55), (0.6, 1), (0.6, 0)]],
    "N": [[(0, 0), (0, 1), (0.6, 0), (0.6, 1)]],
    "O": [[(0.15, 0), (0, 0.15), (0, 0.85), (0.15, 1), (0.45, 1), (0.6, 0.85), (0.6, 0.15), (0.45, 0), (0.15, 0)]],
    "P": [[(0, 0), (0, 1), (0.45, 1), (0.6, 0.85), (0.6, 0.62), (0.45, 0.48), (0, 0.48)]],
    "R": [[(0, 0), (0, 1), (0.45, 1), (0.6, 0.85), (0.6, 0.62), (0.45, 0.48), (0, 0.48)], [(0.3, 0.48), (0.6, 0)]],
    "S": [[(0.6, 0.85), (0.45, 1), (0.15, 1), (0, 0.85), (0, 0.62), (0.15, 0.52), (0.45, 0.48), (0.6, 0.38), (0.6, 0.15), (0.45, 0), (0.15, 0), (0, 0.15)]],
    "T": [[(0, 1), (0.6, 1)], [(0.3, 1), (0.3, 0)]],
    "U": [[(0, 1), (0, 0.15), (0.15, 0), (0.45, 0), (0.6, 0.15), (0.6, 1)]],
    "X": [[(0, 0), (0.6, 1)], [(0, 1), (0.6, 0)]],
    "Z": [[(0, 1), (0.6, 1), (0, 0), (0.6, 0)]],
    "G": [[(0.6, 0.85), (0.45, 1), (0.15, 1), (0, 0.85), (0, 0.15), (0.15, 0), (0.45, 0), (0.6, 0.15), (0.6, 0.45), (0.35, 0.45)]],
    "Y": [[(0, 1), (0.3, 0.5), (0.6, 1)], [(0.3, 0.5), (0.3, 0)]],
    "V": [[(0, 1), (0.3, 0), (0.6, 1)]],
    "K": [[(0, 0), (0, 1)], [(0.6, 1), (0, 0.45)], [(0.18, 0.6), (0.6, 0)]],
    "W": [[(0, 1), (0.12, 0), (0.3, 0.5), (0.48, 0), (0.6, 1)]],
    "É": [[(0.6, 1), (0, 1), (0, 0), (0.6, 0)], [(0, 0.52), (0.45, 0.52)], [(0.22, 1.15), (0.42, 1.32)]],
    "Á": [[(0, 0), (0, 0.75), (0.15, 1), (0.45, 1), (0.6, 0.75), (0.6, 0)], [(0, 0.45), (0.6, 0.45)], [(0.22, 1.15), (0.42, 1.32)]],
    "Ñ": [[(0, 0), (0, 1), (0.6, 0), (0.6, 1)], [(0.05, 1.18), (0.2, 1.3), (0.4, 1.18), (0.55, 1.3)]],
}


def neon_text(canvas, text, x0, y0, x1, y1, colour="#FFFFFF", width_frac=0.09):
    """Neon letters for `text` centred in the box (x0, y0)–(x1, y1) px (y down), each letter 0.6 × 1 of the cap height,
    tubes `width_frac` of it wide; returns the coverage drawn."""
    cells = [0.42 if ch == " " else 0.6 for ch in text]
    gaps = 0.22 * (len(text) - 1)
    box_w, box_h = x1 - x0, y1 - y0
    cap = min(box_h * 0.62, box_w / max(1e-6, sum(cells) + gaps))
    total = (sum(cells) + gaps) * cap
    x = x0 + (box_w - total) * 0.5
    base = y0 + (box_h + cap) * 0.5
    cover = np.zeros((canvas.h, canvas.w))
    for ch, cw in zip(text, cells):
        for stroke in NEON_FONT.get(ch, []):
            line = canvas.line([(x + u * cap, base - v * cap) for u, v in stroke], max(1.5, width_frac * cap))
            if line.arr.size:
                rows, cols = line.arr.shape
                window = cover[line.j0:line.j0 + rows, line.i0:line.i0 + cols]
                np.maximum(window, line.arr, out=window)
        x += (cw + 0.22) * cap
    canvas.paint(cover, colour)
    return cover


# ---------------------------------------------------------------- texture sets


def save_canvas(ctx, texture_set, kind, values):
    """A canvas-style array (row 0 at the top) saved as it is: row r is v = r / height, as the standalone's UVs read it."""
    return selva.save_map(ctx, texture_set, kind, values)


def surface_detail(height_mm, texel_mm, albedo, strength=0.6, wrap=True, crease=0.12):
    """The texture-quality pass (docs/ART_PIPELINE.md, "Surface detail"): the relief's occlusion (multi-radius, from the
    height field) and the albedo darkened a little in the creases. Returns (albedo, occlusion)."""
    t = texel_mm[0] if not np.isscalar(texel_mm) else texel_mm
    relief = selva.occlusion(height_mm, texel_mm, radii_mm=(3.0 * t, 10.0 * t, 32.0 * t), strength=strength, wrap=wrap)
    return albedo * ((1.0 - crease) + crease * relief)[..., None], relief


def save_set(ctx, texture_set, albedo, height_mm, occlusion, roughness, metallic=None, emissive=None, texel_mm=(1.0, 1.0),
             wrap=True, alpha=None, zones=None):
    """Writes a texture set: Albedo (or AlbedoA with `alpha`: coverage for NM_Lit's alpha clip), Normal (from the height
    in mm), ORM, and Emissive (black when not given) or, with `zones`, the four-zone data map (h, w, 4) instead."""
    h, w = height_mm.shape
    if alpha is not None:
        save_canvas(ctx, texture_set, "AlbedoA", np.concatenate([albedo, np.clip(alpha, 0, 1)[..., None]], axis=2))
    else:
        save_canvas(ctx, texture_set, "Albedo", albedo)
    save_canvas(ctx, texture_set, "Normal", selva.normal_map(height_mm, texel_mm, wrap=wrap))
    metal = metallic if metallic is not None else np.zeros((h, w))
    if np.isscalar(metal):
        metal = np.full((h, w), float(metal))
    if np.isscalar(roughness):
        roughness = np.full((h, w), float(roughness))
    save_canvas(ctx, texture_set, "ORM", np.stack([occlusion, roughness, metal], axis=2))
    if zones is not None:
        save_canvas(ctx, texture_set, "Zones", np.clip(zones, 0.0, 1.0))
    else:
        save_canvas(ctx, texture_set, "Emissive", emissive if emissive is not None else np.zeros((8, 8)))


def noise(shape, seed, beta=3.0, low_cut=1.0, stretch=(1.0, 1.0)):
    """selva.spectral_noise from its own generator (0..1, mean 0.5, tileable both ways)."""
    return selva.spectral_noise(shape, np.random.default_rng(seed), beta=beta, low_cut=low_cut, stretch=stretch)


def fbm(shape, cells, seed, octaves=4, gain=0.5):
    return pk.fbm(shape, cells, seed, octaves=octaves, gain=gain)


def paint_chips(shape, seed, coverage=0.12, beta=3.2):
    """Flaking paint: smooth-edged blobs (beta ≥ 3, so they read clean in VR) covering about `coverage` of the sheet."""
    n = noise(shape, seed, beta=beta, low_cut=2.0)
    threshold = float(np.quantile(n, 1.0 - coverage))
    return selva.smoothstep(threshold, threshold + 0.03, n)
