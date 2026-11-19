"""Selva hex deck (PRD GM-20, Phase 10): the platform the player stands on, from the reference demo. A hexagon of
black hex tiles (0.505 m across) with teal glowing seams, its edge a vertical lip and a sloped skirt down to the
terrain; along the skirt runs a Chiapas brocade band, the marimba's frieze (BE CHON zigzags around PEJEL rhombi,
_brocade.py), three tiles per side; at the six corners stand sodium bollards whose lenses are the deck's lamps.

Two modules, both lightmapped:
- DeckTop (material AR_Deck: one row, ripples): UV0 tiles SelvaDeck_Top every TILE meters, a hex cell centred on the
  origin, so the player stands in the middle of one.
- DeckRim (AR_DeckRim: slots AR_DeckRim for the brocade, AR_SodiumLamps for the lenses): the lip, the skirt, a hidden
  drop under the terrain and the bollards, on the SelvaDeck_Trim atlas. Its anchors are the lens centres (Unity bakes
  a sodium light at each).

The deck's numbers come from selva_layout.json (SelvaLacandonaLayout): hex corner radius 3.3, skirt to 3.75 and
0.16 m down, corners at azimuths ±30°, ±90°, ±150° (Blender x = sin, y = cos), bollards at r 3.45 on the corners."""

import math

import numpy as np

import _brocade as brocade
import _selva as selva
import nm_blender as nm

SEED = 3101
TOP_MAP = 2048
TRIM_MAP = 1024

CELL = 0.505                          # a hex tile across its flats (m)
CELL_R = CELL / math.sqrt(3.0)        # its corner radius
TILE = (6.0 * CELL_R, 4.0 * CELL)     # DeckTop's texture repeat (m): 16 tiles, so the tints don't repeat too soon

LIP = 0.025                           # the vertical lip at the deck's edge
FOOT = -0.45                          # the hidden drop under the terrain
TILES_PER_SIDE = 3                    # frieze tiles along each side of the skirt
SUBDIVISIONS = 4                      # quads per frieze tile along a side
FRIEZE_ASPECT = brocade.TILE_MM[0] / brocade.TILE_MM[1]

# The SelvaDeck_Trim atlas (v ranges).
METAL = (0.00, 0.25)
POST = (0.25, 0.60)
LAMP = (0.60, 0.75)
FRIEZE = (0.75, 1.00)
LENS = (0.61, 0.70)

# A bollard, turned around its axis: (radius, height above its base), with each segment's v band in the atlas.
BOLLARD = [(0.100, -0.10), (0.100, 0.000), (0.078, 0.025), (0.058, 0.035), (0.058, 0.885), (0.084, 0.910),
           (0.084, 0.945), (0.078, 0.950), (0.078, 1.050), (0.084, 1.055), (0.084, 1.080), (0.058, 1.120),
           (0.000, 1.135)]
BOLLARD_BANDS = [(0.25, 0.27), (0.27, 0.29), (0.29, 0.30), (0.30, 0.56), (0.56, 0.58), (0.58, 0.60), (0.60, 0.61),
                 LENS, (0.70, 0.71), (0.71, 0.725), (0.725, 0.74), (0.74, 0.75)]
BOLLARD_SIDES = 16
LENS_SEGMENT = 7
LENS_CENTER = 1.0            # above the base, 7 cm down the skirt: the demo's lamp height, 0.93 m (SelvaLacandonaLayout)

RIM = (1.0, 0.0, 0.0)       # slot weights: the brocade (AR_DeckRim)
SODIUM = (0.0, 1.0, 0.0)    # the lenses (AR_SodiumLamps)
TRIANGLE_BUDGETS = {"DeckTop": 300, "DeckRim": 5700}


def corner(k, radius):
    azimuth = math.radians(30.0 + 60.0 * k)
    return radius * math.sin(azimuth), radius * math.cos(azimuth)


def side_point(k, t, radius):
    (x0, y0), (x1, y1) = corner(k, radius), corner(k + 1, radius)
    return x0 + (x1 - x0) * t, y0 + (y1 - y0) * t


def hex_radius(x, y):
    """The corner radius of the hexagon (this deck's orientation) through (x, y)."""
    apothem = max(abs(x * math.sin(math.radians(a)) + y * math.cos(math.radians(a))) for a in (0.0, 60.0, 120.0))
    return apothem / math.cos(math.radians(30.0))


