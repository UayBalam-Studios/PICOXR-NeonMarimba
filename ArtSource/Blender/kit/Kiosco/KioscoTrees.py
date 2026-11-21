"""Kiosco de Jovel's trees (PRD GM-35; the Kiosco feature, part 2), after the standalone's "trees": in each of the eight
planters two broadleaf trees (ash and Indian laurel, 10–14 m, their canopies in seven clusters hung with fairy lights)
and a Canary date palm (8.5–11 m, a stout leaning trunk of diamond leaf bases, 46 fronds whose tips glow, an LED wrap
spiralling up the trunk); and four tall Washingtonias (15.5–17 m) with their skirts of dead fronds, two on each side of
the plaza's front and back walks. Seeded as the standalone seeds them (rng 400 + k, 500 + k, 600 + k), so they stand
where they stood there.

Texture sets: KioscoFoliage (the leaf atlas, 1024² AlbedoA, in the regions `_kiosco.FOLIAGE` fixes: the ash and laurel
clusters (512² each), the shrubs' leaves, a nochebuena from above, a fan leaf, a Canary frond; each leaf with a midrib and
a dome, stacked so the lower leaves sit in the upper ones' shade) and KioscoBark (1024², bands that tile along the trunk,
u in metres along: bark (2 m per repeat) for the broadleaf trunks, branches and fan stems; palm (the leaf-base diamonds,
1.3 m per repeat, 16 rows of 5 around) for the palm trunks and crowns; skirt (hanging dead fronds) for the
Washingtonias' skirts).
Modules: Trunks (AR_KioscoBark), Leaves (AR_KioscoFoliage: the canopies' cards (200 of the standalone's 230 per tree; the
rng still draws all 230 so the lights stay where they hung), fronds as 1 × 6 strips, the fan leaves; two-sided,
probe-lit), Lights (AR_KioscoSparkles: the fairy lights in warm white, soft warm and ámbar, and a bulb at each frond's
tip) and Wraps (AR_KioscoSparkles: the palms' trunk wraps, warm white and ámbar), all soft round bulbs turned to the
player (`kk.bulb`, the Kiosco realism feature, part 2). The glows' vertex colours are their colours × the standalone's
strength / 2 (fairy 0.8, tips 0.4, wraps 0.5).
The realism feature, part 3: every tree is lit from uplights in its planter, as the plaza's are at night. The leaves'
and the bark's emissive maps are their own colours, and each vertex's first slot holds how much of the uplight reaches it
(`KPart.washing`): the trunks brightest at their feet, the canopies on their undersides, the palms' fronds from below,
fading up (AR_KioscoFoliage and AR_KioscoBark: Slots, one warm steady row each)."""

import math

import numpy as np

import _kiosco as kk
import _selva as selva
import nm_blender as nm
from KioscoPlaza import planter_polys

DEPENDS = ["Kiosco/KioscoPlaza.py"]

SEED = 6113
BUDGETS = {"Trunks": 11000, "Leaves": 26000, "Lights": 6000, "Wraps": 2500}
FOLIAGE_MAP = 1024
BARK_MAP = 1024
CARDS = 200            # leaf cards per tree (the standalone: 230)
BANDS = {              # KioscoBark: (v0, v1, tile, span), canvas v; v runs round the trunk
    "bark": (0.0, 0.5, 2.0, 1.9),
    "palm": (0.5, 0.875, 1.3, 2.6),
    "skirt": (0.875, 1.0, 1.0, 4.7),
}
# The fairy lights and the trunks' wraps as real festoon bulbs (the Kiosco realism feature, part 2): warm white and ámbar,
# soft round points of light turned to the player, not the standalone's rosa and turquesa confetti.
FAIRY = ("#FFE2B0", "#FFD7A0", "#FFC23A")   # warm white, soft warm, ámbar (strength 1.6)
WRAPS = ("#FFE2B0", "#FFC23A")              # warm white, ámbar (strength 1.0)


