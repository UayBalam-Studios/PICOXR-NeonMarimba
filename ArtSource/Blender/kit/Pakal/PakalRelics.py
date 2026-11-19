"""Tumba de Pakal's relics (PRD GM-30, Phase 15), after the standalone's (the user asked for props that suit the tomb):
- four vitrines between the lords, each a glass case on a stone pedestal with lit edges and a day-sign label, holding
  Pakal's jade: the Sun God figurine, a coiled necklace, the cube and sphere from his hands, and a belt of three jade
  masks with their celts;
- jade offerings on the plinth's steps (bead strands, a pair of ear spools) and painted vessels (bowls, some with beads,
  and cylinder vases);
- the dig's flight cases by the console, stencilled "PAKAL · CRIPTA" (the words are TextMeshPro in Unity);
- the stucco head's museum display: a plinth, a red wall with a jade line round it, a label (TextMeshPro too). The head
  itself is PakalHead.

Texture set: PakalJade (512², jade from deep to pale green with veins; its emissive map is the jade itself).
Modules, lightmapped, in place: Jade (AR_PakalJade: the offerings on slot 1, the vitrines' jade on slot 2, both
presence), Clay (AR_PakalClay), Pedestals (AR_PakalBasalt), Metal (AR_PakalIndustrial: the cases' frames, the stands,
the bust's base), Cases (AR_PakalLordsA: the flight cases' tolex and caps, slot weights 0), Leds (AR_PakalLines slot 3:
steady white; the wall's line on slot 1), Labels (AR_PakalSigns: the vitrines' day signs on slot 2, the plates steady
on slot 3), Wall (AR_PakalSigns: the museum wall's red); Glass (NM_Glow), not lightmapped."""

import math

import numpy as np

import PakalLords as lords
import _pakal as pk
import _selva as selva
import nm_blender as nm

DEPENDS = ["Pakal/PakalLords.py"]
SEED = 5115
JADE_MAP = 512
BUDGETS = {"Jade": 24000, "Clay": 3000, "Pedestals": 1500, "Metal": 4000, "Cases": 3000, "Leds": 800, "Labels": 40,
           "Wall": 40, "Glass": 80}
KINDS = {(True, True): ("figurine", 3), (False, True): ("necklace", 8), (True, False): ("cube", 12), (False, False): ("belt", 19)}


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    jade_maps(ctx)
    C, S = L["crypt"], L["sarcophagus"]
    parts = {name: pk.Part(name, glow=name == "Glass") for name in BUDGETS}
    parts["Pedestals"].tile = 1.0
    parts["Leds"].uv = pk.led_uv()
    parts["Clay"].uv = lambda u, v: (u, 0.8 * min(1.0, max(0.0, v)))

    for at, yaw in L["vitrines"]:
        kind, sign = KINDS[(at[0] < 0, at[2] > S["z"])]
        for p in parts.values():
            p.push([at[0], C["floor"], at[2]], pk.qy(yaw))
        vitrine(parts, kind, sign)
        for p in parts.values():
            p.pop()

    offerings(parts, S)
    for at, yaw, w, h, d in L["cases"]:
        for p in parts.values():
            p.push(at, pk.qy(yaw))
        flight_case(parts, w, h, d)
        for p in parts.values():
            p.pop()
    bust_display(parts, L, C)

    entries = []
    for name, p in parts.items():
        entries.append(pk.export(ctx, p, name, BUDGETS[name], lightmapped=name != "Glass"))
    selva.write_sidecar(ctx, "PakalJade", entries)


