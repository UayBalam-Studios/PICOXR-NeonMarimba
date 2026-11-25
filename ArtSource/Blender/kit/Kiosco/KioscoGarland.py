"""Kiosco de Jovel's garland (PRD GM-35, GM-19; the Kiosco feature, part 2; rebuilt in the Kiosco realism feature,
part 2): twelve giant Mexican crepe-paper dahlias (0.27 m petals), one per pitch class, C on the player's left to B on
the right, hung along the eave's inner edge over the three front faces (azimuth −62° to +62°, y 3.1), each facing the
middle; a twisted twine sagging between the columns behind them, hung with crepe-paper leaves.

Each dahlia is five rings of broad, oval petals with rounded tips, cupped along their length, curled up at their edges
and creased down the middle, every petal its own length and turn (`kk.crepe_flower`), round a fringed centre in ochre
paper (`kk.fringe_centre`). The paper is crepe: fine crinkles running from the heart to the tip, stretched smoother
toward the tip, the cut edges catching the light. Each flower is lit from within in its pitch class's colour: the
glow is brightest at its heart and falls off toward the petals' tips.

Texture set: KioscoPaper (1024², kk.PAPER_COLUMNS: 8 cells of 128 × 512 px in two rows, canvas rows, t down a cell).
Row 0: crepe paper in the fiesta's colours (deeper at the heart, its emissive the colour, brightest at the heart), the
last cell neutral (the garland's flowers, lit in their pitch class's colour by NM_Lit's per-vertex channel). Row 1: the
crepe leaves (a midrib and veins), the balloons' latex in six colours (glossy, glowing their colour) and the planters'
soil.

Modules:
- Flowers (AR_KioscoGarland): the twelve dahlias in the neutral cell. Unity writes each vertex's pitch class (the nearest
  flower: kiosco_layout.json's flowers, in order C to B) into TEXCOORD3. Each petal's Motion weight (UV2) is its
  distance from its flower's centre over the flower's radius, so a strike of its pitch class opens the flower toward
  the player (NM_Lit's pump along TEXCOORD3.zw), the tips most, the heart not at all.
- Rope (AR_KioscoPaper): the twine's two strands in the leaf cell's darkest stretch, and its crepe leaves (two-sided).
- Cores (AR_KioscoPaper): each flower's fringed centre in the ámbar cell.

The garland round the eave (the Kiosco garland-ring feature): so the flowers close round the player, the front garland is
repeated over the other five faces (kiosco_layout.json's ringFlowers: its left two thirds turned three faces, C to G over
the right side; the whole of it turned five faces, C to B behind and over the left side). A repeated flower is its pitch
class's twin at the front (the same seed, the same petals), lit and opened as the front's are; each face's twine sags from
column to column with its leaves as the front's. Each repeated face is its own two modules, so only those in view draw:
- Flowers2 … Flowers6 (AR_KioscoGarland): that face's four dahlias, its channels written by Unity as the front's.
- Paper2 … Paper6 (AR_KioscoPaper): that face's twine and leaves, and its dahlias' fringed centres."""

import math

import numpy as np

import _kiosco as kk
import _selva as selva
import nm_blender as nm

SEED = 6104
# The faces the repeats hang over (face k at azimuth 45k; the front garland's are 7, 0 and 1).
RING_FACES = (2, 3, 4, 5, 6)
BUDGETS = {"Flowers": 31000, "Rope": 4000, "Cores": 3000}
BUDGETS.update({f"Flowers{k}": 10400 for k in RING_FACES})
BUDGETS.update({f"Paper{k}": 2200 for k in RING_FACES})


