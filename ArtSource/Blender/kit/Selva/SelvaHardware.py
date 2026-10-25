"""Selva hardware (PRD GM-20, Phase 10): the industrial pieces around the deck, from the reference demo, on one 2048²
trim atlas (SelvaHardware); every piece's front faces Blender +Y (Unity +Z, toward the deck when placed).

- Speaker / SpeakerMirror (AR_Hardware, slot 1 AR_SpeakerRings, low): the demo's 3.2 m stack, three cabinets with
  perforated grille fronts, five woofers and a horn, their surrounds glowing magenta; beside it a column of tzolk'in day
  signs (the calendar wheel's, SelvaCalendar) in cartouches with amber LED ticks between them (slot 2, AR_SodiumLamps,
  rms), on the stack's right as seen from the deck (SpeakerMirror: its left, so each column stands toward the deck's
  axis); beside each stack a pole flies a woven banner, the mallets' grip brocade (PEPEN, PEJEL,
  XPOCOC, the stars and SAT seeds, _brocade.py) in the weavers' threads, its figures faintly lit (slot 3, AR_Banner) and
  swaying in the wind (COLOR.a).
- SignBoardA / SignBoardB (AR_Signs, slots AR_Sign_Lacandona / AR_Sign_CeibaNet): a 6 × 1.5 m board framed above and
  below by the marimba's frieze (BE CHON around PEJEL) in its own colours; Unity sets the text (TextMeshPro) in front.
  The boards hang from the machinery's gantries (SelvaMachinery), and its street lamps light the deck."""

import math

import numpy as np
from mathutils import Matrix, Vector

import _brocade as brocade
import _selva as selva
import nm_blender as nm
import SelvaCalendar as calendar

DEPENDS = ["Selva/SelvaCalendar.py"]

SEED = 3105
MAP = 2048

# The atlas: (u0, u1, v0, v1).
CABINET = (0.000, 0.500, 0.500, 1.000)
WOOFER = (0.500, 0.750, 0.750, 1.000)
HORN = (0.750, 1.000, 0.750, 1.000)
BANNER = (0.500, 0.625, 0.000, 0.500)
METAL = (0.625, 1.000, 0.000, 0.250)
SIGN = (0.000, 0.500, 0.375, 0.500)
GRILLE = (0.500, 1.000, 0.500, 0.750)     # a cabinet's perforated front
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
BUDGETS = {"Speaker": 4000, "SpeakerMirror": 4000, "SignBoardA": 2000, "SignBoardB": 2000}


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
        triangles = b.finish(sharp_angle=math.radians(40.0))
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


WOOFER_BANDS = [(0.75, 0.78), (0.78, 0.80), (0.80, 0.86), (0.86, 0.88), (0.88, 0.97), (0.97, 0.985), (0.985, 1.0)]


def woofer(b, center, radius):
    """A woofer facing +Y: the frame ring, the glowing surround, the cone and its dust cap."""
    profile = [(radius + 0.025, -0.01), (radius + 0.025, 0.012), (radius + 0.004, 0.016), (radius - 0.022, 0.026),
               (radius - 0.042, 0.012), (0.06, -0.07), (0.06, -0.064), (0.0, -0.045)]
    b.lathe(None, profile, 24, WOOFER_BANDS, slots=lambda seg: RINGS if seg in (2, 3) else NONE, u_range=WOOFER[:2],
            matrix=facing_forward(center))


def horn(b, center, mouth, throat, depth):
    """A rectangular horn tweeter facing +Y: four flared walls from the mouth back to the throat."""
    cx, cy, cz = center
    m = [(cx - mouth[0], cy, cz - mouth[1]), (cx + mouth[0], cy, cz - mouth[1]), (cx + mouth[0], cy, cz + mouth[1]),
         (cx - mouth[0], cy, cz + mouth[1])]
    t = [(cx - throat[0], cy - depth, cz - throat[1]), (cx + throat[0], cy - depth, cz - throat[1]),
         (cx + throat[0], cy - depth, cz + throat[1]), (cx - throat[0], cy - depth, cz + throat[1])]
    for k in range(4):
        j = (k + 1) % 4
        verts = [b.vert(m[k]), b.vert(m[j]), b.vert(t[j]), b.vert(t[k])]
        uvs = [region(HORN, 0.0, 1.0), region(HORN, 1.0, 1.0), region(HORN, 0.8, 0.0), region(HORN, 0.2, 0.0)]
        b.face(verts, uvs, RINGS, facing=(0.0, 1.0, 0.0))
    verts = [b.vert(c) for c in t]
    b.face(verts, [region(HORN, 0.45, 0.45), region(HORN, 0.55, 0.45), region(HORN, 0.55, 0.55), region(HORN, 0.45, 0.55)],
           NONE, facing=(0.0, 1.0, 0.0))