def build(ctx):
    nm.reset_scene(SEED)
    foliage_maps(ctx)
    bark_maps(ctx)
    L = kk.L_()
    Z = L["plaza"]
    bed_y = kk.PL() + Z["bedH"]
    parts = {"Trunks": kk.KPart("Trunks"), "Leaves": kk.KPart("Leaves", double=True), "Lights": kk.KPart("Lights", glow=True),
             "Wraps": kk.KPart("Wraps", glow=True)}
    for k, (kind, x, z, H, CR) in enumerate(plants(Z)):
        if kind == "tree":
            tree(parts, x, z, H, CR, 400 + k, bed_y, "laurel" if k % 2 else "ash")
        elif kind == "palm":
            palm(parts, x, z, H, 500 + k, bed_y)
        else:
            washingtonia(parts, x, z, H, bed_y)
    entries = [kk.export(ctx, part, name, BUDGETS[name], lightmapped=name == "Trunks") for name, part in parts.items()]
    kk.write_sidecar(ctx, entries)


def plants(Z):
    """plaza.js's plant list: per planter two trees and a palm, then the four Washingtonias."""
    out = []
    for q, mir, _ in planter_polys(Z):
        front = (q == 0 and not mir) or (q == 3 and mir)
        trees = [(10, 15.5), (17, 24.5)] if front else [(6.5, 17.5), (14, 23.5)]
        palm_at = (6.4, 13.6) if front else (5.6, 13.2)

        def loc(uw):
            return [uw[1], uw[0]] if mir else [uw[0], uw[1]]
        for k, uw in enumerate(trees):
            x, z = kk.to_world(q, loc(uw))
            out.append(("tree", x, z, 10 + 4 * abs(math.sin(x * 3.1 + z * 1.7)), 4 + (0.8 if k else 0.0)))
        x, z = kk.to_world(q, loc(palm_at))
        out.append(("palm", x, z, 8.5 + abs(math.sin(x * 1.3)) * 2.5, 0.0))
    for x, z in ((-8.5, -25.5), (8.5, -25.5), (-10.5, 25), (10.5, 25)):
        out.append(("wash", x, z, 15.5 + abs(math.cos(x)) * 1.6, 0.0))
    return out


def uplit(y0, reach, floor, centre=None):
    """An uplight's wash for KPart.washing: full at height y0, falling off over `reach` m above it to `floor`; with a
    canopy's centre, the leaves facing down and out from it a little brighter than those on top."""
    def wash(p):
        w = floor + (1.0 - floor) * math.exp(-max(0.0, p[1] - y0) / reach)
        if centre is not None:
            d = kk.vnorm(kk.vsub(p, centre))
            w *= 0.75 + 0.25 * max(0.0, -d[1] + 0.3)
        return (min(1.0, w), 0.0, 0.0)
    return wash


def glow(hex_colour, strength):
    return tuple(c * strength / 2.0 for c in kk.lin(hex_colour))


