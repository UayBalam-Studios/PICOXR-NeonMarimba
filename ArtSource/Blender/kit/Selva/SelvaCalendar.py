"""Selva calendar wheel (PRD GM-20, Phase 10): the crown over the temple, at (0, 52, 62) with a 9 m radius, facing the
deck — a Maya calendar instead of the demo's mandala. From the centre out:
- the K'in (sun, day) quatrefoil, its heart lit (slot 1, AR_Mandala_Core: rms, safe);
- a ring of the 13 numbers of the tzolk'in in bar-and-dot notation (dots over bars), each in a cartouche;
- a ring of the 20 day signs, Imix to Ajaw, each in the classic cartouche on its pedestal of three scrolls, drawn from
  Mark Pitts, "The Maya Days" (FAMSI). Manik', Ok, Eb and Men are heads and hands too fine to draw as line art: their
  cartouches hold SAT, the seed (_brocade.py's catalogue), instead. Both rings glow on slot 2 (AR_Mandala_Spikes:
  presence, safe) and turn against each other in Unity, the way the 13 numbers and 20 names mesh in the Calendar Round;
- an outer halo of 20 rays with SAT seeds between them (slot 3, AR_Mandala_Halo: low, safe).
Everything is line art drawn white (Unity tints it by row) except the K'in, gold with a red heart. One 2048² sheet
(SelvaCalendar) is the whole wheel's face: each ring maps it straight on (planar UVs), so no glyph is bent. Modules
CalendarCore, CalendarNumbers, CalendarDays, CalendarHalo face Blender +Y with their pivot at the wheel's centre; each
is a disc or ring with a thin dark rim. Not lightmapped: the rings turn."""

import math

import numpy as np

import _brocade as brocade
import _selva as selva
import nm_blender as nm

SEED = 3109
MAP = 2048
RADIUS = 9.0
SHEET = 2.0 * RADIUS + 0.4              # meters across the sheet
RINGS = {"CalendarCore": (0.0, 2.4), "CalendarNumbers": (2.55, 4.55), "CalendarDays": (4.7, 7.75), "CalendarHalo": (7.9, 9.0)}
SLOTS = {"CalendarCore": (1.0, 0.0, 0.0), "CalendarNumbers": (0.0, 1.0, 0.0), "CalendarDays": (0.0, 1.0, 0.0),
         "CalendarHalo": (0.0, 0.0, 1.0)}
DEPTH = {"CalendarCore": 0.35, "CalendarNumbers": 0.25, "CalendarDays": 0.25, "CalendarHalo": 0.3}
SEGMENTS = 96
BUDGET = 2000
DARK = (0.03, 0.03)                     # a corner of the sheet outside the wheel: dark metal for the rims and backs
LINE = 30.0                             # half a line's width (mm)
DAYS = ["Imix", "Ik'", "Ak'bal", "K'an", "Chikchan", "Kimi", "Manik'", "Lamat", "Muluk", "Ok", "Chuwen", "Eb", "Ben",
        "Hix", "Men", "Kib", "Kaban", "Etz'nab", "Kawak", "Ajaw"]
HEADS = {"Manik'", "Ok", "Eb", "Men"}
GOLD, RED, WHITE = brocade.YELLOW, brocade.RED, brocade.WHITE


def build(ctx):
    nm.reset_scene(SEED)
    calendar_maps(ctx)
    entries = []
    for name, (inner, outer) in RINGS.items():
        b = ring(name, inner, outer, DEPTH[name], SLOTS[name])
        triangles = b.finish(sharp_angle=math.radians(40.0))
        obj = b.to_object(ctx)
        mesh, _ = selva.export_module(ctx, obj, name)
        entries.append(selva.module_entry(name, mesh, triangles, BUDGET, is_static=False))
        print(f"[SelvaCalendar] {name}: {triangles} triangles")
    selva.write_sidecar(ctx, "SelvaCalendar", entries)


# ---------------------------------------------------------------- geometry

def planar(x, z):
    """The sheet's coordinates for a point on the face. Seen from the deck (Blender +Y, turned to face it in Unity) the
    face's right is Blender -X, so u runs the other way: the drawing reads as drawn."""
    return 0.5 - x / SHEET, 0.5 + z / SHEET


