"""Tumba de Pakal's lid (PRD GM-30, Phase 15): the carved sarcophagus lid, 3.1 × 5.4 × 0.26 m, lifted 68° on hydraulic
struts in a steel cradle, its carving facing the player. The carving is its line drawing (ArtSource/Images/
pakal_lid_drawing.png, public domain by the project owner's ruling), turned into four glow zones as the standalone's
lidFromDrawing does: the drawing's frame found, its lines kept where they form strokes (the stipple's dots drop out),
each stroke given the figure its pixels fall in, the lines upscaled at their own widths and cut at mid-grey. The
figures the user marked glow jade: the World Tree with its serpent-headed branches (zone 2), Pakal (zone 1), the bowl
and the maw below him (zone 0); the frame and the ground glow rose (zone 3), jade's complement. No "ancient astronaut"
reading: the figures are the World Tree, Pakal and the maw of the underworld.

Texture set: PakalLid (1176 × 2048, clamped: the drawing on dark stone, the carving cut into the normal map; its Zones map
holds the four zones in r, g, b, a for NM_Lit _NM_ZONES).
Modules, all lightmapped: Lid (AR_PakalLid), LidBody (AR_PakalBasalt), Cradle (AR_PakalIndustrial: the cradle's hull
steel and hazard paint, the struts' brushed steel)."""

import math
import os

import bpy
import numpy as np

import _pakal as pk
import _selva as selva
import nm_blender as nm

INPUTS = ["ArtSource/Images/pakal_lid_drawing.png"]
SEED = 5105
LW, LH = 1176, 2048
MIN_AREA = 10
DRAWING = os.path.join(nm.REPO_ROOT, "ArtSource", "Images", "pakal_lid_drawing.png")

# crypt.js's LID_FIGURES: polygons in the drawing's pixels (495 × 788, y down) and their zones.
FIGURES_SIZE = (495, 788)
FIGURES = [
    (2, [(243, 112), (298, 112), (298, 198), (335, 202), (352, 226), (398, 226), (430, 212), (443, 262), (443, 352), (395, 352),
         (358, 306), (300, 306), (300, 345), (228, 345), (228, 306), (172, 306), (133, 352), (97, 352), (97, 262), (104, 212),
         (140, 226), (188, 226), (205, 202), (243, 198)]),
    (1, [(228, 345), (300, 345), (312, 358), (355, 360), (402, 374), (404, 420), (396, 496), (352, 494), (300, 490), (232, 496),
         (200, 500), (196, 536), (150, 536), (150, 490), (172, 440), (176, 405), (210, 394), (228, 380)]),
    (0, [(200, 500), (232, 496), (300, 490), (352, 494), (356, 540), (352, 690), (194, 690), (190, 540), (196, 536)]),
]
BUDGETS = {"Lid": 20, "LidBody": 200, "Cradle": 3000}


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    covers = lid_zones()
    lid_maps(ctx, covers)
    LD = L["lid"]
    tilt = math.radians(LD["tilt"])
    hw, t, length = LD["w"] * 0.5, LD["t"], LD["l"]
    pivot = LD["pivot"]

    lid = pk.Part("Lid")
    lid.push(pivot, pk.qx(tilt))
    lid.face([[-hw, t, 0.0], [hw, t, 0.0], [hw, t, -length], [-hw, t, -length]], [(0, 1), (1, 1), (1, 0), (0, 0)])
    lid.pop()

    body = pk.Part("LidBody", tile=1.5)
    body.push(pivot, pk.qx(tilt))
    body.box(-hw, 0.0, -length, hw, t, 0.0, skip=("+y",))
    for s in (-1, 1):
        body.box(s * hw - 0.02, t - 0.005, -length, s * hw + 0.02, t + 0.012, 0.0)
    body.pop()

    cradle = pk.Part("Cradle")
    cradle.push(pivot, pk.qx(tilt))
    for s in (-1, 1):
        cradle.tbox(min(s * (hw + 0.02), s * (hw + 0.2)), -0.12, -length + 0.2, max(s * (hw + 0.02), s * (hw + 0.2)), 0.32, -0.2, "hull")
        for zc in (-0.6, -2.7, -4.8):
            cradle.tbox(min(s * (hw - 0.12), s * (hw + 0.22)), t, zc - 0.12, max(s * (hw - 0.12), s * (hw + 0.22)), t + 0.1, zc + 0.12, "hull")
            cradle.tbox(min(s * (hw + 0.05), s * (hw + 0.24)), -0.2, zc - 0.14, max(s * (hw + 0.05), s * (hw + 0.24)), -0.1, zc + 0.14,
                        "hazard")
    cradle.tbox(-hw - 0.2, -0.3, -0.35, hw + 0.2, -0.1, -0.1, "hull")
    cradle.pop()

    def lid_point(x, y, z):
        c, s = math.cos(tilt), math.sin(tilt)
        return [pivot[0] + x, pivot[1] + y * c - z * s, pivot[2] + y * s + z * c]

    S = L["sarcophagus"]
    with cradle.band("brushed"):
        for s in (-1, 1):   # the struts under the pivot, from the plinth's top
            top = lid_point(s * (hw + 0.1), -0.3, -0.25)
            cradle.cyl([top[0], -0.15, top[2]], top, 0.09, 0.09, 12, caps=True)
        for s in (-1, 1):   # the hydraulic rams from the box's back to the lid's middle
            a, b = [s * 1.1, 0.45, S["z"] - 2.3], lid_point(s * 1.1, -0.05, -2.6)
            mid = [pk.lerp(a[k], b[k], 0.55) for k in range(3)]
            cradle.cyl(a, mid, 0.11, 0.11, 14, caps=True)
            cradle.cyl(mid, b, 0.06, 0.06, 12, caps=True)
    with cradle.band("hazard"):
        for s in (-1, 1):
            top = lid_point(s * (hw + 0.1), -0.3, -0.25)
            cradle.cyl([top[0], -0.15, top[2]], [top[0], 0.3, top[2]], 0.1, 0.1, 12)
            a, b = [s * 1.1, 0.45, S["z"] - 2.3], lid_point(s * 1.1, -0.05, -2.6)
            cradle.cyl(a, [pk.lerp(a[k], b[k], 0.12) for k in range(3)], 0.125, 0.125, 14)

    entries = [pk.export(ctx, lid, "Lid", BUDGETS["Lid"]), pk.export(ctx, body, "LidBody", BUDGETS["LidBody"]),
               pk.export(ctx, cradle, "Cradle", BUDGETS["Cradle"])]
    selva.write_sidecar(ctx, "PakalLid", entries)


