"""Pakal's stucco head (the portrait found under his sarcophagus in 1952), modelled in Blender from the museum's
photographs for the Tumba de Pakal standalone. No scan is used: the profile line is traced from a side photograph and the
widths from a front one; the rest is sculpted here.

This copy is the Unity kit's source (PRD 5.7, Phase 15): PakalHead.py calls build() and joined(), then decimates and
bakes the game mesh. The standalone keeps its own copy (Reference/tumba_de_pakal_src/blender/pakal_head.py), which also
bakes the stucco colour and writes its pakal_head.glb; change both together. One difference: with TRIM_SUNKEN (the kit
sets it) each relief drops its skirt under the skin, which the game mesh's decimation would fan out through the skin.

Model space is centimetres, y up, z forward (the face looks along +z), x to his left. The chin's underside is at y = 0 and
the ear canal at z = 0. Blender gets (x, -z, y) in metres, so the glTF export gives (x, y, z) back in metres.
"""
import math
import os

import bmesh
import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
TRIM_SUNKEN = False
GLB = os.path.join(HERE, "..", "assets", "pakal_head.glb")
COLLECTION = "PAKAL_HEAD"

# ---------------------------------------------------------------- reference data

# The face's midline, traced from the side photograph (37 px per cm): (y, z) from the forehead under the band to the neck.
MIDLINE = [
    (-3.2, 6.55), (-2.62, 6.62), (-2.35, 6.76), (-2.08, 6.84), (-1.81, 6.92), (-1.54, 6.97), (-1.27, 7.08), (-1.0, 7.16),
    (-0.85, 7.4), (-0.72, 8.2), (-0.6, 9.2), (-0.46, 10.0), (-0.19, 10.59), (0.08, 10.95), (0.35, 11.14), (0.62, 11.3), (0.89, 11.41),
    (1.16, 11.46), (1.43, 11.43), (1.7, 11.46), (1.97, 11.41), (2.24, 11.27), (2.51, 11.43), (2.78, 12.08), (3.05, 12.59),
    (3.32, 12.7), (3.59, 12.7), (3.86, 12.81), (4.14, 13.05), (4.41, 13.22), (4.68, 13.57), (4.95, 13.46), (5.22, 13.27),
    (5.49, 13.16), (5.76, 13.05), (6.03, 13.95), (6.3, 14.84), (6.57, 15.08), (6.84, 15.19), (7.11, 15.24), (7.38, 15.24),
    (7.65, 15.24), (7.92, 15.19), (8.19, 15.11), (8.46, 15.05), (8.73, 15.03), (9.0, 14.95), (9.27, 14.86), (9.54, 14.78),
    (9.81, 14.7), (10.08, 14.65), (10.35, 14.59), (10.62, 14.54), (10.89, 14.49), (11.16, 14.41), (11.43, 14.3),
    (11.7, 14.24), (11.97, 14.14), (12.24, 14.05), (12.51, 13.97), (12.78, 13.89), (13.05, 13.81), (13.32, 13.73),
    (13.59, 13.65), (13.86, 13.57), (14.14, 13.49), (14.41, 13.43), (14.68, 13.32), (14.95, 13.14), (15.22, 13.08),
    (15.49, 12.89), (15.76, 12.68), (16.03, 12.43), (16.3, 12.14),
    # above the forehead, under the band and the hair, sloping back with the shaped skull
    (16.8, 11.6), (17.4, 11.0), (18.5, 10.5), (20.5, 9.4), (22.0, 7.6), (23.2, 5.4), (24.0, 3.0), (24.4, 1.0)]

# The midline of the muzzle under the lips: the sections carry this, and the lips are added on it as a feature whose
# thickness at the midline is the traced profile's difference from it.
MUZZLE = [(1.7, 11.46), (2.3, 11.7), (3.4, 12.3), (4.4, 12.7), (4.7, 12.8), (5.3, 12.95), (5.76, 13.05)]