def ring(name, inner, outer, depth, slots):
    """A disc (inner 0) or annulus in the XZ plane facing +Y, its face mapped straight onto the sheet; a dark rim and
    back. Blender y is the wheel's depth (Unity z, toward the deck when placed)."""
    b = selva.Builder(name)
    angles = [2.0 * math.pi * i / SEGMENTS for i in range(SEGMENTS)]
    front = depth * 0.5
    outer_front = [b.vert((outer * math.cos(a), front, outer * math.sin(a))) for a in angles]
    if inner > 0.0:
        inner_front = [b.vert((inner * math.cos(a), front, inner * math.sin(a))) for a in angles]
        for i in range(SEGMENTS):
            j = (i + 1) % SEGMENTS
            quad = [inner_front[i], inner_front[j], outer_front[j], outer_front[i]]
            b.face(quad, [planar(v.co.x, v.co.z) for v in quad], slots, facing=(0.0, 1.0, 0.0))
    else:
        centre = b.vert((0.0, front, 0.0))
        for i in range(SEGMENTS):
            j = (i + 1) % SEGMENTS
            tri = [centre, outer_front[j], outer_front[i]]
            b.face(tri, [planar(v.co.x, v.co.z) for v in tri], slots, facing=(0.0, 1.0, 0.0))
    # The rims (outer, and inner for rings) and the back, all dark.
    for radius, facing_sign in ((outer, 1.0), (inner, -1.0)):
        if radius <= 0.0:
            continue
        front_ring = [b.vert((radius * math.cos(a), front, radius * math.sin(a))) for a in angles]
        back_ring = [b.vert((radius * math.cos(a), -front, radius * math.sin(a))) for a in angles]
        for i in range(SEGMENTS):
            j = (i + 1) % SEGMENTS
            quad = [front_ring[i], front_ring[j], back_ring[j], back_ring[i]]
            mid = (math.cos(angles[i] + math.pi / SEGMENTS) * facing_sign, 0.0, math.sin(angles[i] + math.pi / SEGMENTS) * facing_sign)
            b.face(quad, [DARK] * 4, facing=mid)
    back_outer = [b.vert((outer * math.cos(a), -front, outer * math.sin(a))) for a in angles]
    back_inner = [b.vert((inner * math.cos(a), -front, inner * math.sin(a))) for a in angles] if inner > 0.0 else None
    for i in range(SEGMENTS):
        j = (i + 1) % SEGMENTS
        if back_inner is not None:
            b.face([back_inner[i], back_outer[i], back_outer[j], back_inner[j]], [DARK] * 4, facing=(0.0, -1.0, 0.0))
        else:
            centre = b.vert((0.0, -front, 0.0)) if i == 0 else centre
            b.face([centre, back_outer[i], back_outer[j]], [DARK] * 4, facing=(0.0, -1.0, 0.0))
    return b


# ---------------------------------------------------------------- the drawing (mm on the wheel's face, y up)

class Placed:
    """Draws into a brocade Drawing through a local frame: (u, v) in [-1, 1] scaled by `size`, turned so +v points
    along `up` (an angle), centred at (cx, cy) mm."""

    def __init__(self, drawing, layer, cx, cy, size, up):
        self.d, self.layer, self.cx, self.cy, self.size = drawing, layer, cx, cy, size
        self.cos, self.sin = math.cos(up - math.pi * 0.5), math.sin(up - math.pi * 0.5)

    def at(self, u, v):
        x, y = u * self.size, v * self.size
        return self.cx + x * self.cos - y * self.sin, self.cy + x * self.sin + y * self.cos

    def line(self, points, half=LINE, layer=None):
        self.d.line(layer or self.layer, [self.at(u, v) for u, v in points], half)

    def circle(self, u, v, r, half=LINE, layer=None, start=0.0, end=2.0 * math.pi, steps=24):
        n = max(4, int(steps * (end - start) / (2.0 * math.pi)))
        self.line([(u + r * math.cos(start + (end - start) * k / n), v + r * math.sin(start + (end - start) * k / n))
                   for k in range(n + 1)], half, layer)

    def dot(self, u, v, r, layer=None):
        """A filled dot: concentric circles."""
        rr = r
        while rr > 0.0:
            self.circle(u, v, rr, layer=layer, steps=16)
            rr -= LINE * 1.6 / self.size
        self.line([(u, v), (u, v + 1e-4)], half=LINE, layer=layer)

    def rounded(self, u0, v0, u1, v1, radius, half=LINE, layer=None):
        pts = []
        for (cu, cv, a0) in ((u1 - radius, v1 - radius, 0.0), (u0 + radius, v1 - radius, 0.5 * math.pi),
                             (u0 + radius, v0 + radius, math.pi), (u1 - radius, v0 + radius, 1.5 * math.pi)):
            for k in range(7):
                a = a0 + 0.5 * math.pi * k / 6
                pts.append((cu + radius * math.cos(a), cv + radius * math.sin(a)))
        pts.append(pts[0])
        self.line(pts, half, layer)