def tree(parts, x, z, H, CR, seed, bed_y, leaf):
    """plaza.js's tree: a trunk to 42 % of the height, seven branches to the canopy's clusters, 230 leaf cards round the
    clusters (200 kept), 70 fairy lights over the canopy."""
    r = kk.rng(seed)
    trunks, leaves, lights = parts["Trunks"], parts["Leaves"], parts["Lights"]
    base = [x, bed_y, z]
    top = [x + (r() - 0.5) * 0.6, bed_y + H * 0.42, z + (r() - 0.5) * 0.6]
    trunk_lit = uplit(bed_y, 3.2, 0.12)
    with trunks.band("bark", BANDS), trunks.washing(trunk_lit):
        trunks.tube([base, [x, bed_y + H * 0.2, z], top], 0.26, 10, radius=lambda s, k: (1.15, 0.9, 0.75)[k])
    cc = [top[0], bed_y + H * 0.68, top[2]]
    clusters = []
    for k in range(6):
        a = k * kk.TAU / 6 + r()
        d = CR * (0.35 + 0.25 * r())
        clusters.append([cc[0] + math.cos(a) * d, cc[1] + (r() - 0.3) * H * 0.18, cc[2] + math.sin(a) * d])
    clusters.append([cc[0], cc[1] + H * 0.16, cc[2]])
    with trunks.band("bark", BANDS), trunks.washing(trunk_lit):
        for cl in clusters:
            mid = [kk.lerp(top[0], cl[0], 0.5), kk.lerp(top[1], cl[1], 0.6), kk.lerp(top[2], cl[2], 0.5)]
            trunks.tube([top, mid, cl], 0.1, 6, radius=lambda s, k: (1.0, 0.7, 0.35)[k])
    centre = [cc[0], cc[1] - H * 0.1, cc[2]]
    under = cc[1] - H * 0.22                     # the canopy's underside, where the uplight lands
    canopy_lit = uplit(under, H * 0.16, 0.1, centre)
    with leaves.using(kk.foliage_uv(leaf)), leaves.washing(canopy_lit):
        for k in range(230):
            cl = clusters[k % len(clusters)]
            th, ph, rad = r() * kk.TAU, (r() - 0.35) * math.pi, 0.4 + 0.6 * math.sqrt(r())
            sx, sy = CR * 0.62, H * 0.2
            p = [cl[0] + math.cos(th) * math.cos(ph) * sx * rad, cl[1] + math.sin(ph) * sy * rad, cl[2] + math.sin(th) * math.cos(ph) * sx * rad]
            size = 1.2 + 0.7 * r()
            if k < CARDS:
                leaves.card(p, kk.vnorm(kk.vsub(p, centre)), size, r)
            else:
                for _ in range(4):   # the card's own draws (its turn and tilt), so the lights below don't move
                    r()
    for k in range(70):
        th, ph = r() * kk.TAU, (r() - 0.25) * math.pi * 0.8
        sx, sy = CR * 1.02, H * 0.3
        lights.slots = glow(FAIRY[k % 3], 1.6)
        kk.bulb(lights, [cc[0] + math.cos(th) * math.cos(ph) * sx, cc[1] + math.sin(ph) * sy, cc[2] + math.sin(th) * math.cos(ph) * sx], 0.08)


def frond_point(crown, d, side, rise, length, s, t):
    along = t * length
    drop = max(0.0, along - length * 0.35) ** 2 * 0.14
    y = crown[1] + along * rise * 0.55 - drop
    w = 0.45 * math.sin(math.pi * min(1.0, t * 1.15)) + 0.05
    c = kk.vadd(crown, [d[0] * along, y - crown[1], d[2] * along])
    return kk.vadd(c, kk.vscale(side, (s - 0.5) * 2 * w))


def palm(parts, x, z, H, seed, bed_y):
    """plaza.js's Canary palm: a leaning trunk (the standalone's around-mapped leaf bases, here along the bark band), the
    crown's ball, 46 fronds on the golden angle (1 × 6 strips), a glowing tip on each, a 5.5-turn LED wrap."""
    r = kk.rng(seed)
    trunks, leaves, lights, wraps = parts["Trunks"], parts["Leaves"], parts["Lights"], parts["Wraps"]
    lean = [(r() - 0.5) * 0.8, (r() - 0.5) * 0.8]
    pts = [[x + lean[0] * t * t, bed_y + H * t, z + lean[1] * t * t] for t in (i / 8 for i in range(9))]
    with trunks.band("palm", BANDS), trunks.washing(uplit(bed_y, 3.6, 0.15)):
        trunks.tube(pts, 0.42, 14, radius=lambda s, k: 1.3 if k == 0 else 1.0 - 0.1 * k / 8)
        crown = pts[8]
        trunks.sphere(crown, 0.62, 12, 8)
    frond_lit = uplit(crown[1] - 1.5, 2.5, 0.2)
    for i in range(46):
        a = i * 2.39996
        rise = 0.95 - 1.6 * (i / 46) + (r() - 0.5) * 0.25
        length = 4.2 + r() * 0.9
        d = [math.cos(a), 0.0, math.sin(a)]
        side = [-d[2], 0.0, d[0]]
        with leaves.using(kk.foliage_uv("frond")), leaves.washing(frond_lit):
            leaves.surface(1, 6, lambda s, t: (frond_point(crown, d, side, rise, length, s, t), (s, t)))
        lights.slots = glow("#FFE2B0", 0.8)
        kk.bulb(lights, frond_point(crown, d, side, rise, length, 0.5, 1.0), 0.09)
    for i in range(70):
        t = i / 70
        a = t * kk.TAU * 5.5
        p = [x + lean[0] * t * t * 0.9 + 0.5 * math.cos(a), bed_y + 0.4 + t * (H - 0.8), z + lean[1] * t * t * 0.9 + 0.5 * math.sin(a)]
        wraps.slots = glow(WRAPS[i % 2], 1.0)
        kk.bulb(wraps, p, 0.08)


