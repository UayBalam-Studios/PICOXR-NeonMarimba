"""Tumba de Pakal's sarcophagus (PRD GM-30, Phase 15), after the standalone's: three stepped stone tiers, the open
basalt box on top, inside it a matte bed of cinnabar powder under a laser grid (the user found glowing cinnabar too
like lava), a neon line round the box's rim and a strip under its front edge, the Long Count plaque of Pakal's death
on its front (9.12.11.5.18 6 Etz'nab' 11 Yax; its words are TextMeshPro in Unity), and the scan bar with its sheet of
light that sweeps the bed (Phase 16 moves it).

Texture set: PakalCinnabar (the powder: dark red grains; its emissive map is the faint powder and the laser grid with
its cross marks, 1.6 m per repeat, lit cinnabar on rms's safe channel).
Modules: Tiers (AR_PakalStone), Box (AR_PakalBasalt), Bed (AR_PakalCinnabar), Plaque (AR_PakalSigns slot 1: rms),
Neon (AR_PakalLines slot 2: onset), all lightmapped; ScanSheet (NM_Glow, not lightmapped, built round its own pivot; its
anchor is where it stands: the bed's middle at the powder's height)."""

import numpy as np

import _pakal as pk
import _selva as selva
import nm_blender as nm

SEED = 5104
BED_MAP = 512
BUDGETS = {"Tiers": 200, "Box": 300, "Bed": 50, "Plaque": 10, "Neon": 200, "ScanSheet": 50}


def build(ctx):
    nm.reset_scene(SEED)
    L = pk.L_()
    S = L["sarcophagus"]
    bed_maps(ctx)
    bx, bz, by0, by1 = S["box"]
    wt = S["wall"]
    z = S["z"]

    tiers = pk.Part("Tiers", tile=2.0)
    for hx, hz, y0, y1 in S["tiers"]:
        tiers.box(-hx, y0, z - hz, hx, y1, z + hz, skip=("-y",))

    box = pk.Part("Box", tile=1.5)
    box.box(-bx, by0, z - bz, bx, by1, z - bz + wt, skip=("-y",))
    box.box(-bx, by0, z + bz - wt, bx, by1, z + bz, skip=("-y",))
    box.box(-bx, by0, z - bz + wt, -bx + wt, by1, z + bz - wt, skip=("-y", "+z", "-z"))
    box.box(bx - wt, by0, z - bz + wt, bx, by1, z + bz - wt, skip=("-y", "+z", "-z"))

    # The powder bed 0.42 m under the rim, its walls lining the box inside (UVs at the grid's 1.6 m).
    bed = pk.Part("Bed")
    ix, iz0, iz1, py = bx - wt, z - bz + wt, z + bz - wt, by1 - 0.42
    t = 1.6
    bed.face([[-ix, py, iz1], [ix, py, iz1], [ix, py, iz0], [-ix, py, iz0]],
             [(-ix / t, iz1 / t), (ix / t, iz1 / t), (ix / t, iz0 / t), (-ix / t, iz0 / t)])
    for s in (-1, 1):
        x = s * (ix - 0.001)
        pts = [[x, py, iz0], [x, py, iz1], [x, by1 - 0.05, iz1], [x, by1 - 0.05, iz0]]
        bed.face(pts, [(q[2] / t, q[1] / t) for q in pts], facing=[-s, 0, 0])
        zz = iz0 + 0.001 if s < 0 else iz1 - 0.001
        pts = [[-ix, py, zz], [ix, py, zz], [ix, by1 - 0.05, zz], [-ix, by1 - 0.05, zz]]
        bed.face(pts, [(q[0] / t, q[1] / t) for q in pts], facing=[0, 0, -s])

    plaque = pk.Part("Plaque", uv=pk.sign_uv("longcount"))
    lcz = z + bz + 0.004
    with plaque.slot(pk.SLOT1):
        plaque.face([[-0.8, by0 + 0.1, lcz], [0.8, by0 + 0.1, lcz], [0.8, by0 + 0.9, lcz], [-0.8, by0 + 0.9, lcz]],
                    [(0, 1), (1, 1), (1, 0), (0, 0)])

    neon = pk.Part("Neon", uv=pk.led_uv())
    with neon.slot(pk.SLOT2):
        strip(neon, [-bx - 0.02, by1 - 0.06, z + bz + 0.001], [bx + 0.02, by1 - 0.06, z + bz + 0.001], [0, 0, 1], 0.03)
        y = by1 - 0.012
        for a, b, facing in (([-ix, y, iz0], [-ix, y, iz1], [1, 0, 0]), ([ix, y, iz1], [ix, y, iz0], [-1, 0, 0]),
                             ([ix, y, iz0], [-ix, y, iz0], [0, 0, 1]), ([-ix, y, iz1], [ix, y, iz1], [0, 0, -1])):
            strip(neon, [a[0] + facing[0] * 0.002, a[1], a[2] + facing[2] * 0.002],
                  [b[0] + facing[0] * 0.002, b[1], b[2] + facing[2] * 0.002], facing, 0.016)

    # The scan bar and its sheet, round the bed's middle at the powder (Unity moves it along z in Phase 16).
    scan = pk.Part("ScanSheet", glow=True)
    scan.box(-ix + 0.02, 0.004, -0.006, ix - 0.02, 0.016, 0.006)
    scan.face([[-ix + 0.02, 0.01, 0.0], [ix - 0.02, 0.01, 0.0], [ix - 0.02, 0.34, 0.0], [-ix + 0.02, 0.34, 0.0]],
              [(0, 0), (1, 0), (1, 1), (0, 1)])

    entries = [pk.export(ctx, tiers, "Tiers", BUDGETS["Tiers"]), pk.export(ctx, box, "Box", BUDGETS["Box"]),
               pk.export(ctx, bed, "Bed", BUDGETS["Bed"]), pk.export(ctx, plaque, "Plaque", BUDGETS["Plaque"]),
               pk.export(ctx, neon, "Neon", BUDGETS["Neon"]),
               pk.export(ctx, scan, "ScanSheet", BUDGETS["ScanSheet"], lightmapped=False, anchors=[[0.0, py, z]])]
    selva.write_sidecar(ctx, "PakalCinnabar", entries)


