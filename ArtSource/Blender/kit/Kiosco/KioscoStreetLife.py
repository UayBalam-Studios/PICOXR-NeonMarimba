"""Kiosco de Jovel's street life (PRD GM-35; the Kiosco feature, part 2), after the standalone's "lampposts", "benches",
"the café's tables and umbrellas", "the vendors' stalls" and the balloon seller's bunch: 32 green cast-iron lampposts on
the walks (24 with three sodium lanterns on the axes' walks at 13.5, 20 and 26 m, 8 with one on the diagonals), each with
an LED collar in the band of its sector of the plaza and a warm pool of light on the flagstones; 16 cast-iron benches
along the axes' walks; the café's eight tables, chairs and green umbrellas on the plinth's terrace and its pools of
light; five textile stalls along the plaza's right edge (striped awnings, brocade sashes, a warm LED strip under the awning's
edge (the Kiosco realism feature, part 3: no neon), a row of bulbs); and 24
balloons on their strings.

Paints nothing: it maps onto KioscoIron, KioscoLeds, KioscoTrim, KioscoBrocade, KioscoLattice and KioscoPaper through
_kiosco's bands, regions and slots.
Modules: Iron (AR_KioscoIron: the lampposts (since the visual-quality pass colonial faroles: turned posts at 8 segments,
shading round, scrolled arms with a curl, square lanterns with corner posts, a pyramid roof and a ball finial), benches,
the café's chairs and table stands), Lanterns (AR_KioscoLamps, slot LANTERN: each lantern's four panes on the window
band, its glazing bars and the light behind), Collars (AR_KioscoCollars, the LED strip band; Unity
writes each collar's band from its anchor), Pools (AR_KioscoHalo: the lamps' and the café's ground pools, Round, their
vertex colour the standalone's colour × strength), BenchLattice (AR_KioscoLattice, slot FENCE; probe-lit, two-sided),
Trim (AR_KioscoTrim: table tops and counters wood, umbrellas canvas (two-sided), stall frames steel, awnings (two-sided),
balloon strings wire), Textiles (AR_KioscoBrocade, slot PRESENCE: each sash two strips with the frieze running up them, facing the plaza),
StallNeon (AR_KioscoNeon, slot STALL: the LED strip band), Bulbs (AR_KioscoSparkles: soft round bulbs turned to the player, colour × strength / 2) and Balloons
(AR_KioscoPaper, the latex cells).
Anchors: Collars' anchors are the lampposts' bases, in plaza.js's order; its band for a lamp at (x, z) is
floor(((azimuth° + 30) mod 360) / 60), the azimuth clockwise from straight ahead."""

import math

import _kiosco as kk
import nm_blender as nm

SEED = 6114
BUDGETS = {"Iron": 17000, "Lanterns": 4000, "Collars": 600, "Pools": 200, "BenchLattice": 200, "Trim": 2500, "Textiles": 100,
           "StallNeon": 200, "Bulbs": 300, "Balloons": 2500}
PROBE_OR_GLOW = ("Pools", "BenchLattice", "Bulbs")
# The visual-quality pass: a colonial cast-iron farol's post: a stepped plinth, a moulded base with a torus, a swelling
# bell under the collar, a slim shaft with a ring halfway, a capital under the lantern.
LAMP_PROFILE = [(0.26, 0.0), (0.26, 0.1), (0.2, 0.15), (0.2, 0.24), (0.15, 0.36), (0.12, 0.62), (0.1, 0.95), (0.075, 1.15),
                (0.065, 3.36), (0.1, 3.46), (0.06, 3.6), (0.05, 3.7)]
POST_SEG = 8
SEG = 6
BALLOONS = ("latex_rosa", "latex_turquesa", "latex_ambar", "latex_hierro", "latex_violeta", "latex_cempasuchil")


class Smooth(kk.KPart):
    """A part whose low-sided turned shapes (6–8 segments) shade round: only edges sharper than 70° stay hard."""

    def finish(self, sharp_angle=math.radians(70.0)):
        return super().finish(sharp_angle)


def build(ctx):
    nm.reset_scene(SEED)
    L = kk.L_()
    PL = kk.PL()
    parts = {
        "Iron": Smooth("Iron"), "Lanterns": Smooth("Lanterns"), "Collars": Smooth("Collars"), "Pools": kk.KPart("Pools", glow=True),
        "BenchLattice": kk.KPart("BenchLattice", double=True), "Trim": Smooth("Trim"), "Textiles": kk.KPart("Textiles"),
        "StallNeon": kk.KPart("StallNeon"), "Bulbs": kk.KPart("Bulbs", glow=True), "Balloons": Smooth("Balloons"),
    }
    bases = lampposts(parts, L, PL)
    benches(parts, L, PL)
    cafe(parts, L, PL)
    stalls(parts, L, PL)
    balloons(parts, L)
    entries = []
    for name, part in parts.items():
        anchors = bases if name == "Collars" else ()
        entries.append(kk.export(ctx, part, name, BUDGETS[name], lightmapped=name not in PROBE_OR_GLOW, anchors=anchors))
    kk.write_sidecar(ctx, entries)