def cartouche(p):
    """The day-sign frame: a rounded square on a pedestal of three scrolls."""
    p.rounded(-0.78, -0.42, 0.78, 0.98, 0.32)
    p.rounded(-0.66, -0.30, 0.66, 0.86, 0.24)
    for u in (-0.5, 0.0, 0.5):
        p.circle(u, -0.66, 0.22, start=-0.5 * math.pi, end=1.4 * math.pi)
        p.circle(u + 0.04, -0.62, 0.1, start=0.0, end=1.6 * math.pi)


def seed_fill(p):
    """SAT, the seed: a rhombus in a rhombus around a cross head."""
    for s in (0.5, 0.3):
        p.line([(-s, 0.28), (0.0, 0.28 + s), (s, 0.28), (0.0, 0.28 - s), (-s, 0.28)])
    p.line([(-0.1, 0.28), (0.1, 0.28)])
    p.line([(0.0, 0.18), (0.0, 0.38)])


def day_sign(p, name):
    """The glyph inside a cartouche (local box u -0.6…0.6, v -0.25…0.8), after Pitts' drawings."""
    if name in HEADS:
        seed_fill(p)
    elif name == "Imix":                                   # the water lily: a dome, a dotted oval, ribs below
        p.line([(-0.5, -0.2), (-0.52, 0.35), (-0.3, 0.68), (0.3, 0.68), (0.52, 0.35), (0.5, -0.2)])
        p.circle(0.0, 0.5, 0.14)
        for k in range(8):
            a = 2.0 * math.pi * k / 8
            p.dot(0.24 * math.cos(a), 0.5 + 0.12 * math.sin(a), 0.02)
        for u in (-0.3, -0.1, 0.1, 0.3):
            p.line([(u, 0.25), (u * 1.15, -0.2)])
    elif name == "Ik'":                                     # the wind: a T
        p.line([(-0.35, 0.55), (0.35, 0.55), (0.35, 0.35), (0.1, 0.35), (0.1, -0.05), (-0.1, -0.05), (-0.1, 0.35),
                (-0.35, 0.35), (-0.35, 0.55)])
    elif name == "Ak'bal":                                  # night: scale patches above, a band, a row of circles
        for s in (-1.0, 1.0):
            p.line([(s * 0.55, 0.75), (s * 0.15, 0.75), (s * 0.15, 0.45), (s * 0.55, 0.35)])
            for k in range(3):
                p.dot(s * (0.25 + 0.1 * k), 0.62, 0.025)
        p.line([(-0.55, 0.25), (0.55, 0.25)])
        p.line([(-0.55, 0.0), (0.55, 0.0)])
        for u in (-0.3, 0.0, 0.3):
            p.circle(u, 0.125, 0.07)
    elif name == "K'an":                                    # the maize seed: an inner frame, a double circle, two lines
        p.rounded(-0.45, -0.15, 0.45, 0.65, 0.18)
        p.circle(-0.08, 0.5, 0.09)
        p.circle(0.08, 0.5, 0.09)
        p.line([(-0.06, -0.15), (-0.06, 0.12)])
        p.line([(0.06, -0.15), (0.06, 0.12)])
    elif name == "Chikchan":                                # the serpent: two slanted ovals
        for u in (-0.18, 0.18):
            p.line([(u - 0.06 + 0.1 * math.cos(a) * 0.6 + 0.04 * math.sin(a), 0.3 + 0.16 * math.sin(a))
                    for a in np.linspace(0.0, 2.0 * math.pi, 17)])
    elif name == "Kimi":                                    # death: the "percent sign"
        p.circle(-0.25, 0.5, 0.07)
        p.circle(0.25, 0.1, 0.07)
        p.line([(-0.3, 0.05), (-0.1, 0.15), (0.0, 0.3), (0.1, 0.45), (0.3, 0.55)])
    elif name == "Lamat":                                   # Venus: four lobes with a circle in each
        p.line([(0.0, -0.2), (0.0, 0.8)])
        p.line([(-0.55, 0.3), (0.55, 0.3)])
        for su in (-1.0, 1.0):
            for sv in (-1.0, 1.0):
                p.circle(su * 0.27, 0.3 + sv * 0.25, 0.06)
                p.circle(su * 0.05, 0.3 + sv * 0.05, 0.05, start=0.0, end=math.pi * 0.5)
    elif name == "Muluk":                                   # water, jade: a circle with a dot
        p.circle(0.0, 0.3, 0.2)
        p.dot(0.0, 0.3, 0.06)
    elif name == "Chuwen":                                  # the monkey: an arch under a double circle
        p.line([(-0.4, -0.2), (-0.4, 0.4), (-0.2, 0.6), (0.2, 0.6), (0.4, 0.4), (0.4, -0.2)])
        p.circle(-0.08, 0.68, 0.08)
        p.circle(0.08, 0.68, 0.08)
        p.line([(-0.12, -0.2), (-0.12, 0.2)])
        p.line([(0.12, -0.2), (0.12, 0.2)])
    elif name == "Ben":                                     # the reed: two hanging U's, a band, bars below
        for u in (-0.2, 0.2):
            p.line([(u - 0.08, 0.75), (u - 0.08, 0.55), (u, 0.47), (u + 0.08, 0.55), (u + 0.08, 0.75)])
        p.line([(-0.55, 0.38), (0.55, 0.38)])
        p.line([(-0.55, 0.28), (0.55, 0.28)])
        for u in (-0.3, -0.1, 0.1, 0.3):
            p.line([(u, 0.28), (u, -0.2)])
    elif name == "Hix":                                     # the jaguar: a hatched band, three spots in a triangle
        p.line([(-0.55, 0.55), (0.55, 0.55)])
        for k in range(9):
            u = -0.5 + 0.125 * k
            p.line([(u, 0.75), (u + 0.08, 0.55)])
        p.circle(-0.18, 0.3, 0.07)
        p.circle(0.18, 0.3, 0.07)
        p.circle(0.0, 0.08, 0.07)
    elif name == "Kib":                                     # the shell: an arch under a dotted block
        p.line([(-0.3, -0.2), (-0.3, 0.2), (-0.15, 0.35), (0.15, 0.35), (0.3, 0.2), (0.3, -0.2)])
        p.line([(-0.5, 0.45), (-0.12, 0.45), (-0.12, 0.8)])
        p.line([(0.5, 0.45), (0.12, 0.45), (0.12, 0.8)])
        for v in (0.55, 0.65, 0.75):
            p.dot(0.0, v, 0.025)
    elif name == "Kaban":                                   # the earth: a curl from a dotted oval, a dotted ellipse
        p.circle(-0.32, 0.62, 0.1)
        for k in range(4):
            p.dot(-0.32 + 0.05 * math.cos(k * 1.6), 0.62 + 0.04 * math.sin(k * 1.6), 0.02)
        p.line([(-0.26, 0.54), (-0.2, 0.35), (-0.05, 0.2), (0.0, 0.05), (-0.1, -0.1)])
        p.circle(0.3, 0.2, 0.09)
        p.dot(0.3, 0.2, 0.04)
    elif name == "Etz'nab":                                 # the flint blade: curved lines crossing in an X
        for su in (-1.0, 1.0):
            p.line([(su * 0.5, 0.75), (su * 0.2, 0.42), (su * 0.04, 0.3), (su * 0.2, 0.18), (su * 0.5, -0.15)])
        p.line([(-0.04, 0.3), (0.04, 0.3)])
    elif name == "Kawak":                                   # the storm: a grape cluster, a dotted half-disc
        for k in range(4):
            for j in range(4 - k):
                p.circle(-0.45 + 0.1 * j + 0.05 * k, 0.72 - 0.09 * k, 0.045, steps=12)
        p.circle(0.42, 0.15, 0.14, start=0.5 * math.pi, end=1.5 * math.pi)
        for k in range(5):
            a = 0.5 * math.pi + math.pi * k / 4
            p.dot(0.42 + 0.2 * math.cos(a), 0.15 + 0.2 * math.sin(a), 0.02)
    elif name == "Ajaw":                                    # the lord: a face, two eyes and a mouth
        p.circle(-0.15, 0.48, 0.06)
        p.circle(0.15, 0.48, 0.06)
        p.circle(0.0, 0.1, 0.13)
        p.line([(-0.06, 0.02), (0.06, 0.02)])