def strip(p, a, b, facing, height):
    """An LED strip from a to b, `height` tall, facing `facing`; u in metres along."""
    length = sum((b[k] - a[k]) ** 2 for k in range(3)) ** 0.5
    h = height * 0.5
    p.face([[a[0], a[1] - h, a[2]], [b[0], b[1] - h, b[2]], [b[0], b[1] + h, b[2]], [a[0], a[1] + h, a[2]]],
           [(0, 0), (length, 0), (length, 1), (0, 1)], facing=facing)


def bed_maps(ctx):
    """Cinnabar powder (crypt.js's grains) and, in the emissive map, the powder's faint glow under the laser grid: lines
    every 20 cm with a cross at each cell's middle (the standalone's 256 px grid of 8 cells over 1.6 m)."""
    n = BED_MAP
    grain = pk.fbm((n, n), (24, 24), 41, octaves=4, gain=0.6)
    k = 0.7 + 0.6 * grain
    albedo = np.stack([0.2 * k, 0.03 * k, 0.022 * k], axis=2)
    cell = n / 8.0
    yy, xx = np.mgrid[0:n, 0:n] + 0.5
    fx, fy = np.mod(xx, cell), np.mod(yy, cell)
    line = np.maximum(np.clip(1.5 - np.minimum(fx, cell - fx) * 1.4, 0, 1), np.clip(1.5 - np.minimum(fy, cell - fy) * 1.4, 0, 1))
    cx, cy = np.abs(fx - cell * 0.5), np.abs(fy - cell * 0.5)
    cross = ((cx < 3.0) & (cy < 0.9)) | ((cy < 3.0) & (cx < 0.9))
    glow = np.maximum(0.22 * k / 1.3, np.maximum(line, cross.astype(float)))
    # Clumps in the powder and the odd glinting crystal of cinnabar (the texture-quality pass, its own generator).
    detail = np.random.default_rng(SEED + 1)
    f1, _, clump_id = selva.cells((n, n), (48, 48), detail)
    clumps = (1.0 - selva.smoothstep(0.1, 0.45, f1)) * (selva.ids_random(clump_id, detail) < 0.3)
    glint = selva.smoothstep(0.86, 0.95, selva.spectral_noise((n, n), detail, beta=0.3, low_cut=150.0))
    albedo = albedo * (1.0 - 0.25 * clumps)[..., None] + glint[..., None] * np.array([0.12, 0.02, 0.015])
    height = grain * 2.0 + 1.2 * clumps
    occlusion = selva.occlusion(height, (1600.0 / n,) * 2, radii_mm=(8.0, 24.0), strength=0.6)
    orm = np.stack([occlusion, 0.95 - 0.5 * glint, np.zeros((n, n))], axis=2)
    selva.save_map(ctx, "PakalCinnabar", "Albedo", albedo)
    selva.save_map(ctx, "PakalCinnabar", "Normal", selva.normal_map(height, (1600.0 / n,) * 2))
    selva.save_map(ctx, "PakalCinnabar", "ORM", orm)
    selva.save_map(ctx, "PakalCinnabar", "Emissive", glow)
