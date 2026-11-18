"""The app icon's drawing (numpy only, no bpy), so it can be previewed with Blender's bundled Python.

Everything is laid out on a 1024-unit canvas, origin at the centre, y up, and drawn at any pixel size from signed
distances (antialiased over one pixel), so every size is drawn, never resampled. Colours are linear; glows are
gaussian blurs (FFT) of the shapes that emit them.

The picture: a marimba's five bars (rosewood, longest at the left as on the instrument, strung on their two nodal
cords) with two crossed mallets, over PEJEL, the Chiapas brocade rhombus of the world (Morris, plates 140-155), drawn
as a neon double outline with SAT seeds at its four cardinal corners, on the night's void with a faint brocade
lattice. Two inks from UI-11, deliberately: Presence teal (the world: the rhombus, the lattice) and Low magenta (the
music: the inner outline, the bars' SAT inlays, the mallet heads); the wood is MarimbaWood's rosewood."""

import math

import numpy as np

REF = 1024.0  # canvas units across


def srgb_to_linear(c):
    c = np.asarray(c, dtype=np.float64)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def linear_to_srgb(c):
    c = np.clip(np.asarray(c, dtype=np.float64), 0.0, 1.0)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1.0 / 2.4) - 0.055)


def hex_colour(text):
    text = text.lstrip("#")
    return srgb_to_linear([int(text[i:i + 2], 16) / 255.0 for i in (0, 2, 4)])


# UI-11 tokens (UITheme) and the marimba's rosewood.
VOID = hex_colour("05070C")
NIGHT = hex_colour("0C1C2B")
TEAL = hex_colour("39F5E0")      # Presence
MAGENTA = hex_colour("FF2E97")   # Low
INK = hex_colour("DBF5F1")
WOOD_LIT = hex_colour("B86A3C")
WOOD_DIM = hex_colour("3A1C12")
BIRCH = hex_colour("E9D3AE")
BIRCH_DIM = hex_colour("8A6A48")

# The emblem.
PEJEL_R = 400.0          # the outer rhombus' half-diagonal
PEJEL_STROKE = 18.0
INNER_R = 362.0
INNER_STROKE = 7.0
SEED_R = 30.0            # the SAT seeds at the corners
SEED_AT = 448.0
BAR_X = (-216.0, -108.0, 0.0, 108.0, 216.0)
BAR_LENGTH = (560.0, 508.0, 462.0, 420.0, 382.0)
BAR_HALF_WIDTH = 46.0
BAR_Y = -20.0
BAR_CORNER = 14.0
BAR_THICKNESS = 18.0  # the front end shown below each bar
INLAY_Y = -70.0
STRUCK = (1, 3)          # the bars the mallets strike
MALLET_HEAD_R = 42.0
MALLET_SHAFT = 6.5
MALLETS = (((-282.0, -384.0), (-108.0, 150.0)), ((282.0, -384.0), (108.0, 150.0)))  # (grip end, head)
GRIP_WRAP = 3.5          # the grip's wrap over the shaft's radius
# The emblem's farthest reach from the centre (its glow aside): the seeds' outer tips or the grips' ends.
EMBLEM_EXTENT = max(SEED_AT + SEED_R, max(math.hypot(*grip) for grip, _ in MALLETS) + MALLET_SHAFT + GRIP_WRAP)


class Canvas:
    def __init__(self, size, scale=1.0):
        """A size x size image of the canvas, drawn `scale` times as large about the centre (the adaptive icon's
        foreground draws the emblem smaller, inside Android's safe zone)."""
        self.size = size
        self.px = REF / size / scale  # canvas units per pixel
        c = (np.arange(size) + 0.5 - size * 0.5) * self.px
        self.x, self.y = np.meshgrid(c, -c)  # rows from the top
        self.r = np.hypot(self.x, self.y)

    def cover(self, d):
        return np.clip(0.5 - d / self.px, 0.0, 1.0)

    def blur(self, a, sigma):
        """Gaussian blur, sigma in canvas units, zero outside the image."""
        s = sigma / self.px
        pad = int(math.ceil(3.0 * s)) + 1
        padded = np.pad(a, pad)
        fy = np.fft.fftfreq(padded.shape[0])[:, None]
        fx = np.fft.rfftfreq(padded.shape[1])[None, :]
        kernel = np.exp(-2.0 * math.pi ** 2 * s * s * (fx * fx + fy * fy))
        out = np.fft.irfft2(np.fft.rfft2(padded) * kernel, s=padded.shape)
        return np.clip(out[pad:-pad, pad:-pad], 0.0, None)


# ---------------------------------------------------------------- distances (canvas units, negative inside)