# Horizontal sections of the front half: (y, [(x, z) from the midline out to the side], z of the back of the head).
# Only their shape counts: each is applied as a drop behind the traced midline at its own height.
SECTIONS = [
    (-3.2, [(0, 6.6), (1.4, 6.35), (2.4, 5.6), (3.0, 4.4), (3.4, 3.0), (3.5, 2.0)], -3.0),
    (-1.0, [(0, 7.2), (1.4, 6.95), (2.4, 6.2), (3.0, 5.0), (3.4, 3.5), (3.55, 2.0)], -3.1),
    (-0.5, [(0, 10.0), (1.2, 9.6), (2.2, 8.7), (2.9, 7.4), (3.4, 5.8), (3.75, 4.0), (3.9, 2.0)], -3.2),
    (0.4, [(0, 11.2), (0.8, 11.05), (1.5, 10.6), (2.2, 9.8), (2.9, 8.6), (3.6, 6.8), (4.1, 4.6), (4.35, 2.0)], -3.5),
    (1.4, [(0, 11.45), (0.8, 11.35), (1.5, 11.0), (2.2, 10.3), (3.0, 9.2), (3.8, 7.6), (4.4, 5.2), (4.75, 2.0)], -3.6),
    (2.3, [(0, 11.7), (0.8, 11.6), (1.6, 11.2), (2.4, 10.5), (3.2, 9.4), (4.0, 7.9), (4.6, 5.6), (4.95, 2.0)], -3.7),
    (3.4, [(0, 12.3), (0.8, 12.18), (1.5, 11.8), (2.2, 11.15), (3.0, 10.2), (3.8, 9.2), (4.4, 7.8), (5.0, 5.6), (5.25, 2.0)],
     -3.8),
    (4.4, [(0, 12.7), (0.8, 12.58), (1.5, 12.2), (2.2, 11.55), (3.0, 10.65), (3.8, 9.75), (4.8, 8.1), (5.3, 6.0), (5.55, 2.0)],
     -3.9),
    (4.7, [(0, 12.8), (0.8, 12.68), (1.5, 12.3), (2.2, 11.65), (3.0, 10.8), (3.8, 10.0), (4.7, 8.8), (5.3, 6.7), (5.65, 2.0)],
     -4.0),
    (5.3, [(0, 12.95), (0.8, 12.83), (1.5, 12.45), (2.2, 11.85), (3.0, 11.05), (3.8, 10.25), (4.8, 8.95), (5.5, 6.7),
           (5.9, 2.0)], -4.1),
    (5.8, [(0, 13.0), (0.5, 12.95), (1.0, 12.75), (1.5, 12.35), (1.85, 11.7), (2.2, 11.1), (2.8, 10.85), (3.8, 10.25),
           (4.9, 9.0), (5.7, 6.9), (6.2, 4.0), (6.35, 2.0)], -4.2),
    (6.3, [(0, 14.84), (0.6, 14.6), (1.1, 14.05), (1.45, 13.4), (1.7, 12.6), (1.85, 11.9), (2.0, 11.3), (2.4, 11.0),
           (3.2, 10.75), (4.2, 10.2), (5.2, 8.9), (6.0, 6.8), (6.4, 4.0), (6.45, 2.0)], -4.3),
    (7.3, [(0, 15.24), (0.7, 15.0), (1.2, 14.5), (1.5, 13.8), (1.75, 12.9), (1.9, 12.1), (2.05, 11.35), (2.4, 11.0),
           (3.3, 10.7), (4.3, 10.2), (5.3, 8.9), (6.1, 6.8), (6.5, 4.0), (6.6, 2.0)], -4.4),
    (8.2, [(0, 15.11), (0.65, 14.95), (1.1, 14.5), (1.35, 13.8), (1.55, 12.8), (1.8, 11.8), (2.2, 11.1), (3.0, 10.75),
           (4.0, 10.4), (5.0, 9.55), (5.8, 8.2), (6.4, 5.9), (6.7, 3.5), (6.75, 2.0)], -4.5),
    (9.0, [(0, 14.95), (0.65, 14.82), (1.08, 14.4), (1.32, 13.6), (1.55, 12.6), (1.85, 11.5), (2.3, 10.9), (3.2, 10.6),
           (4.2, 10.35), (5.1, 9.7), (5.9, 8.3), (6.5, 6.0), (6.75, 3.5), (6.8, 2.0)], -4.6),
    (10.3, [(0, 14.6), (0.55, 14.48), (0.95, 14.1), (1.25, 13.2), (1.5, 12.2), (1.8, 11.1), (2.3, 10.45), (3.2, 10.2),
            (4.2, 10.05), (5.1, 9.6), (5.9, 8.5), (6.5, 6.3), (6.75, 3.5), (6.8, 2.0)], -4.8),
    (11.5, [(0, 14.3), (0.5, 14.18), (0.9, 13.75), (1.2, 12.9), (1.45, 11.9), (1.7, 10.9), (1.9, 10.45), (2.6, 10.2),
            (3.4, 10.2), (4.2, 9.95), (5.0, 9.3), (5.6, 8.5), (6.2, 7.0), (6.55, 4.5), (6.7, 2.0)], -5.0),
    (12.3, [(0, 14.1), (0.5, 13.98), (0.9, 13.55), (1.25, 12.75), (1.6, 11.8), (2.1, 11.1), (2.9, 10.8), (3.7, 10.7),
            (4.5, 10.35), (5.2, 9.7), (5.9, 8.5), (6.4, 6.6), (6.7, 4.0), (6.8, 2.0)], -5.1),
    (13.1, [(0, 13.8), (0.6, 13.65), (1.2, 13.25), (1.9, 12.6), (2.7, 12.05), (3.5, 11.7), (4.3, 11.2), (5.1, 10.35),
            (5.8, 9.1), (6.4, 7.1), (6.8, 4.5), (6.9, 2.0)], -5.3),
    (14.3, [(0, 13.45), (1, 13.3), (2, 12.9), (3, 12.35), (4, 11.6), (5, 10.5), (5.8, 9.0), (6.5, 7.0), (6.9, 4.5),
            (7.0, 2.0)], -5.5),
    (15.8, [(0, 12.7), (1, 12.55), (2, 12.2), (3, 11.6), (4, 10.8), (5, 9.7), (5.9, 8.2), (6.6, 6.2), (7.0, 4.0),
            (7.1, 2.0)], -5.7),
    (17.0, [(0, 11.3), (1, 11.15), (2, 10.8), (3, 10.25), (4, 9.5), (5, 8.45), (6, 7.0), (6.7, 5.1), (7.1, 3.0),
            (7.2, 1.5)], -5.8),
    (18.5, [(0, 10.5), (2, 10.0), (4, 8.8), (5.5, 7.1), (6.6, 4.8), (7.2, 1.5)], -5.9),
    (20.5, [(0, 9.4), (2, 8.9), (4, 7.7), (5.4, 5.9), (6.3, 3.8), (6.8, 0.8)], -5.6),
    (22.0, [(0, 7.6), (2, 7.1), (3.6, 5.9), (4.8, 4.2), (5.5, 2.3), (5.8, -0.2)], -4.9),
    (23.2, [(0, 5.4), (1.8, 4.9), (3.0, 3.8), (3.8, 2.2), (4.2, 0.4), (4.3, -1.2)], -3.9),
    (24.0, [(0, 3.0), (1.2, 2.6), (2.0, 1.7), (2.5, 0.4), (2.7, -1.0)], -2.6),
    (24.4, [(0, 1.0), (0.5, 0.9), (0.8, 0.4), (0.9, -0.2)], -1.2),
]

# ---------------------------------------------------------------- maths


def pchip(xk, yk, xq):
    """Monotone cubic interpolation (Fritsch-Carlson): no overshoot between the samples."""
    xk = np.asarray(xk, float)
    yk = np.asarray(yk, float)
    xq = np.clip(np.asarray(xq, float), xk[0], xk[-1])
    h = np.diff(xk)
    d = np.diff(yk) / h
    m = np.zeros_like(yk)
    m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(xk) - 1):
        if d[i - 1] * d[i] > 0:
            w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]
            m[i] = (w1 + w2) / (w1 / d[i - 1] + w2 / d[i])
    i = np.clip(np.searchsorted(xk, xq) - 1, 0, len(xk) - 2)
    t = (xq - xk[i]) / h[i]
    t2, t3 = t * t, t * t * t
    return ((2 * t3 - 3 * t2 + 1) * yk[i] + (t3 - 2 * t2 + t) * h[i] * m[i] + (-2 * t3 + 3 * t2) * yk[i + 1]
            + (t3 - t2) * h[i] * m[i + 1])


def pchip_sym(xk, yk, xq):
    """pchip of a half-profile mirrored about x = 0, so it meets its mirror image without a crease."""
    xk, yk = np.asarray(xk, float), np.asarray(yk, float)
    return pchip(np.concatenate([-xk[:0:-1], xk]), np.concatenate([yk[:0:-1], yk]), xq)


def smoothstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def gauss(d, s):
    return np.exp(-0.5 * (np.asarray(d, float) / s) ** 2)


def catmull(points, n):
    """n samples of a centripetal-free (uniform) Catmull-Rom spline through the points, end tangents mirrored."""
    p = np.asarray(points, float)
    p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    seg = len(p) - 3
    t = np.linspace(0, seg, n)
    i = np.minimum(t.astype(int), seg - 1)
    u = (t - i)[:, None]
    p0, p1, p2, p3 = p[i], p[i + 1], p[i + 2], p[i + 3]
    return 0.5 * (2 * p1 + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (-p0 + 3 * p1 - 3 * p2 + p3) * u ** 3)


def grid_normals(P, wrap_cols=False):
    """Normals of a (rows, cols, 3) grid of points, outward for a ring ordered front -> his left -> back."""
    dr = np.gradient(P, axis=0)
    if wrap_cols:
        dc = (np.roll(P, -1, axis=1) - np.roll(P, 1, axis=1)) * 0.5
    else:
        dc = np.gradient(P, axis=1)
    n = np.cross(dc, dr)
    return n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-9)


# ---------------------------------------------------------------- the head's skin

NF, NB = 76, 40          # columns over the front quarter (midline to the side) and the back quarter (side to the back)
DS = 0.07                # spacing of the rows along the midline, cm


def knee(u, w):
    """Column parameter u in [0, 1] to x: the inner face (x <= 4 cm, eyes, nose, mouth) at true widths on every row, the
    rest stretched to the row's half-width w."""
    c = np.minimum(4.0, 0.9 * w)
    return np.where(u <= 0.75, u / 0.75 * c, c + (u - 0.75) / 0.25 * (w - c))


def blur_rows(Z, Y, sigma):
    """Gaussian smoothing of each column of Z over the (uneven) row heights Y."""
    k = np.exp(-0.5 * ((Y[:, None] - Y[None, :]) / sigma) ** 2)
    return (k @ Z) / k.sum(axis=1, keepdims=True)


def zmid(y):
    my, mz = zip(*MIDLINE)
    return pchip(my, mz, y)


def zbase(y):
    """The midline without the lips."""
    y = np.asarray(y, float)
    my, mz = zip(*MUZZLE)
    inner = (y > MUZZLE[0][0]) & (y < MUZZLE[-1][0])
    return np.where(inner, pchip(my, mz, y), zmid(y))


def lip_thickness(y):
    """How far the lips stand out of the muzzle at the midline (negative in the fold above the chin)."""
    return np.where((np.asarray(y) > MUZZLE[0][0]) & (np.asarray(y) < MUZZLE[-1][0]), zmid(y) - zbase(y), 0.0)


def head_rows():
    """The skin as rows of rings (rows, ring, 3), the rows spaced evenly along the midline profile."""
    yy = np.linspace(MIDLINE[0][0], MIDLINE[-1][0], 20000)
    zz = zmid(yy)
    s = np.concatenate([[0], np.cumsum(np.hypot(np.diff(yy), np.diff(zz)))])
    Y = np.interp(np.arange(0, s[-1], DS), s, yy)
    Y = np.append(Y, MIDLINE[-1][0])
    sy = [y for y, _, _ in SECTIONS]
    W = blur_rows(pchip(sy, [pts[-1][0] for _, pts, _ in SECTIONS], Y)[:, None], Y, 0.6)[:, 0]
    ZB = blur_rows(pchip(sy, [zb for _, _, zb in SECTIONS], Y)[:, None], Y, 0.6)[:, 0]
    u = np.linspace(0, 1, NF)
    zk = np.array([pchip_sym([p[0] for p in pts], [p[1] for p in pts], knee(u, pts[-1][0])) for _, pts, _ in SECTIONS])
    Zs = np.stack([pchip(sy, zk[:, j], Y) for j in range(NF)], axis=1)            # (rows, NF)
    X = knee(u[None, :], W[:, None])
    # the hand-set sections don't quite agree with each other on the cheeks: smooth them up and down there, leaving the
    # midline's nose and lips as set
    fix = zbase(Y) - Zs[:, 0]
    Zs = Zs * (1 - smoothstep(1.4, 3.2, X)) + blur_rows(Zs, Y, 0.7) * smoothstep(1.4, 3.2, X)
    # the traced midline's own detail between the sections, fading out within a cm of the midline
    Zf = Zs + fix[:, None] * np.exp(-(X / 0.8) ** 2)
    front = np.stack([X, np.repeat(Y[:, None], NF, 1), Zf], axis=-1)
    zs = Zf[:, -1]
    t = np.linspace(0, math.pi / 2, NB)[1:]
    n = 2.4
    bx = W[:, None] * np.cos(t)[None, :] ** (2 / n)
    bz = zs[:, None] - (zs - ZB)[:, None] * np.sin(t)[None, :] ** (2 / n)
    back = np.stack([bx, np.repeat(Y[:, None], NB - 1, 1), bz], axis=-1)
    half = np.concatenate([front, back], axis=1)                                     # midline front ... midline back
    other = half[:, -2:0:-1].copy()
    other[..., 0] *= -1
    return Y, half, np.concatenate([half, other], axis=1)


