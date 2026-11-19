"""Tumba de Pakal's inscriptions (PRD GM-30, Phase 15), after the standalone's: the glyph bands on the vault's first and
third courses, the three panels of the Temple of the Inscriptions on the far wall, the ring of the twenty day signs on
the floor round the sarcophagus, and the Nine Lords' numeral plaques. The glyphs are SelvaCalendar's: the tzolk'in day
signs after Pitts (FAMSI; Manik', Ok, Eb and Men hold SAT, the seed) and the bar-and-dot numerals.

Texture sets:
- PakalSigns (2048², slot material AR_PakalSigns, rows white so the drawing keeps its colours): the day signs and the
  numerals as 5 × 4 atlases of 256 px cells (crypt.js's), the Long Count plaque's numerals and day sign (its words are
  TextMeshPro in Unity, in Chakra Petch), the label plates, the museum wall. Emissive: day signs jade (slot 2,
  presence), numerals gold (slot 3, steady), the Long Count gold and jade (slot 1, rms).
- PakalBand (2048 × 128, 12 m per repeat) and PakalPanels (1024²): amber glyph blocks in four zones (the Zones map's
  r, g, b, a; NM_Lit _NM_ZONES): the bands' blocks in pairs, the panels' in columns of three.
Modules, all lightmapped: Bands (AR_PakalBand), Panels (AR_PakalPanels), Ring (AR_PakalSigns slot 2), RingLines
(AR_PakalLines slot 1: mid), Plaques (AR_PakalSigns slot 3)."""

import math

import numpy as np

import SelvaCalendar as cal
import _brocade as brocade
import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5102
ATLAS = pk.SIGNS_MAP
MM_PER_PX = 9.0
BAND = (2048, 128)
PANEL = 1024
BUDGETS = {"Bands": 200, "Panels": 50, "Ring": 200, "RingLines": 900, "Plaques": 60}

JADE = tuple(pk.lin("#1ef5a8"))
GOLD = tuple(pk.lin("#ffb347"))
BONE = tuple(pk.lin("#f2ead8"))
AMBER = (1.0, 1.0, 1.0)   # the bands and panels draw white: the row's gold tints them


class Pen(cal.Placed):
    """SelvaCalendar's pen with this sheet's line width (`half`, mm) instead of the calendar's."""

    def __init__(self, drawing, layer, cx, cy, size, up, half):
        super().__init__(drawing, layer, cx, cy, size, up)
        self.half = half

    def line(self, points, half=None, layer=None):
        super().line(points, self.half if half is None or half == cal.LINE else half, layer)

    def dot(self, u, v, r, layer=None):
        rr = r
        while rr > 0.0:
            self.circle(u, v, rr, layer=layer, steps=16)
            rr -= self.half * 1.6 / self.size
        self.line([(u, v), (u, v + 1e-4)], layer=layer)


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    signs_maps(ctx)
    band_maps(ctx)
    panel_maps(ctx)
    entries = [pk.export(ctx, bands(L), "Bands", BUDGETS["Bands"]),
               pk.export(ctx, panels(L), "Panels", BUDGETS["Panels"])]
    ring, lines = day_ring(L)
    entries.append(pk.export(ctx, ring, "Ring", BUDGETS["Ring"]))
    entries.append(pk.export(ctx, lines, "RingLines", BUDGETS["RingLines"]))
    entries.append(pk.export(ctx, plaques(L), "Plaques", BUDGETS["Plaques"]))
    selva.write_sidecar(ctx, "PakalSigns", entries)


# ---------------------------------------------------------------- the atlas (canvas pixels, y down)

def atlas_pen(d, layer, px, py, size_px, half_px):
    """A pen centred at canvas pixel (px, py) of the atlas, `size_px` per unit, +v up."""
    return Pen(d, layer, (px - ATLAS * 0.5) * MM_PER_PX, (ATLAS * 0.5 - py) * MM_PER_PX, size_px * MM_PER_PX, math.pi * 0.5,
               half_px * MM_PER_PX)


