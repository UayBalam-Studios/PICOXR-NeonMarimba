"""Kiosco de Jovel's umbrella roof, drum, onion dome and weathervane (PRD GM-35; the Kiosco feature, part 2), after the
standalone's: the roof rises concave from the eave (r 5.75, y 3.62) to the drum (r 1.15, y 5.9); green standing-seam
steel above; below, the bandstand's sky: radiating boards carried on sixteen iron rafters (on the hips and mid-face) and
two rings of purlins, a strip of light under every rafter, and the brocade's four zones between them. Over the
bandstand the lantern: the dome glowing down through its oculus, a gilt ring round it. Above the roof the octagonal
drum with round windows, the red onion dome (the "kiosco morisco") with eight glowing ribs, the gilt spire with its
balls, the fixed N S E O arms with their letters and the weathervane's arrow, which turns (part 3).

Texture sets (canvas rows, row 0 = v 0):
- KioscoRoof (1024², a zones set): four 512 quadrants, one per zone (quadrant k is zone k: the faces k and k + 4 share
  it). Albedo: the underside's boards, cal (#e4d9c4) planks running from the eave to the drum at a constant 15 cm with
  dark joints, each plank its own tone, grain along it, damp stains near the eave. Zones: plaza.js roofZones' brocade
  (the face's edge lines along the ribs, PEJEL rhombi up its axis, spirals, a star at the lantern) in that quadrant's
  channel.
- KioscoRoofSteel (512², 1.4 m a repeat): plaza.js's seams: green steel with a raised seam every 17.5 cm, weathered.
- KioscoDome (1024²): u 0–0.75 the dome's red glazed scales (u once round, v up the profile), the scales' faint glow in
  the emissive map; u 0.75–1, v 0–0.25 the oculus (plaza.js's oculus canvas: a radial glow, three rings and eight
  spokes), its glow in the emissive map.

Modules:
- Underside (AR_KioscoRoof): the eight faces, each mapped into quadrant k % 4 as plaza.js's roof.zones.
- Top (AR_KioscoRoofSteel): the roof's top and the eave's edge strip.
- Rafters (AR_KioscoIron): the hip and mid-face rafters and the purlins (plaza.js's beam), u in metres.
- Ribs (AR_KioscoFlow, slot RIBS): a tube under every rafter, u in metres from the marimba along the pulses' path (from
  colR + colH), the strip band's middle row all round.
- Drum (AR_KioscoPlaster, 2 m a repeat), DrumTrim (AR_KioscoRed, 2 m a repeat).
- Dome (AR_KioscoDome): the onion dome's lathe and the oculus disc over the bandstand.
- DomeRibs (AR_KioscoNeon, slot DOME): eight tubes up the dome's meridians on the corners' azimuths.
- Gilt (AR_KioscoTrim, gilt band): the lantern's ring, the drum's ring, the spire, its two balls, the fixed N S E O arms.
- Lamps (AR_KioscoLamps): the drum's round windows (slot WINDOW, the window band); the N S E O letters (slot LANTERN,
  kk.letter_uv; two-sided, in the arms' planes as the standalone has them).
- VaneBody (AR_KioscoTrim, gilt band; not lightmapped): the vane's shaft, arrow and tail built round the origin, its pivot;
  anchor [0, vaneY, 0]."""

import math

import numpy as np

import _kiosco as kk
import _selva as selva
import nm_blender as nm

SEED = 6102
BUDGETS = {"Underside": 2000, "Top": 1400, "Rafters": 3000, "Ribs": 3500, "Drum": 100, "DrumTrim": 300, "Dome": 1500,
           "DomeRibs": 1200, "Gilt": 2500, "Lamps": 400, "VaneBody": 200}
PLASTER_TILE = 2.0      # KioscoPlaster's and KioscoRed's metres a repeat (KioscoBody paints them)


