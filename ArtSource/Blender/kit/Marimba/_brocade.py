"""Chiapas brocade for the marimba (GM-11b), drawn with numpy. Not an asset: build_all hashes it into the Marimba assets.

The symbols come from the Tzotzil and Tzeltal brocade catalogue in Walter S. Morris Jr., "Diseño e iconografía de
Chiapas: geometrías de la imaginación" (plate numbers in brackets):
- The frieze along the back board follows the human's reference band, turned to run along the frieze. Three zigzag
  lines run along each side (BE CHON, the serpent's path [211-218]); the innermost ones meet at the middle and enclose a
  chain of rhombi, each a PEJEL, the world [140-155]: a center rhombus, an axis through it with a rhombus at each end,
  rhombi on the other axis and four spirals, turning both ways. Against the borders, between the zigzags' points: a
  fork, a pair of spirals and a small rhombus.
- The emblem is XOCOM BALUMIL, the sides of the Earth [176]: the same PEJEL inside three rhombi; East and West joined
  to it on the vertical axis, North and South apart on the horizontal; SAT seeds [001-014] in the corners.
- The display is C'ANALETIC, the starry sky [054]: stars over a double zigzag, the water and the serpent's path.
- The status LEDs are eight SAT seeds. The mallets' grips are woven: on each half of a grip, rings of seeds between
  a PEPEN, a PEJEL and a toad (XPOCOC [466-467]), or a star (C'ANALJ'NAL [050-053]), a PEPEN and a PEJEL.
Every pattern is drawn white first, in named layers, and coloured afterwards (the COLOURS tables): red first, with
green, blue and yellow, as the weavers do. The inlays are line art (as in the reference); the grips are woven on a
grid, every row a float of weft."""

import numpy as np

# ---------------------------------------------------------------- colours

RED = (1.00, 0.03, 0.04)
WINE = (0.50, 0.00, 0.06)
GREEN = (0.06, 0.62, 0.12)
BLUE = (0.04, 0.20, 0.95)
YELLOW = (1.00, 0.56, 0.02)
WHITE = (1.00, 1.00, 1.00)

# ---------------------------------------------------------------- the frieze (mm; x along the frieze, y up)

TILE_MM = (190.0, 54.0)       # one tile along the frieze (= MarimbaEmissive's FRIEZE tile and height)
RHOMBI = 4                    # PEJEL rhombi per tile
STEP = TILE_MM[0] / RHOMBI    # 47.5 mm between rhombi
BORDER = (25.5, 27.0)         # the border lines, from their inner edge to the frieze's edge
ZIGZAGS = ((25.3, 8.0), (21.3, 4.0), (17.3, 0.0))   # each side's zigzags, outer to inner: y at a rhombus, y between two
HALF_ZIGZAG = 0.50            # half a zigzag line's width
HALF_FIGURE = 0.38            # half a figure line's width

# The PEJEL in each rhombus, in fractions of its half sizes (a along the axis through it, c across), from the reference.
CENTER = (0.154, 0.176)                       # the center rhombus's half sizes (a, c)
ENDS = (0.582, 0.163, 0.176)                  # the axis rhombi: center a, half sizes (a, c)
AXIS = (0.154, 0.419)                         # the axis from the center rhombus to an end rhombus (a)
SIDES = (0.613, 0.168, 0.181)                 # the rhombi across: center c, half sizes (a, c)
NODE = (0.176, 0.265)                         # the bar from the center rhombus to where two spirals branch (c)
SPIRAL = ((0.0, 0.265), (0.245, 0.525), (0.469, 0.304), (0.245, 0.088), (0.119, 0.216), (0.266, 0.333))  # (a, c)

# Against a border, between two zigzag points, in fractions of the space (a along, c' in from the border): a fork from
# the border, a bar, and a spiral each way from the bar; a small rhombus beside them.
FORK = ((0.141, 0.0), (0.0, 0.112))           # (a, c')
BAR = (0.112, 0.196)                          # c'
SIDE_SPIRAL = ((0.0, 0.196), (0.261, 0.467), (0.472, 0.252), (0.261, 0.037), (0.120, 0.168), (0.239, 0.280))  # (a, c')
SIDE_RHOMBUS = (0.542, 0.187, 0.182)          # center c', half sizes (a, c')