def vitrine(parts, kind, sign):
    ped, metal, glass, leds, labels = parts["Pedestals"], parts["Metal"], parts["Glass"], parts["Leds"], parts["Labels"]
    ped.rbox(-0.32, 0.0, -0.32, 0.32, 1.0, 0.32, 0.02, 2)
    glass.box(-0.3, 1.0, -0.3, 0.3, 1.55, 0.3, skip=("-y",))
    metal.tbox(-0.33, 1.55, -0.33, 0.33, 1.6, 0.33, "brushed")
    metal.tbox(-0.32, 0.99, -0.32, 0.32, 1.01, 0.32, "brushed")
    with leds.slot(pk.SLOT3):
        for x in (-0.3, 0.3):
            for z in (-0.3, 0.3):
                leds.box(x - 0.006, 1.0, z - 0.006, x + 0.006, 1.55, z + 0.006)
        for z in (-0.3, 0.3):
            leds.box(-0.3, 1.0, z - 0.006, 0.3, 1.012, z + 0.006)
        for x in (-0.3, 0.3):
            leds.box(x - 0.006, 1.0, -0.3, x + 0.006, 1.012, 0.3)
        leds.box(-0.26, 1.535, -0.26, 0.26, 1.548, 0.26)
    u0, v0, du, dv = pk.sign_cell(sign)
    labels.uv = pk.sign_uv("days")
    with labels.slot(pk.SLOT2):
        labels.face([[-0.12, 0.72, 0.322], [0.12, 0.72, 0.322], [0.12, 0.92, 0.322], [-0.12, 0.92, 0.322]],
                    [(u0 + 0.1 * du, v0 + 0.95 * dv), (u0 + 0.9 * du, v0 + 0.95 * dv), (u0 + 0.9 * du, v0 + 0.05 * dv),
                     (u0 + 0.1 * du, v0 + 0.05 * dv)])
    contents(parts, kind)


def contents(parts, kind):
    j, al, y = parts["Jade"], parts["Metal"], 1.01
    with j.slot(pk.SLOT2):
        if kind == "figurine":
            with al.band("brushed"):
                al.cyl([0, y, 0], [0, y + 0.04, 0], 0.06, 0.06, 16, caps=True)
            b = y + 0.04
            j.rbox(-0.09, b, -0.05, 0.09, b + 0.06, 0.07, 0.015, 2, tile=0.3)
            j.rbox(-0.055, b + 0.06, -0.035, 0.055, b + 0.18, 0.035, 0.015, 2, tile=0.3)
            j.rbox(-0.05, b + 0.18, -0.04, 0.05, b + 0.27, 0.045, 0.018, 2, tile=0.3)
            j.rbox(-0.08, b + 0.25, -0.025, 0.08, b + 0.3, 0.0, 0.01, 2, tile=0.3)
            for sx in (-1, 1):
                j.rbox(0.05 if sx > 0 else -0.08, b + 0.08, -0.02, 0.08 if sx > 0 else -0.05, b + 0.15, 0.04, 0.012, 2, tile=0.3)
                j.sphere([sx * 0.02, b + 0.235, 0.046], 0.008, 8, 6)
        elif kind == "necklace":
            for k in range(60):
                t = k / 60
                a, r = t * pk.TAU * 2.1, 0.22 - 0.13 * t
                j.sphere([r * math.cos(a), y + 0.018, r * math.sin(a)], 0.018, 8, 5)
            j.rbox(-0.035, y, 0.17, 0.035, y + 0.012, 0.25, 0.006, 2, tile=0.3)
        elif kind == "cube":
            with al.band("brushed"):
                for sx in (-1, 1):
                    al.cyl([sx * 0.12, y, 0], [sx * 0.12, y + 0.1, 0], 0.035, 0.035, 14, caps=True)
            j.rbox(-0.16, y + 0.1, -0.04, -0.08, y + 0.18, 0.04, 0.008, 2, tile=0.3)
            j.sphere([0.12, y + 0.15, 0.0], 0.05, 18, 12)
        else:
            al.tbox(-0.2, y, -0.03, 0.2, y + 0.02, 0.03, "brushed")
            with al.band("brushed"):
                al.cyl([0, y + 0.02, -0.012], [0, y + 0.29, -0.012], 0.008, 0.008, 8, caps=True)
            al.tbox(-0.2, y + 0.285, -0.02, 0.2, y + 0.3, -0.004, "brushed")
            for x in (-0.13, 0.0, 0.13):
                j.rbox(x - 0.04, y + 0.19, -0.004, x + 0.04, y + 0.28, 0.018, 0.012, 2, tile=0.3)
                for sx in (-1, 1):
                    j.sphere([x + sx * 0.016, y + 0.248, 0.02], 0.007, 8, 6)
                j.rbox(x - 0.012, y + 0.205, 0.014, x + 0.012, y + 0.214, 0.023, 0.003, 1, tile=0.3)
                for dx in (-0.024, 0.0, 0.024):
                    j.rbox(x + dx - 0.008, y + 0.08, -0.002, x + dx + 0.008, y + 0.185, 0.006, 0.003, 1, tile=0.3)