class Skin:
    """Samples the (featureless) skin by height and by signed arc length from the front midline (+ toward his left)."""

    def __init__(self, Y, half):
        self.Y, self.H = Y, half
        self.N = grid_normals(half)
        seg = np.linalg.norm(np.diff(half, axis=1), axis=-1)
        self.A = np.concatenate([np.zeros((len(Y), 1)), np.cumsum(seg, axis=1)], axis=1)

    def length(self, y):
        """Half the ring's length at height y."""
        return np.interp(y, self.Y, self.A[:, -1])

    def at(self, y, a):
        """Point and normal at height y (scalar) for signed arc lengths a (array)."""
        a = np.asarray(a, float)
        i = int(np.clip(np.searchsorted(self.Y, y) - 1, 0, len(self.Y) - 2))
        f = (y - self.Y[i]) / (self.Y[i + 1] - self.Y[i])
        out, nrm = 0, 0
        for r, w in ((i, 1 - f), (i + 1, f)):
            p = np.stack([np.interp(np.abs(a), self.A[r], self.H[r, :, k]) for k in range(3)], axis=-1)
            n = np.stack([np.interp(np.abs(a), self.A[r], self.N[r, :, k]) for k in range(3)], axis=-1)
            out, nrm = out + w * p, nrm + w * n
        sign = np.where(a < 0, -1.0, 1.0)
        out[..., 0] *= sign
        nrm[..., 0] *= sign
        return out, nrm / np.maximum(np.linalg.norm(nrm, axis=-1, keepdims=True), 1e-9)

    def arc_of(self, y, z, side=1):
        """The arc length at height y where the skin's +x half reaches depth z (the first crossing from the front)."""
        i = int(np.clip(np.searchsorted(self.Y, y), 0, len(self.Y) - 1))
        zr = self.H[i, :, 2]
        k = int(np.argmax(zr <= z)) if np.any(zr <= z) else len(zr) - 1
        if k == 0:
            return 0.0
        f = (zr[k - 1] - z) / max(zr[k - 1] - zr[k], 1e-9)
        return side * (self.A[i, k - 1] + f * (self.A[i, k] - self.A[i, k - 1]))


def face_features(P, N):
    """Displacement (cm, along the normal) of the eyes, nose, mouth and their creases."""
    x, y, z = P[:, 0], P[:, 1], P[:, 2]
    ax = np.abs(x)
    front = smoothstep(0.1, 0.45, N[:, 2]) * smoothstep(7.5, 9.0, z)
    d = np.zeros(len(P))
    # eyes (centres at x = 3.44, 3.2 cm long): the ball under the lids, the almond opening between a heavy upper lid and a
    # straighter lower one, the lid's crease below the brow
    EX, EY, EL = 3.44, 11.47, 1.6
    a = (ax - EX) / EL
    inside = np.clip(1 - a * a, 0, 1)
    yu = EY + 0.06 + 0.5 * inside ** 0.7 - 0.05 * a
    yl = EY - 0.04 - 0.34 * inside ** 1.1
    eye = smoothstep(1.15, 0.85, np.abs(a))
    ball = np.clip(1 - a * a - ((y - EY) / 1.05) ** 2, 0, 1) ** 0.6
    opening = smoothstep(-0.04, 0.04, yu - y) * smoothstep(-0.04, 0.04, y - yl) * smoothstep(1.0, 0.9, np.abs(a))
    d += 0.3 * ball
    d += -0.5 * opening + 0.08 * opening * np.clip(1 - a * a - ((y - EY) / 0.45) ** 2, 0, 1)
    d += 0.07 * gauss(y - yu, 0.05) * eye
    d += 0.06 * smoothstep(-0.02, 0.06, y - yu) * smoothstep(0.45, 0.25, y - yu) * eye
    d += -0.09 * gauss(y - (yu + 0.58 + 0.06 * inside), 0.08) * smoothstep(1.3, 0.9, np.abs(a))
    d += 0.05 * gauss(y - yl, 0.05) * eye
    d += -0.07 * gauss(y - (yl - 0.5), 0.2) * eye
    d += -0.12 * gauss(np.hypot(ax - (EX - EL), y - EY), 0.13)
    # the brow: the forehead's plane breaks over the socket along an arc from the nose to the temple
    bx = np.clip((ax - 1.1) / 4.6, 0, 1)
    yb = 12.55 + 0.45 * np.sin(bx * math.pi) ** 0.8 - 0.35 * bx
    brow = smoothstep(0.95, 1.2, ax) * smoothstep(5.9, 5.4, ax)
    d += (0.1 * smoothstep(-0.25, 0.05, y - yb) * smoothstep(0.7, 0.2, y - yb) - 0.12 * smoothstep(0.0, -0.45, y - yb)
          * smoothstep(-1.0, -0.6, y - yb)) * brow
    d *= smoothstep(8.5, 9.6, z)
    # nose: the nostrils under the tip, the crease round each wing
    under = smoothstep(-0.25, -0.55, N[:, 1])
    c, s = math.cos(0.55), math.sin(0.55)
    u1 = ((ax - 0.72) * c + (z - 13.8) * s) / 0.4
    u2 = (-(ax - 0.72) * s + (z - 13.8) * c) / 0.2
    d += -0.32 * np.clip(1 - u1 * u1 - u2 * u2, 0, 1) ** 0.6 * under * smoothstep(5.7, 6.0, y) * smoothstep(6.9, 6.5, y)
    r = np.hypot(ax - 1.2, y - 6.8)
    ang = np.arctan2(y - 6.8, ax - 1.2)
    wing = smoothstep(-2.0, -1.6, ang) * smoothstep(1.7, 1.2, ang)
    d += -0.16 * gauss(r - 0.6, 0.08) * wing * smoothstep(10.0, 11.0, z) * smoothstep(14.0, 13.2, z)
    d += 0.08 * np.clip(1 - r / 0.55, 0, 1) * smoothstep(11.0, 12.0, z)
    # mouth (4.2 cm wide): the parted lips, the line of the upper lip with its bow, the philtrum, the corners, the folds
    # from the nose
    MW = 2.1
    q = np.clip(ax / MW, 0, 1.2)
    lt = lip_thickness(y)
    ym = 4.43 - 0.06 * q ** 2
    yv = 5.0 - 0.16 * q ** 1.5 + 0.07 * gauss(ax - 0.36, 0.16) - 0.05 * gauss(ax, 0.1)
    ylb = 3.25 + 0.15 * q ** 2
    # the red of the lips keeps its full thickness nearly to the corners; the skin round them falls away softly
    up_v = smoothstep(ym - 0.03, ym + 0.03, y) * smoothstep(yv + 0.05, yv - 0.02, y)
    lo_v = smoothstep(ylb - 0.05, ylb + 0.03, y) * smoothstep(ym + 0.03, ym - 0.03, y)
    v_up = np.sqrt(np.clip(1 - (ax / 2.15) ** 2, 0, 1))
    v_lo = np.sqrt(np.clip(1 - (ax / 1.95) ** 2, 0, 1))
    skin_up, skin_lo = np.exp(-(ax / 1.6) ** 2), np.exp(-(ax / 1.4) ** 2)
    shape = np.where(y > 4.43, skin_up * (1 - up_v) + v_up * up_v, skin_lo * (1 - lo_v) + v_lo * lo_v)
    shape = np.where(lt < 0, 0.7 * np.exp(-(ax / 1.35) ** 2), shape)
    d += lt * shape * smoothstep(9.0, 10.5, z)
    d += (0.14 * up_v * v_up + 0.16 * lo_v * v_lo) * smoothstep(9.0, 10.5, z)    # the red of the lips, a step proud
    lips = smoothstep(1.08, 0.85, q) * smoothstep(9.5, 10.5, z)
    full = np.clip(1 - q * q, 0, 1) ** 0.5
    d += -0.42 * gauss(y - ym, 0.04 + 0.05 * np.clip(1 - q ** 2, 0, 1) ** 1.5) * lips
    d += 0.07 * gauss(y - yv, 0.045) * lips
    d += 0.06 * smoothstep(ym + 0.02, ym + 0.14, y) * smoothstep(yv + 0.02, yv - 0.1, y) * lips * full
    d += 0.09 * smoothstep(ylb - 0.05, ylb + 0.2, y) * smoothstep(ym - 0.02, ym - 0.18, y) * lips * full
    d += -0.12 * gauss(y - ylb + 0.06, 0.08) * lips
    phil = smoothstep(yv - 0.05, yv + 0.1, y) * smoothstep(5.85, 5.6, y)
    d += (0.06 * gauss(ax - 0.36, 0.1) - 0.04 * gauss(ax, 0.12)) * phil
    d += -0.14 * gauss(np.hypot(ax - (MW + 0.05), y - 4.42), 0.12) * smoothstep(9.0, 10.0, z)
    t = np.clip(((ax - 1.95) * 0.95 + (y - 6.0) * -2.1) / (0.95 ** 2 + 2.1 ** 2), 0, 1)
    fold = np.hypot(ax - (1.95 + 0.95 * t), y - (6.0 - 2.1 * t))
    d += -0.1 * gauss(fold, 0.14) * smoothstep(9.0, 10.0, z) * smoothstep(1.0, 0.6, t)
    # chin pad
    d += 0.08 * np.clip(1 - (x / 1.5) ** 2 - ((y - 1.5) / 1.0) ** 2, 0, 1)
    return d * front + d * (1 - front) * under


