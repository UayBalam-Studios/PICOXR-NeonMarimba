"""Kiosco de Jovel's sky (PRD GM-35; the Kiosco feature, part 2; rebuilt in the Kiosco realism feature, part 1): a
clear highland night over San Cristóbal (2,200 m) as an equirectangular map that NM_Sky draws on the dome, its stars
NM_Sky's own (three layers, crisp at any resolution, PRD TECH-10) thickened where the map's alpha says.

The map (KioscoSky_Sky, 4096 × 2048, sRGB, no mipmaps; NM_Sky's frame: u = 0.5 straight ahead (+Z, toward the
cathedral), u = 0.75 to the player's right, v = 0.5 at the horizon, v = 1 the zenith; canvas row r is v = r / height):
- the night's gradient, near black overhead into añil and a dim violet-grey low down;
- the town's glow (sodium and LED) along the horizon, stronger where the valley's lights are;
- the Milky Way arching from the front-left horizon over the player's head to the back-right, its bright core low in
  front-left: star clouds, the Great Rift's dark lanes, warm toward the core and cool along the arms;
- thin cirrus and a few altocumulus banks low and mid sky, in perspective on a cloud layer, their undersides warm from
  the town and their edges silver toward the moon;
- the moon, front-right, 33° up: a disc with maria, a soft halo.
Its alpha is where NM_Sky's stars show and how thickly: 0.35 in clear sky, up to 1 in the Milky Way, none under cloud,
fading into the glow near the horizon and the moon's glare.

Module: Sky (NM_Sky; not lightmapped, no probes, no fog), a sphere of radius 800 m facing inward (NM_Sky samples by
direction; UV0 is part of the mesh contract). Nothing in it moves (XR-06)."""

import math

import numpy as np

import _kiosco as kk
import nm_blender as nm

SEED = 6109
BUDGETS = {"Sky": 1100}
RADIUS = 800.0
W, H = 4096, 2048
LOW = 1000                 # rows below this (more than 2.6° under the horizon) are the ground's fade


def build(ctx):
    nm.reset_scene(SEED)
    sky_map(ctx)
    sky = kk.KPart("Sky")

    def f(s, t):
        az, el = kk.TAU * s, -math.pi / 2.0 + math.pi * t
        p = [RADIUS * math.cos(el) * math.cos(az), RADIUS * math.sin(el), RADIUS * math.cos(el) * math.sin(az)]
        return p, (s, t)

    sky.surface(32, 16, f)  # (d/ds × d/dt) points inward: the sky faces the player
    kk.write_sidecar(ctx, [kk.export(ctx, sky, "Sky", BUDGETS["Sky"], lightmapped=False)], "KioscoSky")


# ---------------------------------------------------------------- noise on directions (no seam, no pole streaks)


def _hash3(ix, iy, iz, seed):
    h = (ix * 374761393 + iy * 668265263 + iz * 1440670441 + seed * 2246822519) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    h = h ^ (h >> 16)
    return (h & 0xFFFFFF).astype(np.float32) / np.float32(16777215.0)


def vnoise3(p, seed):
    """Value noise in 3D (0..1) at points p (..., 3)."""
    i = np.floor(p).astype(np.int64)
    f = (p - i).astype(np.float32)
    u = f * f * (3.0 - 2.0 * f)
    x, y, z = i[..., 0], i[..., 1], i[..., 2]

    def h(dx, dy, dz):
        return _hash3(x + dx, y + dy, z + dz, seed)

    def mix(a, b, t):
        return a + (b - a) * t

    x00 = mix(h(0, 0, 0), h(1, 0, 0), u[..., 0])
    x10 = mix(h(0, 1, 0), h(1, 1, 0), u[..., 0])
    x01 = mix(h(0, 0, 1), h(1, 0, 1), u[..., 0])
    x11 = mix(h(0, 1, 1), h(1, 1, 1), u[..., 0])
    return mix(mix(x00, x10, u[..., 1]), mix(x01, x11, u[..., 1]), u[..., 2])


def fbm3(p, seed, octaves=5, gain=0.5, lacunarity=2.03):
    total = np.zeros(p.shape[:-1], np.float32)
    amp, norm = 1.0, 0.0
    q = p.astype(np.float64)
    for o in range(octaves):
        total += amp * vnoise3(q, seed + 101 * o)
        norm += amp
        amp *= gain
        q = q * lacunarity + 17.3
    return total / norm