# ---------------------------------------------------------------- helpers

def pool(p, centre, half, colour, strength):
    """A soft pool of light on the ground (NM_Glow Round: UV 0..1 across the quad), its colour × strength."""
    p.slots = tuple(c * strength for c in kk.lin(colour))
    with p.frame(centre, kk.qx(-math.pi / 2)):
        p.face([[-half, -half, 0], [half, -half, 0], [half, half, 0], [-half, half, 0]], [(0, 1), (1, 1), (1, 0), (0, 0)])


def turned(p, centre, profile, seg):
    """A turned shape about the vertical through `centre` (plaza.js's push(c, qX(−π/2)).lathe(...))."""
    with p.frame(centre, kk.qx(-math.pi / 2)):
        p.lathe(profile, seg)


# ---------------------------------------------------------------- the street life

def lantern(parts, c, facing=0.0):
    """A colonial farol (the visual-quality pass; plaza.js's lanternAt was a round glass): a square iron lantern on its
    base, four glass panes tapering out to the top, each with its glazing bars and the light behind (the window band,
    slot LANTERN), iron corner posts and rings, a pyramid roof with a drip and a ball finial; turned `facing` about y."""
    iron, glass = parts["Iron"], parts["Lanterns"]
    q = kk.qy(facing + math.pi / 4)
    with iron.frame(c, q):
        with iron.frame(None, kk.qx(-math.pi / 2)):
            iron.lathe([(0.02, -0.14), (0.15, -0.03), (0.15, 0.0), (0.0, 0.0)], 4)                  # the base
            iron.lathe([(0.0, 0.4), (0.24, 0.4), (0.24, 0.43), (0.04, 0.56), (0.0, 0.57)], 4)      # the roof
            iron.lathe([(0.0, 0.56), (0.035, 0.61), (0.0, 0.67)], 4)                                # the finial
        for k in range(4):   # the corner posts, leaning out with the panes
            a = k * math.pi / 2
            iron.cyl([0.13 * math.cos(a), 0.0, 0.13 * math.sin(a)], [0.18 * math.cos(a), 0.4, 0.18 * math.sin(a)], 0.012, 0.012, 3)
    v0, v1, _, _ = kk.LEDS["window"]
    with glass.frame(c, q), glass.slot(kk.LAMP_LANTERN):
        for k in range(4):   # four panes, each one column of the window band's glazing
            a0, a1 = k * math.pi / 2, (k + 1) * math.pi / 2
            p0 = [0.13 * math.cos(a0), 0.0, 0.13 * math.sin(a0)]
            p1 = [0.13 * math.cos(a1), 0.0, 0.13 * math.sin(a1)]
            p2 = [0.18 * math.cos(a1), 0.4, 0.18 * math.sin(a1)]
            p3 = [0.18 * math.cos(a0), 0.4, 0.18 * math.sin(a0)]
            mid = (a0 + a1) / 2
            glass.face([p0, p1, p2, p3], [(0.0, v1), (0.5, v1), (0.5, v0), (0.0, v0)], facing=[math.cos(mid), 0.0, math.sin(mid)])