def ring_mesh(name, R, close_top=True, close_bottom=True):
    """A mesh from rings (rows, ring, 3) in model space, with fans or fills closing the ends."""
    rows, ring = R.shape[:2]
    verts = R.reshape(-1, 3)
    faces = []
    for r in range(rows - 1):
        a, b = r * ring, (r + 1) * ring
        for c in range(ring):
            c2 = (c + 1) % ring
            faces.append((a + c, a + c2, b + c2, b + c))
    verts = list(map(tuple, verts))
    if close_top:
        top = len(verts)
        verts.append(tuple(R[-1].mean(axis=0) + np.array([0, 0.1, 0])))
        b = (rows - 1) * ring
        faces += [(b + c, b + (c + 1) % ring, top) for c in range(ring)]
    if close_bottom:
        faces.append(tuple(range(ring - 1, -1, -1)))
    return make_mesh(name, verts, faces)


def to_blender(v):
    v = np.asarray(v, float)
    return np.stack([v[..., 0], -v[..., 2], v[..., 1]], axis=-1)


def make_mesh(name, verts, faces):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in to_blender(verts)], [], faces)
    me.validate()
    ob = bpy.data.objects.new(name, me)
    collection().objects.link(ob)
    return ob


def collection():
    col = bpy.data.collections.get(COLLECTION)
    if col is None:
        col = bpy.data.collections.new(COLLECTION)
        bpy.context.scene.collection.children.link(col)
    return col


def clear():
    col = collection()
    for ob in list(col.objects):
        me = ob.data
        bpy.data.objects.remove(ob)
        if me is not None and me.users == 0:
            bpy.data.meshes.remove(me)


def grid_mesh(name, G, wrap=False, cap0=False, cap1=False, flip=False):
    """A mesh from a (rows, cols, 3) grid in model space; wrap closes the columns, cap0/cap1 fan-close the first/last row."""
    rows, cols = G.shape[:2]
    idx = np.arange(rows * cols).reshape(rows, cols)
    cc = cols if wrap else cols - 1
    a, b = idx[:-1, :cc], idx[1:, :cc]
    a2, b2 = np.roll(idx[:-1], -1, axis=1)[:, :cc], np.roll(idx[1:], -1, axis=1)[:, :cc]
    faces = np.stack([a, a2, b2, b], axis=-1).reshape(-1, 4).tolist()
    verts = G.reshape(-1, 3)
    extra = []
    for cap, r, sign in ((cap0, 0, -1), (cap1, rows - 1, 1)):
        if cap:
            k = len(verts) + len(extra)
            extra.append(G[r].mean(axis=0))
            ring = idx[r]
            faces += [((ring[c], ring[(c + 1) % cols], k) if sign > 0 else (ring[(c + 1) % cols], ring[c], k))
                      for c in range(cc)]
    if extra:
        verts = np.vstack([verts, extra])
    if flip:
        faces = [f[::-1] for f in faces]
    return make_mesh(name, verts, faces)


def ellipsoid(name, c, ax, ay, az, nu=24, nv=14):
    """An ellipsoid with semi-axis vectors ax, ay (the poles), az, in model space."""
    u = np.linspace(0, 2 * math.pi, nu, endpoint=False)
    v = np.linspace(0.04, math.pi - 0.04, nv)
    cu, su, cv, sv = np.cos(u)[None, :, None], np.sin(u)[None, :, None], np.cos(v)[:, None, None], np.sin(v)[:, None, None]
    G = np.asarray(c) + np.asarray(ay) * -cv + (np.asarray(ax) * cu + np.asarray(az) * su) * sv
    return grid_mesh(name, G, wrap=True, cap0=True, cap1=True)


def frame(n, up=(0, 1, 0)):
    """Two unit vectors across a normal n: one sideways, one toward 'up'."""
    n = np.asarray(n, float) / np.linalg.norm(n)
    q = np.asarray(up, float) - np.dot(up, n) * n
    q /= np.linalg.norm(q)
    return np.cross(q, n), q


