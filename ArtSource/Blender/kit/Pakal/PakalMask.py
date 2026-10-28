"""Tumba de Pakal's jade mask (PRD GM-30, GM-19, Phase 15): Pakal's death mask as a hologram of jade tiles, 3 m tall,
above the lid, after the standalone's: its face's depth field (maskDepth), the tiles staggered row by row, each turned
to the face's slope; shell eyes, ear spools with their pendants; a projector over it and a cone of light down to it.

GM-19: the tiles stand in twelve pitch-class columns, C on the viewer's left to B on the right, like the bars (the
standalone scatters them at random). Each tile's pitch class goes to its UV1.x as a channel (8 + pc) for NM_Glow's
per-vertex channel; PitchLean lights it jade, leaning to its note's colour as the note sounds, 45 % outside the
highlighted scale (GM-28).

Modules, built round the mask's pivot (its front at the standalone's +Z, Unity −Z: toward the player), not lightmapped
(Phase 16 floats them): Tiles (AR_PakalMaskTiles), Shell (AR_PakalMaskShell: onset), Spools (AR_PakalMaskSpools: click),
Holo (AR_PakalHolo: mid); anchor 0 the pivot. Projector (AR_PakalIndustrial), in place and lightmapped."""

import math

import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5111
BUDGETS = {"Tiles": 4000, "Shell": 400, "Spools": 600, "Holo": 200, "Projector": 400}
TILE, GAP = 0.072, 0.012


def mask_depth(x, y):
    """crypt.js's maskDepth: the face's depth toward the viewer at (x, y) (m, before scaling), or None outside it."""
    sx = 1.0 - 0.32 * pk.smooth(-0.25, -1.2, y) if y < -0.25 else 1.0
    ax, ay = abs(x) / (0.9 * sx), abs(y - 0.02) / 1.24
    if ax ** 2.3 + ay ** 2.3 > 1.0:
        return None

    def g(cx, cy, rx, ry):
        return math.exp(-(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2))

    z = 0.36 * math.sqrt(max(0.0, 1 - ax * ax * 0.92)) * math.sqrt(max(0.0, 1 - ay * ay * 0.55))
    z += 0.2 * math.exp(-((x / 0.11) ** 2)) * pk.smooth(0.5, 0.35, y) * pk.smooth(-0.3, -0.12, y) + 0.1 * g(0, -0.2, 0.13, 0.08)
    z += 0.07 * math.exp(-(((y - 0.47) / 0.07) ** 2)) * pk.smooth(0.75, 0.55, abs(x))
    for s in (-1, 1):
        z -= 0.11 * g(s * 0.36, 0.27, 0.22, 0.11)
        z += 0.05 * g(s * 0.44, -0.08, 0.2, 0.16)
    z += 0.05 * g(0, -0.47, 0.26, 0.05) + 0.045 * g(0, -0.62, 0.2, 0.05) - 0.05 * g(0, -0.545, 0.25, 0.02) + 0.04 * g(0, -0.92, 0.24, 0.13)
    return z


def depth_or(x, y, default):
    z = mask_depth(x, y)
    return default if z is None else z


