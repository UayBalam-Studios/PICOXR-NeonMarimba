"""The app icon's composite (numpy only, no bpy, so it can be previewed with Blender's bundled Python).

The picture: PEJEL, the Chiapas brocade rhombus of the world (Morris, plates 140-155), as a window onto the game's own
marimba: two bars just struck (B4 cyan, E5 magenta), their ripples spreading over the bars, and the mallets breaking out
of the window toward the player who holds them. The marimba and the mallets are rendered from the game by Unity's
AppIconRenderer (ArtSource/Images/AppIcon: Marimba.png, Mallets.png, Strikes.json); everything else is drawn here: the
night with its brocade lattice, the window's neon frame in UI-11's two inks (Presence teal outside, Low magenta inside)
with SAT seeds at its corners, the ripples and the glows.

Everything is laid out on a 1024-unit canvas, origin at the centre, y up, and drawn at any pixel size from signed
distances (antialiased over one pixel); the renders are filtered down to each size. Colours are linear; glows are
gaussian blurs (FFT) of what emits them."""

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


# UI-11 tokens (UITheme).
VOID = hex_colour("05070C")
NIGHT = hex_colour("0C1C2B")
TEAL = hex_colour("39F5E0")      # Presence
MAGENTA = hex_colour("FF2E97")   # Low
INK = hex_colour("DBF5F1")

# The window and its frame.
WINDOW_R = 352.0         # PEJEL's outer half-diagonal: the window's edge
FRAME_STROKE = 16.0
INNER_R = 318.0          # the inner magenta line, inside the window
INNER_STROKE = 5.0
SEED_R = 27.0            # the SAT seeds at the corners
SEED_AT = 404.0
# The renders on the canvas: their width, and where the two strikes' midpoint lands.
RENDER_WIDTH = 960.0
STRIKE_AT = (0.0, -36.0)
RIPPLES = ((0.75, 0.85), (1.4, 0.5), (2.05, 0.25))  # (radius in 5 cm rings, strength)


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
        """Gaussian blur, sigma in canvas units, zero outside the image; a may have trailing channels."""
        s = sigma / self.px
        pad = int(math.ceil(3.0 * s)) + 1
        widths = [(pad, pad), (pad, pad)] + [(0, 0)] * (a.ndim - 2)
        padded = np.pad(a, widths)
        fy = np.fft.fftfreq(padded.shape[0])[:, None]
        fx = np.fft.rfftfreq(padded.shape[1])[None, :]
        kernel = np.exp(-2.0 * math.pi ** 2 * s * s * (fx * fx + fy * fy))
        if a.ndim == 3:
            kernel = kernel[..., None]
        out = np.fft.irfft2(np.fft.rfft2(padded, axes=(0, 1)) * kernel, s=padded.shape[:2], axes=(0, 1))
        return np.clip(out[pad:-pad, pad:-pad], 0.0, None)


# ---------------------------------------------------------------- distances (canvas units, negative inside)

def rhombus(x, y, r):
    return (np.abs(x) + np.abs(y) - r) / math.sqrt(2.0)


def stroke(d, width):
    return np.abs(d) - width * 0.5