def skin():
    """The skin, its features displaced along the normals, the hair above the band grooved; returns the object and the
    featureless sampler."""
    Y, half, R = head_rows()
    N = grid_normals(R, wrap_cols=True)
    flat = R.reshape(-1, 3)
    d = face_features(flat, N.reshape(-1, 3))
    # the hair above the band in fine grooves running up to the crest
    seg = np.linalg.norm(np.diff(R, axis=1), axis=-1)
    arc = np.concatenate([np.zeros((len(Y), 1)), np.cumsum(seg, axis=1)], axis=1).reshape(-1)
    y = flat[:, 1]
    d += -0.07 * (0.5 + 0.5 * np.cos(2 * math.pi * arc / 0.42)) * smoothstep(18.5, 19.0, y)
    R2 = (flat + N.reshape(-1, 3) * d[:, None]).reshape(R.shape)
    ob = ring_mesh("Head_Skin", R2)
    return ob, Skin(Y, half)


# ---------------------------------------------------------------- the ears and their spools


def ear(sk, side):
    """A long ear with its rim, the bowl and the stretched lobe, set on the side of the head, and its spool."""
    yc, zc = 9.2, -0.35
    a = sk.arc_of(yc, zc) * side
    base, n = sk.at(yc, np.array([a]))
    base, n = base[0], n[0]
    n = n + np.array([0, 0, 0.3])
    n /= np.linalg.norm(n)
    P, Q = frame(n)
    if np.dot(P, (0, 0, -1)) < 0:           # P across the ear, toward the back of the head
        P = -P
    C = base - n * 0.3
    rho = 1 - (1 - np.linspace(0, 1, 30)) ** 1.6
    th = np.linspace(0, 2 * math.pi, 96, endpoint=False)
    R_, T_ = np.meshgrid(rho, th, indexing="ij")
    qq = 4.3 * np.sin(T_)
    q = qq * R_
    wf = 0.65 + 0.35 * smoothstep(-4.3, -0.5, qq)
    p = np.cos(T_) * np.where(np.cos(T_) >= 0, 1.3, 0.9) * wf * R_
    upper = smoothstep(-2.6, -1.8, qq)
    h = 0.78 * smoothstep(1.0, 0.86, R_)
    h += 0.22 * gauss(R_ - 0.9, 0.05) * upper
    h += -0.26 * gauss(R_ - 0.75, 0.06) * smoothstep(-1.5, -0.8, qq) * smoothstep(-0.6, -0.2, np.cos(T_) + 0.3)
    h += 0.1 * gauss(R_ - 0.58, 0.07) * smoothstep(-1.2, -0.6, qq) * smoothstep(3.2, 2.6, qq)
    h += -0.5 * np.clip(1 - ((p + 0.05) / 0.75) ** 2 - ((q + 0.6) / 1.5) ** 2, 0, 1) ** 0.7
    h += 0.2 * np.clip(1 - np.hypot(p + 0.8, q + 0.9) / 0.38, 0, 1)
    G = C + p[..., None] * P + q[..., None] * Q + h[..., None] * n
    tag = "L" if side > 0 else "R"
    orient = np.dot(np.cross(P, Q), n) > 0
    obs = [grid_mesh("Ear_" + tag, G, flip=orient)]
    # the spool in the lobe: a flared disc with a bead at its centre
    sc = C + 0.05 * P - 3.0 * Q + 0.72 * n
    r = np.linspace(0, 1, 12)
    t = np.linspace(0, 2 * math.pi, 40, endpoint=False)
    Rr, Tt = np.meshgrid(r, t, indexing="ij")
    hh = 0.32 * smoothstep(1.0, 0.82, Rr) + 0.22 * np.clip(1 - Rr / 0.4, 0, 1) ** 0.5 - 0.06 * gauss(Rr - 0.6, 0.08)
    rad = 0.75 * Rr
    D = sc + (rad * np.cos(Tt))[..., None] * P + (rad * np.sin(Tt))[..., None] * Q + (hh - 0.3)[..., None] * n
    obs.append(grid_mesh("Spool_" + tag, D, flip=orient))
    return obs


# ---------------------------------------------------------------- the band, its rosettes, the hair


def band(sk, y0=17.35, y1=18.4, t=0.38):
    """The headband: a flat band all round the head, its edges rounded."""
    f = np.linspace(-1, 1, 400, endpoint=False)
    prof = [(0, -0.2), (0, 0.3), (0.05, 0.42), (0.14, t), (y1 - y0 - 0.14, t), (y1 - y0 - 0.05, 0.42), (y1 - y0, 0.3),
            (y1 - y0, -0.2)]
    rows = []
    for dy, dt in prof:
        pos, n = sk.at(y0 + dy, f * sk.length(y0 + dy))
        rows.append(pos + n * dt)
    return grid_mesh("Band", np.stack(rows), wrap=True)


def rosette(name, c, n, r=1.0):
    """A flower of six rounded petals round a bead, facing along n."""
    n = np.asarray(n, float) / np.linalg.norm(n)
    P, Q = frame(n)
    obs = [ellipsoid(name + "_Bead", c + n * 0.35 * r, P * 0.42 * r, n * 0.36 * r, Q * 0.42 * r)]
    for k in range(6):
        ang = k * math.pi / 3 + 0.3
        d = P * math.cos(ang) + Q * math.sin(ang)
        side = np.cross(n, d)
        obs.append(ellipsoid(f"{name}_Petal{k}", c + d * 0.62 * r + n * 0.12 * r, d * 0.48 * r, n * 0.3 * r, side * 0.36 * r,
                             nu=16, nv=10))
    return obs


def relief(name, sk, z_front, z_back, y_top, bottoms, thick, period=0.4, groove=0.09, side=1, res=0.06, round_top=False):
    """Hair laid on the head between two depths, from y_top down to stepped ends: bottoms is [(t0, t1, y_end)] across the
    panel (t from its front edge, 0, to its back, 1). Vertical grooves; the panel's edges drop into the skin."""
    y_min = min(b[2] for b in bottoms) - 0.2
    ys = np.arange(y_min, y_top, res)
    nt = max(8, int(abs(sk.arc_of(y_top, z_back) - sk.arc_of(y_top, z_front)) / res))
    tt = np.linspace(-0.03, 1.03, nt)
    rows, masks = [], []
    for y in ys:
        a0, a1 = sk.arc_of(y, z_front), sk.arc_of(y, z_back)
        a = (a0 + (a1 - a0) * np.clip(tt, 0, 1)) * side
        pos, n = sk.at(y, a)
        yend = np.full_like(tt, 99.0)
        hh = np.zeros_like(tt)
        for t0, t1, ye in bottoms:
            yend = np.where((tt >= t0) & (tt < t1), ye, yend)
            hh += -0.12 * (gauss(tt - t0, 0.006) + gauss(tt - t1, 0.006))   # the cuts between locks
        g = -groove * (0.5 + 0.5 * np.cos(2 * math.pi * tt * abs(a1 - a0) / period))
        m = smoothstep(yend - 0.02, yend + 0.12, y) * smoothstep(-0.03, 0.01, tt) * smoothstep(1.03, 0.99, tt)
        if round_top:
            m = m * smoothstep(y_top + 0.02, y_top - 0.35, y)
        h = (thick + g + hh) * m - 0.15 * (1 - m)
        rows.append(pos + n * h[:, None])
        masks.append(m)
    ob = grid_mesh(name, np.stack(rows), flip=side < 0)
    if TRIM_SUNKEN:
        # Faces whose four corners are all under the skin go; the panel's edge then stays at the skin's surface.
        M = np.stack(masks)
        visible = np.maximum.reduce([M[:-1, :-1], M[1:, :-1], M[:-1, 1:], M[1:, 1:]]).ravel() > 0.02
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if not visible[f.index]], context="FACES")
        bm.to_mesh(ob.data)
        bm.free()
    return ob