# The colours of the frieze's layers, in drawing order; the rhombi alternate two variants (0 and 1).
FRIEZE_COLOURS = {
    "border": RED,
    "zigzag_outer": RED, "zigzag_middle": YELLOW, "zigzag_inner": RED,
    "corner_spirals": WINE, "corner_rhombus": YELLOW,
    "center0": RED, "axis0": YELLOW, "sides0": BLUE, "spirals0": GREEN,
    "center1": RED, "axis1": YELLOW, "sides1": GREEN, "spirals1": BLUE,
}


class Drawing:
    """Line art in mm around the canvas center (y up), stroke by stroke in named layers; drawn white, coloured later.
    With `wrap`, strokes past the left or right edge come back on the other side (a tile)."""

    def __init__(self, width_mm, height_mm, wrap=False):
        self.size = (width_mm, height_mm)
        self.wrap = wrap
        self.layers = {}

    def line(self, layer, points, half):
        self.layers.setdefault(layer, []).append((list(points), half))

    def rhombus(self, layer, cx, cy, ax, ay, half):
        self.line(layer, [(cx - ax, cy), (cx, cy + ay), (cx + ax, cy), (cx, cy - ay), (cx - ax, cy)], half)

    def cross_head(self, layer, cx, cy, arm, half):
        self.line(layer, [(cx - arm, cy), (cx + arm, cy)], half)
        self.line(layer, [(cx, cy - arm), (cx, cy + arm)], half)

    def coverage(self, width, height):
        """{layer: coverage of shape (height, width)}, row 0 at the bottom, antialiased over about a pixel."""
        w_mm, h_mm = self.size
        mm_x, mm_y = w_mm / width, h_mm / height
        aa = 0.5 * (mm_x + mm_y)
        xs = (np.arange(width) + 0.5) * mm_x - w_mm * 0.5
        ys = (np.arange(height) + 0.5) * mm_y - h_mm * 0.5
        shifts = (-w_mm, 0.0, w_mm) if self.wrap else (0.0,)
        result = {}
        for layer, strokes in self.layers.items():
            cover = np.zeros((height, width))
            for points, half in strokes:
                reach = half + aa
                for (x0, y0), (x1, y1) in zip(points[:-1], points[1:]):
                    j0 = max(0, int((min(y0, y1) - reach + h_mm * 0.5) / mm_y))
                    j1 = min(height, int((max(y0, y1) + reach + h_mm * 0.5) / mm_y) + 2)
                    for shift in shifts:
                        i0 = max(0, int((min(x0, x1) + shift - reach + w_mm * 0.5) / mm_x))
                        i1 = min(width, int((max(x0, x1) + shift + reach + w_mm * 0.5) / mm_x) + 2)
                        if i0 >= i1 or j0 >= j1:
                            continue
                        px, py = np.meshgrid(xs[i0:i1], ys[j0:j1])
                        d = segment_distance(px, py, x0 + shift, y0, x1 + shift, y1)
                        window = cover[j0:j1, i0:i1]
                        np.maximum(window, np.clip(0.5 + (half - d) / aa, 0.0, 1.0), out=window)
            result[layer] = cover
        return result


def segment_distance(px, py, x0, y0, x1, y1):
    dx, dy = x1 - x0, y1 - y0
    length = dx * dx + dy * dy
    t = np.clip(((px - x0) * dx + (py - y0) * dy) / length, 0.0, 1.0) if length > 0.0 else 0.0
    return np.hypot(px - (x0 + t * dx), py - (y0 + t * dy))


def paint(drawing, width, height, colours, white=False):
    """The drawing's layers composited in `colours` order ({layer: rgb}; all white when `white`): (glow, coverage) of
    shapes (height, width, 3) and (height, width), row 0 at the bottom; the glow is premultiplied by coverage."""
    covers = drawing.coverage(width, height)
    glow = np.zeros((height, width, 3))
    coverage = np.zeros((height, width))
    for layer, rgb in colours.items():
        if layer not in covers:
            continue
        c = covers[layer]
        glow = glow * (1.0 - c[..., None]) + np.array(WHITE if white else rgb) * c[..., None]
        coverage = 1.0 - (1.0 - coverage) * (1.0 - c)
    missing = set(covers) - set(colours)
    if missing:
        raise ValueError(f"layers without a colour: {sorted(missing)}")
    return glow, coverage


