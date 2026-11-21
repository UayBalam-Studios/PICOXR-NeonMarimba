"""Kiosco de Jovel's papel picado and strings of lights (PRD GM-35; the Kiosco feature, part 2; refined in the Kiosco
realism feature, part 2), after the standalone's
"papel picado" and "strings of lights": eight strings of tissue flags from the eave's corners out to poles at r 17.5, a
ring of strings between the poles, and a ring round the eave (none across the front face, so the cathedral stays clear);
24 strings of fairy lights tented from the dome out over the plaza to r ≈ 25.

The flags follow plaza.js flag for flag (its catenaries, spacing and its design/colour sequence); the wires are the same
catenaries sampled at 20 segments, three-sided. Each flag hangs from its fold over the string and curls: its lower half
bends out at its own angle and the whole flag turns a little on the string, as tissue does in the night air.

Texture set: KioscoPapel (2048 × 1024, AlbedoA): the four cut designs (rows: the SAT rhombi, PEJEL, the star, the
flower) × the six fiesta colours (columns; the last two columns spare), 256 px cells: tissue paper cut as papel picado
is, a scalloped hem, a border of cut triangles, a lattice of small diamonds behind a lace medallion, the row of holes
along the fold; the tissue's fibres, the crease where the stack was folded to cut it, a soft crumple; the emissive map
is the paper's own colour, lit through (the row emits white).
Modules: Flags (AR_KioscoPapel: two-sided, probe-lit, cut out), Trim (AR_KioscoTrim: the wires on the wire band, the
poles on the steel band), PoleLamps (AR_KioscoLamps, slot STEADY: the globes on the poles), Fairy (AR_KioscoSparkles,
NM_Glow Round: soft round bulbs turned to the player, mostly warm white, some ámbar and a soft rosa; Unity writes their
channel, brilliance)."""

import math

import numpy as np

import _kiosco as kk
import nm_blender as nm

SEED = 6121
BUDGETS = {"Flags": 7000, "Trim": 6500, "PoleLamps": 1000, "Fairy": 3000}
CELL = 256


