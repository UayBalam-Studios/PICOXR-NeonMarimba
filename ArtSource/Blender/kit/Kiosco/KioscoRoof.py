"""Kiosco de Jovel's umbrella roof, drum, onion dome and weathervane (PRD GM-35; the Kiosco feature, part 2; the
underside rebuilt in the Kiosco realism feature, part 2), after the standalone's: the roof rises concave from the eave
(r 5.75, y 3.62) to the drum (r 1.15, y 5.9); green standing-seam steel above; below, the bandstand's sky: painted
tongue-and-groove boards carried on sixteen iron I-beam rafters (on the hips and mid-face) and two rings of purlins, a
slim LED diffuser under every rafter, a moulded plaster rose round the lantern, and a concealed warm cove along the
eave washing up the boards and their stencilled borders. Over the bandstand the lantern: its glazed panes lit warm, a
gilt ring round them. Above the roof the octagonal
drum with round windows, the red onion dome (the "kiosco morisco") with eight glowing ribs, the gilt spire with its
balls, the fixed N S E O arms with their letters and the weathervane's arrow, which turns (part 3).

Texture sets (canvas rows, row 0 = v 0):
- KioscoRoof (2048², a zones set; the visual-quality pass): four 1024 quadrants, one per zone (quadrant k is zone k: the
  faces k and k + 4 share it). Albedo: the underside's boards of varnished cedar, each its own honey to amber, running
  from the eave to the drum at a constant 11 cm with V-grooved joints, the grain and a knot here and there, a row of
  nails at each purlin, damp stains near the eave; painted borders on a cream ground with gilt pinstripes along the hips,
  either side of the mid rafter and a wider frieze along the eave, each with a chain of PEJEL rhombi with hooks in muted
  oxblood and indigo; in each half-face a stencilled brocade star medallion ringed in gilt (the gilt metallic). Zones
  (1024²): the cove's wash, brightest at the eave and fading up the slope, a little spill from the lantern at the top,
  and the painted work a touch brighter, in that quadrant's channel.
- KioscoRoofSteel (512², 1.4 m a repeat): plaza.js's seams: green steel with a raised seam every 17.5 cm, weathered.
- KioscoDome (1024²): u 0–0.75 the dome's red glazed scales (u once round, v up the profile), the scales' faint glow in
  the emissive map; u 0.75–1, v 0–0.25 the oculus (plaza.js's oculus canvas: a radial glow, three rings and eight
  spokes), its glow in the emissive map.

Modules:
- Underside (AR_KioscoRoof): the eight faces, each mapped into quadrant k % 4 as plaza.js's roof.zones.
- Top (AR_KioscoRoofSteel): the roof's top and the eave's edge strip.
- Rafters (AR_KioscoIron): the hip and mid-face rafters as I-beams under the boards (kk.sweep), the purlins
  (plaza.js's beam), u in metres.
- Ribs (AR_KioscoFlow, slot RIBS): a slim LED diffuser under every rafter's bottom flange, u in metres from the marimba
  along the pulses' path (from colR + colH), the strip band's middle row all round.
- Rose (AR_KioscoPlaster): the moulded ceiling rose round the lantern, following the roof's slope up to the drum.
- Drum (AR_KioscoPlaster, 2 m a repeat), DrumTrim (AR_KioscoRed, 2 m a repeat).
- Dome (AR_KioscoDome): the onion dome's lathe.
- DomeRibs (AR_KioscoNeon, slot DOME): eight tubes up the dome's meridians on the corners' azimuths.
- Gilt (AR_KioscoTrim, gilt band): the lantern's ring, the drum's ring, the spire, its two balls, the fixed N S E O arms.
- Lamps (AR_KioscoLamps): the drum's round windows and the lantern's glazed panes over the bandstand (slot WINDOW, the
  window band, the panes radial); the N S E O letters (slot LANTERN,
  kk.letter_uv; two-sided, in the arms' planes as the standalone has them).
- VaneBody (AR_KioscoTrim, gilt band; not lightmapped): the vane's shaft, arrow and tail built round the origin, its pivot;
  anchor [0, vaneY, 0]."""

