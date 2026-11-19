"""Selva industrial trim sheet (PRD 5.7, Phase 10): one 2048² PBR texture set (SelvaTrim: Albedo, ORM, Normal, Emissive)
shared by every hardware module of the Selva kit, after the reference demo's shared materials. The bands (_trim.py)
run the sheet's full width and tile in u; their top and bottom rows carry worn, brighter edges, so a box mapped across a
band reads bevelled. No meshes: the kits map onto it, and Unity builds AR_Industrial from it.

Weathering (the texture-quality pass): each band's plates, crystals or blocks vary one from the next, its raised edges
wear bright (selva.convexity), grime and rust run down from seams, bolts and holes (selva.run_down) and its relief
occludes the light in the occlusion channel (selva.occlusion), since the lightmap's light is non-directional. Bands that
beams map along their length (rust, copper, galvanized) weather in blotches more than streaks, which would turn
sideways on a vertical member."""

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
    occlusion = np.ones((n, n), np.float32)
    noise = selva.spectral_noise((n, n), rng, beta=2.2, low_cut=4.0).astype(np.float32)
    fine = selva.spectral_noise((n, n), rng, beta=1.2, low_cut=16.0).astype(np.float32)
    streaks = selva.spectral_noise((n, n), rng, beta=2.0, low_cut=6.0, stretch=(1.0, 12.0)).astype(np.float32)
    grain = selva.spectral_noise((n, n), rng, beta=1.4, low_cut=24.0, stretch=(14.0, 1.0)).astype(np.float32)
    blotch = selva.spectral_noise((n, n), rng, beta=1.8, low_cut=10.0).astype(np.float32)
    speck = selva.spectral_noise((n, n), rng, beta=0.6, low_cut=160.0).astype(np.float32)

    def band(name):
        """The band's rows, and X (meters along it, 0..tile) and Y (meters up it, 0..span) for each pixel, with its
        noises."""
        v0, v1, tile, span = trim.BANDS[name]
        j0, j1 = int(round(v0 * n)), int(round(v1 * n))
        rows = slice(j0, j1)
        s = (np.arange(n) + 0.5) / n
        t = (np.arange(j1 - j0) + 0.5) / (j1 - j0)
        X, Y = np.meshgrid(s * tile, t * span)
        return (rows, X.astype(np.float32), Y.astype(np.float32), tile, span, noise[rows], fine[rows], streaks[rows],
                grain[rows], blotch[rows], speck[rows])

    def shape_of(name):
        v0, v1, _, _ = trim.BANDS[name]
        return int(round(v1 * n)) - int(round(v0 * n)), n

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
        segments = []
        for _ in range(count):
            x0, y0 = rng.uniform(0, tile * 1000), rng.uniform(0, span * 1000)
            angle = rng.uniform(0, np.pi) if rng_angle is None else rng_angle()
            l = rng.uniform(*length) * 1000
            x1, y1 = x0 + np.cos(angle) * l, y0 + np.sin(angle) * l
            segments.append((x0, y0, x1, y1, half_mm, value))
        return selva.strokes(shape_of(name), (tile * 1000, span * 1000), segments).astype(np.float32)

    def cells(name, size_m):
        """Worley cells about `size_m` across on a band (F1, F2, index), tiling in u."""
        _, _, tile, span = trim.BANDS[name]
        count = (max(1, int(round(tile / size_m))), max(1, int(round(span / size_m))))
        f1, f2, index = selva.cells(shape_of(name), count, rng)
        return f1.astype(np.float32), f2.astype(np.float32), index

    def edges(rows, radius_px=4.0):
        """0..1 on the band's raised edges (seams' lips, bolt heads, plate rims)."""
        return selva.convexity(height[rows], (1.0, 1.0), radius_px, wrap=(True, False)).astype(np.float32)

    def drip(source, length_px):
        """Grime or rust running down a band from `source` (0..1), fading over `length_px` rows."""
        return selva.run_down(source, length_px, down=-1, wrap=False).astype(np.float32)

    # Gunmetal hull panels: four panels per 2 m, a horizontal seam, bolts by the seams, a louvred vent on one panel.
    # Each panel's paint differs a little; the seams' lips and the bolts wear to bare metal, scratches cross the panels
    # and grime runs down from the seams and the vent.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("hull")
    seam = (np.abs(np.mod(X, 0.5) - 0.25) > 0.245) | (np.abs(Y - span * 0.5) < 0.004)
    bolt = (np.hypot(np.mod(X + 0.02, 0.125) - 0.0625, np.abs(np.abs(Y - span * 0.5) - 0.06) * 1.0) < 0.008) & \
           (np.abs(np.mod(X, 0.5) - 0.25) > 0.21)
    vent = (np.abs(X - 1.25) < 0.18) & (np.abs(Y - span * 0.25) < 0.08) & (np.mod(Y * 120.0, 1.0) < 0.5)
    panel = (np.floor(X / 0.5) + 4.0 * (Y > span * 0.5)).astype(np.int64)
    tint = selva.ids_random(panel, rng, 8).astype(np.float32)
    scratch = strokes("hull", 110, (0.015, 0.10), 0.22, 1.0) * (0.35 + 0.65 * (fn > 0.5))
    height[rows] = -0.8 * seam + 0.6 * bolt - 0.5 * vent + 0.15 * fn - 0.15 * scratch
    wear = np.clip(edges(rows) * (0.6 + 0.8 * fn) - 0.35, 0.0, 1.0)
    grime = np.clip(drip((seam | vent).astype(np.float32), 18.0) * (0.5 + 0.6 * st), 0.0, 1.0)
    base = (0.080 + 0.045 * nz - 0.025 * st + 0.022 * (tint - 0.5) + 0.01 * (sp - 0.5)) * (1.0 - 0.35 * grime)
    colour = np.stack([base, base * 1.04, base * 1.1], axis=2)
    colour = colour * (1.0 - 0.55 * (seam | vent))[..., None]
    bare = np.clip(np.maximum(wear, scratch * 0.45), 0.0, 1.0)
    colour = colour * (1.0 - bare[..., None]) + np.array([0.30, 0.31, 0.33], np.float32) * bare[..., None]
    albedo[rows] = colour
    rough[rows] = 0.48 + 0.18 * nz + 0.12 * grime - 0.15 * bare
    metal[rows] = 0.85 + 0.15 * bare
    worn_edges("hull", (0.42, 0.43, 0.45))

    # Galvanized steel: spangle (zinc crystals a couple of centimetres across, each catching the light its own way, fine
    # dark boundaries), scratches, white rust in blotches and drip streaks.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("galvanized")
    f1, f2, index = cells("galvanized", 0.018)
    crystal = selva.ids_random(index, rng).astype(np.float32)
    boundary = 1.0 - selva.smoothstep(0.0, 0.06, f2 - f1).astype(np.float32)
    scratches = strokes("galvanized", 90, (0.03, 0.25), 0.25, 1.0)
    white_rust = np.clip((bl - 0.62) * 5.0, 0.0, 1.0) * (0.6 + 0.4 * fn)
    base = 0.30 + 0.07 * (crystal - 0.5) - 0.07 * st + 0.08 * scratches - 0.05 * boundary
    colour = np.stack([base, base * 1.02, base * 1.05], axis=2)
    colour = colour * (1.0 - white_rust[..., None] * 0.6) + np.array([0.46, 0.46, 0.44], np.float32) * white_rust[..., None] * 0.6
    albedo[rows] = colour
    rough[rows] = 0.34 + 0.12 * nz + 0.14 * (crystal - 0.5) - 0.1 * scratches + 0.35 * white_rust
    metal[rows] = 1.0 - 0.6 * white_rust
    height[rows] = -0.2 * scratches + 0.12 * crystal - 0.1 * boundary + 0.15 * white_rust
    worn_edges("galvanized", (0.55, 0.56, 0.58))

    # Brushed steel: fine lines along the band, scratches across them, smudges that dull it.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("brushed")
    scratch = strokes("brushed", 120, (0.01, 0.08), 0.2, 1.0)
    smudge = selva.smoothstep(0.58, 0.8, bl).astype(np.float32)
    base = 0.48 + 0.1 * gr - 0.04 * nz - 0.05 * smudge + 0.06 * scratch
    albedo[rows] = np.stack([base, base, base * 1.02], axis=2)
    rough[rows] = 0.22 + 0.1 * gr + 0.15 * smudge + 0.08 * scratch
    metal[rows] = 1.0
    height[rows] = 0.1 * gr - 0.15 * scratch

    # Hazard paint: 45° chevrons, 0.1 m stripes, chipped down to grey primer and bare (then rusting) metal, more toward
    # the band's edges where things knock it, and dirtied below the chips.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("hazard")
    stripe = np.mod((X + Y) / 0.2, 1.0) < 0.5
    near_edge = 1.0 - selva.smoothstep(0.0, 0.05, np.minimum(Y, span - Y)).astype(np.float32)
    chip_field = 0.55 * fn + 0.35 * bl + 0.25 * near_edge + 0.1 * sp
    primer = chip_field > 0.66
    chipped = chip_field > 0.70
    rusty = chip_field > 0.78
    yellow = np.array([0.62, 0.42, 0.02], np.float32)
    dark = np.array([0.03, 0.03, 0.03], np.float32)
    colour = np.where(stripe[..., None], yellow, dark) * (0.85 + 0.25 * nz)[..., None]
    colour = np.where(primer[..., None], np.array([0.20, 0.20, 0.19], np.float32), colour)
    colour = np.where(chipped[..., None], np.array([0.12, 0.11, 0.1], np.float32), colour)
    colour = np.where(rusty[..., None], np.array([0.17, 0.07, 0.025], np.float32), colour)
    dirt = drip(chipped.astype(np.float32) * 0.6, 10.0) * (1.0 - chipped)
    albedo[rows] = colour * (1.0 - 0.35 * st - 0.35 * dirt)[..., None]
    rough[rows] = np.where(chipped, np.where(rusty, 0.8, 0.45), 0.6 + 0.1 * dirt)
    metal[rows] = np.where(chipped & ~rusty, 0.8, 0.05)
    height[rows] = -0.35 * chipped - 0.1 * primer + 0.05 * fn
    worn_edges("hazard", (0.38, 0.38, 0.36))

    # Bar grating: bearing bars every 3 cm along the band, cross rods every 10 cm, black gaps between; rust where the
    # rods cross the bars, grime on the bars.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("grating")
    bar = np.abs(np.mod(Y, 0.03) - 0.015) < 0.004
    rod = np.abs(np.mod(X, 0.1) - 0.05) < 0.003
    solid = bar | rod
    joint_rust = (bar & rod).astype(np.float32)
    joint_rust = np.clip(selva.blur(joint_rust, 3.0, wrap=(True, False)).astype(np.float32) * 6.0 * (0.4 + fn), 0.0, 1.0) * solid
    base = 0.28 + 0.07 * nz - 0.1 * st - 0.06 * bl
    metal_colour = np.stack([base, base, base * 1.04], axis=2)
    metal_colour = metal_colour * (1.0 - joint_rust[..., None]) + np.array([0.2, 0.08, 0.03], np.float32) * joint_rust[..., None]
    albedo[rows] = np.where(solid[..., None], metal_colour, 0.008)
    rough[rows] = np.where(solid, 0.66 + 0.15 * joint_rust, 0.95)
    metal[rows] = np.where(solid, 0.6 * (1.0 - joint_rust), 0.0)
    height[rows] = np.where(solid, 0.8 + 0.1 * fn, -1.5)

    # Cast concrete: exposed aggregate and bug holes, a form line, tie holes weeping rust and pale efflorescence,
    # cracks, stains and moss creeping up from the band's foot.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("concrete")
    form = np.abs(Y - span * 0.5) < 0.006
    ties = np.hypot(np.mod(X, 0.6) - 0.3, Y - span * 0.75) < 0.012
    cracks = strokes("concrete", 26, (0.08, 0.4), 0.8, 1.0)
    f1, _, index = cells("concrete", 0.012)
    stone = selva.ids_random(index, rng).astype(np.float32)
    aggregate = (1.0 - selva.smoothstep(0.25, 0.42, f1).astype(np.float32)) * (stone > 0.45)
    holes = (1.0 - selva.smoothstep(0.08, 0.16, f1).astype(np.float32)) * (stone < 0.06)
    weep = drip(ties.astype(np.float32), 60.0) * (0.5 + 0.5 * st)
    bloom = drip(form.astype(np.float32) * (bl > 0.5), 40.0) * 0.6
    moss = np.clip((0.35 - Y / span) * 4.0 + (nz - 0.5) * 2.5, 0.0, 1.0)
    grey = 0.30 + 0.12 * nz + 0.04 * fn - 0.12 * st + 0.05 * (sp - 0.5)
    concrete = np.stack([grey, grey * 0.98, grey * 0.94], axis=2)
    concrete = concrete * (1.0 + (aggregate * (stone - 0.7) * 0.6)[..., None])
    concrete = concrete * (1.0 - bloom[..., None]) + np.array([0.48, 0.47, 0.44], np.float32) * bloom[..., None]
    concrete = concrete * (1.0 - weep[..., None] * 0.7) + np.array([0.17, 0.08, 0.035], np.float32) * weep[..., None] * 0.7
    green = np.array([0.08, 0.14, 0.05], np.float32) * (0.7 + 0.6 * fn)[..., None]
    colour = concrete * (1.0 - moss[..., None]) + green * moss[..., None]
    colour = colour * (1.0 - 0.65 * (form | ties | (cracks > 0.4) | (holes > 0.5)))[..., None]
    albedo[rows] = colour
    rough[rows] = 0.86 - 0.1 * moss - 0.08 * weep
    metal[rows] = 0.0
    height[rows] = 0.3 * fn - 0.6 * cracks - 0.5 * form - 0.8 * ties + 0.3 * moss + 0.25 * aggregate - 0.6 * holes

    # Rusted steel: layered rust from dark brown to orange in blotches, flaking scale in plates with lifted edges, pits.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("rust")
    f1, f2, index = cells("rust", 0.05)
    flake = selva.ids_random(index, rng).astype(np.float32)
    lifted = (flake > 0.55) * selva.smoothstep(0.1, 0.6, f1).astype(np.float32)
    scale_edge = (1.0 - selva.smoothstep(0.0, 0.04, f2 - f1).astype(np.float32)) * (flake > 0.55) * 0.45
    pits = np.clip((fn - 0.62) * 4.0, 0.0, 1.0) * (0.5 + sp)
    age = np.clip(0.5 + 0.8 * (bl - 0.5) + 0.3 * (nz - 0.5) + 0.2 * (flake - 0.5), 0.0, 1.0)
    dark_rust = np.array([0.09, 0.04, 0.02], np.float32)
    orange = np.array([0.36, 0.14, 0.05], np.float32)
    rust = dark_rust * (1.0 - age[..., None]) + orange * age[..., None]
    rust = rust * (1.0 - 0.15 * st - 0.45 * pits - 0.4 * scale_edge)[..., None]
    albedo[rows] = rust
    rough[rows] = 0.78 + 0.12 * pits - 0.08 * age
    metal[rows] = 0.25 * (1.0 - age)
    height[rows] = -0.4 * pits + 0.2 * nz + 0.35 * lifted - 0.25 * scale_edge

    # Copper with verdigris: bright where handled, tarnished brown, the patina blooming in blotches and running down.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("copper")
    patina = np.clip((nz - 0.55) * 4.0 + (fn - 0.5), 0.0, 1.0)
    patina = np.clip(patina + 0.5 * drip(patina * (bl > 0.55), 24.0), 0.0, 1.0)
    tarnish = np.clip(0.5 + (bl - 0.5) * 1.6, 0.0, 1.0)
    copper = np.stack([0.45 + 0.08 * fn, 0.17 + 0.04 * fn, 0.06 + 0.02 * fn], axis=2)
    copper = copper * (1.0 - 0.45 * tarnish[..., None]) + np.array([0.14, 0.07, 0.035], np.float32) * 0.45 * tarnish[..., None]
    verdigris = np.array([0.22, 0.46, 0.38], np.float32) * (0.8 + 0.4 * sp)[..., None]
    albedo[rows] = copper * (1.0 - patina[..., None]) + verdigris * patina[..., None]
    rough[rows] = 0.30 + 0.15 * tarnish + 0.4 * patina
    metal[rows] = 1.0 - 0.8 * patina
    height[rows] = 0.3 * patina + 0.05 * sp

    # Cable rubber: matte black with faint ribs, dust in the ribs' grooves, pale scuffs.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("rubber")
    ribs = np.abs(np.mod(X, 0.02) - 0.01) < 0.002
    scuff = strokes("rubber", 40, (0.01, 0.06), 0.4, 1.0)
    dust = np.clip((bl - 0.5) * 2.0, 0.0, 1.0) * 0.5
    g = (0.028 + 0.012 * nz) * (1.0 - 0.3 * ribs) + 0.03 * dust + 0.04 * scuff
    albedo[rows] = g[..., None] * np.ones(3, np.float32)
    rough[rows] = 0.72 + 0.1 * dust
    metal[rows] = 0.0
    height[rows] = 0.2 * ribs + 0.05 * sp

    # Riveted tower plating (the demo's plating): staggered plates 0.75 × 0.33 m, each its own shade, rivets along the
    # seams bleeding rust down the plate below them, the plates' rims worn, moss in the seams and patches.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("plating")
    course = np.floor(Y / (span / 3.0))
    shifted = X + np.mod(course, 2.0) * 0.375
    seam = (np.abs(np.mod(shifted, 0.75) - 0.375) > 0.371) | (np.abs(np.mod(Y, span / 3.0) - span / 6.0) > span / 6.0 - 0.005)
    rivet = (np.hypot(np.mod(shifted, 0.125) - 0.0625, np.mod(Y, span / 3.0) - 0.02) < 0.007)
    plate_id = (course * 7.0 + np.floor(shifted / 0.75) * 3.0).astype(np.int64)
    tint = selva.ids_random(plate_id, rng, 64).astype(np.float32)
    moss = np.clip((nz - 0.6) * 5.0, 0.0, 1.0) * np.clip((fn - 0.3) * 3.0, 0.0, 1.0)
    moss = np.clip(moss + seam * selva.smoothstep(0.5, 0.75, bl).astype(np.float32), 0.0, 1.0)
    height[rows] = -0.7 * seam + 0.6 * rivet + 0.3 * moss + 0.1 * fn
    wear = np.clip(edges(rows) * (0.5 + fn) - 0.4, 0.0, 1.0) * (1.0 - moss)
    bleed = drip(rivet.astype(np.float32) * (tint > 0.35), 40.0) * (0.6 + 0.4 * st) * (1.0 - rivet)
    plate = 0.15 + 0.06 * nz - 0.05 * st + 0.05 * (tint - 0.5) + 0.01 * (sp - 0.5)
    steel = np.stack([plate * 0.95, plate * 1.0, plate * 1.04], axis=2)
    steel = steel * (1.0 - 0.6 * bleed[..., None]) + np.array([0.16, 0.065, 0.025], np.float32) * 0.6 * bleed[..., None]
    steel = steel * (1.0 - wear[..., None]) + np.array([0.34, 0.35, 0.36], np.float32) * wear[..., None]
    green = np.array([0.07, 0.15, 0.06], np.float32) * (0.7 + 0.6 * fn)[..., None]
    colour = steel * (1.0 - moss[..., None]) + green * moss[..., None]
    colour = colour * (1.0 - 0.7 * seam)[..., None]
    albedo[rows] = colour
    rough[rows] = 0.55 + 0.25 * moss + 0.15 * bleed - 0.15 * wear
    metal[rows] = 0.7 * (1.0 - moss) * (1.0 - 0.6 * bleed) + 0.3 * wear
    worn_edges("plating", (0.4, 0.41, 0.42))

    # Black anodized aluminium: scratches and knocked edges through to bright metal.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("anodized")
    scratch = strokes("anodized", 70, (0.01, 0.07), 0.2, 1.0)
    near_edge = 1.0 - selva.smoothstep(0.0, 0.012, np.minimum(Y, span - Y)).astype(np.float32)
    knock = np.clip(near_edge * (fn - 0.45) * 4.0, 0.0, 1.0)
    bare = np.clip(scratch * 0.8 + knock, 0.0, 1.0)
    g = (0.03 + 0.01 * nz) * (1.0 - bare) + 0.5 * bare
    albedo[rows] = g[..., None] * np.ones(3, np.float32)
    rough[rows] = 0.35 + 0.1 * bl - 0.05 * bare
    metal[rows] = 0.8 + 0.2 * bare
    height[rows] = -0.15 * scratch - 0.2 * knock

    # Displays: dark glass in a thin bezel, rows of glyph-like bars and a bar graph, teal and amber; fingerprints and
    # dust dull the glass in places.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("display")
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
    smudge = selva.smoothstep(0.6, 0.85, bl).astype(np.float32)
    rough[rows] = np.where(bezel, 0.5, 0.08 + 0.25 * smudge)
    metal[rows] = np.where(bezel, 0.7, 0.0)
    height[rows] = np.where(bezel, 0.4, 0.0)

    # Lamp lenses: a soft hot centre; white (u 0–0.5, the slots tint it), teal (0.5–0.75), red (0.75–1).
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("lens")
    u = X / tile
    centre = 1.0 - 0.35 * np.abs(Y / span - 0.5) * 2.0
    lens = np.where((u < 0.5)[..., None], np.ones(3, np.float32),
                    np.where((u < 0.75)[..., None], np.array([0.1, 0.95, 0.8], np.float32), np.array([1.0, 0.08, 0.04], np.float32)))
    emissive[rows] = lens * centre[..., None]
    albedo[rows] = lens * 0.35
    rough[rows] = 0.15
    metal[rows] = 0.0

    # Grilles: horizontal slots in a frame, grime gathered under each slot.
    rows, X, Y, tile, span, nz, fn, st, gr, bl, sp = band("grille")
    slot = (np.mod(Y, 0.025) < 0.014) & (Y > 0.012) & (Y < span - 0.012)
    under = drip(slot.astype(np.float32), 4.0) * (1.0 - slot)
    g = (0.12 + 0.05 * nz) * (1.0 - 0.45 * under * (0.5 + bl))
    albedo[rows] = np.where(slot[..., None], 0.01, g[..., None] * np.ones(3, np.float32))
    rough[rows] = 0.55 + 0.15 * under
    metal[rows] = np.where(slot, 0.0, 0.8)
    height[rows] = np.where(slot, -1.0, 0.0)

    # Occlusion from each band's own relief (tiling across, not into the next band), and a little grime in the creases.
    for name in trim.BANDS:
        if name in ("display", "lens"):
            continue
        v0, v1, _, _ = trim.BANDS[name]
        rows = slice(int(round(v0 * n)), int(round(v1 * n)))
        occ = selva.occlusion(height[rows], (1.0, 1.0), radii_mm=(2.0, 6.0, 16.0), strength=0.85,
                              wrap=(True, False)).astype(np.float32)
        occlusion[rows] = occ
        albedo[rows] *= (0.82 + 0.18 * occ)[..., None]

    selva.save_map(ctx, "SelvaTrim", "Albedo", albedo)
    selva.save_map(ctx, "SelvaTrim", "Normal", selva.normal_map(height, (1.0, 1.0), wrap=True))
    selva.save_map(ctx, "SelvaTrim", "ORM", np.stack([occlusion, np.clip(rough, 0.05, 1.0), metal], axis=2))
    selva.save_map(ctx, "SelvaTrim", "Emissive", emissive)
    print("[SelvaTrim] painted 14 bands")