def direction(az_deg, el_deg):
    a, e = math.radians(az_deg), math.radians(el_deg)
    return np.array([math.sin(a) * math.cos(e), math.sin(e), math.cos(a) * math.cos(e)])


def lin(colour):
    return np.array(kk.lin(colour), np.float32)


def ramp(t, stops):
    t = np.clip(t, 0.0, 1.0)
    ts = [s[0] for s in stops]
    return np.stack([np.interp(t, ts, [float(s[1][c]) for s in stops]) for c in range(3)], axis=-1).astype(np.float32)


# ---------------------------------------------------------------- the map


def sky_map(ctx):
    rows = np.arange(LOW, H)
    el = ((rows + 0.5) / H - 0.5) * math.pi
    az = ((np.arange(W) + 0.5) / W - 0.5) * kk.TAU
    E, A = np.meshgrid(el, az, indexing="ij")
    d = np.stack([np.sin(A) * np.cos(E), np.sin(E), np.cos(A) * np.cos(E)], axis=-1)
    s = d[..., 1]
    up = np.clip(s, 0.0, 1.0)
    e_deg = np.degrees(E)

    # The night's gradient by elevation.
    colour = ramp(np.clip(e_deg / 90.0, 0.0, 1.0), [
        (0.0, lin("#2a2534")), (0.04, lin("#1b1a2c")), (0.12, lin("#111633")), (0.35, lin("#080d24")),
        (0.7, lin("#040817")), (1.0, lin("#02040c"))])

    # The town's glow, warmer and stronger toward the valley's lights, falling off within a few degrees.
    town = fbm3(np.stack([np.sin(A) * 1.6, np.zeros_like(A), np.cos(A) * 1.6], axis=-1), SEED + 1, octaves=3)
    strength = 0.55 + 0.9 * np.clip(town - 0.35, 0.0, 1.0)
    glow = np.exp(-np.maximum(e_deg, 0.0) / 6.5) * strength
    colour += glow[..., None] * lin("#ffa65e") * 0.05 + np.exp(-np.maximum(e_deg, 0.0) / 18.0)[..., None] * lin("#6a6aa0") * 0.012

    # The Milky Way: a great circle through its core (front-left, low) and a point high behind the player.
    core = direction(-38.0, 20.0)
    behind = direction(150.0, 62.0)
    pole = np.cross(core, behind)
    pole /= np.linalg.norm(pole)
    side = np.cross(pole, core)
    off = np.degrees(np.arcsin(np.clip(d @ pole, -1.0, 1.0)))                    # signed degrees from the plane
    along = np.degrees(np.arctan2(d @ side, d @ core))                           # degrees along it from the core
    near_core = np.exp(-(along / 40.0) ** 2)
    width = 6.0 + 6.5 * near_core
    band = np.exp(-(off / width) ** 2) * (0.3 + 0.7 * near_core + 0.15 * np.exp(-((along - 180.0) / 60.0) ** 2))
    mask = band > 0.01
    milky = np.zeros_like(band, dtype=np.float32)
    dm = d[mask]
    clouds_of_stars = fbm3(dm * 9.0, SEED + 2, octaves=6, gain=0.55)
    grain = fbm3(dm * 70.0, SEED + 8, octaves=3)
    dust = vnoise3(dm * 320.0, SEED + 9)
    rift_noise = fbm3(dm * 7.0, SEED + 3, octaves=5)
    rift_line = off[mask] - 2.0 * np.sin(np.radians(along[mask]) * 3.0) - 1.2
    rift = np.exp(-(rift_line / (0.28 * width[mask])) ** 2) * np.clip(1.6 * rift_noise - 0.2, 0.0, 1.0)
    lanes = np.clip(1.8 * fbm3(dm * 26.0, SEED + 4, octaves=4) - 0.7, 0.0, 1.0)
    milky[mask] = (band[mask] * (0.3 + 1.4 * np.clip(clouds_of_stars - 0.33, 0.0, 1.0)) * (0.45 + 1.1 * grain) * (0.7 + 0.6 * dust)
                   * (1.0 - 0.9 * rift) * (1.0 - 0.5 * lanes))
    tint = ramp(near_core, [(0.0, lin("#a9b8ff")), (0.5, lin("#e8e6f2")), (1.0, lin("#ffe2bf"))])
    horizon_fade = kk.selva.smoothstep(-1.0, 12.0, e_deg)
    colour += tint * (milky * 0.055 * horizon_fade)[..., None]
    # A faint green airglow band, as dark highland skies have.
    colour += np.exp(-((e_deg - 14.0) / 8.0) ** 2)[..., None] * lin("#3f5e48") * 0.006

    # The moon, front-right, 33° up: 0.6° in radius (larger than life, so it reads), its maria, a soft halo.
    moon = direction(28.0, 33.0)
    theta = np.degrees(np.arccos(np.clip(d @ moon, -1.0, 1.0)))
    halo = 0.06 * np.exp(-theta / 2.5) + 0.02 * np.exp(-theta / 11.0)
    colour += halo[..., None] * lin("#c9d6ff")
    disc = np.clip((0.65 - theta) / 0.06 + 0.5, 0.0, 1.0)
    on_disc = disc > 0.0
    if on_disc.any():
        local = (d[on_disc] - moon) * 120.0
        maria = 0.72 + 0.28 * np.clip(1.4 * fbm3(local, SEED + 5, octaves=4) - 0.2, 0.0, 1.0)
        limb = 0.82 + 0.18 * np.sqrt(np.clip(1.0 - (theta[on_disc] / 0.65) ** 2, 0.0, 1.0))
        face = (maria * limb)[..., None] * lin("#f4f1e8")
        k = disc[on_disc][..., None]
        colour[on_disc] = colour[on_disc] * (1.0 - k) + face * k

    # The clouds: a layer in perspective (the ray's hit on a plane overhead), streaked along the wind as cirrus, with a few
    # denser banks; dark against the sky, warm underneath from the town, silver toward the moon.
    hit = d[..., [0, 2]] / np.maximum(s, 0.045)[..., None]
    wind = math.radians(25.0)
    cu, cv = hit[..., 0] * math.cos(wind) + hit[..., 1] * math.sin(wind), -hit[..., 0] * math.sin(wind) + hit[..., 1] * math.cos(wind)
    pc = np.stack([cu * 0.45, cv * 1.9, np.zeros_like(cu)], axis=-1)
    cirrus = kk.selva.smoothstep(0.5, 0.76, fbm3(pc, SEED + 6, octaves=6, gain=0.55))
    banks = kk.selva.smoothstep(0.58, 0.76, fbm3(np.stack([cu * 1.1, cv * 1.1, np.full_like(cu, 3.7)], axis=-1), SEED + 7, octaves=6, gain=0.55))
    cover = np.clip(0.5 * cirrus + 0.85 * banks, 0.0, 0.88) * kk.selva.smoothstep(1.5, 9.0, e_deg) * (1.0 - kk.selva.smoothstep(55.0, 75.0, e_deg))
    under = (0.35 + 0.65 * np.exp(-np.maximum(e_deg, 0.0) / 14.0) * strength)[..., None] * lin("#8a6a5c") * 0.11
    rim = np.exp(-theta / 9.0)[..., None] * lin("#b8c4e0") * 0.08
    cloud = under + rim + colour * 0.25
    colour = colour * (1.0 - cover[..., None]) + cloud * cover[..., None]

    # Where NM_Sky's stars show: thicker in the Milky Way, none under cloud, fading into the glow and the moon's glare.
    stars = (0.35 + 0.65 * np.clip(milky / 0.9, 0.0, 1.0)) * (1.0 - cover) ** 2
    stars *= kk.selva.smoothstep(1.0, 10.0, e_deg) * (1.0 - 0.85 * np.exp(-theta / 7.0))

    full = np.zeros((H, W, 4), np.float32)
    full[LOW:, :, :3] = np.clip(colour, 0.0, 1.0)
    full[LOW:, :, 3] = np.clip(stars, 0.0, 1.0)
    # Below: the horizon's colour fading to the ground's within a few degrees (the valley's hills stand in front).
    base = full[LOW, :, :3]
    for r in range(LOW):
        t = r / LOW
        full[r, :, :3] = base * t ** 6 + lin("#07070c") * (1.0 - t ** 6)
    kk.save_canvas(ctx, "KioscoSky", "Sky", full)