def signs_drawing():
    d = brocade.Drawing(ATLAS * MM_PER_PX, ATLAS * MM_PER_PX)
    for k, name in enumerate(cal.DAYS):          # the day signs in cartouches (crypt.js: sub(0, −0.12, 0.92))
        p = atlas_pen(d, "days", (k % 5 + 0.5) * 256, (k // 5 + 0.5) * 256 + 0.12 * 128, 128 * 0.92, 4.4)
        cal.cartouche(p)
        cal.day_sign(p, name)
    for k in range(20):                          # the numerals 0–19 (zero: a shell)
        p = atlas_pen(d, "numerals", (k % 5 + 0.5) * 256, 1024 + (k // 5 + 0.5) * 256, 128 * 0.92, 4.4)
        cal.numeral(p, k)
        if k == 0:
            p.line([(-0.4, -0.05), (0.0, 0.25), (0.4, -0.05)])
            p.line([(-0.4, -0.05), (0.0, -0.3), (0.4, -0.05)])
    # The Long Count of Pakal's death: 9.12.11.5.18 6 Etz'nab' 11 Yax (crypt.js's plaque at 0.75 scale).
    x0, y0, s = 1280, 0, 0.75
    frame = atlas_pen(d, "lc_gold", x0 + 384, y0 + 192, 1.0, 3.0)
    for inset in (10, 22):
        w, h = (1004 - 2 * (inset - 10)) * s * 0.5, (492 - 2 * (inset - 10)) * s * 0.5
        frame.line([(-w, -h), (w, -h), (w, h), (-w, h), (-w, -h)])
    for k, n in enumerate((9, 12, 11, 5, 18)):
        cal.numeral(atlas_pen(d, "lc_gold", x0 + (112 + k * 200) * s, y0 + 150 * s, 78 * s, 3.0), n)
    cal.numeral(atlas_pen(d, "lc_jade", x0 + 200 * s, y0 + 365 * s, 52 * s, 2.6), 6)
    q = atlas_pen(d, "lc_jade", x0 + 320 * s, y0 + 372 * s, 56 * s, 2.6)
    cal.cartouche(q)
    cal.day_sign(q, "Etz'nab")
    cal.numeral(atlas_pen(d, "lc_jade", x0 + 560 * s, y0 + 365 * s, 52 * s, 2.6), 11)
    # The labels' plates: a jade rule under the title (the words are TextMeshPro).
    rule = atlas_pen(d, "label_jade", 1280 + 256, 640 + 128, 1.0, 1.5)
    rule.line([(-228, 128 - 113.5), (228, 128 - 113.5)])
    return d


def signs_maps(ctx):
    n = ATLAS
    glow, cover = brocade.paint(signs_drawing(), n, n, {"days": JADE, "numerals": GOLD, "lc_gold": GOLD, "lc_jade": JADE,
                                                          "label_jade": JADE})
    glow, cover = np.flipud(glow), np.flipud(cover)   # paint's row 0 is the bottom: to canvas rows
    plate = np.full((n, n, 3), 0.012)
    albedo = plate * (1.0 - cover[..., None]) + cover[..., None] * (0.05 + 0.3 * glow)

    def region(name):
        u0, v0, u1, v1 = pk.SIGN_REGIONS[name]
        return slice(int(v0 * n), int(v1 * n)), slice(int(u0 * n), int(u1 * n))

    albedo[region("case")] = np.array(pk.lin("#2a2d2e"))
    albedo[region("bust")] = np.array(pk.lin("#16191a"))
    albedo[region("wall")] = np.array(pk.lin("#b4472a"))
    albedo[region("dark")] = 0.01
    rows, cols = region("bust")
    albedo[rows, cols] = albedo[rows, cols] * (1.0 - cover[rows, cols, None]) + cover[rows, cols, None] * np.array(JADE) * 0.5
    # A fine grain on the plates and labels (the texture-quality pass, from its own generator).
    grain = selva.spectral_noise((n, n), np.random.default_rng(SEED + 1), beta=1.0, low_cut=120.0)
    albedo *= (0.9 + 0.2 * grain * (1.0 - cover))[..., None]
    height = -0.5 * cover + 0.05 * grain
    orm = np.stack([np.ones((n, n)), 0.35 + 0.3 * (1.0 - cover), np.zeros((n, n))], axis=2)
    pk.save_canvas(ctx, "PakalSigns", "Albedo", albedo)
    selva.save_map(ctx, "PakalSigns", "Normal", selva.normal_map(pk.half(height), (2.0, 2.0), wrap=False))
    pk.save_canvas(ctx, "PakalSigns", "ORM", pk.half(orm))
    pk.save_canvas(ctx, "PakalSigns", "Emissive", glow)


# ---------------------------------------------------------------- the glyph bands and the panels (zones)

def zone_maps(ctx, texture_set, drawings, width, height):
    """Four zone drawings into the Zones map's r, g, b, a (canvas rows), with a dark albedo whose glyphs are cut in."""
    covers = [np.flipud(brocade.paint(d, width, height, {layer: (1.0, 1.0, 1.0) for layer in d.layers})[1]) for d in drawings]
    zones = np.stack(covers, axis=2)
    carve = zones.max(axis=2)
    # The dark stone the glyphs are cut into (the texture-quality pass): a fine grain and a soft mottle, the cuts' floors
    # rougher and in their own shadow (the occlusion).
    detail = np.random.default_rng(len(texture_set) * 131 + width)
    grain = selva.spectral_noise((height, width), detail, beta=0.8, low_cut=min(height, width) * 0.15)
    mottle = selva.spectral_noise((height, width), detail, beta=2.4, low_cut=3.0)
    albedo = np.full((height, width, 3), 0.02) * (1.0 - 0.5 * carve[..., None]) * (0.8 + 0.25 * grain + 0.2 * mottle)[..., None]
    relief = -0.6 * carve + 0.08 * grain
    occlusion = np.minimum(1.0 - 0.4 * carve, selva.occlusion(relief, (1.0, 1.0), radii_mm=(2.0, 6.0), strength=0.5,
                                                             wrap=(True, False)))
    orm = np.stack([occlusion, 0.4 + 0.2 * carve + 0.1 * (mottle - 0.5), np.zeros((height, width))], axis=2)
    pk.save_canvas(ctx, texture_set, "Albedo", albedo)
    selva.save_map(ctx, texture_set, "Normal", selva.normal_map(relief, (1.0, 1.0), wrap=False))
    pk.save_canvas(ctx, texture_set, "ORM", orm)
    pk.save_canvas(ctx, texture_set, "Zones", zones)
    pk.save_canvas(ctx, texture_set, "Emissive", np.zeros((8, 8)))


def band_maps(ctx):
    """12 m of numeral and day-sign blocks (crypt.js's band): block k at 0.6 m steps, the pairs in zones 0–3."""
    w, h = BAND
    mm_x = 12000.0 / w
    drawings = [brocade.Drawing(12000.0, h * mm_x, wrap=True) for _ in range(4)]
    s = h * 0.84 * mm_x
    for k in range(20):
        cx = (k + 0.5) * 600.0 - 6000.0
        z = (k // 2) % 4
        d = drawings[z]
        p = Pen(d, "glyphs", cx, 0.0, s * 0.5 * 0.92, math.pi * 0.5, 0.037 * s * 0.5 * 0.92)
        if k % 2:
            cal.cartouche(p)
            cal.day_sign(p, cal.DAYS[(k * 7 + 3) % 20])
        else:
            cal.numeral(p, (k * 3 + 1) % 19 + 1)
            d.line("glyphs", [(cx - 300.0 + 3 * mm_x, -h * mm_x * 0.5 + 6 * mm_x), (cx - 300.0 + 3 * mm_x, h * mm_x * 0.5 - 6 * mm_x)],
                   1.5 * mm_x)
    for d in drawings:   # the border lines along the top and bottom
        for y in (h * mm_x * 0.5 - 3.5 * mm_x, -h * mm_x * 0.5 + 3.5 * mm_x):
            d.line("glyphs", [(-6000.0, y), (6000.0, y)], 1.5 * mm_x)
    zone_maps(ctx, "PakalBand", drawings, w, h)


def panel_maps(ctx):
    """A panel of 12 × 12 glyph blocks, its columns of three in zones 0–3 (crypt.js's panels), framed."""
    n = PANEL
    mm = 4000.0 / n
    rng = np.random.default_rng(617)
    drawings = [brocade.Drawing(4000.0, 4000.0) for _ in range(4)]
    cell = 4000.0 / 12
    for i in range(12):
        for j in range(12):
            z = i // 3
            day = rng.random() < 0.55
            idx = int(rng.random() * 20)
            cx, cy = (i + 0.5) * cell - 2000.0, 2000.0 - (j + 0.5) * cell
            p = Pen(drawings[z], "glyphs", cx, cy, cell * 0.5 * 0.85, math.pi * 0.5, 0.037 * cell * 0.5 * 0.85)
            if day:
                cal.cartouche(p.__class__(drawings[z], "glyphs", cx, cy - 0.12 * cell * 0.5, cell * 0.5 * 0.78, math.pi * 0.5,
                                          0.037 * cell * 0.5 * 0.85))
                cal.day_sign(p.__class__(drawings[z], "glyphs", cx, cy - 0.12 * cell * 0.5, cell * 0.5 * 0.78, math.pi * 0.5,
                                         0.037 * cell * 0.5 * 0.85), cal.DAYS[idx])
            else:
                cal.numeral(p, idx)
    for d in drawings:
        e = 2000.0 - 4 * mm
        d.line("glyphs", [(-e, -e), (e, -e), (e, e), (-e, e), (-e, -e)], 3 * mm)
    zone_maps(ctx, "PakalPanels", drawings, n, n)


# ---------------------------------------------------------------- geometry

def bands(L):
    """The glyph bands on the first and third courses' risers, both sides, 12 m per repeat along them."""
    C = L["crypt"]
    p = pk.Part("Bands")
    for s in (-1, 1):
        for k, off in ((1, 0), (3, 5)):
            x = s * (C["halfWidth"] - C["courseIn"] * k - 0.02)
            y0 = C["wall"] + C["courseUp"] * (k - 1) + 0.04
            y1 = y0 + C["courseUp"] - 0.08
            pts = ([[x, y0, C["far"]], [x, y0, C["near"]], [x, y1, C["near"]], [x, y1, C["far"]]] if s > 0
                   else [[x, y0, C["near"]], [x, y0, C["far"]], [x, y1, C["far"]], [x, y1, C["near"]]])
            p.face(pts, [((-q[2] if s > 0 else q[2]) / 12 + off / 12, (y1 - q[1]) / (y1 - y0)) for q in pts])
    return p


def panels(L):
    P = L["panels"]
    p = pk.Part("Panels")
    y0, y1 = P["y"]
    for x0, x1 in P["x"]:
        p.face([[x0, y0, P["z"]], [x1, y0, P["z"]], [x1, y1, P["z"]], [x0, y1, P["z"]]], [(0, 1), (1, 1), (1, 0), (0, 0)])
    return p


def day_ring(L):
    """The twenty day signs on the floor round the sarcophagus, read from outside (each glyph's up to the centre), and
    the two line rings either side of them."""
    C, S, R = L["crypt"], L["sarcophagus"], L["ring"]
    ring = pk.Part("Ring", uv=pk.sign_uv("days"))
    lines = pk.Part("RingLines", uv=pk.led_uv())
    radius = (R["r0"] + R["r1"]) * 0.5
    with ring.slot(pk.SLOT2):
        for k in range(20):
            a = math.pi * 0.5 - pk.TAU * k / 20 + math.pi
            cx, cz = math.cos(a) * radius, S["z"] - math.sin(a) * radius
            u0, v0, du, dv = pk.sign_cell(k)
            fwd = [-math.cos(a), 0.0, math.sin(a)]
            right = [-fwd[2], 0.0, fwd[0]]
            h = 0.42

            def P(u, w):
                return [cx + right[0] * u + fwd[0] * w, C["floor"] + 0.006, cz + right[2] * u + fwd[2] * w]

            ring.face([P(-h, -h), P(h, -h), P(h, h), P(-h, h)], [(u0, v0 + dv), (u0 + du, v0 + dv), (u0 + du, v0), (u0, v0)])
    with lines.slot(pk.SLOT1):
        lines.push([0.0, C["floor"] + 0.004, S["z"]], pk.qx(-math.pi * 0.5))
        for r0, r1 in ((R["r0"], R["r0"] + 0.04), (R["r1"] - 0.04, R["r1"])):
            lines.ring(r0, r1, 96, uv=lambda x, y, outer, t: (t * pk.TAU * radius, float(outer)))
        lines.pop()
    return ring, lines


def plaques(L):
    """Each lord's bar-and-dot number (1–9) on its plinth's front, in gold."""
    p = pk.Part("Plaques", uv=pk.sign_uv("numerals"))
    C = L["crypt"]
    with p.slot(pk.SLOT3):
        for k, (at, yaw) in enumerate(zip(L["lords"]["at"], L["lords"]["yaw"])):
            u0, v0, du, dv = pk.sign_cell(k + 1)
            base = [at[0], C["floor"] if k < 8 else at[1], at[2]]
            p.push(base, pk.qy(yaw))
            p.face([[-0.24, 0.05, 0.523], [0.24, 0.05, 0.523], [0.24, 0.31, 0.523], [-0.24, 0.31, 0.523]],
                   [(u0 + 0.1 * du, v0 + 0.95 * dv), (u0 + 0.9 * du, v0 + 0.95 * dv), (u0 + 0.9 * du, v0 + 0.05 * dv),
                    (u0 + 0.1 * du, v0 + 0.05 * dv)])
            p.pop()
    return p
