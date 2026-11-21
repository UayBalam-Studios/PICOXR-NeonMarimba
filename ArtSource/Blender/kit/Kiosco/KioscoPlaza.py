"""Kiosco de Jovel's plaza (PRD GM-35; the Kiosco feature, part 2), after the standalone's "the plaza" and "planters":
wet flagstones to ±30 m, a red curb with a warm LED strip set in the paving inside it (the Kiosco realism feature, part
3: no neon), the cobbled street ring to 38 m and the sidewalk beyond; and the eight planters between the walks (the ring
walk at 11 m, the axes' walks 7 m wide, the diagonals' 4.5 m), each with its plaster curb, a warm LED strip along its
lip, dark soil, a low iron fence with the lattice, shrubs, and nochebuenas or
agapanthus, seeded as the standalone seeds them (rng 2024), so they stand where they stood there.

Texture sets: KioscoFlagstone (the standalone's paving: ashlar flagstones 0.55–1.3 m in five rows per 4 m, tinted,
chamfered, scuffed by feet, wet: puddles filling the joints and low slabs, glossy and dark; 1024²), KioscoCobble (granite
setts 0.16–0.3 m in ten rows per 2 m, worn proud; 512²), KioscoSoil (dark planter soil with leaf litter and clods, 3 m per
repeat, 256²).
Modules: Paving (AR_KioscoFlagstone, planar lightmap), Street (AR_KioscoCobble, planar), CurbFaces (AR_KioscoRed), Neon
(AR_KioscoNeon, slot CURB: the plaza's in-ground LED strip and the planters' lip strips, on the LED strip band), Curbs (AR_KioscoPlaster), Soil (AR_KioscoSoil),
Fences (AR_KioscoIron), FenceLattice (AR_KioscoLattice, slot FENCE; probe-lit, two-sided), Shrubs (AR_KioscoFoliage:
shrub cards two-sided, nochebuena cards facing up; probe-lit) and Flowers (AR_KioscoPaper: agapanthus heads, six of the
standalone's ten florets each as tetrahedra, on stems)."""

import math

import numpy as np

import _kiosco as kk
import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 6112
BUDGETS = {"Paving": 300, "Street": 100, "CurbFaces": 300, "Neon": 600, "Curbs": 600, "Soil": 400, "Fences": 3500,
           "FenceLattice": 600, "Shrubs": 11000, "Flowers": 6000}
PROBE = ("FenceLattice", "Shrubs")
PLANAR = ("Paving", "Street")
FLAG_MAP = 1024
COBBLE_MAP = 512
SOIL_MAP = 256


def build(ctx):
    nm.reset_scene(SEED)
    flagstone_maps(ctx)
    cobble_maps(ctx)
    soil_maps(ctx)
    L = kk.L_()
    Z = L["plaza"]
    PL = kk.PL()
    parts = {name: kk.KPart(name, double=name in ("FenceLattice",)) for name in BUDGETS}
    parts["Curbs"].tile = 2.0
    ground(parts, Z, PL)
    planters(parts, Z, PL)
    entries = [kk.export(ctx, part, name, BUDGETS[name], lightmapped=name not in PROBE, planar=name in PLANAR)
               for name, part in parts.items()]
    kk.write_sidecar(ctx, entries)


# ---------------------------------------------------------------- geometry

UP = [0.0, 1.0, 0.0]


def neon_uvs(length):
    """The LED strip band across a flat strip `length` m long: outer edge v0, inner edge v1 (the diffuser's bright middle)."""
    v0, v1, tile, _ = kk.LEDS["strip"]
    return [(0, v0), (length / tile, v0), (length / tile, v1), (0, v1)]