def build(ctx):
    nm.reset_scene(SEED)
    papel_maps(ctx)
    L = kk.L_()
    K, PP, FL = L["kiosk"], L["papel"], L["lights"]
    PL = kk.PL()
    bed_y = PL + L["plaza"]["bedH"]

    flags = kk.KPart("Flags", double=True)
    trim = kk.KPart("Trim")
    lamps = kk.KPart("PoleLamps", uv=kk.lens_uv())
    fairy = kk.KPart("Fairy", glow=True)
    count = [0]
    rr = kk.rng(SEED + 9)

    def wire(pts, r):
        with trim.band("wire", kk.TRIM):
            trim.tube(pts, r, 3)

    def string(a, b, sag):
        """plaza.js's flags(): a wire and a flag every `spacing` metres along the 40-point catenary."""
        pts = kk.catenary(a, b, sag, 40)
        wire(kk.catenary(a, b, sag, 20), 0.006)
        acc = 0.0
        w, h = PP["flag"][0] / 2.0, PP["flag"][1]
        for i in range(1, len(pts)):
            acc += math.dist(pts[i], pts[i - 1])
            if acc < PP["spacing"]:
                continue
            acc = 0.0
            t = kk.vnorm(kk.vsub(pts[i], pts[i - 1]))
            p = pts[i]
            n = count[0]
            design, colour = n % 4, (n * 5 + (n >> 2)) % len(kk.PAPEL_COLOURS)
            count[0] += 1
            u0, v0, du, dv = kk.papel_cell(design, colour)
            eu, ev = 0.6 / (8 * CELL), 0.6 / (4 * CELL)
            # The flag hangs from its fold, turned a little on the string; its lower half curls out at its own angle.
            out = kk.vnorm(kk.vcross(t, [0.0, 1.0, 0.0]))
            turn = (rr() - 0.5) * 0.5
            out = kk.vnorm(kk.vadd(kk.vscale(out, math.cos(turn)), [0.0, math.sin(turn) * 0.3, 0.0]))
            down = kk.vnorm(kk.vcross(out, t))
            if down[1] > 0.0:
                down = kk.vscale(down, -1.0)
            curl = (rr() - 0.3) * 0.7
            mid = kk.vadd(p, kk.vscale(down, h * 0.5))
            low = kk.vadd(mid, kk.vadd(kk.vscale(down, h * 0.5 * math.cos(curl)), kk.vscale(out, h * 0.5 * math.sin(curl))))
            vm = v0 + dv * 0.5
            for (top_c, bot_c, va, vb, face_n) in ((p, mid, v0 + ev, vm, out),
                                                   (mid, low, vm, v0 + dv - ev,
                                                    kk.vnorm(kk.vadd(kk.vscale(out, math.cos(curl)), kk.vscale(down, -math.sin(curl)))))):
                corners = [kk.vadd(top_c, kk.vscale(t, -w)), kk.vadd(top_c, kk.vscale(t, w)), kk.vadd(bot_c, kk.vscale(t, w)),
                           kk.vadd(bot_c, kk.vscale(t, -w))]
                uvs = [(u0 + eu, va), (u0 + du - eu, va), (u0 + du - eu, vb), (u0 + eu, vb)]
                flags.face(corners, uvs, facing=face_n)

    def pole_top(k):
        return kk.at_az(kk.v_az(k), PP["poleR"], PL + PP["poleH"])

    for k in range(8):
        az = kk.v_az(k)
        base = kk.at_az(az, PP["poleR"], bed_y)
        with trim.band("steel", kk.TRIM):
            trim.cyl(base, pole_top(k), 0.05, 0.04, 8, caps=True)
        with lamps.slot(kk.LAMP_STEADY):
            lamps.sphere(kk.vadd(pole_top(k), [0.0, 0.1, 0.0]), 0.09, 10, 6)
        string(kk.at_az(az, K["colR"] + 0.22, K["colH"] + 0.05), kk.vadd(pole_top(k), [0.0, -0.3, 0.0]), 0.55)
        string(kk.vadd(pole_top(k), [0.0, -0.5, 0.0]), kk.vadd(pole_top(k + 1), [0.0, -0.5, 0.0]), 0.75)
        if k != 0:   # not across the cathedral
            y = K["eaveY"] - K["valance"] - 0.02
            string(kk.at_az(kk.v_az(k - 1), K["roofR"] + 0.1, y), kk.at_az(az, K["roofR"] + 0.1, y), 0.2)

    # The strings of lights tented from the dome out over the plaza.
    # Festoon bulbs, mostly warm white, now and then ámbar or a soft rosa (no rainbow).
    colours = [tuple(kk.lin(c)) for c in (L["palette"]["warm"], L["palette"]["warm"], L["palette"]["ambar"], L["palette"]["warm"],
                                          "#FFB0A0")]
    lights = 0
    for i in range(FL["strings"]):
        az = (i + 0.5) * kk.TAU / FL["strings"]
        a = kk.at_az(az, FL["from"][0], FL["from"][1])
        b = kk.at_az(az, FL["to"] + 3.0 * math.sin(i * 1.7), FL["toY"])
        pts = kk.catenary(a, b, 0.7, 60)
        wire(kk.catenary(a, b, 0.7, 20), 0.005)
        acc, n = 0.0, 0
        for k in range(1, len(pts)):
            acc += math.dist(pts[k], pts[k - 1])
            if acc < FL["spacing"]:
                continue
            acc = 0.0
            fairy.slots = colours[(n + i) % len(colours)]
            n += 1
            kk.bulb(fairy, pts[k], 0.07)
            lights += 1

    print(f"[KioscoPapel] {count[0]} flags, {lights} fairy lights")
    entries = [kk.export(ctx, flags, "Flags", BUDGETS["Flags"], lightmapped=False),
               kk.export(ctx, trim, "Trim", BUDGETS["Trim"]),
               kk.export(ctx, lamps, "PoleLamps", BUDGETS["PoleLamps"]),
               kk.export(ctx, fairy, "Fairy", BUDGETS["Fairy"], lightmapped=False)]
    kk.write_sidecar(ctx, entries, "KioscoPapel")


# ---------------------------------------------------------------- maps