def in_eye(x, y):
    ex, ey = (abs(x) - 0.36) / 0.165, (y - 0.27) / 0.07
    return abs(ex) < 1 and ex * ex + ey * ey * (1 + 0.6 * ex) < 1


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    MK = L["mask"]
    scale = MK["height"] / 2.5
    rng = __import__("random").Random(683)
    tiles = pk.Part("Tiles", channel_layer=True, glow=True)
    row = 0
    while True:
        y = -1.24 + row * TILE
        if y > 1.24:
            break
        for col in range(-16, 17):
            x = col * TILE + (TILE * 0.5 if row % 2 else 0.0) + (rng.random() - 0.5) * 0.01
            yy = y + (rng.random() - 0.5) * 0.01
            z = mask_depth(x, yy)
            if z is None or in_eye(x, yy) or (abs(yy + 0.545) < 0.022 and abs(x) < 0.24):
                continue
            dzx = depth_or(x + 0.01, yy, z) - depth_or(x - 0.01, yy, z)
            dzy = depth_or(x, yy + 0.01, z) - depth_or(x, yy - 0.01, z)
            normal = pk.vnorm([-dzx / 0.02, -dzy / 0.02, 1.0])
            ax = pk.vnorm(pk.vcross([0, 1, 0], normal))
            ay = pk.vcross(normal, ax)
            h = (TILE - GAP) * 0.5
            c = [x * scale, yy * scale, z * scale]

            def P(a, b):
                return pk.vadd(c, pk.vadd(pk.vscale(ax, a * scale), pk.vscale(ay, b * scale)))

            pc = min(11, max(0, int((x + 0.9) / 1.8 * 12)))
            tiles.channel = 8.0 + pc
            tiles.face([P(-h, -h), P(h, -h), P(h, h), P(-h, h)], [(0, 0), (1, 0), (1, 1), (0, 1)], facing=normal)
        row += 1

    shell, spools = pk.Part("Shell", glow=True), pk.Part("Spools", glow=True)
    for s in (-1, 1):
        ex, ey, n = s * 0.36, 0.27, 40
        inner, outer = [], []
        for j in range(n + 1):
            a = pk.TAU * j / n
            ca, sa = math.cos(a), math.sin(a)
            r = 0.05
            while r < 0.3 and in_eye(ex + ca * r, ey + sa * r):
                r += 0.004
            zi = depth_or(ex + ca * 0.045, ey + sa * 0.045, 0.2) - 0.02
            zo = depth_or(ex + ca * r, ey + sa * r, 0.2) - 0.015
            inner.append([(ex + ca * 0.045) * scale, (ey + sa * 0.045) * scale, zi * scale])
            outer.append([(ex + ca * r) * scale, (ey + sa * r) * scale, zo * scale])
        shell.grid([inner, outer], [[(0, 0)] * (n + 1), [(1, 1)] * (n + 1)], [[[0, 0, 1]] * n, [[0, 0, 1]] * n])
        spools.push([s * 0.98 * scale, 0.1 * scale, 0.02 * scale], pk.qy(s * 0.5))
        spools.ring(0.07 * scale, 0.2 * scale, 32).ring(0.22 * scale, 0.24 * scale, 32)
        spools.pop()
        spools.octa([s * 0.98 * scale, -0.22 * scale, 0.02 * scale], 0.05 * scale, (0.5, 0.5))
        spools.octa([s * 0.98 * scale, -0.36 * scale, 0.02 * scale], 0.035 * scale, (0.5, 0.5))

    proj_y = 11.4 - MK["at"][1]
    holo = pk.Part("Holo", glow=True)
    holo.cyl([0.0, proj_y + 0.24, 0.0], [0.0, -1.35 * scale, 0.2], 0.42, 1.55 * scale, 32, around=True)
    projector = pk.Part("Projector")
    projector.push(MK["at"])
    with projector.band("hull"):
        projector.cyl([0.0, proj_y + 0.25, 0.0], [0.0, proj_y + 0.6, 0.0], 0.5, 0.35, 24, caps=True)
    with projector.band("galvanized"):
        projector.cyl([0.0, proj_y + 0.6, 0.0], [0.0, proj_y + 2.8, 0.0], 0.05, 0.05, 8)
    projector.pop()

    at = [MK["at"]]
    entries = [pk.export(ctx, tiles, "Tiles", BUDGETS["Tiles"], lightmapped=False, anchors=at),
               pk.export(ctx, shell, "Shell", BUDGETS["Shell"], lightmapped=False, anchors=at),
               pk.export(ctx, spools, "Spools", BUDGETS["Spools"], lightmapped=False, anchors=at),
               pk.export(ctx, holo, "Holo", BUDGETS["Holo"], lightmapped=False, anchors=at),
               pk.export(ctx, projector, "Projector", BUDGETS["Projector"])]
    selva.write_sidecar(ctx, "PakalMask", entries)
