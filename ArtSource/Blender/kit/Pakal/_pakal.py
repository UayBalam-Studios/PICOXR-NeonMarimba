"""Tumba de Pakal kit helpers (PRD GM-30, 5.7, Phase 15), shared by the Pakal scripts. Not an asset: build_all hashes
kit/Pakal/_*.py, the helpers declared in DEPENDS and the files in INPUTS into every Pakal asset.

The crypt is the reference standalone's (Reference/tumba_de_pakal_src/crypt.js), rebuilt here part by part. Its
geometry is written the standalone's way so it ports line by line:
- `Part` is crypt.js's Mesh over a selva.Builder: points in the standalone's frame (metres, +Y up, the player faces −Z
  with the marimba at the origin), a transform stack (push/pop), and the same primitives (face, box, rbox, tube, cyl,
  ring, lathe, sphere, octa, extrude_z). Each vertex lands in Blender as (x, −z, y): Blender +Y is Unity +Z, and
  Unity +Z is the standalone's −Z (PakalLayout), so a part is where the standalone has it and faces the same way.
- `L` is the standalone's LAYOUT, read from ArtSource/pakal_layout.json (Unity's PakalLayout, the single source; a test
  keeps it current) and turned back into the standalone's frame (z negated, yaws in radians, negated).
- UVs are the standalone's: v = 0 is a canvas's top row (WebGL uploads a canvas top row first). An array's row index
  is v whichever way it was painted, so a map painted canvas-style (row 0 at the top) is saved as it is
  (`save_canvas`; it only looks upside down in an image viewer); line art drawn in mm with y up (brocade.paint, row 0 at
  the bottom) is flipped to canvas rows first.
- Corner colour "Slots" (NM_Lit's three emission slots) comes from `part.slots`; motion (UV2) from the Builder's
  `moving()`; a per-vertex channel for NM_Glow (UV1) from `Part(channel_layer=True)` and `part.channel`. NM_Glow
  multiplies by the corner colour, so its parts (`Part(glow=True)`) write opaque white.

Every bpy and bmesh call here was checked against the Blender Lab MCP's API reference."""

import contextlib
import json
import math
import os

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

import _selva as selva
import _trim as trim
import nm_blender as nm

DEPENDS = ["Selva/_selva.py", "Selva/_trim.py", "Selva/SelvaCalendar.py", "Marimba/_brocade.py"]
INPUTS = ["ArtSource/pakal_layout.json"]

LAYOUT_PATH = os.path.join(nm.REPO_ROOT, "ArtSource", "pakal_layout.json")
CHANNEL = "Channel"
TAU = 2.0 * math.pi

_layout = None


def layout():
    """pakal_layout.json (Unity's PakalLayout), read once per build."""
    global _layout
    if _layout is None:
        with open(LAYOUT_PATH, encoding="utf-8") as f:
            _layout = json.load(f)
    return _layout


def _s(p):
    """A layout point (Unity axes) in the standalone's frame: [x, y, −z]."""
    return [p["x"], p["y"], -p["z"]]


def standalone_layout():
    """crypt.js's LAYOUT from the layout file (lengths unchanged, z negated, yaws back to the standalone's radians). The
    layout's yaws come two ways: a mirrored placement's (the console, the bust: a standalone yaw a is −a) and a facing
    (the lords, the vitrines: the front at Unity +Z turned to face the middle, a standalone yaw of π − a)."""
    j = layout()
    return {
        "crypt": {"halfWidth": j["halfWidth"], "near": -j["backZ"], "far": -j["frontZ"], "floor": j["floor"],
                  "wall": j["wallHeight"], "courses": j["courseCount"], "courseIn": j["courseIn"], "courseUp": j["courseUp"],
                  "door": [j["doorHalfWidth"], j["doorHeight"]]},
        "dais": {"halfX": j["dais"]["halfX"], "z0": -j["dais"]["z1"], "z1": -j["dais"]["z0"], "top": j["dais"]["top"]},
        "sarcophagus": {"z": -j["sarcophagusZ"], "tiers": [[t["halfX"], t["halfZ"], t["y0"], t["y1"]] for t in j["tiers"]],
                        "box": [j["box"]["halfX"], j["box"]["halfZ"], j["box"]["y0"], j["box"]["y1"]], "wall": j["boxWall"]},
        "lid": {"w": j["lid"]["width"], "l": j["lid"]["length"], "t": j["lid"]["thickness"], "tilt": j["lid"]["tilt"],
                "pivot": _s(j["lidPivot"])},
        "mask": {"at": _s(j["mask"]), "height": j["mask"]["scale"]},
        "lords": {"at": [_s(p) for p in j["lords"]], "yaw": [math.pi - math.radians(p["yaw"]) for p in j["lords"]],
                  "channels": j["lordChannels"], "colors": j["lordColors"]},
        "beams": {"y": j["beamHeight"], "z": [-z for z in j["beamZ"]]},
        "stair": {"width": j["stair"]["width"], "z0": -j["stair"]["z0"], "z1": -j["stair"]["z1"], "steps": j["stair"]["steps"],
                  "landing": j["stair"]["landing"], "headroom": j["stair"]["headroom"]},
        "ring": {"r0": j["ring"]["inner"], "r1": j["ring"]["outer"]},
        "scaffold": {"x": [j["scaffold"]["x0"], j["scaffold"]["x1"]], "z": [-j["scaffold"]["z1"], -j["scaffold"]["z0"]],
                     "levels": j["scaffold"]["levels"], "levelHeight": j["scaffold"]["levelHeight"]},
        "console": {"at": _s(j["console"]), "yaw": -math.radians(j["console"]["yaw"])},
        "bust": {"at": [j["bust"]["x"], -j["bust"]["z"]], "yaw": -math.radians(j["bust"]["yaw"]), "scale": j["bust"]["scale"],
                 "plinth": j["bustPlinth"]},
        "panels": {"z": -j["panels"]["z"], "y": [j["panels"]["y0"], j["panels"]["y1"]],
                   "x": [[c["x0"], c["x1"]] for c in j["panelColumns"]]},
        "vitrines": [(_s(p), math.pi - math.radians(p["yaw"])) for p in j["vitrines"]],
        "incensarios": [_s(p) for p in j["incensarios"]],
        "door": _s(j["door"]),
        "cases": [([c["x"], c["y"], -c["z"]], -math.radians(c["yaw"]), c["width"], c["height"], c["depth"]) for c in j["flightCases"]],
        "psychoduct": [_s(p) for p in j["psychoduct"]],
        "palette": j["palette"],
    }


