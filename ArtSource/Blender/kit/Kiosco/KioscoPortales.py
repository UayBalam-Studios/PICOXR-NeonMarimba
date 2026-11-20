"""Kiosco de Jovel's portales (PRD GM-35; the Kiosco feature, part 2), after the standalone's "the portales": the
two-storey colonial fronts round the plaza beyond the street (41 m out), painted in the town's colours with lit arcades
or doors below and balconied windows above, cornices, and neon signs (CAFÉ, PAN COLETO, POZOL, ÁMBAR, TEXTILES, CAFÉ
DE CHIAPAS, TAMALES, JADE); the Palacio Municipal behind the player; the cathedral in the gap ahead. The fronts, their
heights, arcades, signs and colours come out as in the standalone (its rng(1528) sequence and each front's own seed).

Texture set: KioscoFacades (1024²): every front's facadeTex at the density that packs them all into the sheet (shelf
packing, tallest first; about 15 px a metre), and a cell per sign: neon tube letters (no font rasterizer here) on a dark
board; the emissive map holds the lit arcades, doors and windows and the signs' tubes in their colours. The balconies'
balusters, finer than five texels at this density, are drawn as the balustrade's average shade.
Modules: Fronts (AR_KioscoFacades: each front, slot LIGHTS, with a cornice box carrying its top band forward; the signs
0.12 m proud, slot SIGN), Roofs (AR_KioscoClayTiles: barrel-tile roofs, 1.4 m a repeat), Sides (AR_KioscoPlaster: the
fronts' end walls)."""

import math

import numpy as np

import _kiosco as kk
import nm_blender as nm

SEED = 6124
BUDGETS = {"Fronts": 3000, "Roofs": 300, "Sides": 300}
MAP = 1024
PAD = 2
WALLS = (("#C9873A", "#7A3A1E"), ("#A8402E", "#E8DCC6"), ("#E9E1D0", "#8A2D1F"), ("#3B5D8A", "#E8DCC6"), ("#C96A7B", "#E8DCC6"),
         ("#4E7A5C", "#E8DCC6"), ("#D9B44A", "#7A3A1E"), ("#E7D9BF", "#2F5A44"))
SIGNS = ("CAFÉ", "PAN COLETO", "POZOL", "ÁMBAR", "TEXTILES", "CAFÉ DE CHIAPAS", "TAMALES", "JADE")
SIGN_COLOURS = ("rosa", "turquesa", "ambar", "hierro", "cempasuchil", "violeta")
SIGN_PX = 48            # a sign cell's height in pixels (its 0.64 m)


def js_round(x):
    """JavaScript's Math.round (halves up), so the bays come out as the standalone's."""
    return math.floor(x + 0.5)