def washingtonia(parts, x, z, H, bed_y):
    """plaza.js's Washingtonia: a tall slender trunk, the skirt of dead fronds under the crown, 26 fan leaves on stems."""
    trunks, leaves = parts["Trunks"], parts["Leaves"]
    pts = [[x + 0.3 * t * t, bed_y + H * t, z] for t in (i / 10 for i in range(11))]
    with trunks.band("palm", BANDS), trunks.washing(uplit(bed_y, 5.0, 0.12)):
        trunks.tube(pts, 0.24, 10, radius=lambda s, k: 1.4 if k == 0 else 1.0 - 0.15 * k / 10)
    top = pts[10]
    crown_lit = uplit(top[1] - 2.8, 2.5, 0.15)
    with trunks.band("skirt", BANDS), trunks.frame(kk.vadd(top, [0, -2.6, 0]), kk.qx(-math.pi / 2)), trunks.washing(crown_lit):
        trunks.lathe([(0.3, 0.0), (0.75, 1.0), (0.9, 2.2), (0.55, 2.7)], 14)
    for i in range(26):
        a = i * 2.39996
        el = 0.5 - 0.9 * (i / 26)
        d = [math.cos(a) * math.cos(el), math.sin(el), math.sin(a) * math.cos(el)]
        stem = kk.vadd(top, kk.vscale(d, 1.3))
        with trunks.band("bark", BANDS), trunks.washing(crown_lit):
            trunks.cyl(top, stem, 0.03, 0.02, 4)
        nrm = kk.vnorm([d[0] * -math.sin(el) * 0.2 + 0.01, math.cos(el), d[2] * -math.sin(el) * 0.2])
        side = kk.vnorm(kk.vcross(d, [0, 1, 0]))

        def P(u, w):
            return kk.vadd(stem, kk.vadd(kk.vscale(side, u * 0.75), kk.vscale(d, w * 1.5)))
        with leaves.using(kk.foliage_uv("fan")), leaves.washing(crown_lit):
            leaves.face([P(-1, -0.05), P(1, -0.05), P(1, 1), P(-1, 1)], [(0, 1), (1, 1), (1, 0), (0, 0)], facing=nrm)


# ---------------------------------------------------------------- maps

def leaf_cluster(n, count, seed, colours, size=(0.022, 0.014, 0.06, 0.035)):
    """plaza.js's leafTex at n px: `count` leaves (ellipses) at random places and turns, each painted over the ones before
    with a midrib and a dome; returns (colour sRGB, alpha, height in mm)."""
    r = kk.rng(seed)
    rgb = np.zeros((n, n, 3))
    alpha = np.zeros((n, n))
    height = np.zeros((n, n))
    margin = 18 * n / 256
    for k in range(count):
        x = margin + r() * (n - 2 * margin)
        y = margin + r() * (n - 2 * margin)
        rot = r() * kk.TAU
        col = kk.hex_srgb(colours[int(r() * len(colours))])
        rx = n * (size[0] + size[1] * r())
        ry = n * (size[2] + size[3] * r())
        reach = max(rx, ry) + 2
        i0, i1 = max(0, int(x - reach)), min(n, int(x + reach) + 1)
        j0, j1 = max(0, int(y - reach)), min(n, int(y + reach) + 1)
        X, Y = np.meshgrid(np.arange(i0, i1) + 0.5 - x, np.arange(j0, j1) + 0.5 - y)
        c, s = math.cos(rot), math.sin(rot)
        u, v = X * c + Y * s, -X * s + Y * c          # u across the leaf (rx), v along it (ry): canvas rotate + ellipse
        d = np.sqrt((u / rx) ** 2 + (v / ry) ** 2)
        cover = np.clip(0.5 + (1.0 - d) * min(rx, ry), 0.0, 1.0)
        mid = np.exp(-(u / max(1.2, 0.07 * rx * 2)) ** 2)
        veins = 0.5 + 0.5 * np.cos((v / ry * 6.0 + np.abs(u) / rx * 3.0) * math.pi)
        shade = (0.88 + 0.18 * (1.0 - d)) * (1.0 - 0.18 * mid) * (0.96 + 0.04 * veins) * (0.92 + 0.16 * r())
        leaf_h = 1.5 + 0.8 * k / count + 1.2 * np.sqrt(np.clip(1.0 - d * d, 0.0, 1.0)) - 0.4 * mid
        sl = (slice(j0, j1), slice(i0, i1))
        rgb[sl] = rgb[sl] * (1.0 - cover[..., None]) + (col * 1.0)[None, None, :] * shade[..., None] * cover[..., None]
        height[sl] = height[sl] * (1.0 - cover) + leaf_h * cover
        alpha[sl] = np.maximum(alpha[sl], cover)
    return rgb, alpha, height


