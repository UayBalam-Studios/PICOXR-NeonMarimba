"""Kiosco de Jovel's trees (PRD GM-35; the Kiosco feature, part 2), after the standalone's "trees": in each of the eight
planters two broadleaf trees (ash and Indian laurel, 10–14 m, their canopies in seven clusters hung with fairy lights)
and a Canary date palm (8.5–11 m, a stout leaning trunk of diamond leaf bases, 46 fronds whose tips glow, an LED wrap
spiralling up the trunk); and four tall Washingtonias (15.5–17 m) with their skirts of dead fronds, two on each side of
the plaza's front and back walks. Seeded as the standalone seeds them (rng 400 + k, 500 + k, 600 + k), so they stand
where they stood there.

Texture sets: KioscoBarkAsh and KioscoBarkLaurel (the visual-quality pass's third round: 1024², 1 m a repeat both ways,
the broadleaf trunks and branches at true scale all round: the ash's corky ridges interlacing between deep fissures,
lichen on the ridges; the laurel's smooth pale grey, mottled, its lenticels and folds round the trunk, crusts of lichen,
a fused stem's seam), KioscoFoliage (the leaf atlas, 1024² AlbedoA, in the regions `_kiosco.FOLIAGE` fixes: the ash and laurel
clusters (512² each), the shrubs' leaves, a nochebuena from above, a fan leaf, a Canary frond; each leaf with a midrib and
a dome, stacked so the lower leaves sit in the upper ones' shade) and KioscoBark (1024², the palms' bands that tile along the trunk, u in
metres along: canary (2.6 m a repeat: the old leaf bases in 26 rows of 13 round, overlapping like shingles, each standing
out at its upper edge as the petiole's cut face) for the Canary palms' trunks and crowns; wash (2 m: the ringed,
fissured trunk) for the Washingtonias' trunks and fan stems; skirt (hanging dead fronds) for their skirts).
Modules: TrunksAsh (AR_KioscoBarkAsh) and TrunksLaurel (AR_KioscoBarkLaurel): since the visual-quality pass's third round
each tree grows as one: a trunk flaring into its roots (the laurel's fluted into buttresses), forking into three limbs and
a leader that curve up and out to the canopy's clusters, the laurels' aerial roots down their trunks; Trunks
(AR_KioscoBark: the palms' trunks, crowns, skirts and fan stems), Leaves (AR_KioscoFoliage: the canopies' cards (200 of the standalone's 230 per tree; the
rng still draws all 230 so the lights stay where they hung; 160 since the visual-quality pass), fronds as 1 × 6 strips, the fan leaves; two-sided,
probe-lit), Lights (AR_KioscoSparkles: the fairy lights, and a bulb at each frond's
tip) and Wraps (AR_KioscoSparkles: the palms' trunk wraps), all soft round bulbs in the papel picado's colours turned to the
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
BUDGETS = {"TrunksAsh": 8000, "TrunksLaurel": 9000, "Trunks": 7000, "Leaves": 26000, "Lights": 6000, "Wraps": 2500}
FOLIAGE_MAP = 1024
BARK_MAP = 1024
BARK_TILE = 1.0        # metres a repeat of the broadleaf barks, along and round
CARDS = 160            # leaf cards per tree (the standalone: 230; 200 until the visual-quality pass's fuller clusters)
BANDS = {              # KioscoBark (the palms): (v0, v1, tile, span), canvas v; v runs round the trunk
    "canary": (0.0, 0.5, 2.6, 2.6),
    "wash": (0.5, 0.875, 2.0, 1.5),
    "skirt": (0.875, 1.0, 1.0, 4.7),
}
# The fairy lights and the trunks' wraps as real festoon bulbs (the Kiosco realism feature, part 2): soft round points of
# light turned to the player; since the visual-quality pass, painted glass in the papel picado's six colours.
FAIRY = tuple(kk.L_()["palette"][name] for name in kk.PAPEL_COLOURS)   # strength 1.6
WRAPS = FAIRY                                                         # strength 1.0


def build(ctx):
    nm.reset_scene(SEED)
    foliage_maps(ctx)
    bark_maps(ctx)
    L = kk.L_()
    Z = L["plaza"]
    bed_y = kk.PL() + Z["bedH"]
    parts = {"TrunksAsh": kk.KPart("TrunksAsh"), "TrunksLaurel": kk.KPart("TrunksLaurel"), "Trunks": kk.KPart("Trunks"),
             "Leaves": kk.KPart("Leaves", double=True), "Lights": kk.KPart("Lights", glow=True),
             "Wraps": kk.KPart("Wraps", glow=True)}
    for k, (kind, x, z, H, CR) in enumerate(plants(Z)):
        if kind == "tree":
            tree(parts, x, z, H, CR, 400 + k, bed_y, "laurel" if k % 2 else "ash")
        elif kind == "palm":
            palm(parts, x, z, H, 500 + k, bed_y)
        else:
            washingtonia(parts, x, z, H, bed_y)
    entries = [kk.export(ctx, part, name, BUDGETS[name], lightmapped=name.startswith("Trunks")) for name, part in parts.items()]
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


def _bez(p0, c, p1, n):
    """A quadratic curve's n + 1 points (3D)."""
    out = []
    for i in range(n + 1):
        t = i / n
        a, b, d = (1 - t) ** 2, 2 * (1 - t) * t, t * t
        out.append([a * p0[k] + b * c[k] + d * p1[k] for k in range(3)])
    return out