def rhombus(x, y, r):
    return (np.abs(x) + np.abs(y) - r) / math.sqrt(2.0)


def rounded_box(x, y, cx, cy, hw, hh, corner):
    qx = np.abs(x - cx) - (hw - corner)
    qy = np.abs(y - cy) - (hh - corner)
    outside = np.hypot(np.maximum(qx, 0.0), np.maximum(qy, 0.0))
    return outside + np.minimum(np.maximum(qx, qy), 0.0) - corner


def segment(x, y, a, b):
    ax, ay = a
    bx, by = b
    dx, dy = bx - ax, by - ay
    t = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0.0, 1.0)
    return np.hypot(x - ax - t * dx, y - ay - t * dy)


def stroke(d, width):
    return np.abs(d) - width * 0.5


# ---------------------------------------------------------------- layers

class Layer:
    """Premultiplied linear colour and coverage, painted back to front."""

    def __init__(self, canvas):
        self.c = np.zeros(canvas.x.shape + (3,))
        self.a = np.zeros(canvas.x.shape)

    def paint(self, colour, alpha):
        """Paints `colour` (rgb, or an rgb array per pixel) over what's there with coverage `alpha`."""
        alpha = np.clip(alpha, 0.0, 1.0)
        colour = np.broadcast_to(colour, self.c.shape)
        self.c = colour * alpha[..., None] + self.c * (1.0 - alpha[..., None])
        self.a = alpha + self.a * (1.0 - alpha)

    def glow(self, colour, amount):
        """Light added over what's there (a glow): premultiplied colour with as much coverage as its brightest channel,
        so over a dark background it reads as added light."""
        light = np.asarray(colour)[None, None, :] * amount[..., None]
        cover = np.clip(light.max(axis=2), 0.0, 1.0)
        self.c = self.c + light
        self.a = cover + self.a * (1.0 - cover)


def background(canvas):
    """The opaque back layer: the night's void lifted toward the centre, a magenta haze from below, and a faint
    brocade lattice of rhombi with a SAT seed in each."""
    x, y, r = canvas.x, canvas.y, canvas.r
    t = np.clip(r / 760.0, 0.0, 1.0)
    t = t * t * (3.0 - 2.0 * t)
    image = NIGHT[None, None, :] * (1.0 - t[..., None]) + VOID[None, None, :] * t[..., None]
    haze = np.exp(-((y + 470.0) ** 2) / (2.0 * 230.0 ** 2) - x * x / (2.0 * 520.0 ** 2))
    image = image + MAGENTA[None, None, :] * (0.05 * haze)[..., None]

    # The lattice: lines along both diagonals, 128 units apart, and a seed in every cell.
    period = 128.0 / math.sqrt(2.0)
    u = (x + y) / math.sqrt(2.0)
    v = (y - x) / math.sqrt(2.0)
    du = np.abs((u / period) % 1.0 - 0.5) * period
    dv = np.abs((v / period) % 1.0 - 0.5) * period
    lines = np.maximum(canvas.cover(np.abs(period * 0.5 - du) - 1.2), canvas.cover(np.abs(period * 0.5 - dv) - 1.2))
    seeds = canvas.cover((du + dv) - 7.0)
    fade = np.clip(1.0 - r / 900.0, 0.0, 1.0) * (0.35 + 0.65 * np.clip((r - 260.0) / 300.0, 0.0, 1.0))
    image = image + TEAL[None, None, :] * ((0.035 * lines + 0.06 * seeds) * fade)[..., None]
    return image


