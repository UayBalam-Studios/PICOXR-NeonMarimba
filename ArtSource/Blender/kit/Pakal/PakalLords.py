"""Tumba de Pakal's Nine Lords of the Night (PRD GM-30, Phase 15): the nine layers of the night the sun crosses
(Morris), as nine speaker towers in corbelled stone niches, after the standalone's (the user's choice: the blocky
guardian figures read as speakers). Each: a stucco plinth, a rounded tolex cabinet with aluminium corner caps, two
woofers (cone, surround, bolted basket) each ringed by an LED ring in its lord's colour, a horn with an LED strip under
it, two ports, side handles, the PEJEL band; its bar-and-dot number is PakalGlyphs' plaque. G1–G4 stand along the left
wall, G5–G8 along the right, facing the middle; G9 on the ledge over the stairway door.

Built in place (world space) from the layout. The lords' rings and horn strips light in their lord's colour on its
channel (G1–G6 the six bands, G7 rms, G8 onset, G9 the harmony): three slot materials, three lords each (LordsA: G1–G3,
LordsB: G4–G6, LordsC: G7–G9, slot = lord index mod 3). The niches' back walls glow in their lord's colour, fading up from
the floor, all on rms's safe channel (a large area, GM-15). The cones carry Blender's Motion layer (weight 1, a phase per
lord) for Phase 16's pump.

Texture sets: PakalLords (2048², bands that tile in u: tolex, cone, surround rubber, horn, void, brushed aluminium, LED)
and PakalNiches (nine gradient strips in the lords' colours).
Modules, all lightmapped: Niches (AR_PakalStone: the niches, their corbels and the plinths), Recesses (AR_PakalNiches),
LordsA/B/C (AR_PakalLordsA/B/C), Friezes (AR_PakalFrieze)."""

import math

import numpy as np