import math

import numpy as np

import _kiosco as kk
import _selva as selva
import nm_blender as nm

SEED = 6102
BUDGETS = {"Underside": 2000, "Top": 1400, "Rafters": 7000, "Ribs": 3500, "Rose": 1400, "Drum": 100, "DrumTrim": 300,
           "Dome": 1500, "DomeRibs": 1200, "Gilt": 2500, "Lamps": 400, "VaneBody": 200}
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
               kk.export(ctx, rose(K), "Rose", BUDGETS["Rose"]),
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

    @staticmethod
    def i_section(h, w, ft, wt):
        """An I-beam's section hanging below the boards: x from -h (its bottom flange) to 0 (against the boards), y across."""
        return [(-h, -w / 2), (-h + ft, -w / 2), (-h + ft, -wt / 2), (-ft, -wt / 2), (-ft, -w / 2), (0.0, -w / 2),
                (0.0, w / 2), (-ft, w / 2), (-ft, wt / 2), (-h + ft, wt / 2), (-h + ft, w / 2), (-h, w / 2)]

    def rafter_axis(self, k, s):
        """The horizontal across a rafter's vertical plane: sweep's up, so the section's x is the rafter's depth."""
        az = kk.v_az(k - 1) if s == 0.0 else kk.f_az(k)
        return [math.cos(az), 0.0, math.sin(az)]

    def rafters(self):
        part = kk.KPart("Rafters")
        for k in range(8):
            for s in (0.0, 0.5):
                pts, _ = self.rafter_path(k, s)
                h, w = (0.15, 0.09) if s == 0.0 else (0.11, 0.07)
                kk.sweep(part, pts, self.i_section(h, w, 0.012, 0.008), self.rafter_axis(k, s))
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
                    pts, _ = self.rafter_path(k, s)
                    h = 0.15 if s == 0.0 else 0.11
                    diffuser = [(-h - 0.012, -0.012), (-h - 0.002, -0.012), (-h - 0.002, 0.012), (-h - 0.012, 0.012)]
                    kk.sweep(part, pts, diffuser, self.rafter_axis(k, s), u0=K["colR"] + K["colH"])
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
    return p