L = None


def L_():
    global L
    if L is None:
        L = standalone_layout()
    return L


# ---------------------------------------------------------------- colours

def lin(hex_colour):
    """A '#rrggbb' colour in linear RGB (crypt.js's lin: gamma 2.2)."""
    return [math.pow(int(hex_colour[i:i + 2], 16) / 255.0, 2.2) for i in (1, 3, 5)]


# ---------------------------------------------------------------- the standalone's frame

def qx(a):
    return Quaternion((1.0, 0.0, 0.0), a)


def qy(a):
    return Quaternion((0.0, 1.0, 0.0), a)


def qz(a):
    return Quaternion((0.0, 0.0, 1.0), a)


def to_blender(p):
    """A standalone point (x, y up, z toward the player) in Blender axes."""
    return p[0], -p[2], p[1]


def unity_to_blender(p):
    return p[0], p[2], p[1]


def vsub(a, b):
    return [a[0] - b[0], a[1] - b[1], a[2] - b[2]]


def vadd(a, b):
    return [a[0] + b[0], a[1] + b[1], a[2] + b[2]]


def vscale(a, s):
    return [a[0] * s, a[1] * s, a[2] * s]


def vdot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def vcross(a, b):
    return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]


def vnorm(a):
    length = math.sqrt(vdot(a, a)) or 1.0
    return [a[0] / length, a[1] / length, a[2] / length]


def lerp(a, b, t):
    return a + (b - a) * t


