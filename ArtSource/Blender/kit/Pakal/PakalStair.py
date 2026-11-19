"""Tumba de Pakal's stairway and psychoduct (PRD GM-30, Phase 15), after the standalone's: forty steps (31.5°) behind the
player from the crypt's door up a corbelled passage to the landing under the night sky, an LED nosing on every step;
and the psychoduct, the stone tube that runs from the sarcophagus down along the dais and up the stairway (the real one
links Pakal's tomb to the temple above), its spine and chevrons glowing, bulging rings every 45 cm.

Texture set: PakalLeds (512²; canvas v ranges in _pakal: the white LED strip every LED in the crypt uses, a warm lamp
lens, and the duct's metal with its spine and chevrons, four per metre). UVs along the nosings and the duct are metres
from the marimba (the duct's junction by the dais), so each strike's pulse runs out from it.
Modules, all lightmapped: Stone (AR_PakalStone: the steps, the landing, the passage's walls and corbelled ceiling),
Nosings (AR_PakalFlow slot 2: rms), Duct (AR_PakalFlow slot 2: the tube), DuctSteel (AR_PakalIndustrial: its rings and its
head at the sarcophagus)."""

import math

import numpy as np

import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5108
LED_MAP = 512
BUDGETS = {"Stone": 4000, "Nosings": 200, "Duct": 12000, "DuctSteel": 2500}


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    led_maps(ctx)
    C, ST = L["crypt"], L["stair"]
    rise = (ST["z1"] - ST["z0"]) / ST["steps"] * math.tan(math.radians(31.5))
    run = (ST["z1"] - ST["z0"]) / ST["steps"]
    sh = ST["width"] * 0.5

    def step_y(k):
        return C["floor"] + rise * k

    # The duct's path first: its arc length gives the nosings their u (metres from the marimba).
    pts = pk.spline(L["psychoduct"], 10)
    lengths = [0.0]
    for k in range(1, len(pts)):
        lengths.append(lengths[-1] + math.dist(pts[k], pts[k - 1]))
    junction_index = min(range(len(pts)), key=lambda k: abs(pts[k][2] - 0.6) + abs(pts[k][0] - 3.3))
    junction = lengths[junction_index]
    first_up = next(k for k, p in enumerate(pts) if p[2] >= ST["z0"] - 0.15)
    u_base = lengths[first_up] - junction

    stone = pk.Part("Stone", tile=2.0)
    nosings = pk.Part("Nosings", uv=pk.led_uv())
    for k in range(ST["steps"]):
        z0, y0 = ST["z0"] + run * k, step_y(k)
        stone.box(-sh, y0 - 0.02, z0, sh, y0 + rise, z0 + run + 0.02, skip=("-y", "+x", "-x"))
        u = u_base + math.hypot(z0 - ST["z0"], y0 - C["floor"])
        with nosings.slot(pk.SLOT2):
            q = [[-sh + 0.05, y0 + rise + 0.003, z0 + 0.05], [sh - 0.05, y0 + rise + 0.003, z0 + 0.05],
                 [sh - 0.05, y0 + rise + 0.003, z0 + 0.1], [-sh + 0.05, y0 + rise + 0.003, z0 + 0.1]]
            nosings.face(q, [(u, 0), (u, 0), (u, 1), (u, 1)], facing=[0, 1, 0])
    top_y, landing = step_y(ST["steps"]), ST["z1"] + ST["landing"]
    stone.box(-sh, top_y - 0.3, ST["z1"], sh, top_y, landing, skip=("-y", "+x", "-x"))

    def passage(y):
        hr = ST["headroom"]
        return [(sh, y), (sh, y + hr), (sh - 0.35, y + hr), (sh - 0.35, y + hr + 0.4), (sh - 0.7, y + hr + 0.4),
                (sh - 0.7, y + hr + 0.8), (0.0, y + hr + 0.8)]

    for k in range(ST["steps"] + 1):
        za = ST["z0"] + run * k - (0.0 if k else 0.3)
        zb = min(landing, za + run + (ST["landing"] if k == ST["steps"] else 0.0))
        ya, yb = step_y(k), step_y(k) if k == ST["steps"] else step_y(k + 1)
        pa, pb = passage(ya), passage(yb)
        for sgn in (1, -1):
            for j in range(len(pa) - 1):
                a, b = [sgn * pa[j][0], pa[j][1], za], [sgn * pa[j + 1][0], pa[j + 1][1], za]
                c, d = [sgn * pb[j + 1][0], pb[j + 1][1], zb], [sgn * pb[j][0], pb[j][1], zb]
                quad = [a, d, c, b] if sgn > 0 else [a, b, c, d]
                stone.face(quad, [((q[2] + (0.0 if abs(q[0]) > sh - 0.01 else q[0])) / 2, q[1] / 2) for q in quad])

    duct = pk.Part("Duct", uv=lambda u, v: (u, pk.DUCT_V[0] + (pk.DUCT_V[1] - pk.DUCT_V[0]) * v))
    with duct.slot(pk.SLOT2):
        duct.tube(pts, 0.09, 14, radius=lambda s, k: 1.0 + 0.18 * max(0.0, math.cos(s * pk.TAU / 0.45)) ** 8, u0=-junction)
    steel = pk.Part("DuctSteel")
    with steel.band("hull"):
        for k in range(9, len(pts), 9):
            steel.cyl(pts[k - 1], pts[k], 0.12, 0.12, 12, caps=True)
    with steel.band("brushed"):
        p0 = pts[0]
        d0 = pk.vnorm(pk.vsub(pts[0], pts[2]))
        steel.cyl(pk.vadd(p0, pk.vscale(d0, -0.05)), pk.vadd(p0, pk.vscale(d0, 0.12)), 0.16, 0.13, 14, caps=True)

    entries = [pk.export(ctx, stone, "Stone", BUDGETS["Stone"]), pk.export(ctx, nosings, "Nosings", BUDGETS["Nosings"]),
               pk.export(ctx, duct, "Duct", BUDGETS["Duct"]), pk.export(ctx, steel, "DuctSteel", BUDGETS["DuctSteel"])]
    selva.write_sidecar(ctx, "PakalLeds", entries)