def build(ctx):
    nm.reset_scene(SEED)
    layout = selva.layout()
    top, skirt, depth = layout["deckHexRadius"], layout["deckSkirtRadius"], layout["deckSkirtDepth"]
    rng = np.random.default_rng(SEED)

    top_maps(ctx, rng)
    trim_maps(ctx, rng)

    entries = []
    deck_top = build_top(top)
    triangles = deck_top.finish()
    obj = deck_top.to_object(ctx)
    selva.lightmap_unwrap(obj, planar=True)
    mesh, count = selva.export_module(ctx, obj, "DeckTop")
    entries.append(selva.module_entry("DeckTop", mesh, triangles, TRIANGLE_BUDGETS["DeckTop"]))

    rim, lenses = build_rim(top, skirt, depth, layout["bollards"])
    triangles = rim.finish()
    obj = rim.to_object(ctx)
    selva.lightmap_unwrap(obj)
    mesh, count = selva.export_module(ctx, obj, "DeckRim")
    entries.append(selva.module_entry("DeckRim", mesh, triangles, TRIANGLE_BUDGETS["DeckRim"], anchors=lenses))
    selva.write_sidecar(ctx, "SelvaDeck", entries)
    for entry in entries:
        print(f"[SelvaDeck] {entry['name']}: {entry['triangles']} triangles")


# ---------------------------------------------------------------- meshes

def build_top(top):
    """A fan over the hexagon, its edge split where the rim's columns are (no T-junctions at the lip)."""
    b = selva.Builder("DeckTop")
    center = b.vert((0.0, 0.0, 0.0))
    ring = []
    steps = TILES_PER_SIDE * SUBDIVISIONS
    for k in range(6):
        for s in range(steps):
            x, y = side_point(k, s / steps, top)
            ring.append(b.vert((x, y, 0.0)))

    def uv(v):
        return v.co.x / TILE[0], v.co.y / TILE[1]

    for i in range(len(ring)):
        a, c = ring[i], ring[(i + 1) % len(ring)]
        b.face([center, a, c], [uv(center), uv(a), uv(c)], facing=(0.0, 0.0, 1.0))
    return b


def build_rim(top, skirt, depth, bollards):
    """Each side: the lip, the skirt (a margin, the frieze band, a margin) and the hidden drop, as rows of verts
    outward and down; then a bollard on each corner. Returns the builder and the lens centres."""
    b = selva.Builder("DeckRim")
    slant = math.hypot((skirt - top) * math.cos(math.radians(30.0)), depth - LIP)
    tile_length = (top + skirt) * 0.5 / TILES_PER_SIDE          # along the skirt's midline
    band = tile_length / FRIEZE_ASPECT                          # the frieze's height across the skirt
    margin = max(0.0, (slant - band) * 0.5) / slant
    # Rows: (corner radius, z) outward and down, and the v band of the strip below each row.
    rows = [(top, 0.0), (top, -LIP)]
    for f in (margin, 1.0 - margin, 1.0):
        rows.append((top + (skirt - top) * f, -LIP - (depth - LIP) * f))
    rows.append((skirt, FOOT))
    strips = [(0.02, 0.06), (0.06, 0.12), FRIEZE, (0.12, 0.18), (0.18, 0.24)]
    steps = TILES_PER_SIDE * SUBDIVISIONS

    for k in range(6):
        verts = [[b.vert((*side_point(k, s / steps, r), z)) for s in range(steps + 1)] for r, z in rows]
        mid = math.radians(60.0 + 60.0 * k)
        outward = (math.sin(mid), math.cos(mid), 0.0)
        for strip in range(len(rows) - 1):
            v0, v1 = strips[strip]
            # The frieze band runs top to bottom (v1 at the lip side); the metal strips just continue down.
            def uv(r, c, v0=v0, v1=v1, frieze=strips[strip] is FRIEZE):
                u = TILES_PER_SIDE * c / steps
                return (u, v1 if r == 0 else v0) if frieze else (u, v0 if r == 0 else v1)
            b.grid(verts[strip:strip + 2], uv, RIM if strips[strip] is FRIEZE else (0.0, 0.0, 0.0), facing=outward)

    lenses = []
    for point in bollards:
        x, y, _ = selva.to_blender(point)
        f = (hex_radius(x, y) - top) / (skirt - top)
        base = -LIP - (depth - LIP) * min(max(f, 0.0), 1.0)
        b.lathe((x, y, base), BOLLARD, BOLLARD_SIDES, BOLLARD_BANDS,
                slots=lambda seg: SODIUM if seg == LENS_SEGMENT else (0.0, 0.0, 0.0))
        lenses.append((x, y, base + LENS_CENTER))
    return b, lenses


# ---------------------------------------------------------------- SelvaDeck_Top: black hex tiles, glowing seams