def offerings(parts, S):
    """Bead strands on the plinth's steps in front of the Long Count, a pair of ear spools, painted bowls and vases."""
    j, clay = parts["Jade"], parts["Clay"]
    tiers, z = S["tiers"], S["z"]
    with j.slot(pk.SLOT1):
        for x0, x1, y, zz, wob in ((-1.75, -0.35, tiers[2][3], z + 2.27, 0.1), (-1.15, -0.35, tiers[1][3], z + 2.72, 0.06)):
            x = x0
            while x <= x1:
                j.sphere([x, y + 0.022, zz + wob * math.sin(x * 6.3)], 0.022, 8, 6)
                x += 0.048
        for x in (-0.18, 0.02):
            j.push([x, tiers[2][3], z + 2.3], pk.qx(-math.pi * 0.5))
            j.lathe([(0.028, 0), (0.034, 0.03), (0.06, 0.05), (0.072, 0.058), (0.05, 0.056), (0.028, 0.03)], 20)
            j.pop()

    def bowl(x, y, zz, beads):
        clay.push([x, y, zz], pk.qx(-math.pi * 0.5))
        clay.lathe([(0, 0), (0.07, 0), (0.12, 0.03), (0.15, 0.07), (0.155, 0.09), (0.14, 0.09), (0.11, 0.05), (0, 0.035)], 24)
        clay.pop()
        with j.slot(pk.SLOT1):
            for k in range(beads):
                a = k * 2.4
                j.sphere([x + 0.06 * math.cos(a), y + 0.055, zz + 0.06 * math.sin(a)], 0.02, 8, 6)

    def vase(x, y, zz):
        clay.push([x, y, zz], pk.qx(-math.pi * 0.5))
        clay.lathe([(0, 0), (0.075, 0), (0.085, 0.015), (0.085, 0.22), (0.092, 0.24), (0.078, 0.24), (0.075, 0.03), (0, 0.03)], 24)
        clay.pop()

    bowl(-2.95, tiers[0][3], z + 3.08, 5)
    vase(-2.45, tiers[0][3], z + 3.1)
    bowl(-1.95, tiers[1][3], z + 2.68, 0)
    vase(-1.5, tiers[1][3], z + 2.7)
    vase(2.45, tiers[0][3], z + 3.1)
    bowl(2.95, tiers[0][3], z + 3.05, 4)
    bowl(2.55, tiers[1][3], z + 2.66, 3)


def flight_case(parts, w, h, d):
    cases, labels = parts["Cases"], parts["Labels"]
    v0, v1, tile, _ = lords.BANDS["tolex"]
    cases.cabinet(w * 0.5, d * 0.5, 0.0, h, 0.03, 3, lambda along, y: (along / tile, v0 + (v1 - v0) * (0.1 + 0.8 * y / h)))
    for cx in (-1, 1):
        for cy in (0, 1):
            for cz in (-1, 1):
                lords.box_on(cases, cx * w / 2 - 0.05, cy * h - 0.05, cz * d / 2 - 0.05, cx * w / 2 + 0.05, cy * h + 0.05,
                             cz * d / 2 + 0.05, "alu")
    for cx in (-0.3, 0.3):
        lords.box_on(cases, cx * w - 0.04, h * 0.62, d / 2, cx * w + 0.04, h * 0.72, d / 2 + 0.02, "alu")
    labels.uv = pk.sign_uv("case")
    with labels.slot(pk.SLOT3):
        s = w * 0.32
        labels.face([[-s, h * 0.2, d / 2 + 0.002], [s, h * 0.2, d / 2 + 0.002], [s, h * 0.2 + s, d / 2 + 0.002],
                     [-s, h * 0.2 + s, d / 2 + 0.002]], [(0, 1), (1, 1), (1, 0), (0, 0)])