def speaker(name, hand):
    """The demo's stack, 3.2 m: a bass cabinet with two 15-inch woofers, a mid cabinet with two 12-inch, a top cabinet
    with a small woofer and a horn, every surround glowing; the glyph column on its right as seen from the deck (Blender
    −X; hand −1 mirrors it to the left) and the banner pole on the other side."""
    b = selva.Builder(name)
    shell = {"+y": GRILLE, "*": CABINET}
    box(b, (-0.70, -0.45, -0.05), (0.70, 0.45, 1.30), shell)
    box(b, (-0.65, -0.42, 1.30), (0.65, 0.45, 2.40), shell)
    box(b, (-0.55, -0.40, 2.40), (0.55, 0.45, 3.20), shell)
    for x in (-0.33, 0.33):
        woofer(b, (x, 0.451, 0.62), 0.28)
    for x in (-0.30, 0.30):
        woofer(b, (x, 0.451, 1.85), 0.22)
    woofer(b, (0.24 * hand, 0.451, 2.80), 0.15)
    horn(b, (-0.22 * hand, 0.452, 2.80), (0.22, 0.12), (0.05, 0.03), 0.12)

    # The glyph column: two panels of four day signs, read from the deck (u runs toward the viewer's right, −X), a cap.
    x0, x1 = sorted((-0.74 * hand, -1.22 * hand))
    for k, (z0, z1) in enumerate(((-0.05, 1.30), (1.30, 2.65))):
        u0, u1, v0, v1 = GLYPHS[k]
        box(b, (x0, -0.36, z0), (x1, 0.36, z1), {"+y": (u1, u0, v0, v1), "*": CABINET}, slots={"+y": AMBER})
    box(b, (x0 - 0.03, -0.39, 2.65), (x1 + 0.03, 0.39, 2.71), {"*": METAL})

    # The banner pole at the back, on the stack's other side, its crossbar out to the side, the banner hanging from it.
    pole = 0.80 * hand
    b.lathe((pole, -0.40, -0.05), [(0.032, 0.0), (0.028, 3.60), (0.0, 3.64)], 8,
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

    # Cabinets: tolex-covered panels with steel edge strips, corner protectors and rivets.
    m, s, t = local(CABINET)
    edge = np.minimum(np.minimum(s, 1.0 - s), np.minimum(t, 1.0 - t))
    strip = edge < 0.035
    corner = (np.minimum(s, 1.0 - s) < 0.09) & (np.minimum(t, 1.0 - t) < 0.09)
    rivets = strip & (np.hypot(np.mod(np.maximum(s, t) * 24.0, 1.0) - 0.5, (edge / 0.035) - 0.5) < 0.18)
    albedo[m] = (0.018 + 0.012 * grain[m])[:, None] * np.ones(3)
    roughness[m] = 0.75
    height[m] = 0.25 * grain[m]
    metal = m & (strip | corner)
    albedo[metal] = (0.20 + 0.08 * mottle[metal])[:, None] * np.array([1.0, 1.0, 1.05])
    metallic[metal] = 1.0
    roughness[metal] = 0.35
    height[metal] = 0.6
    height[m & rivets] += 0.5

    # Grille fronts: perforated black steel in a steel frame, a bass port's slot near the foot. The region is twice as
    # wide (px) as the fronts are (m), so the holes are drawn twice as wide to come out round.
    m, s, t = local(GRILLE)
    edge = np.minimum(np.minimum(s, 1.0 - s) * 2.0, np.minimum(t, 1.0 - t))
    frame = edge < 0.03
    hx = np.mod(s * 96.0, 1.0) - 0.5
    hy = np.mod(t * 48.0 + 0.5 * (np.floor(s * 96.0) % 2), 1.0) - 0.5
    holes = np.hypot(hx, hy) < 0.3
    port = (np.abs(s - 0.5) < 0.3) & (np.abs(t - 0.1) < 0.035)
    albedo[m] = (0.035 + 0.015 * mottle[m])[:, None] * np.ones(3)
    metallic[m] = 0.8
    roughness[m] = 0.45
    height[m] = 0.3
    dark = m & ~frame & (holes | port)
    albedo[dark] = 0.004
    metallic[dark] = 0.0
    roughness[dark] = 0.9
    height[dark] = 0.0
    lip = m & frame
    albedo[lip] = (0.20 + 0.08 * mottle[lip])[:, None] * np.array([1.0, 1.0, 1.05])
    metallic[lip] = 1.0
    roughness[lip] = 0.35
    height[lip] = 0.6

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

    # Woofers: frame ring, surround (glowing), cone with ribs, dust cap.
    m, s, t = local(WOOFER)
    v = V
    ring = m & (v < 0.80)
    surround = m & (v >= 0.80) & (v < 0.88)
    cone = m & (v >= 0.88) & (v < 0.97)
    cap = m & (v >= 0.97)
    albedo[ring] = 0.12
    metallic[ring] = 1.0
    roughness[ring] = 0.4
    across = np.sin(np.clip((v - 0.80) / 0.08, 0.0, 1.0) * np.pi)
    albedo[surround] = np.array([0.12, 0.05, 0.08])
    emissive[surround] = (0.35 + 0.65 * across[surround])[:, None] * np.ones(3)
    ribs = np.abs(np.mod(s * 24.0, 1.0) - 0.5) < 0.06
    albedo[cone] = 0.012
    albedo[cone & ribs] = 0.03
    height[cone] = 0.3 * ribs[cone]
    roughness[cone] = 0.85
    albedo[cap] = 0.01
    roughness[cap] = 0.2

    # The horn: dark moulded plastic, a thin glowing rim at its mouth.
    m, s, t = local(HORN)
    albedo[m] = 0.015
    roughness[m] = 0.5
    rim = m & (t > 0.94)
    emissive[rim] = 0.8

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

    texel = (1.0, 1.0)
    selva.save_map(ctx, "SelvaHardware", "Albedo", albedo)
    selva.save_map(ctx, "SelvaHardware", "Normal", selva.normal_map(height, texel, wrap=False))
    selva.save_map(ctx, "SelvaHardware", "ORM", np.stack([np.ones((n, n)), np.clip(roughness, 0.05, 1.0), metallic], axis=2))
    selva.save_map(ctx, "SelvaHardware", "Emissive", emissive)