def top_maps(ctx, rng):
    n = TOP_MAP
    x = (np.arange(n) + 0.5) / n * TILE[0]
    y = (np.arange(n) + 0.5) / n * TILE[1]
    X, Y = np.meshgrid(x, y)
    apothem = CELL * 0.5
    period = 3.0 * CELL_R

    def cell(ox, oy):
        """Offset to the nearest centre of one of the two rectangular lattices that make the hex grid, its signed
        distance (m, negative inside the hexagon) and an index for the cell's tint."""
        qx = np.mod(X - ox + period * 0.5, period) - period * 0.5
        qy = np.mod(Y - oy + apothem, CELL) - apothem
        sdf = np.maximum(np.abs(qy), np.abs(qx) * math.sqrt(3.0) * 0.5 + np.abs(qy) * 0.5) - apothem
        index = (np.round((X - ox - qx) / period).astype(int) % 2) * 4 + (np.round((Y - oy - qy) / CELL).astype(int) % 4)
        return sdf, index

    sdf_a, index_a = cell(0.0, 0.0)
    sdf_b, index_b = cell(period * 0.5, apothem)
    in_a = sdf_a < sdf_b
    edge = -np.where(in_a, sdf_a, sdf_b)                      # distance to the tile's edge (m)
    index = np.where(in_a, index_a, 8 + index_b)              # 16 tiles per repeat
    tint = rng.uniform(0.86, 1.14, 16)[index]

    grime = selva.value_noise((n, n), (6, 6), rng, octaves=6)
    speckle = selva.value_noise((n, n), (48, 48), rng, octaves=3)
    groove = 1.0 - selva.smoothstep(0.0035, 0.0045, edge)
    bevel = 1.0 - selva.smoothstep(0.0045, 0.0110, edge)
    inset = np.exp(-((edge - 0.031) / 0.0008) ** 2)          # an engraved line 3 cm in from the edge
    worn = bevel * (1.0 - groove) * selva.smoothstep(0.45, 0.7, speckle)

    # Each tile was brushed its own way: fine lines along a random direction, from a blurred random profile across it.
    texel = (TILE[0] / n * 1000.0, TILE[1] / n * 1000.0)
    heading = rng.uniform(0.0, math.pi, 16)[index]
    profile = selva.blur(rng.random((1, 8192)), (1.2, 0.0))[0]
    across = (-X * np.sin(heading) + Y * np.cos(heading)) * 4000.0      # 0.25 mm per profile sample
    brushed = profile[np.mod(across.astype(np.int64), 8192)]
    brushed = (brushed - brushed.mean()) / (brushed.std() or 1.0)
    # Scuffs where feet have turned (soft arcs), fine scratches, and dust settled along the grooves.
    scratch = selva.scratches((n, n), (TILE[0] * 1000.0, TILE[1] * 1000.0), rng, 260, (10.0, 90.0), half_mm=0.18)
    scuff = selva.smoothstep(0.6, 0.85, selva.spectral_noise((n, n), rng, beta=2.2, low_cut=6.0)) * (1.0 - groove)
    dust = selva.smoothstep(0.0040, 0.0075, edge) * (1.0 - selva.smoothstep(0.0075, 0.016, edge)) * (0.4 + 0.6 * grime)

    base = 0.016 * tint * (0.75 + 0.5 * grime) * (1.0 + 0.06 * brushed) * (1.0 + 0.6 * scratch + 0.35 * scuff)
    albedo = np.stack([base, base * 1.05, base * 1.12], axis=2)
    albedo = albedo * (1.0 - groove[..., None] * 0.6) + worn[..., None] * np.array([0.07, 0.07, 0.075])
    albedo += inset[..., None] * 0.012 + dust[..., None] * np.array([0.022, 0.020, 0.018])

    core = 1.0 - selva.smoothstep(0.0008, 0.0030, edge)
    halo = 0.18 * (1.0 - selva.smoothstep(0.0030, 0.0120, edge))
    emissive = np.maximum(core, halo)

    height = -4.0 * groove - 2.5 * bevel * (1.0 - groove) - 0.35 * inset + 0.06 * speckle + 0.015 * brushed - 0.12 * scratch
    occlusion = np.minimum(1.0 - 0.55 * groove - 0.15 * bevel,
                           selva.occlusion(height, texel, radii_mm=(2.0, 6.0, 20.0), strength=0.6))
    roughness = np.clip(0.62 + 0.18 * (grime - 0.5) - 0.25 * worn + 0.3 * groove + 0.05 * brushed - 0.12 * scuff
                        + 0.1 * dust, 0.05, 1.0)
    metallic = np.clip(0.15 + 0.75 * worn + 0.3 * scratch, 0.0, 1.0)

    selva.save_map(ctx, "SelvaDeck_Top", "Albedo", albedo)
    selva.save_map(ctx, "SelvaDeck_Top", "Normal", selva.normal_map(height, texel))
    selva.save_map(ctx, "SelvaDeck_Top", "ORM", np.stack([occlusion, roughness, metallic], axis=2))
    selva.save_map(ctx, "SelvaDeck_Top", "Emissive", emissive)