def numeral(p, n):
    """A tzolk'in number in bar-and-dot notation in a cartouche: bars of five below, dots above."""
    p.rounded(-0.8, -0.85, 0.8, 0.85, 0.3)
    bars, dots = n // 5, n % 5
    top = -0.55 + 0.32 * bars
    for k in range(bars):
        v = -0.55 + 0.32 * k + 0.12
        p.rounded(-0.55, v - 0.1, 0.55, v + 0.1, 0.08)
    for k in range(dots):
        u = (k - (dots - 1) * 0.5) * 0.3
        p.dot(u, top + 0.22, 0.1)


def kin(d):
    """K'in, the sun and the day: a four-petal flower around a ringed heart, rays between the petals."""
    p = Placed(d, "kin", 0.0, 0.0, 1900.0, math.pi * 0.5)
    for k in range(4):
        a = math.pi * 0.5 * k
        cx, cy = 0.5 * math.cos(a), 0.5 * math.sin(a)
        p.circle(cx, cy, 0.42, start=a - 2.0, end=a + 2.0)
        ray = a + math.pi * 0.25
        p.line([(0.62 * math.cos(ray), 0.62 * math.sin(ray)), (1.05 * math.cos(ray), 1.05 * math.sin(ray))], layer="kin")
    p.circle(0.0, 0.0, 0.26, layer="kin_heart")
    p.dot(0.0, 0.0, 0.12, layer="kin_heart")
    p.circle(0.0, 0.0, 1.15, layer="kin")


