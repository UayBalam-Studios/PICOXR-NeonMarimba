"""Kiosco de Jovel's castillo (PRD GM-35; the Kiosco feature, part 2), after the standalone's "the castillo": a cane
fireworks tower 18 m tall at (19, −4.3, 20) (Unity), through the bandstand's front-right face, facing the kiosk; four
legs tapering from 1.25 to 0.55 m half-width, a lashed ring every 1.2 m and braces on every other level; LEDs chasing up
its two front legs; five neon pinwheels (2.7 to 1.6 m across) on its front, and the crown on top that flies in the Surge
(part 3). The Kiosco realism feature (part 3) builds it as carrizo is lashed: each leg a bundle of three canes, a ring
every 1.2 m, crossed braces on every face of every level; the wheels and the crown cane pinwheels with paper firework
tubes, unlit at rest, their fire only in the Surge.

The tower's frame is the standalone's: plaza.js's toC() turns its local frame (+z toward the kiosk) by
WHEEL_YAW = atan2(−19, 20) = −0.7598 rad (−43.53°) about +y in the standalone's frame. In Unity's frame that rotation
is +43.53° about +y.

Paints nothing (the cane on KioscoTrim's cane band, the chase on KioscoLeds' strip band).
Modules:
- Cane (AR_KioscoTrim): the legs (bundles of three canes), rings and crossed braces, and the wheels' hubs (they don't
  need to turn).
- WheelCane1 … WheelCane5, CrownCane (AR_KioscoTrim, probe-lit on the wheels' and the crown's pivots): the pinwheels
  themselves, in cane (a rim, ten spokes; the crown's ring, struts and post) with ten paper firework tubes on each
  wheel's rim (the wood band), built and anchored as their wheels and crown; what shows at rest.
- Chase (AR_KioscoFlow, slot CHASE, onset): the LEDs up the front legs; UV0.x is metres from the marimba along the path
  (u0 = the castillo's distance, 27.6 m), as the columns' and the ribs' strips (AR_KioscoFlow's pulses run in metres),
  and v the strip band's middle row.
- Wheel1 … Wheel5 (AR_KioscoWheels, NM_Glow): each built around its own origin in its own plane (the standalone's XY
  plane, its front toward the standalone's +Z, which is Unity's −Z), in its colour (rosa, cempasúchil, hierro,
  turquesa, ámbar) × 0.35 in the vertex colour (the fire: dark at rest, KioscoConfig.WheelRestGlow); its anchor is its centre in the world. Unity places each on a pivot at
  its anchor turned +43.53° about y (its front, local −Z, then faces the kiosk) and spins it about its local Z in part 3.
- Crown (AR_KioscoWheels, NM_Glow): around its own origin (not turned), ámbar × 0.5; anchor = its place on top.
- Sparks (AR_KioscoSparks, NM_Glow, the feature's part 3): the five wheels' sparks in one mesh in world space (they
  don't turn with the wheels; one transparent draw, not five): plaza.js's 90 per wheel from rng(70 + k), as tetrahedra,
  round each wheel's rim in its plane, in its colour. They fall in the Surge: every corner of a spark carries UV0 = (its
  phase, its speed) and stands its phase × the drift's height (DRIFT_HEIGHT, KioscoConfig.SparksDrift.y) *below* its
  rest point, as NM_Glow's falling drift (a negative speed) expects, so the mesh fills the space they fall through.
- Burst (AR_KioscoBurst, NM_Glow, part 3): the crown's burst, 160 points on a unit sphere (rng(99)) round its own
  origin; Unity scales it as it bursts. Anchor = 22 m over the crown, where the crown flies to."""

import math

import _kiosco as kk
import nm_blender as nm

SEED = 6123
BUDGETS = {"Cane": 3500, "Chase": 300, "Wheel": 900, "WheelCane": 700, "Crown": 800, "CrownCane": 500, "Sparks": 2000, "Burst": 700}
DRIFT_HEIGHT = 6.5   # the sparks fall this far (KioscoConfig.SparksDrift.y)
CROWN_FLIGHT = 22.0  # the crown rises this far in the Surge (KioscoConfig.CrownRise)
WHEEL_COLOURS = ("rosa", "cempasuchil", "hierro", "turquesa", "ambar")