def pejel(drawing, place, variant, half=HALF_FIGURE):
    """The world (PEJEL) of the reference: place(a, c) -> (x, y) maps fractions of the rhombus's half sizes (a along the
    axis through it, c across) to the drawing."""
    def poly(layer, points):
        drawing.line(f"{layer}{variant}", [place(a, c) for a, c in points], half)

    def rhombus(layer, a0, c0, ha, hc):
        poly(layer, [(a0 - ha, c0), (a0, c0 + hc), (a0 + ha, c0), (a0, c0 - hc), (a0 - ha, c0)])

    rhombus("center", 0.0, 0.0, *CENTER)
    for s in (1.0, -1.0):
        poly("axis", [(s * AXIS[0], 0.0), (s * AXIS[1], 0.0)])
        rhombus("axis", s * ENDS[0], 0.0, ENDS[1], ENDS[2])
        rhombus("sides", 0.0, s * SIDES[0], SIDES[1], SIDES[2])
        poly("center", [(0.0, s * NODE[0]), (0.0, s * NODE[1])])
        for sa in (1.0, -1.0):
            poly("spirals", [(sa * a, s * c) for a, c in SPIRAL])


def frieze_drawing():
    d = Drawing(*TILE_MM, wrap=True)
    w, h = TILE_MM
    for sy in (1.0, -1.0):
        d.line("border", [(-w, sy * (BORDER[0] + BORDER[1]) * 0.5), (w, sy * (BORDER[0] + BORDER[1]) * 0.5)],
               (BORDER[1] - BORDER[0]) * 0.5)
        for name, (at_rhombus, between) in zip(("zigzag_outer", "zigzag_middle", "zigzag_inner"), ZIGZAGS):
            points = []
            for k in range(RHOMBI + 1):
                x = -w * 0.5 + k * STEP
                points += [(x, sy * between), (x + STEP * 0.5, sy * at_rhombus)]
            d.line(name, points[:-1], HALF_ZIGZAG)
    half_a, half_c = STEP * 0.5, ZIGZAGS[2][0]
    depth = BORDER[0] - ZIGZAGS[0][1]                 # from the border in to the outer zigzag's points
    for k in range(RHOMBI):
        x = -w * 0.5 + (k + 0.5) * STEP
        pejel(d, lambda a, c, x=x: (x + a * half_a, c * half_c), k % 2)
        xj = -w * 0.5 + k * STEP                       # between two rhombi, against each border
        for sy in (1.0, -1.0):
            def at(a, c, xj=xj, sy=sy):
                return xj + a * half_a, sy * (BORDER[0] - c * depth)
            for sa in (1.0, -1.0):
                d.line("corner_spirals", [at(sa * a, c) for a, c in FORK], HALF_FIGURE)
                d.line("corner_spirals", [at(sa * a, c) for a, c in SIDE_SPIRAL], HALF_FIGURE)
            d.line("corner_spirals", [at(0.0, BAR[0]), at(0.0, BAR[1])], HALF_FIGURE)
            c0, ha, hc = SIDE_RHOMBUS
            d.line("corner_rhombus", [at(-ha, c0), at(0.0, c0 + hc), at(ha, c0), at(0.0, c0 - hc), at(-ha, c0)],
                   HALF_FIGURE)
    return d


def draw(width, height, white=False):
    """The frieze tile at width x height pixels: (glow, coverage) as paint() returns them."""
    return paint(frieze_drawing(), width, height, FRIEZE_COLOURS, white)


# ---------------------------------------------------------------- the emblem (mm on its 130 mm disc)