def calendar_drawing():
    d = brocade.Drawing(SHEET * 1000.0, SHEET * 1000.0)
    kin(d)
    # The thirteen numbers, upright facing out, rays between them.
    inner, outer = RINGS["CalendarNumbers"]
    r = (inner + outer) * 0.5 * 1000.0
    for k in range(13):
        a = math.pi * 0.5 - 2.0 * math.pi * k / 13
        numeral(Placed(d, "numbers", r * math.cos(a), r * math.sin(a), 750.0, a), k + 1)
        b = a - math.pi / 13
        d.line("numbers", [((inner + 0.1) * 1000 * math.cos(b), (inner + 0.1) * 1000 * math.sin(b)),
                           ((outer - 0.1) * 1000 * math.cos(b), (outer - 0.1) * 1000 * math.sin(b))], LINE)
    for radius in (inner + 0.05, outer - 0.05):
        Placed(d, "numbers", 0.0, 0.0, radius * 1000.0, math.pi * 0.5).circle(0.0, 0.0, 1.0, steps=96)
    # The twenty days, Imix at the top, clockwise; upright facing out.
    inner, outer = RINGS["CalendarDays"]
    r = (inner + outer) * 0.5 * 1000.0 + 60.0
    for k, name in enumerate(DAYS):
        a = math.pi * 0.5 - 2.0 * math.pi * k / 20
        p = Placed(d, "days", r * math.cos(a), r * math.sin(a), 820.0, a)
        cartouche(p)
        day_sign(p, name)
    for radius in (inner + 0.05, outer - 0.05):
        Placed(d, "days", 0.0, 0.0, radius * 1000.0, math.pi * 0.5).circle(0.0, 0.0, 1.0, steps=128)
    # The halo: twenty rays out from its inner edge, a seed between each pair.
    inner, outer = RINGS["CalendarHalo"]
    for k in range(20):
        a = math.pi * 0.5 - 2.0 * math.pi * (k + 0.5) / 20
        w = 0.07
        d.line("halo", [((inner + 0.1) * 1000 * math.cos(a - w), (inner + 0.1) * 1000 * math.sin(a - w)),
                        ((outer - 0.05) * 1000 * math.cos(a), (outer - 0.05) * 1000 * math.sin(a)),
                        ((inner + 0.1) * 1000 * math.cos(a + w), (inner + 0.1) * 1000 * math.sin(a + w))], LINE * 1.3)
        s = a + math.pi / 20
        seed = Placed(d, "halo", (inner + outer) * 500.0 * math.cos(s), (inner + outer) * 500.0 * math.sin(s), 300.0, s)
        seed.line([(-0.6, 0.0), (0.0, 0.6), (0.6, 0.0), (0.0, -0.6), (-0.6, 0.0)])
        seed.dot(0.0, 0.0, 0.15)
    for radius in (inner + 0.05, outer - 0.05):
        Placed(d, "halo", 0.0, 0.0, radius * 1000.0, math.pi * 0.5).circle(0.0, 0.0, 1.0, steps=128)
    return d


