"""Selva hardware (PRD GM-20, Phase 10): the industrial pieces around the deck, from the reference demo, on one 2048²
trim atlas (SelvaHardware); every piece's front faces Blender +Y (Unity +Z, toward the deck when placed).

- Speaker (AR_Hardware, slot 1 AR_SpeakerRings, low): two stacked cabinets with three woofers and a horn, their
  surrounds glowing magenta; beside each stack a pole flies a woven banner, the mallets' grip brocade (PEPEN, PEJEL,
  XPOCOC, the stars and SAT seeds, _brocade.py) in the weavers' threads, its figures faintly lit (slot 3, AR_Banner) and
  swaying in the wind (COLOR.a).
- LampPost (slot 2, AR_SodiumLamps, rms): a 3 m post with a sodium lantern.
- SignBoardA / SignBoardB (AR_Signs, slots AR_Sign_Lacandona / AR_Sign_CeibaNet): a 6 × 1.5 m board framed above and
  below by the marimba's frieze (BE CHON around PEJEL) in its own colours; Unity sets the text (TextMeshPro) in front.
  SignLeg: a 1 m post Unity scales down to the ground."""

import math

import numpy as np
from mathutils import Matrix, Vector

import _brocade as brocade
import _selva as selva
import nm_blender as nm

SEED = 3105
MAP = 2048

# The atlas: (u0, u1, v0, v1).
CABINET = (0.000, 0.500, 0.500, 1.000)
WOOFER = (0.500, 0.750, 0.750, 1.000)
HORN = (0.750, 1.000, 0.750, 1.000)
BANNER = (0.500, 0.625, 0.000, 0.500)
METAL = (0.625, 1.000, 0.000, 0.250)
LANTERN = (0.625, 1.000, 0.250, 0.500)
SIGN = (0.000, 0.500, 0.375, 0.500)

RINGS = (1.0, 0.0, 0.0)       # AR_SpeakerRings
SODIUM = (0.0, 1.0, 0.0)      # AR_SodiumLamps
WOVEN = (0.0, 0.0, 1.0)       # AR_Banner
NONE = (0.0, 0.0, 0.0)

SIGN_SIZE = (6.0, 0.12, 1.5)
SIGN_FRIEZE = 0.17            # the frieze bands' height on the board
SIGN_TILES = 10               # frieze tiles across the board
BANNER_SIZE = (0.36, 1.30)
BUDGETS = {"Speaker": 4000, "LampPost": 1500, "SignBoardA": 2000, "SignBoardB": 2000, "SignLeg": 100}


def region(r, s, t):
    return r[0] + (r[1] - r[0]) * min(max(s, 0.0), 1.0), r[2] + (r[3] - r[2]) * min(max(t, 0.0), 1.0)


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    hardware_maps(ctx, rng)

    builders = {"Speaker": speaker(), "LampPost": lamp_post(), "SignBoardA": sign_board("SignBoardA", (1.0, 0.0, 0.0)),
                "SignBoardB": sign_board("SignBoardB", (0.0, 1.0, 0.0)), "SignLeg": sign_leg()}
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


def speaker():
    b = selva.Builder("Speaker")
    shell = {"*": CABINET}
    box(b, (-0.50, -0.35, -0.05), (0.50, 0.35, 1.00), shell)
    box(b, (-0.45, -0.30, 1.00), (0.45, 0.35, 1.75), shell)
    for x in (-0.24, 0.24):
        woofer(b, (x, 0.351, 0.50), 0.19)
    woofer(b, (0.0, 0.351, 1.22), 0.15)
    horn(b, (0.0, 0.352, 1.56), (0.25, 0.08), (0.05, 0.02), 0.10)

    # The banner pole at the back right, its crossbar out to the side, the banner hanging from it.
    b.lathe((0.58, -0.30, -0.05), [(0.028, 0.0), (0.024, 2.70), (0.0, 2.73)], 8,
            [(METAL[2], METAL[2] + 0.2), (METAL[2] + 0.2, METAL[2] + 0.25)], u_range=METAL[:2])
    box(b, (0.58, -0.315, 2.60), (1.00, -0.285, 2.63), {"*": METAL})
    banner(b, x0=0.61, top=2.60, y=-0.30)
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


LANTERN_BANDS = [(0.250, 0.270), (0.270, 0.285), (0.285, 0.300), (0.300, 0.420), (0.300, 0.420), (0.420, 0.440),
                 (0.440, 0.455), (0.455, 0.475), (0.475, 0.500)]


def lamp_post():
    """A dark steel post on a plinth with a sodium lantern on top (the demo's lamp posts, 3 m)."""
    b = selva.Builder("LampPost")
    b.lathe((0.0, 0.0, -0.2), [(0.12, 0.0), (0.12, 0.26), (0.07, 0.29), (0.045, 0.32), (0.040, 2.65)], 12,
            [(METAL[2], METAL[2] + 0.05), (METAL[2] + 0.05, METAL[2] + 0.07), (METAL[2] + 0.07, METAL[2] + 0.08),
             (METAL[2] + 0.08, METAL[3])], u_range=METAL[:2])
    profile = [(0.040, 2.45), (0.07, 2.48), (0.11, 2.52), (0.11, 2.55), (0.10, 2.56), (0.10, 2.82), (0.11, 2.83),
               (0.13, 2.86), (0.07, 2.95), (0.0, 3.0)]
    b.lathe((0.0, 0.0, 0.0), profile, 12, LANTERN_BANDS, slots=lambda seg: SODIUM if seg in (4, 5) else NONE,
            u_range=LANTERN[:2])
    return b


def sign_board(name, slots):
    """The board, centred on its origin; its face (+Y) carries the frame and the frieze bands."""
    b = selva.Builder(name)
    w, d, h = SIGN_SIZE
    box(b, (-w * 0.5, -d * 0.5, -h * 0.5), (w * 0.5, d * 0.5, h * 0.5), {"+y": SIGN, "*": METAL}, slots={"+y": slots})
    # A shallow hood over the board.
    box(b, (-w * 0.5 - 0.05, -d * 0.5 - 0.02, h * 0.5), (w * 0.5 + 0.05, d * 0.5 + 0.12, h * 0.5 + 0.04), {"*": METAL})
    return b


def sign_leg():
    """A 1 m post (Unity scales it from the ground up to the board)."""
    b = selva.Builder("SignLeg")
    b.lathe((0.0, 0.0, 0.0), [(0.07, 0.0), (0.06, 1.0)], 8, [(METAL[2], METAL[3])], u_range=METAL[:2])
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

    # The lantern: steel collar and cap, sodium glass glowing between them behind four guard bars.
    m, s, t = local(LANTERN)
    glass = m & (V >= 0.300) & (V < 0.420)
    bars = glass & (np.abs(np.mod(s * 4.0, 1.0) - 0.5) > 0.44)
    lit = glass & ~bars
    albedo[m] = 0.07
    metallic[m] = 1.0
    roughness[m] = 0.35
    albedo[lit] = np.array([0.55, 0.40, 0.22])
    metallic[lit] = 0.0
    roughness[lit] = 0.2
    glow = np.sin(np.clip((V - 0.300) / 0.12, 0.0, 1.0) * np.pi)
    emissive[lit] = (0.5 + 0.5 * glow[lit])[:, None] * np.ones(3)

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
