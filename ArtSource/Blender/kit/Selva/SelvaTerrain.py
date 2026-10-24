"""Selva terrain (PRD GM-20, Phase 10): the forest floor from the deck's skirt to about 100 m, so the temple stands on
ground. Dark wet soil under leaf litter, threaded with glowing mycelium (the demo's veins), on a tiling 4 m texture
set; the emission is a large area, so it reads the safe rms channel (AR_Terrain_Mycelium). Ripples run over it.

The mesh is polar: rays every 2.5° (the deck's corners fall on rays) from the deck's skirt foot (the hexagon of corner
radius 3.75 at y -0.16, where the deck meets it) out through rings that widen with distance. Its height undulates
more the farther it is, but stays level under everything the layout places (selva_layout.json: pads around each
placement and the temple's footprint) and rises from the skirt's foot to 0 within 0.7 m. Past 100 m it drops away
under the horizon. Two modules, so the lightmap spends its texels near the player: TerrainNear (to 12 m) and
TerrainFar."""

import math

import numpy as np

import _selva as selva
import nm_blender as nm

SEED = 3102
MAP = 1024
TILE = 4.0                     # meters per texture repeat
RAYS = 144                     # 2.5° apart; 30° + 60°k fall on rays
NEAR_RINGS = [4.0, 4.4, 4.9, 5.5, 6.2, 7.0, 7.9, 8.9, 10.0, 11.0, 12.0]
FAR_RINGS = [12.0, 13.4, 15.0, 16.8, 18.8, 21.0, 23.5, 26.3, 29.5, 33.0, 37.0, 41.5, 46.5, 52.0, 58.0, 65.0, 73.0,
             82.0, 91.0, 100.0]
EDGE = (104.0, -6.0)           # the drop under the horizon past the last ring
RISE = 0.7                     # from the skirt's foot up to the level ground
TEMPLE_MARGIN = 2.0            # level ground around the temple's footprint
PAD_RADII = {"heliconias": 0.5, "lanternPods": 0.4, "speakers": 1.2, "lamps": 0.5, "stelae": 1.2, "ceibas": 3.0,
             "signs": 0.8, "understory": 0.6, "farCeibas": 2.0}
PAD_FALLOFF = 2.5
TRIANGLE_BUDGETS = {"TerrainNear": 4000, "TerrainFar": 7000}


def build(ctx):
    nm.reset_scene(SEED)
    layout = selva.layout()
    rng = np.random.default_rng(SEED)
    terrain_maps(ctx, rng)

    heights = Heights(layout)
    entries = []
    for name, rings, edge in (("TerrainNear", NEAR_RINGS, False), ("TerrainFar", FAR_RINGS, True)):
        b = build_rings(name, layout, rings, heights, inner_hex=name == "TerrainNear", edge=edge)
        triangles = b.finish(sharp_angle=math.radians(80.0))
        obj = b.to_object(ctx)
        selva.lightmap_unwrap(obj, planar=True)
        mesh, _ = selva.export_module(ctx, obj, name)
        entries.append(selva.module_entry(name, mesh, triangles, TRIANGLE_BUDGETS[name]))
        print(f"[SelvaTerrain] {name}: {triangles} triangles")
    selva.write_sidecar(ctx, "SelvaTerrain", entries)