COLOURS = {"kin": GOLD, "kin_heart": RED, "numbers": WHITE, "days": WHITE, "halo": WHITE}


def calendar_maps(ctx):
    """The wheel's sheet: the drawing inlaid in a dark steel plate. The plate is cast in segments (a seam every 18°, rivets
    along each ring's edges) and weathered in patches with grime round the rivets (no streaks: the rings turn); the
    inlays' recesses hold their shadow (the occlusion channel, as the lightmap's light is non-directional)."""
    n = MAP
    glow, cover = brocade.paint(calendar_drawing(), n, n, COLOURS)
    rng = np.random.default_rng(SEED)
    mm = SHEET * 1000.0 / n
    X, Y = np.meshgrid(((np.arange(n) + 0.5) / n - 0.5) * SHEET, ((np.arange(n) + 0.5) / n - 0.5) * SHEET)
    r = np.hypot(X, Y)
    angle = np.mod(np.degrees(np.arctan2(Y, X)) + 360.0, 360.0)
    off_seam = np.minimum(np.mod(angle, 18.0), 18.0 - np.mod(angle, 18.0))
    seam = (np.radians(off_seam) * r < 0.006) & (r > 2.4)
    rivet_row = np.full((n, n), 9.0)
    rim = np.full((n, n), 9.0)
    for inner, outer in RINGS.values():
        rivet_row = np.minimum(rivet_row, np.minimum(np.abs(r - inner - 0.06), np.abs(r - outer + 0.06)))
        rim = np.minimum(rim, np.minimum(np.abs(r - inner), np.abs(r - outer)))
    rivets = (rivet_row < 0.018) & (np.abs(np.mod(np.radians(angle) * r, 0.3) - 0.15) < 0.018)
    blotch = selva.spectral_noise((n, n), rng, beta=2.0, low_cut=6.0)
    fine = selva.spectral_noise((n, n), rng, beta=1.0, low_cut=60.0)
    grime = np.clip(selva.blur(rivets.astype(np.float64), 4.0, wrap=False) * 4.0 + (rim < 0.02) * 0.4, 0.0, 1.0) * (0.5 + 0.5 * fine)
    plate = np.array([0.025, 0.025, 0.03]) * (0.8 + 0.4 * blotch[..., None]) * (1.0 - 0.35 * grime[..., None])
    plate = plate * (1.0 - 0.5 * seam[..., None]) + rivets[..., None] * 0.04
    albedo = plate * (1.0 - cover[..., None]) + cover[..., None] * (0.06 + glow * 0.25)
    height = -0.6 * cover - 0.5 * seam + 0.5 * rivets + 0.05 * fine
    occlusion = selva.occlusion(height, (mm, mm), radii_mm=(15.0, 45.0), strength=0.7, wrap=False)
    selva.save_map(ctx, "SelvaCalendar", "Albedo", albedo * (0.85 + 0.15 * occlusion)[..., None])
    selva.save_map(ctx, "SelvaCalendar", "Normal", selva.normal_map(height, (SHEET * 1000 / n,) * 2, wrap=False))
    roughness = 0.4 - 0.15 * cover + 0.15 * selva.smoothstep(0.55, 0.8, blotch) * (1.0 - cover) + 0.15 * grime
    orm = np.stack([occlusion, roughness, np.full((n, n), 0.8) - 0.6 * cover], axis=2)
    selva.save_map(ctx, "SelvaCalendar", "ORM", orm)
    selva.save_map(ctx, "SelvaCalendar", "Emissive", glow)