def fan_leaf(n):
    """plaza.js's fanTex: 49 pleats from the stem, alternating shades, each a ridge."""
    cv = kk.Canvas(n, n, "#000000", alpha=0.0)
    height = np.zeros((n, n))
    scale = n / 256
    for k in range(49):
        a = -math.pi / 2 + (k / 48 - 0.5) * 3.4
        pts = [(n / 2, n - 20 * scale), (n / 2 + math.cos(a) * 118 * scale, n - 20 * scale + math.sin(a) * 118 * scale)]
        line = cv.line(pts, 5 * scale)
        cv.paint(line, "#4A6A3A" if k % 2 else "#3D5C32")
        rows, cols = line.arr.shape
        window = height[line.j0:line.j0 + rows, line.i0:line.i0 + cols]
        np.maximum(window, line.arr * (1.6 if k % 2 else 1.0), out=window)
    return cv.rgb, cv.a, height


def frond(w, h):
    """plaza.js's frondTex: leaflets every 7 px pairwise down the rachis, longest in the middle; v 0 at the crown."""
    cv = kk.Canvas(w, h, "#000000", alpha=0.0)
    r = kk.rng(71)
    height = np.zeros((h, w))
    scale = h / 512
    y = 26 * scale
    while y < h - 10 * scale:
        t = y / h
        length = w * 0.47 * math.sin(math.pi * min(1.0, t * 1.15)) * (0.85 + 0.15 * r())
        for s in (-1, 1):
            colour = ("#2F5A2A", "#3B6A30", "#284D26")[int(r() * 3)]
            line = cv.line([(w / 2, y), (w / 2 + s * length, y + length * 0.55)], 3.2 * scale)
            cv.paint(line, colour)
            rows, cols = line.arr.shape
            window = height[line.j0:line.j0 + rows, line.i0:line.i0 + cols]
            np.maximum(window, line.arr * 1.2, out=window)
        y += 7 * scale
    rachis = cv.line([(w / 2, 0), (w / 2, h)], 5 * scale)
    cv.paint(rachis, "#6A6A38")
    height = np.maximum(height, rachis.full() * 2.0)
    return cv.rgb, cv.a, height