def rose(K):
    """The plaster rose round the lantern: mouldings (beads, a cove, fillets, an ogee) a few centimetres under the boards,
    following the roof's slope from r 1.53 up to the drum; listed from the drum out, so it faces down and in, toward the
    bandstand."""
    roof = Roof(K)

    def under(r, depth):
        t = (K["roofR"] - r) / (K["roofR"] - K["drumR"])
        return (r, roof.y(t) - depth)

    profile = [under(1.13, 0.0), under(1.14, 0.05), under(1.17, 0.085), under(1.2, 0.07), under(1.23, 0.095), under(1.27, 0.11),
               under(1.31, 0.09), under(1.35, 0.1), under(1.39, 0.075), under(1.42, 0.085), under(1.46, 0.06), under(1.5, 0.045),
               under(1.53, 0.0)]
    p = kk.KPart("Rose")
    kk.lathe_at(p, [0.0, 0.0, 0.0], profile, 40, PLASTER_TILE)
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
        # The lantern over the bandstand, facing down: its glazed panes radial (four window repeats round), lit warm.
        with p.frame([0.0, K["drumY"][0] - 0.02, 0.0], kk.qx(math.pi / 2)):
            p.ring(0.1, K["drumR"] - 0.02, 32, uv=lambda x, y, outer, t: (t * 4.0, 1.0 - outer))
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
    """The underside's quadrants (the visual-quality pass: 2048², a texel about 5 mm): tongue-and-groove boards of
    varnished cedar at a constant 11 cm (so they converge in the quadrant's (s, t) space toward the drum), each its own
    honey to amber, the grain running up it with a knot here and there, V-grooved joints, a row of nails at each purlin,
    damp near the eave; painted borders on a cream ground with gilt pinstripes along the hips, either side of the mid
    rafter and a wider frieze along the eave, each carrying the PEJEL chain in oxblood and indigo; in each half-face a
    stencilled brocade star medallion ringed in gilt. The zones (1024²): a concealed warm cove along the eave washing up
    the boards (brightest at the eave, fading up the slope), a little spill from the lantern at the top, the painted work
    a touch brighter."""
    n, H = 2048, 1024
    eave, drum_c = 2 * 5.75 * math.sin(22.5 * kk.DEG), 2 * 1.15 * math.sin(22.5 * kk.DEG)
    slope = math.hypot(5.75 - 1.15, 5.9 - 3.62)
    texel = slope * 1000.0 / H          # mm a texel along t
    s = (np.arange(H) + 0.5) / H        # across a quadrant (u)
    t = (np.arange(H) + 0.5) / H        # eave (row 0) to the drum
    S, T = np.meshgrid(s, t)
    chord = eave + (drum_c - eave) * T
    x_m = (S - 0.5) * chord             # metres across the face from its axis
    board = x_m / 0.11
    idx = np.floor(board).astype(np.int64)
    frac = board - idx
    px_per_board = 0.11 / (chord / H)
    jd = np.minimum(frac, 1.0 - frac) * px_per_board
    groove = np.clip(1.0 - jd / 2.6, 0.0, 1.0)                    # the V-groove
    lip = np.clip(1.0 - np.abs(jd - 3.2) / 1.6, 0.0, 1.0)         # the board's chamfered edge catching the light
    rng = np.random.default_rng(SEED + 1)
    tone = selva.ids_random(idx + 64, rng, 256)
    tone2 = selva.ids_random(idx * 7 + 3 + 512, rng, 1024)
    # the grain: fine fibres up the board (each board shifted by its own offset), a few wavy figure lines, knots
    fib = kk.noise((H, H), SEED + 2, beta=1.8, low_cut=60.0, stretch=(1.0, 14.0))
    figure = kk.noise((H, H), SEED + 4, beta=2.6, low_cut=4.0, stretch=(1.0, 3.0))
    rings = 0.5 + 0.5 * np.sin((frac * 6.0 + figure * 9.0 + tone2 * 6.0) * math.pi)
    knots = np.zeros((H, H))
    kr = kk.rng(SEED + 5)
    for _ in range(26):
        ks, kt = kr(), 0.05 + 0.9 * kr()
        d = np.hypot((S - ks) * H / 5.0, (T - kt) * H / 9.0)
        knots = np.maximum(knots, np.clip(1.0 - d / 1.3, 0.0, 1.0))
    knot_rings = knots * (0.5 + 0.5 * np.cos(knots * 18.0))
    damp = selva.smoothstep(0.4, 0.0, T) * selva.smoothstep(0.5, 0.65, kk.noise((H, H), SEED + 3, beta=3.4, low_cut=2.0))
    nails = np.zeros((H, H))
    for tn in (0.04, 0.3, 0.62, 0.95):
        row = np.exp(-((T - tn) * H / 3.0) ** 2)
        for side in (0.3, 0.7):
            nails += row * np.exp(-(((frac - side) * px_per_board) / 2.0) ** 2)
    nails = np.clip(nails, 0.0, 1.0)
    honey, amber = lin_hex("#a8703c"), lin_hex("#7e4a24")
    wood = honey * (1.0 - tone[..., None]) + amber * tone[..., None]
    wood = wood * (0.86 + 0.16 * (fib[..., None] - 0.5) * 2.0) * (0.92 + 0.1 * rings[..., None]) * (1.0 - 0.45 * knot_rings[..., None])
    quad_albedo = wood * (1.0 - 0.45 * groove[..., None]) * (1.0 + 0.08 * lip[..., None]) * (1.0 - 0.2 * damp[..., None])
    quad_albedo = quad_albedo * (1.0 - 0.6 * nails[..., None])
    quad_height = -1.1 * groove + 0.2 * lip + 0.12 * (fib - 0.5) - 0.25 * knot_rings + 0.12 * nails
    quad_rough = np.clip(0.6 + 0.2 * groove + 0.08 * (fib - 0.5) + 0.15 * damp, 0.05, 1.0)   # an old satin varnish (the night sky's
    # reflection greys a glossier one)
    # the painted work: borders on a cream ground with gilt pinstripes, the PEJEL chains, the medallions
    ground = kk.Canvas(H, H, "#000000", alpha=0.0)
    gilt = kk.Canvas(H, H, "#000000", alpha=0.0)
    cv = kk.Canvas(H, H)
    ink = kk.Canvas(H, H)

    def band(x0, y0, x1, y1, width):
        dx, dy = x1 - x0, y1 - y0
        length = math.hypot(dx, dy)
        nx, ny = -dy / length * width / 2, dx / length * width / 2
        ground.fill_poly([(x0 + nx, y0 + ny), (x1 + nx, y1 + ny), (x1 - nx, y1 - ny), (x0 - nx, y0 - ny)], "#FFFFFF")
        for f in (0.92, 0.72):
            gilt.stroke([(x0 + nx * f, y0 + ny * f), (x1 + nx * f, y1 + ny * f)], 1.6 if f > 0.8 else 1.0, "#FFFFFF")
            gilt.stroke([(x0 - nx * f, y0 - ny * f), (x1 - nx * f, y1 - ny * f)], 1.6 if f > 0.8 else 1.0, "#FFFFFF")

    def chain(x0, y0, x1, y1, n_links, size):
        for i in range(n_links):
            f = (i + 0.5) / n_links
            cx, cy = x0 + (x1 - x0) * f, y0 + (y1 - y0) * f
            ang = math.atan2(y1 - y0, x1 - x0)
            pen = kk.Pen(cv, cx, cy, size, ang, 0.085)
            pen.rhombus(0, 0, 0.9, 0.55)
            pen.rhombus(0, 0, 0.35, 0.22)
            pen.spiral(-0.95, 0.45, 0.28, 1.0, 1)
            pen.spiral(0.95, -0.45, 0.28, 1.0, 1)
            ipen = kk.Pen(ink, cx, cy, size, ang, 0.085)
            ipen.dot(0, 0, 0.16)

    for x in (0.045, 0.955, 0.465, 0.535):
        band(x * H, 0.11 * H, x * H, 0.985 * H, 0.05 * H)
        chain(x * H, 0.13 * H, x * H, 0.965 * H, 30, 0.02 * H)
    band(0.0, 0.06 * H, H, 0.06 * H, 0.1 * H)
    chain(0.07 * H, 0.06 * H, 0.93 * H, 0.06 * H, 26, 0.024 * H)

    medallion = kk.Canvas(H, H, "#000000", alpha=0.0)
    med_ink = kk.Canvas(H, H, "#000000", alpha=0.0)
    for mx in (0.25, 0.75):
        cx, cy = mx * H, 0.42 * H
        rad = 0.11 * H
        ground.fill_circle(cx, cy, rad * 1.08, "#FFFFFF")
        gilt.stroke(kk.arc_points(cx, cy, rad * 1.03, 0, kk.TAU, 96), 2.0, "#FFFFFF", closed=True)
        gilt.stroke(kk.arc_points(cx, cy, rad * 0.93, 0, kk.TAU, 96), 1.1, "#FFFFFF", closed=True)
        star = []
        for k in range(16):   # the brocade's eight-pointed star
            a = k * kk.TAU / 16 - math.pi / 2
            rr = rad * (0.88 if k % 2 == 0 else 0.48)
            star.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
        medallion.fill_poly(star, "#FFFFFF")
        gilt.stroke(star, 1.3, "#FFFFFF", closed=True)
        inner = kk.Pen(med_ink, cx, cy, rad * 0.5, 0.0, 0.08)
        inner.rhombus(0, 0, 0.8, 0.8)
        inner.rhombus(0, 0, 0.42, 0.42)
        inner.dot(0, 0, 0.14)
        for k in range(8):
            a = k * kk.TAU / 8
            inner.dot(math.cos(a) * 1.3, math.sin(a) * 1.3, 0.09)
    g_cover = np.clip(ground.a, 0.0, 1.0)
    gilt_cover = np.clip(gilt.a, 0.0, 1.0)
    stencil = np.clip(cv.coverage() + ink.coverage(), 0.0, 1.0)
    star_cover = np.clip(medallion.a, 0.0, 1.0)
    star_ink = np.clip(med_ink.a, 0.0, 1.0)
    paint_wear = selva.smoothstep(0.6, 0.72, kk.noise((H, H), SEED + 6, beta=3.0, low_cut=8.0))
    cream = lin_hex("#e8dcc2") * (0.95 + 0.06 * (fib[..., None] - 0.5))
    quad_albedo = quad_albedo * (1.0 - g_cover[..., None]) + cream * g_cover[..., None] * (1.0 - 0.35 * groove[..., None])
    paint = np.where((np.floor(T * 30) % 2 == 0)[..., None], lin_hex("#6b2c22"), lin_hex("#2c3552"))
    quad_albedo = quad_albedo * (1.0 - 0.88 * stencil[..., None]) + 0.88 * stencil[..., None] * paint
    quad_albedo = quad_albedo * (1.0 - 0.9 * star_cover[..., None]) + 0.9 * star_cover[..., None] * lin_hex("#7a2a20")
    quad_albedo = quad_albedo * (1.0 - 0.9 * star_ink[..., None]) + 0.9 * star_ink[..., None] * lin_hex("#283a66")
    gold = lin_hex("#c9a24a")
    quad_albedo = quad_albedo * (1.0 - gilt_cover[..., None]) + gold * gilt_cover[..., None]
    quad_albedo = quad_albedo * (1.0 - 0.25 * paint_wear[..., None] * g_cover[..., None]) + wood * 0.25 * paint_wear[..., None] * g_cover[..., None]
    quad_height = quad_height + 0.06 * stencil + 0.05 * star_cover + 0.08 * gilt_cover
    quad_rough = quad_rough * (1.0 - g_cover) + 0.7 * g_cover
    quad_rough = quad_rough * (1.0 - gilt_cover) + 0.25 * gilt_cover
    metal = 0.85 * gilt_cover
    albedo = np.tile(quad_albedo, (2, 2, 1))
    height = np.tile(quad_height, (2, 2))
    # the zones: the cove's warm wash up the slope, the lantern's spill at the top, the painted work a touch brighter
    wash = 0.75 * (1.0 - T) ** 1.8 + 0.25 * np.exp(-((T - 1.0) / 0.08) ** 2)
    painted = np.clip(stencil + star_cover + gilt_cover, 0.0, 1.0)
    quad_zone = np.clip(wash * (1.0 - 0.6 * groove) * (1.0 - 0.4 * nails) * (1.0 - 0.35 * star_cover) + 0.08 * painted * wash, 0.0, 1.0)
    zh = H // 2
    small = quad_zone.reshape(zh, 2, zh, 2).mean(axis=(1, 3))
    zones = np.zeros((n // 2, n // 2, 4))
    for q in range(4):
        i0, j0 = (q % 2) * zh, (q >> 1) * zh
        zones[j0:j0 + zh, i0:i0 + zh, q] = small
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5)
    roughness = np.tile(quad_rough, (2, 2))
    kk.save_set(ctx, "KioscoRoof", albedo, height, occlusion, roughness, metallic=np.tile(metal, (2, 2)), texel_mm=(texel, texel),
                zones=zones)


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