def lampposts(parts, L, PL):
    """plaza.js's lamps: the post, its collar (one band per 60° sector), three lanterns on scrolled arms on the axes'
    walks or one on the diagonals', a sodium pool beneath. Returns the posts' bases (the collars' anchors)."""
    Z = L["plaza"]
    spots = []
    for q in range(4):
        for d in (13.5, 20.0, 26.0):
            for s in (-1, 1):
                x, z = kk.to_world(q, [s * (Z["orthWalk"] - 0.4), d])
                spots.append((x, z, True))
    for q in range(4):
        for d, s in ((15.0, 1), (23.0, -1)):
            az = (q * 90 + 45) * kk.DEG
            a, b = kk.dir_az(az), kk.dir_az(az + math.pi / 2)
            u = s * (Z["diagWalk"] - 0.3)
            spots.append((d * a[0] + u * b[0], d * a[1] + u * b[1], False))
    iron, collars, pools = parts["Iron"], parts["Collars"], parts["Pools"]
    strip_v0, strip_v1, _, _ = kk.LEDS["strip"]
    bases = []
    for x, z, triple in spots:
        b = [x, PL, z]
        bases.append(b)
        turned(iron, b, LAMP_PROFILE, POST_SEG)
        with collars.using(lambda u, v: (u * 2.0, strip_v0 + (strip_v1 - strip_v0) * min(1.0, max(0.0, v)))):
            turned(collars, kk.vadd(b, [0, 0.96, 0]), [(0.135, 0.0), (0.135, 0.07)], 8)
        if triple:
            for s in (-1, 1):
                a = math.atan2(-x, -z) + (0.0 if s > 0 else math.pi) + math.pi / 2
                d = [math.sin(a), 0.0, math.cos(a)]
                # a scrolled arm: rising out from the capital, levelling under the lantern, a curl tucked beneath
                arm = [kk.vadd(b, [d[0] * f, 3.44 + 0.34 * math.sin(math.pi * min(1.0, f / 0.62) * 0.55), d[2] * f])
                       for f in (0.0, 0.18, 0.38, 0.54, 0.64)]
                iron.tube(arm, 0.02, 4)
                curl = [kk.vadd(b, [d[0] * (0.22 + 0.09 * math.cos(t2)), 3.44 + 0.09 * math.sin(t2), d[2] * (0.22 + 0.09 * math.cos(t2))])
                        for t2 in (math.pi * (0.5 + 0.3 * i) for i in range(6))]
                iron.tube(curl, 0.013, 3)
                lantern(parts, kk.vadd(b, [d[0] * 0.64, 3.78, d[2] * 0.64]), a)
        lantern(parts, kk.vadd(b, [0, 3.86, 0]), math.atan2(-x, -z))
        pool(pools, [x, PL + 0.025, z], 5.0, L["palette"]["sodium"], 0.34)
    return bases


def benches(parts, L, PL):
    """plaza.js's benches: two cast-iron ends, four slats, the PEJEL lattice in the back, facing the walk."""
    Z = L["plaza"]
    iron, panel = parts["Iron"], parts["BenchLattice"]
    for q in range(4):
        for d in (16.8, 23.0):
            for s in (-1, 1):
                x, z = kk.to_world(q, [s * (Z["orthWalk"] - 0.55), d])
                ax, az2 = kk.to_world(q, [0.0, d])
                frame = ([x, PL, z], kk.qy(kk.yaw_to(ax - x, az2 - z)))
                with iron.frame(*frame), panel.frame(*frame):
                    for ex in (-0.85, 0.85):
                        iron.box(ex - 0.03, 0, -0.25, ex + 0.03, 0.44, 0.22, skip=("-y",))
                        iron.box(ex - 0.03, 0.44, -0.3, ex + 0.03, 0.92, -0.24)
                    for i in range(4):
                        iron.box(-0.88, 0.42, -0.24 + i * 0.12, 0.88, 0.45, -0.16 + i * 0.12)
                    with panel.slot(kk.LATTICE_FENCE):
                        panel.quad_out([[-0.84, 0.5, -0.27], [0.84, 0.5, -0.27], [0.84, 0.9, -0.27], [-0.84, 0.9, -0.27]],
                                       [(0, 1), (3.6, 1), (3.6, 0), (0, 0)], [0, 0, 1])


def cafe(parts, L, PL):
    """plaza.js's café terrace on the plinth: on the four diagonal faces two tables each (a stand, a wood top, two
    chairs, an umbrella), a warm pool under them, and eight warm pools round the plinth's foot."""
    K = L["kiosk"]
    p_top = PL + K["plinthH"]
    iron, trim, pools = parts["Iron"], parts["Trim"], parts["Pools"]
    for k in range(1, 8, 2):
        az = kk.f_az(k)
        for off in (-1.35, 1.35):
            c = kk.vadd(kk.at_az(az, 6.05, p_top), kk.rot_y([off, 0, 0], math.pi - az))
            iron.cyl(c, kk.vadd(c, [0, 0.74, 0]), 0.03, 0.03, 8)
            with trim.band("wood", kk.TRIM):
                trim.cyl(kk.vadd(c, [0, 0.72, 0]), kk.vadd(c, [0, 0.76, 0]), 0.38, 0.38, 12, caps=True)
            for s in (-1, 1):
                ch = kk.vadd(c, kk.rot_y([s * 0.62, 0, 0], az))
                iron.box(ch[0] - 0.2, ch[1], ch[2] - 0.2, ch[0] + 0.2, ch[1] + 0.46, ch[2] + 0.2, skip=("-y",))
            iron.cyl(kk.vadd(c, [0, 0.76, 0]), kk.vadd(c, [0, 2.35, 0]), 0.02, 0.02, SEG)
            trim.double = True   # the canvas is seen from the bandstand above and the plaza below
            with trim.band("canvas", kk.TRIM):
                turned(trim, kk.vadd(c, [0, 2.2, 0]), [(0.02, 0.2), (0.6, 0.02), (1.15, -0.2)], 12)
            trim.double = False
        pool(pools, kk.at_az(az, 6.0, p_top + 0.02), 3.0, "#FFB060", 0.22)
    for k in range(8):
        pool(pools, kk.at_az(kk.f_az(k), 10.5, PL + 0.02), 4.0, "#FFB060", 0.22)