def bust_display(parts, L, C):
    """The stucco head's plinth against a red museum wall (crypt.js's Bust_Display), facing the marimba."""
    B = L["bust"]
    pl, yaw = B["plinth"], B["yaw"]
    at = [B["at"][0], C["floor"], B["at"][1]]
    for p in parts.values():
        p.push(at, pk.qy(yaw))
    parts["Pedestals"].rbox(-0.26, 0.0, -0.26, 0.26, pl, 0.26, 0.02, 2)
    metal = parts["Metal"]
    metal.tbox(-0.275, pl, -0.275, 0.275, pl + 0.03, 0.275, "brushed")
    with metal.band("brushed"):
        metal.cyl([0, pl + 0.03, 0], [0, pl + 0.12, 0], 0.018, 0.018, 12, caps=True)
    leds = parts["Leds"]
    with leds.slot(pk.SLOT3):
        for z in (-0.275, 0.275):
            leds.box(-0.275, pl + 0.03, z - 0.006, 0.275, pl + 0.042, z + 0.006)
        for x in (-0.275, 0.275):
            leds.box(x - 0.006, pl + 0.03, -0.275, x + 0.006, pl + 0.042, 0.275)
    with leds.slot(pk.SLOT1):
        for x in (-0.43, 0.43):
            leds.box(x - 0.008, 0.02, -0.598, x + 0.008, 1.98, -0.59)
        leds.box(-0.43, 1.972, -0.598, 0.43, 1.988, -0.59)
    wall = parts["Wall"]
    wall.uv = lambda u, v: pk.sign_uv("wall")(0.2 + 0.6 * (u % 1.0), 0.2 + 0.6 * (v % 1.0))
    wall.box(-0.45, 0.0, -0.68, 0.45, 2.0, -0.6, skip=("-y",))
    labels = parts["Labels"]
    labels.uv = pk.sign_uv("bust")
    with labels.slot(pk.SLOT3):
        labels.face([[-0.2, pl - 0.36, 0.262], [0.2, pl - 0.36, 0.262], [0.2, pl - 0.16, 0.262], [-0.2, pl - 0.16, 0.262]],
                    [(0, 1), (1, 1), (1, 0), (0, 0)])
    for p in parts.values():
        p.pop()


def jade_maps(ctx):
    """crypt.js's jade: deep to pale green with veins, polished."""
    n = JADE_MAP
    noise = pk.fbm((n, n), (6, 6), 87, octaves=5, gain=0.55)
    veins = pk.fbm((n, n), (3, 3), 88, octaves=4)
    vein = np.power(1.0 - np.minimum(1.0, np.abs(veins - 0.5) * 7.0), 6)
    t = np.clip(noise * 1.2 - 0.1 + 0.5 * vein, 0.0, 1.0)
    dark, light = np.array(pk.lin("#0c4a32")), np.array(pk.lin("#5fd0a0"))
    albedo = dark * (1.0 - t[..., None]) + light * t[..., None]
    # The texture-quality pass: jadeite's own life (from its own generator) — pale cottony clouds of albite in the
    # green, a few black specks, a fine felted grain, hairline fractures healed paler, and its polish worn here and
    # there (the relics were handled).
    detail = np.random.default_rng(SEED + 1)
    cotton = selva.smoothstep(0.6, 0.9, selva.spectral_noise((n, n), detail, beta=3.4, low_cut=3.0))
    felt = selva.spectral_noise((n, n), detail, beta=1.0, low_cut=60.0)
    f1, _, speck_id = selva.cells((n, n), (60, 60), detail)
    specks = (1.0 - selva.smoothstep(0.05, 0.14, f1)) * (selva.ids_random(speck_id, detail) < 0.08)
    fracture = selva.scratches((n, n), (n, n), detail, 14, (40.0, 160.0), half_mm=0.6, value=(0.5, 1.0))
    worn = selva.smoothstep(0.6, 0.85, selva.spectral_noise((n, n), detail, beta=2.0, low_cut=6.0))
    albedo = albedo * (0.92 + 0.16 * felt[..., None])
    albedo = albedo * (1.0 - 0.55 * cotton[..., None]) + np.array(pk.lin("#b9e6cf")) * 0.55 * cotton[..., None]
    albedo = albedo * (1.0 - fracture[..., None] * 0.4) + np.array(pk.lin("#a8dcc0")) * fracture[..., None] * 0.4
    albedo = albedo * (1.0 - specks[..., None]) + np.array([0.01, 0.015, 0.012]) * specks[..., None]
    roughness = np.clip(0.18 + 0.05 * felt + 0.2 * worn + 0.1 * cotton, 0.05, 1.0)
    height = noise * 0.5 + 0.15 * felt - 0.2 * fracture - 0.3 * specks
    pk.save_set(ctx, "PakalJade", albedo, height, np.ones((n, n)), roughness, emissive=albedo)