# ---------------------------------------------------------------- the drawing → four zones (crypt.js's lidFromDrawing)

def load_dark():
    """The drawing's darkness (1 − luminance) on white, canvas rows (row 0 at the top)."""
    image = bpy.data.images.load(DRAWING, check_existing=False)
    w, h = image.size
    px = np.empty(w * h * 4, dtype=np.float32)
    image.pixels.foreach_get(px)
    bpy.data.images.remove(image)
    px = px.reshape(h, w, 4)[::-1]
    alpha = px[..., 3:4]
    rgb = px[..., :3] * alpha + (1.0 - alpha)
    return 1.0 - (0.3 * rgb[..., 0] + 0.59 * rgb[..., 1] + 0.11 * rgb[..., 2])


def frame(dark):
    """The lid's outer frame: the outermost long line near each edge (the scale bar at the far left skipped)."""
    h, w = dark.shape
    cols, rows = (dark > 0.5).sum(axis=0), (dark > 0.5).sum(axis=1)

    def edge(start, stop, counts, n):
        step = 1 if start < stop else -1
        for k in range(start, stop, step):
            if counts[k] > 0.5 * n:
                return k
        return start

    return (edge(round(w * 0.05), round(w * 0.2), cols, h), edge(w - 1, round(w * 0.8), cols, h),
            edge(0, round(h * 0.06), rows, w), edge(h - 1, round(h * 0.94), rows, w))


def figure_map(w, h):
    """1 + the figure zone at each drawing pixel (0 outside every figure), by the even-odd rule."""
    fx = (np.arange(w) + 0.0) * FIGURES_SIZE[0] / w
    fy = (np.arange(h) + 0.0) * FIGURES_SIZE[1] / h
    x, y = np.meshgrid(fx, fy)
    out = np.zeros((h, w), dtype=np.int32)
    for zone, poly in FIGURES:
        inside = np.zeros((h, w), dtype=bool)
        for (ax, ay), (bx, by) in zip(poly, poly[-1:] + poly[:-1]):
            crosses = (ay > y) != (by > y)
            xi = (bx - ax) * (y - ay) / np.where(by == ay, 1e-9, by - ay) + ax
            inside ^= crosses & (x < xi)
        out = np.where((out == 0) & inside, zone + 1, out)
    return out


def components(binary):
    """8-connected components of a boolean image: a list of flat index arrays."""
    h, w = binary.shape
    flat = binary.ravel()
    seen = np.zeros(flat.shape, dtype=bool)
    result = []
    for start in np.flatnonzero(flat):
        if seen[start]:
            continue
        seen[start] = True
        stack, members = [start], []
        while stack:
            j = stack.pop()
            members.append(j)
            y, x = divmod(j, w)
            for dy in (-1, 0, 1):
                yy = y + dy
                if yy < 0 or yy >= h:
                    continue
                for dx in (-1, 0, 1):
                    xx = x + dx
                    if xx < 0 or xx >= w:
                        continue
                    k = yy * w + xx
                    if flat[k] and not seen[k]:
                        seen[k] = True
                        stack.append(k)
        result.append(np.array(members))
    return result