def stalls(parts, L, PL):
    """plaza.js's stalls along the plaza's right edge, facing the kiosk: four posts and a back bar (steel), a counter
    (wood), a striped awning, four brocade sashes, a neon edge to the awning and thirteen bulbs under it."""
    trim, cloth, neon, bulbs = parts["Trim"], parts["Textiles"], parts["StallNeon"], parts["Bulbs"]
    x = L["stalls"]["x"]
    w, d = 2.1, 1.4
    frieze_len = 0.4 * 190.0 / 54.0   # a 0.4 m-wide strip of the frieze: one tile this long
    for z in L["stalls"]["z"]:
        frame = ([x, PL, z], kk.qy(-math.pi / 2))
        with trim.frame(*frame), cloth.frame(*frame), neon.frame(*frame), bulbs.frame(*frame):
            with trim.band("steel", kk.TRIM):
                for sx in (-1, 1):
                    for sz in (-1, 1):
                        trim.cyl([sx * w, 0, sz * d], [sx * w, 2.25 if sz > 0 else 2.6, sz * d], 0.03, 0.03, 6, caps=True)
                trim.cyl([-w, 2.0, -d], [w, 2.0, -d], 0.025, 0.025, 6, caps=True)
            kk.band_box(trim, -w + 0.1, 0, 0.6, w - 0.1, 0.9, d - 0.05, kk.TRIM, "wood")
            av0, av1, atile, _ = kk.TRIM["awning"]
            span = (2 * w + 0.3) / atile
            trim.double = True
            trim.quad_out([[-w - 0.15, 2.25, d + 0.3], [w + 0.15, 2.25, d + 0.3], [w + 0.15, 2.65, -d - 0.1], [-w - 0.15, 2.65, -d - 0.1]],
                          [(0, av1), (span, av1), (span, av0), (0, av0)], [0, 1, 0.3])
            trim.double = False
            with cloth.slot(kk.BROCADE_PRESENCE), cloth.using(kk.frieze_uv()):
                for k in range(4):
                    cx = -w + 0.55 + k * 1.0
                    for s0 in (-0.4, 0.0):   # two strips per sash, the frieze running up each
                        xa, xb = cx + s0, cx + s0 + 0.4
                        cloth.quad_out([[xa, 0.35, -d + 0.05], [xb, 0.35, -d + 0.05], [xb, 1.95, -d + 0.05], [xa, 1.95, -d + 0.05]],
                                       [(0.0, 1.0), (0.0, 0.0), (1.6 / frieze_len, 0.0), (1.6 / frieze_len, 1.0)], [0, 0, 1])
            with neon.slot(kk.NEON_STALL):
                kk.band_box(neon, -w - 0.15, 2.23, d + 0.29, w + 0.15, 2.25, d + 0.31, kk.LEDS, "strip")
            for k in range(13):   # painted glass bulbs in the papel picado's colours (the visual-quality pass)
                bulbs.slots = tuple(c * 1.4 / 2.0 for c in kk.palette(kk.PAPEL_COLOURS[k % len(kk.PAPEL_COLOURS)]))
                kk.bulb(bulbs, [kk.lerp(-w, w, k / 12), 2.12 - 0.08 * math.sin(math.pi * (k % 3) / 3), d + 0.32], 0.08)


def balloons(parts, L):
    """plaza.js's balloon seller's bunch: a pole, 24 strings and balloons (seed 77), each in its latex colour."""
    trim, balls = parts["Trim"], parts["Balloons"]
    b0 = L["balloons"]["at"]
    br = kk.rng(77)
    top = kk.vadd(b0, [0, 1.6, 0])
    with trim.band("wire", kk.TRIM):
        trim.cyl(b0, top, 0.025, 0.025, 6, caps=True)
    for k in range(24):
        a, rad, h = br() * kk.TAU, 0.2 + 0.9 * br(), 2.6 + 2.3 * br()
        c = kk.vadd(b0, [math.cos(a) * rad, h, math.sin(a) * rad])
        with trim.band("wire", kk.TRIM):
            trim.cyl(top, c, 0.003, 0.003, 3)
        with balls.using(kk.paper_uv(BALLOONS[k % len(BALLOONS)])), balls.frame(c, None, [1.0, 1.18, 1.0]):
            balls.sphere([0, 0, 0], 0.26, 8, 6)