def smooth(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def spline(points, n):
    """crypt.js's Catmull-Rom smoothing: `n` points per segment."""
    out = []
    for k in range(len(points) - 1):
        p0, p1, p2 = points[max(0, k - 1)], points[k], points[k + 1]
        p3 = points[min(len(points) - 1, k + 2)]
        for j in range(n):
            t = j / n
            t2, t3 = t * t, t * t * t
            out.append([0.5 * (2 * p1[i] + (-p0[i] + p2[i]) * t + (2 * p0[i] - 5 * p1[i] + 4 * p2[i] - p3[i]) * t2
                               + (-p0[i] + 3 * p1[i] - 3 * p2[i] + p3[i]) * t3) for i in range(3)])
    out.append(list(points[-1]))
    return out


def catenary(a, b, sag, n):
    return [[lerp(a[0], b[0], k / n), lerp(a[1], b[1], k / n) - sag * 4.0 * (k / n) * (1.0 - k / n), lerp(a[2], b[2], k / n)]
            for k in range(n + 1)]


class Part:
    """crypt.js's Mesh over a selva.Builder (see the module's notes). `tile` is the metres per texture repeat for box
    mapping; `uv` remaps every UV into an atlas region: a function (u, v) -> (u, v)."""

    def __init__(self, name, tile=1.0, uv=None, channel_layer=False, glow=False):
        self.b = selva.Builder(name)
        self.name = name
        self.tile = tile
        self.uv = uv or (lambda u, v: (u, v))
        self.stack = [Matrix.Identity(4)]
        self.slots = (1.0, 1.0, 1.0) if glow else (0.0, 0.0, 0.0)
        self.alpha = 1.0 if glow else 0.0
        self.channel = 0.0
        self.channel_layer = self.b.bm.loops.layers.uv.new(CHANNEL) if channel_layer else None

    # -- the transform stack (standalone frame)
    @property
    def m(self):
        return self.stack[-1]

    def push(self, t=None, q=None, s=None):
        local = Matrix.Translation(Vector(t or (0.0, 0.0, 0.0)))
        if q is not None:
            local = local @ q.to_matrix().to_4x4()
        if s is not None:
            local = local @ Matrix.Diagonal((s[0], s[1], s[2], 1.0))
        self.stack.append(self.m @ local)
        return self

    def pop(self):
        self.stack.pop()
        return self

    @contextlib.contextmanager
    def slot(self, weights):
        previous = self.slots
        self.slots = weights
        try:
            yield self
        finally:
            self.slots = previous

    def world(self, p):
        """A local point through the stack, in the standalone's frame."""
        return list(self.m @ Vector(p))

    def world_dir(self, d):
        return list(self.m.to_3x3() @ Vector(d))

    # -- faces
    def _verts(self, points):
        return [self.b.vert(to_blender(self.world(p))) for p in points]

    def _face(self, verts, uvs, normal):
        face = self.b.face(verts, [self.uv(u, v) for u, v in uvs], self.slots, self.alpha, facing=to_blender(normal))
        if self.channel_layer is not None:
            for loop in face.loops:
                loop[self.channel_layer].uv = (self.channel, 0.0)
        return face

    def face(self, pts, uvs, facing=None):
        """A flat polygon (3 or 4 points, counter-clockwise seen from the front) with its UVs; `facing` (a local
        direction) turns it to face that way whatever its winding."""
        world = [self.world(p) for p in pts]
        normal = self.world_dir(facing) if facing is not None else vnorm(vcross(vsub(world[1], world[0]), vsub(world[2], world[0])))
        verts = [self.b.vert(to_blender(p)) for p in world]
        self._face(verts, uvs, normal)
        return self

    def box(self, x0, y0, z0, x1, y1, z1, tile=None, skip=()):
        """crypt.js's box: an axis-aligned box in the current frame, its UVs box-mapped at `tile` metres."""
        t = tile or self.tile

        def f(key, pts, uv):
            if key not in skip:
                self.face(pts, [(a / t, b / t) for a, b in uv])

        f("+x", [[x1, y0, z1], [x1, y0, z0], [x1, y1, z0], [x1, y1, z1]], [[-z1, y0], [-z0, y0], [-z0, y1], [-z1, y1]])
        f("-x", [[x0, y0, z0], [x0, y0, z1], [x0, y1, z1], [x0, y1, z0]], [[z0, y0], [z1, y0], [z1, y1], [z0, y1]])
        f("+y", [[x0, y1, z1], [x1, y1, z1], [x1, y1, z0], [x0, y1, z0]], [[x0, -z1], [x1, -z1], [x1, -z0], [x0, -z0]])
        f("-y", [[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]], [[x0, z0], [x1, z0], [x1, z1], [x0, z1]])
        f("+z", [[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], [[x0, y0], [x1, y0], [x1, y1], [x0, y1]])
        f("-z", [[x1, y0, z0], [x0, y0, z0], [x0, y1, z0], [x1, y1, z0]], [[-x1, y0], [-x0, y0], [-x0, y1], [-x1, y1]])
        return self

    def grid(self, rows, uvs, normals=None):
        """Quads between rows of local points (each row the same length); uvs[r][c]; outward from normals[r][c] when given,
        else from the winding (rows run so that row × column is outward)."""
        verts = [self._verts(row) for row in rows]
        for r in range(len(rows) - 1):
            for c in range(len(rows[r]) - 1):
                quad = [verts[r][c], verts[r + 1][c], verts[r + 1][c + 1], verts[r][c + 1]]
                quv = [uvs[r][c], uvs[r + 1][c], uvs[r + 1][c + 1], uvs[r][c + 1]]
                if normals is not None:
                    n = normals[r][c]
                    normal = self.world_dir(n)
                else:
                    a, b, d = (Vector(self.world(rows[r][c])), Vector(self.world(rows[r + 1][c])),
                               Vector(self.world(rows[r][c + 1])))
                    normal = list((b - a).cross(d - a))
                if Vector(normal).length < 1e-12:
                    continue
                try:
                    self._face(quad, quv, normal)
                except ValueError:
                    pass  # a quad that collapses onto a pole (coincident verts are fine; repeated ones are not)
        return verts

    def tube(self, path, r, seg, radius=None, around=False, u0=0.0, u_scale=1.0):
        """crypt.js's tube: a tube along `path` (parallel transport); u is the arc length from u0 (metres × u_scale), v
        goes around; with `around`, u goes around and v runs 0..1 along. Returns the length."""
        n = len(path)
        tangents = [vnorm(vsub(path[min(n - 1, k + 1)], path[max(0, k - 1)])) for k in range(n)]
        lengths = [0.0]
        for k in range(1, n):
            lengths.append(lengths[-1] + math.sqrt(vdot(vsub(path[k], path[k - 1]), vsub(path[k], path[k - 1]))))
        normal = vnorm(vcross(tangents[0], [0, 1, 0])) if abs(tangents[0][1]) < 0.9 else vnorm(vcross(tangents[0], [1, 0, 0]))
        rows, uvs, normals = [], [], []
        for k in range(n):
            if k:
                d = vdot(normal, tangents[k])
                normal = vnorm(vsub(normal, vscale(tangents[k], d)))
            binormal = vcross(tangents[k], normal)
            rr = r * (radius(lengths[k], k) if radius else 1.0)
            row, uv_row, n_row = [], [], []
            for j in range(seg + 1):
                a = TAU * j / seg
                direction = vadd(vscale(normal, math.cos(a)), vscale(binormal, math.sin(a)))
                row.append(vadd(path[k], vscale(direction, rr)))
                uv_row.append((j / seg, lengths[k] / (lengths[-1] or 1.0)) if around else (u0 + lengths[k] * u_scale, j / seg))
                n_row.append(direction)
            rows.append(row)
            uvs.append(uv_row)
            normals.append(n_row)
        # Each quad's outward normal: the mean of its corner directions.
        quad_normals = [[vadd(normals[k][j], normals[k][j + 1]) for j in range(seg)] for k in range(n)]
        self.grid(rows, uvs, quad_normals)
        return lengths[-1]

    def cyl(self, p0, p1, r0, r1, seg, caps=False, around=False):
        """crypt.js's cyl: a cylinder from p0 to p1 (radius r0 to r1), optionally capped."""
        self.tube([p0, p1], 1.0, seg, radius=lambda s, k: r1 if k else r0, around=around)
        if caps:
            axis = vnorm(vsub(p1, p0))
            a = vnorm(vcross(axis, [0, 1, 0])) if abs(axis[1]) < 0.9 else vnorm(vcross(axis, [1, 0, 0]))
            b = vcross(axis, a)
            for p, r, sign in ((p0, r0, -1.0), (p1, r1, 1.0)):
                if r <= 0.0:
                    continue
                centre = self._verts([p])[0]
                rim = self._verts([vadd(p, vadd(vscale(a, math.cos(TAU * j / seg) * r), vscale(b, math.sin(TAU * j / seg) * r)))
                                   for j in range(seg)])
                for j in range(seg):
                    t0, t1 = TAU * j / seg, TAU * (j + 1) / seg
                    uv = [(0.5, 0.5), (0.5 + 0.5 * math.cos(t0), 0.5 + 0.5 * math.sin(t0)),
                          (0.5 + 0.5 * math.cos(t1), 0.5 + 0.5 * math.sin(t1))]
                    self._face([centre, rim[j], rim[(j + 1) % seg]], uv, self.world_dir(vscale(axis, sign)))
        return self

    def ring(self, r0, r1, seg, start=0.0, end=TAU, z=0.0, uv=None):
        """crypt.js's ring: a disc or ring in the frame's XY plane facing +Z; UVs planar over [−r1, r1] unless uv(x, y,
        outer, t) gives them."""
        inner, outer, uv_in, uv_out = [], [], [], []
        for j in range(seg + 1):
            a = start + (end - start) * j / seg
            c, s = math.cos(a), math.sin(a)
            outer.append([c * r1, s * r1, z])
            inner.append([c * r0, s * r0, z])
            uv_out.append(uv(c * r1, s * r1, 1, j / seg) if uv else (0.5 + 0.5 * c, 0.5 - 0.5 * s))
            uv_in.append(uv(c * r0, s * r0, 0, j / seg) if uv else (0.5 + 0.5 * c * r0 / r1, 0.5 - 0.5 * s * r0 / r1))
        normal = [[0.0, 0.0, 1.0]] * seg
        self.grid([inner, outer], [uv_in, uv_out], [normal, normal])
        return self

    def extrude_z(self, profile, z0, z1, side, tile=None):
        """crypt.js's extrudeZ: a profile [(x, y)] swept along z from z0 to z1; normals face `side` (+1: left of travel)."""
        t = tile or self.tile
        s = 0.0
        for k in range(len(profile) - 1):
            (a0, b0), (a1, b1) = profile[k], profile[k + 1]
            length = math.hypot(a1 - a0, b1 - b0)
            if length < 1e-6:
                continue
            normal = [-(b1 - b0) / length * side, (a1 - a0) / length * side, 0.0]
            pts = [[a0, b0, z0], [a1, b1, z0], [a1, b1, z1], [a0, b0, z1]]
            uvs = [(z0 / t, s / t), (z0 / t, (s + length) / t), (z1 / t, (s + length) / t), (z1 / t, s / t)]
            verts = self._verts(pts)
            self._face(verts, uvs, self.world_dir(normal))
            s += length
        return self

    def beam(self, p0, p1, width, depth, band, caps=True, u_offset=0.0):
        """A straight member on a SelvaTrim band (selva.Builder.beam): u along it at the band's tile, v across the band."""
        a, b = to_blender(self.world(p0)), to_blender(self.world(p1))
        self.b.beam(a, b, width, depth, trim.beam_uvs(band, u_offset), self.slots, caps=caps)
        return self

    def tbox(self, x0, y0, z0, x1, y1, z1, band):
        """An axis-aligned box on a SelvaTrim band: a capped beam along its longest axis (u along it, v across the band)."""
        lo, hi = [x0, y0, z0], [x1, y1, z1]
        size = [hi[k] - lo[k] for k in range(3)]
        axis = max(range(3), key=lambda k: size[k])
        others = [k for k in range(3) if k != axis]
        mid = [(lo[k] + hi[k]) * 0.5 for k in range(3)]
        a, b = list(mid), list(mid)
        a[axis], b[axis] = lo[axis], hi[axis]
        width, depth = size[others[0]], size[others[1]]
        start, end = self.world(a), self.world(b)
        up = self.world_dir([1.0 if k == others[1] else 0.0 for k in range(3)])
        self.b.beam(to_blender(start), to_blender(end), width, depth, trim.beam_uvs(band), self.slots, caps=True,
                    up=to_blender(up))
        return self

    @contextlib.contextmanager
    def band(self, name, bands=None):
        """Tubes, cylinders and lathes built inside go on a band (SelvaTrim's unless `bands` names another sheet's): u in
        metres along at the band's tile, v around across the band."""
        v0, v1, tile, _ = (bands or trim.BANDS)[name]
        previous = self.uv
        self.uv = lambda u, v: (u / tile, v0 + (v1 - v0) * min(1.0, max(0.0, v)))
        try:
            yield self
        finally:
            self.uv = previous

    def cabinet(self, w, d, y0, y1, r, m, uv, open_front=False):
        """A rounded box (a cabinet, a case): a rounded-rectangle section of half sizes w × d and corner radius r from y0
        to y1, its top and bottom edges rounded by r too (m segments per quarter round). uv(along, y) -> (u, v), `along`
        the metres round the section from its +x side's middle, so a band that tiles in u wraps it without a seam.
        With `open_front` the flat front (z = d, x within ±(w − r), y from y0 + r to y1 − r) is left open for a baffle cut
        for drivers; returns (x half width, y bottom, y top, along at x = +(w − r)) of that opening."""
        def section(e):
            pts, dirs = [], []
            cr = max(r - e, 0.003)
            for cx, cz, a0 in ((w - r, d - r, 0.0), (-(w - r), d - r, math.pi * 0.5), (-(w - r), -(d - r), math.pi),
                               (w - r, -(d - r), math.pi * 1.5)):
                for k in range(m + 1):
                    a = a0 + math.pi * 0.5 * k / m
                    pts.append((cx + cr * math.cos(a), cz + cr * math.sin(a)))
                    dirs.append((math.cos(a), math.sin(a)))
            return pts, dirs

        full, _ = section(0.0)
        along = [0.0]
        for k in range(1, len(full) + 1):
            a, b = full[k - 1], full[k % len(full)]
            along.append(along[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
        levels = [(y0 + r * (1 - math.cos(t)), r * (1 - math.sin(t)), -math.cos(t), math.sin(t))
                  for t in (math.pi * 0.5 * k / m for k in range(m + 1))]
        levels += [(y1 - r * (1 - math.cos(t)), r * (1 - math.sin(t)), math.cos(t), math.sin(t))
                   for t in (math.pi * 0.5 * k / m for k in range(m, -1, -1))]
        rows, uvs, normals = [], [], []
        for y, e, ny, nxz in levels:
            pts, dirs = section(e)
            pts, dirs = pts + pts[:1], dirs + dirs[:1]
            rows.append([[x, y, z] for x, z in pts])
            uvs.append([uv(along[k], y) for k in range(len(pts))])
            normals.append([[dx * nxz, ny, dz * nxz] for dx, dz in dirs])
        quad_n = [[vadd(vadd(normals[i][j], normals[i][j + 1]), vadd(normals[i + 1][j], normals[i + 1][j + 1]))
                   for j in range(len(rows[0]) - 1)] for i in range(len(rows) - 1)]
        if open_front:
            # The flat front is the quad between the first corner's last point (column m) and the second's first (m + 1),
            # from the bottom round's top (row m, y0 + r) to the top round's foot (row m + 1, y1 − r).
            verts = [self._verts(row) for row in rows]
            for i in range(len(rows) - 1):
                for j in range(len(rows[0]) - 1):
                    if (i, j) == (m, m) or Vector(quad_n[i][j]).length < 1e-12:
                        continue
                    try:
                        self._face([verts[i][j], verts[i + 1][j], verts[i + 1][j + 1], verts[i][j + 1]],
                                   [uvs[i][j], uvs[i + 1][j], uvs[i + 1][j + 1], uvs[i][j + 1]], self.world_dir(quad_n[i][j]))
                    except ValueError:
                        pass  # as grid(): a quad collapsed onto a pole
        else:
            self.grid(rows, uvs, quad_n)
        for y, ny in ((y0, -1.0), (y1, 1.0)):   # flat caps
            pts, _ = section(r)
            ring = [[x, y, z] for x, z in pts]
            centre = self._verts([[0.0, y, 0.0]])[0]
            verts = self._verts(ring)
            for j in range(len(ring)):
                k = (j + 1) % len(ring)
                self._face([centre, verts[j], verts[k]], [uv(0.0, y), uv(along[j], y), uv(along[j + 1], y)],
                           self.world_dir([0.0, ny, 0.0]))
        if open_front:
            return w - r, y0 + r, y1 - r, along[m]
        return self

    def rbox(self, x0, y0, z0, x1, y1, z1, r, m, tile=None):
        """crypt.js's rbox: a box with rounded edges and corners (radius r, m segments per edge), box-mapped UVs."""
        t = tile or self.tile
        lo, hi = [x0, y0, z0], [x1, y1, z1]

        def samples(a0, a1):
            out = [a0 + r * (1.0 - math.cos(math.pi * 0.5 * k / m)) for k in range(m + 1)]
            out += [a1 - r * (1.0 - math.cos(math.pi * 0.5 * k / m)) for k in range(m, -1, -1)]
            return out

        axes = [samples(x0, x1), samples(y0, y1), samples(z0, z1)]
        for a in range(3):
            for sign in (-1, 1):
                b, c = (a + 1) % 3, (a + 2) % 3
                rows, uvs, normals = [], [], []
                for i in range(len(axes[b])):
                    row, uv_row, n_row = [], [], []
                    for j in range(len(axes[c])):
                        q = [0.0, 0.0, 0.0]
                        q[a] = hi[a] if sign > 0 else lo[a]
                        q[b], q[c] = axes[b][i], axes[c][j]
                        cc = [min(hi[k] - r, max(lo[k] + r, q[k])) for k in range(3)]
                        d = vsub(q, cc)
                        n = vnorm(d) if vdot(d, d) > 1e-12 else [float(sign) if k == a else 0.0 for k in range(3)]
                        pos = vadd(cc, vscale(n, r))
                        row.append(pos)
                        uv_row.append(((pos[b] if sign > 0 else -pos[b]) / t, pos[c] / t))
                        n_row.append(n)
                    rows.append(row)
                    uvs.append(uv_row)
                    normals.append(n_row)
                quad_n = [[vadd(vadd(normals[i][j], normals[i][j + 1]), vadd(normals[i + 1][j], normals[i + 1][j + 1]))
                           for j in range(len(axes[c]) - 1)] for i in range(len(axes[b]) - 1)]
                self.grid(rows, uvs, quad_n)
        return self

    def lathe(self, profile, seg, u_range=(0.0, 1.0)):
        """crypt.js's lathe: a surface of revolution about the frame's z axis from a profile [(r, z)]; normals from the
        profile. A ring at radius 0 closes to a point."""
        n = len(profile)
        rows, uvs, normals = [], [], []
        for k in range(n):
            a0, a1 = profile[max(0, k - 1)], profile[min(n - 1, k + 1)]
            tr, tz = a1[0] - a0[0], a1[1] - a0[1]
            length = math.hypot(tr, tz) or 1.0
            row, uv_row, n_row = [], [], []
            for j in range(seg + 1):
                t = TAU * j / seg
                c, s = math.cos(t), math.sin(t)
                row.append([profile[k][0] * c, profile[k][0] * s, profile[k][1]])
                uv_row.append((lerp(u_range[0], u_range[1], j / seg), k / (n - 1)))
                n_row.append([tz / length * c, tz / length * s, -tr / length])
            rows.append(row)
            uvs.append(uv_row)
            normals.append(n_row)
        quad_n = [[vadd(vadd(normals[k][j], normals[k][j + 1]), vadd(normals[k + 1][j], normals[k + 1][j + 1]))
                   for j in range(seg)] for k in range(n - 1)]
        verts = [self._verts(row) for row in rows]
        for k in range(n - 1):
            for j in range(seg):
                normal = self.world_dir(quad_n[k][j])
                if profile[k][0] == 0.0 and profile[k + 1][0] == 0.0:
                    continue
                if profile[k][0] == 0.0:
                    tri = [verts[k][j], verts[k + 1][j], verts[k + 1][j + 1]]
                    self._face(tri, [uvs[k][j], uvs[k + 1][j], uvs[k + 1][j + 1]], normal)
                elif profile[k + 1][0] == 0.0:
                    tri = [verts[k][j], verts[k + 1][j], verts[k][j + 1]]
                    self._face(tri, [uvs[k][j], uvs[k + 1][j], uvs[k][j + 1]], normal)
                else:
                    quad = [verts[k][j], verts[k + 1][j], verts[k + 1][j + 1], verts[k][j + 1]]
                    self._face(quad, [uvs[k][j], uvs[k + 1][j], uvs[k + 1][j + 1], uvs[k][j + 1]], normal)
        return self

    def sphere(self, c, r, nu, nv):
        profile = [(r * math.cos(-math.pi * 0.5 + math.pi * k / nv), r * math.sin(-math.pi * 0.5 + math.pi * k / nv))
                   for k in range(nv + 1)]
        profile[0], profile[-1] = (0.0, -r), (0.0, r)
        return self.push(c, qx(-math.pi * 0.5)).lathe(profile, nu).pop()

    def octa(self, c, r, uv):
        """crypt.js's octa: a small octahedron (a bolt head, a spark) with every corner on one UV."""
        p = [[r, 0, 0], [-r, 0, 0], [0, r, 0], [0, -r, 0], [0, 0, r], [0, 0, -r]]
        for a, b, d in ((0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)):
            pts = [vadd(c, p[a]), vadd(c, p[b]), vadd(c, p[d])]
            self._face(self._verts(pts), [uv, uv, uv], self.world_dir(vnorm(vadd(vadd(p[a], p[b]), p[d]))))
        return self

    # -- output
    @property
    def empty(self):
        return len(self.b.bm.faces) == 0

    def finish(self, sharp_angle=math.radians(40.0)):
        return self.b.finish(sharp_angle)


def export(ctx, part, name, budget, lightmapped=True, anchors=(), planar=False):
    """Finishes, unwraps (UV1 for the bake when lightmapped) and exports a part as <Asset>_<Name>.fbx; returns its sidecar
    entry. Anchors are standalone points, written in Unity axes."""
    triangles = part.finish()
    obj = part.b.to_object(ctx)
    obj.name = f"{ctx.asset}_{name}"
    if lightmapped:
        selva.lightmap_unwrap(obj, planar=planar)
    mesh, _ = selva.export_module(ctx, obj, name)
    print(f"[{ctx.asset}] {name}: {triangles} triangles")
    return selva.module_entry(name, mesh, triangles, budget, is_static=lightmapped,
                              anchors=[to_blender(a) for a in anchors])


# ---------------------------------------------------------------- texture sets (numpy, canvas rows: row 0 at the top)

def save_canvas(ctx, texture_set, kind, values):
    """Saves a map painted canvas-style (row 0 at the top, as crypt.js's canvases): row r is v = r / height, as the
    standalone's UVs read it (selva.save_map stores row 0 at v = 0)."""
    return selva.save_map(ctx, texture_set, kind, values)


def flat_maps(ctx, texture_set, albedo, roughness=0.6, metallic=0.0, size=16, emissive=0.0):
    """A plain texture set (small uniform maps) for parts whose look is a colour: albedo linear rgb."""
    a = np.ones((size, size, 3)) * np.array(albedo)
    selva.save_map(ctx, texture_set, "Albedo", a)
    selva.save_map(ctx, texture_set, "Normal", np.ones((size, size, 3)) * np.array([0.5, 0.5, 1.0]))
    selva.save_map(ctx, texture_set, "ORM", np.stack([np.ones((size, size)), np.full((size, size), roughness),
                                                       np.full((size, size), metallic)], axis=2))
    selva.save_map(ctx, texture_set, "Emissive", np.full((size, size), emissive))


def fbm(shape, cells, seed, octaves=4, gain=0.5):
    """crypt.js's fbm: tileable value noise, `cells` (x, y) lattice cells at the first octave."""
    return selva.value_noise(shape, cells, np.random.default_rng(seed), octaves=octaves, persistence=gain)


def stone_set(n, seed, tile, rows, color, mortar, tint_amp, rough, rough_var, normal, min_len=0.7, max_len=1.5, grid=0,
              joint=0.012, bevel=0.03, veins=0.0, vein_light=0.0, weathering=0.0, tooling=0.0, damp=0.0, scuffs=0.0):
    """crypt.js's stoneSet: ashlar courses (or a grid of slabs) `tile` metres across, with block tints, chamfered joints,
    pits and optional veins; with `weathering` (0..1) the blocks' edges are chipped, water has streaked them and the
    joints hold grime. Returns (albedo linear rgb, height, occlusion, roughness), tileable both ways.

    The texture-quality pass adds (from its own generator, so the blocks stay where they were): the arrises worn paler
    (with weathering), the relief's occlusion (the lightmap's light is non-directional, so the relief shows through it),
    and optionally `tooling` (0..1: the mason's chisel lines, each block dressed its own way), `damp` (0..1: dark mould
    along the joints and pale calcite weeping down from them, as in a closed, humid crypt) and `scuffs` (0..1: polished
    slabs scratched and dulled by feet, dust in the joints)."""
    rng = np.random.default_rng(seed)
    big = fbm((n, n), (4, 4), seed + 1)
    mid = fbm((n, n), (16, 16), seed + 2, octaves=3)
    fine = fbm((n, n), (64, 64), seed + 3, octaves=2, gain=0.6)
    vein = fbm((n, n), (6, 6), seed + 4, octaves=5, gain=0.55)
    ppm = n / tile
    row_h = n / rows
    xs = np.arange(n)
    edge = np.zeros((n, n))
    tints = np.zeros((n, n, 3))
    ids = np.zeros((n, n), np.int64)
    for row in range(rows):
        if grid:
            cuts = np.array([k * n / grid for k in range(grid)])
        else:
            start = rng.random() * n
            cuts = [start]
            x = start
            while True:
                x += (min_len + rng.random() * (max_len - min_len)) * ppm
                if x >= start + n - min_len * ppm * 0.6:
                    break
                cuts.append(x)
            cuts = np.sort(np.mod(np.array(cuts), n))
        d = np.abs(xs[:, None] - cuts[None, :])
        d = np.minimum(d, n - d)
        dist = d.min(axis=1)
        block = np.searchsorted(cuts, xs, side="right") - 1
        block[block < 0] = len(cuts) - 1
        tint = rng.random((len(cuts), 3))
        y0, y1 = int(round(row * row_h)), int(round((row + 1) * row_h))
        y_in = np.arange(y1 - y0) + 0.5
        dy = np.minimum(y_in, (y1 - y0) - y_in)
        edge[y0:y1] = np.minimum(dist[None, :], dy[:, None])
        tints[y0:y1] = tint[block][None, :, :]
        ids[y0:y1] = (row * 4096 + block)[None, :]
    if weathering:
        chips = fbm((n, n), (24, 24), seed + 5, octaves=4, gain=0.6)
        edge = edge + (chips - 0.5) * weathering * 2.2 * bevel * ppm
    inside = smoothstep(joint * ppm, (joint + bevel) * ppm, edge)
    streak = np.power(1.0 - np.minimum(1.0, np.abs(vein - 0.5) * veins), 10) if veins else np.zeros((n, n))
    pit = np.where(fine < 0.22, (0.22 - fine) * 1.5, 0.0)
    height = inside * (0.75 + 0.15 * tints[..., 0] + 0.12 * mid) + 0.08 * fine - pit * inside
    k = (0.72 + 0.5 * big + 0.18 * (mid - 0.5)) * ((1.0 - tint_amp + 2.0 * tint_amp * tints[..., 1]) if tint_amp else 1.0)
    k = k * (1.0 - 0.35 * pit) + streak * vein_light
    if weathering:
        water = selva.spectral_noise((n, n), np.random.default_rng(seed + 6), beta=2.6, stretch=(1.0, 7.0))
        grime = 1.0 - smoothstep(0.0, 3.0 * bevel * ppm, edge)
        k = k * (1.0 - weathering * (0.45 * np.clip(water - 0.45, 0.0, 1.0) + 0.25 * grime))
        pit = pit * (1.0 + 2.0 * weathering)
    extra = np.random.default_rng(seed + 7)
    texel_mm = tile * 1000.0 / n
    gloss = np.zeros((n, n))
    if tooling:
        # Chisel lines (at least five texels apart, so they don't alias) across each block's face, at the block's own
        # angle, fading where they've worn.
        angle = selva.ids_random(ids, extra) * math.pi
        X, Y = np.meshgrid(np.arange(n), np.arange(n))
        across = (X * np.cos(angle) + Y * np.sin(angle)) * texel_mm / max(18.0, 5.0 * texel_mm)
        worn = selva.spectral_noise((n, n), extra, beta=2.0, low_cut=8.0)
        marks = (0.5 + 0.5 * np.cos(2.0 * math.pi * across + 3.0 * mid)) * selva.smoothstep(0.3, 0.6, worn) * inside
        height = height + 0.05 * tooling * marks
        k = k * (1.0 - 0.06 * tooling * marks)
    if damp:
        # Mould along the joints and the blocks' lower edges; calcite weeping down from the bed joints in pale streaks.
        blotch = selva.spectral_noise((n, n), extra, beta=3.2, low_cut=4.0)
        near_joint = selva.blur(1.0 - smoothstep(joint * ppm, (joint + 4.0 * bevel) * ppm, edge), 2.0)
        mould = selva.smoothstep(0.35, 0.8, near_joint * (0.3 + 1.2 * blotch)) * damp
        bed = np.zeros((n, n))
        for row in range(rows):
            y0 = int(round(row * row_h))
            bed[y0:y0 + max(1, int(joint * ppm))] = 1.0
        weep = selva.run_down(bed * (blotch > 0.55), 0.18 * row_h, down=-1, wrap=True) * inside
        weep = weep * (0.5 + 0.5 * fine) * damp
        k = k * (1.0 - 0.55 * mould) + 0.35 * weep
        height = height + 0.06 * weep
        gloss += 0.15 * mould
    if scuffs:
        # Feet: fine scratches in every direction, dulled arcs, dust settled in the joints.
        scratch = selva.scratches((n, n), (tile * 1000.0, tile * 1000.0), extra, int(500 * scuffs), (20.0, 220.0),
                                  half_mm=0.35, value=(0.3, 1.0))
        dull = selva.smoothstep(0.55, 0.8, selva.spectral_noise((n, n), extra, beta=2.2, low_cut=6.0)) * inside
        dust = (1.0 - inside) * (0.5 + 0.5 * fine)
        k = k * (1.0 + 0.35 * scuffs * scratch + 0.1 * dull) + 0.25 * dust * scuffs
        height = height - 0.03 * scratch
        gloss += scuffs * (0.25 * dull + 0.15 * scratch)
    m = mortar + (1.0 - mortar) * inside
    albedo = np.stack([color[0] * k * m, color[1] * k * m * (1.0 + 0.04 * (tints[..., 2] - 0.5)), color[2] * k * m], axis=2)
    if damp:
        albedo = albedo * (1.0 - mould[..., None] * 0.5) + np.array([0.012, 0.018, 0.010]) * mould[..., None] * 0.5
    occlusion = (0.55 + 0.45 * inside) * (1.0 - 0.3 * pit)
    roughness = np.clip(rough + rough_var * (mid - 0.5) + (1.0 - inside) * 0.3 - streak * 0.15 + gloss, 0.05, 1.0)
    # The standalone's normal strength works on 0..1 heights per texel; in mm per texel for selva.normal_map.
    height_mm = height * normal
    # The arrises wear paler where the stone weathers; the relief's own occlusion joins the joints'.
    if weathering:
        arris = selva.convexity(height_mm, texel_mm, 4.0 * texel_mm) * inside
        albedo = albedo * (1.0 + 0.3 * weathering * arris)[..., None]
    relief = selva.occlusion(height_mm, texel_mm, radii_mm=(3.0 * texel_mm, 10.0 * texel_mm, 32.0 * texel_mm), strength=0.6)
    occlusion = np.minimum(occlusion, relief)
    albedo = albedo * (0.88 + 0.12 * relief)[..., None]
    return albedo, height_mm, occlusion, roughness


def save_set(ctx, texture_set, albedo, height_mm, occlusion, roughness, metallic=None, emissive=None, texel_mm=(1.0, 1.0),
             wrap=True, canvas=False):
    """Writes a texture set's four maps (Emissive black when not given). `canvas`: arrays painted with row 0 at the top."""
    save = save_canvas if canvas else selva.save_map
    n_h, n_w = height_mm.shape
    save(ctx, texture_set, "Albedo", albedo)
    normal = selva.normal_map(height_mm, texel_mm, wrap=wrap)
    selva.save_map(ctx, texture_set, "Normal", normal)
    metal = metallic if metallic is not None else np.zeros((n_h, n_w))
    save(ctx, texture_set, "ORM", np.stack([occlusion, roughness, metal], axis=2))
    save(ctx, texture_set, "Emissive", emissive if emissive is not None else np.zeros((8, 8)))


def smoothstep(a, b, x):
    return selva.smoothstep(a, b, x)


def half(values):
    """A map at half its size (the mean of each 2 × 2 block): data maps that don't need the colour map's detail."""
    h, w = values.shape[0] // 2 * 2, values.shape[1] // 2 * 2
    v = values[:h, :w]
    return 0.25 * (v[0::2, 0::2] + v[1::2, 0::2] + v[0::2, 1::2] + v[1::2, 1::2])


# ---------------------------------------------------------------- the sign atlas (PakalSigns, built by PakalGlyphs)

SIGNS_MAP = 2048
# Atlas regions (u0, v0, u1, v1) in canvas UVs (v = 0 at the top): the day signs and the numerals as 5 × 4 cells of
# 256 px each (crypt.js's atlases), the Long Count plaque, the flight cases' and the bust's labels, the museum wall.
SIGN_REGIONS = {
    "days": (0.0, 0.0, 0.625, 0.5),
    "numerals": (0.0, 0.5, 0.625, 1.0),
    "longcount": (0.625, 0.0, 1.0, 0.1875),
    "case": (0.625, 0.1875, 0.875, 0.3125),
    "bust": (0.625, 0.3125, 0.875, 0.4375),
    "wall": (0.875, 0.1875, 1.0, 0.25),
    "dark": (0.875, 0.25, 1.0, 0.3125),
}


def sign_uv(region):
    """A (u, v) -> atlas (u, v) map into a region of PakalSigns: the region's own 0..1 UVs, v down as a canvas."""
    u0, v0, u1, v1 = SIGN_REGIONS[region]
    return lambda u, v: (u0 + (u1 - u0) * u, v0 + (v1 - v0) * v)


def sign_cell(k):
    """crypt.js's cell(k) in a 5 × 4 atlas region: (u0, v0, du, dv) in that region's 0..1 UVs."""
    return (k % 5) / 5.0, (k // 5) / 4.0, 0.2, 0.25


# Emission slots (vertex colour rgb) on the crypt's NM_Lit slot materials.
SLOT1, SLOT2, SLOT3, NONE = (1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0), (0.0, 0.0, 0.0)

# The PakalLeds sheet (512²; canvas v ranges): a white LED strip, a warm lamp lens, the psychoduct's spine and chevrons.
LED_V = (0.02, 0.23)
LENS_V = (0.27, 0.48)
DUCT_V = (0.5, 1.0)


def led_uv():
    """UVs on the LED band: u as given (metres along the strip: the pulses run along it, the band tiles in u), v across it."""
    return lambda u, v: (u, LED_V[0] + (LED_V[1] - LED_V[0]) * min(1.0, max(0.0, v)))