def design_alpha(k):
    """A papel picado cell at 256 px, cut as the real ones are: the tissue under its fold (a row of holes where it folds
    over the string), a frame of cut triangles round a lattice of small diamonds, a lace medallion in the middle (k: the
    SAT rhombi, PEJEL, the star, the flower) and a scalloped hem with a hole in each scallop."""
    s = CELL / 256.0
    cv = kk.Canvas(CELL, CELL, "#FFFFFF", alpha=0.0)
    cv.fill_rect(10 * s, 4 * s, 236 * s, 238 * s, "#FFFFFF")
    # the hem: scallops with a hole in each
    for i in range(7):
        cx, cy, r = (27 + i * 33.6) * s, 243 * s, 15 * s
        cv.cut(cv.poly(kk.arc_points(cx, cy, r, math.pi, 2.0 * math.pi, 24)))
        cv.cut(cv.circle(cx, 224 * s, 3.2 * s))
    # the fold's holes
    for i in range(14):
        cv.cut(cv.circle((22 + i * 16.5) * s, 18 * s, 3.0 * s))
    # the frame: a band of triangles cut alternately up and down round the field
    def tri_band(x0, y0, x1, y1, n, horizontal):
        for i in range(n):
            f0, f1 = i / n, (i + 1) / n
            if horizontal:
                xa, xb = x0 + (x1 - x0) * f0, x0 + (x1 - x0) * f1
                pts = [(xa, y1), ((xa + xb) / 2, y0), (xb, y1)] if i % 2 else [(xa, y0), ((xa + xb) / 2, y1), (xb, y0)]
            else:
                ya, yb = y0 + (y1 - y0) * f0, y0 + (y1 - y0) * f1
                pts = [(x1, ya), (x0, (ya + yb) / 2), (x1, yb)] if i % 2 else [(x0, ya), (x1, (ya + yb) / 2), (x0, yb)]
            shrink = [((a[0] - (pts[0][0] + pts[1][0] + pts[2][0]) / 3) * 0.72 + (pts[0][0] + pts[1][0] + pts[2][0]) / 3,
                       (a[1] - (pts[0][1] + pts[1][1] + pts[2][1]) / 3) * 0.72 + (pts[0][1] + pts[1][1] + pts[2][1]) / 3) for a in pts]
            cv.cut(cv.poly(shrink))
    tri_band(24 * s, 28 * s, 232 * s, 40 * s, 18, True)
    tri_band(24 * s, 200 * s, 232 * s, 212 * s, 18, True)
    tri_band(20 * s, 42 * s, 32 * s, 198 * s, 13, False)
    tri_band(224 * s, 42 * s, 236 * s, 198 * s, 13, False)
    # the field: a lattice of small diamonds, clear of the medallion
    cx, cy = 128 * s, 120 * s
    for gy in range(8):
        for gx in range(10):
            x, y = (46 + gx * 18 + (9 if gy % 2 else 0)) * s, (52 + gy * 19) * s
            if x > 216 * s or math.hypot(x - cx, (y - cy) * 1.05) < 70 * s:
                continue
            a = 3.6 * s
            cv.cut(cv.poly([(x - a, y), (x, y - a * 1.2), (x + a, y), (x, y + a * 1.2)]))
    # the medallion: its lace cut with a fine pen
    p = kk.Pen(cv, cx, cy, 62 * s, math.pi / 2.0, 0.035, cut=True)
    p.circle(0, 0, 1.08, 0.022)
    for i in range(24):
        a = i * kk.TAU / 24
        p.dot(1.0 * math.cos(a), 1.0 * math.sin(a), 0.03)
    if k == 0:   # the SAT rhombi
        for f in (0.86, 0.62, 0.38):
            p.rhombus(0, 0, f, f)
        p.rhombus(0, 0, 0.14, 0.14)
        for u, v in ((-0.5, 0.5), (0.5, 0.5), (-0.5, -0.5), (0.5, -0.5)):
            p.rhombus(u, v, 0.13, 0.13)
            p.dot(u, v, 0.035)
        for i in range(4):
            a = i * kk.TAU / 4 + kk.TAU / 8
            p.line([(0.16 * math.cos(a), 0.16 * math.sin(a)), (0.36 * math.cos(a), 0.36 * math.sin(a))])
    elif k == 1:   # PEJEL
        p.rhombus(0, 0, 0.32, 0.32)
        p.rhombus(0, 0, 0.14, 0.14)
        p.line([(-0.32, 0), (-0.62, 0)])
        p.line([(0.32, 0), (0.62, 0)])
        p.rhombus(-0.78, 0, 0.16, 0.16)
        p.rhombus(0.78, 0, 0.16, 0.16)
        for su in (-1, 1):
            for sv in (-1, 1):
                p.spiral(su * 0.4, sv * 0.52, 0.26, 1.3, su * sv)
                p.dot(su * 0.7, sv * 0.68, 0.04)
        p.rhombus(0, 0.74, 0.14, 0.18)
        p.rhombus(0, -0.74, 0.14, 0.18)
    elif k == 2:   # the star
        kk.star(p.sub(0, 0, 0.92))
        kk.star(p.sub(0, 0, 0.5))
        kk.star(p.sub(0, 0, 0.22))
        for i in range(8):
            a = i * kk.TAU / 8 + kk.TAU / 16
            p.line([(0.42 * math.cos(a), 0.42 * math.sin(a)), (0.82 * math.cos(a), 0.82 * math.sin(a))])
            p.dot(0.9 * math.cos(a), 0.9 * math.sin(a), 0.045)
    else:   # the flower
        for i in range(8):
            a = i * kk.TAU / 8
            c, sn = math.cos(a), math.sin(a)
            # a petal: its outline and a vein, as the cutter leaves them
            p.line([(0.18 * c, 0.18 * sn), (0.5 * c - 0.16 * sn, 0.5 * sn + 0.16 * c), (0.86 * c, 0.86 * sn),
                    (0.5 * c + 0.16 * sn, 0.5 * sn - 0.16 * c), (0.18 * c, 0.18 * sn)])
            p.line([(0.3 * c, 0.3 * sn), (0.68 * c, 0.68 * sn)], 0.018)
        p.circle(0, 0, 0.16)
        for i in range(8):
            a = i * kk.TAU / 8 + kk.TAU / 16
            p.dot(0.62 * math.cos(a), 0.62 * math.sin(a), 0.04)
    return cv.a