EMBLEM_MM = 130.0
EMBLEM_PEJEL = (24.0, 33.0)    # the PEJEL rhombus's half sizes (across, along its vertical axis)
EMBLEM_OUTLINES = (1.0, 1.12, 1.24)
EMBLEM_COLOURS = {
    "outline0": RED, "outline1": YELLOW, "outline2": RED,
    "east_west": YELLOW, "north_south": GREEN, "seeds": WINE, "seed_heads": YELLOW,
    "center0": RED, "axis0": YELLOW, "sides0": BLUE, "spirals0": GREEN,
}


def emblem_drawing():
    d = Drawing(EMBLEM_MM, EMBLEM_MM)
    hc, ha = EMBLEM_PEJEL
    pejel(d, lambda a, c: (c * hc, a * ha), 0, 0.55)
    for k, scale in enumerate(EMBLEM_OUTLINES):
        d.rhombus(f"outline{k}", 0.0, 0.0, hc * scale, ha * scale, 0.65)
    top = ha * EMBLEM_OUTLINES[-1]
    for s in (1.0, -1.0):
        # East and West, joined to the world on the vertical axis.
        d.line("east_west", [(0.0, s * top), (0.0, s * (top + 1.6))], 0.55)
        d.rhombus("east_west", 0.0, s * (top + 8.6), 5.5, 7.0, 0.55)
        d.cross_head("east_west", 0.0, s * (top + 8.6), 1.8, 0.55)
        # North and South, apart from it on the horizontal axis.
        d.rhombus("north_south", s * (hc * EMBLEM_OUTLINES[-1] + 9.5), 0.0, 6.0, 5.0, 0.55)
        d.cross_head("north_south", s * (hc * EMBLEM_OUTLINES[-1] + 9.5), 0.0, 1.6, 0.55)
        for t in (1.0, -1.0):
            d.rhombus("seeds", s * 30.0, t * 33.0, 4.2, 4.6, 0.5)
            d.cross_head("seed_heads", s * 30.0, t * 33.0, 1.4, 0.5)
    return d


def draw_emblem(size, white=False):
    """The emblem at size x size pixels: (glow, coverage) as paint() returns them."""
    return paint(emblem_drawing(), size, size, EMBLEM_COLOURS, white)


# ---------------------------------------------------------------- the display and the status LEDs

DISPLAY_MM = (160.0, 60.0)
DISPLAY_COLOURS = {"frame": RED, "water": BLUE, "water_light": GREEN, "stars": YELLOW, "star_heads": RED}


def display_drawing():
    """C'ANALETIC: stars reflected in the water; the double zigzag is the water and the serpent's path."""
    w, h = DISPLAY_MM
    d = Drawing(w, h)
    d.line("frame", [(-w / 2 + 3, -h / 2 + 3), (w / 2 - 3, -h / 2 + 3), (w / 2 - 3, h / 2 - 3), (-w / 2 + 3, h / 2 - 3),
                     (-w / 2 + 3, -h / 2 + 3)], 0.7)
    period, amplitude = 18.0, 5.0
    count = 8
    x0 = -period * count / 2
    for layer, dy in (("water", 1.8), ("water_light", -1.8)):
        d.line(layer, [(x0 + k * period / 2, dy + (amplitude if k % 2 else -amplitude)) for k in range(2 * count + 1)],
               0.6)
    for k in range(count):
        x = x0 + (k + 0.5) * period
        y = 16.0 if k % 2 == 0 else -16.0
        d.rhombus("stars", x, y, 4.5, 5.5, 0.55)
        d.cross_head("star_heads", x, y, 1.8, 0.55)
        for sx in (1.0, -1.0):                         # the stars' twinkle
            d.line("stars", [(x + sx * 6.5, y), (x + sx * 8.0, y)], 0.5)
    return d


def draw_display(width, height, white=False):
    return paint(display_drawing(), width, height, DISPLAY_COLOURS, white)


STATUS_MM = (160.0, 24.0)
STATUS_COLOURS = {"seeds": WHITE}    # white: the StatusLeds row tints them (teal)


def status_drawing():
    """Eight SAT seeds, the lamps: a rhombus around a cross head."""
    w, h = STATUS_MM
    d = Drawing(w, h)
    for k in range(8):
        x = -w / 2 + (k + 0.5) * w / 8
        d.rhombus("seeds", x, 0.0, 6.0, 8.0, 0.9)
        d.cross_head("seeds", x, 0.0, 2.6, 0.9)
    return d