def build(ctx):
    nm.reset_scene(SEED)
    L = kk.L_()
    CS = L["castillo"]
    base = CS["at"]
    yaw = kk.yaw_to(-base[0], -base[2])
    height = CS["height"]

    def half_at(y):
        return kk.lerp(1.25, 0.55, y / height)

    def to_c(p):
        return kk.vadd(base, kk.rot_y(p, yaw))

    cane = kk.KPart("Cane")
    s0, s1, _, _ = kk.LEDS["strip"]
    chase = kk.KPart("Chase", uv=lambda u, v: (u, 0.5 * (s0 + s1)))
    with chase.slot(kk.FLOW_CHASE), cane.band("cane", kk.TRIM):
        for sx in (-1, 1):
            for sz in (-1, 1):
                pts = [to_c([sx * half_at(t * height), t * height, sz * half_at(t * height)]) for t in (0.0, 0.5, 1.0)]
                for bx, bz in ((0.035, 0.0), (-0.02, 0.03), (-0.02, -0.03)):   # a bundle of three canes
                    cane.tube([kk.vadd(p, kk.rot_y([bx, 0.0, bz], yaw)) for p in pts], 0.028, 5)
                if sz > 0:
                    chase.tube([kk.vadd(p, kk.rot_y([sx * 0.07, 0.0, 0.07], yaw)) for p in pts], 0.022, 5,
                               u0=math.hypot(base[0], base[2]))
        y = 1.2
        while y < height:   # (accumulated as the standalone does, so the top ring lands where it does there)
            h = half_at(y)
            c4 = [[-h, -h], [h, -h], [h, h], [-h, h]]
            for k in range(4):
                a, b = c4[k], c4[(k + 1) % 4]
                cane.cyl(to_c([a[0], y, a[1]]), to_c([b[0], y, b[1]]), 0.03, 0.03, 5)
            if y + 1.2 < height:   # crossed braces on every face of every level
                hn = half_at(y + 1.2)
                for k in range(4):
                    a, b = c4[k], c4[(k + 1) % 4]
                    cane.cyl(to_c([a[0], y, a[1]]), to_c([b[0] * hn / h, y + 1.2, b[1] * hn / h]), 0.018, 0.018, 4)
                    cane.cyl(to_c([b[0], y, b[1]]), to_c([a[0] * hn / h, y + 1.2, a[1] * hn / h]), 0.018, 0.018, 4)
            y += 1.2

    entries = []
    spark_part = kk.KPart("Sparks", glow=True)
    for k, (wy, rad) in enumerate(CS["wheels"]):
        at = to_c([0.0, wy, half_at(wy) + 0.3])
        with cane.band("cane", kk.TRIM):
            cane.sphere(at, 0.09, 10, 6)   # the hub (it needn't turn)
        wheel = kk.KPart(f"Wheel{k + 1}", glow=True)
        wheel.slots = tuple(c * 0.35 for c in kk.palette(WHEEL_COLOURS[k]))
        wheel.tube([[x, z, 0.0] for x, _, z in kk.closed_circle(rad, 40)], 0.03, 6)
        for s in range(10):
            a = s * kk.TAU / 10
            wheel.cyl([0.0, 0.0, 0.0], [rad * math.cos(a), rad * math.sin(a), 0.0], 0.018, 0.018, 4)
            wheel.octa([rad * math.cos(a + 0.3) * 1.05, rad * math.sin(a + 0.3) * 1.05, 0.0], 0.07, (0.5, 0.5))
        entries.append(kk.export(ctx, wheel, f"Wheel{k + 1}", BUDGETS["Wheel"], lightmapped=False, anchors=[at]))
        entries.append(kk.export(ctx, wheel_cane(k, rad), f"WheelCane{k + 1}", BUDGETS["WheelCane"], lightmapped=False, anchors=[at]))
        print(f"[KioscoCastillo] Wheel{k + 1} anchor (standalone) {[round(c, 3) for c in at]}")
        with spark_part.frame(at, kk.qy(yaw)):
            sparks(spark_part, k, rad)

    crown = kk.KPart("Crown", glow=True)
    crown.slots = tuple(c * 0.5 for c in kk.palette("ambar"))
    crown.tube([[x, 0.0, z] for x, _, z in kk.closed_circle(0.75, 32)], 0.035, 6)
    for k in range(8):
        a = k * kk.TAU / 8
        crown.cyl([0.75 * math.cos(a), 0.0, 0.75 * math.sin(a)], [0.62 * math.cos(a), 0.55, 0.62 * math.sin(a)], 0.025, 0.012, 4, caps=True)
        crown.octa([0.62 * math.cos(a), 0.6, 0.62 * math.sin(a)], 0.07, (0.5, 0.5))
    crown.cyl([0.0, -0.4, 0.0], [0.0, 0.3, 0.0], 0.04, 0.04, 6, caps=True)
    crown_at = to_c([0.0, height + 0.4, 0.0])
    print(f"[KioscoCastillo] yaw {yaw:.4f} rad, crown anchor (standalone) {[round(c, 3) for c in crown_at]}")

    entries = [kk.export(ctx, cane, "Cane", BUDGETS["Cane"]),
               kk.export(ctx, chase, "Chase", BUDGETS["Chase"])] + entries
    entries.append(kk.export(ctx, crown, "Crown", BUDGETS["Crown"], lightmapped=False, anchors=[crown_at]))
    entries.append(kk.export(ctx, crown_cane(), "CrownCane", BUDGETS["CrownCane"], lightmapped=False, anchors=[crown_at]))
    entries.append(kk.export(ctx, spark_part, "Sparks", BUDGETS["Sparks"], lightmapped=False))
    entries.append(kk.export(ctx, burst(), "Burst", BUDGETS["Burst"], lightmapped=False,
                             anchors=[kk.vadd(crown_at, [0.0, CROWN_FLIGHT, 0.0])]))
    kk.write_sidecar(ctx, entries, "")


