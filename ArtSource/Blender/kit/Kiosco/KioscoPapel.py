"""Kiosco de Jovel's papel picado and strings of lights (PRD GM-35; the Kiosco feature, part 2), after the standalone's
"papel picado" and "strings of lights": eight strings of tissue flags from the eave's corners out to poles at r 17.5, a
ring of strings between the poles, and a ring round the eave (none across the front face, so the cathedral stays clear);
24 strings of fairy lights tented from the dome out over the plaza to r ≈ 25.

The flags follow plaza.js flag for flag (its catenaries, spacing and its design/colour sequence); the wires are the same
catenaries sampled at 20 segments, three-sided.

Texture set: KioscoPapel (1024 × 512, AlbedoA): the four cut designs (rows: the SAT rhombi, PEJEL, the star, the flower)
× the six fiesta colours (columns; the last two columns spare), 128 px cells: tissue paper with its cuts in alpha, a soft
crumple in the relief; the emissive map is the paper's own colour (the row emits white).
Modules: Flags (AR_KioscoPapel: two-sided, probe-lit, cut out), Trim (AR_KioscoTrim: the wires on the wire band, the
poles on the steel band), PoleLamps (AR_KioscoLamps, slot STEADY: the globes on the poles), Fairy (AR_KioscoSparkles,
NM_Glow: tetrahedra in warm, ámbar and rosa; Unity writes their channel, brilliance)."""

import math

import numpy as np

import _kiosco as kk
import nm_blender as nm

SEED = 6121
BUDGETS = {"Flags": 3000, "Trim": 6500, "PoleLamps": 1000, "Fairy": 5000}
CELL = 128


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
            eu, ev = 0.6 / 1024.0, 0.6 / 512.0
            corners = [kk.vadd(p, kk.vadd(kk.vscale(t, x), [0.0, y, 0.0])) for x, y in ((-w, 0.0), (w, 0.0), (w, -h), (-w, -h))]
            uvs = [(u0 + eu, v0 + ev), (u0 + du - eu, v0 + ev), (u0 + du - eu, v0 + dv - ev), (u0 + eu, v0 + dv - ev)]
            flags.face(corners, uvs, facing=kk.vnorm(kk.vcross(t, [0.0, 1.0, 0.0])))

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
    colours = [tuple(kk.lin(c)) for c in (L["palette"]["warm"], L["palette"]["ambar"], L["palette"]["rosa"])]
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
            fairy.slots = colours[(n + i) % 3]
            n += 1
            kk.tetra(fairy, pts[k], 0.04)
            lights += 1

    print(f"[KioscoPapel] {count[0]} flags, {lights} fairy lights")
    entries = [kk.export(ctx, flags, "Flags", BUDGETS["Flags"], lightmapped=False),
               kk.export(ctx, trim, "Trim", BUDGETS["Trim"]),
               kk.export(ctx, lamps, "PoleLamps", BUDGETS["PoleLamps"]),
               kk.export(ctx, fairy, "Fairy", BUDGETS["Fairy"], lightmapped=False)]
    kk.write_sidecar(ctx, entries, "KioscoPapel")


# ---------------------------------------------------------------- maps

