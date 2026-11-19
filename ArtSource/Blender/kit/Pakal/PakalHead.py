"""Pakal's stucco head (PRD GM-30, Phase 15): the portrait found under his sarcophagus in 1952, modelled from the museum's
photographs (head/pakal_head.py; no scan is used), on its plinth by the dais 1.3× life, facing the marimba.

The model's parts are decimated one by one to the same share of their triangles (each keeps at least 48; the grooved reliefs three times the share), so the game
mesh comes to about 24k (its 54 parts' open edges stop the collapse short of the 18k it aims at) with the face, the band, the locks and the leaves all keeping their shape: one collapse over the
joined mesh keeps the many small parts' open edges and spends the budget's cuts on the face. It's shaded by its own
smooth normals like the standalone's model. Its ambient occlusion is baked on itself (the parts overlap, so rays cast
from one part land on another), and the albedo is old stucco from it, pale where it's open and dusty in the grooves and
creases (the standalone's stucco colour), with a faint mottling. It's probe-lit, not lightmapped: the overlapping parts
would leave lightmap texels inside one another, black.

Texture set: PakalHead (1024²; a flat normal map). Module: Head (AR_PakalHead), probe-lit, at its own origin (the chin's underside at
y = 0, the ear canal at z = 0, the face toward the standalone's +Z, Unity −Z, metres at life size); its anchor is where
Unity stands it (on the plinth's rod; Unity turns it by the bust's yaw and scales it 1.3×)."""

import math

import bpy
import numpy as np

import _pakal as pk
import _selva as selva
import nm_blender as nm
import pakal_head as model

DEPENDS = ["Pakal/head/pakal_head.py"]
SEED = 5116
MAP = 1024
LOW_TRIS = 18000
MIN_PART_TRIS = 48
# The grooved, stepped reliefs (the locks, the crown, the tassel) fan into slivers at the others' share: they get three times it.
RELIEFS = ("Fringe_", "SideHair_", "Crown_", "BackHair_", "Tassel")
BUDGET = 26000


def build(ctx):
    scene = nm.reset_scene(SEED)
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.light_settings.distance = 0.03
    model.TRIM_SUNKEN = True
    model.build(export_glb=False)
    parts = list(model.collection().objects)
    counts = [sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in parts]
    weights = [3.0 if ob.name.startswith(RELIEFS) else 1.0 for ob in parts]

    def total(share):
        return sum(max(min(n, MIN_PART_TRIS), min(n, n * share * w)) for n, w in zip(counts, weights))

    lo, hi = 0.0, 1.0
    for _ in range(40):   # the share that brings the parts to LOW_TRIS
        mid = (lo + hi) * 0.5
        lo, hi = (mid, hi) if total(mid) <= LOW_TRIS else (lo, mid)
    for ob, n, w in zip(parts, counts, weights):
        model.decimate(ob, max(min(n, MIN_PART_TRIS), min(n, n * lo * w)))
    for _ in range(3):   # a collapse stops short of its target (open edges): scale every part down by what's left
        now = [sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in parts]
        if sum(now) <= LOW_TRIS * 1.08:
            break
        scale = LOW_TRIS / sum(now)
        for ob, n in zip(parts, now):
            if n > MIN_PART_TRIS:
                model.decimate(ob, max(MIN_PART_TRIS, n * scale))
    low = model.joined(f"{ctx.asset}_Head")
    nm.unwrap(low, island_margin=0.01)

    target_material = bpy.data.materials.new(f"{ctx.asset}_Target")
    tg = nm.NodeGraph(target_material)
    target = tg.target(None)
    low.data.materials.append(target_material)

    scene.cycles.samples = 64
    ao = nm.new_image(f"{ctx.asset}_AO", MAP, MAP, data=True)
    target.image = ao
    tg.nodes.active = target
    nm.bake(low, "AO")
    occlusion = np.empty(MAP * MAP * 4, dtype=np.float32)
    ao.pixels.foreach_get(occlusion)
    occlusion = np.clip(occlusion.reshape(MAP, MAP, 4)[..., 0], 0.0, 1.0) ** 0.8

    stucco, dust = np.array(model.STUCCO), np.array(model.DUST)
    mottle = 0.93 + 0.07 * (pk.fbm((MAP, MAP), (24, 24), SEED, octaves=3) - 0.5) * 2.0
    albedo = (dust + (stucco - dust) * occlusion[..., None]) * (mottle * (0.6 + 0.4 * occlusion))[..., None]
    # The stucco's surface (the texture-quality pass): fine lime grain and pinhole pores, as a normal map (isotropic and
    # fine, so the Smart UV islands' seams don't show), the pores a touch darker; the open surfaces a little smoother
    # where hands and the plaster float passed.
    detail = np.random.default_rng(SEED + 1)
    lime = selva.spectral_noise((MAP, MAP), detail, beta=1.2, low_cut=80.0)
    f1, _, pore_id = selva.cells((MAP, MAP), (220, 220), detail)
    pores = (1.0 - selva.smoothstep(0.08, 0.2, f1)) * (selva.ids_random(pore_id, detail) < 0.12)
    albedo = albedo * (1.0 - 0.25 * pores[..., None]) * (0.97 + 0.06 * lime[..., None])
    relief = 0.25 * lime - 0.6 * pores
    roughness = np.clip(0.88 + 0.05 * (lime - 0.5) - 0.08 * occlusion * selva.smoothstep(0.5, 0.75, mottle * 7.0 - 6.0),
                        0.05, 1.0)
    selva.save_map(ctx, "PakalHead", "Albedo", albedo)
    selva.save_map(ctx, "PakalHead", "Normal", selva.normal_map(relief, (0.5, 0.5), wrap=False))
    selva.save_map(ctx, "PakalHead", "ORM", np.stack([occlusion * (1.0 - 0.2 * pores), roughness, np.zeros((MAP, MAP))], axis=2))
    selva.save_map(ctx, "PakalHead", "Emissive", np.zeros((8, 8)))

    low.data.materials.clear()
    L = pk.L_()
    B, C = L["bust"], L["crypt"]
    yaw, s = B["yaw"], B["scale"]
    x, y, z = 0.0, B["plinth"] + 0.07 + 0.032 * s, -0.018 * s
    anchor = [B["at"][0] + x * math.cos(yaw) + z * math.sin(yaw), C["floor"] + y, B["at"][1] - x * math.sin(yaw) + z * math.cos(yaw)]
    mesh, triangles = selva.export_module(ctx, low, "Head")
    print(f"[PakalHead] Head: {triangles} triangles from {sum(counts)} ({len(parts)} parts at {lo:.3f}); reliefs "
          f"{sum(n for n, w in zip(counts, weights) if w > 1)}")
    selva.write_sidecar(ctx, "PakalHead", [selva.module_entry("Head", mesh, triangles, BUDGET, is_static=False,
                                                                anchors=[pk.to_blender(anchor)])])
