"""Kiosco de Jovel's garland (PRD GM-35, GM-19; the Kiosco feature, part 2), after the standalone's: twelve giant paper
dahlias (0.27 m petals, four rings of ruffled, cupped crepe petals), one per pitch class, C on the player's left to B on
the right, hung along the eave's inner edge over the three front faces (azimuth −62° to +62°, y 3.1), each facing the
middle; a leafy rope sagging between the columns behind them; a gilt core in every flower.

The flowers face the player: plaza.js draws its petals two-sided; NM_Lit culls, so they're built once with their
fronts (the cup's inside) turned toward the middle (kk.paper_flower builds them facing the flower's front).

Texture set: KioscoPaper (1024², kk.PAPER_COLUMNS: 8 cells of 128 × 512 px in two rows, canvas rows). Row 0: crepe paper
in the fiesta's colours (albedo 0.7 × the colour, its emissive the colour) with fine ridges along the petal, the last
cell neutral (the garland's flowers, lit in their pitch class's colour by NM_Lit's per-vertex channel). Row 1: the
rope's leaves (dark green, no glow), the balloons' latex in six colours (glossy, glowing their colour) and the planters'
soil (dark, no glow).

Modules:
- Flowers (AR_KioscoGarland): the twelve dahlias in the neutral cell. Unity writes each vertex's pitch class (the nearest
  flower: kiosco_layout.json's flowers, in order C to B) into TEXCOORD3. The feature's part 3: each petal's Motion weight
  (UV2) is its distance from its flower's centre over the flower's radius, so a strike of its pitch class opens the
  flower toward the player (NM_Lit's pump along TEXCOORD3.zw), the tips most, the heart not at all.
- Rope (AR_KioscoPaper): the rope and its leaf balls in the leaf cell (u along the rope ping-pongs across the cell).
- Cores (AR_KioscoTrim, gilt band): each flower's core."""

import math

import numpy as np

import _kiosco as kk
import _selva as selva
import nm_blender as nm

SEED = 6104
BUDGETS = {"Flowers": 14000, "Rope": 3000, "Cores": 400}


def build(ctx):
    nm.reset_scene(SEED)
    paper_maps(ctx)
    L = kk.L_()
    K, G = L["kiosk"], L["garland"]
    entries = [kk.export(ctx, flowers(K, G), "Flowers", BUDGETS["Flowers"]),
               kk.export(ctx, rope(K), "Rope", BUDGETS["Rope"]),
               kk.export(ctx, cores(K, G), "Cores", BUDGETS["Cores"])]
    kk.write_sidecar(ctx, entries, "KioscoPaper")


def on_chord(K, az, inset, y):
    """plaza.js's onChord: a point on the octagon's chord at the columns' radius, `inset` in from it."""
    k = math.floor(az / (45 * kk.DEG) + 0.5)        # JS Math.round
    d = (kk.apo(K["colR"]) - inset) / math.cos(az - kk.f_az(k))
    return kk.at_az(az, d, y)


def flower_at(K, G, pc):
    az = kk.lerp(G["az"][0], G["az"][1], pc / (G["count"] - 1)) * kk.DEG
    return az, on_chord(K, az, G["inset"], G["y"])


def flowers(K, G):
    p = kk.KPart("Flowers", uv=kk.paper_uv("neutral"))
    for pc in range(G["count"]):
        az, at = flower_at(K, G, pc)
        centre = kk.to_blender(at)

        def opening(co, centre=centre, r0=G["size"]):
            # Blender co: the petal's reach from its flower's heart, 0 at the heart to 1 at the outer tips.
            return min(1.0, math.dist(tuple(co), centre) / r0)

        with p.frame(at, kk.in_q(az)), p.b.moving(opening):
            kk.paper_flower(p, G["size"], kk.DAHLIA, 3, 4)
    return p