def build(ctx):
    nm.reset_scene(SEED)
    L = kk.L_()
    Z = L["plaza"]
    PL = kk.PL()
    front = Z["front"]

    # --- the fronts' placement (plaza.js), recorded before the geometry so the atlas can be packed first
    rows = [
        {"row": lambda a, y, d: [-front + d, y, -a], "dir": lambda a, y, d: [d, y, -a], "from": -36, "to": 36},
        {"row": lambda a, y, d: [front - d, y, a], "dir": lambda a, y, d: [-d, y, a], "from": -36, "to": 36},
        {"row": lambda a, y, d: [-a, y, front - d], "dir": lambda a, y, d: [-a, y, -d], "from": -36, "to": 36, "palacio": True},
        {"row": lambda a, y, d: [a, y, -front + d], "dir": lambda a, y, d: [a, y, d], "from": -40, "to": 40, "gap": (-14.5, 14.5)},
    ]
    br2 = kk.rng(1528)
    fronts = []
    state = {"b": 0, "sign": 0}

    def building(x0, x1, h, R, palacio=False):
        w = x1 - x0
        c = WALLS[state["b"] % len(WALLS)]
        if palacio:
            o = {"wall": "#ECE6D8", "trim": "#9A2B1D", "arcade": True, "floor": 4.6, "span": 3.0}
        else:
            arcade = br2() < 0.75
            o = {"wall": c[0], "trim": c[1], "arcade": arcade, "floor": 3.9, "span": 3.2 + br2()}
        seed = 900 + state["b"]
        state["b"] += 1
        sign = None
        if not palacio and br2() < 0.7:
            k = state["sign"] % len(SIGNS)
            state["sign"] += 1
            sw = min(w * 0.7, 1.0 + len(SIGNS[k]) * 0.32)
            sx = (x0 + x1) / 2 + (br2() - 0.5) * (w - sw) * 0.6
            sign = {"word": k, "colour": (state["sign"] * 7) % len(SIGN_COLOURS), "x": sx, "w": sw, "y": PL + o["floor"] - 0.45}
        fronts.append({"x0": x0, "x1": x1, "h": h, "R": R, "o": o, "seed": seed, "sign": sign})

    for R in rows:
        a = R["from"]
        while a < R["to"] - 2:
            w = 7.5 + br2() * 6.5
            if R.get("palacio") and a < -13 and a + w > -13:
                w = -13 - a
            if R.get("palacio") and abs(a + 13) < 0.01:
                building(-13, 13, 11.5, R, True)
                a = 13
                continue
            gap = R.get("gap")
            if gap and a < gap[1] and a + w > gap[0]:
                if a < gap[0]:
                    h = 8 + br2() * 1.5
                    building(a, gap[0], h, R)
                a = gap[1]
                continue
            b = min(R["to"], a + w)
            h = 7.2 + br2() * 2.4
            building(a, b, h, R)
            a = b

    cells = facade_maps(ctx, fronts)

    # --- the geometry
    fronts_part = kk.KPart("Fronts")
    roofs = kk.KPart("Roofs")
    sides = kk.KPart("Sides")
    for i, f in enumerate(fronts):
        x0, x1, h, R = f["x0"], f["x1"], f["h"], f["R"]
        w = x1 - x0
        P, D = R["row"], R["dir"]
        out = D(0, 0, 1)
        uvf = cells[("front", i)]
        with fronts_part.slot(kk.FACADE_LIGHTS), fronts_part.using(uvf):
            fronts_part.quad_out([P(x0, PL, 0), P(x1, PL, 0), P(x1, PL + h, 0), P(x0, PL + h, 0)], [(0, 1), (1, 1), (1, 0), (0, 0)], out)
            # The cornice: a box 0.45 m tall and 0.25 m deep carrying the front's top band (its trim) forward.
            def proj(a, y):
                return (a - x0) / w, 1.0 - (y - PL) / h
            yb, yt, dd = PL + h - 0.45, PL + h, 0.25
            fronts_part.quad_out([P(x0, yb, dd), P(x1, yb, dd), P(x1, yt, dd), P(x0, yt, dd)],
                                 [proj(x0, yb), proj(x1, yb), proj(x1, yt), proj(x0, yt)], out)
            fronts_part.quad_out([P(x0, yt, 0), P(x1, yt, 0), P(x1, yt, dd), P(x0, yt, dd)],
                                 [proj(x0, yt), proj(x1, yt), proj(x1, yt - 0.01), proj(x0, yt - 0.01)], D(0, 1, 0))
            fronts_part.quad_out([P(x0, yb, 0), P(x1, yb, 0), P(x1, yb, dd), P(x0, yb, dd)],
                                 [proj(x0, yb), proj(x1, yb), proj(x1, yb + 0.01), proj(x0, yb + 0.01)], D(0, -1, 0))
            for xe, s in ((x0, -1), (x1, 1)):
                fronts_part.quad_out([P(xe, yb, 0), P(xe, yb, dd), P(xe, yt, dd), P(xe, yt, 0)],
                                     [proj(xe, yb), proj(xe + s * 0.01, yb), proj(xe + s * 0.01, yt), proj(xe, yt)], D(s, 0, 0))
        sign = f["sign"]
        if sign:
            sx, sw, sy = sign["x"], sign["w"], sign["y"]
            with fronts_part.slot(kk.FACADE_SIGN), fronts_part.using(cells[("sign", i)]):
                fronts_part.quad_out([P(sx - sw / 2, sy - 0.32, 0.12), P(sx + sw / 2, sy - 0.32, 0.12), P(sx + sw / 2, sy + 0.32, 0.12),
                                      P(sx - sw / 2, sy + 0.32, 0.12)], [(0, 1), (1, 1), (1, 0), (0, 0)], out)
        roofs.quad_out([P(x0 - 0.1, PL + h, 0.9), P(x1 + 0.1, PL + h, 0.9), P(x1 + 0.1, PL + h + 2.6, -5), P(x0 - 0.1, PL + h + 2.6, -5)],
                       [(0, 0), ((w + 0.2) / 1.4, 0), ((w + 0.2) / 1.4, 4.6), (0, 4.6)], [0, 1, 0])
        for xe in (x0, x1):
            sides.quad_out([P(xe, PL, 0), P(xe, PL, -10), P(xe, PL + h, -10), P(xe, PL + h, 0)],
                           [(0, h / 2), (5, h / 2), (5, 0), (0, 0)], D(-1 if xe < (x0 + x1) / 2 else 1, 0, 0))

    print(f"[KioscoPortales] {len(fronts)} fronts, {sum(1 for f in fronts if f['sign'])} signs")
    entries = [kk.export(ctx, fronts_part, "Fronts", BUDGETS["Fronts"]),
               kk.export(ctx, roofs, "Roofs", BUDGETS["Roofs"]),
               kk.export(ctx, sides, "Sides", BUDGETS["Sides"])]
    kk.write_sidecar(ctx, entries, "KioscoFacades")