def smoothstep(e0, e1, v):
    t = np.clip((v - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


# ---------------------------------------------------------------- the renders

class Render:
    """A layer rendered by AppIconRenderer: premultiplied linear RGBA (rows from the top) and where it sits."""

    def __init__(self, srgb_rgba, strikes):
        """srgb_rgba: the PNG's values (H x W x 4, 0..1, sRGB colour, straight alpha); strikes: Strikes.json's list."""
        alpha = np.clip(srgb_rgba[..., 3:4].astype(np.float64), 0.0, 1.0)
        self.image = np.concatenate([srgb_to_linear(srgb_rgba[..., :3]) * alpha, alpha], axis=2)
        u = sum(s["u"] for s in strikes) / len(strikes)
        v = sum(s["v"] for s in strikes) / len(strikes)
        self.ox = STRIKE_AT[0] - (u - 0.5) * RENDER_WIDTH
        self.oy = STRIKE_AT[1] + (v - 0.5) * RENDER_WIDTH
        self._levels = {}

    def to_canvas(self, u, v):
        return (u - 0.5) * RENDER_WIDTH + self.ox, (0.5 - v) * RENDER_WIDTH + self.oy

    def _level(self, factor):
        """The image box-filtered down by an integer factor (premultiplied, so edges average correctly)."""
        if factor not in self._levels:
            h, w = self.image.shape[:2]
            h2, w2 = h // factor, w // factor
            self._levels[factor] = self.image[:h2 * factor, :w2 * factor].reshape(h2, factor, w2, factor, 4).mean(axis=(1, 3))
        return self._levels[factor]

    def sample(self, canvas):
        """The layer drawn on the canvas (premultiplied rgba), filtered to the canvas' pixel size."""
        source_px = self.image.shape[1] / RENDER_WIDTH * canvas.px  # source pixels per canvas pixel
        factor = max(1, int(source_px / 1.5))
        image = self._level(factor)
        h, w = image.shape[:2]
        u = (canvas.x - self.ox) / RENDER_WIDTH + 0.5
        v = 0.5 - (canvas.y - self.oy) / RENDER_WIDTH
        fx, fy = u * w - 0.5, v * h - 0.5
        x0, y0 = np.floor(fx).astype(int), np.floor(fy).astype(int)
        tx, ty = (fx - x0)[..., None], (fy - y0)[..., None]
        out = np.zeros(canvas.x.shape + (4,))
        for dy, wy in ((0, 1.0 - ty), (1, ty)):
            for dx, wx in ((0, 1.0 - tx), (1, tx)):
                xs, ys = x0 + dx, y0 + dy
                inside = (xs >= 0) & (xs < w) & (ys >= 0) & (ys < h)
                taps = image[np.clip(ys, 0, h - 1), np.clip(xs, 0, w - 1)] * inside[..., None]
                out += taps * wx * wy
        return out

    def extent(self):
        """The farthest the layer's solid pixels reach from the canvas' centre (canvas units)."""
        level = self._level(8)
        ys, xs = np.nonzero(level[..., 3] > 0.5)
        h, w = level.shape[:2]
        x, y = self.to_canvas((xs + 0.5) / w, (ys + 0.5) / h)
        return float(np.max(np.hypot(x, y))) if xs.size else 0.0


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

    def over(self, rgba):
        """A premultiplied rgba image over what's there."""
        a = np.clip(rgba[..., 3], 0.0, 1.0)
        self.c = rgba[..., :3] + self.c * (1.0 - a[..., None])
        self.a = a + self.a * (1.0 - a)

    def glow(self, light):
        """Light added over what's there (premultiplied rgb), with as much coverage as its brightest channel."""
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


def bloom(canvas, premultiplied, threshold, mask=None):
    """The light that blooms off a render's brightest parts (its LED lines, the struck bars, the mallets' rims)."""
    rgb = premultiplied[..., :3]
    lum = rgb.max(axis=2)
    bright = rgb * (np.clip((lum - threshold) / (1.0 - threshold), 0.0, 1.0) / np.maximum(lum, 1e-6))[..., None]
    if mask is not None:
        bright = bright * mask[..., None]
    return canvas.blur(bright, 5.0) * 0.6 + canvas.blur(bright, 22.0) * 0.12


def emblem(canvas, marimba, mallets, strikes):
    """The emblem as a layer with coverage: the window onto the marimba, its ripples, its frame and the mallets."""
    x, y = canvas.x, canvas.y
    layer = Layer(canvas)
    edge = rhombus(x, y, WINDOW_R)
    window = canvas.cover(edge)

    # The frame's shadow on the night around it.
    layer.paint(VOID, canvas.blur(canvas.cover(edge - FRAME_STROKE * 0.5), 26.0) * 0.85 * (1.0 - window))

    # The window: the night behind the marimba, the render over it, darkened toward the frame.
    content = marimba.sample(canvas)
    backing = NIGHT * 0.5
    colour = content[..., :3] + backing[None, None, :] * (1.0 - content[..., 3:4])
    inset = -edge  # distance inside the window
    colour = colour * (0.5 + 0.5 * smoothstep(0.0, 90.0, inset))[..., None]
    layer.paint(colour, window)
    layer.glow(bloom(canvas, content, 0.8, window))

    # The ripples: rings spreading from each strike over the bars, in the struck note's colour.
    rings = np.zeros(canvas.x.shape + (3,))
    for strike in strikes:
        sx, sy = marimba.to_canvas(strike["u"], strike["v"])
        rx, ry = strike["ru"] * RENDER_WIDTH, strike["rv"] * RENDER_WIDTH
        note = hex_colour(strike["colour"])
        for k, strength in RIPPLES:
            d = (np.hypot((x - sx) / (rx * k), (y - sy) / (ry * k)) - 1.0) * min(rx, ry) * k
            line = canvas.cover(stroke(d, 3.0))
            rings = rings + note[None, None, :] * ((line * 0.9 + canvas.blur(line, 4.0) * 0.45) * strength)[..., None]
    layer.glow(rings * window[..., None])

    # The frame: PEJEL's outer outline in teal on the window's edge, the inner in magenta, a seed at each corner.
    outer = canvas.cover(stroke(edge, FRAME_STROKE))
    inner = canvas.cover(stroke(rhombus(x, y, INNER_R), INNER_STROKE))
    seeds = np.zeros_like(x)
    seed_cores = np.zeros_like(x)
    for sx, sy in ((0.0, SEED_AT), (0.0, -SEED_AT), (SEED_AT, 0.0), (-SEED_AT, 0.0)):
        seeds = np.maximum(seeds, canvas.cover(rhombus(x - sx, y - sy, SEED_R)))
        seed_cores = np.maximum(seed_cores, canvas.cover(rhombus(x - sx, y - sy, SEED_R * 0.42)))
    teal_lines = np.maximum(outer, seeds - seed_cores)
    # The tubes' glow falls on the night around the window, barely on the marimba inside it (it would wash it out).
    spill = 1.0 - 0.9 * smoothstep(0.0, 24.0, inset)
    wide = canvas.blur(teal_lines, 56.0) * 0.5 * (1.0 - 0.95 * window)
    near = canvas.blur(teal_lines, 14.0) * 0.85 * spill
    layer.glow(TEAL[None, None, :] * (wide + near)[..., None])
    layer.glow(MAGENTA[None, None, :] * (canvas.blur(inner, 10.0) * 0.6 * spill)[..., None])
    layer.paint(TEAL * 0.55 + INK * 0.45, outer)
    layer.paint(TEAL, seeds)
    layer.paint(MAGENTA * 0.7 + INK * 0.3, seed_cores)
    layer.paint(MAGENTA, inner)

    # The mallets, breaking out of the window: their shadow on what's behind them outside it, then the render.
    held = mallets.sample(canvas)
    shadow = canvas.blur(np.roll(held[..., 3], int(round(18.0 / canvas.px)), axis=0), 14.0)
    layer.paint(VOID, shadow * 0.75 * (1.0 - window))
    layer.over(held)
    layer.glow(bloom(canvas, held, 0.85))
    return layer


def emblem_extent(mallets):
    """The emblem's farthest reach from the centre (its glow aside): the seeds' tips or the mallets' ends."""
    return max(SEED_AT + SEED_R, mallets.extent())


def tonemap(c):
    """Rolls highlights off above 0.8 so the glows' cores don't clip flat."""
    knee = 0.8
    over = np.maximum(c - knee, 0.0)
    return np.where(c > knee, knee + (1.0 - knee) * (1.0 - np.exp(-over / (1.0 - knee))), c)


def flat(size, marimba, mallets, strikes):
    """The full icon, opaque (rgb, linear)."""
    canvas = Canvas(size)
    layer = emblem(canvas, marimba, mallets, strikes)
    return tonemap(background(canvas) * (1.0 - layer.a[..., None]) + layer.c)


SAFE_ZONE = 66.0 / 108.0  # Android adaptive icons: the inner 66 dp of the 108 dp layer is never masked


def adaptive_background(size):
    return tonemap(background(Canvas(size)))


def adaptive_foreground(size, marimba, mallets, strikes):
    """The emblem alone (rgba, straight linear rgb), scaled so its solid parts fit the safe zone's circle."""
    scale = SAFE_ZONE * 0.5 * REF / emblem_extent(mallets)
    canvas = Canvas(size, scale)
    layer = emblem(canvas, marimba, mallets, strikes)
    colour = tonemap(layer.c) / np.maximum(layer.a, 1e-6)[..., None]
    return np.concatenate([np.clip(colour, 0.0, 1.0), np.clip(layer.a, 0.0, 1.0)[..., None]], axis=2), scale
