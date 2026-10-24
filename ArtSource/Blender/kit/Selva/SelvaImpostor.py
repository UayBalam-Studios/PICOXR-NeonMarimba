"""Selva far ceibas (PRD GM-20, PERF-03, Phase 10): the 22 ceibas from 30 to 73 m as impostor cards (NM_Impostor):
silhouettes of the hero trees' shape — buttressed trunk, level branches, flat canopy pads — drawn in four variants side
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
CARD = (13.0, 26.0)            # meters: a far ceiba's canopy spread and height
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
    """One tree: (rgba, emissive) of shape (h, w), row 0 at the ground. Meters map to pixels by the card's size."""
    px = w / CARD[0]
    X, Y = np.meshgrid((np.arange(w) + 0.5) / px - CARD[0] * 0.5, (np.arange(h) + 0.5) / (h / CARD[1]) - 0.3)
    cover = np.zeros((h, w))
    top_light = np.zeros((h, w))

    tree_height = rng.uniform(19.0, 23.0)
    lean = rng.uniform(-0.6, 0.6)

    def trunk_x(y):
        return lean * (np.clip(y, 0.0, None) / tree_height) ** 2

    radius = 0.45 + 0.3 * (1.0 - np.clip(Y, 0.0, tree_height) / tree_height) + 0.8 * np.exp(-np.clip(Y, 0.0, None) / 1.4)
    trunk = (np.abs(X - trunk_x(Y)) < radius) & (Y < tree_height)
    cover = np.maximum(cover, trunk * 1.0)
    # Buttresses: wedges spreading to the ground.
    for side in (-1.0, 1.0):
        for reach, top in ((rng.uniform(2.6, 3.6), rng.uniform(3.4, 4.8)), (rng.uniform(1.6, 2.4), rng.uniform(2.0, 3.0))):
            edge = radius + (reach - radius) * np.clip(1.0 - Y / top, 0.0, 1.0) ** 1.6
            wedge = (side * (X - trunk_x(Y)) > 0) & (np.abs(X - trunk_x(Y)) < edge) & (Y < top) & (Y > -0.3)
            cover = np.maximum(cover, wedge * 1.0)
    # Level branches and flat pads.
    pads = []
    for j in range(7):
        y0 = tree_height * rng.uniform(0.70, 0.95)
        side = -1.0 if j % 2 else 1.0
        reach = rng.uniform(2.5, 6.0)
        x1 = trunk_x(y0) + side * reach
        rise = rng.uniform(0.6, 2.0)
        t = np.clip((X - trunk_x(y0)) / (x1 - trunk_x(y0)), 0.0, 1.0)
        along = (side * (X - trunk_x(y0)) >= 0) & (side * (X - x1) <= 0)
        line_y = y0 + rise * np.sin(t * 1.4)
        branch = along & (np.abs(Y - line_y) < 0.35 * (1.0 - 0.7 * t) + 0.06)
        cover = np.maximum(cover, branch * 1.0)
        pads.append((x1, y0 + rise + 0.3, rng.uniform(2.2, 3.6)))
    pads.append((trunk_x(tree_height), tree_height + 0.3, rng.uniform(2.8, 3.8)))
    noise = selva.spectral_noise((h, w), rng, beta=2.2, low_cut=6.0)
    for x, y, r in pads:
        d = ((X - x) / r) ** 2 + ((Y - y) / (r * 0.32)) ** 2
        lumpy = d < 1.0 + 0.35 * (noise - 0.5)
        cover = np.maximum(cover, lumpy * 1.0)
        rim = lumpy & (Y > y) & (d > 0.55)
        top_light = np.maximum(top_light, rim * np.clip((d - 0.55) / 0.45, 0.0, 1.0))

    rgba = np.zeros((h, w, 4))
    bark = np.array([0.020, 0.018, 0.016])
    leaves = np.array([0.010, 0.022, 0.016]) * (0.7 + 0.6 * noise[..., None])
    canopy = Y > tree_height * 0.62
    rgba[..., :3] = np.where(canopy[..., None], leaves, bark)
    rgba[..., :3] += top_light[..., None] * np.array([0.03, 0.04, 0.05])
    rgba[..., 3] = cover
    emissive = top_light * 0.8
    return rgba, emissive