def shifted(a, dy, dx):
    out = np.zeros_like(a)
    h, w = a.shape
    out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = a[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
    return out


def resize(image, width, height):
    """A smooth (bilinear) resize of a 2D array to (height, width), sampling pixel centres."""
    h, w = image.shape
    xs = (np.arange(width) + 0.5) * w / width - 0.5
    ys = (np.arange(height) + 0.5) * h / height - 0.5
    rows = np.array([np.interp(xs, np.arange(w), image[r]) for r in range(h)])
    return np.array([np.interp(ys, np.arange(h), rows[:, c]) for c in range(width)]).T


def lid_zones():
    """Four coverages (LH, LW) in canvas rows: zones 0–2 the figures, 3 the frame and ground."""
    dark = load_dark()
    h, w = dark.shape
    x0, x1, y0, y1 = frame(dark)
    crop = dark[y0:y1 + 1, x0:x1 + 1]
    ch, cw = crop.shape
    binary = crop > 0.42
    figures = figure_map(w, h)[y0:y1 + 1, x0:x1 + 1]
    keep = np.zeros(ch * cw, dtype=bool)
    fig = np.zeros(ch * cw, dtype=np.int32)
    at_all = figures.ravel()
    for members in components(binary):
        if len(members) < MIN_AREA:
            continue
        at = at_all[members]
        votes = np.bincount(at, minlength=4)
        best = int(np.argmax(votes))
        whole = len(members) < 2500 or votes[best] > 0.85 * len(members)
        keep[members] = True
        fig[members] = best if whole else at
    keep, fig = keep.reshape(ch, cw), fig.reshape(ch, cw)
    # Each line's figure spreads two pixels past it, so the smoothed line keeps its colour to the edge.
    has = keep.copy()
    for _ in range(2):
        h0, f0 = has.copy(), fig.copy()
        any_near = np.zeros_like(h0)
        best = np.zeros_like(f0)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                sh, sf = shifted(h0, dy, dx), shifted(f0, dy, dx)
                any_near |= sh
                best = np.maximum(best, np.where(sh, sf, 0))
        new = ~h0 & any_near
        has[new] = True
        fig[new] = best[new]
    # The drawing's own grey where a kept line is within a pixel, upscaled smoothly and cut at mid-grey.
    near = np.zeros_like(keep)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            near |= shifted(keep, dy, dx)
    small = np.where(near, crop, 0.0)
    up = resize(small, LW, LH)
    m = pk.smoothstep(0.3, 0.55, up)
    fy = np.minimum(ch - 1, (np.arange(LH) * ch // LH))
    fx = np.minimum(cw - 1, (np.arange(LW) * cw // LW))
    zone = fig[np.ix_(fy, fx)]
    zone = np.where(zone == 0, 4, zone) - 1
    return [np.where(zone == k, m, 0.0) for k in range(4)]


def lid_maps(ctx, covers):
    """The carved slab (crypt.js's lid set): dark stone, the lines cut in and paler where carved."""
    carve = np.maximum.reduce(covers)
    noise = pk.fbm((LH, LW), (6, 11), 77, octaves=4)
    k = 0.8 + 0.4 * noise
    albedo = np.stack([0.1 * k * (1 - 0.6 * carve), 0.115 * k * (1 - 0.5 * carve), 0.1 * k * (1 - 0.55 * carve)], axis=2)
    height = (0.25 * noise - 0.9 * carve) * 5.0
    # The slab's stone (the texture-quality pass, from its own generator): a faint crystalline speckle and calcite veins
    # in the relief, the flat polished smoother than the cut lines, whose floors hold shadow (the occlusion). The albedo
    # stays as it was but for the speckle: paler cut lines or veins average with the lines' glow into a pink wash from
    # the deck.
    detail = np.random.default_rng(SEED + 1)
    speckle = selva.spectral_noise((LH, LW), detail, beta=0.4, low_cut=300.0)
    vein_field = selva.spectral_noise((LH, LW), detail, beta=2.4, low_cut=3.0)
    vein = np.power(1.0 - np.minimum(1.0, np.abs(vein_field - 0.5) * 18.0), 4) * (1.0 - carve)
    albedo = albedo * (0.97 + 0.06 * speckle[..., None])
    height = height + 0.15 * speckle + 0.3 * vein
    relief = selva.occlusion(height, (1.0, 1.0), radii_mm=(2.0, 6.0, 18.0), strength=0.6, wrap=False)
    orm = np.stack([np.minimum(1.0 - 0.5 * carve, relief), 0.42 + 0.2 * noise + 0.25 * carve - 0.08 * vein,
                    np.zeros_like(carve)], axis=2)
    pk.save_canvas(ctx, "PakalLid", "Albedo", albedo)
    selva.save_map(ctx, "PakalLid", "Normal", selva.normal_map(height, (1.0, 1.0), wrap=False))
    pk.save_canvas(ctx, "PakalLid", "ORM", orm)
    pk.save_canvas(ctx, "PakalLid", "Zones", np.stack(covers, axis=2))
    pk.save_canvas(ctx, "PakalLid", "Emissive", np.zeros((8, 8)))