def emblem(canvas):
    """The emblem as a layer with coverage: the PEJEL outlines and seeds with their glows, the bars and the
    mallets."""
    x, y = canvas.x, canvas.y
    layer = Layer(canvas)

    # PEJEL: the outer outline in teal, the inner in magenta, a seed at each cardinal corner.
    outer = canvas.cover(stroke(rhombus(x, y, PEJEL_R), PEJEL_STROKE))
    inner = canvas.cover(stroke(rhombus(x, y, INNER_R), INNER_STROKE))
    seeds = np.zeros_like(x)
    seed_cores = np.zeros_like(x)
    for sx, sy in ((0.0, SEED_AT), (0.0, -SEED_AT), (SEED_AT, 0.0), (-SEED_AT, 0.0)):
        seeds = np.maximum(seeds, canvas.cover(rhombus(x - sx, y - sy, SEED_R)))
        seed_cores = np.maximum(seed_cores, canvas.cover(rhombus(x - sx, y - sy, SEED_R * 0.42)))
    teal_lines = np.maximum(outer, seeds - seed_cores)
    layer.glow(TEAL, canvas.blur(teal_lines, 60.0) * 0.55 + canvas.blur(teal_lines, 16.0) * 0.9)
    layer.glow(MAGENTA, canvas.blur(inner, 22.0) * 0.9)
    layer.paint(TEAL * 0.55 + INK * 0.45, outer)
    layer.paint(TEAL, seeds)
    layer.paint(MAGENTA * 0.7 + INK * 0.3, seed_cores)
    layer.paint(MAGENTA, inner)

    # The bars' shadow on the rhombus behind them.
    bars = np.zeros_like(x)
    for bx, length in zip(BAR_X, BAR_LENGTH):
        bars = np.maximum(bars, canvas.cover(rounded_box(x, y, bx, BAR_Y, BAR_HALF_WIDTH, length * 0.5, BAR_CORNER)))
    shadow = canvas.blur(np.roll(bars, int(round(20.0 / canvas.px)), axis=0), 24.0)
    layer.paint(VOID, shadow * 0.9)

    # The bars: rosewood lit from above, rounded across their width, a gloss down the lit side, a rim of light at
    # the top end, a SAT inlay (rhombus, rhombus, cross head) in magenta; the struck bars' inlays flare.
    inlays = np.zeros_like(x)
    struck = np.zeros_like(x)
    for i, (bx, length) in enumerate(zip(BAR_X, BAR_LENGTH)):
        hh = length * 0.5
        # The bar's front end (its thickness, seen from the player's side) below its top face.
        front = canvas.cover(rounded_box(x, y, bx, BAR_Y - BAR_THICKNESS, BAR_HALF_WIDTH, hh, BAR_CORNER))
        face_shade = 0.55 + 0.45 * np.cos(np.clip((x - bx) / BAR_HALF_WIDTH + 0.15, -1.0, 1.0) * math.pi * 0.5)
        layer.paint(WOOD_DIM * 0.55 * face_shade[..., None], front)
        body = canvas.cover(rounded_box(x, y, bx, BAR_Y, BAR_HALF_WIDTH, hh, BAR_CORNER))
        along = np.clip((y - (BAR_Y - hh)) / length, 0.0, 1.0)
        across = np.clip((x - bx) / BAR_HALF_WIDTH, -1.0, 1.0)
        shade = 0.5 + 0.5 * np.cos(np.clip(across + 0.15, -1.0, 1.0) * math.pi * 0.5)
        wood = WOOD_DIM[None, None, :] + (WOOD_LIT - WOOD_DIM)[None, None, :] * (along ** 0.7 * shade)[..., None]
        grain = 0.9 + 0.1 * np.sin((x - bx) * 0.32 + np.sin(y * 0.011 + bx * 0.05) * 3.0 + i * 1.7)
        gloss = np.exp(-((across + 0.42) ** 2) / (2.0 * 0.11 ** 2)) * (0.15 + 0.85 * along) * 0.32
        colour = wood * grain[..., None] + INK[None, None, :] * gloss[..., None] * 0.6
        layer.paint(colour, body)
        top = canvas.cover(stroke(rounded_box(x, y, bx, BAR_Y, BAR_HALF_WIDTH - 2.5, hh - 2.5, BAR_CORNER - 2.5), 2.5))
        top = top * np.clip((along - 0.55) / 0.45, 0.0, 1.0) ** 2 * body
        layer.paint(INK * 0.55 + WOOD_LIT * 0.45, top * 0.9)
        seed = rhombus(x - bx, y - INLAY_Y, 27.0)
        core = rhombus(x - bx, y - INLAY_Y, 11.0)
        cross = np.minimum(rounded_box(x, y, bx, INLAY_Y, 6.0, 2.2, 1.0), rounded_box(x, y, bx, INLAY_Y, 2.2, 6.0, 1.0))
        mark = np.maximum(canvas.cover(stroke(seed, 4.5)), np.maximum(canvas.cover(stroke(core, 3.0)), canvas.cover(cross)))
        inlays = np.maximum(inlays, mark)
        if i in STRUCK:
            struck = np.maximum(struck, mark)
    layer.glow(MAGENTA, canvas.blur(inlays, 12.0) * 0.8 + canvas.blur(struck, 40.0) * 1.0)
    layer.paint(MAGENTA * 0.5 + INK * 0.5, inlays)
    layer.paint(INK * 0.8 + MAGENTA * 0.2, struck)

    # The mallets, held from below as a player holds them: birch shafts, a magenta wrap at the grip, glowing heads
    # over the bars they strike.
    heads = np.zeros_like(x)
    for grip, head in MALLETS:
        gx, gy = grip
        hx, hy = head
        shaft = canvas.cover(segment(x, y, grip, head) - MALLET_SHAFT)
        layer.paint(VOID, canvas.blur(np.roll(shaft, int(round(14.0 / canvas.px)), axis=0), 12.0) * 0.7)
        t = np.clip(((x - gx) * (hx - gx) + (y - gy) * (hy - gy)) / ((hx - gx) ** 2 + (hy - gy) ** 2), 0.0, 1.0)
        nx, ny = -(hy - gy), hx - gx
        side = ((x - gx) * nx + (y - gy) * ny) / math.hypot(nx, ny) / MALLET_SHAFT
        tone = np.clip(0.55 + 0.45 * np.cos(np.clip(side - 0.3, -1.0, 1.0) * math.pi * 0.5), 0.0, 1.0)
        birch = BIRCH_DIM[None, None, :] + (BIRCH - BIRCH_DIM)[None, None, :] * tone[..., None]
        layer.paint(birch, shaft)
        # The grip: a wrap in brocade red, its weft running round it in diagonal threads.
        wrap_end = (gx + (hx - gx) * 0.22, gy + (hy - gy) * 0.22)
        wrap = canvas.cover(segment(x, y, grip, wrap_end) - MALLET_SHAFT - GRIP_WRAP)
        along_wrap = t * math.hypot(hx - gx, hy - gy)
        threads = 0.78 + 0.22 * np.cos((along_wrap + side * 6.0) * 0.6)
        wrap_tone = 0.45 + 0.55 * np.cos(np.clip(side - 0.3, -1.0, 1.0) * math.pi * 0.5)
        layer.paint((MAGENTA * 0.5 + WOOD_DIM * 0.5)[None, None, :] * (threads * wrap_tone)[..., None], wrap)
        heads = np.maximum(heads, canvas.cover(np.hypot(x - hx, y - hy) - MALLET_HEAD_R))
    pool = np.zeros_like(x)
    for i in STRUCK:
        pool = np.maximum(pool, canvas.cover(rounded_box(x, y, BAR_X[i], BAR_Y, BAR_HALF_WIDTH, BAR_LENGTH[i] * 0.5, BAR_CORNER)))
    pool = pool * canvas.blur(heads, 90.0)
    layer.glow(MAGENTA, pool * 0.5)
    layer.glow(MAGENTA, canvas.blur(heads, 70.0) * 0.75 + canvas.blur(heads, 18.0) * 0.8)
    for _, (hx, hy) in MALLETS:
        d = np.hypot(x - hx, y - hy)
        ball = canvas.cover(d - MALLET_HEAD_R)
        lx, ly = (x - hx + 15.0) / MALLET_HEAD_R, (y - hy - 17.0) / MALLET_HEAD_R
        hot = np.clip(1.0 - np.hypot(lx, ly), 0.0, 1.0)
        rim = np.clip(d / MALLET_HEAD_R, 0.0, 1.0) ** 6
        colour = (MAGENTA[None, None, :] * (0.62 + 0.38 * hot - 0.25 * rim)[..., None]
                  + INK[None, None, :] * (hot ** 3.0 * 0.85)[..., None])
        layer.paint(colour, ball)
    return layer


