"""Kiosco de Jovel's chandelier (PRD GM-35; the Kiosco feature, part 2; refined in the Kiosco realism feature, part 2),
after the standalone's: under the lantern at y 4.55, a turned gilt vase hung on an iron rod and a chain under a crown of
small scrolls; two tiers of S-scrolled gilt arms (eight, then six above), each curling into an eye at its root, a cast
leaf at its bend, a bobeche, a candle sleeve and a flame-shaped bulb; two swags of crystal beads between each pair of
lower arms with a pear drop where they meet; a cut teardrop under every arm, a ring of twelve under the vase and a great
faceted drop below. The crystals glow in the harmony's colour (the strongest pitch class).

Texture set: KioscoTrim (1024², kk.TRIM's bands, each tiling in u, canvas rows): black wire, dark varnished wood, the
café umbrellas' green canvas, the castillo's lashed cane, brushed steel, gilt brass, the stalls' striped awning (rosa
and cream), white painted metal. Every script maps its small parts onto these bands (`KPart.band(name, kk.TRIM)`).

Modules:
- Iron (AR_KioscoIron): the rod, the chain's links and the drops' wires.
- Gilt (AR_KioscoTrim, gilt band): the vase, the S-arms, the bobeches.
- Candles (AR_KioscoLamps, slot STEADY on the lens's dim stretch: the candle sleeves lit from within).
- Crystals (AR_KioscoCrystals glow, not lightmapped): the bead swags, the pear drops and the teardrops, vertex colour
  white (the material takes the harmony's colour).
- Flames (AR_KioscoLights glow, not lightmapped): the flame-shaped bulbs, vertex colour #ffcf7a (linear)."""

import math

import numpy as np

import _kiosco as kk
import _selva as selva
import nm_blender as nm

SEED = 6103
BUDGETS = {"Iron": 700, "Gilt": 9500, "Candles": 1400, "Crystals": 6000, "Flames": 1400}


def build(ctx):
    nm.reset_scene(SEED)
    trim_maps(ctx)
    K = kk.L_()["kiosk"]
    parts = Chandelier(K)
    entries = [kk.export(ctx, parts.iron, "Iron", BUDGETS["Iron"]),
               kk.export(ctx, parts.gilt, "Gilt", BUDGETS["Gilt"]),
               kk.export(ctx, parts.candle, "Candles", BUDGETS["Candles"]),
               kk.export(ctx, parts.crystal, "Crystals", BUDGETS["Crystals"], lightmapped=False),
               kk.export(ctx, parts.flame, "Flames", BUDGETS["Flames"], lightmapped=False)]
    kk.write_sidecar(ctx, entries, "KioscoTrim")