class Heights:
    """The ground's height at a point (Blender x, y): level pads under the layout's placements and the temple, an
    undulation that grows with distance, the rise from the deck's skirt, and the drop at the far edge."""

    def __init__(self, layout):
        pads = []
        for key, radius in PAD_RADII.items():
            for point in layout[key]:
                x, y, _ = selva.to_blender(point)
                pads.append((x, y, radius * point.get("scale", 1.0) if key in ("understory", "farCeibas") else radius))
        self.pads = np.array(pads)
        temple = selva.to_blender(layout["temple"])
        self.temple = (temple[0], temple[1], layout["templeBase"] * 0.5)
        self.skirt = layout["deckSkirtRadius"]
        self.depth = layout["deckSkirtDepth"]

    def __call__(self, x, y, foot):
        x, y = np.asarray(x, dtype=float), np.asarray(y, dtype=float)
        r = np.hypot(x, y)
        amplitude = 0.35 * selva.smoothstep(4.5, 12.0, r) + 2.2 * selva.smoothstep(12.0, 60.0, r)
        undulation = (selva.point_noise(x, y, 0.045, SEED, octaves=5) - 0.5) * 2.0

        level = np.zeros_like(r)
        for px, py, radius in self.pads:
            d = np.hypot(x - px, y - py)
            level = np.maximum(level, 1.0 - selva.smoothstep(radius, radius + PAD_FALLOFF, d))
        tx, ty, half = self.temple
        outside = np.maximum(np.abs(x - tx) - half - TEMPLE_MARGIN, np.abs(y - ty) - half - TEMPLE_MARGIN)
        level = np.maximum(level, 1.0 - selva.smoothstep(0.0, 8.0, outside))

        height = amplitude * undulation * (1.0 - level)
        height -= self.depth * (1.0 - selva.smoothstep(0.0, RISE, r - foot))
        height -= 2.0 * selva.smoothstep(85.0, 100.0, r)
        return height


def hex_foot(angle, skirt):
    """Where a ray at `angle` (radians from +y toward +x) meets the deck's skirt foot (corner radius `skirt`)."""
    apothem = skirt * math.cos(math.radians(30.0))
    offset = (math.degrees(angle) % 60.0) - 30.0      # from the nearest edge's normal (edge normals at 0°, 60°, …)
    return apothem / math.cos(math.radians(offset))


def build_rings(name, layout, rings, heights, inner_hex, edge):
    b = selva.Builder(name)
    skirt, depth = layout["deckSkirtRadius"], layout["deckSkirtDepth"]
    angles = [2.0 * math.pi * i / RAYS for i in range(RAYS)]
    feet = np.array([hex_foot(a, skirt) for a in angles])
    sin, cos = np.sin(angles), np.cos(angles)

    radii = ([None] if inner_hex else []) + list(rings)
    rows = []
    for radius in radii:
        r = feet if radius is None else np.full(RAYS, radius)
        x, y = r * sin, r * cos
        z = np.full(RAYS, -depth) if radius is None else heights(x, y, feet)
        rows.append([b.vert((float(x[i]), float(y[i]), float(z[i]))) for i in range(RAYS)])
    if edge:
        x, y = EDGE[0] * sin, EDGE[0] * cos
        rows.append([b.vert((float(x[i]), float(y[i]), EDGE[1])) for i in range(RAYS)])

    for row in rows:
        row.append(row[0])                      # close the ring
    b.grid(rows, lambda r, c: (rows[r][c].co.x / TILE, rows[r][c].co.y / TILE), facing=(0.0, 0.0, 1.0))
    return b


# ---------------------------------------------------------------- SelvaTerrain: soil, litter, mycelium

STRANDS = 26
STRAND_STEPS = (40, 70)
STEP_MM = (22.0, 40.0)
STRAND_HALF_MM = 3.2
FORK = 0.09


def mycelium(rng):
    """Random-walk strands with forks, as segments (x0, y0, x1, y1, half width, brightness) in mm on the tile."""
    sheet = TILE * 1000.0
    segments = []
    for _ in range(STRANDS):
        stack = [(rng.uniform(0, sheet), rng.uniform(0, sheet), rng.uniform(0, 2 * math.pi),
                  int(rng.integers(*STRAND_STEPS)), STRAND_HALF_MM, 1.0)]
        while stack:
            x, y, angle, steps, half, value = stack.pop()
            for _ in range(steps):
                angle += rng.normal(0.0, 0.32)
                step = rng.uniform(*STEP_MM)
                nx, ny = x + step * math.cos(angle), y + step * math.sin(angle)
                kx, ky = math.floor(x / sheet) * sheet, math.floor(y / sheet) * sheet
                segments.append((x - kx, y - ky, nx - kx, ny - ky, half, value))
                if rng.random() < FORK and half > 0.9:
                    turn = rng.choice((-1.0, 1.0)) * rng.uniform(0.5, 1.1)
                    stack.append((nx, ny, angle + turn, max(6, int(steps * 0.55)), half * 0.6, value * 0.75))
                x, y, half = nx, ny, half * 0.99
    return segments

