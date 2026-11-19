"""Selva terrain (PRD GM-20, Phase 10): the forest floor from the deck's skirt to about 100 m, so the temple stands on
ground. The demo's floor: cast concrete slabs, cracked and mossy, wet in places, with circuit traces glowing in them, on a
tiling 4 m texture set; the emission is a large area, so it reads the safe rms channel (AR_Terrain_Mycelium). Ripples
run over it.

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
MAP = 2048
TILE = 4.0                     # meters per texture repeat
RAYS = 144                     # 2.5° apart; 30° + 60°k fall on rays
NEAR_RINGS = [4.0, 4.4, 4.9, 5.5, 6.2, 7.0, 7.9, 8.9, 10.0, 11.0, 12.0]
FAR_RINGS = [12.0, 13.4, 15.0, 16.8, 18.8, 21.0, 23.5, 26.3, 29.5, 33.0, 37.0, 41.5, 46.5, 52.0, 58.0, 65.0, 73.0,
             82.0, 91.0, 100.0]
EDGE = (104.0, -6.0)           # the drop under the horizon past the last ring
RISE = 0.7                     # from the skirt's foot up to the level ground
TEMPLE_MARGIN = 2.0            # level ground around the temple's footprint
PAD_RADII = {"heliconias": 0.5, "noteBeacons": 0.4, "speakers": 1.2, "lamps": 0.5, "stelae": 1.2, "ceibas": 5.0,
             "signs": 0.8, "understory": 0.6, "farCeibas": 2.0, "machines": 2.2, "pipeRack": 1.8,
             "props": 0.8}
RIVER_DEPTH = 1.3              # the bed's depth under the banks at the river's middle
RIVER_BANK = 0.6               # the bank rises above the water just inside its edge (the strip hides under it)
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
        sluice = layout.get("sluice")
        if sluice:
            x, y, _ = selva.to_blender(sluice)
            pads.append((x, y, 6.0))
        self.pads = np.array(pads)
        river = layout.get("river", [])
        self.river = [(selva.to_blender(p)[0], selva.to_blender(p)[1], p["scale"] * 0.5) for p in river]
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

        # The river: the distance to its path and the half-width there; a bed sunk under it, its banks sloping up.
        carve = np.zeros_like(r)
        for (ax, ay, aw), (bx, by, bw) in zip(self.river, self.river[1:]):
            dx, dy = bx - ax, by - ay
            t = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0.0, 1.0)
            d = np.hypot(x - (ax + t * dx), y - (ay + t * dy))
            w = aw + (bw - aw) * t
            carve = np.maximum(carve, 1.0 - selva.smoothstep(w * 0.3, w + RIVER_BANK, d))
        level = np.maximum(level, carve)

        height = amplitude * undulation * (1.0 - level) - RIVER_DEPTH * carve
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

TRACES = 12                    # circuit traces per tile
SLAB = (1.0, 0.8)              # meters: a slab's width and depth (rows staggered by half a slab)


def circuit(rng):
    """Circuit traces over the slabs, as the demo's ground: runs at 0°, 45° and 90° that turn now and then by 45°,
    branching, a node (a dot) at each end. Segments (x0, y0, x1, y1, half width, value) in mm on the tile."""
    sheet = TILE * 1000.0
    segments, nodes = [], []
    for _ in range(TRACES):
        stack = [(rng.uniform(0, sheet), rng.uniform(0, sheet), int(rng.integers(0, 8)), int(rng.integers(3, 7)), 2.0, 0.85)]
        while stack:
            x, y, heading, runs, half, value = stack.pop()
            for _ in range(runs):
                length = rng.uniform(150.0, 900.0)
                angle = heading * math.pi / 4.0
                nx, ny = x + length * math.cos(angle), y + length * math.sin(angle)
                segments.append((x, y, nx, ny, half, value))
                if rng.random() < 0.18 and half > 1.4:
                    stack.append((nx, ny, (heading + rng.choice((-2, 2))) % 8, max(2, runs // 2), half * 0.6, value * 0.8))
                heading = (heading + rng.choice((-1, 0, 0, 1))) % 8
                x, y = nx, ny
            nodes.append((x, y, half * 2.6, value))
    # Wrap into the tile: strokes() repeats segments across its edges.
    wrapped = [(x0 % sheet, y0 % sheet, x0 % sheet + (x1 - x0), y0 % sheet + (y1 - y0), h, v) for x0, y0, x1, y1, h, v in segments]
    dots = [(x % sheet, y % sheet, x % sheet + 0.01, y % sheet, r, v) for x, y, r, v in nodes]
    return wrapped, dots


def terrain_maps(ctx, rng):
    """The demo's ground (its ground2 maps): cast concrete slabs, staggered, cracked at their joints, moss filling the
    joints and taking whole slabs, dark stains with wet patches that shine, a little leaf litter, and circuit traces cut
    into the slabs and glowing (the safe rms channel tints them)."""
    n = MAP
    texel = TILE * 1000.0 / n                                   # mm per pixel
    s = (np.arange(n) + 0.5) / n * TILE
    X, Y = np.meshgrid(s, s)
    stains = selva.spectral_noise((n, n), rng, beta=2.6, low_cut=2.0)
    moss_noise = selva.spectral_noise((n, n), rng, beta=1.8, low_cut=6.0)
    grit = selva.spectral_noise((n, n), rng, beta=1.0, low_cut=40.0)
    wobble = selva.spectral_noise((n, n), rng, beta=2.4, low_cut=8.0)

    # Slabs: rows SLAB[1] deep, every other row shifted half a slab; joints wobble a little, as cracks do.
    row = np.floor((Y + (wobble - 0.5) * 0.03) / SLAB[1])
    shifted = X + np.mod(row, 2.0) * SLAB[0] * 0.5 + (wobble - 0.5) * 0.03
    col = np.floor(shifted / SLAB[0])
    jx = np.abs(np.mod(shifted, SLAB[0]) - SLAB[0] * 0.5) > SLAB[0] * 0.5 - 0.012
    jy = np.abs(np.mod(Y + (wobble - 0.5) * 0.03, SLAB[1]) - SLAB[1] * 0.5) > SLAB[1] * 0.5 - 0.012
    joint = jx | jy
    slab_id = (row * 37.0 + col * 11.0) % 23.0
    slab_tone = 0.8 + 0.35 * np.mod(slab_id * 0.618, 1.0)
    # The joints' distance (m), for the slabs' worn arrises: the cast edges round off and chip toward the joint.
    gap = np.minimum(SLAB[0] * 0.5 - np.abs(np.mod(shifted, SLAB[0]) - SLAB[0] * 0.5),
                     SLAB[1] * 0.5 - np.abs(np.mod(Y + (wobble - 0.5) * 0.03, SLAB[1]) - SLAB[1] * 0.5))
    arris = 1.0 - selva.smoothstep(0.012, 0.04 + 0.03 * grit, gap)
    chipped = arris * selva.smoothstep(0.55, 0.7, grit + 0.4 * (wobble - 0.5)) * (1.0 - joint)
    # The concrete's aggregate and pores: small stones a few millimetres to a centimetre across, some showing paler or
    # darker through the worn surface, and bug holes.
    f1, _, index = selva.cells((n, n), (360, 360), rng)
    pebble = selva.ids_random(index, rng)
    aggregate = (1.0 - selva.smoothstep(0.22, 0.4, f1)) * (pebble > 0.35)
    pores = (1.0 - selva.smoothstep(0.05, 0.13, f1)) * (pebble < 0.05)
    cracks = selva.strokes((n, n), (TILE * 1000.0, TILE * 1000.0),
                           [(x, y, x + math.cos(a) * l, y + math.sin(a) * l, 0.6, 1.0)
                            for x, y, a, l in zip(rng.uniform(0, TILE * 1000.0, 24), rng.uniform(0, TILE * 1000.0, 24),
                                                  rng.uniform(0, math.pi, 24), rng.uniform(80.0, 320.0, 24))])
    cracks = np.maximum(cracks, selva.blur(cracks, 2.0) * 0.6)
    grey = (0.15 + 0.08 * grit) * slab_tone * (1.0 - 0.55 * selva.smoothstep(0.55, 0.8, stains))
    grey = grey * (1.0 + 0.5 * aggregate * (pebble - 0.62)) * (1.0 - 0.5 * pores) * (1.0 + 0.25 * chipped)
    albedo = np.stack([grey, grey * 0.98, grey * 0.95], axis=2)
    albedo = albedo * (1.0 + 0.04 * (stains - 0.5))[..., None] * np.array([1.0, 1.0, 1.02])
    height = 0.6 * grit + 0.8 * np.mod(slab_id * 0.37, 1.0) - 2.0 * joint - 1.2 * arris * (0.3 + chipped) \
        + 0.25 * aggregate - 0.8 * pores - 0.9 * cracks

    # Moss: in every joint and spilling a little over the slabs' edges, and over some slabs in patches; cushions of it
    # stand up, their tips catching a yellower green.
    mossy_slab = np.mod(slab_id * 0.41, 1.0) < 0.38
    moss = np.clip(selva.smoothstep(0.45, 0.7, moss_noise) * (0.35 + 0.65 * mossy_slab) + joint * 0.9, 0.0, 1.0)
    moss = np.clip(moss + arris * selva.smoothstep(0.5, 0.75, moss_noise) * 0.8 + cracks * 0.5 * (moss_noise > 0.5), 0.0, 1.0)
    c1, _, cushion_id = selva.cells((n, n), (220, 220), rng)
    cushion = (1.0 - selva.smoothstep(0.0, 0.7, c1)) * (0.6 + 0.4 * selva.ids_random(cushion_id, rng))
    moss_colour = np.array([0.020, 0.058, 0.014]) * (0.7 + 0.6 * grit[..., None])
    moss_colour = moss_colour * (1.0 - cushion[..., None]) + np.array([0.055, 0.095, 0.020]) * cushion[..., None]
    albedo = albedo * (1.0 - moss[..., None]) + moss_colour * moss[..., None]
    height += moss * (0.4 + 0.6 * cushion)
    roughness = 0.82 - 0.15 * moss + 0.06 * aggregate

    # Wet patches in the stains: dark and glossy, catching the reflection probe.
    wet = selva.smoothstep(0.66, 0.78, stains) * (1.0 - joint)
    albedo *= (1.0 - 0.3 * wet[..., None])
    roughness = roughness * (1.0 - wet) + 0.12 * wet
    # Water fills the pores and the aggregate's relief: the wet patches stay mirror-smooth.
    height = height * (1.0 - wet) + selva.blur(height, 6.0) * wet

    # Leaf litter, mostly where moss grows: leaves in the forest's browns, a few still green or turning yellow, each
    # with its midrib and a darker rim, some curled; and twigs.
    litter = np.zeros((n, n))
    colours = np.array([[0.035, 0.020, 0.010], [0.055, 0.022, 0.008], [0.030, 0.032, 0.012], [0.075, 0.042, 0.010],
                        [0.020, 0.012, 0.007], [0.022, 0.040, 0.012]])
    for _ in range(170):
        length = rng.uniform(60.0, 160.0) / texel
        width = length * rng.uniform(0.28, 0.42)
        angle = rng.uniform(0.0, 2.0 * math.pi)
        curl = rng.uniform(0.0, 0.9)
        cx, cy = rng.uniform(0, n), rng.uniform(0, n)
        reach = int(length * 0.6) + 2
        xs = np.arange(int(cx) - reach, int(cx) + reach)
        ys = np.arange(int(cy) - reach, int(cy) + reach)
        gx, gy = np.meshgrid(xs + 0.5 - cx, ys + 0.5 - cy)
        along = gx * math.cos(angle) + gy * math.sin(angle)
        across = -gx * math.sin(angle) + gy * math.cos(angle)
        half_width = width * 0.5 * (1.0 - 0.6 * (along / length + 0.5) ** 2)
        shape = (along / (length * 0.5)) ** 2 + (across / half_width) ** 2
        cover = np.clip((1.0 - shape) * 6.0, 0.0, 1.0)
        rim = selva.smoothstep(0.55, 0.95, shape) * cover
        midrib = np.exp(-(across / 0.9) ** 2) * (np.abs(along) < length * 0.5)
        veins = 0.5 + 0.5 * np.cos((along - np.abs(across) * 1.2) / max(width * 0.12, 1.0) * 2.0 * math.pi)
        idx = np.ix_(ys % n, xs % n)
        colour = colours[rng.integers(len(colours))] * rng.uniform(0.75, 1.25)
        leaf = colour * (1.0 - 0.4 * rim[..., None] + 0.12 * veins[..., None]) + midrib[..., None] * colour * 0.6
        albedo[idx] = albedo[idx] * (1.0 - cover[..., None]) + cover[..., None] * leaf
        litter[idx] = np.maximum(litter[idx], cover)
        lift = 1.2 + curl * 2.0 * (np.abs(across) / np.maximum(half_width, 1e-3)) ** 2
        height[idx] = np.maximum(height[idx], height[idx] * (1.0 - cover) + cover * (lift + 0.3 * midrib - 0.1 * veins))
    twigs = selva.strokes((n, n), (TILE * 1000.0, TILE * 1000.0),
                          [(x, y, x + math.cos(a) * l, y + math.sin(a) * l, rng.uniform(1.2, 3.0), 1.0)
                           for x, y, a, l in zip(rng.uniform(0, TILE * 1000.0, 40), rng.uniform(0, TILE * 1000.0, 40),
                                                 rng.uniform(0, math.pi, 40), rng.uniform(60.0, 260.0, 40))])
    albedo = albedo * (1.0 - twigs[..., None]) + twigs[..., None] * np.array([0.032, 0.020, 0.012])
    height = np.maximum(height, height * (1.0 - twigs) + twigs * 1.8)
    litter = np.maximum(litter, twigs)
    roughness = roughness * (1.0 - litter) + 0.7 * litter

    # Circuit traces: grooves in the slabs, glowing; nodes as dots.
    traces, dots = circuit(rng)
    lines = selva.strokes((n, n), (TILE * 1000.0, TILE * 1000.0), traces + dots)
    lines *= 1.0 - 0.6 * litter
    albedo = albedo * (1.0 - lines[..., None]) + lines[..., None] * np.array([0.02, 0.03, 0.02])
    height -= 0.8 * lines
    emissive = np.clip(lines, 0.0, 1.0)

    occlusion = selva.occlusion(height, (texel, texel), radii_mm=(4.0, 12.0, 40.0), strength=0.9)
    albedo *= (0.8 + 0.2 * occlusion)[..., None]
    selva.save_map(ctx, "SelvaTerrain", "Albedo", albedo)
    selva.save_map(ctx, "SelvaTerrain", "Normal", selva.normal_map(height, (texel, texel)))
    selva.save_map(ctx, "SelvaTerrain", "ORM", np.stack([occlusion, np.clip(roughness, 0.05, 1.0), np.zeros((n, n))], axis=2))
    selva.save_map(ctx, "SelvaTerrain", "Emissive", emissive)