def build(ctx):
    nm.reset_scene(SEED)
    paper_maps(ctx)
    L = kk.L_()
    K, G = L["kiosk"], L["garland"]
    entries = [kk.export(ctx, flowers(K, G), "Flowers", BUDGETS["Flowers"]),
               kk.export(ctx, rope(K), "Rope", BUDGETS["Rope"]),
               kk.export(ctx, cores(K, G), "Cores", BUDGETS["Cores"])]
    for face in RING_FACES:
        entries.append(kk.export(ctx, ring_flowers(K, G, face), f"Flowers{face}", BUDGETS[f"Flowers{face}"]))
        entries.append(kk.export(ctx, ring_paper(K, G, face), f"Paper{face}", BUDGETS[f"Paper{face}"]))
    kk.write_sidecar(ctx, entries, "KioscoPaper")


def on_chord(K, az, inset, y):
    """plaza.js's onChord: a point on the octagon's chord at the columns' radius, `inset` in from it."""
    k = math.floor(az / (45 * kk.DEG) + 0.5)        # JS Math.round
    d = (kk.apo(K["colR"]) - inset) / math.cos(az - kk.f_az(k))
    return kk.at_az(az, d, y)


def flower_at(K, G, pc):
    az = kk.lerp(G["az"][0], G["az"][1], pc / (G["count"] - 1)) * kk.DEG
    return az, on_chord(K, az, G["inset"], G["y"])


def ring_on(K, G, face):
    """The repeated flowers over a face (the garland-ring feature): (azimuth in radians, position, pitch class) each."""
    out = []
    for az_deg, pc in G["ring"][G["count"]:]:
        az = az_deg * kk.DEG
        if math.floor(az / (45 * kk.DEG) + 0.5) % 8 == face:
            out.append((az, on_chord(K, az, G["inset"], G["y"]), pc))
    return out


def dahlia(p, G, az, at, pc):
    """One of the garland's dahlias at `at` (azimuth `az`), facing the middle. Its seed is its pitch class's, so a
    repeated flower is the front one's twin."""
    centre = kk.to_blender(at)

    def opening(co, centre=centre, r0=G["size"]):
        # Blender co: the petal's reach from its flower's heart, 0 at the heart to 1 at the outer tips.
        return min(1.0, math.dist(tuple(co), centre) / r0)

    with p.frame(at, kk.in_q(az)), p.b.moving(opening):
        kk.crepe_flower(p, G["size"], kk.CREPE_DAHLIA, 4, 5, seed=SEED + 31 * pc)


def flowers(K, G):
    p = kk.KPart("Flowers", uv=kk.paper_uv("neutral"))
    for pc in range(G["count"]):
        az, at = flower_at(K, G, pc)
        dahlia(p, G, az, at, pc)
    return p


def ring_flowers(K, G, face):
    p = kk.KPart(f"Flowers{face}", uv=kk.paper_uv("neutral"))
    for az, at, pc in ring_on(K, G, face):
        dahlia(p, G, az, at, pc)
    return p


def ring_paper(K, G, face):
    """A repeated face's paper: the twine from column to column with its leaves, and its dahlias' fringed centres."""
    a = kk.f_az(face)
    p = twine(f"Paper{face}", rope_path(K, a - 22.5 * kk.DEG, a + 22.5 * kk.DEG, 32), SEED + 7 + 101 * face)
    with p.using(kk.paper_uv("ambar")):
        for az, at, pc in ring_on(K, G, face):
            centre(p, G, az, at)
    return p


def rope_path(K, a0=-67.5 * kk.DEG, a1=67.5 * kk.DEG, n=96):
    """The twine's sag from column to column along the eave's chords, inside the beam: n segments from a0 to a1."""
    pts = []
    for i in range(n + 1):
        a = kk.lerp(a0, a1, i / n)
        seg = ((a - a0) / (45 * kk.DEG)) % 1.0
        pts.append(on_chord(K, a, 0.14, K["colH"] - 0.05 - 0.28 * math.sin(math.pi * seg)))
    return pts


def rope(K):
    return twine("Rope", rope_path(K), SEED + 7)