def build(ctx):
    nm.reset_scene(SEED)
    roof_maps(ctx)
    steel_maps(ctx)
    dome_maps(ctx)

    L = kk.L_()
    K = L["kiosk"]
    roof = Roof(K)
    entries = [kk.export(ctx, roof.underside(), "Underside", BUDGETS["Underside"]),
               kk.export(ctx, roof.top(), "Top", BUDGETS["Top"]),
               kk.export(ctx, roof.rafters(), "Rafters", BUDGETS["Rafters"]),
               kk.export(ctx, roof.ribs(), "Ribs", BUDGETS["Ribs"]),
               kk.export(ctx, drum(K), "Drum", BUDGETS["Drum"]),
               kk.export(ctx, drum_trim(K), "DrumTrim", BUDGETS["DrumTrim"]),
               kk.export(ctx, dome(K), "Dome", BUDGETS["Dome"]),
               kk.export(ctx, dome_ribs(K), "DomeRibs", BUDGETS["DomeRibs"]),
               kk.export(ctx, gilt(K), "Gilt", BUDGETS["Gilt"]),
               kk.export(ctx, lamps(K), "Lamps", BUDGETS["Lamps"]),
               kk.export(ctx, vane_body(K), "VaneBody", BUDGETS["VaneBody"], lightmapped=False, anchors=[[0.0, K["vaneY"], 0.0]])]
    kk.write_sidecar(ctx, entries, "KioscoRoof")


# ---------------------------------------------------------------- geometry


def dome_profile(K):
    return [(1.22, K["drumY"][1]), (1.4, K["drumY"][1] + 0.18), (1.56, 7.3), (1.57, 7.62), (1.4, 8.02), (1.0, 8.5), (0.55, 8.9),
            (0.24, 9.18), (0.1, 9.38), (0.05, K["domeTop"])]


class Roof:
    """plaza.js's roofR, roofY, roofP and roofN."""

    def __init__(self, K):
        self.K = K

    def r(self, t):
        return kk.lerp(self.K["roofR"], self.K["drumR"], t)

    def y(self, t):
        K = self.K
        return K["eaveY"] + (K["drumY"][0] - K["eaveY"]) * t ** K["roofCurve"]

    def p(self, k, s, t, drop=0.0):
        d0, d1 = kk.dir_az(kk.v_az(k - 1)), kk.dir_az(kk.v_az(k))
        r = self.r(t)
        return [r * kk.lerp(d0[0], d1[0], s), self.y(t) - drop, r * kk.lerp(d0[1], d1[1], s)]

    def n(self, k, s, t):
        e = 0.01
        return kk.vnorm(kk.vcross(kk.vsub(self.p(k, s + e, t), self.p(k, s - e, t)),
                                  kk.vsub(self.p(k, s, min(1.0, t + e)), self.p(k, s, max(0.0, t - e)))))

    def chord(self, t):
        return 2 * self.r(t) * math.sin(22.5 * kk.DEG)

    def underside(self):
        part = kk.KPart("Underside")
        for k in range(8):
            q = k % 4
            qx, qy = (q % 2) * 0.5, (q >> 1) * 0.5
            part.surface(6, 12, lambda s, t, k=k: (self.p(k, s, t), (qx + 0.004 + s * 0.492, qy + 0.004 + t * 0.492)))
        return part

    def top(self):
        part = kk.KPart("Top")
        for k in range(8):
            part.surface(6, 12, lambda s, t, k=k: (self.p(k, s, t), ((s - 0.5) * self.chord(t) / 1.4, t * 5 / 1.4)), flip=True)
            K = self.K
            A, B = kk.at_az(kk.v_az(k - 1), K["roofR"], 0.0), kk.at_az(kk.v_az(k), K["roofR"], 0.0)
            out = [math.sin(kk.f_az(k)), 0.0, -math.cos(kk.f_az(k))]
            w = math.hypot(B[0] - A[0], B[2] - A[2]) / 1.4
            part.quad_out([[A[0], K["eaveY"], A[2]], [B[0], K["eaveY"], B[2]], [B[0], K["eaveY"] + 0.1, B[2]],
                           [A[0], K["eaveY"] + 0.1, A[2]]], [(0, 0), (w, 0), (w, 0.07), (0, 0.07)], out)
        return part

    def rafter_path(self, k, s):
        ts = [i / 16 * 0.975 for i in range(17)]
        return [self.p(k, s, t) for t in ts], [self.n(k, s, t) for t in ts]

    def rafters(self):
        part = kk.KPart("Rafters")
        for k in range(8):
            for s in (0.0, 0.5):
                pts, ns = self.rafter_path(k, s)
                part.beam_path(pts, ns, 0.06 if s else 0.085, 0.11 if s else 0.15)
            for t in (0.3, 0.62):
                n = self.n(k, 0.5, t)
                part.beam_path([self.p(k, s, t) for s in (0.0, 0.5, 1.0)], [n, n, n], 0.05, 0.075)
        return part

    def ribs(self):
        s0, s1, _, _ = kk.LEDS["strip"]
        mid = 0.5 * (s0 + s1)
        part = kk.KPart("Ribs", uv=lambda u, v: (u, mid))
        K = self.K
        with part.slot(kk.FLOW_RIBS):
            for k in range(8):
                for s in (0.0, 0.5):
                    pts, ns = self.rafter_path(k, s)
                    d = 0.11 if s else 0.15
                    part.tube([kk.vadd(pt, kk.vscale(ns[i], d + 0.016)) for i, pt in enumerate(pts)], 0.02, 6,
                              u0=K["colR"] + K["colH"])
        return part


