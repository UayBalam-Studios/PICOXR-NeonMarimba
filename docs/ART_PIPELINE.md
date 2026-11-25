# Art pipeline (Blender + Blender Lab MCP)

How Neon Marimba's art is made: every mesh and texture comes from a Python build script run by Blender 5.2 LTS, is
exported to `Assets/Art/`, and is turned into reactive Unity assets by Editor code. Spec: [PRD.md](PRD.md) §5.7.

## Setup (once per machine)

1. Install **Blender 5.2 LTS** to `C:\Program Files\Blender Foundation\Blender 5.2\` (the path in `CLAUDE.md` and
   `.mcp.json`; change both if yours differs).
2. In Blender: *Edit › Preferences › Get Extensions*, enable the **Blender Lab** repository (lab.blender.org) and
   install **Blender MCP** (add-on 1.0.3). Leave its **auto-start off**.
3. Install [uv](https://docs.astral.sh/uv/) (`uvx` on PATH). Claude Code launches the MCP server from `.mcp.json`:

   ```
   uvx --from "git+https://projects.blender.org/lab/blender_mcp.git@v1.0.3#subdirectory=mcp" blender-mcp
   ```

   Never run `uvx blender-mcp`: the PyPI package of that name is an unrelated community server.
4. Restart Claude Code after the first checkout so it loads the `blender` server.

Verified on 2026-10-22: tag v1.0.3, server package 1.0.3 (MCP protocol 2025-06-18), 26 tools:
`execute_blender_code`, `get_objects_summary`, `get_object_detail_summary`, `get_python_api_docs`,
`search_api_docs`, `search_manual_docs`, `get_screenshot_of_area_as_image`, `get_screenshot_of_window_as_image`,
`get_screenshot_of_window_as_json`, `render_thumbnail_to_path`, `render_viewport_to_path`, the
`get_blendfile_summary_*` family, the `jump_to_*` helpers and the `*_for_cli` variants (which run Blender in the
background from `BLENDER_PATH`).

## Using the MCP

- **Start the server per session.** In Blender: the Blender MCP panel › *Start*. It listens on `localhost:9876` only.
- **Look up before you call.** `search_api_docs` / `get_python_api_docs` for every bpy API a script uses.
- **Author in the open Blender** with `execute_blender_code`, inspect with `get_objects_summary`, review with
  `render_thumbnail_to_path` or a screenshot.
- **Save the result into the asset's build script.** Nothing ships from a hand-edited `.blend`; `.blend` files and
  renders are git-ignored.
- **Security.** The server runs generated Python in Blender without guards. Save open work before running code. Build
  scripts touch only `ArtSource/` and `Assets/Art/`, make no network calls and start no other programs.

## Layout

```
ArtSource/Blender/
  build_all.py            entry point: builds what changed, exports, updates the manifest
  export_manifest.json    per asset: SHA-256 of its script, the lib and its inputs, and the files it exported
  lib/nm_blender.py       shared helpers: scene reset, units, naming, materials, bake, LOD, export
  kit/<Area>/<Asset>.py   one deterministic script per asset, exposing build(ctx)
  kit/<Area>/_*.py        an area's shared helpers (kit/Marimba/_marimba.py), hashed into its assets
  kit/Marimba/            MarimbaWood, MarimbaHardware, MarimbaEmissive: the marimba kit's modules and texture sets
  kit/Selva/              the world (Phase 10): deck, terrain, sky, foliage, hardware, ceiba towers, impostors,
                          temple, calendar wheel, the industrial trim, machinery, drones and the stela, sharing
                          _selva.py and _trim.py
  kit/Pakal/              Tumba de Pakal's crypt (Phases 15–16): vault, glyphs, dais, sarcophagus, lid, lords, beams,
                          stairway and psychoduct, sky, scaffold, console, mask, relics, incensarios, door, the
                          stucco head (head/pakal_head.py) and its moving lights (PakalMotion), sharing _pakal.py
  kit/Kiosco/             Kiosco de Jovel's plaza (the Kiosco feature, part 2): bandstand, roof, chandelier, garland,
                          body and plinth, plaza, trees, street life, papel picado, cathedral, portales, castillo,
                          valley and sky, sharing _kiosco.py (which reuses _pakal.Part, the standalone's mesh API)
ArtSource/selva_layout.json  the world's layout, written by Unity (SelvaLayoutExport) for the Selva kit
ArtSource/pakal_layout.json  the crypt's layout, written by Unity (PakalLayoutExport) for the Pakal kit
ArtSource/kiosco_layout.json the plaza's layout, written by Unity (KioscoLayoutExport) for the Kiosco kit
ArtSource/Images/       source images a kit reads (the lid's line drawing, public domain by the owner's ruling;
                        AppIcon/: the icon's marimba and mallets, rendered by Unity's AppIconRenderer)
  kit/UI/LineIcons.py     the UI-11 line icons (self-contained, so the build hash covers it)
  kit/Store/AppIcon.py    the app icon: _icon.py composites the game's renders into its brocade art
  renders/                review renders (git-ignored)
Assets/Art/
  Models/<Area>/<Asset>.fbx         exported meshes (never edit)
  Textures/<Area>/<Asset>_<Map>.png albedo, normal, ORM, emissive (never edit)
  Meshes/<Area>/<Asset>.asset       baked by ArtMeshBaker with the reactive channel data (never edit)
  UI/Icons/<Icon>.png               96 px white line icons, imported as sprites by ArtIconImporter (never edit)
  Store/AppIcon.png                 the app icon's 1024 px master (store art; Unity's default icon; never edit)
  Store/Android/Adaptive{Back,Fore}_<px>.png  the adaptive icon's layers at every Android size, imported by ArtStoreImporter (never edit)