def design_alpha(k):
    """plaza.js's papelAtlas cell k at 128 px (half the standalone's 256): the tissue with its scalloped hem, the row of
    holes along the fold, the frame and the design cut out."""
    s = CELL / 256.0
    cv = kk.Canvas(CELL, CELL, "#FFFFFF", alpha=0.0)
    cv.fill_rect(10 * s, 4 * s, 236 * s, 238 * s, "#FFFFFF")
    for i in range(6):
        cx, cy, r = (30 + i * 39) * s, 243 * s, 17 * s
        cv.cut(cv.poly(kk.arc_points(cx, cy, r, math.pi, 2.0 * math.pi, 24)))
    for i in range(10):
        cv.cut(cv.circle((24 + i * 23) * s, 26 * s, 4.5 * s))
    p = kk.Pen(cv, 128 * s, 132 * s, 86 * s, math.pi / 2.0, 0.055, cut=True)
    p.rounded(-1.18, -1.12, 1.18, 1.08, 0.1, 0.035)
    if k == 0:
        p.rhombus(0, 0, 0.92, 0.92)
        p.rhombus(0, 0, 0.58, 0.58)
        p.rhombus(0, 0, 0.22, 0.22)
        for u, v in ((-0.85, 0.82), (0.85, 0.82), (-0.85, -0.82), (0.85, -0.82)):
            p.rhombus(u, v, 0.14, 0.14)
    elif k == 1:
        p.rhombus(0, 0, 0.28, 0.28)
        p.line([(-0.28, 0), (-0.6, 0)])
        p.line([(0.28, 0), (0.6, 0)])
        p.rhombus(-0.82, 0, 0.22, 0.22)
        p.rhombus(0.82, 0, 0.22, 0.22)
        for su in (-1, 1):
            for sv in (-1, 1):
                p.spiral(su * 0.42, sv * 0.55, 0.3, 1.2, su * sv)
        p.rhombus(0, 0.75, 0.16, 0.2)
        p.rhombus(0, -0.75, 0.16, 0.2)
    elif k == 2:
        kk.star(p.sub(0, 0, 0.95))
        kk.star(p.sub(0, 0, 0.45))
        for a in range(8):
            t = a * kk.TAU / 8 + kk.TAU / 16
            p.dot(0.78 * math.cos(t), 0.78 * math.sin(t), 0.06)
    else:
        for a in range(8):
            t = a * kk.TAU / 8
            p.circle(0.5 * math.cos(t), 0.5 * math.sin(t), 0.3)
        p.circle(0, 0, 0.2)
        p.circle(0, 0, 0.95, 0.03)
    return cv.a


def papel_maps(ctx):
    w, h = 8 * CELL, 4 * CELL
    alpha = np.zeros((h, w))
    albedo = np.zeros((h, w, 3))
    emissive = np.zeros((h, w, 3))
    # Tissue: a soft crumple (smooth, beta 3) and a few creases along the folds of the stack it was cut from.
    crumple = kk.noise((h, w), SEED + 1, beta=3.0, low_cut=6.0)
    creases = kk.noise((h, w), SEED + 2, beta=3.4, low_cut=3.0, stretch=(1.0, 4.0))
    height = 0.35 * (crumple - 0.5) + 0.25 * np.abs(creases - 0.5)
    cells = [design_alpha(k) for k in range(4)]
    names = list(kk.PAPEL_COLOURS) + ["cal", "cal"]
    for d in range(4):
        for c, name in enumerate(names):
            u0, v0, du, dv = kk.papel_cell(d, c)
            i0, j0 = int(round(u0 * w)), int(round(v0 * h))
            sl = (slice(j0, j0 + CELL), slice(i0, i0 + CELL))
            colour = np.array(kk.palette(name)) if c < 6 else np.array(kk.lin("#F2ECE0"))
            alpha[sl] = cells[d] if c < 6 else 0.0
            albedo[sl] = colour * 0.6 * (0.9 + 0.2 * crumple[sl][..., None])
            emissive[sl] = colour * (0.85 + 0.3 * (crumple[sl][..., None] - 0.5))
    texel = 0.32 * 1000.0 / (236 * CELL / 256.0)   # mm per texel across a flag
    height_mm = height * alpha
    albedo, occlusion = kk.surface_detail(height_mm, (texel, texel), albedo, strength=0.4, wrap=False)
    roughness = np.full((h, w), 0.9) - 0.05 * crumple
    kk.save_set(ctx, "KioscoPapel", albedo, height_mm, occlusion, roughness, emissive=emissive, texel_mm=(texel, texel),
                wrap=False, alpha=alpha)