# ---------------------------------------------------------------- maps


def facade_tex(w, h, o, seed, P):
    """plaza.js's facadeTex at P px a metre (its pixel sizes, drawn at 32 px a metre, scaled): (albedo sRGB canvas,
    emissive sRGB canvas)."""
    s = P / 32.0
    W, H = max(8, js_round(w * P)), max(8, js_round(h * P))
    al, em = kk.Canvas(W, H, o["wall"]), kk.Canvas(W, H, "#000000")
    r = kk.rng(seed)

    def Y(y):
        return H - y * P

    for _ in range(40):
        a = 0.03 + 0.05 * r()
        al.fill_rect(r() * W, Y(h), (4 + r() * 30) * s, (h * 0.3 + r() * h * 0.6) * P, "#000000", a)
    al.fill_rect(0, Y(0.6), W, 0.6 * P, o["trim"])
    al.fill_rect(0, Y(h), W, 0.45 * P, o["trim"])
    al.fill_rect(0, Y(o["floor"] + 0.3), W, 0.3 * P, o["trim"])
    bays = max(2, js_round(w / o["span"]))
    bw = w / bays
    for b in range(bays):
        x0 = b * bw
        cx = (x0 + bw / 2) * P
        if o["arcade"]:
            aw, top = bw * 0.72, o["floor"] - 0.6

            def arch(inset):
                rr = aw / 2 * P - inset
                return ([(cx - rr, Y(0)), (cx - rr, Y(top - aw / 2))] + kk.arc_points(cx, Y(top - aw / 2), rr, math.pi, 2 * math.pi, 24)
                        + [(cx + rr, Y(0))])
            al.fill_poly(arch(0.0), "#21160F")
            em.fill_poly(arch(3 * s), "#FFB45A" if r() < 0.85 else "#3A2A1A")
            em.fill_rect(cx - aw / 2 * P + 3 * s, Y(1.2), aw * P - 6 * s, 1.2 * P * 0.45, "#000000")
        else:
            al.fill_rect(cx - 0.6 * P, Y(2.5), 1.2 * P, 2.5 * P, "#2A1A10")
            if r() < 0.5:
                em.fill_rect(cx - 0.55 * P, Y(2.45), 1.1 * P, 2.4 * P, "#FFB45A")
        wy, ww, wh = o["floor"] + 0.9, min(1.25, bw * 0.45), 1.7
        al.fill_rect(cx - ww / 2 * P - 4 * s, Y(wy + wh) - 4 * s, ww * P + 8 * s, wh * P + 8 * s, "#3A2416")
        al.fill_rect(cx - ww / 2 * P, Y(wy + wh), ww * P, wh * P, "#120D0A")
        if r() < 0.55:
            em.fill_rect(cx - ww / 2 * P + 3 * s, Y(wy + wh) + 3 * s, ww * P - 6 * s, wh * P - 6 * s, "#FFC27A" if r() < 0.7 else "#FFE6C0")
        bx, bwid = cx - (ww / 2 + 0.25) * P, (ww + 0.5) * P
        al.fill_rect(bx, Y(wy + 0.05), bwid, 4 * s, "#2B1B11")
        al.fill_rect(bx, Y(wy + 0.95), bwid, 0.9 * P, "#2B1B11", 0.45)   # the balusters, as their average
        al.fill_rect(bx, Y(wy + 0.95), bwid, 3 * s, "#2B1B11")
    return al, em