def drum(K):
    p = kk.KPart("Drum")
    hw, a = kk.half_w(K["drumR"]), kk.apo(K["drumR"])
    y0, y1 = K["drumY"]
    for k in range(8):
        az = kk.f_az(k)
        with p.frame(kk.at_az(az, a, 0.0), kk.out_q(az)):
            p.quad_out([[-hw, y0, 0], [hw, y0, 0], [hw, y1, 0], [-hw, y1, 0]],
                       [(-hw / PLASTER_TILE, y0 / PLASTER_TILE), (hw / PLASTER_TILE, y0 / PLASTER_TILE),
                        (hw / PLASTER_TILE, y1 / PLASTER_TILE), (-hw / PLASTER_TILE, y1 / PLASTER_TILE)], [0, 0, 1])
    return p


def drum_trim(K):
    p = kk.KPart("DrumTrim", tile=PLASTER_TILE)
    hw, a = kk.half_w(K["drumR"]), kk.apo(K["drumR"])
    y0, y1 = K["drumY"]
    for k in range(8):
        az = kk.f_az(k)
        with p.frame(kk.at_az(az, a, 0.0), kk.out_q(az)):
            p.box(-hw - 0.02, y1 - 0.1, -0.02, hw + 0.02, y1, 0.05)       # 6 m up, seen only from the plaza
            p.box(-hw - 0.02, y0, -0.02, hw + 0.02, y0 + 0.08, 0.05)
    return p


def dome(K):
    p = kk.KPart("Dome")
    with p.using(lambda u, v: (0.75 * u, v)), p.frame([0.0, 0.0, 0.0], kk.qx(-math.pi / 2)):
        p.lathe(dome_profile(K), 40)
    # The oculus over the bandstand, facing down (plaza.js's lantern disc), in the sheet's oculus corner.
    with p.using(lambda u, v: (0.75 + 0.25 * u, 0.25 * v)), p.frame([0.0, K["drumY"][0] - 0.02, 0.0], kk.qx(math.pi / 2)):
        p.ring(0.0, K["drumR"] - 0.02, 48)
    return p


def dome_ribs(K):
    n0, n1, _, _ = kk.LEDS["neon"]
    p = kk.KPart("DomeRibs", uv=lambda u, v: (u, 0.5 * (n0 + n1)))
    prof = dome_profile(K)[:-1]
    with p.slot(kk.NEON_DOME):
        for k in range(8):
            a = kk.v_az(k)
            p.tube([kk.at_az(a, r + 0.025, y) for r, y in prof], 0.028, 6)
    return p