class Chandelier:
    """plaza.js's chandelier, part for part."""

    def __init__(self, K):
        self.iron = kk.KPart("Iron")
        self.gilt = kk.KPart("Gilt")
        self.candle = kk.KPart("Candles", uv=kk.lens_uv(dim=True))
        self.candle.slots = kk.LAMP_STEADY
        self.crystal = kk.KPart("Crystals", glow=True)
        self.flame = kk.KPart("Flames", glow=True)
        self.flame.slots = tuple(kk.lin("#ffcf7a"))
        cy = K["chandelierY"]
        self.iron.cyl([0.0, K["drumY"][0] - 0.05, 0.0], [0.0, cy + 0.55, 0.0], 0.01, 0.01, 6)
        for i in range(9):   # the chain: oval links, each turned a quarter from the last
            with self.iron.frame([0.0, cy + 0.6 + i * 0.07, 0.0], kk.qy(i * math.pi / 2)):
                self.iron.tube([[x, z * 1.6, 0.0] for x, _, z in kk.closed_circle(0.022, 6)], 0.005, 3)
        with self.gilt.band("gilt", kk.TRIM), self.gilt.frame([0.0, cy - 0.22, 0.0], kk.qx(-math.pi / 2)):
            self.gilt.lathe([(0, 0), (0.02, 0.004), (0.04, 0.015), (0.062, 0.04), (0.075, 0.08), (0.072, 0.12), (0.06, 0.17),
                             (0.04, 0.22), (0.032, 0.25), (0.042, 0.275), (0.05, 0.3), (0.066, 0.33), (0.075, 0.36),
                             (0.07, 0.395), (0.06, 0.42), (0.04, 0.46), (0.03, 0.5), (0.034, 0.53), (0.03, 0.56), (0.03, 0.62),
                             (0.045, 0.68), (0.038, 0.72), (0.02, 0.77)], 28)
        # The crown under the chain: a gilt ring with eight small scrolls curling up and out.
        with self.gilt.band("gilt", kk.TRIM):
            crown_y = cy + 0.56
            self.gilt.tube(kk.closed_circle(0.09, 24, crown_y), 0.008, 6)
            for k in range(8):
                a = k * kk.TAU / 8
                d = [math.cos(a), 0.0, math.sin(a)]
                to3d = kk.plane([0.0, 0.0, 0.0], d, [0.0, 1.0, 0.0])
                n = [-math.sin(a), 0.0, math.cos(a)]
                kk.bar2d(self.gilt, to3d, kk.scroll_path([(0.07, crown_y - 0.01), (0.1, crown_y + 0.02), (0.12, crown_y + 0.06)], 0.0,
                                                         0.02, 0.0, 1.1, 7), n, kk.rect(0.006, 0.01))
        for r, y, n, off in ((0.62, cy, 8, 0.0), (0.4, cy + 0.3, 6, 0.5)):
            for k in range(n):
                a = (k + off) * kk.TAU / n

                def at(rr, yy, a=a):
                    return [math.cos(a) * rr, yy, math.sin(a) * rr]
                with self.gilt.band("gilt", kk.TRIM):
                    self.gilt.tube(kk.spline([at(0.05, y - 0.04), at(r * 0.3, y - 0.13), at(r * 0.62, y - 0.1), at(r * 0.9, y - 0.01),
                                              at(r, y + 0.05)], 5), 0.011, 6)
                    # the arm's root curls into an eye, and a cast leaf sits at its bend
                    d = [math.cos(a), 0.0, math.sin(a)]
                    across = [-math.sin(a), 0.0, math.cos(a)]
                    to3d = kk.plane([0.0, 0.0, 0.0], d, [0.0, 1.0, 0.0])
                    kk.bar2d(self.gilt, to3d, kk.scroll_path([(r * 0.3, y - 0.13), (r * 0.18, y - 0.12), (r * 0.1, y - 0.09)], 0.0,
                                                             0.028, 0.0, 1.2, 8), across, kk.rect(0.012, 0.014))
                    self.gilt.double = True
                    kk.leaf(self.gilt, at(r * 0.62, y - 0.1), d, 0.022, 0.07, 0.6, 2, 3, 0.5)
                    self.gilt.double = False
                    with self.gilt.frame(at(r, y + 0.05), kk.qx(-math.pi / 2)):
                        self.gilt.lathe([(0, 0), (0.02, 0.0), (0.048, 0.004), (0.056, 0.012), (0.054, 0.02), (0.034, 0.024),
                                         (0.022, 0.03)], 12)
                # the candle sleeve with a drip at its rim, and its flame-shaped bulb
                with self.candle.frame(at(r, y + 0.075), kk.qx(-math.pi / 2)):
                    self.candle.lathe([(0.0, 0.0), (0.015, 0.0), (0.015, 0.08), (0.017, 0.088), (0.013, 0.095), (0.0, 0.096)], 12)
                with self.flame.frame(at(r, y + 0.172), kk.qx(-math.pi / 2)):
                    self.flame.lathe([(0.0, 0.0), (0.008, 0.008), (0.015, 0.024), (0.014, 0.04), (0.008, 0.056), (0.0, 0.07)], 8)
                self.drop(at(r, y - 0.005), 0.9)
        for k in range(8):   # two bead swags between each pair of lower arms, a pear drop where they meet
            a0, a1 = k * kk.TAU / 8, (k + 1) * kk.TAU / 8
            for rr, sag, beads, size in ((0.6, 0.13, 16, 0.01), (0.5, 0.22, 18, 0.008)):
                pts = kk.catenary([rr * math.cos(a0), cy + 0.02, rr * math.sin(a0)], [rr * math.cos(a1), cy + 0.02, rr * math.sin(a1)],
                                  sag, beads)
                for i, pt in enumerate(pts):
                    if 0 < i < beads:
                        self.crystal.octa(pt, size, (0.0, 0.0))
            pear = [0.6 * math.cos(a0), cy - 0.01, 0.6 * math.sin(a0)]
            with self.crystal.frame(kk.vadd(pear, [0.0, -0.05, 0.0]), kk.qx(-math.pi / 2)):
                self.crystal.lathe([(0, 0), (0.012, 0.01), (0.016, 0.022), (0.011, 0.038), (0.004, 0.048), (0, 0.05)], 8)
        for k in range(12):
            a = k * kk.TAU / 12
            self.drop([0.3 * math.cos(a), cy - 0.2, 0.3 * math.sin(a)], 1.1)
        self.drop([0.0, cy - 0.24, 0.0], 2.2)

    def drop(self, top, sc):
        """A cut teardrop on its wire: eight facets, a ring of facets at its widest, a point at the bottom."""
        self.iron.cyl(top, kk.vadd(top, [0.0, -0.02 * sc, 0.0]), 0.003, 0.003, 3)
        with self.crystal.frame(kk.vadd(top, [0.0, -0.1 * sc, 0.0]), kk.qx(-math.pi / 2), (sc, sc, sc)):
            self.crystal.lathe([(0, 0), (0.01, 0.004), (0.017, 0.012), (0.021, 0.026), (0.019, 0.04), (0.015, 0.052), (0.009, 0.066),
                                (0.004, 0.075), (0, 0.08)], 8)