def poinsettia(n):
    """plaza.js's poinsettiaTex: green leaves under red bracts in two rings, yellow cyathia."""
    cv = kk.Canvas(n, n, "#000000", alpha=0.0)
    height = np.zeros((n, n))
    scale = n / 128
    c = n / 2

    def petal(a, length, width, colour, lift):
        local = kk.quad_points((0, 0), (width, -length * 0.5), (0, -length)) + kk.quad_points((0, -length), (-width, -length * 0.5), (0, 0))[1:]
        pts = [(c + (px * math.cos(a) - py * math.sin(a)) * scale, c + (px * math.sin(a) + py * math.cos(a)) * scale) for px, py in local]
        cover = cv.poly(pts)
        cv.paint(cover, colour)
        rows, cols = cover.arr.shape
        if rows:
            window = height[cover.j0:cover.j0 + rows, cover.i0:cover.i0 + cols]
            window[:] = window * (1.0 - cover.arr) + lift * cover.arr
    for k in range(6):
        petal(k * kk.TAU / 6 + 0.5, 58, 16, "#2F5A26", 0.5)
    for k in range(8):
        petal(k * kk.TAU / 8, 50, 14, "#C4142A" if k % 2 else "#D81E32", 1.2)
    for k in range(6):
        petal(k * kk.TAU / 6 + 0.3, 30, 9, "#E8283C", 1.9)
    for k in range(7):
        cv.fill_circle(c + 6 * math.cos(k) * scale, c + 6 * math.sin(k) * scale, 3 * scale, "#E8C23A")
    return cv.rgb, cv.a, height


def foliage_maps(ctx):
    """The leaf atlas (kk.FOLIAGE regions), canvas rows. Transparent texels take the leaves' mean colour so mipmaps
    don't darken the edges; the relief's occlusion puts the lower leaves in the upper ones' shade."""
    n = FOLIAGE_MAP
    rgb = np.zeros((n, n, 3))
    alpha = np.zeros((n, n))
    height = np.zeros((n, n))

    def place(name, region):
        u0, v0, u1, v1 = kk.FOLIAGE[name]
        j0, j1, i0, i1 = int(round(v0 * n)), int(round(v1 * n)), int(round(u0 * n)), int(round(u1 * n))
        r_rgb, r_a, r_h = region(i1 - i0, j1 - j0)
        rgb[j0:j1, i0:i1] = r_rgb
        alpha[j0:j1, i0:i1] = r_a
        height[j0:j1, i0:i1] = r_h

    place("ash", lambda w, h: leaf_cluster(w, 90, 5, ("#1B3A20", "#24482A", "#2D5531", "#1F4024", "#35603A")))
    place("laurel", lambda w, h: leaf_cluster(w, 130, 13, ("#16301A", "#1D3D22", "#234A28", "#1A3620"), (0.018, 0.01, 0.045, 0.02)))
    place("shrub", lambda w, h: leaf_cluster(w, 90, 9, ("#1E3D1E", "#2A4F25", "#173318")))
    place("poinsettia", lambda w, h: poinsettia(w))
    place("fan", lambda w, h: fan_leaf(w))
    place("frond", lambda w, h: frond(w, h))
    linear = kk.srgb_to_linear(rgb)
    covered = alpha > 0.5
    fill = linear[covered].mean(axis=0) if covered.any() else np.array([0.02, 0.04, 0.02])
    linear = linear * alpha[..., None] + fill[None, None, :] * (1.0 - alpha[..., None])
    texel = 1.0
    albedo, occlusion = kk.surface_detail(height, (texel, texel), linear, strength=0.8, wrap=False, crease=0.25)
    roughness = np.where(alpha > 0.5, 0.78, 0.9)
    kk.save_set(ctx, "KioscoFoliage", albedo, height, occlusion, roughness, emissive=np.clip(albedo * 3.0, 0.0, 1.0),
                texel_mm=(texel, texel), wrap=False, alpha=alpha)