def sign_tex(word, colour, width_m):
    """A sign's cell: its word in neon tube letters (in its colour, emissive) on a dark board."""
    W = max(32, js_round(SIGN_PX * width_m / 0.64))
    al, em = kk.Canvas(W, SIGN_PX, "#16110E"), kk.Canvas(W, SIGN_PX, "#000000")
    al.stroke([(1, 1), (W - 1, 1), (W - 1, SIGN_PX - 1), (1, SIGN_PX - 1)], 2.0, "#3A2E26", closed=True)
    hex_colour = kk.L_()["palette"][colour]
    kk.neon_text(em, word, 4, 4, W - 4, SIGN_PX - 4, hex_colour, width_frac=0.11)
    tube = np.clip(em.rgb.max(axis=2), 0.0, 1.0)
    al.paint(tube, np.array([0.85, 0.82, 0.78]), 0.5)   # the unlit glass of the tubes
    return al, em


def pack(sizes, size):
    """Shelf packing, tallest first: {key: (x, y)} or None when they don't fit."""
    order = sorted(sizes, key=lambda k: (-sizes[k][1], -sizes[k][0], str(k)))
    x = y = shelf = 0
    out = {}
    for k in order:
        w, h = sizes[k][0] + 2 * PAD, sizes[k][1] + 2 * PAD
        if w > size:
            return None
        if x + w > size:
            x, y, shelf = 0, y + shelf, 0
        if y + h > size:
            return None
        out[k] = (x + PAD, y + PAD)
        x += w
        shelf = max(shelf, h)
    return out


def facade_maps(ctx, fronts):
    """Draws every front and sign, packs them into KioscoFacades and returns each one's (u, v) -> atlas map."""
    density = 16.0
    while True:
        drawn = {}
        for i, f in enumerate(fronts):
            drawn[("front", i)] = facade_tex(f["x1"] - f["x0"], f["h"], f["o"], f["seed"], density)
            if f["sign"]:
                drawn[("sign", i)] = sign_tex(SIGNS[f["sign"]["word"]], SIGN_COLOURS[f["sign"]["colour"]], f["sign"]["w"])
        sizes = {k: (al.w, al.h) for k, (al, _) in drawn.items()}
        places = pack(sizes, MAP)
        if places is not None:
            break
        density *= 0.95
    print(f"[KioscoPortales] facade atlas at {density:.1f} px a metre")

    albedo = np.tile(np.array(kk.lin("#D8CDB8")), (MAP, MAP, 1))
    emissive = np.zeros((MAP, MAP, 3))
    recess = np.zeros((MAP, MAP))
    lights = np.zeros((MAP, MAP))
    maps = {}
    for k, (al, em) in drawn.items():
        x, y = places[k]
        a_lin, e_lin = al.linear(), em.linear()
        for target, src in ((albedo, a_lin), (emissive, e_lin)):
            target[y - PAD:y + al.h + PAD, x - PAD:x + al.w + PAD] = np.pad(src, ((PAD, PAD), (PAD, PAD), (0, 0)), mode="edge")
        lum = a_lin @ np.array([0.2126, 0.7152, 0.0722])
        recess[y - PAD:y + al.h + PAD, x - PAD:x + al.w + PAD] = np.pad(np.clip((0.02 - lum) / 0.02, 0, 1), PAD, mode="edge")
        if k[0] == "sign":
            lights[y - PAD:y + al.h + PAD, x - PAD:x + al.w + PAD] = np.pad(np.clip(e_lin.max(axis=2), 0, 1), PAD, mode="edge")
        e = 0.5 / MAP
        u0, v0 = x / MAP + e, y / MAP + e
        du, dv = al.w / MAP - 2 * e, al.h / MAP - 2 * e
        maps[k] = (lambda u0, v0, du, dv: (lambda u, v: (u0 + du * u, v0 + dv * v)))(u0, v0, du, dv)

    # Relief: arcades, doors and windows set back; the render's grain (smooth: beta 3); the sign tubes stand proud.
    texel = 1000.0 / density
    grain = kk.noise((MAP, MAP), SEED + 1, beta=3.0, low_cut=24.0)
    height = -120.0 * recess + 4.0 * (grain - 0.5) + 15.0 * lights
    albedo = albedo * (0.94 + 0.12 * (grain[..., None] - 0.5))
    albedo, occlusion = kk.surface_detail(height, (texel, texel), albedo, strength=0.5, wrap=False)
    roughness = np.clip(0.95 - 0.5 * lights - 0.1 * recess, 0.0, 1.0)
    kk.save_set(ctx, "KioscoFacades", albedo, height, occlusion, roughness, emissive=emissive, texel_mm=(texel, texel), wrap=False)
    return maps