def terrain_maps(ctx, rng):
    n = MAP
    texel = TILE * 1000.0 / n                                   # mm per pixel
    clumps = selva.value_noise((n, n), (6, 6), rng, octaves=6)
    moisture = selva.value_noise((n, n), (3, 3), rng, octaves=3)
    grit = selva.value_noise((n, n), (96, 96), rng, octaves=2)

    soil = np.array([0.020, 0.014, 0.010]) * (0.7 + 0.6 * clumps[..., None])
    albedo = soil * (1.0 - 0.35 * moisture[..., None])
    height = 4.0 * (clumps - 0.5) + 0.4 * grit
    roughness = 0.92 - 0.45 * selva.smoothstep(0.55, 0.8, moisture)
    occlusion = np.ones((n, n))

    # Leaf litter: fallen leaves, brown, rust and olive, darker along the midrib; wrapping at the tile's edges.
    litter = np.zeros((n, n))
    colours = np.array([[0.035, 0.020, 0.010], [0.055, 0.022, 0.008], [0.030, 0.032, 0.012], [0.020, 0.014, 0.010]])
    for _ in range(420):
        length = rng.uniform(60.0, 150.0) / texel
        width = length * rng.uniform(0.28, 0.42)
        angle = rng.uniform(0.0, math.pi)
        cx, cy = rng.uniform(0, n), rng.uniform(0, n)
        reach = int(length * 0.6) + 2
        xs = np.arange(int(cx) - reach, int(cx) + reach)
        ys = np.arange(int(cy) - reach, int(cy) + reach)
        gx, gy = np.meshgrid(xs + 0.5 - cx, ys + 0.5 - cy)
        along = gx * math.cos(angle) + gy * math.sin(angle)
        across = -gx * math.sin(angle) + gy * math.cos(angle)
        shape = (along / (length * 0.5)) ** 2 + (across / (width * 0.5 * (1.0 - 0.6 * (along / length + 0.5) ** 2))) ** 2
        cover = np.clip((1.0 - shape) * 6.0, 0.0, 1.0)
        midrib = np.exp(-(across / 0.8) ** 2) * (np.abs(along) < length * 0.48)
        idx = np.ix_(ys % n, xs % n)
        colour = colours[rng.integers(len(colours))] * rng.uniform(0.8, 1.2)
        albedo[idx] = albedo[idx] * (1.0 - cover[..., None]) + cover[..., None] * colour * (1.0 - 0.4 * midrib[..., None])
        litter[idx] = np.maximum(litter[idx], cover)
        height[idx] = np.maximum(height[idx], height[idx] * (1.0 - cover) + cover * (2.0 - 0.4 * midrib))
    roughness = roughness * (1.0 - litter) + 0.7 * litter

    # Mycelium: strands wandering over the soil and branching, thinner and dimmer with each fork; patchy, glowing.
    patch = selva.smoothstep(0.3, 0.7, selva.spectral_noise((n, n), rng, beta=3.0))
    threads = selva.strokes((n, n), (TILE * 1000.0, TILE * 1000.0), mycelium(rng))
    veins = threads * (0.3 + 0.7 * patch) * (1.0 - 0.7 * litter)
    spores = (grit > 0.93) * patch * 0.8
    albedo = albedo * (1.0 - veins[..., None]) + veins[..., None] * np.array([0.30, 0.32, 0.27])
    height += 0.6 * veins
    roughness = roughness * (1.0 - veins) + 0.45 * veins
    emissive = np.clip(veins + spores, 0.0, 1.0)

    low = selva.smoothstep(-2.0, 1.0, height)
    occlusion = 0.6 + 0.4 * low
    selva.save_map(ctx, "SelvaTerrain", "Albedo", albedo)
    selva.save_map(ctx, "SelvaTerrain", "Normal", selva.normal_map(height, (texel, texel)))
    selva.save_map(ctx, "SelvaTerrain", "ORM", np.stack([occlusion, np.clip(roughness, 0.05, 1.0), np.zeros((n, n))], axis=2))
    selva.save_map(ctx, "SelvaTerrain", "Emissive", emissive)
