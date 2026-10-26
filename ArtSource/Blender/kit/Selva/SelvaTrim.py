"""Selva industrial trim sheet (PRD 5.7, Phase 10): one 2048² PBR texture set (SelvaTrim: Albedo, ORM, Normal, Emissive)
shared by every hardware module of the Selva kit, after the reference demo's shared materials. The bands (_trim.py)
run the sheet's full width and tile in u; their top and bottom rows carry worn, brighter edges, so a box mapped across a
band reads bevelled. No meshes: the kits map onto it, and Unity builds AR_Industrial from it."""

import numpy as np

import _selva as selva
import _trim as trim
import nm_blender as nm

SEED = 3113
MAP = 2048


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    n = MAP
    albedo = np.zeros((n, n, 3), np.float32)
    emissive = np.zeros((n, n, 3), np.float32)
    height = np.zeros((n, n), np.float32)
    rough = np.full((n, n), 0.5, np.float32)
    metal = np.zeros((n, n), np.float32)
    noise = selva.spectral_noise((n, n), rng, beta=2.2, low_cut=4.0).astype(np.float32)
    fine = selva.spectral_noise((n, n), rng, beta=1.2, low_cut=16.0).astype(np.float32)
    streaks = selva.spectral_noise((n, n), rng, beta=2.0, low_cut=6.0, stretch=(1.0, 12.0)).astype(np.float32)
    grain = selva.spectral_noise((n, n), rng, beta=1.4, low_cut=24.0, stretch=(14.0, 1.0)).astype(np.float32)

    def band(name):
        """The band's rows, and X (meters along it, 0..tile) and Y (meters up it, 0..span) for each pixel, with its
        noises."""
        v0, v1, tile, span = trim.BANDS[name]
        j0, j1 = int(round(v0 * n)), int(round(v1 * n))
        rows = slice(j0, j1)
        s = (np.arange(n) + 0.5) / n
        t = (np.arange(j1 - j0) + 0.5) / (j1 - j0)
        X, Y = np.meshgrid(s * tile, t * span)
        return rows, X.astype(np.float32), Y.astype(np.float32), tile, span, noise[rows], fine[rows], streaks[rows], grain[rows]

    def worn_edges(name, colour, width_px=3):
        """The band's top and bottom rows: scuffed metal showing here and there, the bevel a box face shows where it
        meets the next (subtle: lathed trunks repeat the band every segment)."""
        v0, v1, _, _ = trim.BANDS[name]
        j0, j1 = int(round(v0 * n)), int(round(v1 * n))
        for rows in (slice(j0, j0 + width_px), slice(j1 - width_px, j1)):
            chip = fine[rows] > 0.62
            albedo[rows][chip] = albedo[rows][chip] * 0.5 + np.asarray(colour, np.float32) * 0.5
            metal[rows][chip] = 1.0
            rough[rows][chip] = 0.35
            height[rows] += 0.25

    def strokes(name, count, length, half_mm, value, rng_angle=None):
        """Coverage of `count` random scratches or cracks on a band, wrapping across its tile."""
        v0, v1, tile, span = trim.BANDS[name]
        rows = int(round(v1 * n)) - int(round(v0 * n))
        segments = []
        for _ in range(count):
            x0, y0 = rng.uniform(0, tile * 1000), rng.uniform(0, span * 1000)
            angle = rng.uniform(0, np.pi) if rng_angle is None else rng_angle()
            l = rng.uniform(*length) * 1000
            x1, y1 = x0 + np.cos(angle) * l, y0 + np.sin(angle) * l
            segments.append((x0, y0, x1, y1, half_mm, value))
        return selva.strokes((rows, n), (tile * 1000, span * 1000), segments).astype(np.float32)

    # Gunmetal hull panels: four panels per 2 m, a horizontal seam, bolts by the seams, a louvred vent on one panel.
    rows, X, Y, tile, span, nz, fn, st, gr = band("hull")
    seam = (np.abs(np.mod(X, 0.5) - 0.25) > 0.245) | (np.abs(Y - span * 0.5) < 0.004)
    bolt = (np.hypot(np.mod(X + 0.02, 0.125) - 0.0625, np.abs(np.abs(Y - span * 0.5) - 0.06) * 1.0) < 0.008) & \
           (np.abs(np.mod(X, 0.5) - 0.25) > 0.21)
    vent = (np.abs(X - 1.25) < 0.18) & (np.abs(Y - span * 0.25) < 0.08) & (np.mod(Y * 120.0, 1.0) < 0.5)
    base = 0.085 + 0.05 * nz - 0.03 * st
    albedo[rows] = np.stack([base, base * 1.04, base * 1.1], axis=2)
    albedo[rows][seam | vent] *= 0.4
    rough[rows] = 0.48 + 0.18 * nz
    metal[rows] = 0.85
    height[rows] = -0.8 * seam + 0.6 * bolt - 0.5 * vent + 0.15 * fn
    worn_edges("hull", (0.42, 0.43, 0.45))

    # Galvanized steel: spangle (crystalline patches), scratches and drip streaks.
    rows, X, Y, tile, span, nz, fn, st, gr = band("galvanized")
    spangle = np.floor(fn * 6.0) / 6.0
    scratches = strokes("galvanized", 90, (0.03, 0.25), 0.25, 1.0)
    base = 0.30 + 0.07 * spangle - 0.08 * st + 0.08 * scratches
    albedo[rows] = np.stack([base, base * 1.02, base * 1.05], axis=2)
    rough[rows] = 0.38 + 0.15 * nz - 0.1 * scratches
    metal[rows] = 1.0
    height[rows] = -0.2 * scratches + 0.1 * spangle
    worn_edges("galvanized", (0.55, 0.56, 0.58))

    # Brushed steel: fine lines along the band.
    rows, X, Y, tile, span, nz, fn, st, gr = band("brushed")
    base = 0.48 + 0.1 * gr - 0.04 * nz
    albedo[rows] = np.stack([base, base, base * 1.02], axis=2)
    rough[rows] = 0.22 + 0.1 * gr
    metal[rows] = 1.0
    height[rows] = 0.1 * gr

    # Hazard paint: 45° chevrons, 0.1 m stripes, chipped down to dark metal and dirtied.
    rows, X, Y, tile, span, nz, fn, st, gr = band("hazard")
    stripe = np.mod((X + Y) / 0.2, 1.0) < 0.5
    chipped = (fn > 0.66) | (nz > 0.7)
    yellow = np.array([0.62, 0.42, 0.02], np.float32)
    dark = np.array([0.03, 0.03, 0.03], np.float32)
    colour = np.where(stripe[..., None], yellow, dark) * (0.85 + 0.25 * nz)[..., None]
    colour = np.where(chipped[..., None], np.array([0.12, 0.11, 0.1], np.float32), colour)
    albedo[rows] = colour * (1.0 - 0.35 * st)[..., None]
    rough[rows] = np.where(chipped, 0.45, 0.62)
    metal[rows] = np.where(chipped, 0.8, 0.05)
    height[rows] = -0.3 * chipped
    worn_edges("hazard", (0.38, 0.38, 0.36))

    # Bar grating: bearing bars every 3 cm along the band, cross rods every 10 cm, black gaps between.
    rows, X, Y, tile, span, nz, fn, st, gr = band("grating")
    bar = np.abs(np.mod(Y, 0.03) - 0.015) < 0.004
    rod = np.abs(np.mod(X, 0.1) - 0.05) < 0.003
    solid = bar | rod
    base = 0.28 + 0.07 * nz - 0.1 * st
    albedo[rows] = np.where(solid[..., None], np.stack([base, base, base * 1.04], axis=2), 0.008)
    rough[rows] = np.where(solid, 0.68, 0.95)
    metal[rows] = np.where(solid, 0.6, 0.0)
    height[rows] = np.where(solid, 0.8, -1.5)

    # Cast concrete: a form line, tie holes, cracks, stains and moss creeping up from the band's foot.
    rows, X, Y, tile, span, nz, fn, st, gr = band("concrete")
    form = np.abs(Y - span * 0.5) < 0.006
    ties = np.hypot(np.mod(X, 0.6) - 0.3, Y - span * 0.75) < 0.012
    cracks = strokes("concrete", 26, (0.08, 0.4), 0.8, 1.0)
    moss = np.clip((0.35 - Y / span) * 4.0 + (nz - 0.5) * 2.5, 0.0, 1.0)
    grey = 0.30 + 0.12 * nz + 0.04 * fn - 0.12 * st
    concrete = np.stack([grey, grey * 0.98, grey * 0.94], axis=2)
    green = np.array([0.08, 0.14, 0.05], np.float32)
    albedo[rows] = concrete * (1.0 - moss[..., None]) + green * moss[..., None]
    albedo[rows][form | ties | (cracks > 0.4)] *= 0.35
    rough[rows] = 0.86 - 0.1 * moss
    metal[rows] = 0.0
    height[rows] = 0.3 * fn - 0.6 * cracks - 0.5 * form - 0.8 * ties + 0.3 * moss

    # Rusted steel: orange-brown, pitted, darker where it streaks.
    rows, X, Y, tile, span, nz, fn, st, gr = band("rust")
    pits = fn > 0.68
    rust = np.stack([0.32 + 0.12 * nz, 0.13 + 0.05 * nz, 0.05 + 0.02 * nz], axis=2) * (1.0 - 0.4 * st)[..., None]
    albedo[rows] = np.where(pits[..., None], rust * 0.5, rust)
    rough[rows] = 0.8
    metal[rows] = 0.3
    height[rows] = -0.4 * pits + 0.2 * nz

    # Copper with verdigris.
    rows, X, Y, tile, span, nz, fn, st, gr = band("copper")
    patina = np.clip((nz - 0.55) * 4.0 + (fn - 0.5), 0.0, 1.0)
    copper = np.stack([0.45 + 0.08 * fn, 0.17 + 0.04 * fn, 0.06 + 0.02 * fn], axis=2)
    verdigris = np.array([0.22, 0.46, 0.38], np.float32)
    albedo[rows] = copper * (1.0 - patina[..., None]) + verdigris * patina[..., None]
    rough[rows] = 0.32 + 0.4 * patina
    metal[rows] = 1.0 - 0.8 * patina
    height[rows] = 0.3 * patina

    # Cable rubber: matte black with faint ribs.
    rows, X, Y, tile, span, nz, fn, st, gr = band("rubber")
    ribs = np.abs(np.mod(X, 0.02) - 0.01) < 0.002
    albedo[rows] = (0.028 + 0.012 * nz)[..., None] * np.ones(3, np.float32)
    rough[rows] = 0.72
    metal[rows] = 0.0
    height[rows] = 0.2 * ribs

    # Riveted tower plating (the demo's plating): staggered plates 0.75 × 0.33 m, rivets along the seams, moss.
    rows, X, Y, tile, span, nz, fn, st, gr = band("plating")
    course = np.floor(Y / (span / 3.0))
    shifted = X + np.mod(course, 2.0) * 0.375
    seam = (np.abs(np.mod(shifted, 0.75) - 0.375) > 0.371) | (np.abs(np.mod(Y, span / 3.0) - span / 6.0) > span / 6.0 - 0.005)
    rivet = (np.hypot(np.mod(shifted, 0.125) - 0.0625, np.mod(Y, span / 3.0) - 0.02) < 0.007)
    moss = np.clip((nz - 0.6) * 5.0, 0.0, 1.0) * np.clip((fn - 0.3) * 3.0, 0.0, 1.0)
    plate = 0.16 + 0.07 * nz - 0.06 * st + 0.03 * np.mod(course * 7.0 + np.floor(shifted / 0.75) * 3.0, 5.0) / 5.0
    steel = np.stack([plate * 0.95, plate * 1.0, plate * 1.04], axis=2)
    green = np.array([0.07, 0.15, 0.06], np.float32)
    albedo[rows] = steel * (1.0 - moss[..., None]) + green * moss[..., None]
    albedo[rows][seam] *= 0.3
    rough[rows] = 0.55 + 0.25 * moss
    metal[rows] = 0.7 * (1.0 - moss)
    height[rows] = -0.7 * seam + 0.6 * rivet + 0.3 * moss
    worn_edges("plating", (0.4, 0.41, 0.42))

    # Black anodized aluminium.
    rows, X, Y, tile, span, nz, fn, st, gr = band("anodized")
    albedo[rows] = (0.03 + 0.01 * nz)[..., None] * np.ones(3, np.float32)
    rough[rows] = 0.35
    metal[rows] = 0.8

    # Displays: dark glass in a thin bezel, rows of glyph-like bars and a bar graph, teal and amber.
    rows, X, Y, tile, span, nz, fn, st, gr = band("display")
    screen = np.mod(X, 0.5)
    bezel = (screen < 0.012) | (screen > 0.488) | (Y < 0.02) | (Y > span - 0.02)
    line = np.floor(Y / 0.06)
    glyph_cell = np.floor(screen / 0.02)
    on = np.mod(np.sin(glyph_cell * 12.9898 + line * 78.233 + np.floor(X / 0.5) * 3.7) * 43758.5453, 1.0) > 0.45
    text = on & (np.mod(Y, 0.06) > 0.018) & (np.mod(Y, 0.06) < 0.045) & (np.mod(screen, 0.02) < 0.015) & (Y < span * 0.62)
    graph = (Y > span * 0.68) & (Y < span * 0.68 + 0.12 * np.abs(np.sin(screen * 37.0 + np.floor(X / 0.5)))) & \
            (np.mod(screen, 0.03) < 0.02)
    teal = np.array([0.1, 0.9, 0.78], np.float32)
    amber = np.array([1.0, 0.62, 0.15], np.float32)
    panel_colour = np.where((np.mod(np.floor(X / 0.5), 2.0) == 0)[..., None], teal, amber)
    emissive[rows] = (text[..., None] * panel_colour + graph[..., None] * teal * 0.8 +
                      (~bezel)[..., None] * np.array([0.01, 0.025, 0.03], np.float32)) * (~bezel)[..., None]
    albedo[rows] = np.where(bezel[..., None], 0.05, 0.01)
    rough[rows] = np.where(bezel, 0.5, 0.08)
    metal[rows] = np.where(bezel, 0.7, 0.0)

    # Lamp lenses: a soft hot centre; white (u 0–0.5, the slots tint it), teal (0.5–0.75), red (0.75–1).
    rows, X, Y, tile, span, nz, fn, st, gr = band("lens")
    u = X / tile
    centre = 1.0 - 0.35 * np.abs(Y / span - 0.5) * 2.0
    lens = np.where((u < 0.5)[..., None], np.ones(3, np.float32),
                    np.where((u < 0.75)[..., None], np.array([0.1, 0.95, 0.8], np.float32), np.array([1.0, 0.08, 0.04], np.float32)))
    emissive[rows] = lens * centre[..., None]
    albedo[rows] = lens * 0.35
    rough[rows] = 0.15
    metal[rows] = 0.0

    # Grilles: horizontal slots in a frame.
    rows, X, Y, tile, span, nz, fn, st, gr = band("grille")
    slot = (np.mod(Y, 0.025) < 0.014) & (Y > 0.012) & (Y < span - 0.012)
    albedo[rows] = np.where(slot[..., None], 0.01, (0.12 + 0.05 * nz)[..., None] * np.ones(3, np.float32))
    rough[rows] = 0.55
    metal[rows] = np.where(slot, 0.0, 0.8)
    height[rows] = np.where(slot, -1.0, 0.0)

    selva.save_map(ctx, "SelvaTrim", "Albedo", albedo)
    selva.save_map(ctx, "SelvaTrim", "Normal", selva.normal_map(height, (1.0, 1.0), wrap=True))
    selva.save_map(ctx, "SelvaTrim", "ORM", np.stack([np.ones((n, n), np.float32), np.clip(rough, 0.05, 1.0), metal], axis=2))
    selva.save_map(ctx, "SelvaTrim", "Emissive", emissive)
    print("[SelvaTrim] painted 14 bands")
