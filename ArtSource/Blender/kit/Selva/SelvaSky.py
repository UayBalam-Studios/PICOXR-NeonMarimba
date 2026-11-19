"""Selva sky (PRD GM-20, Phase 10): the night over the forest from the reference demo, as an equirectangular colour map
(SelvaSky_Sky, 2048 × 1024) that NM_Sky lays over the palette gradient, and the dome it is drawn on.

The map (u = 0.5 straight ahead, toward the temple; v = 0.5 at the horizon): a deep violet zenith; the warm glow of
the megastructure's city low over the temple, magenta into amber; a cooler teal haze behind the player; banks of
cloud low in the sky, lit from below where the glow is; and a faint Milky Way with dust lanes. Stars are NM_Sky's own.
It is a large area: NM_Sky reads only the palette and one flash-limited channel. Nothing in it moves (XR-06).

The dome: a latitude-longitude sphere of the layout's sky radius, facing inward, with UV0 as the map's (not used by
NM_Sky, which samples by direction, but part of the mesh contract). Not lightmapped."""

import math

import numpy as np

import _selva as selva
import nm_blender as nm

SEED = 3103
SIZE = (2048, 1024)
SEGMENTS = 48
RINGS = 21
TRIANGLE_BUDGET = 2000

ZENITH = np.array([0.0035, 0.0035, 0.011])
HIGH = np.array([0.007, 0.006, 0.020])
LOW = np.array([0.018, 0.013, 0.034])
HAZE = np.array([0.050, 0.040, 0.062])
CITY = np.array([0.150, 0.060, 0.085])         # magenta, low over the temple
CITY_CORE = np.array([0.20, 0.10, 0.045])      # amber at its heart
BEHIND = np.array([0.022, 0.042, 0.050])       # teal haze behind the player
MILKY = np.array([0.012, 0.011, 0.018])


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    sky_map(ctx, rng)

    radius = selva.layout()["skyRadius"]
    b = dome(radius)
    triangles = b.finish(sharp_angle=math.radians(179.0))
    obj = b.to_object(ctx)
    mesh, _ = selva.export_module(ctx, obj, "Dome")
    selva.write_sidecar(ctx, "SelvaSky", [selva.module_entry("Dome", mesh, triangles, TRIANGLE_BUDGET, is_static=False)])
    print(f"[SelvaSky] Dome: {triangles} triangles")


def direction(u, v):
    """The Blender direction for a map coordinate: azimuth from +y (the temple) toward +x, elevation up."""
    azimuth = (u - 0.5) * 2.0 * math.pi
    elevation = (v - 0.5) * math.pi
    return (math.cos(elevation) * math.sin(azimuth), math.cos(elevation) * math.cos(azimuth), math.sin(elevation))


def dome(radius):
    b = selva.Builder("Dome")
    rows = []
    for j in range(RINGS + 1):
        v = j / RINGS
        rows.append([b.vert(tuple(radius * c for c in direction(i / SEGMENTS, v))) for i in range(SEGMENTS + 1)])
    for j in range(RINGS):
        for i in range(SEGMENTS):
            uvs = [(i / SEGMENTS, j / RINGS), ((i + 1) / SEGMENTS, j / RINGS), ((i + 1) / SEGMENTS, (j + 1) / RINGS),
                   (i / SEGMENTS, (j + 1) / RINGS)]
            quad = [rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]]
            centre = sum((q.co for q in quad), quad[0].co * 0.0) / 4.0
            if j == 0 or j == RINGS - 1:            # the poles: a triangle instead of a quad
                keep = [0, 2, 3] if j == 0 else [0, 1, 2]
                quad = [quad[k] for k in keep]
                uvs = [uvs[k] for k in keep]
            b.face(quad, uvs, facing=tuple(-c for c in centre))
    return b