def rope(K):
    leaf = kk.paper_uv("leaf")

    def ping_pong(u, v):
        x = (u / 0.5) % 2.0
        return leaf(1.0 - abs(x - 1.0), v)
    p = kk.KPart("Rope", uv=ping_pong)
    a0, a1 = -67.5 * kk.DEG, 67.5 * kk.DEG
    pts = []
    for i in range(73):
        a = kk.lerp(a0, a1, i / 72)
        seg = ((a - a0) / (45 * kk.DEG)) % 1.0
        pts.append(on_chord(K, a, 0.14, K["colH"] - 0.05 - 0.28 * math.sin(math.pi * seg)))
    p.tube(pts, 0.055, 7)
    for i in range(0, len(pts), 2):
        p.sphere(pts[i], 0.075, 6, 4)
    return p


def cores(K, G):
    p = kk.KPart("Cores")
    with p.band("gilt", kk.TRIM):
        for pc in range(G["count"]):
            az, at = flower_at(K, G, pc)
            with p.frame(at, kk.in_q(az)):
                p.sphere([0.0, 0.0, 0.06], 0.07, 8, 3)
    return p


# ---------------------------------------------------------------- maps


def paper_maps(ctx):
    n = 1024
    cw, ch = n // 8, n // 2
    albedo = np.zeros((n, n, 3))
    emissive = np.zeros((n, n, 3))
    height = np.zeros((n, n))
    rough = np.ones((n, n))
    X = np.arange(cw)
    # crepe: ridges along the petal (v), one every 6 texels, wavering; the paper's fibre in blotches
    ridges = 0.5 + 0.5 * np.cos(kk.TAU * (X[None, :] / 6.0 + 0.4 * kk.noise((ch, cw), SEED + 1, beta=3.0, low_cut=2.0)))
    fibre = kk.noise((ch, cw), SEED + 2, beta=3.2, low_cut=2.0)
    for col, name in enumerate(kk.PAPER_COLUMNS[0]):
        sl = (slice(0, ch), slice(col * cw, (col + 1) * cw))
        colour = np.array([0.5, 0.5, 0.5]) if name == "neutral" else np.array(kk.palette(name)) * 0.7
        glow = np.array([1.0, 1.0, 1.0]) if name == "neutral" else np.array(kk.palette(name))
        albedo[sl] = colour * (0.88 + 0.12 * ridges + 0.1 * (fibre - 0.5))[..., None]
        emissive[sl] = glow * (0.9 + 0.1 * ridges)[..., None]
        height[sl] = 0.15 * ridges
        rough[sl] = 0.9
    for col, name in enumerate(kk.PAPER_COLUMNS[1]):
        sl = (slice(ch, n), slice(col * cw, (col + 1) * cw))
        if name == "leaf":
            cv = kk.Canvas(cw, ch, "#16381c")
            r = kk.rng(SEED + 3)
            for _ in range(260):
                x, y = r() * cw, r() * ch
                cv.fill_ellipse(x, y, 4 + 3 * r(), 10 + 6 * r(), r() * kk.TAU, ["#1e4a26", "#24552c", "#163a1d"][int(r() * 3)])
            albedo[sl] = cv.linear()
            height[sl] = 0.4 * selva.blur(cv.rgb[..., 1], 1.5)       # the lighter leaves stand proud
            rough[sl] = 0.8
        elif name == "soil":
            grains = kk.noise((ch, cw), SEED + 4, beta=2.6, low_cut=8.0)
            albedo[sl] = np.array([0.025, 0.03, 0.018]) * (0.7 + 0.6 * grains)[..., None]
            height[sl] = 0.5 * grains
            rough[sl] = 1.0
        else:
            colour = np.array(kk.palette(name[len("latex_"):]))
            sheen = kk.noise((ch, cw), SEED + 5 + col, beta=3.6, low_cut=1.0)
            albedo[sl] = colour * (0.92 + 0.12 * (sheen - 0.5))[..., None]
            emissive[sl] = colour
            height[sl] = 0.02 * sheen
            rough[sl] = 0.25
    texel = 1.1
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.4, wrap=False)
    kk.save_set(ctx, "KioscoPaper", albedo, height, occlusion, rough, emissive=emissive, texel_mm=(texel, texel), wrap=False)