def twine(name, pts, seed):
    """The twine: two strands twisted round the sag (a turn every 9 cm), and crepe leaves tied along it every 17 cm,
    each folded on its midrib and hanging off the twine at its own angle."""
    leaf_cell = kk.paper_uv("leaf")
    p = kk.KPart(name, uv=lambda u, v: leaf_cell(0.02 + 0.06 * (u % 1.0), 0.02 + 0.04 * v))
    # the strands' frames: a side vector across the sag (horizontal), the second axis from it
    along, frames = [0.0], []
    for i in range(1, len(pts)):
        along.append(along[-1] + math.dist(pts[i], pts[i - 1]))
    for i, q in enumerate(pts):
        t = kk.vnorm(kk.vsub(pts[min(len(pts) - 1, i + 1)], pts[max(0, i - 1)]))
        side = kk.vnorm(kk.vcross(t, [0.0, 1.0, 0.0]))
        up = kk.vcross(side, t)
        frames.append((side, up))
    for strand in (0.0, math.pi):
        path = []
        for i, q in enumerate(pts):
            a = strand + kk.TAU * along[i] / 0.09
            side, up = frames[i]
            path.append(kk.vadd(q, kk.vadd(kk.vscale(side, 0.009 * math.cos(a)), kk.vscale(up, 0.009 * math.sin(a)))))
        p.tube(path, 0.007, 5)
    # the leaves
    r = kk.rng(seed)
    leaf = kk.paper_uv("leaf")
    p.double = True
    acc = 0.0
    with p.using(leaf):
        for i in range(1, len(pts)):
            acc += math.dist(pts[i], pts[i - 1])
            if acc < 0.17:
                continue
            acc = 0.0
            side, up = frames[i]
            ang = (r() - 0.5) * 2.4
            d = kk.vnorm(kk.vadd(kk.vscale(side, math.cos(ang) * 0.7), kk.vscale([0.0, -1.0, 0.0], 0.6 + 0.3 * math.sin(ang))))
            across = kk.vnorm(kk.vcross(d, up))
            n = kk.vnorm(kk.vcross(across, d))
            length, width = 0.1 + 0.05 * r(), 0.035 + 0.015 * r()
            base = pts[i]

            def f(s, t, base=base, d=d, across=across, n=n, length=length, width=width):
                u = 2.0 * s - 1.0
                w = width * math.sin(math.pi * min(1.0, 0.1 + 0.95 * t)) ** 0.8
                fold = 0.25 * w * abs(u)
                droop = 0.25 * length * t * t
                return kk.vadd(base, kk.vadd(kk.vscale(d, t * length), kk.vadd(kk.vscale(across, u * w),
                                                                                kk.vscale(n, fold - droop)))), (s, t)
            p.surface(2, 3, f)
    p.double = False
    return p


def centre(p, G, az, at):
    """A dahlia's fringed centre, 5.5 cm in front of its heart."""
    with p.frame(at, kk.in_q(az)), p.frame([0.0, 0.0, 0.055]):
        kk.fringe_centre(p, G["size"] * 0.17, 22, G["size"] * 0.16)


def cores(K, G):
    p = kk.KPart("Cores", uv=kk.paper_uv("ambar"))
    for pc in range(G["count"]):
        az, at = flower_at(K, G, pc)
        centre(p, G, az, at)
    return p


# ---------------------------------------------------------------- maps


def crepe(ch, cw, seed):
    """Crepe paper over a petal's cell (rows: heart to tip, columns: across): crinkles running along the petal, a ridge
    every ~2 mm at the heart spreading and smoothing toward the tip as the paper was stretched to cup it, wavering;
    the fibre's faint mottle. Returns (ridges 0..1, height in mm, mottle)."""
    T = ((np.arange(ch) + 0.5) / ch)[:, None]
    X = (np.arange(cw) + 0.5)[None, :]
    waver = kk.noise((ch, cw), seed, beta=3.0, low_cut=2.0, stretch=(1.0, 3.0))
    pitch = 3.2 * (1.0 + 0.7 * T)
    phase = X / pitch + 1.2 * (waver - 0.5) + 0.15 * kk.noise((ch, cw), seed + 1, beta=2.2, low_cut=10.0)
    ridges = 0.5 + 0.5 * np.cos(kk.TAU * phase)
    depth = 0.12 * (1.0 - 0.65 * T)
    mottle = kk.noise((ch, cw), seed + 2, beta=2.6, low_cut=6.0)
    height = depth * ridges + 0.02 * (mottle - 0.5)
    return ridges, height, mottle


