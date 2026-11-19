"""Selva far ceibas (PRD GM-20, PERF-03, Phase 10): the 22 ceibas from 30 to 73 m as impostor cards (NM_Impostor):
silhouettes of the tower ceibas — flared trunk, platforms with railings and bulbs, crown arms, solar panels — drawn in four variants side
by side on one 2048 × 1024 atlas (SelvaImpostor: _AlbedoA with coverage in alpha, _Emissive with the canopy rims), and
four card modules, each a quad (pivot at its bottom centre, facing +Y) over its variant. Pre-lit: dark bark and leaves
under a faint moonlit top edge; Unity tints them toward the horizon and fogs them. Not lightmapped."""

import math

import numpy as np

import _selva as selva
import nm_blender as nm

SEED = 3107
SIZE = (2048, 1024)
VARIANTS = 4
CARD = (30.0, 36.0)            # meters: a far tower ceiba's canopy spread and height
BUDGET = 2


def build(ctx):
    nm.reset_scene(SEED)
    rng = np.random.default_rng(SEED)
    impostor_maps(ctx, rng)
    entries = []
    for k in range(VARIANTS):
        b = card(k)
        triangles = b.finish()
        obj = b.to_object(ctx)
        mesh, _ = selva.export_module(ctx, obj, f"Card{k}")
        entries.append(selva.module_entry(f"Card{k}", mesh, triangles, BUDGET, is_static=False))
    selva.write_sidecar(ctx, "SelvaImpostor", entries)
    print(f"[SelvaImpostor] {VARIANTS} cards")


def card(k):
    b = selva.Builder(f"Card{k}")
    w, h = CARD
    verts = [b.vert((-w * 0.5, 0.0, -0.3)), b.vert((w * 0.5, 0.0, -0.3)), b.vert((w * 0.5, 0.0, h)), b.vert((-w * 0.5, 0.0, h))]
    u0, u1 = k / VARIANTS, (k + 1) / VARIANTS
    b.face(verts, [(u0, 0.0), (u1, 0.0), (u1, 1.0), (u0, 1.0)], facing=(0.0, 1.0, 0.0))
    return b


def impostor_maps(ctx, rng):
    width, height = SIZE
    cell = width // VARIANTS
    albedo = np.zeros((height, width, 4))
    emissive = np.zeros((height, width))
    for k in range(VARIANTS):
        a, e = silhouette(cell, height, np.random.default_rng(SEED + k))
        albedo[:, k * cell:(k + 1) * cell] = a
        emissive[:, k * cell:(k + 1) * cell] = e
    # Colour bleeds past the coverage edge so mipmaps don't darken the outline.
    rgb = albedo[..., :3]
    covered = albedo[..., 3] > 0.0
    fill = np.array([0.012, 0.016, 0.014])
    rgb[~covered] = fill
    selva.save_map(ctx, "SelvaImpostor", "AlbedoA", albedo)
    selva.save_map(ctx, "SelvaImpostor", "Emissive", emissive)


def silhouette(w, h, rng):
    """One tower ceiba: (rgba, emissive) of shape (h, w), row 0 at the ground. Meters map to pixels by the card's size:
    the flared trunk, a platform or two with their railing and bulbs, the crown arms and the hexagonal solar panels seen
    from afar, thin slanted slabs whose top edges catch the light (lit faintly in the card's band)."""
    px = w / CARD[0]
    X, Y = np.meshgrid((np.arange(w) + 0.5) / px - CARD[0] * 0.5, (np.arange(h) + 0.5) / (h / CARD[1]) - 0.3)
    cover = np.zeros((h, w), bool)
    glow = np.zeros((h, w))
    tower_height = rng.uniform(27.0, 32.0)
    r0 = rng.uniform(1.1, 1.4)
    Yc = np.clip(Y, 0.0, None)
    radius = r0 * (1.0 - 0.1 * Yc / tower_height) + 3.0 * np.exp(-Yc / 1.6) + 0.35 * np.exp(-Yc / 5.0)
    cover |= (np.abs(X) < radius) & (Y < tower_height) & (Y > -0.3)
    collars = (np.mod(Y - 6.0, 4.0) < 0.25) & (Y > 6.0) & (Y < tower_height - 1.5) & (np.abs(X) < radius + 0.1)
    cover |= collars

    def r_at(z):
        return r0 * (1.0 - 0.1 * z / tower_height) + 3.0 * math.exp(-z / 1.6) + 0.35 * math.exp(-z / 5.0)

    for zp in rng.choice([10.0, 14.0, 19.5], size=int(rng.integers(1, 3)), replace=False):
        edge = r_at(zp) + 2.6
        cover |= (np.abs(X) < edge) & (np.abs(Y - zp) < 0.18)
        posts = (np.abs(np.mod(X + edge, edge / 3.0)) < 0.06) & (Y > zp) & (Y < zp + 1.1) & (np.abs(X) < edge)
        rails = (np.abs(X) < edge) & ((np.abs(Y - zp - 1.1) < 0.05) | (np.abs(Y - zp - 0.55) < 0.04))
        cover |= posts | rails
        for k in range(-3, 4):
            bulb = np.hypot(X - k * edge / 3.0, Y - zp - 1.22) < 0.16
            cover |= bulb
            glow = np.maximum(glow, bulb * 1.0)
    crown = tower_height - 6.0
    for side in (-1.0, 1.0):
        for reach in (rng.uniform(6.0, 9.0), rng.uniform(4.0, 6.0)):
            t = np.clip(side * X / reach, 0.0, 1.0)
            arm = (side * X >= 0) & (side * X <= reach) & (np.abs(Y - (crown + 4.5 * t)) < 0.22)
            cover |= arm
    for _ in range(int(rng.integers(30, 40))):
        cx, cy = rng.uniform(-13.0, 13.0), tower_height - rng.uniform(0.0, 8.5) + 1.0
        half = rng.uniform(1.3, 2.2) * rng.uniform(0.6, 1.0)
        slope = rng.uniform(-0.45, 0.45)
        thick = rng.uniform(0.12, 0.45)
        line = cy + slope * (X - cx)
        slab = (np.abs(X - cx) < half) & (np.abs(Y - line) < thick)
        cover |= slab
        top = slab & (Y > line + thick * 0.4)
        glow = np.maximum(glow, top * 0.7)
    noise = selva.spectral_noise((h, w), rng, beta=2.2, low_cut=6.0)
    rgba = np.zeros((h, w, 4))
    steel = np.array([0.026, 0.028, 0.032]) * (0.7 + 0.6 * noise[..., None])
    panels = np.array([0.020, 0.014, 0.040]) * (0.7 + 0.6 * noise[..., None])
    rgba[..., :3] = np.where((Y > tower_height - 9.0)[..., None], panels, steel)
    # The trunk reads round from afar: darker toward its silhouette's edges, the plating's courses a little lighter
    # every metre, the collars catching the light (the texture-quality pass).
    trunk = (np.abs(X) < radius) & (Y < tower_height - 9.0)
    roundness = np.sqrt(np.clip(1.0 - (X / np.maximum(radius, 1e-3)) ** 2, 0.0, 1.0))
    courses = 1.0 + 0.2 * (np.abs(np.mod(Y, 1.0) - 0.5) > 0.46) + 0.5 * collars
    rgba[..., :3] = np.where(trunk[..., None], rgba[..., :3] * ((0.45 + 0.55 * roundness) * courses)[..., None], rgba[..., :3])
    rgba[..., :3] += glow[..., None] * np.array([0.03, 0.03, 0.05])
    rgba[..., 3] = cover
    return rgba, glow * 0.8