def draw_status(width, height, white=False):
    return paint(status_drawing(), width, height, STATUS_COLOURS, white)


# ---------------------------------------------------------------- the mallets' woven grips (cells)

# Each half of a grip's circumference is a panel: GRIP_PANEL cells around (black borders on its edges, where the two
# halves meet) by cells along the grip, about 0.9 mm each; the hardware sheet's woven band holds the two side by side.
GRIP_PANEL = (31, 103)
GRIP_GROUND = (0.40, 0.025, 0.03)            # the cloth: red cotton
BLACK, GOLD, CREAM, LEAF, INDIGO = range(5)
GRIP_THREADS = [                             # albedo of the brocade threads, by index
    (0.025, 0.020, 0.020),
    (0.80, 0.56, 0.08),
    (0.80, 0.77, 0.70),
    (0.10, 0.42, 0.14),
    (0.07, 0.16, 0.55),
]
ROW_GAP = 0.18                               # the gap under each row of weft, as a fraction of a row


def mirrored(radius_x, radius_y, paint, both=True):
    """The cells of a figure symmetric about its vertical axis (and its horizontal one when `both`): paint(x, y) gives
    the colour of a cell with x >= 0 (and y >= 0), or None."""
    cells = {}
    for y in range(0 if both else -radius_y, radius_y + 1):
        for x in range(radius_x + 1):
            colour = paint(x, y)
            if colour is not None:
                for sy in {y, -y} if both else {y}:
                    for sx in {x, -x}:
                        cells[(sx, sy)] = colour
    return cells


def in_bands(a, b, bands):
    """Whether diagonal coordinates (a = y - x, b = y + x) lie in one of `bands`, rectangles (a0, a1, b0, b1)."""
    return any(a0 <= a <= a1 and b0 <= b <= b1 for a0, a1, b0, b1 in bands)


def cross_head(x, y, arm=1):
    return (x == 0 and abs(y) <= arm) or (y == 0 and abs(x) <= arm)


def woven_world(radius, frame, side_a, side_b, core):
    """PEJEL, the four sides of the world [086-087]: the world rhombus, its frame and X lattice, a ring around a cross
    head in each of its four rhombi."""
    centre, half = radius // 2, radius // 2 - 2

    def paint(x, y):
        d = x + y
        if d > radius:
            return None
        if d >= radius - 1 or abs(x - y) <= 1:
            return core if d <= 1 else frame
        dd, colour = (abs(x - centre) + y, side_a) if x > y else (x + abs(y - centre), side_b)
        if half - 2 <= dd <= half - 1:
            return colour
        return core if dd <= 1 else None

    return mirrored(radius, radius, paint)


# PEPEN's top-right spiral in diagonal coordinates: the center rhombus's lower-right side runs on past its corner, then
# turns up-left, down-left, down-right and up-right, and hooks in.
WOVEN_SPIRAL = ((-7, -6, 7, 20), (-7, 4, 19, 20), (3, 4, 11, 20), (-3, 4, 11, 12), (-3, -2, 11, 16), (-3, 0, 15, 16))


def woven_butterfly(wing, ring, core):
    """PEPEN, the butterfly [160-162]: a rhombus on its axis, its sides running past its corners into four spirals."""
    def paint(x, y):
        a, b, d = y - x, y + x, x + y
        if 6 <= d <= 7 or in_bands(a, b, WOVEN_SPIRAL) or (x <= 1 and 8 <= y <= 14):
            return wing
        if d == 3:
            return ring
        return core if d <= 1 else None

    return mirrored(14, 14, paint)


def woven_star(rays, rings, core):
    """C'ANALJ'NAL and CH'IX [050-058]: a cross head inside line rhombi (`rings`: {distance: colour}); rays at the
    points and the middle of the sides, the twinkling dots between."""
    inner = max(rings) + 2

    def paint(x, y):
        a, b, d = y - x, y + x, x + y
        if cross_head(x, y):
            return core
        if d in rings:
            return rings[d]
        if not inner <= d <= 14:
            return None
        if min(abs(a), abs(b)) >= inner or min(abs(a), abs(b)) <= 1 or a % 2 == 0:
            return rays
        return None

    return mirrored(14, 14, paint)


