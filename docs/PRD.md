# Neon Marimba — PRD v2.0 (Selva Lacandona)
> Human: paste this whole document into Claude Code once. In later sessions, say: "Continue with the next phase in docs/PRD.md."
> v2.0 refocuses v1 on one hand-crafted, visually rich world, **Selva Lacandona**. Phases 0–6 are done (their full v1.1 specs are archived in `docs/archive/PRD_v1.1.md`; what was built is in `docs/PROGRESS.md`). This document specifies everything from Phase 7 on.

## 0. How to execute this PRD (for Claude Code)
1. First session: if docs/PRD.md doesn't exist, save this document there unchanged. Create CLAUDE.md from Appendix A. Create docs/PROGRESS.md with every phase marked "not started". Then begin Phase 0.
2. Later sessions: read CLAUDE.md, docs/PROGRESS.md, and the next incomplete phase in docs/PRD.md. Work on that phase only.
3. Before coding: restate the phase goal, list the files you'll create or modify, and flag anything ambiguous. Proceed unless something blocks you.
4. Don't add packages, change project settings, or break public APIs from earlier phases unless the phase says to. If it's unavoidable, explain why in docs/PROGRESS.md.
5. Before using any PICO SDK or XRI API, confirm it exists in the installed package source. Before using any Blender Python (bpy) API, confirm it with the Blender MCP's `search_api_docs` / `get_python_api_docs`. If it doesn't exist, stop and report. Never guess.
6. To finish a phase: run the compile check, get EditMode tests passing, build the APK, and update docs/PROGRESS.md (what's done, deviations, known issues). Then print the Human editor steps and the Device acceptance checklist, and stop.
7. If a newer PRD version is pasted: replace docs/PRD.md (archive the old one under docs/archive/), log the new version in docs/PROGRESS.md, and list which completed phases the changes affect before continuing.
8. The design sources are, in priority order: this PRD; the art reference demo `05_MarimbaSimulator/Reference/marimba_selva_lacandona_standalone.html` (art direction, world, marimba, materials, lighting, reactivity); the "Neon Marimba — VR UI Mockups" (V2 design language, every panel). When they disagree, this PRD wins; when the PRD is silent, the demo decides the look of the world and the marimba, and the mockups decide the UI. Every PRD change is mirrored in the mockups and the product PRD.

## 1. Product summary
- **Pitch:** Neon Marimba is a VR marimba for PICO Swan. The player stands on a glowing hex deck in **Selva Lacandona** — an artificial Lacandon jungle of steel ceibas, circuit-leaf plants, speaker stacks and a megastructure temple, at night — and plays a full-size, tuned, Chiapas-style marimba of hormiguillo wood and industrial hardware with two tracked mallets. Every note drives the jungle through audio-reactive channels: six frequency bands, the overall level, each strike, each of the 12 pitch classes and each bar. A built-in looper lets players layer phrases and play over their own accompaniment.
- **Design pillars:**
  1. A real instrument. Correct bar layout and tuning in three sizes, velocity-sensitive strikes from swept mallet-head detection, a sound on the same frame as the hit with the Chiapas membrane buzz (charleo), rolls and dead strokes that work.
  2. Every note changes the world. Each reactive material listens to one channel, so the jungle answers what was played: low notes pulse the speakers and the temple, high notes spark the fibers and fireflies, every pitch class owns a heliconia, every bar owns its neon inlay.
  3. A hand-crafted, visually rich world. Physically based materials (wood, concrete, galvanized steel, hazard paint, circuit leaves), baked night lighting with sodium lamps, fog and emissive neon, in the art direction of the reference demo and the V2 design language.
  4. Comfortable, safe spectacle. The player never moves artificially, large-area light changes are flash-limited to stay under 3 Hz, and no scenery motion induces vection.
- **v1 scope:** one world, Selva Lacandona. Synth Horizon, Bioluminescent Abyss, Crystal Cavern and Celestial Observatory (built in Phases 3–5) stay in the repository, out of the build, and return in a later update restyled to the V2 look (Q9).
- **Target player:** music-curious PICO owners with no marimba experience, plus percussionists who want a practice toy. Scale highlighting and note labels let non-musicians sound good in a minute.
- **Session length:** 10–30 min of free play.
- **VR/MR:** VR.
- **Play space:** standing (seated supported), stationary, at least 1.5 m × 1.5 m clear. No artificial translation. Snap turn 45° (the instrument turns with the player); the instrument slides left or right by an octave.
- **Input mode:** controllers. A virtual mallet is always attached to each controller. Hand tracking isn't used in v1.

## 2. Assumptions & decisions
### 2.1 Kept from v1.1 (built in Phases 0–6)
- VR, not MR; controllers only; mallets always attached; Grip unused in release (dev: both grips 1 s force a Surge); two mallets; single-player.
- PICO Swan only (Q2). It isn't on the market yet, so device acceptance runs in the PICO Emulator until hardware is available, and perf gates wait for hardware (R16, R17).
- 90 Hz target (72 Hz fallback); XR-12 queries the supported rates.
- XRI Starter Assets rig; snap turn, the far UI ray and the poke interactors stay; teleport, smooth move, smooth turn and grab move are disabled. The instrument lives under Camera Offset, so it turns with the player.
- Three instrument sizes: Compact (C3–C6, 37 bars), Standard (A2–C7, 52 bars, default), Concert (C2–C7, 61 bars). Real layout: naturals in front, raised accidentals behind, low notes on the left.
- Strikes from a swept-segment test against the bar tops in instrument space (no physics colliders); velocity from the downward speed; dead strokes damp a ringing bar.
- Placeholder sound is modal synthesis rendered offline (no licensing); recorded samples are Q1.
- Voices: AudioSource.Play() on the strike frame from a 32-voice pool, positioned at the bar. One AudioReverbZone (Forest in Selva Lacandona). Unpitched ambience.
- Reactions are shader-driven through global shader properties (GM-18); no per-object scripts or MaterialPropertyBlocks.
- Photosensitivity: large-area visuals read only flash-limited channels (GM-15). Calm reactivity and a safety notice cover sensitive players. Vection limits (XR-06).
- Surge (earned by sustained live playing, 8 s set piece) and Idle (after 8 s of silence) stay. No scoring, songs or fail state.
- Looper: 4 layers, 32 s, session-only, scheduled on the DSP clock; loop notes drive the world at 60%.
- First-run height from 0.58 × eye height, then the height setup panel; left stick nudges ±1 cm, slides an octave, click re-centers; the system recenter re-places the instrument.
- Local JSON persistence (Phase 6), no cloud save. Platform services: entitlement + 4 achievements (Phase 13).
- Namespace UayBalam.NeonMarimba, company "Uay Balam Studios", package id `com.uaybalam.marimba`, working title "Neon Marimba". Release regions: China and US PICO stores (Phase 13).
- The engine stack is what Phase 0 installed (5.1). The PICO SDK is a git package pinned by `Packages/packages-lock.json`.

### 2.2 New in v2.0
- **One world in v1.** `ScenarioDefinition.Shipping` marks the worlds in the build; only Selva ships. With one shipping world, world switching (B/Y) is off and the first run goes straight to Play after the height setup; Pause › Choose world opens the world-select panel with the one world (UI-04). The four other worlds keep their code, scenes and tests, out of Build Settings.
- **Selva Lacandona replaces Selva Neón.** Same ScenarioId (`Selva`) and scene (`Scenario_Selva`); new display name, layout, art and reactors. Selva Neón's runtime code (steles, pyramid, fireflies, flowers, jaguar) is deleted; git history keeps it.
- **Art direction = the reference demo.** The world, the marimba, the materials and the light come from `marimba_selva_lacandona_standalone.html` (an audio-reactive industrial jungle: Syd Mead megastructures and chrome, Katsuhiro Otomo industrial plating and hazard paint, a teal + magenta idol palette, Lacandon ceibas, stelae and Chiapas marquetry — style references only; no character, logo or artwork of theirs is reproduced). The UI follows the mockups' V2 design language (UI-11).
- **Lit, baked, mobile.** The demo's look (PBR materials, 8 point lights, fog, bloom) is rebuilt for a mobile VR GPU: physically based materials on a custom PBR-lite shader that reads **baked** lighting only (lightmaps for static scenery, light probes and one reflection probe for the marimba and mallets), emissive neon, exponential fog. No realtime lights or shadows. Bloom is the Phase 12 experiment (fallback: glow cards and emissive falloff baked into textures).
- **Budgets drive the art.** The demo renders about 1.78M triangles (marimba 154k, jungle 1.63M) with about 133 materials. v1 renders ≤ 400k triangles and ≤ 150 draw calls in the worst view (PERF-02). Every asset is rebuilt to budget: LODs, baked normal maps from high-poly, impostor cards for far trees, GPU instancing for the drones, glow cards for their halos, a shared industrial trim sheet and atlases.
- **Blender is the art tool**, driven by Claude Code through the official **Blender Lab MCP server** (5.7). Every asset is a deterministic Python build script in the repo; the MCP is for authoring, inspection, API docs and visual review; batch Blender exports FBX and textures. The demo's meshes and textures are a visual reference only, not shipped (Q7).
- **Reactive channels from the demo.** The world listens to 6 frequency bands (low, lowmid, mid, presence, brilliance, click), rms, onset, 12 pitch classes and every bar (GM-13b), computed from strikes — not from an FFT of the output — so they're deterministic, testable and allocation-free.
- **Sonochromatic note colors.** Neil Harbisson's Sonochromatic Music Scale: one hue per pitch class, F red through E rose, darker below the middle octave and paler above it (GM-12), in the bars, labels, contact rings, mockups' note colours and every world. Pitch-class elements stand in chromatic order, low notes on the left, like the marimba itself.
- **Charleo.** The generated marimba voice adds the Chiapas membrane buzz (GM-10).
- **V2 design language** (mockups): every UI colour is one of the reactive channels; Chakra Petch and IBM Plex Mono (SIL Open Font License, shipped with their license text); chamfered panels, hairlines and glow; in-world RESONADOR and LOOPER panels beside the marimba; world-space signage.
- **Scale configuration** (mockup Options › Practice): note labels, scale highlight toggle, key (12 buttons), scale (5 buttons), live preview. Out-of-scale bars dim and still play.

## 3. Core loop
- **Moment-to-moment (≈ 0.1–2 s):** strike a bar → it sounds at the hit velocity with its charleo buzz, the bar's neon inlay flares in its pitch colour, the mallet buzzes, that pitch class's heliconias flare, the band channels pulse the speakers, fibers and fireflies, and a ripple runs across the hex deck from beneath the bar.
- **Phrase (≈ 5–30 s):** the detected chord tints the sky and fog, major vs minor warms or cools the palette, the RESONADOR meters dance, and sustained playing fills the Surge meter.
- **Surge (8 s):** the temple's calendar wheel spins up, its edges flood with light and lasers fan out over the canopy, then a 30 s cooldown.
- **Session:** play freely → optionally record a loop and layer over it → change sizes, mallets, labels and scales in Options. Silence for 8 s lets the jungle drift into Idle.
- **Meta:** stats and 4 achievements (Phase 13). No unlocks.

## 4. Requirements
Tunables use the form `ConfigClass.Field = value`. Every config class is a ScriptableObject with [CreateAssetMenu], in the namespace of the folder its file lives in (5.3), with its asset at `Assets/Config/<ConfigClass>.asset`. Distances are meters, times seconds, angles degrees, MIDI C4 = 60. World coordinates: the player starts at the origin facing +Z; azimuth is measured clockwise from +Z seen from above (positive = the player's right).

Requirements marked **(as built)** are unchanged from v1.1 and implemented; their full text is in `docs/archive/PRD_v1.1.md` under the same ID. Everything else is new or changed in v2.0.

### GM — Gameplay
- **GM-01 Note model and ranges (as built).** NoteMath, RangePreset {Compact, Standard, Concert}, `InstrumentConfig.RangeDefault = Standard`.
- **GM-02 Instrument layout (as built).** InstrumentLayout, BarSpec, instrument space. The visible frame, resonators and bars are replaced by the Blender kit in Phase 9 (GM-11b); the layout numbers stay the source of truth for every size.
- **GM-03 Instrument placement (as built).** The height comes from the height setup (UI-03) instead of the hold-A calibration.
- **GM-04 – GM-08 Mallet model, strike detection, velocity, re-arm, dead stroke (as built).**
- **GM-09 Voice playback (as built).** Phase 11 adds PlayScheduled.
- **GM-10 Marimba samples with charleo.** `ModalMarimbaSynth` (v1.1 GM-10) gains the Chiapas membrane buzz, after the reference demo's voice:
  - A copy of partial 1 with amplitude 0.9 and its own decay T60_b = max(0.15, 0.55 − 0.25 k) s, where k = clamp01((midi − 48)/24), passes through a tanh waveshaper (drive 6) and a band-pass at min(6 f, 5000 Hz), Q 1.2, and is mixed at `InstrumentConfig.CharleoGain = 0.09` relative to partial 1 (Soft 0.6×, Medium 1.0×, Hard 1.3×).
  - Everything else (partials 1 : 4 : 9.9, layers, mallet noise, normalization, import settings) is unchanged. All 183 clips are regenerated; the names stay `PH_Marimba_<midi>_<S|M|H>.wav`.
- **GM-11 Bar and mallet visuals (as built; superseded in Phase 9 by GM-11b).**
- **GM-11b Marimba visuals (Phase 9).** The marimba is the reference demo's "cyber marimba", rebuilt as a Blender kit (5.7) and assembled per size by the existing layout:
  - Bars: hormiguillo wood (PBR: albedo, normal, ORM), each with a neon inlay — a lengthwise strip and two cross strips — in its note colour (GM-12), emission = `MarimbaVisualConfig.InlayIdle = 0.3` … `InlayPeak = 8.0` driven by that bar's glow (BarGlowState, unchanged), whitening toward its peak (`InlayWhiten = 0.6`, a hot core that reads without bloom). The lengthwise strip starts 9.2 cm from the player's end, past the front cross strip, so the label sits on plain wood. Bars share one material and one texture set (a 2048² atlas of 8 planks); each bar takes one plank by a UV offset.
  - Frame (assembled per size): a gunmetal back board behind the accidentals, carrying the Chiapas brocade frieze (channel lowmid) with its emblem at the center (channel mid), the small display at its low end (presence) and the status LEDs at its high end (rms), set high enough that the accidentals don't hide the emblem (its bottom 15 mm above their top). The motifs are Tzotzil and Tzeltal brocade from W. S. Morris Jr., "Diseño e iconografía de Chiapas", drawn white and then coloured in the weavers' palette (red first; green, blue, gold, wine), never a rainbow: the frieze is the human's reference band turned along the board, three zigzags a side (BE CHON, the serpent's path) enclosing a chain of PEJEL rhombi (the world: a center rhombus, an axis with end rhombi, side rhombi and four spirals) with forks, paired spirals and small rhombi against the borders, one tile per 0.19 m; the emblem is XOCOM BALUMIL (the sides of the Earth: the PEJEL in three rhombi, East and West joined on the vertical axis, North and South apart, SAT seeds in the corners); the display is C'ANALETIC (stars over a double zigzag, the water); the status LEDs are eight SAT seeds (white, tinted by their row) and the LED strip's lights are rhombi; brushed aluminium front and back rails; end frames with hazard-striped outer sides (the high one mirrored); legs to the floor; cable runs; a front fascia under the naturals' front ends with the LED strip (channel low). The lights follow the ReactiveMaterialTable's marimba rows.
  - Resonators: anodized-black tubes under each bar with copper rings, each with a membrane nub (the charleo) on the player's side that glows faintly with its bar (`MembraneIdle/Peak`); clipped above the floor as before.
  - Mallets: aluminium shafts (24 sides) with a rounded rubber knob, a woven brocade grip (red cotton with PEPEN, PEJEL, XPOCOC and C'ANALJ'NAL figures between rings of SAT seeds; each half of the grip's circumference maps to its own half of the hardware sheet's woven band) and copper ferrules, dark rubber heads (radius = HeadRadius) with a teal rim ring that flashes in the struck note's colour (v1.1 flash logic). The rims use `_NM_BarGlow`/`_NM_BarColor` slots 62 and 63, past the bars: their glow is the hand's flash and their colour moves from teal to the note's. A contact ring (mockup, NM_Glow ring) appears on the bar under a head within 2 cm of its hit plane, brighter as it nears it (`ContactRingModel`).
  - Note labels (GM-28) restyled: Chakra Petch Bold letters on the bar near the player's end (6.4 cm from it, between the front cross strip and the inlay), with an underline in the note colour (mockup). The atlas holds the glyph in red and the underline in green.
  - Budgets: Standard ≤ 60k triangles, ≤ 12 draw calls, wood set 2048², metal/hardware trim set 1024², marquetry/emissive set 1024². As built: Standard 35.1k triangles (Compact 26.3k, Concert 40.5k) with both mallets, the stand and the rings; 11 draws (bars, hardware, lights, labels, two shafts, two heads, two rings, the stand).
  - The looper console's stand (UI-08) stands on the floor under the console, beside the player on the dominant side: `StandBehind` 0.05 m behind the console's center along its facing and turned with it (`SidePanelPose.StandUnder`, so it stays centered on either side), its bracket at `StandHeight` 0.385 (0.015 below the console's center): the post and collar clear the tilted panel and the bracket meets the panel's back. It stands within reach, so its outlines are round (the base 24 sides, the post 16), and its weighted base is a puck with a bevelled edge and a flat top mapped from above. It follows the distance, height and handedness.
- **GM-12 Pitch colours (changed).** `PitchColorMap` follows Neil Harbisson's Sonochromatic Music Scale (basic 12/360): hue(pc) = ((pc − 5) mod 12) × 30°, F 0° red, F♯ 30° orange, G 60° yellow, G♯ 90° chartreuse, A 120° green, A♯ 150° spring, B 180° cyan, C 210° azure, C♯ 240° blue, D 270° violet, D♯ 300° magenta, E 330° rose. The middle octave (F4–E5) is HSV(hue, 0.92, 1.0) (F #FF1414 … E #FF148A); after his sonochromatic chart, the 1st, 2nd and 3rd octaves below are × 0.80, 0.64, 0.46 and the ones above blend 30 %, 55 % and 78 % toward white (clamped at ±3). Lane colour (pitch class) = the middle octave's note colour. Circular hue interpolation takes the shortest arc. `ReactiveConfig.HueOffset` is removed.
- **GM-13 Reactive state (as built)** — lanes, KeyColor, Mood — plus GM-13b. KeyColor's hue eases with `KeyHueTau` 0.8 s and turns at most `KeyHueMaxSpeed` 90°/s (Phase 12), so a colour channel moves at most 0.5 in 0.33 s even across the wheel.
- **GM-13b Reactive channels.** `ChannelState` (plain C#, preallocated, ticked with unscaled dt, frozen while paused) turns strikes into the reference demo's channels:
  - Bands (Hz): low 110–200, lowmid 200–330, mid 330–560, presence 560–2100, brilliance 2100–6000, click 6000–16000. Frequencies below 110 count as low; above 16000 they're dropped.
  - On a strike of note m with velocity v (× LoopReactiveScale for loop notes): for each partial (ratio 1, 4, 10; weight 1.0, 0.7, 0.5), band[b(f × ratio)] = max(band, weight × v); click = max(click, 0.8 v); onset = 1; pc[m mod 12] = max(pc, v); note glow via BarGlowState.
  - Decay: band × exp(−dt/τ) with τ low 0.70, click 0.08, others 0.40 (`ReactiveConfig.BandDecay*`); onset τ 0.12; pc τ 0.55.
  - rms: target = 0.8 × max(bands); rises with τ 1/12 s, falls with τ 0.20.
  - Each value is scaled by the reactivity LaneGainScale (XR-07) and clamped to 0..1.
  - Safe channels (GM-15) are computed for the 6 bands, rms and onset: low-pass with the reactivity SafeSmoothing, then a rise slew of `SafeMaxRisePerSecond`.
  - Energy (follow-up 2): each strike also adds `EnergyGain` (0.5) × what it raises each band by (a partial's weight × v; the click's 0.8 v) to that band's energy, × v to an overall level and × 1 to an onset level, each saturating at 1, so it builds while you keep playing where a channel only holds its loudest strike; it falls with τ `EnergyDecay` 1.5 s (onsets `OnsetEnergyDecay` 0.5 s), scaled like the channels. Small parts glow on with it after a strike's flash (max(channel, energy)); large areas never read it (GM-15).
- **GM-14 Harmony analyzer (as built).**
- **GM-15 Flash safety (changed).** As built, extended: large-area elements (sky, terrain, river, megastructure and skyline windows, temple tiers and friezes, the calendar wheel, canopies, far ceiba cards — anything that can subtend > 10° in both axes) may read only the safe channels × `_NM_SafeMaxBoost`, the slow palette (GM-17), the Intensity lift (their idle glow × (1 + `IntensityLift` 0.8 × Intensity), which follows the playing density with τ 1 s), ripples, travelling pulses (a thin line running along the emissive map's traces and edges, like a ripple; a pulse lights a large area only through its map) and the note tint (follow-up 3: a hue that remembers the notes of the last `TintMemory` 0.4 s, eased over `TintTau` 0.3 s, at the colour's own brightness, and the swell, the overall energy × `SwellGain` 2.5 eased over `SwellTau` 0.3 s, which leans and lifts a large area while you play; a melody shows each note's colour, fast playing blends them). Overlapping pulses (a chord, a run) share one pulse's brightness. Motion isn't flashing: anything may move, within XR-06's caps. Proven by tests for the band and rms channels at every reactivity level with the v1.1 trains (5 Hz and 10 Hz, v = 1, one note, 3 s → peak-to-trough ≤ 0.10 over the last 1 s), for the Intensity lift with the same trains once settled (≤ 0.10 over the last second of 6 s), for the note tint and the swell with alternating red and blue trains at every level (≤ 0.10 over the last second of 6 s), by an audit of every Selva material: a large area's pulses stay on its map, and by Phase 12's audit at every level over 10 s: a 10 Hz roll keeps ≤ 0.10 in every 1 s window; random playing at 12/s makes at most 3 flashes a second (WCAG 2.3.1's general-flash count, a flash being a pair of opposite changes of at least 0.10); KeyColor and Mood move at most 0.5 in 0.33 s.
- **GM-16 Ripples (as built).** They run across the hex deck (NM_RippleSurface Hex mode, presence colour) and the mycelium terrain.
- **GM-17 Density, Surge, Idle, palette (as built).** Selva Lacandona's palette (ScenarioDefinition): minor sky #05070C → horizon #1A0B2E, ground #070D13, line #39F5E0; major sky #0A0612 → horizon #3A0F2E, ground #0B1410, line #FF2E97. Fog colour follows the horizon at 25%.
- **GM-18 Shader global contract (extended).** The v1.1 globals stay, plus:

  | Global | Type | Content |
  |---|---|---|
  | _NM_Channels | float[24] | 0–5 bands, 6 rms, 7 onset, 8–19 pitch classes, 20 Surge envelope, 21 Idle, 22 Mood, 23 Intensity |
  | _NM_ChannelsSafe | float[8] | Flash-limited bands 0–5, rms 6, onset 7 |
  | _NM_ChannelColor | Vector[8] | V2 band colours (UI-11), rms Ink, onset Amber (linear) |
  | _NM_Fog | Vector4 | rgb colour (linear), density (exp²) |
  | _NM_KeyLight | Vector4 | xyz direction (world), intensity — the fixed key for dynamic objects |
  | _NM_ScaleMask | float | 12-bit in-scale pitch-class mask (all 12 when highlight is off) |
  | _NM_Energy | float[8] | Energy (GM-13b): bands 0–5, 6 overall, 7 onsets |
  | _NM_RippleNotes | Vector[8] | Each ripple's strike: its MIDI note, its fundamental's band, strength, loop (−1, −1, 0, 0 when empty) |
  | _NM_PulseShape | Vector4 | Travelling pulses' speed 7 m/s, length 2 m, lifetime 5 s; w the Intensity lift 1.0 |
  | _NM_NoteTint | Vector4 | The note tint (`NoteTint`): rgb the recent notes' hue (largest component 1), a the swell 0..1 |

  Reactive materials declare `_Channel` (index into _NM_Channels, or 8 + pc), `_SafeChannel` (index into _NM_ChannelsSafe, or −1), `_EmissionIdle`, `_EmissionPeak`, `_AlbedoIdle`, `_AlbedoPeak` (the demo's per-material reactive table, 5.7). Large-area materials must use `_SafeChannel` (a test checks it).

  The world's audio reactions (follow-up 2) are driven by these globals in the shaders, with no per-object scripts but the drones (TECH-10): motion (`_NM_REACT`: a damped bounce from rest for each strike that matches, a pump toward the deck, or a flutter on a band's energy), travelling pulses (`_NM_PULSE`), live spectra (`_NM_EQ`) and the note tint (follow-up 3: a large area's slots lean toward the notes' hue and lift with the swell; the temple's emission also rises from its base with the playing). A material picks the strikes it answers: any, a band, a pitch class, a note, the vertex's own channel or note, or the bands up to one.
- **GM-19 Scenario contract (changed).** Every shipping scenario scene has a ScenarioRoot, a deck with ripples, a sky, 12 pitch-class elements in chromatic order (C on the left, B on the right, GM-20), Low/Mid/High reactors driven by channels, a Surge set piece and Idle behaviour, and meets its budget (PERF-02). Non-shipping scenes keep the v1.1 contract and aren't built.
- **GM-20 Selva Lacandona (revised in Phase 10).** The world of the reference demo, scaled to budget. All positions are in world space around the origin (the deck center), azimuths per Section 4's convention (0° ahead, toward the temple; positive to the right). Reverb Forest. Every element is a Blender asset (5.7) unless noted. Positions live in `SelvaLacandonaLayout` (seed 3007), exported to `ArtSource/selva_layout.json` for the Blender kit.

  | Element | Look | Placement | Channel | Budget |
  |---|---|---|---|---|
  | Hex deck | Black hex tiles 0.505 m across with teal glowing seams; a lip and skirt carrying the Chiapas brocade frieze (BE CHON around PEJEL, three tiles a side); six sodium bollards on the corners | Hexagon of corner radius 3.3 m at y 0 (corners at ±30°, ±90°, ±150°), skirt to 3.75 m and 0.16 m down; bollards at r 3.45, lenses at 0.93 m | Seams presence (safe, ripples on top), rim onset (white row: the brocade keeps its colours), lenses rms | 6k |
  | Terrain | Cracked concrete slabs with moss and dirt, glowing circuit traces with nodes (the demo's ground lines), the river's bed carved in | From the skirt's foot to 100 m, level under every placement and the temple | Traces rms (safe, ripples) | 9k |
  | Heliconias ×24 | Upright inflorescences: nine boat-shaped bracts alternating up a zigzag rachis, in their pitch class's sonochromatic colour (GM-12); paddle leaves turned away from the deck | Ring A r 4.7, azimuth −70° (C) … +70° (B); ring B r 5.5 behind the player, C at −110° … B at +110° through 180°, 1.2× taller | pitchClass (per vertex; 45 % outside the highlighted scale, GM-28) | 1.1k each, merged |
  | Understory ×124 | 34 circuit monsteras (split leaves veined with traces, chrome joints), 48 ferns, 16 tall palms (9 m, ringed trunks with chrome bands), 26 purple mushroom clusters | r 5–26, seeded, clear of a 9° sightline to the temple (palms and monsteras of ±22°) and of the machines | Veins presence, ferns mid, fungi brilliance | 0.5–1.6k each, merged; LOD1 beyond 12 m |
  | Speaker stacks ×4 | 3.2 m stacks of three tolex cabinets with rounded edges, perforated steel grille baffles in steel frames, corner protectors and handles; five woofers (a cast, bolted flange, a rolled surround glowing magenta, a curved paper cone and a domed cap; 28–40 sides) and an exponential horn with a glowing lip, two bass ports; beside each, a column of tzolk'in day signs in their cartouches (the calendar wheel's glyphs) lit amber, on the side toward the deck's axis; a woven brocade banner (the mallets' grip figures) swaying in the wind | r 5.6 at ±38° and ±142° | Rings every note (rms, held up by the overall energy; they keep their magenta); cones pump on every note; glyphs rms; banner mid | 7.1k each |
  | Street lamps ×10 | 5.4 m sodium street lamps, their arms curving over the deck or the catwalk | Deck r 7.4 at −125°, −100°, 72°, 125° (clear of the sightlines to the temple and the signs); three each side of the catwalk | Lamps rms | 0.15k each |
  | Maya numeral stelae ×4 | Carved stone slabs, bar-and-dot glyph panels | r 8.6 at ±28°, ±125°, facing the deck | Glyphs onset | 2k each |
  | Note lanterns ×25 | Faceted crystals in chrome cages with cross finials on curved canes, one per note C3 … C5 | An arc behind the heliconias, r 6.4/7.2 (7.7 beside the speakers), −60° (C3) … +60° (C5), clear of the signs; tops 2.6 → 1.5 m left to right | Their note: the bar's glow in its colour, whitening when struck (NM_Lit note mode, TECH-10); 45 % outside the highlighted scale | 0.5k each, merged |
  | Ceiba towers ×7 (hero) | The Yaxché as the demo's towers (28–32 m): a buttress-flared skirt, a riveted plated trunk with collars and ribs, sap lines and a copper pipe, ring platforms with grating, railings and sodium bulbs, crown arms carrying a canopy of 40 hex solar panels | (r, az) (15.7, −149°), (16.1, −95°), (15.7, −37°), (16.2, 34°), (15.6, 138°), (31.9, −41°), (36.1, 42°); no trunk in the temple's corridor, no canopy in the cone toward the wheel | One band each for the panels (safe) and sap; platform bulbs rms | 3–4k tower + 1.3k canopy |
  | Ceibas ×22 (far) | Tower silhouette cards with faintly lit canopy tops | r 30–73 | Their band (safe) | Impostor cards |
  | Cables & fibres | 25 cables sagging between the towers' platforms with red sensor pods, band-coloured fibre arcs overhead, ground cables snaking toward the deck (not across its front) | Between the towers | Pods onset, fibres their band | 6k + 2.6k + 2.2k |
  | Epiphytes | Bromeliads (click) and shelf fungi (brilliance) on the towers' anchors | Four anchors per tower | click / brilliance | 0.2k each, merged |
  | Signage ×2 | Boards framed above and below by the brocade frieze: "SELVA LACANDONA · BIOSÍNTESIS · SECTOR 07 · CHIAPAS · MX" and "CEIBA·NET // YAXCHÉ · RESONANCIA ACTIVA · lo–hi Hz" (the live range, UI-12) in Chakra Petch | r 12.2 at −76° and +99°, y 4.6, facing the deck, hanging in 6 m truss gantries with spot lamps | presence / lowmid | 0.1k each + text; gantry 1k |
  | Temple-megastructure | Nine stepped terraces in the form of Yaxchilán and Bonampak, a central stairway with glowing risers, a summit temple of three lit doorways under a roof comb of rhombi; a steel-frame facade after the demo (columns per bay, floor slabs, dense fields of small lit window slits in cyan and warm), magenta tier edges, a brocade frieze along every tier; two lattice tower cranes with hanging loads, masts and corner beacons; the CEIBA·NET // YAXCHÉ screen with the live RESONANCIA ACTIVA line | (0, 0, 60), 40 × 40 m base, about 43 m tall | Windows rms, edges low, friezes presence (all safe), beacons onset; Surge floods the edges in the KeyColor | 40k (rig 12k) |
  | Skyline | 28 towers 60–150 m tall with setbacks, dense window fields, magenta top edges and rooftop beacons | r 150–260, behind and beside the temple | Windows rms (safe), beacons onset | 25k |
  | Calendar wheel (the crown) | A Maya calendar: the K'in sun at its heart, a ring of the 13 tzolk'in numbers in bar-and-dot, a ring of the 20 day signs in their cartouches (after Pitts, "The Maya Days"; Manik', Ok, Eb and Men, heads too fine for line art, hold SAT seeds), a halo of 20 rays | (0, 52, 62), r 9, facing the player's head | Core rms, rings presence, halo low (all safe) | 3k |
  | Sky dome | The demo's night: a violet zenith, the city's magenta-amber glow low over the temple, stratus banks, a faint Milky Way; hashed stars | Inverted sphere r 450 | Palette | 2k |
  | Machines ×7 | Generators, transformers and server cabinets on the industrial trim: displays, status LEDs, grilles, hazard corners, exhaust stacks | Seeded, r 9–24, outside ±22°, facing the deck | Displays presence, hazard lamps onset | 0.2–0.5k each, merged |
  | Pipe rack | A 30 m rack of H-frames carrying four pipes (copper, rust, galvanized), hazard lamps on every other frame | From r 9 at −122° outward, through the towers' widest gap | Lamps onset | 0.7k |
  | Catwalk | A 14 m grating walkway from the deck's back edge into the jungle, railings and amber edge lamps | Behind the player (−Z) from r 3.9 | Lamps rms | 0.6k |
  | River & sluice | Dark water with glowing caustic veins in a bed carved round the temple; a concrete sluice with copper spools, a grating walk and hazard lamps | From (52, 46) round the deck's right to (80, −26); sluice at (16.4, 0, 6) | Water band mid (safe, ripples); lamps onset | 0.3k + 0.8k |
  | Props | Crates, barrels, cable spools, junction boxes and weathered limestone ruins after Palenque (bevelled, moss-crusted blocks with lichen: a wall stub and a platform's corner), in 14 clusters | Seeded, r 6–22, outside ±22° | Junction-box LEDs presence; the ruins' lichen brilliance | 0.07–0.35k each, merged |
  | Drones ×96 | The demo's quadcopters (0.37 m): a domed body, four arms, octagonal rotor guards round their blades, skids; lamps at the nose and tail and a ring round the belly, a halo at the nose; each drifts round its home, its nose along its travel, banking into turns | Homes r 4.6–12.5, height 1.8–7, clear of the lamps, gantries and palms by their reach (and, under 4.2 m, of the heliconias, lanterns, speakers and machines) | Three sets: click, brilliance, onset | 0.4k each, instanced (3 draws) + one glow-card draw |

  - **Lighting (baked, 5.2):** Baked lights only: sodium at each bollard's lens (#FFC57C), a cyan overhead fill (0, 5.5, −0.5), a magenta back light toward the temple (0, 3, 9), a front fill (0, 2.2, −2.6) and the demo's moon; a hemisphere ambient. Emissive materials contribute to the bake. Light probes cover the deck (0.5 m grid up to 2.2 m) and the crown; one box reflection probe (512) at the deck. `_NM_KeyLight` = the cyan overhead direction for the marimba's specular. The bake runs on demand (`SelvaLighting`): only when a hash of its inputs changes.
  - **Fog:** exponential (the demo's), density `SelvaConfig.FogDensity = 0.012`, colour #35383C (linear 0.035, 0.04, 0.045) blended with the palette horizon (GM-17); the temple, crown and lasers at × 0.4 (the demo's megastructure fog), the skyline in the full fog (a silhouette); none on the sky.
  - **Playing (GM-18, follow-up 2):** the world moves and carries light with the music. Heliconias bounce on their pitch class (≤ 7 cm, the tips most); the understory lifts as each strike's ripple passes it (5 cm); a note lantern bobs and nods on its note (6 cm); the woofer cones punch toward the deck on every strike (3 cm) and their rings flare with every note; the solar panels flutter with their tree's band's energy (≤ 8 cm at the corners, about 2°); the drones hop as a strike's ripple reaches them (≤ 12 cm), their halos flaring. Pulses in the note's colour run up the sap lines in their band, up the whole temple (windows, tier edges and friezes), out along the fibres and over the ground's traces with the ripples, and the low notes run along the black cables. The temple, its cranes, the skyline's windows, the canopies, the ground's traces, the river, the calendar wheel and the deck's seams lean toward the colour of the notes you play and brighten while you play (the note tint, follow-up 3; the speakers keep their magenta); the temple also lights up from its base as you play, to its summit at a brisk pace (its fill: Intensity × 1.5 + the swell × 0.3). The machines' displays and a strip under the temple screen's text show the live spectrum (six bars of band energy). Small lit parts glow on with their band's energy; the world's idle glow lifts with Intensity.
  - **Surge:** the calendar's rings spin up (≤ 2°/s, XR-06), the temple's edges flood with the KeyColor, and 8 laser beams fan from the roof comb over the canopy (−35° … +35°, sweep ±6° at 0.05 Hz: at most 1.9°/s).
  - **Idle:** heliconias, understory and banners sway (≤ 5 cm, 0.1 Hz), the calendar breathes (3 % over 8 s), the drones drift wider.
  - **Nothing is excluded from the demo** since the Phase 10 follow-up: every element above is in, its detail rebuilt on the shared industrial trim (5.7) and kept within PERF-02 in the worst view.
- **GM-21 – GM-24 Other worlds (not shipping).** Synth Horizon, Abyss, Crystal Cavern and Celestial keep their v1.1 specs, code and scenes, out of the build. Selva Neón (v1.1 GM-23) is removed.
- **GM-25 Scenario switching (as built, inactive in v1).** With one shipping scenario, quick switch and the select panel are disabled; boot loads Selva.
- **GM-26 / GM-27 Looper and metronome (Phase 11, as specified in v1.1, with these decisions).** Console per UI-08.
  - One time base: `LoopStart` is the DSP time of offset 0, and every occurrence is LoopStart + k × length + offset, computed in doubles (no drift). Notes recorded in an overdub first play on the next cycle, so a live strike is never doubled; occurrences missed in a hitch longer than the 60 ms lookahead are skipped.
  - REC while Armed disarms (→ Empty). REC while Stopped restarts the loop at offset 0 and starts an overdub. PLAY/STOP while Recording closes the loop and stops; while Overdubbing it commits the layer and stops. An overdub with no notes is dropped.
  - UNDO while Armed or Recording → Empty; while Overdubbing it drops the layer being recorded.
  - Pause: a recording excludes the paused time; the loop and the metronome's grid shift by the pause, so playback continues where it was. PLAY restarts at offset 0 and moves the metronome's grid so offset 0 falls on the beat it was recorded on.
  - The metronome starts off each session; turning it on puts beat 1 (the accent) 60 ms ahead. A BPM change keeps the count from the next beat; BPM is saved (`BpmLast`).
  - Commands (the console, A and X) work only in Play while not paused; the loop keeps playing in other flow states. X tapped → UNDO; X held 1.0 s → CLEAR (its release does nothing); the console's CLEAR also needs a 1.0 s hold.
  - Loop notes sound at their bar (the nearest end bar after a range change) and go back on the StrikeBus when heard, for bars in range. Each REC, UNDO or CLEAR from A or X plays LooperToggle on that hand (the console's buttons play UiPress).
- **GM-28 Practice aids and scale configuration (changed UI).** As built (labels, scale highlight off by default, key C, Major pentatonic default, 5 scales, notes never disabled), with the mockup's controls (UI-06) and `_NM_ScaleMask` so the heliconias of out-of-scale pitch classes also dim to 45% while highlighting is on.
- **GM-29 Stats (as built).**

### XR — Interaction, comfort, session
- **XR-01 – XR-05, XR-08 – XR-10, XR-12 – XR-14 (as built).** XR-14: the RESONADOR panel stands on the other side.
- **XR-06 Comfort constraints (as built).** Rotating set pieces (the calendar wheel's rings) and sweeps (the lasers) stay ≤ 2°/s. Audio motion (GM-18) stays small and eased: no material moves more than 8 cm (`SelvaMaterials.MaxReactAmplitude`; the bounce is clamped so a material's amplitude is its furthest reach; the woofer cones 3 cm), the drones 12 cm; nothing within 2.5 m of the player moves; every bounce starts from rest (a damped spring), so nothing snaps.
- **XR-07 Photosensitivity (as built).** The reactivity table also scales the channels (GM-13b). The safety panel carries the warning and the Calm toggle (UI-02).
- **XR-11 Haptics (as built).** `Calibrated` plays when the height setup places the marimba. QuickSwitch is unused in v1.

### UI
- **UI-01 Panel standard (revised in Phase 8).** World-space uGUI, TMP, tracked-device raycaster, ray and poke. Menus at 1.2–1.8 m, yaw-only. Panels are built from the mockups' numbers: 1 canvas unit = 1 mockup px = 1.25 mm (`UIConfig.CanvasScale` 0.00125), so the mockups' smallest menu buttons (64 px) meet the 80 mm minimum target; option chips (52 px = 65 mm tall) and consoles 50 mm. UI sizes below are in units (mockup px), with mm in brackets.
- **UI-02 Safety panel (changed, mockup "Safety notice").** 920 × 700 units (1150 × 875 mm) at the v1.1 pose. Eyebrow "NEON MARIMBA · FIRST LAUNCH"; title "BEFORE YOU PLAY"; three sections — "Flashing lights and color" (the seizure warning), "Clear 1.5 × 1.5 m around you" ("You'll swing your arms while you play. Standing or seated both work."), "Calm visuals" (toggle, off by default: "The gentlest world reactions. Recommended if you're sensitive to light. Change it any time in Options › Visuals."); footnote "Big areas like the sky never flash quickly, at any setting."; Continue (primary, TRIGGER hint). Continue sets SafetyNoticeSeen and applies Calm if toggled.
- **UI-03 Height setup (changed, mockup "Height setup").** Replaces the calibration panel. 800 × 297 units (1000 × 371 mm), 1.4 m ahead, its top at eye height + 0.25:
  - Title "SET YOUR PLAYING HEIGHT"; "Hold both mallets where you'd like the bars, then pull either trigger. The marimba appears at that height."
  - Size cards Compact (3 octaves) / Standard (4.3 octaves · 52 bars) / Concert (5 octaves); hint "Compact suits seated play and small rooms. You can change size later in Options › Instrument."
  - A readout plate (560 × 76 units at 0.786 mm per unit: 440 × 60 mm; 0.8 m ahead on the panel's bearing at the mean mallet height + 0.25, following it smoothly): "BAR HEIGHT 94 CM" (live) | "TRIGGER Place marimba".
  - Ghost bars: dashed teal outlines of the chosen size's bars at the live mean head height − HeadRadius, clamped (GM-03 limits), replacing the v1.1 ghost plane.
  - Pulling either trigger while the ray isn't on a UI target places the marimba there (PlayHeight), plays Calibrated and the "Calibrated" notice, and continues to Play. From Pause → Adjust instrument it returns to Play.
- **UI-04 Choose a world (changed, mockup "World select").** Opened from Pause › Choose world, 1.5 m along the instrument's forward: "CHOOSE A WORLD", a line ("More worlds arrive in a later update. Every note you play changes the one you're in."), one 268 × 430-unit card per shipping world (a picture drawn from the world's palette, a NOW tag on the current world, the name, a line about the place, and chips for what the notes light and the reverb), and Close. In v1 it holds one card, Selva Lacandona ("Notes · Heliconias", "Forest"); selecting the current world just closes it. The five-card fan, the B/Y hints and the first-run world select return when more worlds ship.
- **UI-05 Pause (changed, mockup "Pause menu").** Two panels side by side on one canvas at the v1.1 pose: the menu (560 × 620 units, 700 × 775 mm) and Controls (380 × 620 units), 24 units apart:
  - Menu: eyebrow "SELVA LACANDONA · FOREST"; "PAUSED"; Resume (primary, MENU hint); Choose world (the current world as its hint; opens UI-04); Adjust instrument ("Redo height setup"); Options ("Practice, sound, comfort"); Quit.
  - Controls: Play — Swing a mallet; Turn 45° — Right stick; Slide an octave — Left stick ← →; Raise or lower 1 cm — Left stick ↑ ↓; Bring marimba back — Click left stick; Record · overdub — A; Undo · clear loop — Tap X · hold X; Menus — Point + trigger. (Next / previous world only when more than one scenario ships.)
- **UI-06 Options (changed, mockup "Options").** 1240 × 760 units (1550 × 950 mm), replacing the pause menu at its pose. A left rail (Practice, Instrument, Visuals, Sound, Comfort, with icons), "Settings save automatically", and Done (primary), which returns to the pause menu. Changes apply immediately and persist. Sliders (as in the mockup) snap to their setting's steps.
  - Practice: Note labels (cards Off "No labels" / Letters "C D E" / Solfège "Do Re Mi"); Scale highlight (toggle row "Dim the bars outside the scale"); Key (12 buttons C … B); Scale (Major, Minor, Major pentatonic with a DEFAULT tag, Minor pentatonic, Blues); Preview (the whole marimba at the chosen size, 37, 52 or 61 bars, drawn like the real instrument: naturals along the bottom and accidentals along the top, low notes on the left, bars shortening toward the high end; in wood, in-scale bars lit and out-of-scale bars dimmed, naturals named when they're wide enough, every bar with its note-colour underline; "PREVIEW · STANDARD · 52 BARS", "C MAJOR PENTATONIC", "Bars outside the scale dim. Nothing is disabled, so every bar still plays.").
  - Instrument: Size (cards with descriptions), Mallets (Soft "Warm" / Medium "Balanced" / Hard "Brighter"), Mallet angle (slider, shows "+10°"), Height (slider, cm), Distance (slider, cm), "Redo height setup", hint "Or flick the left stick while playing: left/right slides an octave, up/down moves 1 cm."
  - Visuals: Reactivity cards (Calm / Standard DEFAULT / Vivid with descriptions), the "Flash safety is always on" note; Reactive debug (development builds only).
  - Sound: Master, Instrument, Ambience, Metronome (sliders 0–10 shown as %), World reverb (toggle, "The forest's own space around you."), Vibration (toggle).
  - Comfort: Seated mode (toggle with description), Handedness (Left-handed "Looper console on your left" / Right-handed), "Always on" notes.
- **UI-07 Notices (restyled).** Texts as built, V2 style.
- **UI-08 Looper console (changed, mockup "Looper console" / "Looper states").** A 700 × 450 mm in-world panel (560 × 360 canvas units at `UIConfig.LooperScale` = 1.25 mm, UI-01's scale) beside the player on the dominant side (`SidePanelPose.BesidePlayer`): its center `LooperRadius` 0.75 m from where they stand, straight out to the side and facing them, so they turn to it; when the marimba is too close for that, it swings back just far enough that its nearest point stays `LooperFrontClear` 0.08 m on the player's side of the naturals' front edge (5 cm clear of the front fascia), at most about 110° at the closest distance; `LooperHeight` 0.40 above the naturals' top, like a monitor over the marimba, so it follows the play height; tilted 20°; the RESONADOR mirrors it (UI-12). It's poked with a mallet tip (`XRPokeInteractor.pokeDepth` = `PokeDepthMm` 10) or pointed at with the ray; it takes input only in Play while not paused. Header "LOOPER", a status chip (Ready, "Armed · play a note", Recording, "Overdub · layer 2", "Playing · 2 of 4", Stopped) and the time "0:07 / 0:32" (the position, then the loop's length, or the 32 s limit while there is no loop); four lanes L1–L4 with note-coloured event dashes, a playhead and a magenta fill on the lane being recorded; REC (96 units, round, magenta; it glows while armed or recording and dims at 4 layers) with an "A" hint; 64-unit tiles UNDO ("X tap"), CLEAR ("hold X", filling while held) and PLAY/STOP (added at the human's request); the metronome's toggle, BPM − value + (100 by default, steps of 5), 4 beat dots (the current beat lit) and "Loops snap to whole bars" or "Free timing". Every target is at least `ConsoleMinButtonUnits` = 54 units (67.5 mm; UI-01 asks for 50 mm); the toggle's is widened by an invisible hit area. The marimba kit's stand stands under it (GM-11b).
- **UI-09 Title card (restyled).** "SELVA LACANDONA" on boot in Chakra Petch 700.
- **UI-10 Entitlement failure panel (Phase 13).** As v1.1, V2 style.
- **UI-11 V2 design language (changed, mockup "Selva Lacandona UI kit").** All tokens in `UITheme`:

  | Token | Hex | Used for |
  |---|---|---|
  | Void / Panel | #05070C / #070D13 | Background, panel face (92% opacity) |
  | Ink / Dim | #DBF5F1 / #86A9A6 | Text, secondary text |
  | Low | #FF2E97 | CTA buttons, selected cards, REC |
  | Lowmid | #FF7A2A | Warnings, the CEIBA·NET accent |
  | Mid | #A6FF00 | Success |
  | Presence | #39F5E0 | Focus, toggles, hairlines, the hover ray |
  | Brilliance / Click | #4D7CFF / #B05CFF | Meters, accents |
  | Amber (onset) | #FFB347 | Hints, mono labels, the onset meter |
  | Note colours | GM-12 | Note chips, preview, looper dashes |

  - Type: Chakra Petch 700 (titles, uppercase), Chakra Petch 500 (body, labels), IBM Plex Mono 500 (eyebrows, numbers, hints). Sizes follow the mockups (units): titles 47–50 (Options pages 29), headings 23–24, body 17–19, buttons 19–22, mono labels 14–15, chips 13–14, notice 28, title card 96 (120 mm). ♯ ↕ µ and the arrows fall back to a Liberation Sans SDF (OFL).
  - Shapes: panels, cards and chips with 6-unit chamfered corners and a 1.5-unit Presence hairline (22% at rest); primary buttons with the top-left and bottom-right corners cut 12 units (the mockups' clip-path); selected cards outlined in Low with a soft glow that follows the chamfers; toggles 76 × 44 units (95 × 55 mm; on = Presence); a generated 9-slice chamfer sprite set replaces the rounded sprites.
  - States: hover = Presence hairline at 100% with a 4-unit ring + 2-unit lift; pressed = 1-unit drop + UiPress; disabled = 40% opacity. Translucent colours are compensated for linear-space blending, so they read like the mockups' sRGB blend (`UITheme.Fade`).
  - Icons: line icons (Practice, Instrument, Visuals, Sound, Comfort, Choose world, Adjust, Options, Quit, Resume, Undo, Clear, Metronome, Check, Rec, and the Safety notice's Flash, Space and Eye) rendered at 96 px from the mockups' SVG paths by the Blender build script `kit/UI/LineIcons.py` (5.7).
- **UI-12 RESONADOR panel (new, mockup).** A 560 × 360-unit in-world display at UI-01's 1.25 mm per unit (700 × 450 mm) beside the player on the side opposite the looper console, its mirror (`SidePanelPose.BesidePlayer`): its center `ResonadorRadius` 0.75 m from where they stand, straight out to the side, or swung back when the marimba is close so its nearest point stays `ResonadorFrontClear` 0.08 m on the player's side of the naturals' front edge; its center `ResonadorHeight` 0.40 m above the naturals' top, turned to face the player and tilted 20° back, so no bar or rail passes through it at any size, slide or distance. Ray-transparent: header "CEIBA-07 · N CH" (N = bar count) and "RESONADOR"; 8 horizontal meters (low, lowmid, mid, presence, brilliance, click in their colours; rms in Ink; onset in Amber), each with a 0–99 readout, updated at 30 Hz with TMP SetText (no allocations). The signage text "RESONANCIA ACTIVA · lo – hi Hz" shows the current size's lowest and highest frequencies (Standard: 110.0 – 2093.0 Hz); the signage itself arrives with the world in Phase 10.

### AUD — Audio
- **AUD-01 – AUD-04, AUD-06, AUD-07 (as built).** AUD-02 reverb Forest; AUD-04's Clicks category is labelled "Metronome" in the UI.
- **AUD-03 Ambience (Phase 10 as built).** Selva's bed is `Audio/Selva/Selva_NightBed.wav` (`SelvaBedGenerator`, seeded): the demo's night jungle as filtered noise, so nothing in it has a pitch — crickets, katydids and frogs over a low industrial rumble and the canopy's swell — a 24 s mono loop at −12 dBFS with a 0.5 s equal-power seam.
- **AUD-05 UI and click sounds (as built).**

### TECH
- **TECH-01 – TECH-05, TECH-07, TECH-08, TECH-12 (as built).** TECH-03: Bootstrap loads the one shipping scenario.
- **TECH-06 Setup scripts (extended).** Art is built by the Blender build (5.7) before the Unity setup; Run All imports, bakes meshes, wires materials and bakes lighting. A second run changes nothing.
- **TECH-09 Pooling (as built).** Plus 96 drones (instanced from cached matrices, their halos one particle system written in place) and 8 lasers.
- **TECH-10 Shaders (changed).** Hand-written HLSL URP shaders, SRP Batcher compatible, single-pass multiview. New:
  - `NM_Lit`: PBR-lite (albedo, normal, ORM, emissive maps; GGX specular from the reflection probe and `_NM_KeyLight`; diffuse from lightmaps or light probes), the demo's exponential fog from `_NM_Fog` (`_FogScale` per material; emission shines through: lerp(fog, lit, f) + E × (1 − 0.6 (1 − f))), reactive emission and albedo (GM-18), SRP Batcher. Keywords (`shader_feature_local`): `_NM_LIGHTMAP` (static) / probes (dynamic); one emission mode: per material (one table row), `_NM_EMISSIVE_SLOTS` (up to three rows weighted per vertex by COLOR.rgb, each with an optional Surge flood in the KeyColor), `_NM_VCHANNEL` (the channel per vertex in TEXCOORD3.x, lit in its lane or band colour; pitch classes at 45 % outside the highlighted scale) with a note mode for the note lanterns (TEXCOORD3.y = a MIDI note: its bar's `_NM_BarGlow` in `_NM_BarColor`, whitening toward the peak, from `_NM_BarLowMidi`; dark outside the range), or `_NM_INLAY` (the marimba kit: TEXCOORD1 = (bar index or glow slot, channel), TEXCOORD2 = (idle, peak), COLOR = (tint, mask). A bar or slot lights its masked faces in `_NM_BarColor[i]` with `_NM_BarGlow[i]`, whitening by `_InlayWhiten`, and dims the bar outside the highlighted scale; otherwise a channel lights them in the tint; never with `_NM_LIGHTMAP`, whose UV it uses); `_NM_WIND` (sway ≤ 5 cm × Idle at 0.1 Hz, weighted by COLOR.a), `_NM_ALPHACLIP`, `_NM_RIPPLES` (deck and terrain), and the audio reactions (GM-18): `_NM_REACT` (motion weighted per vertex by TEXCOORD2 = weight, phase, from Blender's Motion UV set or `StaticCombiner`: a bounce up with a nod toward the deck, a pump toward the deck, or a flutter on a band's energy, each optionally waiting for the strike's ripple), `_NM_PULSE` (light along world height, UV0.x or the distance from the deck, on the emissive map or, for thin geometry, everywhere), `_NM_EQ` (six bars of band energy in LED cells inside a UV rect) and, without a keyword, the note tint (`_TintAmount`, `_TintSlots`, `_SwellLift`: the slots lean toward `_NM_NoteTint`'s hue and lift with its swell) and the fill (`_FillBase`, `_FillHeight`, `_FillSoft`, `_FillBoost`: the emission lifts below a soft line that rises with Intensity and the swell). The Meta pass bakes the idle emission. `ReactiveEmissionModel` mirrors the emission, the bounce and the pulses in C# for tests.
  - `NM_Sky` (the palette gradient under the demo's equirectangular sky map, haze, hashed stars, one flash-limited channel), `NM_Impostor` (far ceibas: alpha-tested cards lit by their band's safe channel, a horizon tint, fog), `NM_Glow` (the drones' halos, lasers; channel and fog options — extended from v1.1).
  - `NM_RippleSurface` gains a Hex mode (seams + ripples).
  - The v1.1 unlit shaders stay for the non-shipping worlds.
- **TECH-11 Platform services (changed).** Achievements: FIRST_SURGE, LAYER_CAKE (a 4-layer loop), THOUSAND_NOTES (TotalNotes ≥ 1000), FULL_SPECTRUM (all 6 band channels ≥ 0.8 within one second). WORLD_TOUR returns with the other worlds.
- **TECH-13 Art pipeline.** Section 5.7.

### PERF
- **PERF-01** 90 Hz (or the rate XR-12 selects) sustained on PICO Swan; 72 Hz fallback logged.
- **PERF-02** ≤ 150 draw calls and ≤ 400k visible triangles in the worst view (Selva during a Surge with the Options panel open and a 4-layer loop); environment ≤ 300k and ≤ 100 draws in its worst view from the deck (a test counts every renderer whose bounds a 120° × 100° frustum at eye height touches, over eight headings, the drones in full), ≤ 700k in the whole scene; marimba ≤ 60k. The whole worst view is tested too (Phase 12): the world's worst heading, the Standard marimba and every Bootstrap renderer, and the Options panel, RESONADOR, looper console and notice. UI draws are counted as one per distinct material and texture on each canvas (as uGUI batches them).
- **PERF-03** No realtime lights or shadows. Static scenery is lightmapped. Repeated props (heliconias, understory, lanterns, speakers, machinery and props, towers, epiphytes) are merged in the Editor into a few meshes per material (`StaticCombiner`: each copy keeps its own lightmap cell and channel; the SRP Batcher takes precedence over GPU instancing, and the player never leaves the deck). Understory beyond 12 m uses LOD1; far trees are impostor cards; the drones are GPU-instanced (per-instance light probes). The URP asset supports no main-light shadows (Phase 12). The ceibas have no LOD1; the five heroes stand at about 16 m.
- **PERF-04** MSAA 4x, HDR off, render scale 1.0, SRP Batcher on, depth and opaque textures off, fixed foveated rendering at Med (`PXR_ProjectSetting.foveationLevel`, applied by PXR_Manager), single-pass multiview, Vulkan. Post-processing off: the bloom experiment (Phase 12) is a disabled global Volume that only a development build's switch turns on.
- **PERF-05** 0 B GC allocation per frame while playing.
- **PERF-06** ≤ 8 s from launch to the first interactive panel.
- **PERF-07** ≤ 800 live particles, ≤ 40 transparent draw calls in PERF-02's worst view, UI included. The UI's shape sprites and line icons are packed in one uncompressed Sprite Atlas (`UI_Atlas`, Sprite Atlas V2), so a panel draws in a few batches.
- **PERF-08** Audio as built.
- **PERF-09** Textures: ASTC 6x6 (albedo, ORM), ASTC 4x4 (normal maps and emissive maps, whose thin shapes show 6×6 blocks), mipmaps on; the UI atlas, the bar-label atlas and the fonts are uncompressed. Total texture memory ≤ 256 MB including lightmaps, counted over everything the build scenes use.

## 5. Technical foundation
### 5.1 Stack & versions (recorded in Phase 0)
| Component | Version | Notes |
|---|---|---|
| Unity | 6000.0.73f1 | R14 fallback taken; PICO MCP Extensions need ≥ 6000.0.73f1 |
| URP | 17.0.4 | Mobile URP asset |
| PICO Unity SDK | `com.bytedance.pico.xr` 6.1.1, git `Pico-Developer/PICO-Unity-SDK?path=/XR#main` | Pinned by packages-lock; confirm the platform APIs in Phase 13 |
| XR Plug-in Management | 4.6.1 | |
| XR Interaction Toolkit | 3.4.0 | Starter Assets sample |
| XR Core Utils | 2.5.3 | |
| Input System | 1.20.0 | |
| uGUI + TextMeshPro | 2.0.0 | |
| Test Framework | 1.6.0 | |
| Template packages | PICO MCP Extensions, AI Assistant, Spatial Adapter | Kept from the PICO CLI template |
| Blender (outside Unity) | 5.2 LTS (≥ 5.1) | Phase 7 |
| Blender Lab MCP | add-on ≥ 1.0.3, server `blender-mcp` ≥ 1.0.2 from projects.blender.org/lab/blender_mcp | Phase 7; not the PyPI package of the same name (5.7) |
| Fonts | Chakra Petch, IBM Plex Mono | SIL OFL 1.1, TTFs and OFL.txt committed (Phase 8) |

### 5.2 Project settings
As built, plus (Phase 10): Baked Global Illumination on for Scenario_Selva (`Config/Lighting/SelvaLighting.lighting`: Progressive GPU, 8 texels/m near the deck, 24 on it and 2 far, max lightmap 2048, compressed, baked AO, non-directional), Realtime GI off, Baked lights only. The light probe group and the reflection probe live in Scenario_Selva (Bootstrap's went) and are tetrahedralized after the additive load. The bake runs on demand: `SelvaLighting.BakeLightingBatch` (batch mode with a graphics device) bakes only when the hash of its inputs differs from `SelvaLightingStamp.asset`. Fog is a shader global, not RenderSettings fog.

### 5.3 Architecture
As built (archive 5.3), except that the project's own folders now sit directly under `Assets/` (moved out of `Assets/_Project/` on 2026-10-22; the archive and PROGRESS.md still show the old paths). Path shorthands: `R/` = `Assets/Scripts/Runtime/`, `E/` = `Assets/Scripts/Editor/`, `T/` = `Assets/Tests/EditMode/`, `S/` = `Assets/Shaders/`. Package samples and third-party folders (Samples, TextMesh Pro, XR, XRI, Settings, Resources) stay at the root too. The Editor opens on Bootstrap and Play always starts from it (`E/BootstrapSceneStartup.cs`). Plus:
```
ArtSource/Blender/            Blender build scripts (5.7): lib/, kit/<Area>/<Asset>.py, ui/icons/, build_all.py,
                              export_manifest.json; *.blend and renders/ are git-ignored
Assets/
  Art/Models/<Area>/          FBX exported by the Blender build (no PH_ prefix)
  Art/Textures/<Area>/        Textures baked by the Blender build
  Art/Meshes/                 Unity mesh assets baked from the FBX by ArtMeshBaker (shader channels added)
  Art/UI/Fonts/               ChakraPetch-*.ttf, IBMPlexMono-*.ttf, OFL.txt, generated TMP font assets
  Art/UI/Icons/               Icon_*.png (Blender renders)
  Scripts/Editor/Art/         ArtModelPostprocessor, ArtTextureImporter, ArtMeshBaker, ReactiveMaterialTable tools
  Scripts/Runtime/Scenarios/Selva/   SelvaLacandonaLayout and reactors (replacing Selva Neón)
docs/                         PRD.md, PROGRESS.md, SETUP.md, SIGNING.md, ART_PIPELINE.md (Phase 7), archive/PRD_v1.1.md
README.md, scripts/          Overview; create-dev-keystore.ps1, check-setup.ps1 (a new machine's prerequisites)
```

### 5.4 Input map
As built, except: world switching (B/Y) is inactive in v1; the height setup places the marimba with either trigger (UI-03; Play/TriggerLeft and Play/TriggerRight, `triggerPressed`) instead of holding A.

### 5.5 Performance budget
| Metric | Budget | Measure with |
|---|---|---|
| Refresh rate | 90 Hz sustained (fallback 72) | PICO Metrics HUD |
| Frame time | ≤ 11.1 ms (target ≤ 9.5 ms) | Metrics HUD, Profiler |
| Draw calls | ≤ 150 (environment ≤ 100, marimba ≤ 12, UI ≤ 25) | Frame Debugger |
| Visible triangles | ≤ 400k (environment ≤ 300k, marimba ≤ 60k) | Profiler Rendering |
| Lights | No realtime lights; baked lightmaps and probes | Scene audit |
| Transparency | ≤ 800 particles, ≤ 40 transparent draws | Profiler, Frame Debugger |
| Textures | ASTC; ≤ 256 MB including lightmaps | Memory Profiler, import audit |
| GC | 0 B per frame while playing | Profiler, AllocationTests |
| Main thread | ≤ 6 ms | Profiler |
| Audio | DSP ≤ 25%; same-frame Play() | Profiler Audio, LatencyProbe |
| Boot | ≤ 8 s to the first panel | Stopwatch |

### 5.6 Persistence and platform services
As built. No new settings fields: the Calm toggle writes Reactivity, the size cards write Range.

### 5.7 Art pipeline (Blender + Blender Lab MCP)
- **Tools.** Blender 5.2 LTS. The official Blender Lab MCP server (projects.blender.org/lab/blender_mcp): the "Blender MCP" add-on from the Blender Lab extension repository (lab.blender.org), and the MCP server `blender-mcp` (Python ≥ 3.10) launched by Claude Code over stdio. **Name clash:** the PyPI package `blender-mcp` is an unrelated community server, so the project never runs `uvx blender-mcp`; `.mcp.json` launches the official server from its git source pinned to a release tag: `uvx --from "git+https://projects.blender.org/lab/blender_mcp.git@<tag>#subdirectory=mcp" blender-mcp` (tag recorded in Phase 7).
- **What the MCP is for.** `search_api_docs` / `get_python_api_docs` before any bpy call; `execute_blender_code` to author and iterate in the open Blender; `get_objects_summary`, `get_object_detail_summary` and the blend-file summaries to inspect; `get_screenshot_of_area_as_image`, `render_thumbnail_to_path` and `render_viewport_to_path` for visual review; the `*_for_cli` variants for background checks. The result of every authoring session is saved into the asset's build script; nothing ships from a hand-edited .blend.
- **Security.** The server runs LLM-generated Python in Blender without guards (Blender Lab's warning). The add-on listens on localhost only and auto-start stays off (the human starts it per session); build scripts touch only the repo's ArtSource and Assets/Art folders, make no network calls and run no other programs; .blend files are saved before running code.
- **Source of truth.** `ArtSource/Blender/kit/<Area>/<Asset>.py`: one deterministic script per asset (`build(ctx)`, seeded, bpy only), building the high-poly, the game mesh and its LODs, UVs, and the materials it bakes to textures. Shared helpers in `lib/nm_blender.py` (units, naming, LOD, bake, export). `.blend` files and renders are git-ignored.
- **Build.** `"<BLENDER>" --background --factory-startup --python ArtSource/Blender/build_all.py -- [--only <Asset>]` builds every asset whose script, lib or inputs changed (SHA-256 in `export_manifest.json`) and exports: FBX to `Assets/Art/Models/<Area>/<Asset>.fbx` (meters, +Y up, −Z forward → Unity +Z, mesh only, no materials, no animation), textures to `Assets/Art/Textures/<Area>/` (albedo, normal, ORM, emissive PNGs at their budget size). Unchanged assets aren't re-exported, so a second build changes nothing.
- **Textures.** Built procedurally in Blender (shader nodes, noise, curvature, AO) and baked: hormiguillo wood, concrete, galvanized steel, gunmetal hull, hazard paint, grating, hex deck, PCB leaf, Maya stela, marquetry, sky. Trim sheets and atlases keep material counts low.
- **The industrial trim (Phase 10 follow-up).** `SelvaTrim` (2048², `kit/Selva/_trim.py`): full-width bands that tile in u, after the demo's shared materials, ordered dark to light so thin, far parts sample clean mips: gunmetal hull, cable rubber, black anodized, grilles, displays, lamp lenses, hazard paint, rusted steel, copper, grating, galvanized and brushed steel, riveted tower plating, concrete. Every hardware module (towers, platforms, cables, machines, pipe rack, catwalk, street lamps, gantries, sluice, props, drones) maps onto it, so they share one material: `AR_Industrial` (lightmapped) or `AR_IndustrialProbe` (moving and thin parts), slots displays (presence), hazard lamps (onset) and sodium lamps (rms); the drones' per-set twins `AR_Drone_A/B/C` put their lamps on their set's row.
- **Unity import.** `ArtModelPostprocessor` (scale 1, no materials, cameras, lights or animation, normals imported, read/write off except the marimba and Selva kits (the setup reads them), no lightmap UV generation unless the FBX lacks UV2) and `ArtTextureImporter` (5.5 formats, sRGB off for normal/ORM).
- **Mesh contract.** Blender owns shape, pivots, UV0 (textures), UV1 (lightmap, non-overlapping, for static meshes), UV2 "Motion" (audio-motion weight and phase, for the parts that move with the music: the woofer cones, the solar panels) and vertex colour (wind weight for foliage; the marimba kit's emission mask in R). Unity owns every reactive channel: `ArtMeshBaker` turns each imported mesh into an `.asset` under `Art/Meshes/`, and the per-bar and per-part channel data is written when the kit is assembled (InstrumentMeshBuilder) or baked (the mallets). EditMode contract tests check every baked mesh against its shader's needs and its budget.
- **Reactive material table.** `Config/ReactiveMaterialTable.asset` lists each reactive material with its channel, safe flag, emission colour, idle/peak emission and idle/peak albedo — seeded from the demo's 81 reactive groups (GM-20) plus the marimba kit's five frame lights (Phase 9), and tuned in Phase 10. The setup applies it to the NM_Lit materials; a test checks that every large-area material uses a safe channel.
- **Kits per size.** The marimba frame, rails and resonators are modules (end frames, rail and hull segments, resonator tubes, cable runs) that InstrumentMeshBuilder assembles from the layout for Compact, Standard and Concert; modules stretch only along their length axis. As built: `kit/Marimba/MarimbaWood|MarimbaHardware|MarimbaEmissive.py` (one per texture set, sharing `_marimba.py`) export each module as `<Asset>_<Module>.fbx` and a JSON sidecar with its stretch (axis, length, rigid start and end zones, u tile); the modules import readable, and SetupPhase9 bakes them into `Config/MarimbaKit.asset`. `KitModule` keeps the end zones rigid, maps the core linearly and shifts u where the texture tiles; bars also fit their width.
- **The Selva kit (Phase 10).** `kit/Selva/` scripts share `_selva.py` (a mesh `Builder` for faces, grids and lathes; numpy texture helpers: FFT noise, antialiased strokes, normal maps; sidecar export) and reuse `kit/Marimba/_marimba.py` and `_brocade.py`, declared in `DEPENDS`; each reads `ArtSource/selva_layout.json`, declared in `INPUTS` (both join the build hash). The layout file is written by `SelvaLayoutExport` from `SelvaLacandonaLayout`, and a test keeps it current. Modules export as `<Asset>_<Module>[Lod1].fbx` with a JSON sidecar (budget, lightmapped or not, anchor points) that `ArtMeshBaker.BakeKit` bakes; `SelvaWorldBuilder` places and merges them under `Scenario_Selva/ScenarioRoot/World`. Corner colour carries the emission-slot weights (rgb) and the wind weight (a). Brocade (the deck rim, banners, sign frames, the temple's friezes) is drawn white and coloured as the weavers do; its rows emit white so the picture keeps its colours. As built: SelvaDeck, SelvaTerrain, SelvaSky, SelvaFoliage, SelvaHardware, SelvaCeiba, SelvaImpostor, SelvaMegastructure, SelvaCalendar, SelvaTrim, SelvaMachinery, SelvaDrone, with MayaStela from Phase 7. The world's art is reviewed in Unity render checks and the emulator only (the human's choice for Phase 10).
- **Licensing.** Every shipped mesh and texture is made by our Blender scripts. No downloaded models, textures or HDRIs; the demo is reference only (Q7).
- **Review.** Each asset gets a Blender render and a Unity render check; the human approves the look before it replaces its placeholder.

## 6. Content inventory
| Item | Path | Phase | Plan |
|---|---|---|---|
| Bootstrap scene | Assets/Scenes/Bootstrap.unity | P0–P6, P9 | As built; its probes (P9) moved to Scenario_Selva in P10 |
| Selva Lacandona scene | Assets/Scenes/Scenario_Selva.unity (+ Scenario_Selva/ lightmaps) | P7, P10 | Gray box (P7) → the World (P10), baked on demand |
| Other world scenes ×4 | Assets/Scenes/Scenario_{SynthHorizon,Abyss,CrystalCavern,Celestial}.unity | P1–P5 | Kept, not in Build Settings |
| Marimba kit | ArtSource/Blender/kit/Marimba/*.py → Art/Models/Marimba/ | P9 | Bars, frame modules, resonators, frieze, mallets, console stand |
| Selva kit | ArtSource/Blender/kit/Selva/*.py → Art/Models/Selva/ | P7 (stela pilot), P10 | GM-20 elements; merged meshes in Art/Meshes/Selva/Merged/ |
| Textures | Art/Textures/{Marimba,Selva,Shared}/ | P7–P10 | Blender bakes (5.7) |
| Baked meshes | Art/Meshes/*.asset | P7–P10 | ArtMeshBaker |
| Marimba samples | Audio/Placeholder/Marimba/PH_Marimba_*.wav (183) | P2, P7 | Regenerated with charleo |
| Ambience | Audio/Selva/Selva_NightBed.wav | P4, P10 | The night bed (AUD-03); the other worlds keep their PH_Amb_ beds |
| UI and click sounds | Audio/Placeholder/UI/PH_{UiPress,Click,ClickAccent}.wav | P6, P11 | AUD-05 |
| Shaders | Assets/Shaders/{NM_Lit,NM_Sky,NM_Impostor,NM_Glow,NM_RippleSurface,…} | P7–P10 | TECH-10 |
| Fonts | Art/UI/Fonts/ | P8 | Chakra Petch, IBM Plex Mono (OFL) |
| UI sprites and icons | Art/UI/PH_UI_Chamfer*.png, Art/UI/Icons/Icon_*.png | P8 | Generated chamfer sprites; Blender icon renders |
| UI panels | Prefabs/UI/{SafetyPanel, HeightSetupPanel, PauseMenu, ControlsPanel, OptionsPanel, Notice, TitleCard, ResonadorPanel, LooperConsole, EntitlementFailedPanel}.prefab | P8, P11, P13 | UiFactory with V2 tokens |
| Label atlas | Art/UI/PH_LabelAtlas.png | P6, P9 | Re-baked in Chakra Petch (P9) |
| Reactive material table | Config/ReactiveMaterialTable.asset | P7, P10 | From the demo's reactive groups |
| Store art | ArtSource/Blender/store/ → Art/Store/ | P13 | App icon and cover renders |

Placeholders keep the PH_ prefix; final Blender art doesn't.

## 7. Phases
### Completed (v1.1 specs in docs/archive/PRD_v1.1.md; results in docs/PROGRESS.md)
| Phase | Delivered | Changed by v2.0 |
|---|---|---|
| 0 — Project setup | Stack, signing, build, emulator | — |
| 1 — XR foundation | Rig, comfort, session, placement | — |
| 2 — Playable marimba | Layout, strikes, voices, samples, bar visuals | Samples regenerated with charleo (P7); visuals replaced by the kit (P9); chromatic colours (P7) |
| 3 — Reactive engine & Synth Horizon | Reactive state, flash safety, Surge, Idle, ripples | Channels added (P7); Synth Horizon out of the build |
| 4 — Switching, ambience, reverb; Abyss, Crystal Cavern | ScenarioService, beds, reverb | Switching inactive in v1; Abyss and Cavern out of the build |
| 5 — Selva Neón & Celestial | Five worlds | Selva Neón removed (P7); Celestial out of the build |
| 6 — Menus, options, practice aids, persistence | Panels, settings, save, labels, scales | Every panel restyled to V2 (P8); calibration → height setup; select panel hidden |

### Phase 7 — Selva-only build, reactive channels & art pipeline
**Goal:** The build holds Bootstrap and a gray-box Selva Lacandona only, boots there, and hides world switching. Notes use the chromatic colours, the reactive channels drive the globals, the marimba voice has its charleo, and the Blender pipeline (Blender Lab MCP, build scripts, import, contract tests) takes one real asset — a Maya numeral stela — from a script to a lit, reactive object in the scene.
**Depends on:** Phase 6
**Implements:** 2.2 (one world), GM-10, GM-12, GM-13b, GM-15 (bands), GM-18 (channels), GM-19, GM-25 (inactive), TECH-13, 5.7
**Claude Code tasks:**
1. `ScenarioDefinition.Shipping` (bool; only Selva true). SetupPhase7 sets Build Settings to Bootstrap + the shipping scenes; ScenarioService boots the first shipping scenario when LastScenario isn't shipping; GameFlow skips the first-run select when one scenario ships; PauseMenuView hides Worlds; ScenarioQuickSwitch is inactive. Update the build-scene test.
2. Selva Lacandona: DisplayName "Selva Lacandona", GM-17 palette, Forest reverb. Delete Selva Neón (`SelvaLayout`, `FlowerBloom`, `BloomTimeline`, the jaguar, steles and fireflies code, their tests and generated assets). SetupPhase7 rebuilds `Scenario_Selva`'s Generated root as a gray box: the hex deck (NM_RippleSurface Hex mode), a ground disc, the sky (NM_Sky placeholder gradient) and PH_ markers at the GM-20 positions.
3. GM-12 chromatic colours in `PitchColorMap` (remove HueOffset), and update its tests.
4. `R/Reactive/ChannelState.cs` (GM-13b) with safe channels through FlashLimiter (GM-15); ReactiveGlobals pushes `_NM_Channels`, `_NM_ChannelsSafe`, `_NM_ChannelColor`, `_NM_Fog`, `_NM_KeyLight`, `_NM_ScaleMask` (GM-18).
5. GM-10 charleo in `ModalMarimbaSynth`; regenerate the 183 clips.
6. Art toolchain (human first installs Blender 5.2 LTS and the Blender Lab add-on): add the `blender` server to `.mcp.json` (5.7, pinned tag); verify the tools and record the list and versions in PROGRESS.md; write `docs/ART_PIPELINE.md` (setup, rules, commands); add the Blender path, the build command and the art rules to CLAUDE.md; git-ignore `*.blend`, `*.blend1` and `ArtSource/Blender/renders/`.
7. Create `ArtSource/Blender/{lib/nm_blender.py, build_all.py, export_manifest.json}`, `E/Art/{ArtModelPostprocessor,ArtTextureImporter,ArtMeshBaker}.cs`, `R/Config/ReactiveMaterialTable.cs` (+ asset seeded from the demo's groups), and `S/NM_Lit.shader` (static/lightmap and dynamic/probe paths, reactive emission, fog, instancing).
8. Pilot asset: `kit/Selva/MayaStela.py` (carved concrete slab, dots-and-bars glyph panel, textures baked) → FBX + textures → baked mesh → 4 instances at the GM-20 stela positions with NM_Lit (onset glyphs). Until Phase 10's bake, NM_Lit's static path falls back to probes.
9. SetupPhase7, Run All, compile, tests, render check (the stela in Blender and in Unity), dev APK.

**Files:** Create: `R/Reactive/ChannelState.cs`, `R/Config/ReactiveMaterialTable.cs`, `S/{NM_Lit,NM_Sky}.shader`, `E/Art/*.cs`, `E/Setup/SetupPhase7.cs`, `ArtSource/Blender/**`, `docs/ART_PIPELINE.md`, tests / Modify: `R/Instrument/PitchColorMap.cs`, `R/Reactive/{ReactiveGlobals,FlashLimiter}.cs`, `S/{NM_Common.hlsl,NM_RippleSurface.shader}`, `R/Scenarios/Common/{ScenarioDefinition,ScenarioService}.cs`, `R/UI/{GameFlow,PauseMenuView}.cs`, `E/Audio/ModalMarimbaSynth.cs`, `E/Setup/SetupRunner.cs`, `.mcp.json`, `.gitignore`, CLAUDE.md / Delete: `R/Scenarios/Selva/*` (Selva Neón) and its tests
**EditMode tests:** `ChannelStateTests.C4_FundamentalInLowMid_PartialsInPresenceAndBrilliance`, `Click_EveryStrike`, `Decays_PerBand`, `LoopStrike_Scaled0_6`, `NoAllocations`; `FlashSafetyTests.Bands_5Hz10Hz_PeakToTrough` (every level); `PitchColorMapTests.Chromatic_C_Red_B_Rose`; `ModalMarimbaSynthTests.Charleo_BandEnergyAround6f`; `ShippingTests.BuildScenes_BootstrapAndSelvaOnly`, `GameFlow_OneShipping_NoSelect`; `ArtMeshBakerTests.Stela_BudgetAndChannels`; `ReactiveMaterialTableTests.LargeAreaMaterials_UseSafeChannels`.
**Human editor steps:** Install Blender 5.2 LTS and the Blender Lab "Blender MCP" add-on; start its server when asked. Look at the stela in Scenario_Selva.
**Device acceptance (emulator):** boots into the Selva gray box with no exceptions; the deck, sky and four stelae render; no world switching.
**Perf gate:** none (hardware).
**Out of scope:** the V2 UI, the marimba kit, the full world.

### Phase 8 — V2 interface
**Goal:** Every panel looks and behaves like the mockups: the V2 design language, the new Safety notice, the height setup with sizes and trigger placement, the pause menu with its Controls panel, the five-tab Options with the scale preview, the RESONADOR panel and restyled notices and title card.
**Depends on:** Phase 7
**Implements:** UI-01 – UI-03, UI-05 – UI-07, UI-09, UI-11, UI-12, GM-28 (UI)
**Claude Code tasks:**
1. Fonts: the human downloads Chakra Petch (Medium, Bold) and IBM Plex Mono (Medium) from Google Fonts with their OFL.txt into `Art/UI/Fonts/` (or approves Claude Code downloading them); the setup creates TMP SDF assets with the glyphs used (Latin, Spanish accents, ♯ · – › × ↑ ↓ ← →).
2. UITheme V2 tokens (UI-11), the chamfer sprite generator, the Blender icon renders (`ArtSource/Blender/kit/UI/LineIcons.py`), UiFactory V2 controls (cards, chamfered buttons, rail tabs, toggle rows, key chips, sliders, meters, mini marimba).
3. Views: SafetyPanelView (Calm toggle + Continue), HeightSetupPanelView + `HeightSetupModel` (plain C#: mean head height, clamp, trigger placement, size choice) replacing CalibrationPanelView, PauseMenuView + ControlsPanelView, OptionsPanelView (rail; Practice preview from ScaleMath), ResonadorPanelView (UI-12), NoticeView, TitleCardView.
4. GameFlow: Calibrate becomes HeightSetup (same states); PanelRouter routes the new panels; trigger capture while the height setup is open.
5. SetupPhase8 rebuilds the prefabs in place, Run All, tests, render check of every panel against its mockup page, dev APK.

**EditMode tests:** `HeightSetupModelTests.Trigger_PlacesAtMeanMinusRadius`, `Clamped`, `SizeChoice_WritesRange`; `ScalePreviewTests.CMajorPentatonic_LitBars`; `ResonadorFormatTests.NoAllocations`; `ButtonStateModelTests` (V2 states); UiPrefabTests extended to every panel.
**Device acceptance (emulator):** first launch shows the V2 safety notice, then the height setup over the Selva gray box; panels match the mockups.
**Out of scope:** in-world art, looper.

### Phase 9 — The marimba
**Goal:** The demo's cyber marimba in all three sizes: hormiguillo bars with chromatic neon inlays, the gunmetal frame with the marquetry frieze and mandala emblem, resonators with charleo membranes, aluminium mallets with teal-rimmed heads and contact rings, labels in Chakra Petch, lit by light probes and a reflection probe.
**Depends on:** Phase 8
**Implements:** GM-11b, GM-28 (labels), PERF-02 (marimba)
**Claude Code tasks:** Blender kit scripts (`kit/Marimba/*.py`) per GM-11b and their textures; InstrumentMeshBuilder assembles the kit per size; NM_Lit `_NM_INLAY`; reactive frame materials (frieze lowmid, emblem mid, LED strip low, status LEDs rms, display presence); label atlas re-baked in Chakra Petch with coloured underlines; contact ring; light probes and reflection probe in Bootstrap; the looper console stand (empty until Phase 11); SetupPhase9; render checks of each size in Blender and Unity; dev APK.
**EditMode tests:** `MarimbaKitTests.EverySize_Budget` (≤ 60k Standard, ≤ 12 draws), `BarsCarryBarIndex`, `ModulesStretchAlongLengthOnly`; label tests updated.
**Device acceptance (emulator):** the marimba renders at the placed height with wood, inlays and frieze; struck-bar glow is visible in the dev debug strike (or once controllers exist).
**Out of scope:** the world art.

### Phase 10 — Selva Lacandona
**Goal:** The full world of GM-20 within budget: deck, terrain, heliconias, understory, speakers, street lamps, stelae, note lanterns, ceiba towers, cables, signage on gantries, machinery, the catwalk, the river and sluice, props, the temple-megastructure and skyline, the calendar wheel, sky, drones, baked night lighting and fog, all reacting through their channels, with Surge and Idle.
**Depends on:** Phase 9
**Implements:** GM-17 (palette), GM-19, GM-20, GM-15 (audit), AUD-03 (bed), 5.2 lighting
**Claude Code tasks:** Blender kit scripts and textures per element; `SelvaLacandonaLayout` (plain C#, GM-20 positions, seeded scatter); reactors (heliconias per pitch class, scale-mask dimming, lasers, the calendar wheel's spin-up, the note lanterns, the drones); NM_Sky, NM_Impostor, NM_Glow extensions; ReactiveMaterialTable tuning against the demo; baked lighting setup and bake in SetupPhase10; Selva night bed; render checks from the player view and four other angles compared to the demo; dev APK.
**EditMode tests (as built):** `SelvaLacandonaLayoutTests` (HeliconiasChromaticArc, StelaeAndSpeakersAtDemoAzimuths, NothingWithin2_5mButDeckAndHeliconias, Understory_SeededSpacedOutsideCorridor, NoteBeacons_C3ToC5_LowLeftHighRight, FarCeibasAndDrones_InTheirShells, Drones_ClearOfWhatTheyCouldHit, Props_ClearOfDeckCatwalkAndCorridor); `SelvaLayoutExportTests.LayoutJson_UpToDate`; `ReactiveMaterialTableTests` (every NM_Lit slot follows its row, large areas read safe channels: the flash audit for every Selva material; PitchClassRows_FollowPitchColorMap; NoInlayWithLightmap); `ReactiveEmissionModelTests` (with NoteMode_LightsOnlyItsBar); `StaticCombinerTests`; `SelvaWorldTests` (kit contracts, the gray box replaced, heliconias C left to B right, sodium lights at the lenses, supported shaders, lightmaps current); `SelvaBudgetTests` (Environment_WorstVisibleView_300k_100Draws, TextureMemory_Under256MB); `ComfortAuditTests` (the calendar wheel and the lasers ≤ 2°/s); `DroneFieldTests` (drift within reach, nose along the travel, halo brightness on its set's channel, the hop waving out from a strike, no allocations); `ReactiveMotionTests` (energy builds, saturates and falls; strike notes recorded without allocations; every match kind; the bounce from rest, its lag and ripple wait, within ±1; pulses travel and fade, a chord as bright as one; the Intensity lift under the trains); `ReactiveWorldTests` (every moving material within XR-06's cap, large-area pulses on their map, the tinted large areas and only the temple filling, the moving merged meshes carry their motion weights); `NoteTintTests` (a note's hue and swell, a melody's colours, the alternating trains, the mirror, no allocations); `SelvaBedTests.SelvaBed_Unpitched`.
**Device acceptance (emulator):** the world renders with lightmaps, fog and emissives from the player view; Idle breathing; no pink or black materials.
**Out of scope:** the other worlds.

### Phase 11 — Looper & metronome
**Goal:** As v1.1 Phase 7 (GM-26, GM-27), with the V2 console of UI-08 on the marimba's console stand.
**Depends on:** Phase 10
**Implements:** GM-26, GM-27, UI-08, AUD-05 (clicks), XR-11 (LooperToggle), XR-13 (poke), XR-14
**Claude Code tasks:** v1.1 Phase 7 tasks 1–9, except: LooperConfig already exists (extend it); UiSoundGenerator already exists (add the clicks); the console is UI-08 (lanes, chips, metronome block) built with the V2 UiFactory; the RESONADOR shows loop strikes at 60%.
**EditMode tests:** the v1.1 Phase 7 list, plus `LooperLaneTests.EventDashesAtOffsets`. As built: `LoopRecorderTests` (the ten, plus `EdgeCases_AsDecided`), `LoopPlayerTests` (the five, plus `LongRun_NoDrift`, `Undo_CancelsOnlyRemovedLayer`, `OverdubbedNote_NotReplayedOnItsOwnStrike`), `MetronomeTests` (the four, plus `BpmChange_KeepsTheCount`), `LooperEngineTests` (pause while recording, paused input, PLAY realigning the metronome), `LoopReactiveTests.LoopStrike_GlowScaled0_6` (with Phase 3's `SurgeMeterTests.LoopStrikes_DoNotFeed` and the 0.6 reactive, ripple and RESONADOR channel tests), `VoiceAllocatorTests.Scheduled_CountsTowardPerNoteLimit`, `LooperAllocationTests.LoopPlayer_4Layers_NoAlloc`, `LooperLaneTests`, `LooperFormatTests`, `TapHoldButtonTests`, `LooperStandTests.StandUnderConsole`, and the console in `UiPrefabTests` (wiring, scale, glyphs, every target ≥ 54 units).
**Device acceptance:** the v1.1 Phase 7 checklist.

### Phase 12 — Performance & comfort
**Goal:** Selva holds 90 Hz within 5.5 during dense playing, a Surge and a 4-layer loop; flash safety and comfort are audited; latency is measured; the prediction and bloom experiments are recorded.
**Depends on:** Phase 11
**Implements:** PERF-01 – PERF-09, XR-06, XR-07 (audits)
**Claude Code tasks:** v1.1 Phase 8 tasks (static batching and instancing, foveation, allocation audit, FrameTimeLogger, LatencyProbe, prediction experiment), plus: LOD and impostor distances, texture and lightmap memory audit (PERF-09), the bloom experiment on the lit world (URP Bloom at half resolution vs glow cards; ship only if the worst view stays ≤ 10.0 ms), and the "excluded from the demo" list (GM-20) revisited if there's headroom.
**Device acceptance (hardware):** v1.1 Phase 8 checklist for Selva.
**As built (Editor and emulator; the device items wait for the Swan devkit):**
- The settings above (foveation Med, no shadows, the UI atlas) and a `PerformanceSettingsTests` check.
- Development builds carry `FrameTimeLogger` (average, longest and over-budget frames and GCs every 10 s), `LatencyProbe` (the output's buffering, and detection → Play() frames over 200 strikes, 0 expected) and `DevExperiments`.
- `DevExperiments` reads `neonmarimba_dev.json` from the app's files folder: prediction 0/10/20 ms, the bloom experiment (URP Bloom: threshold 0.9, intensity 0.6, high-quality filtering off, half resolution) and a foveation level. One development APK covers the whole experiment matrix.
- Prediction stays 0 until the devkit test.
- GM-15's audit for random playing counts flashes as WCAG 2.3.1 does: at most 3 a second, a flash being a pair of opposite changes of at least 0.10. A 10 Hz roll and the trains keep the stricter ≤ 0.10 swing per second.
- **EditMode tests:** `AllocationTests` (DeadStrokeDetector, VoiceAllocator, ReactiveState with FlashLimiter and the meters, HarmonyAnalyzer, PaletteBlender, BarGlowState, NoticeQueue, ScaleMath, the looper console's formatting), `FlashSafetyAuditTests`, `ComfortAuditTests` (every sweep in the scenes, no scrolling materials, snap turn, menu distances, fades, far-ceiba cards on safe channels), `PerformanceBudgetTests` (the whole worst view, particles, texture memory and formats for the whole build), `PerformanceSettingsTests`, `StrikePredictionTests`, `DevToolsTests`.

### Phase 13 — Platform services & store readiness
**Goal:** As v1.1 Phase 9, with the v2.0 achievements (TECH-11), the V2 entitlement panel, and store art rendered from Blender.
**Depends on:** Phase 12
**Implements:** TECH-07 (release), TECH-11, UI-10
**Claude Code tasks:** v1.1 Phase 9 tasks 1–9 (confirm the platform APIs in the installed `com.bytedance.pico.xr` source), with FULL_SPECTRUM instead of WORLD_TOUR; `ArtSource/Blender/store/*.py` renders the app icon and cover art at the sizes the human confirms in the PICO Developer Center; STORE_CHECKLIST adds the art licensing statement (all assets original; fonts OFL).
**Device acceptance (hardware, test account):** v1.1 Phase 9 checklist with FULL_SPECTRUM.

## 8. Risks & open questions
| # | Risk / question | Blocks | Fallback |
|---|---|---|---|
| R1–R11, R13 | As v1.1 | — | As v1.1 |
| R12 | 90 Hz unsustainable in Selva Lacandona (foliage, overdraw, lightmaps) | P10, P12 | Halve the understory, more impostors, drop LOD0 distances, 72 Hz logged |
| R14 | Unity 6.3 compatibility | — | Taken: Unity 6000.0.73f1 |
| R15 | Platform API differences in PICO SDK 6.1.1 | P13 | Entitlement only; achievements in a later PRD |
| R16, R17 | Swan specs; Emulator vs hardware | All | As v1.1; the emulator can't judge the look's performance (2–3 FPS) |
| R18 | The Blender Lab MCP runs unguarded LLM Python in Blender | P7–P13 | Localhost, auto-start off, scripts reviewed in git; fall back to the batch build without the MCP |
| R19 | The official Blender MCP is young (v1.0.x) and shares its PyPI name with a community server | P7 | Pin the git tag; the build never depends on the MCP |
| R20 | Art meshes break shader contracts or budgets | P7–P10 | ArtMeshBaker contract tests and budget tests; keep the PH_ gray-box element until its art passes |
| R21 | Baked lighting time and lightmap memory | P10, P12 | Lower texels/m far away; bake only the deck area at full resolution |
| R22 | The lit world looks flat without bloom | P10, P12 | Emissive falloff in textures and glow cards; the bloom experiment |
| R23 | Unity's crash handler logs native SIGSEGV reports from `libPxrPlatform.so` on PICO log-level events (seen in Phase 6, non-fatal) | P12, P13 | Watch on hardware; report to PICO if it becomes fatal |
| Q1 | Recorded marimba samples (e.g. a commissioned Chiapas marimba)? | Post-v1 | Modal synthesis with charleo |
| Q2 | PICO 4 Ultra / PICO 4 support? | P12 | Swan only |
| Q3 | Hand-tracked mallets? | Post-v1 | Controllers only |
| Q4 | Final title | — | "Neon Marimba" (the art direction is resolved by the demo and the V2 mockups) |
| Q5 | Songs, lessons, MIDI export? | Post-v1 | Out of scope |
| Q6 | PICO spatial audio? | P12 | Unity built-in 3D audio |
| Q7 | Can the demo's own meshes and textures be reused as a starting point? | P9, P10 | No: reference only, rebuilt in Blender |
| Q8 | Ship bloom? | P12 | Decided by the experiment |
| Q9 | When do Synth Horizon, Abyss, Crystal Cavern and Celestial return in the V2 look? | Post-v1 | A later PRD version (world select, switching and WORLD_TOUR come back with them) |

## Appendix A — CLAUDE.md
Project: Neon Marimba. A VR marimba for PICO Swan (not on the market yet; test in the PICO Emulator until hardware is available): play a real, tuned Chiapas-style marimba with two tracked mallets in Selva Lacandona, an audio-reactive industrial jungle; a looper lets you layer over yourself. Full spec: docs/PRD.md. Progress: docs/PROGRESS.md. Art pipeline: docs/ART_PIPELINE.md.
Stack: Unity 6000.0.73f1 · PICO Unity SDK com.bytedance.pico.xr 6.1.1 (git, Pico-Developer/PICO-Unity-SDK#main) · XRI 3.4.0 · XR Core Utils 2.5.3 · XR Management 4.6.1 · URP 17.0.4 · Input System 1.20.0 · uGUI 2.0.0 (TextMeshPro included) · Test Framework 1.6.0 · Blender 5.2 LTS + Blender Lab MCP (art)
Unity editor path: C:\Program Files\Unity\Hub\Editor\6000.0.73f1\Editor\Unity.exe
Blender path: <recorded in Phase 7>

Commands:
- New machine: follow docs/SETUP.md and check it with powershell -ExecutionPolicy Bypass -File scripts/check-setup.ps1
- First time on a machine: powershell -ExecutionPolicy Bypass -File scripts/create-dev-keystore.ps1 (dev signing; PICO blocks unsigned Android builds; see docs/SIGNING.md)
- Build art: "<BLENDER>" --background --factory-startup --python ArtSource/Blender/build_all.py
- Compile check: "<UNITY>" -batchmode -nographics -quit -projectPath . -logFile -
  This fails if the Editor has the project open. In that case, ask the human to check the Console.
- EditMode tests: "<UNITY>" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults/editmode.xml -logFile -
  Don't pass -quit together with -runTests.
- Build APK: "<UNITY>" -batchmode -nographics -quit -projectPath . -executeMethod UayBalam.NeonMarimba.Editor.BuildScript.BuildAndroid -logFile -
- Install: adb install -r Builds/NeonMarimba.apk

Rules:
- Work one phase at a time. Stop at the end of each phase and wait for the human.
- Never hand-edit .unity, .prefab, .asset, or .meta files, and never invent GUIDs. Use idempotent Editor setup scripts under Tools/NeonMarimba/Setup.
- Confirm every PICO SDK and XRI API in the installed package source before using it, and every bpy API with the Blender MCP's API docs. Stop and report if it's missing. XRI is 3.x.
- Don't add packages or change project settings unless the current phase says to.
- Game logic lives in plain C# (testable in EditMode). MonoBehaviours are thin adapters.
- All gameplay numbers live in ScriptableObjects.
- No runtime Find* or SendMessage, no per-frame allocations, and no singletons beyond the service registry.
- Art comes from Blender build scripts under ArtSource/Blender; never hand-edit exported FBX, textures or baked meshes. Unity code writes every reactive shader channel.
- Placeholder assets use the PH_ prefix; final Blender art doesn't.
- Every PRD change is mirrored in the mockups and the product PRD.

Definition of done: the project compiles, tests pass, the APK builds, docs/PROGRESS.md is updated, and the human checklist is printed.

## Appendix B — Changelog
v1.0 — Initial PRD.
v1.1 — Target device PICO 4 Ultra → PICO Swan; device acceptance in the PICO Emulator until hardware; XR-12 queries refresh rates; R16, R17.
v2.0 — Refocus v1 on one hand-crafted world, **Selva Lacandona**, in the art direction of the reference demo and the V2 design language of the UI mockups. Changes: one shipping world (the other four kept out of the build; Selva Neón removed); a lit, baked PBR-lite look within mobile budgets (PERF-02/03/09 revised); Blender + the official Blender Lab MCP as the art pipeline (5.7, TECH-13); reactive channels from the demo (GM-13b, GM-18); chromatic note colours (GM-12); charleo (GM-10); the marimba kit (GM-11b); the Selva Lacandona world (GM-20); V2 UI (UI-02, UI-03, UI-05, UI-06, UI-08, UI-11, UI-12); achievements (TECH-11); stack and as-built decisions recorded (2.1, 5.1). Phases 7–13 replace v1.1's 7–9. Completed phases affected (no rework of finished work, but later phases replace parts of it): Phase 2 (colours, samples, bar visuals), Phases 3–5 (worlds out of the build, Selva Neón removed), Phase 6 (every panel restyled; calibration becomes the height setup; the select panel hidden).
  - Revision (2026-10-27, after Phase 12, at the human's request from the emulator): the looper console and the RESONADOR stand beside the player, within reach, instead of past the instrument's ends (UI-08, UI-12; `SidePanelPose.BesidePlayer` replaces the end-of-frame pose), both grow to UI-01's 1.25 mm per unit (700 × 450 mm; the console was 520 mm wide, the RESONADOR 420 mm), and both rise to 40 cm above the bars (from 10 cm), like monitors over the marimba; the console's stand follows, with round outlines and a capped base whose top no longer shades in streaks (GM-11b).
  - Revision (2026-10-27, Phase 12 as built, with the human's choices: everything but the device, and an atlas for the UI): PERF-02's whole worst view tested; PERF-03 no main-light shadows; PERF-04 foveation Med and post-processing behind a development switch; PERF-07 counting the UI, which is atlased; PERF-09's formats as built and the whole build counted; GM-13's key hue speed cap; GM-15's flash count for random playing; Phase 12's as-built list.
  - Revision (2026-10-26, Phase 11 as built, with the human's choice of a PLAY/STOP tile): GM-26/GM-27's open cases decided (one time base, REC while Armed or Stopped, PLAY/STOP while recording, empty overdubs, UNDO while recording, pause, the metronome's start, BPM changes and realignment, command gating, the X tap and hold); UI-08 as built (scale 0.929 mm per unit, the PLAY/STOP tile, Ready and Stopped chips, the time readout, 54-unit targets, BPM 100 ± 5); GM-11b's stand stands under the console (`StandBehind` replaces `StandEndGap` and `StandDepth`); the Phase 11 tests.
  - Revision (2026-10-24, Phase 10 as built, with the human's choices): GM-20 rewritten from the demo's own data — exponential fog in #35383C (× 0.4 on the megastructure, none on the sky), a hexagonal deck of 0.505 m tiles with six sodium bollards (the baked sodium lights moved there from the lamp posts), one band per hero ceiba for canopy and sap, three firefly sets on click, brilliance and onset; the temple crowned by a Maya calendar wheel instead of the mandala (the K'in, the 13 numbers, the 20 day signs after Pitts, rings counter-rotating ≤ 2°/s); Chiapas brocade on the deck rim, speaker banners, signs and the temple's tiers; the temple in Yaxchilán and Bonampak's form; the terrain to 100 m. TECH-10 (NM_Lit's emission modes, wind, ripples, exponential fog; NM_Sky's map; NM_Impostor on safe channels), PERF-03 (merged static scenery instead of instancing), 5.2 (lighting in Scenario_Selva, the bake on demand), 5.7 (the Selva kit), AUD-03 (the night bed), the Phase 10 tests as built.
  - Revision (2026-10-26, Phase 10 follow-up 3, with the human's choices: the pyramid stronger and in the played notes' colour, the whole environment heavier and more colourful, the speakers stronger but keeping their colour): the note tint and swell (GM-18's `_NM_NoteTint`, GM-15's alternating-note proof); the temple, its cranes, the skyline, the canopies, the ground, the river, the calendar and the deck seams lean toward the notes' colour and brighten while you play; the temple fills from its base with the playing; pulses in the note's colour run up the whole temple and brighter elsewhere (2 m long); energy 0.5 and the Intensity lift 1.0; the speaker rings on every note (rms) and their cones pumping on every strike (3 cm, XR-06); TECH-10's tint and fill; the tests.
  - Revision (2026-10-26, Phase 10 follow-up 2, with the human's choices: light + motion, keeping flash safety; the speakers less low-poly; ruins like Palenque's): a more audio-reactive world — energy that builds while you play (GM-13b); the strikes' notes, energy and pulse shape as globals (GM-18); plants, lanterns, speaker cones, solar panels and drones moving with the music, pulses up the trees and the temple and along the cables, fibres and ground, live spectra on the displays and the temple screen (GM-20); GM-15 extended to pulses and the Intensity lift; XR-06's motion caps; TECH-10's `_NM_REACT`, `_NM_PULSE`, `_NM_EQ`; the speaker stacks rebuilt (rounded cabinets, real woofers, horn, ports; 7.1k each); the concrete rubble replaced by weathered limestone ruins; 5.7's Motion UV set; the tests.
  - Revision (2026-10-25, the Phase 10 follow-up, with the human's choices: the world to the demo's density and realism, the calendar wheel kept on the pyramid, tower ceibas, the demo's drones): GM-20 rebuilt element by element against the demo on a shared industrial trim — the temple's steel-frame facade with dense window slits, stair risers, cranes and the CEIBA·NET screen; a taller skyline; seven ceiba towers with platforms and hex solar canopies, cables and fibre arcs; slab-and-circuit ground; bigger plants and tall palms; 25 note lanterns C3–C5 (replacing the lantern pods); machines, a pipe rack, a catwalk with street lamps, the river and sluice, gantries for the signs, speaker stacks with day-sign columns; scattered props; 96 instanced drones with halos (replacing the fireflies); nothing excluded from the demo any more. TECH-09, TECH-10 (NM_Lit's note mode), PERF-02 (the environment budget in its worst view, 700k in all), PERF-03, 5.7 (the industrial trim, the new kits), the Phase 10 tests.
  - Revision (2026-10-24, after Phase 9, at the human's request): GM-12 note colours from Neil Harbisson's Sonochromatic Music Scale (F red … E rose) with his octave shading; GM-11b's frieze, emblem, display, status LEDs and LED strip redrawn as Chiapas brocade from W. S. Morris Jr.'s catalogue and the human's reference band, the back board raised so the emblem clears the accidentals, and the mallets rebuilt denser with woven brocade grips.
  - Revision (2026-10-24, Phase 9 as built): the marimba kit's modules, sidecar and readable import (5.7); `_NM_INLAY` as per-vertex reactive emission with a hot core (GM-11b, the NM_Lit keywords); the mallet rims on glow slots 62/63; labels 6.4 cm from the player's end with the inlay starting past them (GM-28); the back board carrying the frieze, emblem, display and status LEDs, the LED strip on a front fascia; the looper stand; the reactive table's five frame-light rows; Bootstrap's probes on a placeholder cubemap until Phase 10; measured budgets.
  - Revision (2026-10-23, Phase 8 as built): UI-01 canvas unit = 1 mockup px = 1.25 mm, so the mockups' 64 px buttons are 80 mm; panel and type sizes from the mockups (UI-02, UI-03, UI-05, UI-06, UI-11, UI-12); sliders replace steppers in Options (UI-06); primary-button corners, the Safety icons, the symbols font fallback and linear-blend compensation (UI-11); the trigger actions (5.4). Then, at the human's request: Choose a world shows the one shipping world from Pause (UI-04, UI-05, 2.2), and the Practice preview shows the whole marimba instead of one octave (UI-06). 2026-10-24, after the first emulator run with controllers: the RESONADOR (and the looper, its mirror) stands just past the instrument's end instead of at a fixed ±0.78 m, which put it on the low bars of the Standard and Concert sizes (UI-08, UI-12).
  - Revision (2026-10-22): project folders moved from `Assets/_Project/` to `Assets/`; the Editor opens and plays from Bootstrap (5.3); README, docs/SETUP.md and scripts/check-setup.ps1 describe a new machine's setup (Appendix A).