def _bough(trunks, p0, p1, r0, r1, seg, n, lift, around_k):
    """A limb or branch from p0 to p1, bowing up by `lift` × its length, tapering r0 to r1, its bark tiling `around_k`
    times round it (true scale: 1 m a repeat along)."""
    length = math.dist(p0, p1)
    mid = [(p0[0] + p1[0]) / 2.0, (p0[1] + p1[1]) / 2.0 + lift * length, (p0[2] + p1[2]) / 2.0]
    path = _bez(p0, mid, p1, n)
    with trunks.using(lambda u, v: (u / BARK_TILE, v * around_k)):
        trunks.tube(path, r0, seg, radius=lambda s, k: 1.0 + (r1 / r0 - 1.0) * k / n)


def _frame(t_dir):
    """Two unit axes across a (mostly upright) direction."""
    ref = [1.0, 0.0, 0.0] if abs(t_dir[0]) < 0.9 else [0.0, 0.0, 1.0]
    a = kk.vnorm(kk.vcross(t_dir, ref))
    b = kk.vcross(t_dir, a)
    return a, b


def tree(parts, x, z, H, CR, seed, bed_y, leaf):
    """plaza.js's tree, its canopy and lights where the standalone hung them (the same draws), on a tree that grows as one
    (the visual-quality pass's third round): a trunk to 42 % of the height that flares into its roots (the laurel's
    fluted into buttresses, the ash's nearly round), forking into three limbs and a leader that curve up and out, each
    limb parting into the branches that carry the canopy's clusters; the laurels' aerial roots run down their trunks."""
    r = kk.rng(seed)
    trunks = parts["TrunksLaurel" if leaf == "laurel" else "TrunksAsh"]
    leaves, lights = parts["Leaves"], parts["Lights"]
    top = [x + (r() - 0.5) * 0.6, bed_y + H * 0.42, z + (r() - 0.5) * 0.6]
    trunk_lit = uplit(bed_y, 3.2, 0.12)
    g = kk.rng(seed + 99)   # the tree's own draws: the canopy and its lights stay where the standalone hung them
    laurel = leaf == "laurel"
    R0 = 0.26 if laurel else 0.22
    phase = g() * kk.TAU
    lean = [top[0] - x, top[2] - z]

    def spine(t):
        return [x + lean[0] * t * t, bed_y + H * 0.42 * t, z + lean[1] * t * t]

    def radius(t, a):
        flare = 1.0 + (1.1 if laurel else 0.7) * math.exp(-t * H * 0.42 / 0.45)
        taper = 1.0 - 0.28 * t
        fl = math.exp(-t * H * 0.42 / (1.6 if laurel else 0.6))
        lobes = (0.16 if laurel else 0.06) * fl * (math.sin(5 * a + phase) + 0.45 * math.sin(9 * a + 2.0 * phase))
        roots = (0.35 if laurel else 0.22) * math.exp(-t * H * 0.42 / 0.18) * max(0.0, math.sin(5 * a + phase)) ** 2
        return R0 * flare * taper * (1.0 + lobes) + roots

    around_k = max(1, round(kk.TAU * R0 * 1.2 / BARK_TILE))
    rows, around = 9, 12
    with trunks.washing(trunk_lit):
        def f(s, t):
            tt = (t ** 1.4)
            c = spine(tt)
            c2 = spine(min(1.0, tt + 0.02))
            ax, bx = _frame(kk.vnorm(kk.vsub(c2, c)) if tt < 1.0 else [0.0, 1.0, 0.0])
            a = s * kk.TAU
            rr = radius(tt, a)
            p = kk.vadd(c, kk.vadd(kk.vscale(ax, rr * math.cos(a)), kk.vscale(bx, rr * math.sin(a))))
            if tt < 0.02:
                p[1] = min(p[1], bed_y + 0.02)   # the root flare runs into the bed
            return p, (tt * H * 0.42 / BARK_TILE, s * around_k)
        trunks.surface(around, rows, f)
        fork = spine(1.0)
        r_top = radius(1.0, 0.0)
        with trunks.using(lambda u, v: (u * 0.4, v * 0.4)):
            trunks.sphere(fork, r_top * 1.02, 8, 5)
    # the canopy's clusters: the standalone's draws, unchanged
    cc = [top[0], bed_y + H * 0.68, top[2]]
    clusters = []
    for k in range(6):
        a = k * kk.TAU / 6 + r()
        d = CR * (0.35 + 0.25 * r())
        clusters.append([cc[0] + math.cos(a) * d, cc[1] + (r() - 0.3) * H * 0.18, cc[2] + math.sin(a) * d])
    clusters.append([cc[0], cc[1] + H * 0.16, cc[2]])
    with trunks.washing(trunk_lit):
        # three limbs, each carrying two neighbouring clusters; the leader carries the crown's
        order = sorted(range(6), key=lambda i: math.atan2(clusters[i][2] - cc[2], clusters[i][0] - cc[0]))
        start = int(g() * 2)
        for j in range(3):
            pair = [order[(start + 2 * j) % 6], order[(start + 2 * j + 1) % 6]]
            centre = [sum(clusters[i][k] for i in pair) / 2.0 for k in range(3)]
            limb_end = [kk.lerp(fork[0], centre[0], 0.5), kk.lerp(fork[1], centre[1], 0.42) + 0.4, kk.lerp(fork[2], centre[2], 0.5)]
            _bough(trunks, fork, limb_end, r_top * 0.62, r_top * 0.4, 6, 4, 0.12, max(1, around_k // 2))
            for i in pair:
                _bough(trunks, limb_end, clusters[i], r_top * 0.36, 0.035, 5, 3, 0.1, 1)
            if laurel:   # an aerial root from the limb down beside the trunk into the bed
                a = math.atan2(limb_end[2] - fork[2], limb_end[0] - fork[0])
                pts = []
                for i in range(5):
                    t = 1.0 - i / 4.0
                    c = spine(t)
                    rr = radius(t, a) + 0.025
                    pts.append([c[0] + math.cos(a) * rr, c[1] if i else fork[1] - 0.2, c[2] + math.sin(a) * rr])
                pts[-1][1] = bed_y - 0.02
                with trunks.using(lambda u, v: (u / BARK_TILE, v)):
                    trunks.tube(pts, 0.022, 4, radius=lambda s, k: 1.0 + 0.3 * k / 4)
        _bough(trunks, fork, clusters[6], r_top * 0.5, 0.03, 5, 4, 0.05, 1)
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
        lights.slots = glow(FAIRY[k % len(FAIRY)], 1.6)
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
    with trunks.band("canary", BANDS), trunks.washing(uplit(bed_y, 3.6, 0.15)):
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
        lights.slots = glow(FAIRY[i % len(FAIRY)], 0.8)
        kk.bulb(lights, frond_point(crown, d, side, rise, length, 0.5, 1.0), 0.09)
    for i in range(70):
        t = i / 70
        a = t * kk.TAU * 5.5
        p = [x + lean[0] * t * t * 0.9 + 0.5 * math.cos(a), bed_y + 0.4 + t * (H - 0.8), z + lean[1] * t * t * 0.9 + 0.5 * math.sin(a)]
        wraps.slots = glow(WRAPS[i % len(WRAPS)], 1.0)
        kk.bulb(wraps, p, 0.08)


def washingtonia(parts, x, z, H, bed_y):
    """plaza.js's Washingtonia: a tall slender trunk, the skirt of dead fronds under the crown, 26 fan leaves on stems."""
    trunks, leaves = parts["Trunks"], parts["Leaves"]
    pts = [[x + 0.3 * t * t, bed_y + H * t, z] for t in (i / 10 for i in range(11))]
    with trunks.band("wash", BANDS), trunks.washing(uplit(bed_y, 5.0, 0.12)):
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
        with trunks.band("wash", BANDS), trunks.washing(crown_lit):
            trunks.cyl(top, stem, 0.03, 0.02, 4)
        nrm = kk.vnorm([d[0] * -math.sin(el) * 0.2 + 0.01, math.cos(el), d[2] * -math.sin(el) * 0.2])
        side = kk.vnorm(kk.vcross(d, [0, 1, 0]))

        def P(u, w):
            return kk.vadd(stem, kk.vadd(kk.vscale(side, u * 0.75), kk.vscale(d, w * 1.5)))
        with leaves.using(kk.foliage_uv("fan")), leaves.washing(crown_lit):
            leaves.face([P(-1, -0.05), P(1, -0.05), P(1, 1), P(-1, 1)], [(0, 1), (1, 1), (1, 0), (0, 0)], facing=nrm)


# ---------------------------------------------------------------- maps

def _leaf(rgb, alpha, height, n, x, y, rot, length, width, col, layer, gloss=0.0, tip=0.8):
    """One leaf painted into the cluster: a lens with a pointed tip, broadest a third of the way up, from its petiole at
    (x, y) along `rot`; a lighter midrib, faint side veins, a dome and a glossy streak; layered over what is under it."""
    reach = length + 2
    i0, i1 = max(0, int(x - reach)), min(n, int(x + reach) + 1)
    j0, j1 = max(0, int(y - reach)), min(n, int(y + reach) + 1)
    if i0 >= i1 or j0 >= j1:
        return
    X, Y = np.meshgrid(np.arange(i0, i1) + 0.5 - x, np.arange(j0, j1) + 0.5 - y)
    c, s = math.cos(rot), math.sin(rot)
    v, u = X * c + Y * s, -X * s + Y * c          # v along the leaf from its petiole, u across
    tv = np.clip(v / length, 0.0, 1.0)
    w = width * np.power(np.sin(math.pi * np.clip(tv, 1e-3, 1.0) ** 0.75), tip)
    inside = (v > 0) & (v < length)
    cover = np.clip(0.5 + (w - np.abs(u)), 0.0, 1.0) * inside
    if not cover.any():
        return
    q = np.clip(np.abs(u) / np.maximum(w, 1e-3), 0.0, 1.0)
    mid = np.exp(-(u / max(0.8, 0.08 * width)) ** 2)
    veins = 0.5 + 0.5 * np.cos((tv * 9.0 - q * 2.2) * math.pi)
    shade = (0.82 + 0.22 * (1.0 - q)) * (1.0 + 0.25 * mid) * (0.95 + 0.06 * veins) * (0.9 + 0.2 * tv)
    shine = gloss * np.exp(-((u - 0.35 * w) / np.maximum(0.25 * w, 0.6)) ** 2) * np.sin(math.pi * tv)
    colour = col[None, None, :] * shade[..., None] + shine[..., None] * np.array([0.5, 0.55, 0.42])[None, None, :]
    dome = 1.4 * np.sqrt(np.clip(1.0 - q * q, 0.0, 1.0)) - 0.35 * mid + layer
    sl = (slice(j0, j1), slice(i0, i1))
    rgb[sl] = rgb[sl] * (1.0 - cover[..., None]) + colour * cover[..., None]
    height[sl] = height[sl] * (1.0 - cover) + dome * cover
    alpha[sl] = np.maximum(alpha[sl], cover)


def _twig(rgb, alpha, height, pts, width, col):
    """A twig painted under the leaves: a tapering brown stroke along pts."""
    for k in range(len(pts) - 1):
        (ax, ay), (bx, by) = pts[k], pts[k + 1]
        wk = max(0.7, width * (1.0 - k / len(pts)))
        n = rgb.shape[0]
        i0, i1 = max(0, int(min(ax, bx) - wk - 2)), min(n, int(max(ax, bx) + wk + 2))
        j0, j1 = max(0, int(min(ay, by) - wk - 2)), min(n, int(max(ay, by) + wk + 2))
        if i0 >= i1 or j0 >= j1:
            continue
        X, Y = np.meshgrid(np.arange(i0, i1) + 0.5, np.arange(j0, j1) + 0.5)
        dx, dy = bx - ax, by - ay
        tt = np.clip(((X - ax) * dx + (Y - ay) * dy) / max(1e-6, dx * dx + dy * dy), 0.0, 1.0)
        d = np.hypot(X - (ax + tt * dx), Y - (ay + tt * dy))
        cover = np.clip(0.5 + wk - d, 0.0, 1.0)
        sl = (slice(j0, j1), slice(i0, i1))
        rgb[sl] = rgb[sl] * (1.0 - cover[..., None]) + col[None, None, :] * cover[..., None]
        height[sl] = np.maximum(height[sl], cover * 0.8)
        alpha[sl] = np.maximum(alpha[sl], cover)


def leaf_cluster(n, count, seed, colours, size=(0.022, 0.014, 0.06, 0.035), kind="simple", gloss=0.0):
    """A leafy branch tip as plaza.js's leafTex was a cluster, redrawn (the visual-quality pass): twigs spreading from the
    cluster's heart, and along them `count` leaves (lenses with pointed tips, a midrib, side veins, a dome, each its own
    green and turn), the lower ones in the upper ones' shade through the relief; `kind` "compound" makes each leaf an
    ash's pinnate leaf (a rachis with paired leaflets and a terminal one). Returns (colour sRGB, alpha, height in mm)."""
    r = kk.rng(seed)
    rgb = np.zeros((n, n, 3))
    alpha = np.zeros((n, n))
    height = np.zeros((n, n))
    cx = cy = n / 2
    bark = np.array(kk.hex_srgb("#4A3A2C"))
    twigs = []
    for k in range(11):
        a = k * kk.TAU / 11 + (r() - 0.5) * 0.5
        bend = (r() - 0.5) * 0.9
        pts = []
        for i in range(9):
            f = i / 8
            aa = a + bend * f
            pts.append((cx + math.cos(aa) * n * (0.04 + 0.4 * f), cy + math.sin(aa) * n * (0.04 + 0.4 * f)))
        twigs.append(pts)
        _twig(rgb, alpha, height, pts, 2.6 * n / 512, bark)
    for k in range(count):
        tw = twigs[int(r() * len(twigs)) % len(twigs)]
        f = 0.2 + 0.8 * r()
        i = min(len(tw) - 2, int(f * (len(tw) - 1)))
        (ax, ay), (bx, by) = tw[i], tw[i + 1]
        along = math.atan2(by - ay, bx - ax)
        off = (r() - 0.5) * n * 0.09   # leaves crowd round the twig, not only on it
        x, y = kk.lerp(ax, bx, 0.5) - math.sin(along) * off, kk.lerp(ay, by, 0.5) + math.cos(along) * off
        side = 1 if k % 2 else -1
        rot = along + side * (0.5 + 0.6 * r())
        col = np.array(kk.hex_srgb(colours[int(r() * len(colours)) % len(colours)])) * (0.9 + 0.2 * r())
        length = n * (size[2] + size[3] * r())
        width = n * (size[0] + size[1] * r())
        layer = 1.5 * k / count
        if kind == "compound":
            rx, ry = x + math.cos(rot) * length * 1.6, y + math.sin(rot) * length * 1.6
            _twig(rgb, alpha, height, [(x, y), (rx, ry)], 1.1 * n / 512, np.array(kk.hex_srgb("#5A6A34")))
            for j in range(3):   # three pairs of leaflets and a terminal one
                px, py = kk.lerp(x, rx, 0.3 + 0.25 * j), kk.lerp(y, ry, 0.3 + 0.25 * j)
                for s in (-1, 1):
                    _leaf(rgb, alpha, height, n, px, py, rot + s * 1.0, length * 0.62, width * 0.7, col * (0.95 + 0.1 * r()), layer, gloss)
            _leaf(rgb, alpha, height, n, rx, ry, rot, length * 0.66, width * 0.72, col, layer, gloss)
        else:
            _leaf(rgb, alpha, height, n, x, y, rot, length, width, col, layer, gloss)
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

    place("ash", lambda w, h: leaf_cluster(w, 115, 5, ("#24461F", "#2E5627", "#3A6530", "#2A4D24", "#45703A"),
                                           (0.016, 0.008, 0.05, 0.022), kind="compound"))
    place("laurel", lambda w, h: leaf_cluster(w, 460, 13, ("#173A1C", "#1F4623", "#28552A", "#1B4020", "#2F5E2E"),
                                              (0.014, 0.008, 0.042, 0.018), gloss=0.35))
    place("shrub", lambda w, h: leaf_cluster(w, 260, 9, ("#1E3D1E", "#2A4F25", "#173318", "#33582B"), (0.02, 0.012, 0.05, 0.025)))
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


def _lin(h):
    return np.array(kk.lin(h))


def _half(a):
    h, w = a.shape[:2]
    return a.reshape(h // 2, 2, w // 2, 2, *a.shape[2:]).mean(axis=(1, 3))


def bark_maps(ctx):
    """The bark (the visual-quality pass's third round): each broadleaf species its own sheet tiling both ways at true
    scale (1 m a repeat, about 1 mm a texel round the trunk as along it, where one band had been squeezed round every
    trunk and branch alike), and the palms' trunks in bands on KioscoBark. The relief at full size; the ORM and the
    emissive map (the bark lit, for the uplights' wash) at half."""
    texel = BARK_TILE * 1000.0 / BARK_MAP
    for name, recipe in (("KioscoBarkAsh", ash_bark), ("KioscoBarkLaurel", laurel_bark)):
        col, H, rough = recipe(BARK_MAP)
        normal = selva.normal_map(H, (texel, texel), wrap=True)
        albedo, occlusion = kk.surface_detail(H, (texel, texel), col, strength=0.7)
        kk.save_canvas(ctx, name, "Albedo", albedo)
        kk.save_canvas(ctx, name, "Normal", normal)
        kk.save_canvas(ctx, name, "ORM", np.stack([_half(occlusion), _half(rough), np.zeros((BARK_MAP // 2, BARK_MAP // 2))], axis=2))
        kk.save_canvas(ctx, name, "Emissive", np.clip(_half(albedo) * 2.5, 0.0, 1.0))
    # KioscoBark: the palms' bands, u along the trunk (each band's tile), v round it
    n = BARK_MAP
    albedo = np.zeros((n, n, 3))
    normal = np.zeros((n, n, 3))
    occlusion = np.ones((n, n))
    rough = np.ones((n, n))
    for band, recipe in (("canary", canary_band), ("wash", wash_band), ("skirt", skirt_band)):
        v0, v1, tile, span = BANDS[band]
        j0, j1 = int(round(v0 * n)), int(round(v1 * n))
        col, H, rgh = recipe(n, j1 - j0)
        tx, ty = tile * 1000.0 / n, span * 1000.0 / (j1 - j0)
        normal[j0:j1] = selva.normal_map(H, (tx, ty), wrap=True)
        albedo[j0:j1], occlusion[j0:j1] = kk.surface_detail(H, (tx, ty), col, strength=0.7)
        rough[j0:j1] = rgh
    kk.save_canvas(ctx, "KioscoBark", "Albedo", albedo)
    kk.save_canvas(ctx, "KioscoBark", "Normal", normal)
    kk.save_canvas(ctx, "KioscoBark", "ORM", np.stack([_half(occlusion), _half(rough), np.zeros((n // 2, n // 2))], axis=2))
    kk.save_canvas(ctx, "KioscoBark", "Emissive", np.clip(_half(albedo) * 2.5, 0.0, 1.0))


def _worley(shape, count, seed, warp=None):
    """Tileable Worley noise with a domain warp (dx, dy in cell units): F1, F2 and the nearest cell's index."""
    h, w = shape
    cx, cy = count
    points = np.random.default_rng(seed).random((cy, cx, 2))
    X, Y = np.meshgrid((np.arange(w) + 0.5) / w * cx, (np.arange(h) + 0.5) / h * cy)
    if warp is not None:
        X = X + warp[0]
        Y = Y + warp[1]
    ix, iy = np.floor(X).astype(np.int64), np.floor(Y).astype(np.int64)
    f1 = np.full(shape, 9.0)
    f2 = np.full(shape, 9.0)
    index = np.zeros(shape, np.int64)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            nx, ny = ix + dx, iy + dy
            wx, wy = np.mod(nx, cx), np.mod(ny, cy)
            d = np.hypot(X - (nx + points[wy, wx, 0]), Y - (ny + points[wy, wx, 1]))
            closer = d < f1
            f2 = np.where(closer, f1, np.minimum(f2, d))
            index = np.where(closer, wy * cx + wx, index)
            f1 = np.where(closer, d, f1)
    return f1, f2, index


def ash_bark(n=1024, seed=7101):
    """Fraxinus uhdei, mature: corky ridges between deep fissures, the ridges flat-topped and interlacing in long
    diamonds (cells 17 cm along by 4 cm round), broken by short cross-checks; a finer network of shallow fissures in the
    plates; the ridges' tops weathered pale grey, their sides brown-grey, the fissures' walls cinnamon and their floors
    near black; crusts of grey-green and yellow lichen on the ridges, a little moss in the fissures. 1 m a repeat."""
    sm = selva.smoothstep
    wx = (kk.noise((n, n), seed + 1, beta=3.0, low_cut=2.0) - 0.5) * 0.9
    wy = (kk.noise((n, n), seed + 2, beta=3.0, low_cut=2.0) - 0.5) * 0.9
    f1, f2, idx = _worley((n, n), (6, 24), seed + 3, warp=(wx, wy))
    edge = f2 - f1                                   # 0 on a fissure's line
    width = 0.1 + 0.12 * kk.noise((n, n), seed + 4, beta=3.0, low_cut=3.0)
    plate = sm(0.0, 1.0, edge / width)               # 0 in the fissure, 1 on the ridge
    g1, g2, _ = _worley((n, n), (14, 52), seed + 5, warp=(wx * 1.6, wy * 1.6))
    fine = sm(0.0, 1.0, (g2 - g1) / 0.07)            # the plates' shallow fissures
    rand = (idx * 7919 % 101) / 101.0                # a per-ridge random
    fibres = kk.noise((n, n), seed + 6, beta=2.0, low_cut=30.0, stretch=(10.0, 1.0))
    checks = sm(0.47, 0.5, 0.5 - np.abs(kk.noise((n, n), seed + 7, beta=2.6, low_cut=8.0, stretch=(1.0, 6.0)) - 0.5))
    checks *= sm(0.55, 0.72, kk.noise((n, n), seed + 8, beta=3.0, low_cut=4.0)) * plate
    crown = sm(0.35, 1.0, edge / (width * 3.0))       # how near a ridge's flat top
    H = 16.0 * plate ** 0.6 + 3.0 * crown + 2.5 * (fine - 1.0) * plate + 1.4 * (fibres - 0.5) - 4.0 * checks + 2.0 * (rand - 0.5) * plate
    side = _lin("#685D52") * (0.9 + 0.2 * rand[..., None])
    top = _lin("#8E877E") * (0.92 + 0.16 * fibres[..., None])
    wall = _lin("#5E3E2C")
    floor = _lin("#1E150F")
    col = side * (1.0 - crown[..., None]) + top * crown[..., None]
    deep = 1.0 - plate
    col = col * (1.0 - sm(0.0, 0.6, deep)[..., None]) + wall * sm(0.0, 0.6, deep)[..., None]
    col = col * (1.0 - sm(0.55, 1.0, deep)[..., None]) + floor * sm(0.55, 1.0, deep)[..., None]
    col = col * (1.0 - 0.35 * checks[..., None])
    lichen_a = sm(0.68, 0.72, kk.noise((n, n), seed + 9, beta=2.4, low_cut=5.0)) * crown
    lichen_b = sm(0.74, 0.77, kk.noise((n, n), seed + 10, beta=2.2, low_cut=9.0)) * crown
    col = col * (1.0 - 0.6 * lichen_a[..., None]) + _lin("#A3AA93") * 0.6 * lichen_a[..., None]
    col = col * (1.0 - 0.5 * lichen_b[..., None]) + _lin("#B4A86C") * 0.5 * lichen_b[..., None]
    moss = sm(0.62, 0.7, kk.noise((n, n), seed + 11, beta=2.6, low_cut=4.0)) * sm(0.3, 0.8, deep)
    col = col * (1.0 - 0.7 * moss[..., None]) + _lin("#3F4A24") * 0.7 * moss[..., None]
    H = H + 0.6 * lichen_a + 0.4 * lichen_b
    rough = np.clip(0.86 + 0.1 * deep - 0.05 * crown, 0.0, 1.0)
    return col, H, rough


def laurel_bark(n=1024, seed=7201):
    """Ficus microcarpa: smooth pale grey bark, mottled grey, fawn and green-grey in broad patches; lenticels as short
    raised dashes round the trunk; fine folds round it, bunched where the bark wrinkled as it grew; crusts of pale
    lichen with crisp edges and dark spots; a seam here and there where stems fused. 1 m a repeat."""
    sm = selva.smoothstep
    mottle = kk.noise((n, n), seed + 1, beta=3.4, low_cut=1.5)
    patch = kk.noise((n, n), seed + 2, beta=3.0, low_cut=3.0)
    col = _lin("#9D988F")[None, None, :] * (0.88 + 0.24 * mottle[..., None]) * np.ones((n, n, 1))
    warm = sm(0.55, 0.7, patch)
    cool = sm(0.6, 0.72, 1.0 - patch)
    col = col * (1.0 - 0.45 * warm[..., None]) + _lin("#8C7E6E") * 0.45 * warm[..., None]
    col = col * (1.0 - 0.4 * cool[..., None]) + _lin("#8A9086") * 0.4 * cool[..., None]
    # lenticels: dashes 4–9 mm round the trunk by about 1 mm along
    l1, _, lid = _worley((n, n), (150, 60), seed + 3)
    keep = ((lid * 2654435761) % 997) / 997.0 < 0.38
    shape = sm(0.42, 0.25, l1) * keep
    tone = ((lid * 40503) % 89) / 89.0
    col = col * (1.0 - 0.5 * shape[..., None]) + (_lin("#B3A48D") * (tone[..., None] > 0.4) + _lin("#5F584F") * (tone[..., None] <= 0.4)) * 0.5 * shape[..., None]
    # folds round the trunk, bunched in bands
    folds = kk.noise((n, n), seed + 4, beta=2.2, low_cut=20.0, stretch=(1.0, 9.0))
    bunch = sm(0.5, 0.75, kk.noise((n, n), seed + 5, beta=3.0, low_cut=2.0, stretch=(1.0, 3.0)))
    crease = sm(0.46, 0.5, 0.5 - np.abs(folds - 0.5)) * (0.35 + 0.65 * bunch)
    col = col * (1.0 - 0.28 * crease[..., None])
    # pale lichen crusts, a few dark spots
    li = kk.noise((n, n), seed + 6, beta=2.9, low_cut=3.0)
    lichen = sm(0.76, 0.775, li)
    col = col * (1.0 - 0.55 * lichen[..., None]) + _lin("#C6C5BB") * 0.55 * lichen[..., None]
    spots = sm(0.78, 0.8, kk.noise((n, n), seed + 7, beta=2.0, low_cut=40.0)) * lichen
    col = col * (1.0 - 0.6 * spots[..., None])
    # a seam where two stems fused, running along
    seam_x = kk.noise((n, n), seed + 8, beta=3.5, low_cut=1.0, stretch=(6.0, 1.0)) - 0.5
    Y = (np.arange(n)[:, None] + 0.5) / n * np.ones((1, n))
    seam = sm(0.012, 0.0, np.abs(np.mod(Y + 0.25 * seam_x, 1.0) - 0.5))
    col = col * (1.0 - 0.45 * seam[..., None])
    H = 0.35 * shape + 1.2 * (mottle - 0.5) - 1.6 * crease + 0.25 * lichen - 3.0 * seam + 0.4 * (kk.noise((n, n), seed + 9, beta=2.0, low_cut=60.0) - 0.5)
    rough = np.clip(0.72 + 0.1 * (patch - 0.5) + 0.1 * lichen + 0.08 * crease, 0.0, 1.0)
    return col, H, rough


def canary_band(w=1024, h=512, seed=7301, along=26, around=13):
    """The Canary date palm's trunk (2.6 m along a repeat, its circumference round): the old leaf bases in a staggered
    lattice, `along` rows by `around` round (each about 20 cm across), overlapping like shingles: each rises from its
    lower edge to its upper edge, where it stands out as the petiole's cut face (pale, fibrous, rusty in places) over
    the shadowed seam above; narrow seams of matted fibre between them; sizes, tints and weathering vary scar to scar."""
    sm = selva.smoothstep
    U, V = np.meshgrid((np.arange(w) + 0.5) / w * along, (np.arange(h) + 0.5) / h * around)
    wu = 0.12 * (kk.noise((h, w), seed + 7, beta=3.0, low_cut=2.0) - 0.5) * along / 8.0
    wv = 0.12 * (kk.noise((h, w), seed + 8, beta=3.0, low_cut=2.0) - 0.5) * around / 4.0
    U, V = U + wu, V + wv
    row = np.floor(U)
    shifted = V + 0.5 * np.mod(row, 2.0)
    col_i = np.floor(shifted)
    rid = np.mod(row * 31.0 + col_i * 17.0 + 7.0, 97.0) / 97.0
    rid2 = np.mod(row * 13.0 + col_i * 29.0 + 3.0, 89.0) / 89.0
    fu = U - row - 0.5                                 # -0.5 at the scar's lower edge, +0.5 at its upper (toward the crown)
    fv = np.mod(shifted, 1.0) - 0.5
    dist = (np.abs(fu) / 0.5 + np.abs(fv) / 0.5) / (0.97 + 0.06 * rid)
    base = np.clip(1.0 - dist, 0.0, 1.0)
    inside = sm(0.0, 0.05, base)
    lift = sm(-0.5, 0.42, fu)                          # the shingle rises toward its upper edge
    face = sm(0.22, 0.34, fu) * inside                 # the cut face along the upper edge
    fib = kk.noise((h, w), seed + 1, beta=2.2, low_cut=24.0, stretch=(1.0, 8.0))
    fib2 = kk.noise((h, w), seed + 2, beta=2.0, low_cut=50.0, stretch=(8.0, 1.0))
    weather = sm(0.5, 0.8, kk.noise((h, w), seed + 3, beta=3.0, low_cut=3.0))
    body = _lin("#5C4A39") * (0.82 + 0.36 * rid[..., None]) * (0.9 + 0.2 * fib2[..., None])
    body = body * (1.0 - 0.3 * rid2[..., None]) + _lin("#6E4A30") * 0.3 * rid2[..., None]
    cut = _lin("#9A8669") * (0.85 + 0.3 * fib[..., None])
    mat = _lin("#3A2E23") * (0.8 + 0.4 * fib[..., None])
    scar = body * (0.75 + 0.35 * lift[..., None])
    scar = scar * (1.0 - face[..., None]) + cut * face[..., None]
    col = mat * (1.0 - inside[..., None]) + scar * inside[..., None]
    col = col * (1.0 - 0.3 * weather[..., None]) + _lin("#857C70") * 0.3 * weather[..., None]
    H = inside * (4.0 + 12.0 * lift) - 5.0 * (1.0 - inside) + 1.5 * (fib - 0.5) + 1.2 * (fib2 - 0.5) * inside - 2.0 * face * sm(0.38, 0.5, fu)
    rough = np.clip(0.88 + 0.06 * (1.0 - inside), 0.0, 1.0)
    return col, H, rough


def wash_band(w=1024, h=384, seed=7401):
    """The Washingtonia's trunk (2 m along a repeat): grey-brown, ringed by the old leaf bases' scars every 4–7 cm (wavy
    bands round the trunk), split by fine fissures along it, its fibre weathered pale on the ridges."""
    sm = selva.smoothstep
    X = (np.arange(w)[None, :] + 0.5) / w * np.ones((h, 1))
    wav = kk.noise((h, w), seed + 1, beta=3.2, low_cut=1.5, stretch=(1.0, 2.0)) - 0.5
    rings_n = 40
    phase = X * rings_n + 1.2 * wav + 0.4 * (kk.noise((h, w), seed + 2, beta=2.6, low_cut=3.0) - 0.5)
    d = np.abs(np.mod(phase, 1.0) - 0.5)
    ring = sm(0.4, 0.5, d) * (0.55 + 0.45 * sm(0.35, 0.6, kk.noise((h, w), seed + 7, beta=3.0, low_cut=4.0, stretch=(1.0, 3.0))))
    fis = kk.noise((h, w), seed + 3, beta=2.2, low_cut=10.0, stretch=(10.0, 1.0))
    crack = sm(0.45, 0.5, 0.5 - np.abs(fis - 0.5)) * sm(0.4, 0.6, kk.noise((h, w), seed + 6, beta=3.0, low_cut=3.0))
    tone = kk.noise((h, w), seed + 4, beta=3.0, low_cut=2.0)
    col = _lin("#77695B")[None, None, :] * (0.85 + 0.3 * tone[..., None]) * np.ones((h, w, 1))
    pale = sm(0.55, 0.75, kk.noise((h, w), seed + 5, beta=2.4, low_cut=6.0, stretch=(4.0, 1.0)))
    col = col * (1.0 - 0.35 * pale[..., None]) + _lin("#9C9285") * 0.35 * pale[..., None]
    col = col * (1.0 - 0.45 * ring[..., None]) * (1.0 - 0.35 * crack[..., None])
    H = -5.0 * ring - 2.5 * crack + 1.5 * (tone - 0.5) + 1.0 * (fis - 0.5)
    rough = np.clip(0.9 + 0.05 * ring, 0.0, 1.0)
    return col, H, rough


def skirt_band(w, h, seed=SEED):
    """The Washingtonia's skirt: dead fronds hanging in a thatch (along v), many strands, each a stem with folded
    leaflets, straw-grey to brown, darker deep in the thatch."""
    strands = kk.noise((h, w), seed + 5, beta=2.0, low_cut=40.0, stretch=(1.0, 10.0))
    clumps = kk.noise((h, w), seed + 6, beta=3.0, low_cut=4.0, stretch=(1.0, 4.0))
    Vs = ((np.arange(h) + 0.5) / h)[:, None] * np.ones((1, w))
    fold = 0.5 + 0.5 * np.cos((Vs * 40.0 + strands * 8.0) * math.pi)
    k = (0.55 + 0.7 * strands) * (0.75 + 0.4 * clumps) * (0.9 + 0.15 * fold)
    straw = _lin("#8A7650")[None, None, :] * (1.0 - clumps[..., None]) + _lin("#5A4630")[None, None, :] * clumps[..., None]
    return straw * k[..., None], 10.0 * strands + 4.0 * clumps + 1.0 * fold, np.ones((h, w))