# ---------------------------------------------------------------- the trim sheet


def trim_maps(ctx):
    """kk.TRIM's bands, each painted for its material and its tile (u = metres / tile across 1024 px), wrapping in u."""
    n = 1024
    albedo = np.zeros((n, n, 3))
    height = np.zeros((n, n))
    rough = np.zeros((n, n))
    metal = np.zeros((n, n))
    X = (np.arange(n) + 0.5) / n

    def rows(name):
        v0, v1, _, _ = kk.TRIM[name]
        return int(round(v0 * n)), int(round(v1 * n))

    def lin_hex(c):
        return np.array(kk.lin(c))

    def noise(h, seed, beta=3.0, low_cut=2.0, stretch=(1.0, 1.0)):
        return kk.noise((h, n), seed, beta=beta, low_cut=low_cut, stretch=stretch)

    # wire: black rubber, faintly glossy
    j0, j1 = rows("wire")
    h = j1 - j0
    t = (np.arange(h) + 0.5) / h
    roundness = np.sin(np.pi * t)[:, None] * np.ones((1, n))
    albedo[j0:j1] = 0.02 * (0.8 + 0.4 * noise(h, SEED + 1))[..., None]
    height[j0:j1] = 0.6 * roundness
    rough[j0:j1] = 0.6
    # wood: dark varnished wood, the grain along u, its rings' figure and the varnish's wear
    j0, j1 = rows("wood")
    h = j1 - j0
    grain = noise(h, SEED + 2, beta=2.6, low_cut=3.0, stretch=(1.0, 10.0))
    figure = 0.5 + 0.5 * np.sin(kk.TAU * (np.arange(h)[:, None] / h * 3.0 + 2.0 * grain))
    worn = selva.smoothstep(0.55, 0.75, noise(h, SEED + 3, beta=3.4))
    albedo[j0:j1] = lin_hex("#3b2618") * (0.75 + 0.35 * figure + 0.2 * (grain - 0.5))[..., None] * (1.0 + 0.25 * worn[..., None])
    height[j0:j1] = 0.12 * figure + 0.05 * (grain - 0.5)
    rough[j0:j1] = 0.45 + 0.3 * worn
    # canvas: the umbrellas' green weave (an 8-texel weave, so it doesn't shimmer), sun-faded in blotches
    j0, j1 = rows("canvas")
    h = j1 - j0
    yy, xx = np.meshgrid(np.arange(h), np.arange(n), indexing="ij")
    weave = 0.5 + 0.25 * np.cos(kk.TAU * xx / 8.0) * np.cos(kk.TAU * yy / 8.0)
    fade = selva.smoothstep(0.5, 0.8, noise(h, SEED + 4, beta=3.4))
    albedo[j0:j1] = lin_hex("#1d2a22") * (0.85 + 0.3 * weave + 0.4 * fade)[..., None]
    height[j0:j1] = 0.08 * weave
    rough[j0:j1] = 0.9
    # cane: tan cane with nodes three to a metre and lashing every node, darker toward the nodes
    j0, j1 = rows("cane")
    h = j1 - j0
    u_m = X * 1.0
    node = np.exp(-((((u_m * 3.0) % 1.0) - 0.5) / 0.02) ** 2)
    lash = ((((u_m * 3.0) % 1.0) > 0.53) & (((u_m * 3.0) % 1.0) < 0.6)).astype(float)
    t = (np.arange(h) + 0.5) / h
    fibre = noise(h, SEED + 5, beta=2.4, low_cut=4.0, stretch=(1.0, 12.0))
    albedo[j0:j1] = (lin_hex("#a88a52") * (0.85 + 0.2 * (fibre - 0.5))[..., None] * (1.0 - 0.35 * node[None, :, None])
                     * (1.0 - 0.45 * lash[None, :, None]))
    height[j0:j1] = 0.5 * np.sin(np.pi * t)[:, None] + 0.4 * node[None, :] + 0.2 * lash[None, :] + 0.05 * fibre
    rough[j0:j1] = 0.75 - 0.1 * node[None, :]
    # steel: brushed aluminium, streaks along u
    j0, j1 = rows("steel")
    h = j1 - j0
    brush = noise(h, SEED + 6, beta=2.2, low_cut=6.0, stretch=(1.0, 16.0))
    albedo[j0:j1] = np.array([0.62, 0.63, 0.65]) * (0.9 + 0.2 * brush)[..., None]
    height[j0:j1] = 0.04 * brush
    rough[j0:j1] = 0.38 + 0.1 * (brush - 0.5)
    metal[j0:j1] = 1.0
    # gilt: gold leaf over brass, a darker patina gathering in broad blotches, hammered faintly
    j0, j1 = rows("gilt")
    h = j1 - j0
    patina = selva.smoothstep(0.45, 0.75, noise(h, SEED + 7, beta=3.4))
    hammer = selva.blur(noise(h, SEED + 8, beta=2.6, low_cut=12.0), 1.5)
    albedo[j0:j1] = lin_hex("#c99a3a") * (1.0 - 0.35 * patina[..., None]) * (0.95 + 0.1 * hammer[..., None])
    height[j0:j1] = 0.05 * hammer
    rough[j0:j1] = 0.28 + 0.18 * patina
    metal[j0:j1] = 1.0
    # awning: eight stripes across a 1.1 m repeat, rosa mexicano and cream, sun-faded, a coarse weave
    j0, j1 = rows("awning")
    h = j1 - j0
    stripe = (np.floor(X * 8.0) % 2).astype(float)
    edge = np.abs(((X * 8.0) % 1.0) - 0.5)
    soft = selva.smoothstep(0.5, 0.47, edge)
    colour = lin_hex("#c8285e")[None, :] * stripe[:, None] + lin_hex("#f0e4cc")[None, :] * (1.0 - stripe[:, None])
    yy, xx = np.meshgrid(np.arange(h), np.arange(n), indexing="ij")
    weave = 0.5 + 0.25 * np.cos(kk.TAU * xx / 10.0) * np.cos(kk.TAU * yy / 10.0)
    fade = selva.smoothstep(0.4, 0.8, noise(h, SEED + 9, beta=3.2))
    albedo[j0:j1] = colour[None, :, :] * (0.9 + 0.15 * weave + 0.25 * fade)[..., None] * (0.85 + 0.15 * soft[None, :, None])
    height[j0:j1] = 0.08 * weave - 0.1 * (1.0 - soft[None, :])
    rough[j0:j1] = 0.85
    # white: white painted metal, a little chipped
    j0, j1 = rows("white")
    h = j1 - j0
    chips = kk.paint_chips((h, n), SEED + 10, coverage=0.04)
    albedo[j0:j1] = np.array([0.8, 0.78, 0.74]) * (1.0 - chips[..., None]) + chips[..., None] * np.array([0.15, 0.14, 0.13])
    height[j0:j1] = 0.12 * (1.0 - chips)
    rough[j0:j1] = 0.5 + 0.2 * chips
    metal[j0:j1] = 0.3 * chips
    texel = 1.0
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5)
    kk.save_set(ctx, "KioscoTrim", albedo, height, occlusion, np.clip(rough, 0.05, 1.0), metallic=metal, texel_mm=(texel, texel))