import _brocade as brocade
import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5106
MAP = 1024
# Bands (v0, v1, metres per u repeat, metres the band's height stands for), like SelvaTrim's.
BANDS = {
    "tolex": (0.00, 0.40, 7.75, 3.1),
    "cone": (0.40, 0.46, 1.0, 0.3),
    "rubber": (0.46, 0.50, 1.0, 0.1),
    "horn": (0.50, 0.56, 1.0, 0.4),
    "void": (0.56, 0.60, 1.0, 0.1),
    "alu": (0.60, 0.70, 0.5, 0.2),
    "led": (0.72, 0.76, 1.0, 0.05),
}
SPK = {"w": 0.58, "y0": 0.35, "y1": 3.45, "z0": -0.36, "z1": 0.38, "woofers": (1.2, 2.14), "horn": 2.95}
ZF = SPK["z1"] + 0.002
BUDGETS = {"Niches": 1500, "Recesses": 30, "LordsA": 14000, "LordsB": 14000, "LordsC": 14000, "Friezes": 30}


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    lord_maps(ctx)
    niche_maps(ctx, L["lords"]["colors"])
    C = L["crypt"]
    niches = pk.Part("Niches", tile=2.0)
    recesses = pk.Part("Recesses")
    friezes = pk.Part("Friezes")
    groups = [pk.Part(f"Lords{g}") for g in "ABC"]
    for k, (at, yaw) in enumerate(zip(L["lords"]["at"], L["lords"]["yaw"])):
        base = [at[0], at[1], at[2]]
        for p in (niches, recesses, friezes, groups[k // 3]):
            p.push(base, pk.qy(yaw))
        niche(niches)
        u = (k + 0.5) / 9.0
        recesses.face([[-0.95, 0.0, -1.08], [0.95, 0.0, -1.08], [0.95, 4.35, -1.08], [-0.95, 4.35, -1.08]],
                      [(u, 0.0), (u, 0.0), (u, 1.0), (u, 1.0)])
        tile = (0.94 - 0.82) * brocade.TILE_MM[0] / brocade.TILE_MM[1]
        friezes.face([[-0.5, 0.82, ZF], [0.5, 0.82, ZF], [0.5, 0.94, ZF], [-0.5, 0.94, ZF]],
                     [(0, 0), (1.0 / tile, 0), (1.0 / tile, 1), (0, 1)])
        speaker(groups[k // 3], (pk.SLOT1, pk.SLOT2, pk.SLOT3)[k % 3], k / 9.0)
        for p in (niches, recesses, friezes, groups[k // 3]):
            p.pop()
    entries = [pk.export(ctx, niches, "Niches", BUDGETS["Niches"]), pk.export(ctx, recesses, "Recesses", BUDGETS["Recesses"])]
    for g, p in zip("ABC", groups):
        entries.append(pk.export(ctx, p, f"Lords{g}", BUDGETS[f"Lords{g}"]))
    entries.append(pk.export(ctx, friezes, "Friezes", BUDGETS["Friezes"]))
    selva.write_sidecar(ctx, "PakalLords", entries)


def niche(p):
    p.box(-1.2, 0.0, -1.1, -0.95, 4.35, 0.1)
    p.box(0.95, 0.0, -1.1, 1.2, 4.35, 0.1)
    for j in range(3):
        p.box(-1.2 + j * 0.18, 4.35 + j * 0.16, -1.1, 1.2 - j * 0.18, 4.51 + j * 0.16, 0.1 - j * 0.04)
    p.box(-0.7, 0.0, -0.45, 0.7, SPK["y0"], 0.52, skip=("-y",))   # the stucco plinth


def band_uv(name):
    v0, v1, tile, span = BANDS[name]
    return lambda u, v: (u / tile, v0 + (v1 - v0) * min(1.0, max(0.0, v)))


def speaker(p, glow, phase):
    """One speaker tower in its niche's frame (front +z, the floor at y = 0); `glow` the slot its lights use."""
    w, y0, y1 = SPK["w"], SPK["y0"], SPK["y1"]
    v0, v1, tile, _ = BANDS["tolex"]
    p.push([0.0, 0.0, (SPK["z0"] + SPK["z1"]) * 0.5])
    p.cabinet(w, (SPK["z1"] - SPK["z0"]) * 0.5, y0, y1, 0.05, 3,
              lambda along, y: (along / tile, v0 + (v1 - v0) * (y - y0) / (y1 - y0)))
    p.pop()
    alu = band_uv("alu")
    p.uv = alu
    for x in (-1, 1):                                   # the corner caps
        for y in (y0 + 0.03, y1 - 0.03):
            for z in (SPK["z0"] + 0.03, SPK["z1"] - 0.03):
                cx = x * (w - 0.03)
                box_on(p, cx - 0.075, y - 0.075, z - 0.075, cx + 0.075, y + 0.075, z + 0.075, "alu")
    for y in SPK["woofers"]:
        p.uv = alu
        p.push([0.0, y, ZF]).ring(0.355, 0.42, 48).pop()                     # the basket's rim
        for k in range(8):                                                   # its bolts
            a = k * pk.TAU / 8 + pk.TAU / 16
            p.octa([0.39 * math.cos(a), y + 0.39 * math.sin(a), ZF + 0.006], 0.014, (0.5, 0.5))
        p.uv = band_uv("led")
        with p.slot(glow):                                                   # the LED ring
            p.push([0.0, y, ZF + 0.001]).ring(0.42, 0.445, 48).pop()
        p.uv = band_uv("rubber")
        p.push([0.0, y, ZF]).lathe([(0.362, 0.0), (0.356, 0.013), (0.336, 0.021), (0.316, 0.013), (0.31, 0.0)], 48).pop()
        p.uv = band_uv("cone")
        with p.b.moving(1.0, phase):                                         # the cone and its dust cap
            p.push([0.0, y, ZF])
            p.lathe([(0.312, 0.0), (0.27, -0.025), (0.2, -0.065), (0.13, -0.105), (0.092, -0.125)], 40)
            p.lathe([(0.096, -0.125), (0.088, -0.106), (0.064, -0.091), (0.032, -0.084), (0.0, -0.082)], 28)
            p.pop()
    # The horn: its mouth flush with the front, its throat 24 cm in; the frame round it and the LED strip under it.
    hy, mw, mh, tw, th, tz = SPK["horn"], 0.44, 0.19, 0.06, 0.035, SPK["z1"] - 0.24
    mouth = [[-mw, hy - mh, ZF], [mw, hy - mh, ZF], [mw, hy + mh, ZF], [-mw, hy + mh, ZF]]
    throat = [[-tw, hy - th, tz], [tw, hy - th, tz], [tw, hy + th, tz], [-tw, hy + th, tz]]
    p.uv = band_uv("horn")
    for k in range(4):
        j = (k + 1) % 4
        p.face([mouth[k], mouth[j], throat[j], throat[k]], [(0, 0), (1, 0), (1, 1), (0, 1)], facing=[0.0, 0.0, 1.0])
    p.uv = band_uv("void")
    p.face(throat, [(0, 0), (1, 0), (1, 1), (0, 1)], facing=[0.0, 0.0, 1.0])
    box_on(p, -mw - 0.03, hy + mh, ZF - 0.01, mw + 0.03, hy + mh + 0.026, ZF + 0.012, "alu")
    box_on(p, -mw - 0.03, hy - mh - 0.026, ZF - 0.01, mw + 0.03, hy - mh, ZF + 0.012, "alu")
    for x in (-1, 1):
        box_on(p, min(x * mw, x * (mw + 0.03)), hy - mh, ZF - 0.01, max(x * mw, x * (mw + 0.03)), hy + mh, ZF + 0.012, "alu")
    with p.slot(glow):
        box_on(p, -0.4, hy - mh - 0.07, ZF, 0.4, hy - mh - 0.052, ZF + 0.008, "led")
    for x in (-0.27, 0.27):                                                  # the ports
        py, pw, ph, d = 0.6, 0.17, 0.055, 0.22
        front = [[x - pw, py - ph, ZF], [x + pw, py - ph, ZF], [x + pw, py + ph, ZF], [x - pw, py + ph, ZF]]
        back = [[q[0], q[1], ZF - d] for q in front]
        p.uv = band_uv("void")
        p.face(back, [(0, 0), (1, 0), (1, 1), (0, 1)], facing=[0.0, 0.0, 1.0])
        for k in range(4):
            j = (k + 1) % 4
            mid = [(front[k][0] + front[j][0]) * 0.5, (front[k][1] + front[j][1]) * 0.5]
            p.face([front[k], front[j], back[j], back[k]], [(0, 0), (1, 0), (1, 1), (0, 1)],
                   facing=[x - mid[0], py - mid[1], 0.0])
        box_on(p, x - pw - 0.02, py + ph, ZF - 0.005, x + pw + 0.02, py + ph + 0.02, ZF + 0.01, "alu")
        box_on(p, x - pw - 0.02, py - ph - 0.02, ZF - 0.005, x + pw + 0.02, py - ph, ZF + 0.01, "alu")
    for x in (-1, 1):                                                        # the side handles
        p.uv = band_uv("void")
        hx = x * (w + 0.001)
        p.face([[hx, 2.5, -0.12], [hx, 2.5, 0.12], [hx, 2.66, 0.12], [hx, 2.66, -0.12]], [(0, 0), (1, 0), (1, 1), (0, 1)],
               facing=[x, 0.0, 0.0])
        box_on(p, x * w + (0.0 if x > 0 else -0.035), 2.56, -0.1, x * w + (0.035 if x > 0 else 0.0), 2.6, 0.1, "alu")
    p.uv = lambda u, v: (u, v)


def box_on(p, x0, y0, z0, x1, y1, z1, band):
    """A small box on one of this sheet's bands: each face spans the band (v) and tiles along its width (u)."""
    v0, v1, tile, _ = BANDS[band]
    previous = p.uv
    p.uv = lambda u, v: (u, v0 + (v1 - v0) * (0.15 + 0.7 * (v % 1.0)))
    p.box(x0, y0, z0, x1, y1, z1, tile=max(x1 - x0, y1 - y0, z1 - z0) * 1.01)
    p.uv = previous


# ---------------------------------------------------------------- maps

def lord_maps(ctx):
    n = MAP
    rng = np.random.default_rng(SEED)
    v = (np.arange(n) + 0.5) / n
    u = (np.arange(n) + 0.5) / n
    U, V = np.meshgrid(u, v)
    albedo = np.zeros((n, n, 3))
    rough = np.full((n, n), 0.6)
    metal = np.zeros((n, n))
    height = np.zeros((n, n))
    emissive = np.zeros((n, n))

    def rows(name):
        a, b = BANDS[name][:2]
        return (V >= a) & (V < b)

    pebble = pk.fbm((n, n), (220, 120), 61, octaves=3, gain=0.6)
    t = rows("tolex")
    g = 0.032 + 0.022 * pebble
    albedo[t] = np.stack([g, g, g * 1.05], axis=-1)[t]
    rough[t] = 0.85
    height[t] = 3.0 * pebble[t]
    c = rows("cone")
    ribs = 0.5 + 0.5 * np.cos(V * n * 0.9)
    albedo[c] = (0.045 + 0.01 * ribs[c])[:, None] * np.array([1.0, 1.0, 1.1])
    rough[c] = 0.8
    height[c] = 0.4 * ribs[c]
    r = rows("rubber")
    albedo[r] = 0.018
    rough[r] = 0.5
    h = rows("horn")
    albedo[h] = np.array([0.07, 0.075, 0.08])
    metal[h] = 0.4
    rough[h] = 0.35
    vd = rows("void")
    albedo[vd] = 0.004
    rough[vd] = 0.95
    a = rows("alu")
    brushed = pk.fbm((n, n), (4, 600), 62, octaves=2)
    albedo[a] = (0.62 + 0.12 * brushed[a])[:, None] * np.array([1.0, 1.0, 1.02])
    metal[a] = 1.0
    rough[a] = 0.32 + 0.1 * brushed[a]
    led = rows("led")
    albedo[led] = 0.02
    emissive[led] = 1.0
    rough[led] = 0.3
    pk.save_set(ctx, "PakalLords", albedo, height, np.ones((n, n)), rough, metallic=metal, emissive=emissive,
                texel_mm=(1.0, 1.0))


def niche_maps(ctx, colors):
    """Nine vertical strips, one per lord, its colour fading up from the floor (crypt.js's fade: white, 40 % grey at 0.4,
    black at the top)."""
    w, h = 9 * 8, 128
    v = (np.arange(h) + 0.5) / h
    fade = np.interp(v, [0.0, 0.4, 1.0], [1.0, 0.33, 0.0])
    emissive = np.zeros((h, w, 3))
    for k, colour in enumerate(colors):
        emissive[:, k * 8:(k + 1) * 8] = fade[:, None, None] * np.array(pk.lin(colour))
    albedo = np.full((h, w, 3), 0.01)
    pk.save_set(ctx, "PakalNiches", albedo, np.zeros((h, w)), np.ones((h, w)), np.full((h, w), 0.6), emissive=emissive,
                wrap=False)