# XPOCOC's right half in diagonal coordinates: the arm rising from where the limbs cross, the leg falling to the right,
# and its foot turning up, back and in.
WOVEN_TOAD = ((-4, -3, -4, 24), (-17, 0, -4, -3), (-17, -16, -4, 5), (-17, -10, 4, 5), (-11, -10, 1, 5))


def woven_toad(body, head, core):
    """XPOCOC, the toad [466-467]: a head rhombus with a cross head over crossed limbs whose feet turn in."""
    def paint(x, y):
        dh = x + abs(y - 6)
        if 4 <= dh <= 5:
            return head
        if cross_head(x, y - 6):
            return core
        if in_bands(y - x, y + x, WOVEN_TOAD):
            return body
        return None

    return mirrored(14, 14, paint, both=False)


def woven_seed(radius, ring, core):
    """SAT, the seed and the eye [001-014]: a rhombus around a point."""
    return mirrored(radius, radius, lambda x, y: ring if x + y == radius else core if x + y == 0 else None)


# Each panel from the knob to the head: a ring of seeds, then a figure, three times (x across the panel, y along).
GRIP_FIGURES = (
    (lambda: woven_butterfly(CREAM, GOLD, INDIGO), lambda: woven_world(14, GOLD, LEAF, INDIGO, CREAM),
     lambda: woven_toad(LEAF, GOLD, CREAM)),
    (lambda: woven_star(CREAM, {3: LEAF, 5: LEAF, 7: GOLD, 8: GOLD}, GOLD),
     lambda: woven_butterfly(GOLD, CREAM, LEAF), lambda: woven_world(14, CREAM, INDIGO, LEAF, GOLD)),
)


def grip_ink():
    """The two panels side by side (rows around the grip, columns along it), row 0 on a border."""
    around, along = GRIP_PANEL
    ink = np.full((around, 2 * along), -1, dtype=np.int16)
    half = around // 2

    def put(panel, cells, cy):
        for (x, y), colour in cells.items():
            if -half <= x <= half and 0 <= cy + y < along:
                ink[half + x, panel * along + cy + y] = colour

    for panel, figures in enumerate(GRIP_FIGURES):
        columns = slice(panel * along, (panel + 1) * along)
        ink[0, columns] = ink[around - 1, columns] = BLACK
        for k, make in enumerate(figures):
            ring = 2 + 34 * k
            for n, x in enumerate(range(-12, 13, 6)):
                seed = woven_seed(2, GOLD if n % 2 else CREAM, INDIGO)
                put(panel, {(x + dx, dy): c for (dx, dy), c in seed.items()}, ring)
            put(panel, make(), ring + 17)
    return ink


def draw_grip(width, height, white=False):
    """The grips' woven band at width x height pixels: (albedo, coverage), row 0 at the bottom. Each row of cells is a
    float of weft, continuous along the grip, a thin gap under it; supersampled for antialiasing."""
    ink = grip_ink()
    rows, cols = ink.shape
    s = 4
    fx = (np.arange(width * s) + 0.5) / (width * s) * cols
    fy = (np.arange(height * s) + 0.5) / (height * s) * rows
    i = np.minimum(fx.astype(int), cols - 1)
    j = np.minimum(fy.astype(int), rows - 1)
    in_row = np.abs(fy - j - 0.5) < 0.5 - ROW_GAP * 0.5
    cells = ink[j[:, None], i[None, :]]
    covered = ((cells >= 0) & in_row[:, None]).astype(float)
    threads = np.array([WHITE if white else t for t in GRIP_THREADS])
    rgb = threads[np.maximum(cells, 0)] * covered[..., None] + np.array(GRIP_GROUND) * (1.0 - covered[..., None])
    coverage = covered.reshape(height, s, width, s).mean(axis=(1, 3))
    albedo = rgb.reshape(height, s, width, s, 3).mean(axis=(1, 3))
    return albedo, coverage