def led_maps(ctx):
    """The PakalLeds sheet, painted canvas-style (row 0 at the top): the white LED strip, the warm lens, the duct."""
    n = LED_MAP
    v = (np.arange(n) + 0.5) / n
    u = (np.arange(n) + 0.5) / n
    U, V = np.meshgrid(u, v)
    albedo = np.full((n, n, 3), 0.02)
    emissive = np.zeros((n, n))
    rough = np.full((n, n), 0.3)
    metal = np.zeros((n, n))
    height = np.zeros((n, n))
    led = (V >= pk.LED_V[0]) & (V < pk.LED_V[1])
    across = np.clip((V - pk.LED_V[0]) / (pk.LED_V[1] - pk.LED_V[0]), 0, 1)
    emissive[led] = (0.75 + 0.25 * np.sin(across * math.pi))[led]
    lens = (V >= pk.LENS_V[0]) & (V < pk.LENS_V[1])
    albedo[lens] = np.array([0.9, 0.8, 0.6])
    emissive[lens] = 1.0
    duct = V >= pk.DUCT_V[0]
    albedo[duct] = np.array([0.06, 0.07, 0.065])
    metal[duct] = 0.6
    rough[duct] = 0.35
    # The spine (along u, at the band's middle) and four chevrons per repeat (crypt.js's duct canvas, 256 × 64 px).
    dv = (V - pk.DUCT_V[0]) / (pk.DUCT_V[1] - pk.DUCT_V[0])
    spine = duct & (np.abs(dv - 0.5) < 3.0 / 64)
    x = np.mod(U * 4.0, 1.0) * 64.0
    y = dv * 64.0
    chevron = duct & (np.abs(x - (8.0 + 24.0 * (1.0 - np.abs(y - 32.0) / 22.0))) < 2.2) & (np.abs(y - 32.0) < 22.0)
    emissive[spine | chevron] = 1.0
    height[spine | chevron] = -0.3
    albedo[spine | chevron] = np.array([0.05, 0.12, 0.09])
    # The duct's steel brushed along it and scratched, the LED strip's housing a little dusty (the texture-quality pass).
    detail = np.random.default_rng(SEED + 1)
    brushed = selva.spectral_noise((n, n), detail, beta=1.2, low_cut=30.0, stretch=(10.0, 1.0))
    scratch = selva.scratches((n, n), (n, n), detail, 120, (6.0, 40.0), half_mm=0.4)
    steel = duct & ~(spine | chevron)
    albedo[steel] *= (0.9 + 0.2 * brushed + 0.6 * scratch)[steel][:, None]
    rough[steel] = (0.32 + 0.08 * brushed + 0.1 * scratch)[steel]
    height[steel] = (0.04 * brushed - 0.1 * scratch)[steel]
    pk.save_set(ctx, "PakalLeds", albedo, height, np.ones((n, n)), rough, metallic=metal, emissive=emissive, canvas=True)