def hair(sk):
    obs = []
    for side, tag in ((1, "L"), (-1, "R")):
        # over the temple: three short locks cut in steps, then the long lock in front of the ear
        obs.append(relief("Fringe_" + tag, sk, 8.8, 1.2, 17.5, [(0, 0.18, 15.9), (0.18, 0.5, 15.25), (0.5, 1.0, 9.8)], 0.55,
                          period=0.45, side=side))
        # above the ear, and down behind it
        obs.append(relief("SideHair_" + tag, sk, 1.2, -3.2, 17.5, [(0, 0.55, 13.6), (0.55, 0.85, 5.6), (0.85, 1.0, 12.8)],
                          0.45, period=0.45, side=side))
        # above the band: a crown of thick locks round the head
        obs.append(relief("Crown_" + tag, sk, 20.0, -4.5, 20.9, [(0, 1.0, 18.3)], 0.55, period=0.55, groove=0.14, side=side,
                          round_top=True))
        obs.append(relief("BackHair_" + tag, sk, -3.2, -5.6, 17.45, [(0, 1.0, 11.0)], 0.38, side=side))
    return obs


# ---------------------------------------------------------------- the crest: the hair bound at the top, falling forward


LEAVES = [  # (z, y) along the strand (traced from the side photograph), x, half-width, half-thickness
    ([(3.38, 23.59), (5.0, 26.03), (7.16, 27.38), (10.41, 28.05), (13.38, 27.92), (15.54, 27.11)], -1.2, 1.05, 0.78),
    ([(2.84, 24.68), (3.92, 27.92), (6.08, 30.08), (9.32, 31.16), (12.57, 31.16), (15.27, 30.22)], -0.2, 1.45, 0.8),
    ([(2.03, 25.76), (2.3, 29.81), (4.19, 32.24), (7.16, 33.32), (10.41, 33.46), (13.65, 33.19)], 0.6, 0.75, 0.65),
    ([(2.57, 26.03), (3.92, 29.81), (5.81, 32.51), (6.89, 34.14), (7.3, 34.95)], 1.1, 0.65, 0.6),
    ([(1.22, 26.03), (1.49, 29.81), (2.03, 32.51), (2.57, 34.68), (2.97, 35.35)], 1.6, 0.7, 0.6),
]