def wheel_cane(k, rad):
    """Wheel k's pinwheel in cane round its own origin, in its plane as its fire: a rim, ten spokes, and ten paper
    firework tubes laid along the rim where the fire's jets are."""
    part = kk.KPart(f"WheelCane{k + 1}")
    with part.band("cane", kk.TRIM):
        part.tube([[x, z, 0.0] for x, _, z in kk.closed_circle(rad, 24)], 0.025, 5)
        for s in range(10):
            a = s * kk.TAU / 10
            part.cyl([0.0, 0.0, 0.0], [rad * math.cos(a), rad * math.sin(a), 0.0], 0.016, 0.016, 4)
    with part.band("wood", kk.TRIM):
        for s in range(10):
            a = s * kk.TAU / 10 + 0.3
            p = [rad * math.cos(a), rad * math.sin(a), 0.0]
            t = [-math.sin(a) * 0.13, math.cos(a) * 0.13, 0.0]
            part.cyl(kk.vsub(p, t), kk.vadd(p, t), 0.03, 0.03, 5, caps=True)
    return part


def crown_cane():
    """The crown in cane round its own origin, as its fire: the ring, eight struts, the post."""
    part = kk.KPart("CrownCane")
    with part.band("cane", kk.TRIM):
        part.tube([[x, 0.0, z] for x, _, z in kk.closed_circle(0.75, 24)], 0.03, 5)
        for k in range(8):
            a = k * kk.TAU / 8
            part.cyl([0.75 * math.cos(a), 0.0, 0.75 * math.sin(a)], [0.62 * math.cos(a), 0.55, 0.62 * math.sin(a)], 0.022, 0.012, 4)
        part.cyl([0.0, -0.4, 0.0], [0.0, 0.3, 0.0], 0.035, 0.035, 6, caps=True)
    return part


def sparks(part, k, rad):
    """plaza.js's sparks for wheel k, in the wheel's frame: 90 round the rim in its plane (the standalone mirrors them in
    y and lets them drift; here each stands below its rest point by its phase × the drift's height, for NM_Glow's falling
    drift)."""
    r = kk.rng(70 + k)
    part.slots = tuple(kk.palette(WHEEL_COLOURS[k]))
    for _ in range(90):
        a = r() * kk.TAU
        rr = rad * (0.8 + 0.3 * r())
        z = (r() - 0.5) * 0.3
        phase, speed = r(), r()
        kk.tetra(part, [rr * math.cos(a), -(rr * math.sin(a)) - phase * DRIFT_HEIGHT, z], 0.03, (phase, speed))
    return part


def burst():
    """plaza.js's burst: 160 points on a unit sphere round the crown's flight's top (Unity scales the sphere out)."""
    r = kk.rng(99)
    part = kk.KPart("Burst", glow=True)
    part.slots = tuple(kk.palette("ambar"))
    for _ in range(160):
        u = r() * 2.0 - 1.0
        th = r() * kk.TAU
        s = math.sqrt(1.0 - u * u)
        kk.tetra(part, [s * math.cos(th), u, s * math.sin(th)], 0.05)
    return part