```

## Commands

Build every changed asset (from the repo root):

```
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python ArtSource/Blender/build_all.py
```

Options after `--`: `--only <Asset>` builds one asset; `--force` rebuilds even if nothing changed; `--render`
also writes a review render to `ArtSource/Blender/renders/`. A second run with no changes exports nothing.

Then import in Unity: open the project (or run `Tools/NeonMarimba/Setup/Run All`); `ArtModelPostprocessor` and
`ArtTextureImporter` apply the import settings, and the setup bakes the meshes and assigns the materials.

## Rules

- **Exports:** FBX in meters, +Y up, −Z forward, mesh only: no materials, cameras, lights or animation. With these
  axes Blender +Y becomes Unity +Z, so model an asset's front (the side that faces the deck) toward **Blender +Y**;
  the scene turns each instance's +Z toward the deck.
  Textures as PNG at their budget size: `_Albedo` (sRGB), `_Normal` (OpenGL, linear), `_ORM` (occlusion, roughness,
  metallic; linear), `_Emissive` (a linear mask that NM_Lit tints with the reactive table's colour).
- **Mesh contract:** Blender owns shape, pivots, UV0, UV1 (non-overlapping lightmap UVs for static meshes), UV2
  "Motion" for the parts that move with the music (weight, phase: NM_Lit `_NM_REACT`) and vertex colour (wind weight
  for foliage). Unity owns every reactive channel (`ArtMeshBaker`; `StaticCombiner` writes UV2 for whole copies, from
  height or the copy itself).
- **High-poly → low-poly:** a script builds its bake source next to the game mesh and never exports it.
  `nm_blender.high_poly` voxel-remeshes the closed game mesh (softened edges) and erodes it with noise. Relief that is
  too fine for geometry (carving, glyphs, grain) is bump in the source's material. Every map is baked from the source,
  selected to active (`nm_blender.bake(..., source=high)`). Build the source before deleting the game mesh's hidden
  faces: the remesh needs a closed volume, and the game mesh shouldn't spend triangles or texels on faces nobody sees.
- **Texel budget:** give the detail the player reads (a glyph panel, a sign face) its own UV0 region with
  `nm_blender.unwrap(fixed_island=...)`. That island is laid out by hand and pinned, and the rest is packed around it.
  In Blender 5.2, `MeshUVLoopLayer.pin` returns the UV values, so pins go through the `.pn.UVMap` attribute. Adding an
  attribute or switching modes invalidates earlier `uv_layers` references: fetch them again.
- **Map sizes:** 1024² unless an asset's budget says otherwise. A glyph should span at least ~20 texels.
- **Determinism:** scripts are seeded and use bpy only; the same inputs give byte-identical exports.
- **Kits (the marimba, GM-11b):** an area can share helpers in `kit/<Area>/_*.py`. They aren't assets: `build_all`
  puts them on the import path and hashes them into every asset of the area.
  - **Modules and sidecar.** A kit script exports several modules as `<Asset>_<Module>.fbx`, plus `<Asset>.json`, which
    lists each module's stretch: its axis (Unity's), sign, authored length, rigid start and end zones, and u tile.
    `kit/Marimba/_marimba.py` builds modules by lofting a 2D profile along a straight axis.
  - **Emission mask.** Vertex colour R is the mask: faces that glow (inlays, membranes, rims, frame lights) are 1.
  - **Three texture sets.** `MarimbaWood` (2048² wood atlas, 8 plank columns), `MarimbaHardware` (1024² trim sheet in
    horizontal bands that tile in u) and `MarimbaEmissive` (1024², with an emissive map).
  - **Seamless tiling.** Trim noise is sampled on a circle in u, so the sheet repeats without a seam.
  - **Brocade (`kit/Marimba/_brocade.py`).** The decoration is Chiapas brocade from W. S. Morris Jr.'s catalogue
    (the symbols and their meanings are in the PRD, GM-11b, and the README). Patterns are drawn with numpy in
    named layers, white first, then coloured from a table (`FRIEZE_COLOURS` and the like): change a colour there,
    never in the drawing. Inlays are antialiased line art in mm (`Drawing`); the mallet grips are woven on a cell
    grid (`grip_ink`, every row a float of weft). The images reach a texture set through `kit.array_image` and
    `kit.sample`. To look at a pattern without Blender, run it with Blender's bundled Python and numpy.
  - **Custom UVs.** `Module.loft(..., uv=...)` sets each corner's UV: the mallet grip maps each half of its
    circumference to its own half of the woven band, so the weave has twice the texels.
  - **In Unity.** The modules import readable (`ArtModelPostprocessor`). SetupPhase9 bakes them and fills
    `Config/MarimbaKit.asset` from the sidecars. `KitModule` stretches a module along its axis only: its end zones keep
    their shape, and u shifts where the texture tiles.
  - **Determinism.** A forced rebuild exports byte-identical PNGs, but not byte-identical FBX (the header and the last
    bits of a few floats differ). Restore an FBX from git when a rebuild was forced only by a shared-file change.
- **Declared inputs:** a script or an area helper can list other areas' helpers it imports in `DEPENDS` (relative to
  `kit/`, e.g. `"Marimba/_brocade.py"`) and data files it reads in `INPUTS` (relative to the repo, e.g.
  `"ArtSource/selva_layout.json"`). `build_all` reads both from the syntax tree without running the script, puts the
  helpers' folders on the import path and hashes everything into the asset's inputs.
- **The Selva kit (Phase 10):**
  - **One layout.** Positions come from `SelvaLacandonaLayout` in Unity, exported to `ArtSource/selva_layout.json`
    (`SelvaLayoutExport`; the `LayoutJson_UpToDate` test fails when it's stale: run the Phase 10 setup). Its points are
    Unity world space; `_selva.to_blender` swaps y and z (Blender x = Unity x).
  - **Helpers (`_selva.py`).** `Builder` makes faces, grids and lathes (each face's outside from its profile's normal)
    with UV0 and the `Slots` corner colour: rgb = NM_Lit's emission-slot weights, a = the wind weight. Textures are
    numpy arrays saved by `save_map` (colour maps are linear in code and encoded to sRGB on save; a byte image stores
    pixels as given). `spectral_noise` is tileable FFT noise without a lattice's square artifacts; `strokes` draws
    antialiased segments (the mycelium); `normal_map` turns a height field in mm into an OpenGL normal map.
  - **Surface detail (the texture-quality pass).** NM_Lit lights static scenery from a non-directional lightmap (or
    probes), so a texture's relief reaches the diffuse light only through its albedo and the ORM's occlusion; the normal
    map shapes the specular. So every set derives its occlusion from the height field it paints (`selva.occlusion`:
    multi-radius, how far the surface sits below its surroundings) and darkens its albedo a little in the creases.
    Other helpers: `blur` (FFT Gaussian; `wrap` per axis, as trim bands tile in u only), `convexity` (raised edges, for
    wear), `cells` (tileable Worley: pebbles, spangle, lichen, pores, flakes), `run_down` (grime, rust, calcite and soot
    running down from where they start; `down=-1` when row 0 is the sheet's bottom, `+1` for canvas-style arrays),
    `scratches` and `ids_random` (a value per block, plate or cell). Keep them deterministic and alias-free: a pattern
    finer than about five texels shimmers in VR (the wall's chisel lines are at least 5 px apart), and thresholding noise
    with a shallow spectrum (beta below ~2.5) gives salt-and-pepper edges, so blobs that should read smooth (jade's
    clouds, flaking paint) use beta ≥ 3. When a maps function shares its RNG with the geometry that follows (the
    megastructure, the machinery), new noise comes from its own generator (`SEED + 1`) so the meshes don't move.
  - **Audio motion (follow-up 2).** Faces built inside `with b.moving(weight, phase):` write the Motion UV set: weight
    1 moves fully, 0 stays (a constant or `weight(co)`: the woofer cones by radius, so split verts move together; the
    solar panels signed across each panel, so they tilt); `export_module` moves it behind the lightmap UVs (adding an
    empty lightmap set to a dynamic module) so Unity reads it as UV2.
  - **Rounded shapes.** `Builder.bevel_box` makes weathered, smooth-shaded stone blocks (the ruins: chamfered, shared
    corners, a tiling texture). For hard-surface parts seen close (the speakers), `SelvaHardware.shell` rounds a box's
    edges with `bmesh.ops.bevel` and marks the edges between its flat faces and the rounds sharp, so the faces stay flat
    and the rounds read smooth; `baffle` cuts a front for drivers with `mathutils.geometry.tessellate_polygon`, so cones
    and horns show their depth. Map hard-surface faces at true scale (`projected`: metres over a region), not stretched.
  - **Lightmap UVs.** Height fields (the deck's top, the terrain) project straight down (`lightmap_unwrap(planar=True)`):
    one island, no seams. Everything else uses Smart UV Project islands. Lightmap Pack would put every face in its own
    island.
  - **Atlases.** Anything that tiles along u (walls, bark, the frieze, facades) gets a band across the full width, so
    u can run past 1. LOD meshes are `<Module>Lod1`: Unity's FBX importer treats an `_LOD1` suffix as LOD-group naming.
  - **Sidecar.** `<Asset>.json` lists each module's mesh, LOD1, triangles, budget, whether it's lightmapped, and anchor
    points in Unity axes (the bollards' lenses, the epiphytes' places, the roof comb's top). `ArtMeshBaker.BakeKit`
    bakes them; `SelvaWorldBuilder` places and merges them.
  - **Facing the deck.** A module's front is Blender +Y. Seen from the deck after Unity turns it, its right is Blender
    −X: a picture that must read the right way (the calendar wheel) maps u = 0.5 − x / size.
  - **The industrial trim (follow-up).** `SelvaTrim.py` paints one 2048² sheet of full-width bands that tile in u
    (`_trim.py` lists them: hull, rubber, anodized, grille, display, lens, hazard, rust, copper, grating, galvanized,
    brushed, plating, concrete), ordered dark to light so thin, far parts sample clean mips. Hardware modules map
    their faces with `_trim.box_uvs` / `beam_uvs` / `lens_uvs`: a band tiles across a face (its `tile` metres per
    repeat) and stretches over its height. Towers, cables, machines, the pipe rack, catwalk, street lamps, gantries,
    sluice, props and drones all share it (`AR_Industrial`, `AR_IndustrialProbe`, the drones' `AR_Drone_A/B/C`); its
    emissive bands light only through slots (displays presence, hazard lamps onset, sodium lamps rms).
  - **Kits that read each other.** A kit may import another kit's script for shared drawing (the speakers' day-sign
    columns use `SelvaCalendar`'s cartouches and glyphs); it declares it in `DEPENDS` (`"Selva/SelvaCalendar.py"`), so
    a change to the glyphs rebuilds both.
  - **Brocade.** The world reuses `_brocade.py` (DEPENDS): the frieze on the deck rim, the sign frames and the temple's
    tiers, the grips' woven figures on the speaker banners. Its table rows emit white, so the picture keeps its colours.
  - **Calendar day signs** follow Mark Pitts, *The Maya Days* (FAMSI): Manik', Ok, Eb and Men, which are heads and a
    hand, hold SAT seeds.
- **The Pakal kit (Phases 15–16):**
  - **A port of the standalone.** The crypt is the reference standalone's (`Reference/tumba_de_pakal_src/crypt.js`),
    rebuilt part by part. `_pakal.py`'s `Part` is crypt.js's `Mesh` over `_selva.Builder`: the same primitives (face,
    box, rbox, tube, cyl, ring, lathe, sphere, octa, extrude_z) and transform stack, in the standalone's frame, each
    vertex written to Blender as (x, −z, y). `L_()` is its `LAYOUT`, read from `pakal_layout.json` (Unity's
    `PakalLayout`, z negated back). So a part ports line by line, and its UVs too: v = 0 is a canvas's top row, and an
    array's row index is v (maps painted canvas-style are saved as they are; line art in mm with y up is flipped first).
  - **In place.** Each script exports its parts in world space, one module per material (`_pakal.export`), so Unity
    places them without merging; moving pieces (the mask, the scanner, the scan sheet) and the head are built round
    their pivots and carry anchors.
  - **Stone (`_pakal.stone_set`).** Beyond crypt.js's set it takes `tooling` (chisel lines, each block dressed its own
    way), `damp` (mould along the joints, calcite weeping from the bed joints) and `scuffs` (scratched, dulled polish,
    dust in the joints), wears the arrises paler with `weathering`, and adds the relief's occlusion; the vault's walls use
    tooling and damp, the floor and the dais scuffs. The clay is painted at twice crypt.js's canvas (`CLAY_SCALE`), the
    head carries a stucco grain and pores as a normal map.
  - **The lords' drivers.** A lord's cabinet leaves its flat front open (`Part.cabinet(..., open_front=True)`) and
    PakalLords cuts a baffle for the woofers, the horn's mouth and the ports (`mathutils.geometry.tessellate_polygon`),
    so the drivers show their depth instead of sitting behind a solid front. PakalLords' driver bands run u round each
    driver and v across it: a charcoal paper cone with pressed rings, a glossy dust cap, a satin rubber surround and a
    crinkle gasket; the surround and the cone's rim take the LED ring's light through their emission (the lord's slot).
    The Selva stacks' woofers share the same cone and cap treatment, the cone's outer part lit by the glowing surround.
  - **Materials by band.** Steel parts use SelvaTrim's bands (`Part.tbox`, `Part.band`); the lords and the flight cases
    use `PakalLords`' bands; every LED uses `PakalLeds`' strip with u in metres from the marimba, for the pulses.
    NM_Glow parts (`Part(glow=True)`) write white corner colour, since NM_Glow multiplies by it.
  - **The lid's zones** come from its drawing as the standalone's `lidFromDrawing` makes them: the frame found, the
    strokes kept by connected component and given the figure their pixels fall in, upscaled at their own widths, into
    `PakalLid_Zones` (r, g, b: the maw, Pakal, the World Tree; a: the frame and ground), a `_Zones` map
    (`ArtTextureImporter`: linear with alpha).
  - **The head** (`head/pakal_head.py`, the standalone's, with `TRIM_SUNKEN`) is decimated part by part: one collapse
    over the joined mesh keeps the 54 parts' open edges and flattens the face. Its AO is baked on itself and it's
    probe-lit (its parts overlap: rays and lightmap texels land inside one another).
  - **The moving lights** (`PakalMotion.py`, Phase 16) are NM_Glow meshes Unity moves or lights: the motes and the copal
    smoke (crypt.js's octahedra from its own seeded sequences, a mulberry32 port), each with every corner on one UV =
    (its phase, its speed) and standing its phase × the drift's height above its base, so the mesh fills the space it
    drifts through and NM_Glow's `_Drift` lifts, wraps and sways it from there (the heights match PakalConfig's
    `MotesDrift` and `SmokeDrift`); the bust's scan ring round its own pivot; the Surge's beams up the corbels (v from 0
    at each lord to 1 at the capstone, for `_SurgeRise`) and the stairway's column round its foot.
  - **Unity writes the lords' channels:** the woofer cones carry Blender's Motion (UV2); `PakalWorldBuilder` writes
    TEXCOORD3 when it bakes the Lords modules (each vertex's lord's channel, and the way that lord faces for the pump).
- **The Kiosco kit (the Kiosco feature, part 2):**
  - **A port of the standalone.** The plaza is the reference standalone's (`Reference/kiosco_de_jovel_src/plaza.js`),
    rebuilt part by part in 14 scripts. `_kiosco.py`'s `KPart` is `_pakal.Part` (the same mesh API as the standalone's
    `common.js`) plus plaza.js's own builders: `surface`, `quad_out`, `fan`, `card`, `vstrip`, `beam_path` (the roof's
    rafters), `paper_flower` (the standalone's paper flowers, each petal facing the flower's front), `tetra` (a
    four-triangle light), `band_box`, and two-sided faces (`double`). `L_()` is its `LAYOUT`, from `kiosco_layout.json`
    (Unity's `KioscoLayout`, z negated back); `rng` is the standalone's mulberry32, so the trees, palms, shrubs, flags and
    fronts land where the standalone puts them.
  - **Canvases.** plaza.js paints its textures on 2D canvases; `_kiosco.Canvas` does the same in numpy (antialiased
    polygons, strokes with round joins, ellipses, rectangles, gradients; source-over and destination-out), each shape
    touching only its own window of the image, with common.js's `Pen` and `star` on top and `neon_text`, a small tube
    font for the signs and the vane's N S E O (no font is rasterized). Canvas rows are v, as the standalone's UVs read
    them. Every set then gets the surface-detail pass (height in mm → normal and occlusion, creases darkened).
  - **One module per material, shared sets by owner.** Each script exports one module per Unity material
    (`KioscoWorldBuilder.Static`, `Probe`, the glows); a texture set is painted by one script and mapped by the others
    through the bands and regions `_kiosco.py` fixes: `TRIM` (wire, wood, canvas, cane, steel, gilt, awning, white),
    `LEDS` (strip, neon, lens, window, letters), `PAPER_COLUMNS` (the fiesta's paper and the balloons' latex), `FOLIAGE`,
    the brocade's frieze and medallion, the valance's sheet, the papel picado's cells, and each slot
    material's slots. LED strips run u in metres from the marimba along their path, so the pulses travel out.
  - **Cut-outs.** The fences' lattice, the valance's punched holes, the papel picado and the leaves are alpha-clipped
    (`_AlbedoA`) and two-sided (each face built twice, back to back: NM_Lit culls), probe-lit and shadowless. The
    bandstand's railing and spandrels are real iron since the realism feature.
  - **Moving pieces** are built round their pivots with anchors: the vane, the castillo's five wheels (in their own
    plane, facing the kiosk once Unity turns them), its crown and the crown's burst.
  - **The moving lights** (part 3) are NM_Glow meshes the shader moves, as the crypt's motes: `KioscoMotion.py`'s globos
    (each corner on one UV0 = (its phase, its speed), standing its phase × the drift's height above its base) and the
    mist sheets; the castillo's sparks fall, so each stands its phase × the height *below* its rest point and their
    material's drift speed is negative. The garland's petals carry a Motion weight (UV2: 0 at a flower's heart, 1 at its
    tips) for NM_Lit's pump.
  - **Unity writes the channels:** `KioscoWorldBuilder` writes the garland's TEXCOORD3 (the nearest flower's pitch
    class and the way it faces, over the whole ring round the eave since the garland-ring feature: the front's
    `Flowers` and each repeated face's `Flowers2` … `Flowers6`, the layout's `ringFlowers`) and the lampposts' collars' (the band of the plaza's sector they stand in), and merges
    the small lights into three NM_Glow renderers with their channels in UV1 (`Kiosco_Halos`, `Kiosco_Lights`,
    `Kiosco_Sparkles`).
  - **The realism pass (the Kiosco realism feature).** Real geometry where the standalone had cards, and light from
    fixtures instead of outlines:
    - `sweep(part, path, section, up)`: a section swept along a path (parallel frames, mitred corners, caps). With `up`
      the plane's normal, a planar path keeps its section's width in the plane and its depth out of it. `bar2d` sweeps
      2D points through a `plane`. Sections are `rect(w, d, chamfer)`, `BAR` (12 × 16 mm) and `SQUARE`.
    - `scroll_path(body, r0, r1)`: a scroll, a body (`c_body`, a C; `s_body`, an S) with an `eye` at each end that
      carries on the body's own turn.
    - `moulding(profile, poly)`: a profile mitred round a horizontal polygon (the handrail, the beam, cornices).
    - `fluted`: a shaft with concave flutes and a swell. `leaf`: a cast acanthus leaf that rolls its tip over.
      `lathe_at`: a turned piece with true-scale UVs. `rhombus_path`: the PEJEL rosettes.
    - Part 2: `crepe_flower` (a Mexican crepe-paper flower: rings of cupped, creased oval petals with rounded tips,
      each petal seeded), `fringe_centre` (its fringed paper centre), and `bulb` (a small light as a soft round card,
      UV 0..1, turned to the player's eyes for NM_Glow's Round shape; it replaced the confetti `tetra`s on the
      festoon strings, the trees and the stalls).
    - Part 3: the cathedral's `solomonic` (a twisted shaft: its axis wound round a helix, two grooves wound with it) and
      `saint` (a robed lathe, a hooded head, joined hands), both in `KioscoCathedral.py`; the portales' arcades built in
      each row's (along, up, out) frame, their walls' UVs projected onto each front's cell so the soffits, jambs and
      reveals take the trims painted beside them, and shared cells (shops, windows, doors, the walk's ceiling and floor,
      the lantern) in a 2048 × 1024 atlas; the trees' `uplit` washes over emissive maps that are the leaves' and bark's
      own colours. A zones map's light is not multiplied by the albedo, so the cathedral's washes carry the relief and
      the render's lightness in their coverage, and their rows a golden colour that keeps the ochre.
    - The visual-quality pass: built and previewed in the live Blender through the Blender MCP (a helper that runs a
      kit's `build()` with `nm.reset_scene` clearing only the build's objects, exports into the scratchpad, and long
      builds in a `bpy.app.timers` job), then exported with `build_all.py`. Kits may keep CRLF line endings: patch
      scripts normalise them. A low roughness mirrors the night's dark probe and greys a wood or a plaster: keep a
      satin finish (≥ 0.6) on large surfaces under the cove's wash.
    - Carved relief in front of a zones-lit façade can't share the façade's zones map (the boxes projected onto it
      only suit shallow panels): it goes on a slot material on the façade's rows, each vertex washed with its
      storey's light (`washing`), as the cathedral's carved stone on `AR_KioscoCathedralStone`. A part that turns in
      Unity (a pinwheel, a crown) is built round its own origin and hung on a pivot at an anchor; copies of it reuse
      the mesh at their own anchors (the standing castillos' Tower2–4).
    - The third round: a mesh that rings the player (the bandstand's iron, the portales' fronts) goes in sectors (one
      face, or an eighth of the plaza, each), so Unity draws only those in view: the budget's frustum counts a whole
      mesh once any part shows. Pieces of a casting touch: solve a scroll's end point so its crown meets the bar
      above (`_solve`), start it on the bar it springs from, collar it where it rests against another. Broadleaf
      bark tiles both ways at true scale on its own sheet (1 m a repeat, the tube's v times the whole repeats round
      it); a band on a shared sheet is squeezed round every trunk and branch alike. Smooth maps (ORM, the emissive
      wash) can be saved at half size. If an export fails with "Invalid argument" or a file that can't be opened,
      the open Editor is compiling or importing: wait for it and run the kit again.
    - Detail goes where the player looks closely. The railing's full scrollwork is on the three faces in front of
      the player (`KioscoLayout.PlayerSpot`, in the layout file as `player`), a medium pattern beside, a light one
      behind.
    - **Washes.** `KPart.washing(fn)` sets each corner's slot weights from `fn(point)`, the light of a fixture falling
      off across what it lights:
      - the railing's scrollwork from the LED strip under the handrail;
      - each column from the uplight at its foot;
      - the spandrels from a cove under the beam;
      - the valance from behind the eave.

      The iron's and the valance's emissive map is the paint lit (six times its albedo), so lit iron reads as iron,
      warm, on AR_KioscoIron's three rows (no glowing lines).
    - **The sky** is an NM_Sky map, 4096 × 2048, so `ArtTextureImporter` takes a `_Sky` map up to 4096 with its alpha:
      - built in direction space (3D value noise, so no seam or pole streaks): the town's glow, the Milky Way with
        its rift, perspective cloud layers, the moon;
      - its alpha is where NM_Sky's layered stars show (none under cloud).
- **UI icons:** `kit/UI/LineIcons.py` holds each icon as the mockups' 24 × 24 SVG path data (stroke 2, round caps and
  joins), flattens it with a small SVG path reader (M L H V C S A Z) and rasterizes the stroke's coverage at 96 px with
  `bpy.data.images` (white, alpha = coverage). Add an icon there and to `UiIcon`; the theme picks it up by name.
- **The app icon (`kit/Store/AppIcon.py`):** the game's own marimba and mallets in 2D brocade art. Unity renders
  them (`AppIconRenderer`, Tools › NeonMarimba › Art › Render App Icon Layers): Bootstrap with Selva lighting them,
  the marimba built and placed as a first run finds it, both mallets on bars just struck (B4 cyan, E5 magenta) and
  the reactive state pushed through the game's own code (`EditorGlobals`); only they are drawn, on a clear background
  (8× MSAA, 2048 px): `ArtSource/Images/AppIcon/Marimba.png` (with the mallets), `Mallets.png` (alone) and
  `Strikes.json` (where the heads land, for the ripples). `_icon.py` (numpy) lays out PEJEL as a window onto the
  marimba (vignetted at its edge, its LED lines blooming), ripples spreading from the strikes in their notes'
  colours, the window's neon frame (Presence teal outside, Low magenta inside, SAT seeds at its corners; its glow
  kept off the marimba), and the mallets breaking out of the window over a soft shadow, on the night's brocade
  lattice. The 2D art is drawn at every size; the renders are filtered down to it. It exports the 1024 px master and
  the adaptive icon at 432 … 81 px: the night as the background, the emblem as the foreground, scaled into the 66 dp
  safe zone. `ArtStoreImporter` keeps them at their exported size, uncompressed; `AppIconSetup` (Phase 0) assigns
  them. Re-render the layers after the marimba, the mallets or their shaders change, then build.
- **Names:** final art has no `PH_` prefix; placeholders keep it.
- **Licensing:** everything is made by our scripts; no downloaded models, textures or HDRIs. The reference demo is
  reference only.
- **Review:** each asset gets a Blender render and a Unity render check; the human approves the look before it
  replaces its placeholder. For the Selva world (Phase 10), at the human's request, the review happens in Unity render
  checks and the emulator only.