def gilt(K):
    p = kk.KPart("Gilt")
    with p.band("gilt", kk.TRIM):
        p.tube(kk.closed_circle(K["drumR"] - 0.02, 40, K["drumY"][0] - 0.04), 0.045, 8)     # the lantern's ring
        p.tube(kk.closed_circle(1.25, 40, K["drumY"][1] + 0.03), 0.05, 8)                   # the drum's ring
        p.cyl([0.0, K["domeTop"] - 0.05, 0.0], [0.0, K["spireTop"], 0.0], 0.05, 0.018, 8, caps=True)
        p.sphere([0.0, 9.62, 0.0], 0.13, 14, 10)
        p.sphere([0.0, 10.55, 0.0], 0.085, 12, 8)
        arm_y = K["vaneY"] - 0.42
        p.cyl([-0.5, arm_y, 0.0], [0.5, arm_y, 0.0], 0.012, 0.012, 6, caps=True)
        p.cyl([0.0, arm_y, -0.5], [0.0, arm_y, 0.5], 0.012, 0.012, 6, caps=True)
    return p


def lamps(K):
    p = kk.KPart("Lamps")
    w0, w1, _, _ = kk.LEDS["window"]
    hw, a = kk.half_w(K["drumR"]), kk.apo(K["drumR"])
    mid = 0.5 * (K["drumY"][0] + K["drumY"][1])
    with p.slot(kk.LAMP_WINDOW), p.using(lambda u, v: (u, w0 + (w1 - w0) * v)):
        for k in range(8):
            az = kk.f_az(k)
            with p.frame(kk.at_az(az, a, 0.0), kk.out_q(az)), p.frame([0.0, mid, 0.012]):
                p.ring(0.0, 0.15, 16)
    arm_y = K["vaneY"] - 0.42
    p.double = True
    with p.slot(kk.LAMP_LANTERN):
        for k, (x, z) in enumerate(((0.0, -0.62), (0.0, 0.62), (0.62, 0.0), (-0.62, 0.0))):
            ph = math.atan2(x, z)
            with p.using(kk.letter_uv(k)), p.frame([x, arm_y, z], kk.qy(ph + math.pi / 2)):
                p.face([[-0.12, -0.12, 0], [0.12, -0.12, 0], [0.12, 0.12, 0], [-0.12, 0.12, 0]], [(0, 1), (1, 1), (1, 0), (0, 0)])
    p.double = False
    return p


def vane_body(K):
    """The arrow and its tail round the origin (the vane's pivot at y = vaneY)."""
    p = kk.KPart("VaneBody")
    with p.band("gilt", kk.TRIM):
        p.cyl([-0.62, 0.0, 0.0], [0.5, 0.0, 0.0], 0.012, 0.012, 6, caps=True)
        p.cyl([0.0, -0.3, 0.0], [0.0, 0.05, 0.0], 0.014, 0.014, 6, caps=True)   # the vane's own spindle over the spire
        p.double = True
        p.face([[0.5, -0.09, 0], [0.74, 0.0, 0], [0.5, 0.09, 0]], [(0, 0), (1, 0), (0, 1)])
        p.face([[-0.62, -0.02, 0], [-0.4, -0.02, 0], [-0.62, 0.26, 0]], [(0, 0), (1, 0), (0, 1)])
        p.double = False
    return p


# ---------------------------------------------------------------- maps


def lin_hex(colour):
    return np.array(kk.lin(colour))