def ground(parts, Z, PL):
    """plaza.js's ground: the paving, the cobbled ring, the sidewalk ring, the curb's faces and neon (and the sidewalk's
    curb at the street's outer edge, which the standalone left open)."""
    h = Z["half"]
    pav = parts["Paving"]
    pav.quad_out([[-h, PL, -h], [h, PL, -h], [h, PL, h], [-h, PL, h]], [(-h / 4, -h / 4), (h / 4, -h / 4), (h / 4, h / 4), (-h / 4, h / 4)], UP)

    def ring(p, r0, r1, y, tile):
        for q in range(4):
            a = q * math.pi / 2
            pts = [[x * math.cos(a) - z * math.sin(a), y, x * math.sin(a) + z * math.cos(a)]
                   for x, z in ((-r1, -r1), (r1, -r1), (r0, -r0), (-r0, -r0))]
            p.quad_out(pts, [(q2[0] / tile, q2[2] / tile) for q2 in pts], UP)

    ring(parts["Street"], h, Z["street"], PL - 0.15, 2.0)
    ring(pav, Z["street"], Z["front"] + 12, PL - 0.02, 4.0)
    faces, neon = parts["CurbFaces"], parts["Neon"]
    for size, y0, y1, glow in ((h, PL - 0.15, PL + 0.02, True), (Z["street"], PL - 0.15, PL - 0.02, False)):
        sq = [(-size, -size), (size, -size), (size, size), (-size, size)]
        for k in range(4):
            (x0, z0), (x1, z1) = sq[k], sq[(k + 1) % 4]
            out = kk.vnorm([(x0 + x1) / 2, 0.0, (z0 + z1) / 2])
            if not glow:
                out = kk.vscale(out, -1.0)   # the sidewalk's curb faces the street, inward
            length = math.hypot(x1 - x0, z1 - z0)
            faces.quad_out([[x0, y0, z0], [x1, y0, z1], [x1, y1, z1], [x0, y1, z0]],
                           [(0, y0 / 2), (length / 2, y0 / 2), (length / 2, y1 / 2), (0, y1 / 2)], out)
            if glow:   # the LED strip set in the paving 0.3 m inside the curb, 5 cm wide
                a, b = kk.vscale(out, -0.3), kk.vscale(out, -0.35)
                with neon.slot(kk.NEON_CURB):
                    neon.quad_out([[x0 + a[0], PL + 0.004, z0 + a[2]], [x1 + a[0], PL + 0.004, z1 + a[2]],
                                   [x1 + b[0], PL + 0.004, z1 + b[2]], [x0 + b[0], PL + 0.004, z0 + b[2]]], neon_uvs(length), UP)


def planter_local(Z):
    """plaza.js's planterLocal: one planter's outline in its quadrant's (u across, w out) frame."""
    du = Z["diagWalk"] * math.sqrt(2.0)
    r, a, P = Z["ringWalk"], Z["orthWalk"], Z["perimeter"]
    A = [a, math.sqrt(r * r - a * a)]
    B = [a, P]
    C = [P - du, P]
    u_d = (-du + math.sqrt(2 * r * r - du * du)) / 2
    D = [u_d, u_d + du]
    t_a, t_d = math.atan2(A[1], A[0]), math.atan2(D[1], D[0])
    out = [A, B, C, D]
    for i in range(1, 6):
        t = kk.lerp(t_d, t_a, i / 6)
        out.append([r * math.cos(t), r * math.sin(t)])
    return out


def planter_polys(Z):
    """The eight planters (q 0..3, then mirrored), as plaza.js lists them: [(q, mirrored, world xz polygon)]."""
    out = []
    for q in range(4):
        for mir in (False, True):
            loc = planter_local(Z)
            if mir:
                loc = [[w, u] for u, w in loc][::-1]
            out.append((q, mir, [kk.to_world(q, p) for p in loc]))
    return out