# ---------------------------------------------------------------- SelvaDeck_Trim: metal, bollards, lenses, brocade

def trim_maps(ctx, rng):
    n = TRIM_MAP
    u = (np.arange(n) + 0.5) / n
    v = (np.arange(n) + 0.5) / n
    U, V = np.meshgrid(u, v)
    noise = selva.value_noise((n, n), (8, 32), rng, octaves=5)
    fine = selva.value_noise((n, n), (64, 128), rng, octaves=2)

    def rows(band):
        return (V >= band[0]) & (V < band[1])

    # Dark gunmetal everywhere to start; height in mm.
    albedo = np.stack([0.028 + 0.02 * noise] * 3, axis=2) * np.array([1.0, 1.02, 1.08])
    emissive = np.zeros((n, n, 3))
    height = 0.08 * fine
    roughness = 0.42 + 0.2 * noise
    metallic = np.full((n, n), 0.85)
    occlusion = np.ones((n, n))

    # The bollard post: graphite paint with a hazard band low on it and a pale reflector ring under the housing.
    body = rows((0.30, 0.56))
    hazard = rows((0.315, 0.37)) & (np.mod(U * 8.0 + (V - 0.315) * 40.0, 1.0) < 0.5)
    reflector = rows((0.535, 0.545))
    albedo[body] = 0.022 + 0.01 * noise[body][:, None]
    metallic[body] = 0.2
    roughness[body] = 0.55
    albedo[hazard] = np.array([0.55, 0.32, 0.005])
    albedo[reflector] = np.array([0.35, 0.36, 0.38])
    roughness[reflector] = 0.2

    # The lens: frosted sodium glass behind six guard bars, brightest at its middle.
    lens = rows(LENS)
    bars = lens & (np.mod(U * 6.0, 1.0) < 0.10)
    glass = lens & ~bars
    across = np.clip((V - LENS[0]) / (LENS[1] - LENS[0]), 0.0, 1.0)
    glow = 0.55 + 0.45 * np.sin(across * math.pi)
    albedo[glass] = np.array([0.55, 0.42, 0.25])
    emissive[glass] = glow[glass][:, None] * np.ones(3)
    roughness[glass] = 0.25
    metallic[glass] = 0.0
    height[bars] += 0.6

    # The brocade band: the marimba's frieze (white line art, coloured as the weavers do), inlaid in the metal.
    frieze_rows = rows(FRIEZE)
    count = int(frieze_rows[:, 0].sum())
    glow_art, coverage = brocade.draw(n, count)
    start = int(np.argmax(frieze_rows[:, 0]))
    sl = slice(start, start + count)
    emissive[sl] = glow_art
    albedo[sl] = albedo[sl] * (1.0 - coverage[..., None]) + coverage[..., None] * (0.04 + glow_art * 0.22)
    height[sl] -= 0.35 * coverage
    roughness[sl] = roughness[sl] * (1.0 - coverage) + 0.35 * coverage
    metallic[sl] = metallic[sl] * (1.0 - coverage) + 0.3 * coverage

    # Wear (the texture-quality pass): scratches through the gunmetal and the bollards' paint, the hazard band chipped,
    # grime settling under the housing; the relief's occlusion.
    detail = np.random.default_rng(SEED + 1)
    scratch = selva.scratches((n, n), (n * 1.2, n * 1.2), detail, 260, (6.0, 50.0), half_mm=0.3)
    chips = hazard & (selva.spectral_noise((n, n), detail, beta=2.6, low_cut=8.0) > 0.66)
    metal_parts = ~(glass | rows(FRIEZE))
    albedo[metal_parts] += (0.1 * scratch[metal_parts])[:, None]
    roughness[metal_parts] -= 0.12 * scratch[metal_parts]
    albedo[chips] = np.array([0.06, 0.06, 0.065])
    metallic[chips] = 0.8
    under = rows((0.50, 0.535)) * (0.5 + 0.5 * noise)
    albedo *= (1.0 - 0.3 * under)[..., None]
    height -= 0.15 * scratch + 0.1 * chips
    occlusion = selva.occlusion(height, (1.2, 1.2), radii_mm=(2.0, 6.0), strength=0.6)
    albedo *= (0.88 + 0.12 * occlusion)[..., None]

    texel = (1.2, 1.2)
    selva.save_map(ctx, "SelvaDeck_Trim", "Albedo", albedo)
    selva.save_map(ctx, "SelvaDeck_Trim", "Normal", selva.normal_map(height, texel))
    selva.save_map(ctx, "SelvaDeck_Trim", "ORM", np.stack([occlusion, np.clip(roughness, 0.05, 1.0), metallic], axis=2))
    selva.save_map(ctx, "SelvaDeck_Trim", "Emissive", emissive)