def paper_maps(ctx):
    n = 1024
    cw, ch = n // 8, n // 2
    albedo = np.zeros((n, n, 3))
    emissive = np.zeros((n, n, 3))
    height = np.zeros((n, n))
    rough = np.ones((n, n))
    ridges, crepe_h, mottle = crepe(ch, cw, SEED + 1)
    T = ((np.arange(ch) + 0.5) / ch)[:, None] * np.ones((1, cw))
    S = ((np.arange(cw) + 0.5) / cw)[None, :] * np.ones((ch, 1))
    # the cut edges (the cell's sides and the tip) catch the light: a hair lighter, a touch rougher
    edge = np.clip(1.0 - np.minimum(np.minimum(S, 1.0 - S) * cw, (1.0 - T) * ch) / 2.5, 0.0, 1.0)
    heart = 1.0 - T                                   # the flower's heart is the cell's top
    for col, name in enumerate(kk.PAPER_COLUMNS[0]):
        sl = (slice(0, ch), slice(col * cw, (col + 1) * cw))
        if name == "neutral":
            # The garland's paper: a warm white the pitch class's light shines through; deeper at the heart.
            colour = np.array([0.6, 0.56, 0.5])
            tone = 0.82 + 0.22 * T
            glow = np.array([1.0, 1.0, 1.0])
        else:
            colour = np.array(kk.palette(name)) * 0.72
            tone = 0.72 + 0.34 * T
            glow = np.array(kk.palette(name))
        a = colour * (tone * (0.9 + 0.12 * ridges + 0.08 * (mottle - 0.5)))[..., None]
        albedo[sl] = a * (1.0 + 0.12 * edge[..., None])
        # lit from within: brightest at the heart, falling to a third at the tips, the crinkles' crests a little brighter
        emissive[sl] = glow * ((0.34 + 0.66 * heart ** 1.4) * (0.88 + 0.12 * ridges))[..., None]
        height[sl] = crepe_h
        rough[sl] = 0.88 + 0.08 * edge
    for col, name in enumerate(kk.PAPER_COLUMNS[1]):
        sl = (slice(ch, n), slice(col * cw, (col + 1) * cw))
        if name == "leaf":
            # crepe leaves: deep green, a pale midrib down the cell, veins angling out from it, crinkles along
            mid = np.exp(-((S - 0.5) / 0.03) ** 2)
            veins = 0.5 + 0.5 * np.cos(kk.TAU * (T * 9.0 - np.abs(S - 0.5) * 3.0))
            vein = selva.smoothstep(0.85, 0.97, veins) * (np.abs(S - 0.5) > 0.04)
            a = np.array(kk.lin("#3d7d3e")) * (0.85 + 0.2 * ridges + 0.12 * (mottle - 0.5))[..., None]
            a = a * (1.0 + 0.6 * mid[..., None] + 0.25 * vein[..., None])
            # the twine's stretch (the leaf cell's top-left corner): dark brown jute
            a[: int(0.06 * ch), : int(0.08 * cw)] = np.array(kk.lin("#3a2a18"))
            albedo[sl] = a
            height[sl] = crepe_h * 0.8 + 0.1 * mid + 0.05 * vein
            rough[sl] = 0.85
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
    texel = 0.6
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.35, wrap=False, crease=0.06)
    kk.save_set(ctx, "KioscoPaper", albedo, height, occlusion, rough, emissive=emissive, texel_mm=(texel, texel), wrap=False)