def tonemap(c):
    """Rolls highlights off above 0.8 so the glows' cores don't clip flat."""
    knee = 0.8
    over = np.maximum(c - knee, 0.0)
    return np.where(c > knee, knee + (1.0 - knee) * (1.0 - np.exp(-over / (1.0 - knee))), c)


def flat(size):
    """The full icon, opaque (rgb, linear)."""
    canvas = Canvas(size)
    layer = emblem(canvas)
    image = background(canvas) * (1.0 - layer.a[..., None]) + layer.c
    return tonemap(image)


def rounded(size):
    """The round icon: the full icon in a circle, transparent outside it (rgba, linear rgb)."""
    canvas = Canvas(size)
    image = flat(size)
    alpha = canvas.cover(canvas.r - REF * 0.5 + 1.0)
    return np.concatenate([image, alpha[..., None]], axis=2)


SAFE_ZONE = 66.0 / 108.0  # Android adaptive icons: the inner 66 dp of the 108 dp layer is never masked


def adaptive_background(size):
    return tonemap(background(Canvas(size)))


def adaptive_foreground(size):
    """The emblem alone (rgba, straight linear rgb), scaled so it fits the safe zone's circle."""
    scale = SAFE_ZONE * 0.5 * REF / EMBLEM_EXTENT
    canvas = Canvas(size, scale)
    layer = emblem(canvas)
    colour = tonemap(layer.c) / np.maximum(layer.a, 1e-6)[..., None]
    return np.concatenate([np.clip(colour, 0.0, 1.0), layer.a[..., None]], axis=2), scale