def papel_maps(ctx):
    w, h = 8 * CELL, 4 * CELL
    alpha = np.zeros((h, w))
    albedo = np.zeros((h, w, 3))
    emissive = np.zeros((h, w, 3))
    # Tissue: its fibres (fine, stretched along the sheet), a soft crumple, the crease down the middle and across where
    # the stack was folded to cut it, and a few random creases.
    fibre = kk.noise((h, w), SEED + 3, beta=2.0, low_cut=40.0, stretch=(1.0, 3.0))
    crumple = kk.noise((h, w), SEED + 1, beta=3.0, low_cut=6.0)
    creases = kk.noise((h, w), SEED + 2, beta=3.4, low_cut=3.0, stretch=(1.0, 4.0))
    X = (np.arange(w) % CELL + 0.5) / CELL
    Y = (np.arange(h) % CELL + 0.5) / CELL
    fold = np.exp(-((X[None, :] - 0.5) / 0.012) ** 2) + 0.6 * np.exp(-((Y[:, None] - 0.5) / 0.012) ** 2)
    height = 0.3 * (crumple - 0.5) + 0.22 * np.abs(creases - 0.5) - 0.25 * fold + 0.04 * (fibre - 0.5)
    cells = [design_alpha(k) for k in range(4)]
    names = list(kk.PAPEL_COLOURS) + ["cal", "cal"]
    for d in range(4):
        for c, name in enumerate(names):
            u0, v0, du, dv = kk.papel_cell(d, c)
            i0, j0 = int(round(u0 * w)), int(round(v0 * h))
            sl = (slice(j0, j0 + CELL), slice(i0, i0 + CELL))
            colour = np.array(kk.palette(name)) if c < 6 else np.array(kk.lin("#F2ECE0"))
            alpha[sl] = cells[d] if c < 6 else 0.0
            tone = (0.88 + 0.2 * crumple[sl] + 0.08 * (fibre[sl] - 0.5))[..., None]
            albedo[sl] = colour * 0.62 * tone
            # lit through: brighter where the tissue is thin (the crumple's crests), the fold's crease darker
            emissive[sl] = colour * (0.8 + 0.3 * (crumple[sl][..., None] - 0.5)) * (1.0 - 0.3 * fold[sl][..., None])
    texel = 0.32 * 1000.0 / (236 * CELL / 256.0)   # mm per texel across a flag
    height_mm = height * alpha
    albedo, occlusion = kk.surface_detail(height_mm, (texel, texel), albedo, strength=0.4, wrap=False)
    roughness = np.full((h, w), 0.9) - 0.05 * crumple
    kk.save_set(ctx, "KioscoPapel", albedo, height_mm, occlusion, roughness, emissive=emissive, texel_mm=(texel, texel),
                wrap=False, alpha=alpha)