def planters(parts, Z, PL):
    """plaza.js's planters, in its order and with its rng (2024): soil, curb, neon, fence and lattice per edge, then 14
    shrubs of 22 cards each, and nochebuenas (6 cards) or agapanthus (5 stalks)."""
    bed_y = PL + Z["bedH"]
    rr = kk.rng(2024)
    soil, curbs, neon, fence, panel = (parts[n] for n in ("Soil", "Curbs", "Neon", "Fences", "FenceLattice"))
    shrubs, flowers = parts["Shrubs"], parts["Flowers"]
    for _, _, poly in planter_polys(Z):
        n = len(poly)
        cx = sum(p[0] for p in poly) / n
        cz = sum(p[1] for p in poly) / n
        soil.fan([[x, bed_y, z] for x, z in poly], UP, lambda q: (q[0] / 3, q[2] / 3))

        def inset_by(d):
            out = []
            for x, z in poly:
                dist = math.hypot(cx - x, cz - z)
                out.append([x + (cx - x) / dist * d, z + (cz - z) / dist * d])
            return out
        inset, inset2, lip = inset_by(0.16), inset_by(0.3), inset_by(0.05)
        for k in range(n):
            (x0, z0), (x1, z1) = poly[k], poly[(k + 1) % n]
            out = kk.vnorm([z1 - z0, 0.0, -(x1 - x0)])
            if kk.vdot(out, [x0 - cx, 0.0, z0 - cz]) < 0:
                out = kk.vscale(out, -1.0)
            length = math.hypot(x1 - x0, z1 - z0)
            curbs.quad_out([[x0, PL, z0], [x1, PL, z1], [x1, bed_y, z1], [x0, bed_y, z0]],
                           [(0, PL / 2), (length / 2, PL / 2), (length / 2, bed_y / 2), (0, bed_y / 2)], out)
            (ix0, iz0), (ix1, iz1) = inset[k], inset[(k + 1) % n]
            (lx0, lz0), (lx1, lz1) = lip[k], lip[(k + 1) % n]
            mx0, mz0 = kk.lerp(lx0, ix0, 0.36), kk.lerp(lz0, iz0, 0.36)
            mx1, mz1 = kk.lerp(lx1, ix1, 0.36), kk.lerp(lz1, iz1, 0.36)
            with neon.slot(kk.NEON_CURB):   # a 4 cm LED strip along the lip
                neon.quad_out([[lx0, bed_y + 0.004, lz0], [lx1, bed_y + 0.004, lz1], [mx1, bed_y + 0.004, mz1], [mx0, bed_y + 0.004, mz0]],
                              neon_uvs(length), UP)
            (fx0, fz0), (fx1, fz1) = inset2[k], inset2[(k + 1) % n]
            flen = math.hypot(fx1 - fx0, fz1 - fz0)
            reps = max(1, round(flen / 0.5))
            fence.cyl([fx0, bed_y + 0.48, fz0], [fx1, bed_y + 0.48, fz1], 0.018, 0.018, 6)
            fence.cyl([fx0, bed_y, fz0], [fx0, bed_y + 0.5, fz0], 0.025, 0.025, 6, caps=True)
            with panel.slot(kk.LATTICE_FENCE):
                panel.quad_out([[fx0, bed_y + 0.03, fz0], [fx1, bed_y + 0.03, fz1], [fx1, bed_y + 0.46, fz1], [fx0, bed_y + 0.46, fz0]],
                               [(0, 1), (reps, 1), (reps, 0), (0, 0)], out)
        xs, zs = [p[0] for p in poly], [p[1] for p in poly]
        for _ in range(14):
            p = None
            for _ in range(30):
                q2 = [kk.lerp(min(xs), max(xs), rr()), kk.lerp(min(zs), max(zs), rr())]
                if kk.in_poly(q2, inset2):
                    p = q2
                    break
            if p is None:
                continue
            sr, sh = 0.5 + 0.5 * rr(), 0.45 + 0.5 * rr()
            shrubs.double = True
            with shrubs.using(kk.foliage_uv("shrub")):
                for _ in range(22):
                    th, ph, rad = rr() * kk.TAU, rr() * math.pi / 2, math.sqrt(rr())
                    ctr = [p[0] + math.cos(th) * math.cos(ph) * sr * rad, bed_y + math.sin(ph) * sh * rad + 0.1,
                           p[1] + math.sin(th) * math.cos(ph) * sr * rad]
                    nrm = kk.vnorm([ctr[0] - p[0], ctr[1] - bed_y + 0.2, ctr[2] - p[1]])
                    shrubs.card(ctr, nrm, 0.42 + 0.2 * rr(), rr)
            kind, top = rr(), bed_y + sh + 0.1
            if kind < 0.42:
                shrubs.double = False   # nochebuenas are seen from above: one side, facing up
                with shrubs.using(kk.foliage_uv("poinsettia")):
                    for _ in range(6):
                        a, rd = rr() * kk.TAU, sr * 0.65 * math.sqrt(rr())
                        shrubs.card([p[0] + math.cos(a) * rd, top - 0.25 * rd / sr * sh + 0.04, p[1] + math.sin(a) * rd],
                                    kk.vnorm([math.cos(a) * 0.35, 1.0, math.sin(a) * 0.35]), 0.34, rr)
            elif kind < 0.64:
                for _ in range(5):
                    a, rd = rr() * kk.TAU, sr * 0.5 * rr()
                    b = [p[0] + math.cos(a) * rd, bed_y, p[1] + math.sin(a) * rd]
                    tip = kk.vadd(b, [0.06 * (rr() - 0.5), sh + 0.35 + 0.25 * rr(), 0.06 * (rr() - 0.5)])
                    with flowers.using(kk.paper_uv("leaf")):
                        flowers.cyl(b, tip, 0.009, 0.006, 4)
                    with flowers.using(kk.paper_uv("violeta")):
                        for j in range(10):
                            u, v2 = rr() * kk.TAU, rr() * math.pi / 2
                            if j < 6:   # six of the ten florets (the rng still draws all ten, so the rest stand where they did)
                                kk.tetra(flowers, kk.vadd(tip, [0.075 * math.cos(u) * math.cos(v2), 0.075 * math.sin(v2),
                                                             0.075 * math.sin(u) * math.cos(v2)]), 0.03)