def roof_maps(ctx):
    """The underside's quadrants: boards at a constant 15 cm (so they converge in the quadrant's (s, t) space toward the
    drum), and roofZones' brocade in each quadrant's zone channel."""
    n, H = 1024, 512
    eave, drum_c = 2 * 5.75 * math.sin(22.5 * kk.DEG), 2 * 1.15 * math.sin(22.5 * kk.DEG)
    slope = math.hypot(5.75 - 1.15, 5.9 - 3.62)
    texel = slope * 1000.0 / H          # mm a texel along t
    s = (np.arange(H) + 0.5) / H        # across a quadrant (u)
    t = (np.arange(H) + 0.5) / H        # eave (row 0) to the drum
    S, T = np.meshgrid(s, t)
    chord = eave + (drum_c - eave) * T
    x_m = (S - 0.5) * chord             # metres across the face from its axis
    board = x_m / 0.15
    idx = np.floor(board).astype(np.int64)
    frac = board - idx
    # the joints: about 1.2 cm wide (≥ 4 texels at the eave), softened
    px_per_board = 0.15 / (chord / H)
    jd = np.minimum(frac, 1.0 - frac) * px_per_board
    joint = np.clip(1.6 - jd, 0.0, 1.0) * 0.8
    rng = np.random.default_rng(SEED + 1)
    tone = selva.ids_random(idx + 64, rng, 256)
    grain = selva.blur(kk.noise((H, H), SEED + 2, beta=2.4, low_cut=6.0, stretch=(1.0, 6.0)), 0.8)
    damp = selva.smoothstep(0.45, 0.0, T) * selva.smoothstep(0.5, 0.65, kk.noise((H, H), SEED + 3, beta=3.4, low_cut=2.0))
    base = lin_hex("#e4d9c4")
    quad_albedo = base * (0.86 + 0.14 * tone + 0.08 * (grain - 0.5))[..., None]
    quad_albedo = quad_albedo * (1.0 - 0.55 * joint[..., None]) * (1.0 - 0.18 * damp[..., None])
    quad_height = -0.8 * joint + 0.08 * (grain - 0.5)
    albedo = np.tile(quad_albedo, (2, 2, 1))
    height = np.tile(quad_height, (2, 2))
    zones = np.zeros((n, n, 4))
    for q in range(4):
        cv = kk.Canvas(n, n)
        p = kk.Pen(cv, (q % 2) * H + H / 2, (q >> 1) * H + H / 2, H / 2 * 0.98, half=0.0085)
        for sgn in (-1, 1):
            p.line([(sgn * 0.86, 0.96), (sgn * 0.86, -0.96)])
        p.line([(-0.9, 0.86), (0.9, 0.86)])
        p.rhombus(0, 0.42, 0.6, 0.36)
        p.rhombus(0, 0.42, 0.4, 0.24)
        p.rhombus(0, 0.42, 0.14, 0.085)
        for sa in (-1, 1):
            for sb in (-1, 1):
                p.spiral(sa * 0.42, 0.42 + sb * 0.24, 0.13, 1.1, sa * sb)
        p.rhombus(0, -0.16, 0.34, 0.2)
        p.rhombus(0, -0.16, 0.14, 0.08)
        p.rhombus(0, -0.55, 0.2, 0.12)
        kk.star(p.sub(0, -0.84, 0.09))
        p.line([(0, 0.66), (0, 0.78)])
        p.line([(0, 0.18), (0, 0.04)])
        p.line([(0, -0.36), (0, -0.43)])
        zones[..., q] = cv.coverage()
    lines = zones.max(axis=2)
    # The brocade is painted onto the boards (cream lines a touch proud of them), so it reads unlit too.
    albedo = albedo * (1.0 - 0.3 * lines[..., None]) + 0.3 * lines[..., None] * np.array([0.85, 0.72, 0.4])
    height = height + 0.15 * selva.blur(lines, 0.8)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5)
    roughness = np.clip(0.82 + 0.1 * np.tile(joint, (2, 2)) - 0.15 * lines, 0.05, 1.0)
    kk.save_set(ctx, "KioscoRoof", albedo, height, occlusion, roughness, texel_mm=(texel, texel), zones=zones)


def steel_maps(ctx):
    """plaza.js's seams at 512² over 1.4 m: a raised standing seam every 17.5 cm, green paint chalky and streaked by rain
    running down the slope (along v), darker toward the eave."""
    n = 512
    texel = 1400.0 / n
    X = (np.arange(n) + 0.5) / n * 8.0
    frac = X - np.floor(X)
    seam = np.exp(-((frac - 0.06) / 0.025) ** 2)
    shadow = np.exp(-((frac - 0.12) / 0.03) ** 2)
    seam2 = np.tile(seam[None, :], (n, 1))
    rain = kk.noise((n, n), SEED + 11, beta=2.8, low_cut=3.0, stretch=(1.0, 8.0))
    chalk = kk.noise((n, n), SEED + 12, beta=3.4, low_cut=2.0)
    albedo = lin_hex("#25543c") * (0.9 + 0.2 * (chalk - 0.5))[..., None] * np.ones((n, n, 1))
    albedo = albedo * (1.0 + 0.35 * seam2[..., None]) * (1.0 - 0.35 * np.tile(shadow[None, :], (n, 1))[..., None])
    albedo = albedo * (1.0 - 0.18 * selva.smoothstep(0.5, 0.7, rain)[..., None])
    height = 8.0 * seam2 + 0.1 * (chalk - 0.5)
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.4)
    roughness = np.clip(0.5 + 0.12 * (chalk - 0.5) + 0.1 * rain, 0.05, 1.0)
    kk.save_set(ctx, "KioscoRoofSteel", albedo, height, occlusion, roughness, metallic=0.4, texel_mm=(texel, texel))