def sky_map(ctx, rng):
    width, height = SIZE
    u = (np.arange(width) + 0.5) / width
    v = (np.arange(height) + 0.5) / height
    U, V = np.meshgrid(u, v)
    azimuth = (U - 0.5) * 360.0                                  # degrees, 0 toward the temple
    elevation = (V - 0.5) * 180.0
    up = np.clip(elevation / 90.0, 0.0, 1.0)

    # The gradient, horizon to zenith.
    colour = np.where((up < 0.18)[..., None], LOW + (HIGH - LOW) * (up / 0.18)[..., None],
                      HIGH + (ZENITH - HIGH) * selva.smoothstep(0.18, 1.0, up)[..., None])
    haze = np.exp(-np.abs(elevation) / 7.0)
    colour = colour * (1.0 - haze[..., None]) + HAZE * haze[..., None]

    # The city's glow over the temple and the cool haze behind.
    ahead = np.exp(-(azimuth / 38.0) ** 2)
    behind = np.exp(-((np.abs(azimuth) - 180.0) / 70.0) ** 2)
    glow = ahead * np.exp(-np.maximum(elevation, 0.0) / 9.0)
    core = np.exp(-(azimuth / 12.0) ** 2) * np.exp(-np.maximum(elevation, 0.0) / 3.5)
    colour += CITY * glow[..., None] + CITY_CORE * core[..., None]
    colour += BEHIND * (behind * np.exp(-np.maximum(elevation, 0.0) / 12.0))[..., None]

    # Stratus banks 3–26° up, stretched along the horizon: dark, their undersides lit where the city glows.
    shape = selva.spectral_noise((height, width), rng, beta=3.2, low_cut=3.0, stretch=(3.0, 1.0))
    band = selva.smoothstep(2.0, 7.0, elevation) * (1.0 - selva.smoothstep(14.0, 26.0, elevation))
    # Billows inside the banks and their lit undersides (the texture-quality pass, from its own generator so the banks'
    # shapes and the Milky Way stay where they were).
    detail = np.random.default_rng(SEED + 1)
    billow = selva.spectral_noise((height, width), detail, beta=2.2, low_cut=12.0, stretch=(2.0, 1.0))
    shape = shape + 0.12 * (billow - 0.5)
    cloud = 0.75 * selva.smoothstep(0.50, 0.72, shape) * band
    lit = glow + 0.8 * core
    underside = np.clip(cloud - np.roll(cloud, 3, axis=0), 0.0, 1.0) * 4.0     # the bank's lower edge (row 0 is the nadir)
    cloud_colour = np.array([0.008, 0.008, 0.014]) * (0.8 + 0.4 * billow[..., None]) + \
        (CITY * 0.45)[None, None, :] * lit[..., None] * (0.7 + 0.6 * billow[..., None])
    colour = colour * (1.0 - cloud[..., None]) + cloud_colour * cloud[..., None]
    colour += (CITY * 0.35)[None, None, :] * (np.clip(underside, 0.0, 1.0) * (0.3 + lit))[..., None]
    # Faint cirrus high up, lit a little by the city.
    cirrus = selva.smoothstep(0.58, 0.78, selva.spectral_noise((height, width), detail, beta=2.4, low_cut=4.0, stretch=(6.0, 1.0)))
    cirrus *= selva.smoothstep(24.0, 34.0, elevation) * (1.0 - selva.smoothstep(55.0, 70.0, elevation))
    colour += (np.array([0.006, 0.006, 0.010]) + CITY * 0.12 * (0.3 + glow[..., None] * 3.0)) * (0.35 * cirrus)[..., None]

    # The Milky Way: a band along a great circle tilted 60° from the horizon, dust lanes through it.
    x, y, z = (np.cos(np.radians(elevation)) * np.sin(np.radians(azimuth)),
               np.cos(np.radians(elevation)) * np.cos(np.radians(azimuth)), np.sin(np.radians(elevation)))
    tilt = math.radians(60.0)
    pole = np.array([math.sin(tilt) * math.sin(math.radians(35.0)), math.sin(tilt) * math.cos(math.radians(35.0)), math.cos(tilt)])
    offset = np.degrees(np.arcsin(np.clip(x * pole[0] + y * pole[1] + z * pole[2], -1.0, 1.0)))
    dust = selva.spectral_noise((height, width), rng, beta=2.6, low_cut=8.0)
    milky = np.exp(-(offset / 9.0) ** 2) * (0.4 + 0.9 * selva.smoothstep(0.35, 0.7, dust)) * selva.smoothstep(8.0, 25.0, elevation)
    milky *= 1.0 - cloud
    colour += MILKY * milky[..., None]

    # Below the horizon: the haze darkening (NM_Sky fades into the ground colour there).
    below = selva.smoothstep(0.0, 12.0, -elevation)
    colour = colour * (1.0 - below[..., None]) + (HAZE * 0.35) * below[..., None]
    selva.save_map(ctx, "SelvaSky", "Sky", colour)