def tube(name, C, B, w, t, n_round=56, ew_exp=3.0, grooves=0, groove=0.16, cap0=True, cap1=True):
    """A swept section along the points C: half-width w along the in-plane normal, half-thickness t along B (both per
    point), superelliptic, with grooves along its broad faces."""
    T = np.gradient(C, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    B = B - np.sum(B * T, axis=1, keepdims=True) * T
    B /= np.linalg.norm(B, axis=1, keepdims=True)
    Nn = np.cross(T, B)
    ph = np.linspace(0, 2 * math.pi, n_round, endpoint=False)
    cw, sw = np.cos(ph), np.sin(ph)
    ew = np.sign(cw) * np.abs(cw) ** (2 / ew_exp)
    et = np.sign(sw) * np.abs(sw) ** (2 / ew_exp)
    gro = 1 - groove * (0.5 + 0.5 * np.cos(2 * math.pi * grooves * (ew + 1) / 2)) * np.abs(et) ** 2 if grooves else 1
    G = (C[:, None, :] + Nn[:, None, :] * (w[:, None] * ew[None, :])[..., None]
         + B[:, None, :] * (t[:, None] * et[None, :] * gro)[..., None])
    return grid_mesh(name, G, wrap=True, cap0=cap0, cap1=cap1, flip=True)


def leaf(name, pts, x0, w0, t0):
    """A broad grooved lock swept along a curve in the head's mid plane, narrow seen from the front."""
    pts = [(pts[0][0] - 0.4, pts[0][1] - 2.6)] + list(pts)    # rooted in the cap
    C = catmull([(x0, y, z) for z, y in pts], 120)
    s = np.linspace(0, 1, len(C))
    tip = np.where(s > 0.78, np.sqrt(np.clip(1 - ((s - 0.78) / 0.22) ** 2, 0, 1)), 1.0)
    w = w0 * (0.9 + 0.1 * s) * np.maximum(tip, 0.02)
    t = t0 * (1 - 0.35 * s) * np.maximum(tip, 0.1)
    return tube(name, C, np.tile([1.0, 0, 0], (len(C), 1)), w, t, grooves=max(3, int(round(w0 * 6))))


def creature(sk):
    """On his left at the top: the coiled body of a small creature ringing the base of the crest, its head at the back, the
    grooved tassel hanging below it, and the broken stub behind."""
    obs = []
    c = np.array([3.6, 24.9, 2.3])
    th = np.radians(np.linspace(-50, 140, 80))
    C = c + 2.5 * np.stack([np.zeros_like(th), np.sin(th), np.cos(th)], axis=1)
    k = np.clip(0.45 + np.linspace(0, 1, len(C)) * 1.0, 0, 1)
    obs.append(tube("Creature_Body", C, np.tile([1.0, 0, 0], (len(C), 1)), 0.7 * k, 0.42 * k, n_round=28, ew_exp=2.6,
                    cap1=False))
    T = C[-1] - C[-2]
    T /= np.linalg.norm(T)
    hd = C[-1] + T * 0.6
    up = np.array([0.0, 0.6, -0.8])
    side = np.cross(up, [1.0, 0, 0])
    obs.append(ellipsoid("Creature_Head", hd, np.array([0.85, 0, 0]), up * 1.5, side * 1.05))
    obs.append(ellipsoid("Creature_Snout", hd + up * 1.4 + side * 0.25, np.array([0.6, 0, 0]), up * 0.85, side * 0.55))
    obs.append(ellipsoid("Creature_Jaw", hd + up * 0.9 - side * 0.55, np.array([0.5, 0, 0]), up * 0.8, side * 0.3))
    obs.append(ellipsoid("Creature_Eye", hd + np.array([0.82, 0.3, -0.1]), np.array([0.16, 0, 0]), np.array([0, 0.24, 0]),
                         np.array([0, 0, 0.24]), nu=12, nv=8))
    obs.append(relief("Tassel", sk, 2.4, -0.4, 23.6, [(0, 0.5, 19.6), (0.5, 1.0, 19.2)], 0.65, period=0.36))
    a, b = np.array([1.5, 22.5, -3.5]), np.array([2.0, 28.5, -6.8])
    S = catmull([a, (a + b) / 2 + np.array([0, 0.3, -0.2]), b], 30)
    rs = np.full(len(S), 1.4)
    obs.append(tube("Stub", S, np.tile([1.0, 0, 0], (len(S), 1)), rs, rs, n_round=24, ew_exp=2.0))
    return obs


TARGET_TRIS = 75000
STUCCO, DUST = np.array([0.69, 0.63, 0.53]), np.array([0.3, 0.24, 0.17])


def joined(name="Pakal_Stucco_Head"):
    """Every part in one mesh, in metres (the parts are built in centimetres)."""
    verts, faces, off = [], [], 0
    for ob in list(collection().objects):
        me = ob.data
        co = np.empty(len(me.vertices) * 3)
        me.vertices.foreach_get("co", co)
        verts.append(co.reshape(-1, 3) * 0.01)
        lv = np.empty(len(me.loops), dtype=np.int64)
        me.loops.foreach_get("vertex_index", lv)
        tot = np.empty(len(me.polygons), dtype=np.int64)
        me.polygons.foreach_get("loop_total", tot)
        faces += [list(f) for f in np.split(lv + off, np.cumsum(tot)[:-1])]
        off += len(me.vertices)
    clear()
    me = bpy.data.meshes.new(name)
    me.from_pydata(np.vstack(verts).tolist(), [], faces)
    me.validate()
    ob = bpy.data.objects.new(name, me)
    collection().objects.link(ob)
    return ob


def decimate(ob, tris):
    """Collapses the mesh to about `tris` triangles."""
    me = ob.data
    tot = np.empty(len(me.polygons), dtype=np.int64)
    me.polygons.foreach_get("loop_total", tot)
    mod = ob.modifiers.new("Decimate", 'DECIMATE')
    mod.ratio = min(1.0, tris / float((tot - 2).sum()))
    mod.use_collapse_triangulate = True
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    out = bpy.data.meshes.new_from_object(ev)
    ob.modifiers.remove(mod)
    ob.data = out
    bpy.data.meshes.remove(me)
    out.name = ob.name
    out.polygons.foreach_set("use_smooth", np.ones(len(out.polygons), dtype=bool))
    return len(out.polygons)


def stucco_colour(ob):
    """Bakes ambient occlusion into a colour attribute, then turns it into old stucco: pale where it's open, dusty in the
    grooves and creases, with a faint mottling."""
    sc = bpy.context.scene
    me = ob.data
    attr = me.color_attributes.get("Color") or me.color_attributes.new("Color", 'FLOAT_COLOR', 'POINT')
    me.color_attributes.active_color = attr
    me.color_attributes.render_color_index = me.color_attributes.active_color_index
    engine = sc.render.engine
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 48
    sc.world.light_settings.distance = 0.03
    sc.render.bake.target = 'VERTEX_COLORS'
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
    sc.render.engine = engine
    col = np.empty(len(me.vertices) * 4, dtype=np.float32)
    attr.data.foreach_get("color", col)
    col = col.reshape(-1, 4)
    ao = np.clip(col[:, 0], 0, 1) ** 0.8
    co = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    mot = 0.93 + 0.07 * np.sin(co[:, 0] * 97 + 1) * np.sin(co[:, 2] * 113) * np.sin(co[:, 1] * 89 + 2)
    rgb = (DUST + (STUCCO - DUST) * ao[:, None]) * (mot * (0.6 + 0.4 * ao))[:, None]
    col[:, :3] = rgb
    col[:, 3] = 1
    attr.data.foreach_set("color", col.ravel())


def export(ob, path=GLB):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.gltf(filepath=os.path.abspath(path), export_format='GLB', use_selection=True, export_apply=True,
                              export_vertex_color='ACTIVE', export_normals=True, export_texcoords=False,
                              export_materials='NONE', export_yup=True, export_cameras=False, export_lights=False)
    return os.path.getsize(path)


def build(export_glb=False):
    """Builds the head; with export_glb, also joins, decimates, colours and writes it to ../assets/pakal_head.glb."""
    clear()
    head, sk = skin()
    ear(sk, 1)
    ear(sk, -1)
    band(sk)
    for name, y, z, side, size in (("Rosette_Front", 19.7, None, 1, 1.6), ("Rosette_L", 19.5, 5.0, 1, 1.35),
                                   ("Rosette_R", 19.5, 5.0, -1, 1.35), ("Rosette_Back", 18.9, -5.0, 1, 1.2)):
        a = 0.0 if z is None else sk.arc_of(y, z) * side
        pos, n = sk.at(y, np.array([a]))
        rosette(name, pos[0] + n[0] * 0.75, n[0], size)
    hair(sk)
    for i, (pts, x0, w0, t0) in enumerate(LEAVES):
        leaf(f"Leaf_{i}", pts, x0, w0, t0)
    creature(sk)
    for ob in collection().objects:
        ob.data.polygons.foreach_set("use_smooth", np.ones(len(ob.data.polygons), dtype=bool))
    out = {"objects": len(collection().objects), "verts": sum(len(o.data.vertices) for o in collection().objects)}
    if export_glb:
        ob = joined()
        out["tris"] = decimate(ob, TARGET_TRIS)
        stucco_colour(ob)
        out["glb_bytes"] = export(ob)
    return out