def dome_maps(ctx):
    """The dome's red glazed scales (64 round, 22 up the profile) in u 0–0.75 and the oculus (plaza.js's canvas) in the
    corner u 0.75–1, v 0–0.25."""
    n = 1024
    dw = int(0.75 * n)
    rows = n
    U = (np.arange(dw) + 0.5) / dw * 64.0
    V = (np.arange(rows) + 0.5) / rows * 22.0
    Uu, Vv = np.meshgrid(U, V)
    row = np.floor(Vv)
    shift = (row % 2) * 0.5
    uu = Uu + shift
    cell_u = uu - np.floor(uu) - 0.5
    cell_v = Vv - row
    # a fish scale: a round-bottomed tile; its lower rim proud, the next row overlapping its top
    d = np.hypot(cell_u * 1.0, (cell_v - 0.15) * 1.1)
    rim = selva.smoothstep(0.42, 0.5, d)
    glaze = 1.0 - rim
    rng = np.random.default_rng(SEED + 21)
    ids = (row.astype(np.int64) * 64 + np.floor(uu).astype(np.int64) % 64)
    tint = selva.ids_random(ids, rng, 64 * 23)
    red = lin_hex("#b8301c")
    albedo = np.zeros((n, n, 3))
    scale = red * (0.85 + 0.25 * tint)[..., None] * (1.0 - 0.45 * rim[..., None])
    albedo[:, :dw] = scale
    emissive = np.zeros((n, n))
    emissive[:, :dw] = 0.55 + 0.25 * glaze * (0.7 + 0.3 * tint)
    height = np.zeros((n, n))
    height[:, :dw] = 1.5 * (1.0 - cell_v) * glaze - 0.6 * rim
    roughness = np.full((n, n), 0.32)
    roughness[:, :dw] = 0.28 + 0.2 * rim
    metallic = np.full((n, n), 0.25)
    # the oculus corner
    ow = n - dw
    oh = int(0.25 * n)
    oc = kk.Canvas(ow, oh)
    k = kk.radial(ow, oh, ow / 2, oh / 2, 10 * ow / 512, ow / 2, [(0.0, 1.0), (0.5, 160 / 255.0), (1.0, 32 / 255.0)])
    oc.rgb = np.repeat(k[..., None], 3, axis=2)
    sc = ow / 512.0
    for rr in (90, 160, 230):
        oc.stroke(kk.arc_points(ow / 2, oh / 2, rr * sc, 0.0, kk.TAU, 64), 6 * sc, "#000000")
    for i in range(8):
        a = i * kk.TAU / 8 + kk.TAU / 16
        oc.stroke([(ow / 2 + 40 * sc * math.cos(a), oh / 2 + 40 * sc * math.sin(a)),
                   (ow / 2 + 256 * sc * math.cos(a), oh / 2 + 256 * sc * math.sin(a))], 6 * sc, "#000000")
    occ = oc.rgb[..., 0]
    emissive[:oh, dw:] = occ
    albedo[:oh, dw:] = np.array([0.05, 0.02, 0.02])
    roughness[:oh, dw:] = 0.3
    texel = 4.0
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.4)
    kk.save_set(ctx, "KioscoDome", albedo, height, occlusion, roughness, metallic=metallic, emissive=emissive,
                texel_mm=(texel, texel))