# ---------------------------------------------------------------- maps

def flagstone_maps(ctx):
    """plaza.js's pavSet (stoneSet seed 51: 4 m, five rows of slabs 0.55–1.3 m) through _pakal.stone_set with the
    texture-quality options (worn arrises, scuffs from feet), then the rain: puddles in the low slabs and joints, dark and
    glossy, their water levelling the relief."""
    n = FLAG_MAP
    albedo, height, occlusion, roughness = pk.stone_set(n, 51, 4.0, 5, (0.42, 0.38, 0.33), 0.4, 0.2, 0.55, 0.5, 4.0,
                                                         min_len=0.55, max_len=1.3, joint=0.01, bevel=0.02,
                                                         weathering=0.35, scuffs=0.7)
    texel = 4000.0 / n
    pud = kk.noise((n, n), SEED + 1, beta=3.3, low_cut=2.0)
    low = selva.blur(height, 6.0)
    wet_level = selva.smoothstep(0.62, 0.78, pud) * selva.smoothstep(0.2, -0.4, (low - low.mean()) / (low.std() + 1e-6))
    puddle = np.clip(wet_level + 0.6 * selva.smoothstep(0.5, 0.7, pud) * selva.smoothstep(0.4, 0.0, height / (height.max() + 1e-6)),
                     0.0, 1.0)
    puddle = selva.blur(puddle, 1.5)
    water = height.mean() + 0.2 * height.std()
    height = height * (1.0 - puddle) + np.maximum(height, water) * puddle
    damp = 0.25 + 0.75 * selva.smoothstep(0.35, 0.65, pud)   # the whole plaza wet after the rain, wetter in places
    albedo = albedo * (1.0 - 0.2 * damp - 0.3 * puddle)[..., None]
    roughness = np.clip(roughness * (1.0 - 0.35 * damp) * (1.0 - puddle) + 0.04 * puddle, 0.03, 1.0)
    occlusion = occlusion * (1.0 - puddle) + puddle
    kk.save_set(ctx, "KioscoFlagstone", albedo, height, occlusion, roughness, texel_mm=(texel, texel))


def cobble_maps(ctx):
    """plaza.js's cobSet (stoneSet seed 61: 2 m, ten rows of setts 0.16–0.3 m), weathered: worn proud, dark joints."""
    n = COBBLE_MAP
    albedo, height, occlusion, roughness = pk.stone_set(n, 61, 2.0, 10, (0.17, 0.16, 0.15), 0.4, 0.2, 0.5, 0.4, 7.0,
                                                         min_len=0.16, max_len=0.3, joint=0.018, bevel=0.03, weathering=0.6)
    texel = 2000.0 / n
    damp = selva.smoothstep(0.4, 0.7, kk.noise((n, n), SEED + 2, beta=3.2, low_cut=2.0))
    albedo = albedo * (1.0 - 0.18 * damp)[..., None]
    roughness = np.clip(roughness * (1.0 - 0.3 * damp), 0.05, 1.0)
    kk.save_set(ctx, "KioscoCobble", albedo, height, occlusion, roughness, texel_mm=(texel, texel))


def soil_maps(ctx):
    """plaza.js's soil canvas (#1b2414 with 900 green and brown specks) as clods and leaf litter with relief."""
    n = SOIL_MAP
    texel = 3000.0 / n
    cv = kk.Canvas(n, n, "#1b2414")
    r = kk.rng(77)
    height = np.zeros((n, n))
    for _ in range(900):
        colour = "#22361a" if r() < 0.6 else "#2a2016"
        x, y = int(r() * n) % n, int(r() * n) % n
        cv.rgb[y:y + 3, x:x + 3] = kk.hex_srgb(colour)
        height[y:y + 3, x:x + 3] += 1.5
    f1, _, _ = selva.cells((n, n), (14, 14), np.random.default_rng(SEED + 3))
    clods = selva.smoothstep(0.55, 0.0, f1)
    height = selva.blur(height, 0.8) + 6.0 * clods + 2.0 * kk.noise((n, n), SEED + 4, beta=3.0, low_cut=3.0)
    albedo = cv.linear() * (0.85 + 0.3 * clods)[..., None]
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.7)
    roughness = np.full((n, n), 0.95)
    kk.save_set(ctx, "KioscoSoil", albedo, height, occlusion, roughness, texel_mm=(texel, texel))