def bark_maps(ctx):
    """KioscoBark's bands, each tileable both ways in its own rows (u along the trunk, v round it, so the seam round the
    trunk closes): grey-brown ash bark with furrows along the trunk (plaza.js's barkSet: streaks along); the Canary
    palm's leaf-base diamonds, five round and sixteen along per repeat, each a bulge (plaza.js's palmTrunkSet, turned
    so u runs along); the Washingtonia's skirt of hanging dead fronds."""
    n = BARK_MAP
    albedo = np.zeros((n, n, 3))
    height = np.zeros((n, n))
    rough = np.zeros((n, n))

    def rows(name):
        v0, v1, _, _ = BANDS[name]
        return int(round(v0 * n)), int(round(v1 * n))

    # bark: 2 m along, ~1.9 m round
    j0, j1 = rows("bark")
    h = j1 - j0
    furrow = kk.noise((h, n), SEED + 1, beta=3.0, low_cut=2.0, stretch=(6.0, 1.0))
    fine = kk.noise((h, n), SEED + 2, beta=2.6, low_cut=8.0, stretch=(3.0, 1.0))
    plates = selva.smoothstep(0.38, 0.6, furrow)
    hb = 6.0 * plates + 1.5 * fine
    k = 0.6 + 0.6 * plates + 0.15 * (fine - 0.5)
    lichen = selva.smoothstep(0.62, 0.72, kk.noise((h, n), SEED + 3, beta=3.4, low_cut=2.0))
    col = np.array([0.12, 0.1, 0.085])[None, None, :] * k[..., None]
    col = col * (1.0 - 0.6 * lichen[..., None]) + np.array([0.16, 0.17, 0.12])[None, None, :] * 0.6 * lichen[..., None]
    albedo[j0:j1], height[j0:j1], rough[j0:j1] = col, hb, 0.95
    # palm: 1.3 m along (u) and the trunk's circumference round (v): 16 diamonds along, 5 round, staggered rows
    j0, j1 = rows("palm")
    h = j1 - j0
    U, V = np.meshgrid((np.arange(n) + 0.5) / n * 16.0, (np.arange(h) + 0.5) / h * 5.0)
    row = np.floor(U)
    fu = U - row - 0.5
    fv = np.mod(V + 0.5 * np.mod(row, 2.0), 1.0) - 0.5
    dist = np.abs(fu) / 0.5 + np.abs(fv) / 0.5
    base = np.clip(1.0 - dist, 0.0, 1.0)
    alt = np.mod(row, 3.0) != 0
    diamond = np.where(alt[..., None], kk.srgb_to_linear(kk.hex_srgb("#5C4935")), kk.srgb_to_linear(kk.hex_srgb("#66513A")))
    ground_c = kk.srgb_to_linear(kk.hex_srgb("#4A3B2C"))
    inside = selva.smoothstep(0.0, 0.08, base)
    fibre = kk.noise((h, n), SEED + 4, beta=2.8, low_cut=8.0, stretch=(1.0, 4.0))
    col = ground_c[None, None, :] * (1.0 - inside[..., None]) + diamond * inside[..., None]
    col = col * (0.85 + 0.3 * fibre[..., None])
    albedo[j0:j1], height[j0:j1], rough[j0:j1] = col, 9.0 * np.sqrt(base) + 1.0 * fibre, 0.95
    # skirt: dead fronds hanging (along v), straw-grey to brown
    j0, j1 = rows("skirt")
    h = j1 - j0
    strands = kk.noise((h, n), SEED + 5, beta=2.7, low_cut=6.0, stretch=(1.0, 8.0))
    k = 0.7 + 0.6 * strands
    col = kk.srgb_to_linear(kk.hex_srgb("#5A4A32"))[None, None, :] * k[..., None]
    albedo[j0:j1], height[j0:j1], rough[j0:j1] = col, 8.0 * strands, 1.0
    # Each band's normals and occlusion wrap within its own rows (round the trunk), not into the next band.
    texel = 2000.0 / n
    normal = np.zeros((n, n, 3))
    occlusion = np.ones((n, n))
    for name in BANDS:
        j0, j1 = rows(name)
        band_h = height[j0:j1]
        normal[j0:j1] = selva.normal_map(band_h, (texel, texel), wrap=True)
        albedo[j0:j1], occlusion[j0:j1] = kk.surface_detail(band_h, (texel, texel), albedo[j0:j1], strength=0.7)
    kk.save_canvas(ctx, "KioscoBark", "Albedo", albedo)
    kk.save_canvas(ctx, "KioscoBark", "Normal", normal)
    kk.save_canvas(ctx, "KioscoBark", "ORM", np.stack([occlusion, rough, np.zeros((n, n))], axis=2))
    kk.save_canvas(ctx, "KioscoBark", "Emissive", np.clip(albedo * 2.5, 0.0, 1.0))   # the bark lit (the uplights' wash)
