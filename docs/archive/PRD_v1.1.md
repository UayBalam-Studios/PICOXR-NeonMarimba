# Neon Marimba — PRD v1.1
> Human: paste this whole document into Claude Code once. In later sessions, say: "Continue with the next phase in docs/PRD.md."

## 0. How to execute this PRD (for Claude Code)
1. First session: if docs/PRD.md doesn't exist, save this document there unchanged. Create CLAUDE.md from Appendix A. Create docs/PROGRESS.md with every phase marked "not started". Then begin Phase 0.
2. Later sessions: read CLAUDE.md, docs/PROGRESS.md, and the next incomplete phase in docs/PRD.md. Work on that phase only.
3. Before coding: restate the phase goal, list the files you'll create or modify, and flag anything ambiguous. Proceed unless something blocks you.
4. Don't add packages, change project settings, or break public APIs from earlier phases unless the phase says to. If it's unavoidable, explain why in docs/PROGRESS.md.
5. Before using any PICO SDK or XRI API, confirm it exists in the installed package source. If it doesn't, stop and report. Never guess.
6. To finish a phase: run the compile check, get EditMode tests passing, build the APK, and update docs/PROGRESS.md (what's done, deviations, known issues). Then print the Human editor steps and the Device acceptance checklist, and stop.
7. If a newer PRD version is pasted: replace docs/PRD.md, log the new version in docs/PROGRESS.md, and list which completed phases the changes affect before continuing.

## 1. Product summary
- **Pitch:** Neon Marimba is a VR marimba for PICO Swan. The player stands at a full-size, correctly laid-out and tuned marimba and plays it with two tracked mallets. Every note recolors, pulses and ripples through one of five neon worlds, and the key and mood of what they play steer each world's palette. A built-in looper lets players layer phrases and play over their own accompaniment while the world keeps reacting.
- **Design pillars:**
  1. A real instrument. Correct bar layout and tuning, velocity-sensitive strikes from swept mallet-head detection, a sound on the same frame as the hit, rolls and dead strokes that work.
  2. Every note changes the world. Each pitch class owns a lane of scenery, register drives scale (low = big and slow, high = small and quick), and the detected chord sets the key color and major/minor mood.
  3. Comfortable, safe spectacle. The player never moves artificially, large-area light changes are flash-limited to stay under 3 Hz, and no scenery motion induces vection.
- **Target player:** music-curious PICO owners with no marimba experience, plus percussionists who want a practice toy. Scale highlighting and note labels let non-musicians sound good in a minute.
- **Session length:** 10–30 min of free play; a scenario visit is 2–5 min.
- **VR/MR:** VR (five fully virtual worlds).
- **Play space:** standing (seated supported), stationary, at least 1.5 m × 1.5 m clear. There is no artificial translation. The player can snap turn 45° (the instrument turns with them) and slide the instrument left or right by an octave.
- **Input mode:** controllers. A virtual mallet is always attached to each controller. Hand tracking isn't used in v1.

## 2. Assumptions & decisions
- VR, not MR: the concept asks for fully immersive worlds, so there's no passthrough, planes or anchors.
- Controllers only: a strike needs reliable fast tracking, and haptics sell the impact. Bare-hand mallets would have no tactile feedback, and fast strikes would lose tracking. Hand tracking is open question Q3.
- The mallets are always attached; the player doesn't hold Grip to keep them. Holding Grip for 20 minutes is tiring, and real mallets don't drop.
- Grip is unused in release builds. In development builds, holding both grips for 1 s forces a Surge, for tuning.
- Two mallets only. Four-mallet grips (Stevens/Burton) are out of scope: controllers can't separate the inner and outer mallet.
- Single-player only: no netcode.
- PICO Swan is the only target; PICO 4 Ultra and PICO 4 are untested (Q2). PICO Swan isn't on the market yet, so device acceptance runs in the PICO Emulator until hardware is available. Perf gates need hardware, so they stay open until then (R16, R17).
- The PICO Swan uses tracked handheld controllers; the input design below assumes them. Confirm each binding against the Swan controller layout in the installed PICO SDK (R16).
- 90 Hz target (72 Hz fallback): fast mallet motion needs the higher tracking and render rate, and the worlds are unlit and cheap. PICO Swan's supported refresh rates aren't confirmed yet, so XR-12 queries them at boot instead of assuming 90 Hz. "90 Hz" in the perf gates means the rate XR-12 selects.
- PICO Unity Integration SDK 3.4.0 (latest on GitHub as of Oct 2026) is the XR provider, not the Unity OpenXR Plugin: no OpenXR-only feature is needed, and PXR_Manager exposes the PICO display settings. No PICO-specific feature beyond the core provider is scheduled, so no feature-support check is needed.
- XRI Starter Assets "XR Origin (XR Rig)" is the base rig. Its teleport, continuous move, continuous turn and grab-move are disabled; snap turn, the far UI ray and the poke interactors stay.
- The template's teleport and smooth-locomotion requirements don't apply. The player is anchored at the instrument, so there's nothing to travel to. Snap turn shows the rest of each world, and an octave slide moves the instrument rather than the camera. With no artificial translation, no tunneling vignette is needed.
- The instrument is parented under XR Origin/Camera Offset (tracking space). Snap turn carries it along, so it always stays in front of the player while the world turns. Seated mode's camera offset moves the hands and the bars together.
- The default range is the Standard 4.3-octave marimba (A2–C7, 52 bars, about 1.73 m wide), the most common real instrument. Compact (C3–C6, 37 bars, 1.22 m) suits seated play and small spaces; Concert (C2–C7, 61 bars, 2.01 m) is for the full range.
- The bar layout is real: naturals in the front row, accidentals in a raised back row that overlaps the naturals' far ends by 4 cm, low notes on the player's left, bars tapering in length and width toward the treble. The natural pitch is a constant 56 mm (real instruments taper too, but a constant pitch keeps reach predictable).
- Tone doesn't depend on where the bar is struck. Position-dependent timbre adds little in VR and complicates the samples.
- Strikes come from a swept-segment test of each mallet head's path against the bar tops in instrument space, not from physics colliders. Heads move up to 11 cm per frame, which colliders would tunnel through, and the plain C# detector is unit-testable.
- Velocity is the downward speed of the mallet head at the crossing, mapped from 0.25 m/s (softest) to 4.0 m/s (loudest). Slower touches are silent, so resting the mallets on the bars doesn't sound.
- Dead stroke: resting a head on a ringing bar for 0.10 s damps that bar. This is the real technique, and it gives players a way to stop long bass notes.
- Placeholder sound is modal synthesis rendered offline to WAV by an editor script: three tuned partials (1 : 4 : 9.9, as marimba bars are tuned) plus a mallet-noise transient. This gives correct pitch and decay with no licensing problems. Recorded samples are open question Q1. There are 3 velocity layers (soft, medium, hard) × 61 notes at 48 kHz.
- Voices play through AudioSource.Play() on the strike frame from a 32-voice pool, positioned at the struck bar (spatial blend 0.6): low notes sound from the left, high from the right.
- Reverb is one AudioReverbZone per scenario (a preset per world). AudioMixer assets can't be created from editor scripts, and a reverb zone is a single shared DSP.
- Ambience beds are unpitched (filtered noise and clicks), so they never clash with the key the player is in.
- Pitch-to-color uses the circle of fifths: hue = 30° × position on the circle of fifths (C = 0°, G = 30°, D = 60° …). Notes in one key form a contiguous hue arc, so playing in a key gives a coherent palette. Octave sets lightness.
- Every world places its 12 pitch-class elements around the player in circle-of-fifths order, clockwise from straight ahead (C at 0°, G at 30° …). A key lights a contiguous arc of the world.
- Reactions are shader-driven: one MonoBehaviour pushes a fixed set of global shader properties each frame, and custom unlit URP shaders read them (GM-18). Global properties don't break the SRP Batcher, and they need no per-object scripts or MaterialPropertyBlocks.
- Neon glow comes from emissive unlit shaders plus additive halo geometry, not URP Bloom (heavy post-processing breaks the budget). Bloom is a gated experiment in Phase 8 (R6).
- Photosensitivity: large-area visuals (sky, ground, walls, anything wider than 10° in both axes) only read flash-limited channels, which a test proves stay under 3 Hz of significant change. Small elements may flash per note. A "Calm" reactivity level and a safety notice cover sensitive players.
- Vection: no large-field texture scrolls, no rotation of the whole sky or a ring around the player faster than 2°/s, and set pieces are small objects or slow fades.
- Five worlds: Synth Horizon (retro grid, default), Bioluminescent Abyss (deep sea), Crystal Cavern (geode cave), Selva Neón (a night jungle with a stepped temple, a nod to the marimba's origins in Chiapas), and Celestial Observatory (a floating platform in space). They give five distinct spaces and reverbs: open, underwater, enclosed, forest and void.
- Selva Neón uses invented geometric step-fret motifs and an original jaguar constellation, not real glyphs or real archaeological sites.
- Every world shares one reaction contract (GM-19): 12 pitch-class lanes, 3 register lanes, a global pulse, floor ripples from the struck bar, a Surge set piece, and an Idle state.
- Surge is earned by sustained live playing (a meter that decays) and then plays an 8 s set piece. Loop playback doesn't feed the meter, so surges reward playing live.
- Idle starts after 8 s without notes: the world settles into slow breathing, so a silent world never looks frozen.
- No scoring, songs or fail state: the concept is a simulator. Structure comes from the scenario tour, the looper and Surges.
- Looper: recording starts on the first note after arming, and the loop length is first note → stop press (snapped to whole bars when the metronome is on). Up to 4 overdub layers and 32 s. Session-only (not saved). Loop notes drive the world at 60% strength and light the bars dimmer, so live notes stand out.
- Loop notes play through AudioSource.PlayScheduled on the DSP clock with 60 ms lookahead, so timing doesn't jitter with frame rate.
- The instrument's height defaults to 0.58 × eye height (the hip line of a standing player), and the first-run calibration sets it from where the player holds their mallets. Left stick up/down nudges it ±1 cm at any time.
- Left stick left/right slides the instrument by one octave, so Standard and Concert ranges fit a small play space. The stick click re-centers the instrument in front of the player.
- The system recenter places the instrument in front of the player again, rather than preserving a world position: the player is stationary, and the instrument is what matters.
- Scenario quick switch: hold B (next) or Y (previous) for 0.4 s. Holding prevents accidental switches mid-phrase. The full select panel is in the pause menu.
- Menus use the far ray (trigger) from the controller. The poke interactor is moved to each mallet head tip, so the player taps nearby buttons (the looper console) with the mallet itself.
- The looper console stands at the player's dominant-hand side, outside the strike path.
- Bar note labels and scale highlighting render in one draw call: labels come from a baked atlas texture on a generated quad mesh, and highlighting from a global per-bar array.
- World-space UI uses uGUI + TextMeshPro with the TMP default font (LiberationSans SDF) until an art pass; UI-11 defines placeholder neon tokens. There are no mockups yet.
- The instrument and scenario geometry are generated in code from plain C# layout classes, so layout tunables and scenes can't disagree. Re-running a setup script rebuilds every "Generated" root.
- Local JSON persistence; no cloud save.
- Platform services: an entitlement check and 4 achievements. No leaderboards: there's no competitive metric.
- Namespace UayBalam.NeonMarimba, company "Uay Balam Studios", package id com.uaybalam.marimba, working title "Neon Marimba": studio convention, renameable later through PlayerSettings only.
- LocalPackages/ (the PICO SDK) is committed, so a clean clone resolves packages.

## 3. Core loop
- **Moment-to-moment (≈ 0.1–2 s):** strike a bar → it sounds at the hit velocity, the bar glows in its pitch color, the mallet buzzes, the note's lane element flares, and a ripple runs across the floor from beneath the struck bar.
- **Phrase (≈ 5–30 s):** a run of notes in one key lights a contiguous arc of the world; the detected chord shifts the key color, and major vs minor warms or cools the palette. Sustained playing fills the Surge meter.
- **Surge (8 s):** the world's set piece plays (lasers, a manta pass, a light column, a jaguar constellation, a galaxy), then a 30 s cooldown.
- **Session:** choose a world → play freely → optionally record a loop and layer over it → switch worlds (hold B/Y, or the select panel). Silence for 8 s lets the world drift into Idle.
- **Meta:** stats (total notes, worlds visited, surges, deepest loop) and 4 achievements (Phase 9). There's no unlock gating: all 5 worlds are open from the start.
- **Win / lose / retry:** none. It's a simulator. The looper's Undo and Clear are the only "retry".

## 4. Requirements
Tunables use the form `ConfigClass.Field = value`. Every config class is a ScriptableObject with [CreateAssetMenu], in the namespace of the folder its file lives in (5.3), with its asset at `Assets/_Project/Config/<ConfigClass>.asset` (ScenarioDefinition assets go in `Assets/_Project/Config/Scenarios/<ScenarioId>.asset`). Distances are meters, times are seconds, angles are degrees, MIDI note numbers follow C4 = 60.

### GM — Gameplay
- **GM-01 Note model and ranges.** `NoteMath` (plain C#):
  - MidiToHz(m) = `InstrumentConfig.A4Hz = 440` × 2^((m − 69)/12). PitchClass = m mod 12; Octave = m / 12 − 1. IsAccidental for pitch classes {1, 3, 6, 8, 10}. Names: C, C#, D, D#, E, F, F#, G, G#, A, A#, B. Fixed-do solfège: Do, Do#, Re, Re#, Mi, Fa, Fa#, Sol, Sol#, La, La#, Ti.
  - FifthsIndex(pc) = (pc × 7) mod 12.
  - T60Fundamental(m) = exp(lerp(ln 3.0, ln 0.55, clamp01((m − 36)/60))) seconds (shared by the sample generator and the voice allocator).
  - `RangePreset` {Compact = C3–C6 (48–84, 37 bars), Standard = A2–C7 (45–96, 52 bars), Concert = C2–C7 (36–96, 61 bars)}. `InstrumentConfig.RangeDefault = Standard`. Every preset starts and ends on a natural.
- **GM-02 Instrument layout.** `InstrumentLayout.Build(InstrumentConfig, RangePreset)` (plain C#) → BarSpec[] {Index (0-based, low to high), Midi, Row (Natural/Accidental), CenterLocal, Width, Length, TopY, FrontZ, BackZ}, plus TotalWidth (the lowest natural's left edge to the highest natural's right edge: Standard 1.727, Compact 1.224, Concert 2.008) and OctaveWidth = 7 × NaturalPitch. Instrument space: origin at the center of the naturals' front edge line, at the naturals' top surface; +X to the player's right (higher notes), +Y up, +Z away from the player. t(m) = clamp01((m − 36)/60).
  - Naturals: k = natural index within the preset (0 … N−1); x = (k − (N − 1)/2) × `InstrumentConfig.NaturalPitch = 0.056`. Width = lerp(`BarWidthLow = 0.052`, `BarWidthHigh = 0.044`, t). Length L = lerp(`NaturalLengthLow = 0.38`, `NaturalLengthHigh = 0.24`, t). FrontZ = 0, BackZ = L, TopY = 0.
  - Accidentals: x = the lower natural neighbor's x + NaturalPitch / 2. Width as for naturals; length = L(m) × `AccidentalLengthScale = 0.95`. FrontZ = L(m) − `AccidentalOverlap = 0.04`. TopY = `AccidentalRaise = 0.022`.
  - All bars: thickness `BarThickness = 0.020` below TopY.
  - Resonators (visual only): one cylinder per bar under its center, radius = Width × `ResonatorRadiusScale = 0.40`, length = lerp(`ResonatorLengthLow = 0.70`, `ResonatorLengthHigh = 0.08`, t), top at TopY − `ResonatorTopOffset = 0.06`, clipped so its bottom stays ≥ 0.10 above the tracking floor.
  - Frame (visual only): a front rail along z = `FrameRailInset = 0.06` and a back rail along the accidentals' BackZ − 0.06, both 0.03 × 0.03 boxes at y = −0.035, spanning TotalWidth + 0.08, with 4 legs (0.03 boxes) down to the tracking floor.
- **GM-03 Instrument placement.** `InstrumentPlacement` (plain C#) computes the InstrumentAnchor pose in Camera Offset space:
  - Yaw = the camera's yaw; position = the camera's floor projection + yaw-forward × `PlacementConfig.DistanceDefault = 0.30`; y = PlayHeight.
  - PlayHeight on first run = clamp(eye height × `PlacementConfig.HeightFromEyeRatio = 0.58`, `HeightMin = 0.55`, `HeightMax = 1.25`), measured once the camera y > 0.5 and tracking has been stable for 0.5 s. After that, it comes from the save (Phase 6) or calibration (UI-03).
  - Height nudge: left stick flick up/down → PlayHeight ± `PlacementConfig.HeightNudgeStep = 0.01`, clamped, with a notice (UI-07, Phase 6).
  - Slide: the Instrument child's local x = −SlideOffset. Left stick flick right → SlideOffset += OctaveWidth (higher notes move toward the player's center); left → −=. |SlideOffset| ≤ max(0, TotalWidth / 2 − `PlacementConfig.SlideEdgeMargin = 0.40`). Animated with an ease-in-out over `PlacementConfig.SlideEaseSeconds = 0.12`.
  - Distance: `PlacementConfig.DistanceMin = 0.20` … `DistanceMax = 0.45`, set in Options (Phase 6).
  - Re-center: left stick click or system recenter → recompute yaw and position from the current camera; SlideOffset is kept.
  - Any anchor or Instrument change raises `InstrumentAnchor.Moved`, which resamples the strike detector (GM-05).
  - StickFlick (plain C#): a flick fires when |axis| crosses `PlacementConfig.FlickThreshold = 0.75` on the dominant axis, and re-arms below `FlickRearm = 0.25`.
- **GM-04 Mallet model.** `MalletModel` (plain C#), per hand, in controller space:
  - Shaft origin = `StrikeConfig.GripLocalOffset = (0, -0.01, -0.02)`. Shaft direction = Quaternion.Euler(MalletAngle, 0, 0) × forward, with `StrikeConfig.MalletAngleDefault = 20` (positive pitches the head down).
  - Head center = origin + direction × `StrikeConfig.ShaftLength = 0.36`; head radius `StrikeConfig.HeadRadius = 0.016`.
  - Tip (poke point, XR-13) = head center + direction × HeadRadius.
  - An untracked controller hides its mallet and produces no strikes; when tracking returns, its previous sample is reset.
- **GM-05 Strike detection.** `StrikeDetector` (plain C#) runs once per frame per mallet, in LateUpdate, on head centers converted to instrument space (InverseTransformPoint).
  - Input: the previous head position p0, the current p1, dt (unscaled) and time.
  - If |p1 − p0| > `StrikeConfig.MaxHeadStep = 0.5`, or the mallet has no previous sample, store p1 and return no strike.
  - Each row has a hit plane at y = row TopY + HeadRadius. For each plane with p0.y > plane ≥ p1.y (moving down through it), s = (p0.y − plane) / (p0.y − p1.y) and the crossing point c = lerp(p0, p1, s).
  - c hits a bar of that row when |c.x − bar.x| ≤ bar.Width / 2 + `StrikeConfig.FootprintMargin = 0.002` and FrontZ − margin ≤ c.z ≤ BackZ + margin. Use a per-row array sorted by x with binary search, so there are no allocations.
  - With hits on both rows, the smaller s wins (in overlap regions the raised accidental is crossed first).
  - Downward speed = (p0.y − p1.y) / dt. If it's below `StrikeConfig.MinStrikeSpeed = 0.25`, there's no strike (but GM-08 still runs).
  - The result is a StrikeEvent {Midi, BarIndex, Velocity01 (GM-06), Hand, WorldPos (the bar's top center in world space), Time, FromLoop = false}, published on `StrikeBus.Struck`.
  - `InstrumentAnchor.Moved`, a range change and resume from pause all reset every mallet's previous sample.
  - `StrikeConfig.PredictionSeconds = 0` (Phase 8 experiment): when > 0, also test p1 → p1 + v × PredictionSeconds with the same rules, and mark the bar as already struck for the lockout.
- **GM-06 Velocity.** v = clamp01((speed − MinStrikeSpeed) / (`StrikeConfig.MaxStrikeSpeed = 4.0` − MinStrikeSpeed)) ^ `StrikeConfig.VelocityCurveExponent = 0.8`. Velocity01 = max(v, 0.02).
- **GM-07 Re-arm and lockout.** After a strike, that mallet is disarmed until its head rises above the struck row's hit plane + `StrikeConfig.RearmHeight = 0.012`. While it's disarmed, crossings are ignored. A mallet can't strike again within `StrikeConfig.MinRestrikeInterval = 0.025`. The two mallets are independent, so two-mallet rolls on one bar work.
- **GM-08 Dead stroke.** `DeadStrokeDetector` (plain C#): when a head center is within ±`StrikeConfig.DampContactBand = 0.006` of a bar's hit plane, inside that bar's footprint, moving slower than `StrikeConfig.DampSpeedMax = 0.08` (3D speed), for `StrikeConfig.DampHoldSeconds = 0.10` continuously, it raises `StrikeBus.Damped(midi)` once. The bar's voices fade over `StrikeConfig.DampFadeSeconds = 0.06` (GM-09), and its glow decays fast (GM-11). It re-arms when the head leaves the band.
- **GM-09 Voice playback.** VoicePool (32 AudioSources under Bootstrap/Audio/Voices, created at boot) and VoiceAllocator (plain C#):
  - Layer: x = Velocity01 + hardness bias (`StrikeConfig.HardnessBiasSoft = -0.15`, `HardnessBiasMedium = 0`, `HardnessBiasHard = 0.20`; default Soft). x < `StrikeConfig.LayerThresholdMedium = 0.33` → Soft; < `LayerThresholdHard = 0.66` → Medium; otherwise Hard.
  - Clip = MarimbaSampleBank[midi − 36, layer].
  - Volume = AudioGain(Master) × AudioGain(Instrument) × dBToLinear(`AudioConfig.VelocityDbMin = -24` × (1 − Velocity01 ^ `AudioConfig.VelocityDbExponent = 0.6`)). AudioGain(step) = (step / 10)².
  - The source moves to WorldPos and calls Play() in the same frame as the strike. Settings: spatialBlend `AudioConfig.InstrumentSpatialBlend = 0.6`, Logarithmic rolloff, minDistance `AudioConfig.InstrumentMinDistance = 1.0`, maxDistance `InstrumentMaxDistance = 30`, spread `InstrumentSpread = 60`, dopplerLevel 0, reverbZoneMix 1.
  - Allocation: at most `AudioConfig.MaxVoicesPerNote = 2` per midi (the oldest of that note is stolen first). Otherwise take a free voice; if none is free, steal the voice with the lowest estimated level, gain × exp(−6.908 × elapsed / T60Fundamental(midi)).
  - Damp(midi) ramps that midi's voices to 0 over DampFadeSeconds, then Stop. StopAll(fade) ramps every voice over `AudioConfig.StopAllFadeSeconds = 0.10`. Ramps are per-frame volume writes, with no allocations.
  - Phase 7 adds PlayScheduled(midi, v, layer, worldPos, dspTime) for loop notes.
- **GM-10 Placeholder marimba samples.** The editor generator `ModalMarimbaSynth` renders 61 notes (36–96) × 3 layers as mono PCM16 48 kHz WAVs named `PH_Marimba_<midi>_<S|M|H>.wav`:
  - Partials k = 1, 2, 3 at ratios {1.0, 4.0, 9.9}; any partial above 16 kHz is omitted. Amplitudes: Soft {1, 0.10, 0.02}, Medium {1, 0.22, 0.06}, Hard {1, 0.38, 0.14}.
  - Decay: partial k = a_k · sin(2π f r_k t) · exp(−6.908 t / T60_k), with T60_1 = T60Fundamental(midi), T60_2 = T60_1 / 3, T60_3 = T60_1 / 6.
  - Attack: a linear rise over 4.0 / 2.5 / 1.5 ms (Soft / Medium / Hard).
  - Mallet noise: seeded white noise (seed = midi × 10 + layer) through a one-pole high-pass at f and a one-pole low-pass at min(6f, 9000 Hz), with exponential decay τ = 6 / 4 / 4 ms and amplitude 0.04 / 0.07 / 0.12 relative to partial 1.
  - Length = min(T60_1 × 1.05, 3.2) s, ending with a 20 ms cosine fade.
  - Each clip is normalized to a −1 dBFS peak; loudness comes from the runtime velocity gain.
  - Import: mono, Decompress On Load, ADPCM, Preload Audio Data on, Sample Rate Setting = Preserve.
- **GM-11 Bar and mallet visuals.**
  - `BarGlowState` (plain C#, float[64]): a strike sets glow[i] = max(glow[i], 0.35 + 0.65 v). Glow decays as exp(−dt / `InstrumentConfig.BarGlowTau = 0.40`), or τ 0.08 for a damped bar until it next sounds. Loop notes contribute × `LooperConfig.LoopVisualScale = 0.6`.
  - Bars shader (NM_Bars): a base `InstrumentConfig.BarBaseColor = #3B2219` with fixed-direction half-Lambert shading (no scene lights), a neon edge line in the bar's color (GM-12) at 0.25 + 0.75 × glow, and a top-face fill at glow. Out-of-scale bars (GM-28) multiply base and edge by 0.45. Resonators use the same bar index and glow at 0.5×.
  - Mallets: a PH_ shaft (radius 0.005) and head (HeadRadius). The head's emission = KeyColor × 0.3 + the last struck note color × flash, where flash = v on a strike, decaying with τ 0.15 (globals _NM_Mallet, _NM_MalletColorL/R).
  - Visual clamp (MalletVisualSolver, plain C#): while the head center is below a bar's hit plane inside its footprint, pitch the rendered mallet about the grip so the head sits on the plane, up to `StrikeConfig.VisualClampMaxDegrees = 25`; beyond that, render unclamped. This is visual only.
- **GM-12 Pitch colors.** `PitchColorMap` (plain C#): hue(pc) = (FifthsIndex(pc) × 30° + `ReactiveConfig.HueOffset = 0`) mod 360. Note color(m) = HSV(hue, lerp(1.0, 0.6, u), lerp(0.75, 1.0, u)) with u = clamp01((m − 36)/60). Lane color (pc only) = HSV(hue, 0.9, 1.0). Circular hue interpolation always takes the shortest arc.
- **GM-13 Reactive state.** `ReactiveState` (plain C#) consumes StrikeEvents (FromLoop strikes are scaled by `LooperConfig.LoopReactiveScale = 0.6`) and is ticked each frame with unscaled dt, frozen while paused.
  - Lanes 0–11 = pitch classes, 12 = Low (midi ≤ `ReactiveConfig.LowMaxMidi = 59`), 13 = Mid (≤ `MidMaxMidi = 71`), 14 = High, 15 = Global.
  - On a strike, raw[pc] += v × `LaneGain = 1.0` × the reactivity LaneGainScale; raw[register] += v × `RegisterGain = 1.0`; raw[15] += v × `GlobalGain = 0.5`. Each clamps to `LaneMax = 1.5`.
  - Decay: raw ← raw × exp(−dt/τ) with τ = `DecayPitch = 0.60`, `DecayLow = 1.20`, `DecayMid = 0.80`, `DecayHigh = 0.40`, `DecayGlobal = 1.00`.
  - Visible lane energy (for small elements) follows raw with a first-order attack τ = `VisibleAttackTau = 0.03`, and equals raw while falling.
  - KeyColor: when the harmony confidence ≥ `ChordConfidenceThreshold = 0.70`, the target hue = the chord root's hue; otherwise the last note's hue. The hue is smoothed circularly with τ `KeyHueTau = 0.8`. KeyColor = HSV(hue, `KeySaturation = 0.85`, 1). Starting hue 0.
  - Mood (0 = minor, 1 = major): the target is 1 for a major chord and 0 for minor (when confident), otherwise unchanged. Smoothed with τ `MoodTau = 2.5`, starting at 0.5. In Idle, it drifts to 0.5 with τ `MoodIdleTau = 6.0`.
  - Notes inside one frame are processed in order. The class owns preallocated arrays only.
- **GM-14 Harmony analyzer.** `HarmonyAnalyzer` (plain C#):
  - It keeps a pitch-class histogram h[12]: a strike adds v to h[pc]; h decays as exp(−dt / `ReactiveConfig.HarmonyTau = 1.5`).
  - Every `HarmonyEvalInterval = 0.1` s, if Σh < `HarmonyMinEnergy = 0.5`, confidence = 0. Otherwise, for each root r and quality q ∈ {Major {0, 4, 7}, Minor {0, 3, 7}}: score = Σᵢ h[i] · T_q[(i − r) mod 12] / (‖h‖ · √3).
  - Best score → Root, Quality, Confidence. Ties prefer Major, then the lower root.
- **GM-15 Flash safety.** `FlashLimiter` (plain C#) turns raw lanes 12–15 into `RegisterSafe` (4 values in 0..1):
  - x = raw / LaneMax → a first-order low-pass with τ = the reactivity `SafeSmoothing` (Standard 0.18) → a rise slew limit of `ReactiveConfig.SafeMaxRisePerSecond = 1.0` per second (falls are unlimited).
  - Large-area elements (sky, ground, walls, nebulae, the sun, anything that can subtend > 10° in both axes from the play position) may read only RegisterSafe × _NM_SafeMaxBoost, the slow palette colors (GM-17), and ripples. Never the visible lanes.
  - Proven by tests: 5 Hz and 10 Hz trains of v = 1 strikes on one note for 3 s give a peak-to-trough of RegisterSafe.w × SafeMaxBoost ≤ 0.10 over the last 1 s, at every reactivity level. A single strike gives at most one local maximum. If a test fails with the starting values, raise SafeSmoothing for that level until it passes, and log the value in docs/PROGRESS.md.
- **GM-16 Ripples.** `RippleBuffer` (plain C#) is a ring of 8 ripples {origin, startTime, color, strength}:
  - Each strike pushes origin = WorldPos projected to y = 0, color = note color, strength = v (× LoopReactiveScale for loop notes). The oldest ripple is overwritten.
  - Shape: `ReactiveConfig.RippleSpeed = 3.0`, `RippleWidth = 0.25`, lifetime = the reactivity RippleLifetime (Standard 4.0), max alpha = the reactivity RippleMaxAlpha (Standard 0.6). Alpha fades linearly over the lifetime.
  - Surfaces render ring intensity = strength × smoothstep over |distance − speed × age| < width.
- **GM-17 Density, Surge, Idle, palette.**
  - DensityMeter: a ring buffer of 64 strike timestamps; notes/s over `ReactiveConfig.DensityWindow = 2.0`. Intensity = clamp01(rate / `FullIntensityRate = 8`), smoothed τ 1.0.
  - SurgeMeter: live strikes add v; it decays linearly at `SurgeDecayPerSecond = 1.2`. Reaching `SurgeThreshold = 24` while not in cooldown starts a Surge: an envelope rising over `SurgeAttack = 1.5`, holding `SurgeHold = 5.0`, releasing over `SurgeRelease = 1.5`, then a `SurgeCooldown = 30` s cooldown during which the meter stays at 0. It raises SurgeStarted. Loop strikes don't add. `DebugConfig.DevForceSurgeHoldSeconds = 1.0` (dev builds: both grips) forces one.
  - IdleTracker: Idle rises linearly to 1 over `IdleRise = 3.0` once `IdleDelay = 8.0` s pass with no strike (live or loop), and falls to 0 over `IdleFall = 0.3` on a strike.
  - PaletteBlender (plain C#): from the active ScenarioDefinition's minor and major colors, each frame: base = lerp(minor, major, Mood). SkyTop/SkyHorizon = lerp(base, KeyColor × luminance(base) / luminance(KeyColor), KeyInfluence × 0.3); Ground uses × 0.2; Line uses × 1.0.
- **GM-18 Shader global contract.** `ReactiveGlobals` (MonoBehaviour, Bootstrap, [DefaultExecutionOrder(1000)]) writes these in LateUpdate using cached Shader.PropertyToID ids (`ShaderIds`) and preallocated arrays. Every array global is set once at full length in Awake, before any renderer draws (Unity fixes a global array's size on first set).

  | Global | Type | Content |
  |---|---|---|
  | _NM_LaneEnergy | float[16] | Visible lane energy 0..1.5 (GM-13) |
  | _NM_LaneColor | Vector[16] | 0–11 lane colors (GM-12, linear); 12–15 = KeyColor |
  | _NM_RegisterSafe | Vector4 | Flash-limited Low, Mid, High, Global (GM-15) |
  | _NM_SafeMaxBoost | float | Reactivity SafeMaxBoost (Standard 0.35) |
  | _NM_KeyColor | Color | Linear KeyColor |
  | _NM_State | Vector4 | (Mood, Intensity, Surge envelope, Idle) |
  | _NM_SkyTop, _NM_SkyHorizon, _NM_GroundColor, _NM_LineColor | Color | PaletteBlender output |
  | _NM_Ripples | Vector[8] | xyz origin (world), w start time (reactive time) |
  | _NM_RippleColors | Vector[8] | rgb color, a strength |
  | _NM_RippleShape | Vector4 | (speed, width, lifetime, maxAlpha) |
  | _NM_Time | Vector4 | (reactiveTime: freezes on pause, ambientTime: never freezes, 0, 0) |
  | _NM_BarGlow | float[64] | GM-11 |
  | _NM_BarHighlight | float[64] | 1 = in scale or no highlight, 0 = out of scale (GM-28) |
  | _NM_BarColor | Vector[64] | Note color per bar index (recomputed on range change) |
  | _NM_Mallet | Vector4 | (flashL, flashR, 0, 0) |
  | _NM_MalletColorL, _NM_MalletColorR | Color | Last struck note color per hand |

  Generated meshes carry their lane index in UV2.x (0–15; −1 = none) and a height fraction 0..1 in UV2.y. Every NM shader includes `NM_Common.hlsl`, which declares these globals.
- **GM-19 Scenario contract.** Every scenario scene has:
  - A `ScenarioRoot` that registers its ScenarioId and its reactors with the registry in Awake and unregisters them in OnDestroy.
  - A Deck: a disc of radius 2.0 at y = 0 with NM_RippleSurface (not in Celestial; see GM-24).
  - A sky (NM_NeonSky on an inverted sphere of radius 450).
  - 12 pitch-class lane elements in circle-of-fifths order (azimuth = FifthsIndex(pc) × 30°, clockwise from +Z seen from above).
  - One Low, one Mid and one High register element; a High-note one-shot spawner; a Surge set piece; Idle behavior; ripples on the ground.
  - No geometry within 2.5 m horizontal of the origin except the deck and Selva's flowers.
  - ≤ 250k triangles and ≤ 70 draw calls for the environment.

  `ScenarioDefinition` fields: Id, DisplayName, SceneName, MinorSkyTop, MinorSkyHorizon, MinorGround, MinorLine, MajorSkyTop, MajorSkyHorizon, MajorGround, MajorLine, KeyInfluence (0.35), StarDensity, ReverbPreset, AmbienceClip, AmbienceDb, TileSwatch (2 colors). `ScenarioCatalog` lists the 5 in ScenarioId order: SynthHorizon, Abyss, CrystalCavern, Selva, Celestial.

  Each scenario's layout lives in a plain C# `<Scenario>Layout` class (seeded with `ScenarioDefinition.Seed`, whose starting value is the enum index × 1000 + 7). Geometry comes from plain C# mesh builders and is saved as mesh assets by the setup scripts. Transform-driven reactors read ReactiveState through the registry and allocate nothing per frame.
- **GM-20 Synth Horizon.** Palette: minor sky #0B0322 → horizon #3A0CA3, ground #07020F, line #7B2FF7; major sky #1A0633 → horizon #FF5E7E, ground #120318, line #FF2E97; StarDensity 0.3; reverb Auditorium.

  | Element | Geometry (PH_) | Placement | Drive | Response |
  |---|---|---|---|---|
  | Ground | Plane 400 × 400 (20 × 20 grid) | y = −0.001 | Palette, ripples, RegisterSafe.w | NM_RippleSurface Grid: cell 2.0, line width 0.04, distance fade 60 → 200 m |
  | Deck | Disc r 2.0, 48 segments | origin | Ripples | Grid cell 0.5 |
  | Sun (Low) | Quad 120 m | (0, 35, 320) facing origin | RegisterSafe.x | NM_Sun: vertical gradient (minor #8338EC → #3A86FF, major #FFBE0B → #FF006E, lerped by Mood); 8 horizontal cut bands in the lower half, gap = 0.08 + 0.20 × safe × boost; brightness 1 + safe × boost |
  | Mountains (lanes 0–11) | 8-sided cone, 3 noise-displaced rings (seed per peak), unshared vertices with baked barycentrics | ring radius 140, azimuth per GM-19, height 22 + 8 × (i mod 3), base radius 30 | Lane energy | NM_NeonUnlit wire edges in lane color at 0.2 + energy; height fill to energy |
  | Horizon band (Mid) | Open cylinder r 180, height 0.6 | y = 0.5 | RegisterSafe.y | Line color × (0.4 + safe × boost × 2) |
  | Shooting stars (High) | Pool of 12 TrailRenderers (time 0.25 s, width 0.6 → 0) | Spawned per strike with midi ≥ 72, at most 8/s: azimuth = rig forward + lerp(−60°, 60°, bar x / TotalWidth + 0.5), elevation 20–55°, distance 250 | Strike | Travels 70 m/s, down-sideways, for 0.9 s, in the note color |
  | Surge | 8 additive quads 300 × 1.2 m | From behind the sun, fanned −35° … +35° | Surge | Sinusoidal sweep ±10° at 0.05 Hz, alpha = Surge × 0.8, KeyColor; grid line brightness × (1 + 0.5 × Surge) |
  | Idle | — | — | Idle | Sun scale breathes 1.0 ↔ 1.03 (6 s period); grid alpha × (1 − 0.5 × Idle) |
- **GM-21 Bioluminescent Abyss.** Palette: minor sky #000814 → horizon #003049, ground #001D3D, line #00B4D8; major sky #03045E → horizon #0096C7, ground #023E8A, line #FF7F7F (coral); StarDensity 0; reverb Hangar.

  | Element | Geometry | Placement | Drive | Response |
  |---|---|---|---|---|
  | Seabed | Disc r 150, 64 segments | y = 0 | Palette, ripples | NM_RippleSurface Sand (hash grain, no grid); ripples as caustic rings; fade to horizon 40 → 120 m |
  | Light shafts | 5 additive quads 6 × 40 | y 30–60 overhead, static | — | Alpha 0.08, line color |
  | Jellyfish (lanes) | Bell hemisphere r 0.9 (16 × 8) + 8 tentacle strips 0.03 × 2.5 (6 segments) | ring radius 11, height 3.5 + 1.5 × (i mod 3) | Lane energy | NM_NeonUnlit Pulse: bell contracts along normals by 0.12 × energy; emission in the lane color. JellyRise: when the lane's energy crosses 0.4 upward, the target y offset += 0.6 (cap 1.5), approached at 1.0 m/s, then it sinks at 0.1 m/s; idle bob ±0.1 at 0.2 Hz |
  | Whale (Low) | Lathe body 24 m (24 × 12) + tail fin plane | orbit radius 70, height 18, constant 1.2°/s | RegisterSafe.x | Side stripe emission = safe × boost × 2 |
  | Kelp (Mid) | 48 ribbons 0.25 wide, 10 segments | seeded at radius 5–30, minimum spacing 3, height 6–14 | Visible lane 13 | Sway 0.3 m at 0.15 Hz; a glow band travels up at 2 m/s with brightness = energy |
  | Plankton (High) | One ParticleSystem, max 600, NM_Glow additive | Per strike with midi ≥ 72: emit 24 at rig forward 2.5 m, lateral = lerp(−2, 2, bar x / TotalWidth + 0.5), height 1.2–2.2 | Strike | Start speed 0.3 random, upward drift 0.15 m/s, life 3.5 s, size 0.03–0.06, note color |
  | Surge | Seabed sparkle layer + manta wing mesh (6 m span) | Manta straight path (−80, 15, 60) → (80, 15, 60) over 16 s, once per Surge | Surge | Sparkle alpha = Surge; jellyfish emission + 0.5 × Surge |
  | Idle | — | — | Idle | Jellyfish pulse at 0.2 Hz; kelp glow 0.3 |
- **GM-22 Crystal Cavern.** Palette: minor sky #05000F → horizon #10002B, ground #10002B, line #7209B7; major sky #12002B → horizon #3C096C, ground #240046, line #F72585; StarDensity 0; reverb Cave.

  | Element | Geometry | Placement | Drive | Response |
  |---|---|---|---|---|
  | Dome | Icosphere subdivision 4, radius 20, inverted, 3D value-noise displacement amplitude 2.0 (frequency 0.15); vertices below y = 0 flattened to −0.05 | center (0, 2, 0) | Palette, ripples, RegisterSafe.x | NM_RippleSurface Veins (world-space cellular lines): vein brightness = 0.3 + safe × boost × 2; ripples use 3D distance from their origin |
  | Floor | Disc r 18 | y = 0 | Ripples | Veins mode |
  | Crystal clusters (lanes) | 7 hex prisms per cluster (radius 0.15–0.35, length 0.8–2.2, pointed tip), seeded within 25° of the cluster axis | azimuth per GM-19, distance 9 + (i mod 2) × 2; even i on the floor; odd i embedded at y 3–5, tilted 30° toward center | Lane energy | NM_NeonUnlit Rim + height fill along each prism, lane color |
  | Stalactites (Mid) | 36 cones (6 sides), length 1–3 | Seeded on the dome where y > 8 | Visible lane 13 | Tip glow (height fill inverted) |
  | Glints (High) | Pool of 32 additive star quads 0.25 m | Per strike with midi ≥ 72: 2 glints on random prism tips of that pitch class's cluster | Strike | Scale pop 0 → 1 → 0 over 0.6 s, note color |
  | Surge | Crystals + an additive cylinder r 0.8 | Column at (0, ·, 6) from the floor to the dome | Surge | All crystals scale 1.0 → 1.15 (eased by the envelope); column alpha 0.35 × Surge |
  | Idle | — | — | Idle | Crystal emission shimmer ±0.1 (noise at 0.3 Hz) |
- **GM-23 Selva Neón.** Palette: minor sky #020812 → horizon #0B3D2E, ground #081C15, line #2DC653; major sky #0A0F2C → horizon #5A189A, ground #1B4332, line #FF9E00; StarDensity 0.5; reverb Forest.

  | Element | Geometry | Placement | Drive | Response |
  |---|---|---|---|---|
  | Ground | Disc r 90 | y = 0 | Palette, ripples | Sand mode, fade 30 → 80 m |
  | Treeline | 64 trees: 6-sided trunk + 3 icosphere-subdivision-1 blobs | seeded at radius 25–60, height 12–25 | KeyColor | Dark base; edge glow KeyColor × 0.15 (static intensity) |
  | Pyramid (Low) | 7 stepped tiers, base 34 × 34, top 8 × 8, height 24, temple box 6 × 6 × 4 on top, plus a separate tier-edge line mesh | (0, 0, 75) | RegisterSafe.x | Tier edges fill bottom to top with safe × boost × 2.5, line color |
  | Steles (lanes) | Slab 1.2 × 3.0 × 0.4 + emissive motif quads 0.01 in front of the face | ring radius 8.5, facing origin, azimuth per GM-19 | Lane energy | Motif = (i mod 4) of the 4 motifs below; emission in the lane color |
  | Fireflies (Mid) | One persistent ParticleSystem, 220 particles, NM_Glow | Shell of radius 3–15, height 0.5–6, noise motion 0.2 m/s | Visible lane 13 (shader) | Brightness 0.4 + energy |
  | Flowers (High) | 24 clusters, each 5 petal strips around a center | Seeded ring radius 2.6–5.0 | Strike with midi ≥ 72 | Cluster (midi − 72) mod 24 opens (petal scale 0.5 → 1.0 over 0.15 s), holds 1.5 s, closes over 1.5 s; note color |
  | Surge | LineRenderer, 14 points, width 0.3 + vertex star quads | Azimuth 0°, elevation 28°, distance 160, 45 m wide | Surge | Draws progressively over 2 s (positionCount animation), alpha = Surge envelope, KeyColor |
  | Idle | — | — | Idle | Fireflies 0.4; steles breathe at 0.1 Hz |

  Stele motifs are rectangles (x, y, w, h) on an 8 × 20 grid of 0.15 m cells covering the face:
  - A (stairs): (1,2,2,1) (2,3,2,1) (3,4,2,1) (4,5,2,1) (5,6,2,1) (1,17,2,1) (2,16,2,1) (3,15,2,1) (4,14,2,1) (5,13,2,1).
  - B (fret): (1,3,6,1) (6,4,1,4) (2,7,5,1) (2,5,1,2) (3,5,2,1), and the same set repeated at y + 9.
  - C (eye): (2,8,4,1) (2,12,4,1) (1,9,1,3) (6,9,1,3) (3,10,2,1).
  - D (bands): (1,2,6,1) (1,5,6,1) (1,8,6,1) (1,11,6,1) (1,14,6,1) (1,17,6,1) (3,3,2,1) (3,9,2,1) (3,15,2,1).

  Jaguar points (x, y in a unit box, polyline order): (0.00,0.55) (0.12,0.45) (0.30,0.52) (0.62,0.55) (0.74,0.62) (0.78,0.72) (0.92,0.60) (0.86,0.52) (0.70,0.40) (0.68,0.10) (0.45,0.36) (0.25,0.10) (0.18,0.40) (0.12,0.45).
- **GM-24 Celestial Observatory.** Palette: minor sky #000000 → horizon #10002B, ground #0A0A1A, line #4CC9F0; major sky #03001C → horizon #3C096C, ground #14102A, line #FFD60A; StarDensity 1.0; reverb Concerthall.

  | Element | Geometry | Placement | Drive | Response |
  |---|---|---|---|---|
  | Platform (deck) | Disc r 2.5, 0.3 thick + rim torus (tube 0.04) + railing torus at height 1.0 | origin; nothing below it but the sky | Ripples, KeyColor | Platform top uses NM_RippleSurface Plain; rims glow KeyColor × 0.6 |
  | Starfield | Sky shader | — | — | Static: no rotation |
  | Orbs (lanes) | Icosphere subdivision 3, radius 1.0 + 0.25 × (i mod 4), + annulus ring (48 segments) tilted 20° | ring radius 18, height 1.6 + 2.5 × sin(i × 60°), azimuth per GM-19 | Lane energy | Emission banding; when v ≥ 0.6, a halo annulus from a pool of 12 expands from 1× to 3× the orb radius over 1.2 s, fading |
  | Nebulae (Low) | 3 additive quads 200 m, noise shader | Distance 350, azimuth 30° / 160° / 260°, elevation 10–35°, facing origin | RegisterSafe.x | Brightness 0.4 + safe × boost × 1.5 |
  | Aurora (Mid) | 4 ribbon strips, 60 segments, 90 × 12 m | Arcs at height 35–50, distance 60 | RegisterSafe.y | Vertex wave 3 m at 0.08 Hz; brightness 0.3 + safe × boost × 2, line color |
  | Constellation stars (High) | 48 star quads 3 m | Seeded on a sphere of radius 300, elevation 15–75° | Strike with midi ≥ 72 | Star midi mod 48 flares (scale 1 → 2.5, attack 0.03, decay 0.5), note color |
  | Surge | Galaxy quad 250 m | Elevation 70°, azimuth 0° | Surge | Alpha = Surge; every orb halo fires once at SurgeStarted |
  | Idle | — | — | Idle | Orb emission breathes at 0.1 Hz |
- **GM-25 Scenario switching.** `ScenarioService` (state machine in plain C# `ScenarioSwitcher` over an `IScenarioLoader`; adapter `ScenarioService`):
  - SwitchTo(id): ignored while a switch is in progress; a switch to the current id only closes panels.
  - Sequence: fade out `ComfortConfig.SceneFadeOutSeconds = 0.25` → unload the current scenario scene → load the next additively and set it active → apply the definition (palette, reverb zone preset, ambience crossfade over 0.5 s) → reset ripples → fade in `SceneFadeInSeconds = 0.35` → show the title card (UI-09).
  - The instrument keeps sounding during the fade.
  - Next/Previous wrap around the catalog. Quick switch: hold B (next) or Y (previous) for `ComfortConfig.QuickSwitchHoldSeconds = 0.4` (HoldButton, plain C#).
  - Records visited scenarios (GM-29). Boot loads the saved last scenario (default SynthHorizon).
- **GM-26 Looper.** Looper input (console and shortcuts) is active only in GameFlow Play while not paused (Phase 6 onward; before that, whenever not paused). `LoopRecorder` and `LoopPlayer` (plain C#, over an `IDspClock`). States {Empty, Armed, Recording, Playing, Overdubbing, Stopped}.
  - REC from Empty → Armed. The first live strike starts Recording at that strike's DSP time (LoopStart).
  - REC while Recording → length = now − LoopStart (snapped per GM-27 when the metronome is on), clamped to [`LooperConfig.MinLoopSeconds = 1.0`, `MaxLoopSeconds = 32`] → Playing. Recording auto-closes at MaxLoopSeconds.
  - REC while Playing → Overdubbing (a new layer, same length). REC again → Playing. At most `LooperConfig.MaxLayers = 4`; REC at 4 layers shows a notice and does nothing. At most `MaxEventsPerLayer = 512`; extra events are dropped.
  - Events {offset = (strikeTime − LoopStart) mod length, midi, velocity01}.
  - PLAY/STOP toggles Playing ↔ Stopped. Playback restarts at offset 0 on PLAY.
  - UNDO removes the last layer (none left → Empty). CLEAR (hold 1.0 s) → Empty.
  - Playback: each frame, schedule every event whose next occurrence falls within [dspNow, dspNow + `LooperConfig.LookaheadSeconds = 0.06`] with VoicePool.PlayScheduled, positioned at its bar. When dspNow reaches an event, publish a StrikeEvent with FromLoop = true (bar glow, reactive state, ripples). Each event is scheduled once per cycle.
  - Events for bars outside the current range play sound but skip visuals.
  - Pause: stop scheduled voices and remember the cycle offset; resume continues from it. Changing scenario doesn't stop the loop.
- **GM-27 Metronome.** Off by default; `LooperConfig.BpmDefault = 100`, range 50–200 in steps of 5; 4/4.
  - Clicks are scheduled on the DSP clock (accent on beat 1) through a 2D source in the Clicks category.
  - When on during recording: LoopStart is rounded to the nearest beat, and length is rounded to the nearest whole bar (minimum 1 bar). Events with negative offsets wrap to the end.
- **GM-28 Practice aids.**
  - Note labels: Off / Letters / Solfège (default Off). Labels render from a baked atlas (24 cells: 12 letter names + 12 solfège) on one generated quad mesh lying flat on the bar tops, 0.03 from each bar's front edge, cap height 0.018, rebuilt on range or mode change. One draw call.
  - Scale highlight: off by default; Root (C–B, default C); Scale ∈ {Major {0,2,4,5,7,9,11}, Minor {0,2,3,5,7,8,10}, MajorPentatonic {0,2,4,7,9}, MinorPentatonic {0,3,5,7,10}, Blues {0,3,5,6,7,10}}, default MajorPentatonic. `ScaleMath` (plain C#) fills _NM_BarHighlight. Notes aren't disabled.
- **GM-29 Stats.** ProgressService: TotalNotes (live strikes), VisitedMask (5 bits), SurgesTriggered, MaxLoopLayers, LastScenario.

### XR — Interaction, comfort, session
- **XR-01 Rig.** An XRI Starter Assets "XR Origin (XR Rig)" in the Bootstrap scene, Floor tracking origin, PXR_Manager on the XR Origin root, PICO loader enabled for Android.
  - Disabled: teleport interactors and provider, continuous move, continuous turn, grab move, and near-far near-grab casting (nothing is grabbable).
  - Kept: SnapTurnProvider, the NearFarInteractor far UI ray, the XRPokeInteractors (re-attached to the mallet tips, XR-13), and the HapticImpulsePlayers.
  - `XR Origin/Camera Offset/InstrumentAnchor/Instrument` holds the instrument (GM-03); `InstrumentAnchor/LooperConsole` holds the console (UI-08).
- **XR-02 Spawn.** The XR Origin starts at the world origin facing +Z. The instrument is placed per GM-03 once tracking is stable.
- **XR-03 Snap turn.** Right thumbstick left/right, `ComfortConfig.SnapTurnDegrees = 45`. No smooth turn. The instrument turns with the rig (XR-01 hierarchy), and the strike detector needs no resample because it works in instrument space.
- **XR-04 No artificial locomotion.** No teleport, smooth move or vignette (Section 2). Left stick: flicks slide the instrument (left/right) or nudge its height (up/down); click re-centers it (GM-03). These move the instrument, never the camera.
- **XR-05 Seated mode.** `ComfortConfig.SeatedModeDefault = false`. When on, Camera Offset Y = max(0, `ComfortConfig.SeatedTargetEyeHeight = 1.55` − measured camera floor height), measured on toggle and on every recenter. Standing uses 0. The instrument height is stored in Camera Offset space, so calibrating seated works unchanged.
- **XR-06 Comfort constraints.**
  - The camera is never moved or rotated except by snap turn and the scenario fade. No camera shake, ever (Surge included).
  - Vection: no ground, wall or sky texture scrolls. No element ring around the player rotates faster than 2°/s. Moving set-piece objects stay under 15° of visual angle.
  - Only notices (UI-07) and the scene fade are head-locked.
  - Scene fades are black, with the times in GM-25.
- **XR-07 Photosensitivity.** GM-15 for every large-area element. Reactivity levels (`ReactiveConfig`, default Standard):

  | Level | SafeSmoothing | SafeMaxBoost | LaneGainScale | RippleMaxAlpha | RippleLifetime |
  |---|---|---|---|---|---|
  | Calm | 0.35 | 0.20 | 0.6 | 0.35 | 2.5 |
  | Standard | 0.18 | 0.35 | 1.0 | 0.60 | 4.0 |
  | Vivid | 0.12 | 0.50 | 1.3 | 0.80 | 5.0 |

  The safety panel (UI-02) carries a photosensitivity warning and a button that sets Calm.
- **XR-08 Recenter.** On the system recenter (XRInputSubsystem.trackingOriginUpdated, or a PICO SDK recenter event if that one doesn't fire), re-place the instrument in front of the camera (GM-03) and recompute the seated offset. The world doesn't move.
- **XR-09 Pause & resume.** SessionState holds [Flags] PauseReason {FocusLost, HmdRemoved, UserMenu}.
  - Adding FocusLost or HmdRemoved also adds UserMenu, so the pause UI stays until the player resumes. Resume() succeeds only when FocusLost and HmdRemoved are both clear.
  - While paused: strikes are ignored; VoicePool.StopAll(0.10); the looper pauses (GM-26); reactive time freezes; ambience ducks by `AudioConfig.PauseAmbienceDuckDb = -12`; UI sounds still play.
  - On resume, every mallet sample resets (GM-05).
  - Left Menu toggles UserMenu.
- **XR-10 Boundary.** The PICO system boundary is used as-is, with no custom code. Its UI causes focus loss, which pauses the game. The safety panel asks for 1.5 m × 1.5 m.
- **XR-11 Haptics** (amplitude, seconds), all via HapticsService:

  | Pattern | Hand | Amplitude | Duration | Repeats |
  |---|---|---|---|---|
  | `FeedbackConfig.Strike` | striking hand | lerp(0.12, 0.75, v) | 0.010 + 0.025 × v | 1 |
  | `FeedbackConfig.DeadStroke` | that hand | 0.08 | 0.02 | 1 |
  | `FeedbackConfig.InstrumentSlide` | left | 0.15 | 0.02 | 1 |
  | `FeedbackConfig.HeightNudge` | left | 0.10 | 0.01 | 1 |
  | `FeedbackConfig.SurgeStart` | both | 0.30 | 0.12 | 1 |
  | `FeedbackConfig.Calibrated` | both | 0.40 | 0.08 | 1 |
  | `FeedbackConfig.LooperToggle` | pressing hand | 0.30 | 0.04 | 1 |
  | `FeedbackConfig.UiPress` | pressing hand | 0.10 | 0.01 | 1 |
  | `FeedbackConfig.QuickSwitch` | pressing hand | 0.25 | 0.03 | 2, with a 0.06 s gap |

  `FeedbackConfig.HapticsEnabledDefault = true`.
- **XR-12 Display.** At boot, query the display refresh rates the device supports through the PICO SDK (confirm the API or PXR_Manager setting in the source). Request `PerformanceConfig.DisplayRefreshRateHz = 90` if it's supported; otherwise request the closest supported rate that is ≥ 72 Hz. Log the supported list and the actual rate.
- **XR-13 Mallets and UI.**
  - Each controller's XRPokeInteractor attach transform moves to its mallet tip (GM-04), so mallets poke the looper console and any panel within reach.
  - Far panels use the NearFarInteractor UI ray from the controller aim pose, with trigger to select. Its line shows only while it hovers a UI target (confirm the 3.x line visual setting).
  - Strikes stay active while the ray hovers UI.
  - The poke interactor never interacts with bars (bars aren't interactables).
- **XR-14 Handedness.** `ComfortConfig.DominantHandDefault = Right`. It decides which side the looper console stands on. Bindings don't change.

### UI
- **UI-01 Panel standard.** World-space uGUI Canvas at `UIConfig.CanvasScale = 0.001` (1 unit = 1 mm), TextMeshPro, TrackedDeviceGraphicRaycaster, and XRUIInputModule on the EventSystem.
  - Ray (trigger) and poke both work. Minimum target `UIConfig.MinButtonSizeMm = 80` (looper console: 50 mm, poke only).
  - Menus sit 1.2–1.8 m from the player, are yaw-only and never head-locked. Every control has default, hover, pressed and disabled states (UI-11).
- **UI-02 Safety panel.** 760 × 520 mm, 1.4 m ahead, center 0.1 below eye height, on first launch.
  - Title "Before you play".
  - Body: "Clear 1.5 m around you — you'll swing your arms. Wear your wrist straps. This experience has flashing colored lights that react to music; if you're sensitive to flashing light, choose Calm. Take a break if you feel uncomfortable."
  - Buttons: "I'm ready" (primary) and "Use Calm visuals" (secondary: sets Calm, then continues). Either sets SafetyNoticeSeen.
- **UI-03 Calibration panel.** 700 × 420 mm, 1.3 m ahead, center 0.15 below eye height.
  - Shown on first run after safety, and from Pause → Adjust Instrument. The instrument is hidden.
  - A world-space ghost plane (PH_, 1.6 × 0.5, 30% alpha Accent, centered in front of the player at the GM-03 distance) follows the mean mallet-head height live.
  - Text: "Hold both mallets where you want the bars, then hold A." Holding A for `PlacementConfig.CalibrateHoldSeconds = 1.0` (a ring fills) sets PlayHeight = mean head-center y − HeadRadius, clamped, and plays the Calibrated haptic.
  - Buttons: "Use my height" (automatic, GM-03) and "Done" (primary; enabled once a height is set).
- **UI-04 Scenario select panel.** 1000 × 560 mm, 1.5 m ahead along the instrument's forward, center at eye height + 0.05, facing the player.
  - Title "NEON MARIMBA".
  - 5 tiles (170 × 220 mm): name, a 2-color swatch strip (minor → major sky horizon), and a "NOW" tag on the current scenario.
  - Close (secondary). Shown at first run after calibration, and from Pause → Worlds. Selecting a tile switches (GM-25) and closes the panel.
  - The instrument stays playable while the panel is open.
- **UI-05 Pause menu.** 600 × 700 mm, `UIConfig.PauseDistance = 1.2` ahead of the head, yaw-only, center `UIConfig.PauseHeightBelowEye = 0.15` below eye height.
  - "Paused". Resume (primary); Worlds, Options, Adjust Instrument, Re-center Instrument, Quit (secondary).
  - Footer "Menu to resume".
- **UI-06 Options panel.** 1000 × 720 mm; it replaces the content of its opener at the same pose. Changes apply immediately and persist. Tabs (segmented):
  - INSTRUMENT: Range (Compact / Standard / Concert), Mallets (Soft / Medium / Hard), Mallet angle (stepper 0–40 in steps of 10), Height (stepper ±1 cm, shows meters), Distance (stepper 0.20–0.45 in steps of 0.025).
  - PRACTICE: Note labels (Off / Letters / Solfège), Scale highlight (toggle), Root (stepper C–B), Scale (segmented: Maj / Min / Maj Pent / Min Pent / Blues).
  - VISUALS: Reactivity (Calm / Standard / Vivid); in development builds only, Reactive debug (toggle).
  - SOUND: Master, Instrument, Ambience, Clicks (steppers 0–10), Reverb (toggle), Haptics (toggle).
  - COMFORT: Seated mode (toggle), Dominant hand (Left / Right).
- **UI-07 Notices.** Head-locked pills, one visible at a time (newest replaces), `UIConfig.NoticeDistance = 1.5` ahead, `UIConfig.NoticeBelowEye = 0.30` below eye height, shown `UIConfig.NoticeSeconds = 1.5` with 0.2 s fades.
  - Texts: "Height 0.94 m", "Instrument re-centered", "Range: Standard", "Loop: recording", "Loop: 4 layers max", "Loop cleared", "Calibrated".
- **UI-08 Looper console.** A 220 × 150 mm canvas on a PH_ pedestal at InstrumentAnchor local (±0.62, −0.10, −0.22) (+ on the dominant side), yawed 50° toward the player and tilted 40° back. It doesn't move with the instrument slide.
  - Buttons: REC (Rec color while Armed or Recording, Accent while Overdubbing), PLAY/STOP, UNDO, CLEAR (hold 1.0 s, with a fill), METRO (toggle) and BPM −/+.
  - Status: 4 layer pips, a loop progress ring, and a beat light.
  - All buttons are 50 × 50 mm, poke only, with `UIConfig.PokeDepthMm = 10` and a poke direction filter facing the panel normal.
  - Shortcuts: A = REC; X tap = UNDO; X hold 1.0 s = CLEAR.
- **UI-09 Title card.** On each scenario load: the scenario name, centered 1.8 m ahead at eye height + 0.3, yaw-only, shown 2.0 s with 0.3 s fades.
- **UI-10 Entitlement failure panel (Phase 9).** 700 × 400 mm at the UI-04 pose, Rec frame: "Couldn't verify your purchase." A countdown "Closing in N s" with a bar emptying over `PlatformConfig.EntitlementFailQuitSeconds = 10`, and Quit. The app quits at 0.
- **UI-11 Visual style tokens.** All tokens live in `UITheme` (`R/UI/UITheme.cs`, asset `Assets/_Project/Config/UITheme.asset`). No color or size literals in views or setup code outside UITheme and UIConfig. Placeholders until an art pass.

  | Token | Hex | Used for |
  |---|---|---|
  | PanelFill | #0E0B1F | Panel face |
  | PanelFrame / PanelBase | #FF3EA5 / #8A1B5A | 6 mm neon frame / 10 mm hard base offset |
  | Well | #07060F | Tracks, wells |
  | TextPrimary / TextMuted / TextDim | #F2EEFF / #A59BC9 / #625A85 | Text on navy |
  | Ink | #0B0716 | Text on light faces |
  | Accent / AccentBase | #29E7FF / #12808F | Primary buttons, hover ring, selected segment |
  | Secondary / SecondaryBase | #E6E1F5 / #8F88AD | Secondary buttons |
  | Slate / SlateText | #2E2850 / #7A70A3 | Disabled, toggle-off |
  | Ok / Warn / Rec | #3DF5A1 / #FFC23D / #FF4D4D | Status |

  - Typography (LiberationSans SDF, mm): `UIConfig.TitleFontSize = 60`, `HeaderFontSize = 44`, `BodyFontSize = 34`, `ButtonFontSize = 34`, `LabelFontSize = 28`, `NoticeFontSize = 44`, `TitleCardFontSize = 120`, `ConsoleFontSize = 18`.
  - Radii (mm): panel 40, button 24, well 20, toggle and pill fully round.
  - Button states (`R/UI/UiButtonVisual.cs`, from ButtonStateModel): hover = a 4 mm Accent ring and the face lifts 2 mm; pressed = the face drops onto its base (offset 10 → 1 mm) and fires UiPress; disabled = Slate with SlateText, no base, not interactable.
  - Toggle: a 120 × 64 mm pill (on = Ok track, off = Slate). Segmented: a Well track with the selected segment in Accent with Ink text.
  - Rounded shapes come from one generated white 9-slice sprite (256 px, radius 128 px, border 128, PPU 100) with `Image.pixelsPerUnitMultiplier = 128 / radiusMm`.

### AUD — Audio
- **AUD-01 Instrument voices.** GM-09/GM-10. No voice uses AudioListener.pause.
- **AUD-02 Reverb.** One AudioReverbZone child of the XR Origin (minDistance 50, maxDistance 60), with reverbPreset from the active ScenarioDefinition (Synth Horizon Auditorium, Abyss Hangar, Crystal Cavern Cave, Selva Forest, Celestial Concerthall). Reverb toggle off → preset Off.
- **AUD-03 Ambience.** One 2D looping source per scenario at `ScenarioDefinition.AmbienceDb` (default −20), crossfaded 0.5 s on switch. Beds are unpitched; the generator spec is in Phase 4.
- **AUD-04 Volume categories.** Master, Instrument, Ambience, Clicks, steps 0–10, with defaults `AudioConfig.DefaultMasterStep = 8`, `DefaultInstrumentStep = 10`, `DefaultAmbienceStep = 6`, `DefaultClicksStep = 6`. Gain = AudioGain(Master) × AudioGain(category) × cue gain. No AudioMixer.
- **AUD-05 UI and click sounds.** PH_UiPress (20 ms sine at 2 kHz, −12 dB), PH_ClickAccent and PH_Click (8 ms band-passed noise ticks centered at 3 kHz and 2 kHz, −6 dB and −9 dB). All 2D; UI sources set ignoreListenerPause.
- **AUD-06 Audio settings.** System sample rate 48000; DSP buffer "Best latency"; Real Voices 48; Virtual Voices 64; spatializer plugin None. Log AudioSettings.GetDSPBufferSize and outputSampleRate at boot.
- **AUD-07 No PICO spatial audio in v1.** Unity's built-in 3D panning (Q6).

### TECH
- **TECH-01 Packages.** Only those in 5.1, and only through Packages/manifest.json. The PICO SDK is a local file: package.
- **TECH-02 Architecture.** Asmdefs, namespaces and folders as in 5.3. Logic lives in plain C#; MonoBehaviours are thin adapters.
- **TECH-03 Scene flow.** The Bootstrap scene (XR Origin with instrument, EventSystem, services, audio pools, ReactiveGlobals) loads exactly one scenario scene additively and sets it active (GM-25).
- **TECH-04 Service registry.** `ServiceRegistry` is the only global instance, reached through `GameServices.Registry`. Nothing uses runtime Find*.
- **TECH-05 Config.** Every gameplay number lives in the config classes above. GameBootstrap references them through serialized fields that the setup scripts wire.
- **TECH-06 Setup scripts.** Every setup script is idempotent and exposes `public static void Run()`, called from Tools/NeonMarimba/Setup/Phase N - <Name>.
  - With the Editor closed, Claude Code runs one with: `"<UNITY>" -batchmode -nographics -quit -projectPath . -executeMethod UayBalam.NeonMarimba.Editor.Setup.SetupPhaseN.Run -logFile -`
  - `Tools/NeonMarimba/Setup/Run All` runs every existing phase in order.
  - Scripts find objects by name under known roots, never duplicate them, and repair missing components and references. Every scenario's "Generated" root is rebuilt from its layout class on every run; generated meshes are saved under `Assets/_Project/Art/Placeholder/Meshes/`.
- **TECH-07 Build.** `UayBalam.NeonMarimba.Editor.BuildScript.BuildAndroid` produces Builds/NeonMarimba.apk. Environment variables: `NM_DEV_BUILD=1` → Development + ConnectWithProfiler; `NM_RELEASE=1` → a signed release build (Phase 9).
- **TECH-08 Persistence.** JSON at `Application.persistentDataPath/neonmarimba_save_v1.json`, written atomically (to .tmp, then replace). A corrupt file is backed up to `neonmarimba_save_v1.corrupt.json`, and defaults are used.
- **TECH-09 Pooling.** No Instantiate or Destroy after boot (the scenario scene load is the only exception). Pools: 32 voices, 12 trails, 32 glints, 12 halos, 2 ambience sources, 1 notice. The instrument mesh is rebuilt only on range change.
- **TECH-10 Shaders.** Hand-written HLSL URP shaders in `Assets/_Project/Shaders/` (Shader Graph files aren't hand-edited). Every shader:
  - is SRP Batcher compatible (all material properties inside `CBUFFER_START(UnityPerMaterial)`);
  - supports single-pass multiview/instanced stereo (UNITY_VERTEX_INPUT_INSTANCE_ID, UNITY_SETUP_INSTANCE_ID, UNITY_VERTEX_OUTPUT_STEREO, UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO);
  - is unlit (no scene lights);
  - uses `shader_feature_local` keywords only for the NM_NeonUnlit modes (_NM_WIRE, _NM_RIM, _NM_PULSE, _NM_HEIGHTFILL).
- **TECH-11 Platform services (Phase 9).** Entitlement check in release builds. Achievements: `PlatformConfig.AchWorldTour = "WORLD_TOUR"` (all 5 visited), `AchFirstSurge = "FIRST_SURGE"`, `AchLayerCake = "LAYER_CAKE"` (a 4-layer loop), `AchThousandNotes = "THOUSAND_NOTES"` (TotalNotes ≥ 1000).
- **TECH-12 Logging.** `UayBalam.NeonMarimba.Core.Log` wraps Debug.Log. Info calls carry `[Conditional("UNITY_EDITOR")]` and `[Conditional("DEVELOPMENT_BUILD")]`; warnings and errors always compile.

### PERF
- **PERF-01** 90 Hz (or the rate XR-12 selects) sustained on PICO Swan (fallback `PerformanceConfig.DisplayRefreshRateHz = 72`, logged as a deviation).
- **PERF-02** ≤ 120 draw calls and ≤ 300k visible triangles in the worst view (any scenario during a Surge with the Options panel open).
- **PERF-03** No realtime lights. All shaders are unlit; static scenery is marked BatchingStatic.
- **PERF-04** MSAA 4x, HDR off, post-processing off, render scale 1.0, SRP Batcher on, depth and opaque textures off, foveated rendering on, single-pass multiview, Vulkan.
- **PERF-05** 0 B GC allocation per frame while playing (looper included).
- **PERF-06** ≤ 6 s from launch to the first interactive panel; a scenario switch ≤ 1.5 s from fade-out start to fade-in end.
- **PERF-07** Transparency: ≤ 800 live particles in total, ≤ 40 transparent draw calls, no full-screen transparent quads except the fade.
- **PERF-08** Audio: a strike's Play() call happens in the same frame its detection runs. Audio DSP CPU ≤ 25% in the Profiler during a two-mallet roll with a 4-layer loop.

## 5. Technical foundation
### 5.1 Stack & versions
| Component | Version | Notes |
|---|---|---|
| Unity | 6.3 LTS (6000.3.x): record in Phase 0 | "Universal 3D" template; Android Build Support with OpenJDK, SDK and NDK |
| URP | bundled with the editor: record in Phase 0 | The Android quality level uses the template's Mobile URP asset |
| PICO Unity Integration SDK | 3.4.0, `com.unity.xr.picoxr`, local package | Latest on [GitHub releases](https://github.com/Pico-Developer/PICO-Unity-Integration-SDK/releases) as of Oct 2026; contains the Platform folder used in Phase 9 |
| XR Plug-in Management | resolved by the PICO SDK dependency: record in Phase 0 | |
| XR Interaction Toolkit | highest 3.x that resolves (3.6.1 latest known): record in Phase 0 | Starter Assets sample |
| XR Core Utils | resolved: record in Phase 0 | |
| Input System | template version: record in Phase 0 | |
| uGUI + TextMeshPro | `com.unity.ugui`: record in Phase 0 | TMP Essential Resources imported in Phase 1 |
| Test Framework | template version: record in Phase 0 | |
| XR Hands, Unity OpenXR Plugin, AR Foundation | not used | Controllers only; PICO provider chosen explicitly; VR only |

### 5.2 Project settings
PICO Project Validation is the source of truth. Where it disagrees with this list, it wins, and the difference is logged in docs/PROGRESS.md.
- Android: IL2CPP, ARM64 only, Vulkan only (automatic graphics API off), ASTC, Linear color space. Minimum API level as Project Validation sets it (record in Phase 0).
- Company "Uay Balam Studios", product "Neon Marimba", package id `com.uaybalam.marimba`, bundleVersion "0.1.0".
- XR Plug-in Management (Android): the PICO loader only, Initialize XR on Startup on.
- PICO: single-pass multiview, foveated rendering on, 90 Hz (XR-12).
- URP (Android asset): MSAA 4x, HDR off, render scale 1.0, SRP Batcher on, depth and opaque textures off, post-processing off. Main camera far clip 1000.
- Audio: AUD-06.
- Physics: no gameplay physics; Auto Sync Transforms off. Layers: "Instrument" (bars and frame; no colliders) and "PokeUI".

### 5.3 Architecture
Path shorthands used in Section 7: `R/` = `Assets/_Project/Scripts/Runtime/`, `E/` = `Assets/_Project/Scripts/Editor/`, `T/` = `Assets/_Project/Tests/EditMode/`, `S/` = `Assets/_Project/Shaders/`.
```
Assets/_Project/
  Art/Placeholder/          PH_ materials, textures; Meshes/ (generated mesh assets)
  Art/UI/                   PH_UI_* sprites, PH_LabelAtlas.png (generated)
  Audio/Placeholder/        Marimba/PH_Marimba_*.wav, Ambience/PH_Amb_*.wav, UI/PH_*.wav (generated)
  Config/                   ScriptableObject assets; Scenarios/<ScenarioId>.asset
  Input/                    NeonInput.inputactions
  Prefabs/UI/               panel prefabs (generated)
  Scenes/                   Bootstrap.unity, Scenario_SynthHorizon.unity, Scenario_Abyss.unity,
                            Scenario_CrystalCavern.unity, Scenario_Selva.unity, Scenario_Celestial.unity
  Shaders/                  NM_Common.hlsl, NM_Bars, NM_BarLabels, NM_NeonUnlit, NM_RippleSurface,
                            NM_NeonSky, NM_Glow, NM_Sun, NM_Nebula, NM_Fade (.shader)
  Scripts/Runtime/          NeonMarimba.Runtime.asmdef
    Core/ Config/ XR/ Instrument/ Audio/ Reactive/ Scenarios/{Common,MeshGen,SynthHorizon,Abyss,CrystalCavern,Selva,Celestial}/ Looper/ UI/ Persistence/ Platform/
  Scripts/Editor/           NeonMarimba.Editor.asmdef  (BuildScript.cs, Setup/, Audio/)
  Tests/EditMode/           NeonMarimba.Tests.EditMode.asmdef  (Fakes/)
LocalPackages/PICO-Unity-Integration-SDK-3.4.0/
Builds/  TestResults/  CLAUDE.md
docs/                       PRD.md, PROGRESS.md
```
- **Asmdefs:**
  - `NeonMarimba.Runtime`: rootNamespace UayBalam.NeonMarimba.
  - `NeonMarimba.Editor`: Editor platform only; references NeonMarimba.Runtime.
  - `NeonMarimba.Tests.EditMode`: Editor platform only; references NeonMarimba.Runtime, NeonMarimba.Editor, UnityEngine.TestRunner and UnityEditor.TestRunner; nunit.framework.dll as a precompiled reference; overrideReferences true; defineConstraints UNITY_INCLUDE_TESTS.
  - Assemblies are referenced by name, never by GUID.
- **Namespaces:** `UayBalam.NeonMarimba.<Folder>` (scenario subfolders: `UayBalam.NeonMarimba.Scenarios.Abyss` and so on). Editor code uses `UayBalam.NeonMarimba.Editor`, `.Editor.Setup` and `.Editor.Audio`. Tests use `UayBalam.NeonMarimba.Tests`.
- **Scenes:**
  - Bootstrap (build index 0): XR Origin with InstrumentAnchor, Instrument, MalletRigs and LooperConsole; EventSystem; GameBootstrap; services; VoicePool; AmbiencePlayer; AudioReverbZone; ReactiveGlobals; ScreenFade; panels (Phase 6).
  - Scenario scenes (build indices 1–5 in ScenarioId order): only environment, ScenarioRoot and reactors.
- **Patterns:**
  - Plain C# owns the state: NoteMath, InstrumentLayout, InstrumentPlacement, MalletModel, StrikeDetector, DeadStrokeDetector, VoiceAllocator, BarGlowState, PitchColorMap, ReactiveState, HarmonyAnalyzer, FlashLimiter, RippleBuffer, DensityMeter, SurgeMeter, IdleTracker, PaletteBlender, ScenarioSwitcher, the scenario layouts and mesh builders, LoopRecorder, LoopPlayer, Metronome, ScaleMath, SessionState, GameFlow, SettingsModel, ProgressService.
  - MonoBehaviours read input and transforms, call into the plain C# classes, subscribe to their C# events, and render.
  - Shared time and audio go through small interfaces (IDspClock, IScenarioLoader, ISaveStorage), so tests use fakes.
  - No runtime Find*, SendMessage, or singletons beyond GameServices.Registry. No LINQ or closures in per-frame code.

### 5.4 Input map
| Action | Controller binding | Hand gesture | XRI component | Haptics |
|---|---|---|---|---|
| Strike a bar | Swing either mallet down onto a bar | — | None (MalletRig + StrikeDetector, plain C#) | Strike (velocity-scaled) |
| Dead stroke | Rest the mallet head on a ringing bar for 0.1 s | — | DeadStrokeDetector | DeadStroke |
| Snap turn (instrument turns too) | Right thumbstick left/right | — | SnapTurnProvider (45°) | none |
| Slide instrument one octave | Left thumbstick flick left/right | — | PlayInputRouter → InstrumentAnchor | InstrumentSlide |
| Raise/lower instrument 1 cm | Left thumbstick flick up/down | — | PlayInputRouter → InstrumentAnchor | HeightNudge |
| Re-center instrument | Left thumbstick click | — | PlayInputRouter → InstrumentAnchor | InstrumentSlide |
| Next / previous world | Hold B / hold Y for 0.4 s | — | ScenarioQuickSwitch | QuickSwitch |
| Looper REC / overdub | A | — | LooperInputRouter | LooperToggle |
| Looper undo / clear | X tap / X hold 1.0 s | — | LooperInputRouter | LooperToggle |
| Calibrate height (calibration panel only) | Hold A for 1.0 s | — | CalibrationPanelView | Calibrated |
| Menu buttons (far) | Aim, then trigger | — | NearFarInteractor UI ray, TrackedDeviceGraphicRaycaster, XRUIInputModule | UiPress |
| Console buttons (near) | Poke with the mallet tip | — | XRPokeInteractor (attach at the mallet tip) + XRPokeFilter | UiPress |
| Pause / resume | Left Menu | — | PauseInputRouter | none |
| Recenter | Hold PICO Home (system) | — | RecenterService | none |
| Force Surge (dev builds) | Hold both grips for 1.0 s | — | DebugInputRouter | SurgeStart |

NeonInput.inputactions map "Play":
- Pause: `<XRController>{LeftHand}/menuButton`
- LeftStick: `<XRController>{LeftHand}/primary2DAxis` (Value, Vector2)
- RecenterInstrument: `<XRController>{LeftHand}/primary2DAxisClick`
- ScenarioPrev: `<XRController>{LeftHand}/secondaryButton`; ScenarioNext: `<XRController>{RightHand}/secondaryButton`
- LooperRec: `<XRController>{RightHand}/primaryButton`; LooperUndo: `<XRController>{LeftHand}/primaryButton`
- GripLeft / GripRight: `<XRController>{LeftHand}/gripPressed` / `<XRController>{RightHand}/gripPressed`

Confirm each path against the PICO controller layout in the installed package, and use the PICO layout path if a generic usage is missing. Remove the Starter rig's left-hand locomotion bindings so the left stick isn't bound twice.

### 5.5 Performance budget
| Metric | Budget | Measure with |
|---|---|---|
| Refresh rate | 90 Hz sustained (fallback 72) | PICO Metrics HUD |
| Frame time | ≤ 11.1 ms (target ≤ 9.5 ms) | Metrics HUD, Unity Profiler (dev build) |
| Draw calls | ≤ 120 (environment ≤ 70) | Frame Debugger, Profiler Rendering module |
| Visible triangles | ≤ 300k (environment ≤ 250k) | Profiler Rendering module |
| Lights | None (unlit) | Scene audit (Phase 8) |
| Transparency | ≤ 800 particles, ≤ 40 transparent draws | Profiler, Frame Debugger |
| GC | 0 B per frame while playing | Profiler GC Alloc, AllocationTests |
| Main thread | ≤ 6 ms | Profiler |
| Audio | DSP ≤ 25%; same-frame Play() | Profiler Audio module, LatencyProbe (Phase 8) |
| Textures | ASTC 6x6, ≤ 512 (label atlas ≤ 1024) | Import audit |
| Boot / switch | ≤ 6 s / ≤ 1.5 s | Stopwatch, FrameTimeLogger |

### 5.6 Persistence and platform services
- SaveData {int Version = 1; SettingsData Settings; ProgressData Progress}.
- SettingsData: Range, MalletHardness, MalletAngleDeg, PlayHeight (−1 = not set), Distance, NoteLabels, ScaleHighlight, ScaleRoot, ScaleType, Reactivity, ReverbEnabled, MasterStep, InstrumentStep, AmbienceStep, ClicksStep, HapticsEnabled, SeatedMode, DominantHand, BpmLast, SafetyNoticeSeen, CalibrationDone. First-run values come from the config defaults.
- ProgressData: TotalNotes, VisitedMask, SurgesTriggered, MaxLoopLayers, LastScenario.
- Saved on any settings change, on scenario switch, on pause, and every 60 s while playing if TotalNotes changed. Loops aren't saved.
- Platform services are Phase 9 only, behind IPlatformServices. The editor and development builds use NullPlatformServices.

## 6. Content inventory
| Item | Path | Created in | Placeholder plan |
|---|---|---|---|
| Bootstrap scene | Assets/_Project/Scenes/Bootstrap.unity | P0, P1 | — |
| Scenario scenes ×5 | Assets/_Project/Scenes/Scenario_<Id>.unity | P1 (SynthHorizon gray box), P3, P4, P5 | Generated from layouts (GM-20–GM-24) |
| Instrument meshes | Runtime-built by InstrumentView | P2 | Bars, resonators and frame from InstrumentMeshBuilder; NM_Bars |
| Mallets | Assets/_Project/Art/Placeholder/Meshes/PH_MalletShaft.asset, PH_MalletHead.asset | P2 | Generated cylinder and sphere |
| Marimba samples | Assets/_Project/Audio/Placeholder/Marimba/PH_Marimba_<36–96>_<S/M/H>.wav (183) | P2 | ModalMarimbaSynth (GM-10) |
| Sample bank | Assets/_Project/Config/MarimbaSampleBank.asset | P2 | Filled by the setup script |
| Ambience beds ×5 | Assets/_Project/Audio/Placeholder/Ambience/PH_Amb_<Id>.wav | P4 | AmbienceGenerator (Phase 4 spec) |
| UI and click sounds | Assets/_Project/Audio/Placeholder/UI/PH_{UiPress,Click,ClickAccent}.wav | P6, P7 | AUD-05 |
| Shaders | Assets/_Project/Shaders/* | P2, P3, P5, P6 | TECH-10 |
| Environment materials | Assets/_Project/Art/Placeholder/PH_<Scenario>_<Element>Mat.mat | P3–P5 | Created by setup scripts from NM shaders |
| UI panels | Assets/_Project/Prefabs/UI/{Safety, Calibration, ScenarioSelect, PauseMenu, Options, Notice, TitleCard, LooperConsole, EntitlementFailed}.prefab | P6, P7, P9 | UiFactory with UI-11 tokens |
| UI sprites | Assets/_Project/Art/UI/PH_{UI_Rounded, UI_Circle, Icon_Rec, Icon_Play, Icon_Stop, Icon_Undo}.png | P6 | UiSpriteGenerator |
| Label atlas | Assets/_Project/Art/UI/PH_LabelAtlas.png (1024 × 512, 8 × 4 cells) | P6 | LabelAtlasBaker renders TMP glyphs to texture |
| Config assets | Assets/_Project/Config/{ComfortConfig, PerformanceConfig, PlacementConfig, InstrumentConfig, StrikeConfig, AudioConfig, FeedbackConfig, ReactiveConfig, DebugConfig, ScenarioCatalog, LooperConfig, UIConfig, UITheme, PlatformConfig}.asset + Scenarios/*.asset | P1–P9 | Values from Section 4 |
| Input actions | Assets/_Project/Input/NeonInput.inputactions | P1 | — |
| ScreenFade | Child of the Main Camera | P1 | NM_Fade quad 0.3 m ahead |

Every placeholder mesh, material, texture and audio clip uses the PH_ prefix.

## 7. Phases

### Phase 0 — Project setup
**Goal:** An empty Bootstrap scene with a head-tracked camera and a cube builds, installs and runs on PICO Swan (in the PICO Emulator until hardware is available). Packages, folders, asmdefs, the BuildScript and the docs exist, and Project Validation is clean.
**Depends on:** —
**Implements:** TECH-01, TECH-02, TECH-06, TECH-07, PERF-04 (URP part), AUD-06
**Claude Code tasks:**
1. Verify the prerequisites:
   - `ProjectSettings/ProjectVersion.txt` starts with 6000.3.
   - `LocalPackages/PICO-Unity-Integration-SDK-3.4.0/package.json` has name `com.unity.xr.picoxr`.
   - The editor binary exists (macOS: `/Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/MacOS/Unity`; Windows: `C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe`).
   - `adb` is on PATH.

   If anything is missing, stop and report.
2. Edit `Packages/manifest.json`: add `"com.unity.xr.picoxr": "file:../LocalPackages/PICO-Unity-Integration-SDK-3.4.0"` and `"com.unity.xr.interaction.toolkit": "3.6.1"` (if 3.6.1 doesn't resolve, use the highest 3.x that does, and record it). Keep the template's inputsystem, ugui, test-framework and URP entries. Add nothing else.
3. Create the folder tree from 5.3 (`.gitkeep` in empty folders) and the 3 asmdefs. Read the PICO runtime asmdef name from the package source and add it to NeonMarimba.Runtime's references, with Unity.InputSystem, Unity.XR.Interaction.Toolkit, Unity.XR.CoreUtils, Unity.XR.Management, Unity.TextMeshPro, UnityEngine.UI and Unity.RenderPipelines.Universal.Runtime. Don't create .meta files.
4. Create `E/Setup/SetupUtils.cs`, a static class of idempotent helpers: EnsureFolder, OpenOrCreateScene, EnsureRootObject, EnsureChild, EnsureComponent<T>, EnsureAsset<T>(path), EnsureLayer(name), SetBuildScenes(paths[]), FindSingleAsset<T>(filter), ClearChildren(root), SaveMeshAsset(Mesh, path), EnsureMaterial(path, shaderName).
5. Create `E/Setup/SetupRunner.cs` (menu `Tools/NeonMarimba/Setup/Run All`; invokes each `SetupPhaseN.Run` that exists, in order) and `E/Setup/SetupPhase0.cs` (menu `Tools/NeonMarimba/Setup/Phase 0 - Project Setup`). SetupPhase0:
   - Applies the 5.2 PlayerSettings, ASTC as the Android subtarget, and the AUD-06 audio settings (through AudioSettings.GetConfiguration/Reset or the AudioManager SerializedObject; record which works).
   - Enables the PICO loader for Android through XRPackageMetadataStore.AssignLoader. Find the loader type with TypeCache.GetTypesDerivedFrom<XRLoader>() filtered to the PICO package assembly; don't hard-code its name. If it isn't found, log an error and continue.
   - Applies the 5.2 URP settings to the Android quality level's URP asset.
   - Creates `Assets/_Project/Scenes/Bootstrap.unity` with a Main Camera (TrackedPoseDriver (Input System) bound to `<XRHMD>/centerEyePosition` and `<XRHMD>/centerEyeRotation`) and `PH_Cube` (0.3 m) at (0, 1.5, 2) with a URP Unlit material.
   - Sets Build Settings to [Bootstrap].
6. Create `E/BuildScript.cs`, the static class `UayBalam.NeonMarimba.Editor.BuildScript.BuildAndroid()`: switch to Android if needed; build the enabled scenes (fail if the list is empty) to `Builds/NeonMarimba.apk`; apply NM_DEV_BUILD (TECH-07); log the BuildReport summary; in batchmode, `EditorApplication.Exit(1)` on failure.
7. Create `R/Core/AssemblyMarker.cs` (empty) and `T/SmokeTests.cs`.
8. Create CLAUDE.md (Appendix A, with the recorded versions and editor path), docs/PRD.md, docs/PROGRESS.md (phases 0–9 "not started", Phase 0 "in progress") and `.gitignore` (Unity standard, plus `/Builds/` and `/TestResults/`; LocalPackages is committed).
9. With the Editor closed, run SetupPhase0.Run in batchmode, then the compile check and EditMode tests. **CHECKPOINT:** print Human editor steps 1–4 and wait for the human to confirm.
10. After confirmation: build the APK, install it with adb, update docs/PROGRESS.md (including the Project Validation changes the human reports), and print the device checklist.

**Files:** Create: the 3 asmdefs, `R/Core/AssemblyMarker.cs`, `E/Setup/{SetupUtils,SetupRunner,SetupPhase0}.cs`, `E/BuildScript.cs`, `T/SmokeTests.cs`, `CLAUDE.md`, `docs/PRD.md`, `docs/PROGRESS.md`, `.gitignore` / Modify: `Packages/manifest.json`
**EditMode tests:** `SmokeTests.RuntimeAssembly_Loads` → typeof(AssemblyMarker) isn't null.
**Human editor steps:**
- Before Claude Code starts: (a) create the project with Unity 6.3 LTS, template "Universal 3D", at the repo root, with Android Build Support; (b) download PICO Unity Integration SDK 3.4.0 and extract it to `LocalPackages/PICO-Unity-Integration-SDK-3.4.0/`; (c) enable developer mode on the headset, connect it over USB, and confirm `adb devices` lists it; (d) close the Editor.
- At the checkpoint: 1. Open the project and accept any PICO SDK import prompts. 2. Project Settings > XR Plug-in Management > Android: confirm PICO is checked. 3. Open PICO Project Validation and Fix All until it's clean; tell Claude Code every setting it changed. 4. Close the Editor.

**Device acceptance (PICO Swan; PICO Emulator until hardware is available):**
- [ ] Neon Marimba appears in Library > Unknown Sources and launches straight into VR.
- [ ] PH_Cube is visible in correct stereo, with 6DoF tracking.
- [ ] `adb logcat -s Unity` shows no exceptions during launch.

**Perf gate:** none.
**Out of scope:** XR Origin, input, instrument, scenarios, UI.

### Phase 1 — XR foundation & gray-box stage
**Goal:** The player stands on a gray deck in the Synth Horizon gray box with a placeholder instrument frame at hip height in front of them. Snap turn turns the world while the frame stays in front; the left stick slides, raises and lowers the frame; the stick click and system recenter put it back in front. The game pauses on HMD removal, focus loss or Menu.
**Depends on:** Phase 0
**Implements:** GM-03 (with a placeholder width), XR-01–XR-05, XR-06 (camera rules), XR-08–XR-10, XR-12, TECH-03, TECH-04, TECH-05, TECH-12
**Claude Code tasks:**
1. Verify that `Assets/Samples/XR Interaction Toolkit/*/Starter Assets/` and the TMP Essential Resources exist (stop if not). Read the source of: the Starter "XR Origin (XR Rig)" prefab hierarchy, ControllerInputActionManager, XROrigin, SnapTurnProvider, TeleportationProvider, ContinuousMoveProvider, ContinuousTurnProvider, the grab-move providers, NearFarInteractor, XRPokeInteractor, XRPokeFilter, HapticImpulsePlayer, and the PICO SDK's PXR_Manager. Record the confirmed type, field and method names in docs/PROGRESS.md. If the Starter Assets assembly has an asmdef, add it by name to NeonMarimba.Runtime.
2. Create the config classes in `R/Config/`: ComfortConfig (+ the enum Handedness), PerformanceConfig, PlacementConfig (GM-03 fields plus `PlaceholderWidth = 1.73`, used until Phase 2) and DebugConfig, with the Section 4 defaults.
3. Create the core in `R/Core/`: ServiceRegistry (Register<T>, Get<T>, TryGet<T>, Unregister<T>; throws on duplicates), GameServices, Log (TECH-12), and GameBootstrap (builds the registry, registers configs and SessionState, requests the refresh rate (XR-12), logs the audio configuration (AUD-06), and loads Scenario_SynthHorizon additively and sets it active).
4. Create `R/XR/SessionState.cs` (plain C#, XR-09) and `R/XR/SessionMonitor.cs`: Application.focusChanged and OnApplicationPause; HMD presence through the XR InputDevice for the HMD with CommonUsages.userPresence, logging whether the device reports it. If it doesn't, search the PICO SDK source for an HMD-removal or proximity event and use that; if there's none, report it in PROGRESS.md.
5. Create `R/Instrument/InstrumentPlacement.cs` (plain C#: AnchorPose(cameraPosCO, cameraYaw, distance, playHeight); DefaultHeight(eyeHeight); ClampSlide(offset, totalWidth); SlideStep(dir, totalWidth, octaveWidth)), `R/Instrument/StickFlick.cs` (plain C#) and `R/Instrument/InstrumentAnchor.cs` (MonoBehaviour on Camera Offset/InstrumentAnchor: PlaceInFront(), NudgeHeight(sign), Slide(sign) with the ease, Moved event, first-run height once tracking is stable).
6. Create `R/XR/RecenterService.cs` (subscribes to trackingOriginUpdated on every active XRInputSubsystem; calls InstrumentAnchor.PlaceInFront() and recomputes the seated offset), `R/XR/ScreenFade.cs`, `R/XR/SeatedHeightMath.cs` (plain C#) and `R/XR/ComfortApplier.cs` (applies SnapTurnDegrees; disables teleport, continuous move, continuous turn and grab move; disables near-far near casting; applies the seated offset).
7. Create `Assets/_Project/Input/NeonInput.inputactions` (5.4), `R/XR/PauseInputRouter.cs` (Pause toggles UserMenu and resumes through SessionState.Resume()) and `R/XR/PlayInputRouter.cs` (LeftStick → StickFlick → InstrumentAnchor; RecenterInstrument → PlaceInFront). Use InputActionReference fields; don't generate a C# class.
8. Create `R/XR/PausePlaceholderView.cs`: TMP "PAUSED — press Menu to resume" 1.5 m ahead, yaw-only, while paused (Phase 6 replaces it).
9. Create `R/Scenarios/Common/ScenarioRoot.cs` (a registry registration stub; extended in Phase 3).
10. Create `E/Setup/SetupPhase1.cs` (`Tools/NeonMarimba/Setup/Phase 1 - XR Foundation`):
    - Layers Instrument and PokeUI; config assets.
    - Bootstrap: remove the Phase 0 camera and cube. Instantiate the Starter XR Origin prefab (FindSingleAsset) with a Floor origin. Add PXR_Manager to its root. Add `Camera Offset/InstrumentAnchor/Instrument` with `PH_InstrumentFrame` (a PlaceholderWidth × 0.02 × 0.45 box outline at y = 0, z 0 → 0.45, plus 4 legs to y = −PlayHeight, rebuilt by InstrumentAnchor on height change). Add GameBootstrap, SessionMonitor, RecenterService, ComfortApplier, PauseInputRouter, PlayInputRouter, ScreenFade (a PH_Fade material using URP Unlit transparent until NM_Fade exists), and PausePlaceholderView. Add an EventSystem with only XRUIInputModule.
    - `Scenario_SynthHorizon.unity`: under `Generated/`, PH_Deck (a cylinder r 2.0 × 0.02, URP Unlit #20202A), PH_Ground (a 100 × 100 plane, #0A0A10), and 12 PH_Marker cubes (1 m) at radius 20 in circle-of-fifths order (GM-19) with TMP note names; a ScenarioRoot. Camera background black.
    - Build scenes: [Bootstrap, Scenario_SynthHorizon].
11. Run SetupPhase1.Run in batchmode, then compile, test and build.

**Files:** Create: `R/Config/{ComfortConfig,PerformanceConfig,PlacementConfig,DebugConfig}.cs`, `R/Core/{ServiceRegistry,GameServices,Log,GameBootstrap}.cs`, `R/XR/{SessionState,SessionMonitor,RecenterService,ScreenFade,SeatedHeightMath,ComfortApplier,PauseInputRouter,PlayInputRouter,PausePlaceholderView}.cs`, `R/Instrument/{InstrumentPlacement,StickFlick,InstrumentAnchor}.cs`, `R/Scenarios/Common/ScenarioRoot.cs`, `Assets/_Project/Input/NeonInput.inputactions`, `E/Setup/SetupPhase1.cs`, `T/{ServiceRegistryTests,SessionStateTests,InstrumentPlacementTests,StickFlickTests,SeatedHeightMathTests}.cs` / Modify: `NeonMarimba.Runtime.asmdef`, `E/Setup/SetupRunner.cs`
**EditMode tests:**
- `ServiceRegistryTests.Register_Get_ReturnsSame`, `Register_Duplicate_Throws`, `TryGet_Missing_False`.
- `SessionStateTests.HmdRemoved_ThenCleared_StillPausedUntilResume`, `Resume_WhileFocusLost_ReturnsFalse`, `MenuToggle_PausesAndResumes`, `Changed_RaisedOncePerTransition`.
- `InstrumentPlacementTests.Anchor_0_30AheadOfCameraFloorPoint_FacingCameraYaw`, `DefaultHeight_Eye1_60_Is0_928`, `DefaultHeight_ClampedToMinMax`, `Slide_Standard_FirstFlick0_392_SecondClampedTo0_464` (TotalWidth 1.727), `Slide_Compact_ClampedTo0_212` (TotalWidth 1.224), `Slide_Concert_ClampedTo0_604` (TotalWidth 2.008).
- `StickFlickTests.CrossThreshold_FiresOnce`, `NoRefireUntilRearm`, `DiagonalUsesDominantAxis`.
- `SeatedHeightMathTests.Standing_Zero`, `Seated110_Offset45cm`, `EyeAboveTarget_Zero`.

**Human editor steps:**
- Before Claude Code starts: Package Manager > XR Interaction Toolkit > Samples > import "Starter Assets". Window > TextMeshPro > Import TMP Essential Resources. Close the Editor.
- After: open both scenes and check the hierarchy (InstrumentAnchor under Camera Offset). Run PICO Project Validation.

**Device acceptance (PICO Swan; PICO Emulator until hardware is available):**
- [ ] Launch puts you on the deck facing the C marker, with the frame about 30 cm ahead at roughly hip height.
- [ ] Each right-stick flick turns exactly 45°; the markers move and the frame stays in front.
- [ ] No teleport arc appears, and the left stick doesn't move you.
- [ ] Left flick up/down moves the frame 1 cm per flick; left/right slides it smoothly by about 39 cm, stopping at the clamp.
- [ ] Walk 50 cm sideways and click the left stick → the frame jumps back in front of you.
- [ ] Hold the PICO button to recenter while facing sideways → the frame reappears in front.
- [ ] Removing the headset for 3 s and putting it back → PAUSED shows and stays until Menu is pressed. The system menu also pauses.
- [ ] Temporarily set SeatedModeDefault = true and rebuild: the seated view is at about 1.55 m. Revert afterwards.
- [ ] The log shows the refresh rate = 90 and the audio DSP buffer size.

**Perf gate:** 90 Hz steady (Metrics HUD).
**Out of scope:** Bars, mallets, sound, reactions, menus, persistence.

### Phase 2 — Core mechanic: a playable marimba
**Goal:** The player plays a full Standard marimba with two mallets: every downward strike sounds the right pitch at the right loudness from the bar's position, the bar glows in its pitch color, the controller buzzes, rolls and two-mallet patterns work, resting a mallet damps a note, and sliding the instrument doesn't trigger notes.
**Depends on:** Phase 1
**Implements:** GM-01, GM-02, GM-04–GM-12, XR-11 (Strike, DeadStroke, InstrumentSlide, HeightNudge), XR-13 (poke attach), AUD-01, AUD-04 (defaults only), TECH-09 (voices), TECH-10 (NM_Bars)
**Claude Code tasks:**
1. Re-read HapticImpulsePlayer, XRPokeInteractor (its attach transform), the Starter rig's controller GameObjects, and how the Input System reports controller isTracked. Record them in docs/PROGRESS.md.
2. Create `R/Instrument/NoteMath.cs`, `R/Instrument/RangePreset.cs`, `R/Instrument/BarSpec.cs`, `R/Config/InstrumentConfig.cs` (GM-01, GM-02, GM-11 fields) and `R/Config/StrikeConfig.cs` (GM-04–GM-09 fields + the enum MalletHardness), and `R/Instrument/InstrumentLayout.cs` (GM-02, including per-row x-sorted arrays).
3. Create `R/Instrument/InstrumentMeshBuilder.cs` (plain C#: bars, resonators and frame as MeshData {vertices, normals, uv0 (edge distance), uv2 (bar index, 0), triangles} into reusable lists) and `R/Instrument/InstrumentView.cs` (builds 2 Meshes (bars; resonators + frame) on Start and on RangeChanged; replaces PH_InstrumentFrame; exposes the layout to the anchor for slide clamping).
4. Create `R/Instrument/MalletModel.cs`, `R/Instrument/StrikeDetector.cs`, `R/Instrument/DeadStrokeDetector.cs`, `R/Instrument/StrikeEvent.cs` (struct), `R/Instrument/StrikeBus.cs` and `R/Instrument/MalletVisualSolver.cs` (plain C#).
5. Create `R/Instrument/MalletRig.cs` (one per controller: head and tip world poses from MalletModel; hides when untracked; moves the XRPokeInteractor attach transform to the tip; drives the visual mallet with MalletVisualSolver) and `R/Instrument/InstrumentController.cs` (LateUpdate: skip while paused; convert heads to instrument space; StrikeDetector and DeadStrokeDetector; publish on StrikeBus; resample on InstrumentAnchor.Moved and on resume).
6. Create `R/Config/AudioConfig.cs` (GM-09 and AUD-04 fields), `R/Audio/MarimbaSampleBank.cs` (SO: AudioClip[183] indexed (midi − 36) × 3 + layer; Get(midi, layer)), `R/Audio/AudioGain.cs` (plain C#), `R/Audio/VoiceAllocator.cs` (plain C#: allocation and stealing per GM-09 over voice records {midi, startTime, gain, state}) and `R/Audio/VoicePool.cs` (32 AudioSources created in Awake under Bootstrap/Audio/Voices; Play, Damp, StopAll; per-frame ramps; subscribes to StrikeBus).
7. Create `E/Audio/WavWriter.cs` (PCM16 mono RIFF), `E/Audio/ModalMarimbaSynth.cs` (GM-10, writes into a preallocated float[]) and `E/Audio/MarimbaSampleGenerator.cs` (menu `Tools/NeonMarimba/Setup/Phase 2 - Generate Marimba Samples`; writes the 183 WAVs and applies the GM-10 import settings through AudioImporter).
8. Create `R/Config/FeedbackConfig.cs`, `R/XR/HapticPattern.cs` (plain C#) and `R/XR/HapticsService.cs` (HapticImpulsePlayer per controller, as confirmed in task 1; if it's absent, use the confirmed XRI haptic API and log that). It subscribes to StrikeBus (Strike, DeadStroke) and InstrumentAnchor (slide, nudge).
9. Create `R/Reactive/PitchColorMap.cs` (GM-12), `R/Instrument/BarGlowState.cs`, `R/Reactive/ShaderIds.cs`, `R/Instrument/InstrumentGlobals.cs` (pushes _NM_BarGlow, _NM_BarColor, _NM_BarHighlight (all 1), _NM_Mallet and the mallet colors; sets the arrays at length 64 in Awake), `S/NM_Common.hlsl` (the bar and mallet globals for now) and `S/NM_Bars.shader` (GM-11). A mallet head material uses NM_Bars' mallet mode (a `_Mode` float: 0 = bar, 1 = resonator, 2 = mallet head, 3 = mallet shaft).
10. Create `E/Setup/SetupPhase2.cs` (`Tools/NeonMarimba/Setup/Phase 2 - Playable Marimba`): InstrumentConfig, StrikeConfig, AudioConfig, FeedbackConfig and MarimbaSampleBank assets (bank filled from the generated clips; fail loudly if any are missing); InstrumentView, InstrumentController and InstrumentGlobals on the Instrument; a MalletRig on each controller with the PH_ mallet meshes and materials; VoicePool and HapticsService under Bootstrap; remove PH_InstrumentFrame; wire everything.
11. Run the sample generator, then SetupPhase2, compile, test and build.

**Files:** Create: `R/Instrument/{NoteMath,RangePreset,BarSpec,InstrumentLayout,InstrumentMeshBuilder,InstrumentView,MalletModel,StrikeDetector,DeadStrokeDetector,StrikeEvent,StrikeBus,MalletVisualSolver,MalletRig,InstrumentController,BarGlowState,InstrumentGlobals}.cs`, `R/Config/{InstrumentConfig,StrikeConfig,AudioConfig,FeedbackConfig}.cs`, `R/Audio/{MarimbaSampleBank,AudioGain,VoiceAllocator,VoicePool}.cs`, `R/XR/{HapticPattern,HapticsService}.cs`, `R/Reactive/{PitchColorMap,ShaderIds}.cs`, `S/NM_Common.hlsl`, `S/NM_Bars.shader`, `E/Audio/{WavWriter,ModalMarimbaSynth,MarimbaSampleGenerator}.cs`, `E/Setup/SetupPhase2.cs`, tests below / Modify: `R/Instrument/InstrumentAnchor.cs`, `R/Core/GameBootstrap.cs`, `E/Setup/SetupRunner.cs`
**EditMode tests:**
- `NoteMathTests.A4_440`, `C4_261_63` (±0.01), `FifthsIndex_G1_D2_F11`, `IsAccidental_Set`, `T60_C2_3s_C7_0_55s`.
- `InstrumentLayoutTests.Standard_52Bars_31Naturals_TotalWidth1_727` (±0.001), `Compact_37Bars_22Naturals_TotalWidth1_224`, `Concert_61Bars_36Naturals_TotalWidth2_008`, `OctaveWidth_0_392`, `NaturalsCentered_SymmetricX`, `Accidental_XBetweenNeighbors`, `Accidental_Overlap0_04`, `Accidental_Raised0_022`, `NoAccidentalBetween_E_F_And_B_C`, `LengthAndWidth_TaperLowToHigh`.
- `InstrumentMeshBuilderTests.Uv2BarIndex_MatchesBar`, `TriangleCount_Standard_Below6000`, `Resonators_AboveFloorClearance`.
- `MalletModelTests.Angle0_HeadOnForwardAxis_0_36`, `Angle20_HeadPitchedDown`, `Tip_IsHeadPlusRadius`.
- `StrikeDetectorTests` (Standard layout):
  - `Downward_OverC4Center_StrikesC4`.
  - `Upward_Crossing_NoStrike`.
  - `BelowMinSpeed_NoStrike`.
  - `FastSweep_11cmInOneFrame_Detected` (from +0.08 to −0.03).
  - `OverlapRegion_HitsAccidental`.
  - `GapCenterBetweenNaturals_NoStrike`.
  - `BeyondBackEdge_NoStrike`.
  - `Disarmed_UntilRiseAboveRearm`.
  - `Restrike_Within25ms_Ignored`.
  - `TwoMallets_SameBar_Alternating12PerSecond_AllDetected`.
  - `LateralMoveBelowPlane_IntoNeighbor_NoStrike`.
  - `Resample_AfterSlide_NoFalseStrike`.
  - `GlitchStep_Over0_5_NoStrike`.
  - `NoAllocations_1000Frames`.
- `VelocityTests.MinSpeed_0_02`, `MaxSpeed_1`, `Midpoint_CurveExponent0_8`.
- `DeadStrokeDetectorTests.RestOnBar0_1s_DampsOnce`, `Moving_NoDamp`, `LeaveBand_Rearms`.
- `VoiceAllocatorTests.FreeVoiceFirst`, `ThirdSameNote_StealsOldestOfNote`, `PoolFull_StealsLowestEstimatedLevel`, `Damp_OnlyThatMidi`.
- `LayerSelectionTests.SoftBias_Velocity0_4_Soft`, `HardBias_Velocity0_5_Hard`.
- `AudioGainTests.Step0_Silent`, `Step10_One`, `Step5_0_25`, `Velocity1_0dB`, `Velocity0_Minus24dB` (±0.1).
- `ModalMarimbaSynthTests.Fundamental_A4_PeakAt440` (Goertzel energy at 440 > 20× that at 466), `Partial2_At4x`, `T60_WithinFifteenPercent` (RMS envelope), `PeakNormalized_Minus1dBFS`, `EndsWithFade_LastSampleZero`.
- `WavWriterTests.Header_RiffWaveFmtData_48k`, `DataLength_SamplesTimes2`.
- `PitchColorMapTests.C_Hue0_G_Hue30_F_Hue330`, `HueLerp_ShortestArc`.
- `BarGlowStateTests.Strike_SetsGlow`, `Decay_Tau0_4`, `Damped_FastDecay`.
- `MalletVisualSolverTests.HeadBelowPlane_ClampedToPlane`, `BeyondMaxDegrees_Unclamped`.

**Human editor steps:** Listen to a few PH_Marimba clips in the Inspector (36_S, 60_M, 96_H). Open Bootstrap and check the mallets on both controllers. Run Project Validation.
**Device acceptance (PICO Swan; PICO Emulator until hardware is available):**
- [ ] A 52-bar marimba with resonators sits at hip height; low notes are on the left, and accidentals are raised in the back row.
- [ ] Striking each bar plays its pitch (check C4 against a tuner app on a phone: ±5 cents) from its side of the instrument.
- [ ] Soft taps are quiet and mellow; hard strikes are loud and bright; resting a mallet on a bar makes no sound.
- [ ] Fast single-mallet strokes never miss, and never double-trigger on a single hit.
- [ ] A two-mallet roll on one bar sounds continuous; alternating thirds work.
- [ ] Accidentals can be hit at their front edge without triggering the natural below.
- [ ] Swinging up from under the instrument makes no sound.
- [ ] Resting a mallet on a ringing low bar damps it within about 0.2 s.
- [ ] Each strike buzzes the striking controller in proportion to how hard it was.
- [ ] Struck bars glow in their pitch color and fade; resonators glow faintly.
- [ ] Sliding the instrument and nudging its height never trigger notes.
- [ ] Snap turning mid-roll keeps the notes going without phantom hits.
- [ ] Sound feels simultaneous with the visual hit (note any perceived lag in PROGRESS.md).

**Perf gate:** 90 Hz during a sustained two-mallet roll across the range. A dev-build Profiler shows 0 B GC in InstrumentController, VoicePool and InstrumentGlobals. Audio DSP ≤ 25%.
**Out of scope:** World reactions, scenario content, menus, looper, labels, highlighting.

### Phase 3 — Reactive engine & Synth Horizon
**Goal:** Playing transforms Synth Horizon: mountains in a circle-of-fifths ring flare with their notes, ripples run across the grid from under each struck bar, the sun pulses with the bass, shooting stars streak on high notes, the palette follows the key and mood of the chords played, sustained playing triggers a laser Surge, and silence settles the world into Idle. Large-area light changes are provably flash-limited.
**Depends on:** Phase 2
**Implements:** GM-13–GM-18, GM-19 (framework), GM-20, XR-06 (vection), XR-07 (Standard level), TECH-10
**Claude Code tasks:**
1. Create `R/Config/ReactiveConfig.cs` (GM-13–GM-17 fields, + the enum ReactivityLevel and the XR-07 table as a serializable array), and the plain C# classes `R/Reactive/{ReactiveState,HarmonyAnalyzer,FlashLimiter,RippleBuffer,DensityMeter,SurgeMeter,IdleTracker,PaletteBlender}.cs`.
2. Create `R/Reactive/ReactiveGlobals.cs` (GM-18; subscribes to StrikeBus; ticks ReactiveState with unscaled dt, frozen while paused; pushes every global) and `R/Reactive/DebugInputRouter.cs` (dev builds: both grips held 1.0 s → SurgeMeter.Force()).
3. Create `R/Reactive/ReactiveDebugPanel.cs` (dev builds only, visible by default until Phase 6 adds the toggle): a world-space TMP panel 1.6 m ahead and 40° left showing 16 lane bars, the detected chord, confidence, mood, intensity, surge meter and FPS. It updates at 10 Hz using a cached StringBuilder.
4. Extend `S/NM_Common.hlsl` with every GM-18 global and helpers (NM_LaneEnergy(lane), NM_RippleIntensity(worldPos, use3D), NM_Hash, NM_SafeBoost(channel)). Create `S/NM_NeonUnlit.shader` (properties _BaseColor, _EmissionSource {0 lane, 1 key, 2 fixed}, _EmissionColor, _EmissionBase, _EmissionGain, _UseSafeRegister, _SafeChannel, _IdleBreath, _SurgeGain, _VertexPulse; keywords _NM_WIRE (UV3 barycentric edges), _NM_RIM, _NM_PULSE, _NM_HEIGHTFILL), `S/NM_RippleSurface.shader` (_Mode {0 Grid, 1 Sand, 2 Veins, 3 Plain}, _CellSize, _LineWidth, _FadeStart, _FadeEnd, _Use3DDistance), `S/NM_NeonSky.shader` (gradient + hashed stars by _StarDensity, + safe Global boost), `S/NM_Glow.shader` (additive, vertex color × _Tint, optional lane brightness, billboard option) and `S/NM_Sun.shader` (GM-20). Every shader follows TECH-10.
5. Create `R/Scenarios/Common/{ScenarioId,ScenarioDefinition,ScenarioCatalog}.cs`, and extend ScenarioRoot (registers its reactors; applies its ScenarioDefinition to PaletteBlender on enable; in Phase 3, Bootstrap applies SynthHorizon directly).
6. Create the mesh builders in `R/Scenarios/MeshGen/` (plain C#): `MeshData`, `DiscBuilder`, `PlaneGridBuilder`, `ConeBuilder` (rings, noise, seed), `BarycentricBaker` (unshares vertices and writes UV3), `CylinderBandBuilder`, `QuadBuilder`, `IcosphereBuilder` (subdivision, inverted option), `LaneStamp` (writes UV2 lane and height01).
7. Create the generic reactors in `R/Scenarios/Common/`: `OneShotPool<T>` (preallocated), `TrailSpawner` (shooting stars from a TrailRenderer pool, with a rate limit), `SurgeSetPiece` (base: reads the Surge envelope and drives the child renderers' enable state), `IdleScaleBreath`, `SinusoidSweep` (rotation sweep ±deg at Hz).
8. Create `R/Scenarios/SynthHorizon/SynthHorizonLayout.cs` (plain C#: the GM-20 positions, sizes and seeds) and `R/Scenarios/SynthHorizon/SynthHorizonShootingStars.cs` (high-note → TrailSpawner mapping per GM-20).
9. Create `E/Setup/SetupPhase3.cs` (`Tools/NeonMarimba/Setup/Phase 3 - Reactive & Synth Horizon`): ReactiveConfig, ScenarioCatalog and `Scenarios/SynthHorizon.asset` (GM-20 palette; the other 4 definitions exist with their GM-21–GM-24 palettes but no scenes yet); build Scenario_SynthHorizon's `Generated/` root from SynthHorizonLayout (removing the Phase 1 gray box): ground, deck, sky sphere, sun, 12 mountains, horizon band, trail pool, 8 laser quads with SinusoidSweep and SurgeSetPiece, idle breath; materials `PH_SynthHorizon_<Element>Mat`; mark static geometry BatchingStatic; add ReactiveGlobals, DebugInputRouter and ReactiveDebugPanel to Bootstrap; wire everything.
10. Run it in batchmode, then compile, test and build.

**Files:** Create: `R/Config/ReactiveConfig.cs`, `R/Reactive/{ReactiveState,HarmonyAnalyzer,FlashLimiter,RippleBuffer,DensityMeter,SurgeMeter,IdleTracker,PaletteBlender,ReactiveGlobals,DebugInputRouter,ReactiveDebugPanel}.cs`, `S/{NM_NeonUnlit,NM_RippleSurface,NM_NeonSky,NM_Glow,NM_Sun}.shader`, `R/Scenarios/Common/{ScenarioId,ScenarioDefinition,ScenarioCatalog,OneShotPool,TrailSpawner,SurgeSetPiece,IdleScaleBreath,SinusoidSweep}.cs`, `R/Scenarios/MeshGen/*.cs`, `R/Scenarios/SynthHorizon/{SynthHorizonLayout,SynthHorizonShootingStars}.cs`, `E/Setup/SetupPhase3.cs`, tests / Modify: `S/NM_Common.hlsl`, `R/Scenarios/Common/ScenarioRoot.cs`, `R/Core/GameBootstrap.cs`, `E/Setup/SetupRunner.cs`
**EditMode tests:**
- `ReactiveStateTests.Strike_FeedsPitchRegisterGlobalLanes`, `Lanes_ClampAt1_5`, `PitchLane_DecaysTau0_6`, `LoopStrike_Scaled0_6`, `Paused_Frozen`, `Register_C4IsMid_B3IsLow_C5IsHigh`.
- `HarmonyAnalyzerTests.CEG_CMajor_Confidence1`, `ACE_AMinor`, `SingleNote_BelowThreshold`, `Decay_ForgetsOldChordAfter5s`, `Tie_PrefersMajor`.
- `KeyColorTests.ConfidentChord_UsesRootHue`, `NoChord_UsesLastNoteHue`, `HueSmoothing_TakesShortestArc` (350° → 10° passes through 0°).
- `MoodTests.MajorChords_RiseToward1`, `Idle_DriftsTo0_5`.
- `FlashLimiterTests.Train5Hz_PeakToTrough_Le0_10_AllLevels`, `Train10Hz_PeakToTrough_Le0_10_AllLevels`, `SingleStrike_OneLocalMax`, `RiseRate_Limited`.
- `RippleBufferTests.NinthOverwritesOldest`, `OriginProjectedToFloor`, `LoopStrength_Scaled`.
- `DensityMeterTests.EightPerSecond_Intensity1`, `WindowDropsOldStrikes`.
- `SurgeMeterTests.Sustained8PerSecV0_7_TriggersWithin8s`, `Casual2PerSecV0_5_NeverTriggers`, `Cooldown30s_Blocks`, `Envelope_1_5_5_1_5`, `LoopStrikes_DoNotFeed`, `Force_Triggers`.
- `IdleTrackerTests.After8s_RisesOver3s`, `Strike_FallsOver0_3s`.
- `PaletteBlenderTests.Mood0_MinorColors_KeyInfluence0`, `LineGetsFullKeyInfluence`.
- `SynthHorizonLayoutTests.TwelvePeaks_AtFifthsAzimuths_Radius140`, `NothingWithin2_5mExceptDeck`.
- `MeshGenTests.ConeTriangleCount`, `Icosphere_Subdiv3_1280Tris`, `BarycentricBaker_UnsharedVertsAndUv3`, `LaneStamp_WritesUv2`.

**Human editor steps:** Open Scenario_SynthHorizon and check the ring of mountains (C straight ahead along +Z, G at 30° clockwise), the sun on the horizon and the grid. Run Project Validation.
**Device acceptance (PICO Swan; PICO Emulator until hardware is available):**
- [ ] Both eyes render every new shader correctly (no single-eye black or pink).
- [ ] Each note flares its mountain; a C major scale lights a contiguous arc of mountains from F around to B.
- [ ] Ripples run across the grid from under the struck bar: low notes from the left, high from the right.
- [ ] A held C major chord (C, E, G repeated) warms the sky; A minor (A, C, E) cools it within a few seconds; the debug panel names the chords.
- [ ] Low notes pulse the sun; high notes (C5 and up) shoot stars in the direction of the bar.
- [ ] A fast roll on one note doesn't strobe the sky or ground: large surfaces change smoothly.
- [ ] 10–20 s of dense playing triggers the laser Surge; holding both grips (dev) forces it; the camera never moves.
- [ ] After 8 s of silence, the world dims into slow breathing; the first note brings it back.
- [ ] Nothing in the scene scrolls or spins around you.

**Perf gate:** 90 Hz during a Surge with dense playing; ≤ 120 draw calls; 0 B GC in ReactiveGlobals and the spawners.
**Out of scope:** Other scenarios, switching, reverb, ambience, menus, looper.

### Phase 4 — Scenario switching, ambience & reverb; Abyss and Crystal Cavern
**Goal:** The player switches between Synth Horizon, Bioluminescent Abyss and Crystal Cavern by holding B or Y, with a short fade and a title card. Each world has its own reverb on the marimba and an ambient bed, and reacts to every note per its spec.
**Depends on:** Phase 3
**Implements:** GM-21, GM-22, GM-25, AUD-02, AUD-03, UI-09 (placeholder TMP), XR-11 (QuickSwitch)
**Claude Code tasks:**
1. Create `R/Scenarios/Common/IScenarioLoader.cs`, `R/Scenarios/Common/ScenarioSwitcher.cs` (plain C# GM-25 state machine: Idle → FadingOut → Unloading → Loading → Applying → FadingIn → Idle; Next/Prev wrap; busy-ignore), `R/Scenarios/Common/SceneScenarioLoader.cs` (SceneManager async additive load/unload, SetActiveScene) and `R/Scenarios/Common/ScenarioService.cs` (adapter: drives ScreenFade, applies the definition, resets ripples, raises ScenarioChanged).
2. Create `R/Audio/AmbiencePlayer.cs` (2 looping 2D sources for crossfades; pause duck), `R/Audio/ReverbController.cs` (AudioReverbZone per AUD-02; ReverbEnabled flag), `R/XR/HoldButton.cs` (plain C#) and `R/Scenarios/Common/ScenarioQuickSwitch.cs` (ScenarioPrev/Next actions held 0.4 s → ScenarioService; QuickSwitch haptic).
3. Create `R/UI/TitleCardPlaceholderView.cs` (UI-09 with plain TMP; restyled in Phase 6).
4. Create `E/Audio/AmbienceGenerator.cs` (menu `Tools/NeonMarimba/Setup/Phase 4 - Generate Ambience`). It writes 5 mono 48 kHz loops to `Audio/Placeholder/Ambience/`, peak −12 dBFS, each with a 0.5 s equal-power crossfade at the loop point, seeded:
   - PH_Amb_SynthHorizon: 12 s of pink noise, one-pole low-pass at 800 Hz, with a low-pass sweep 500 ↔ 1100 Hz at 0.05 Hz.
   - PH_Amb_Abyss: 12 s of brown noise low-passed at 300 Hz, plus bubble ticks (8 ms band-passed noise bursts, 600–1200 Hz, random every 1–4 s, −18 dB).
   - PH_Amb_CrystalCavern: 12 s of brown noise low-passed at 120 Hz, plus drips (5 ms broadband noise clicks high-passed at 2 kHz with 40 ms exponential decay, random every 0.5–3 s, −15 dB).
   - PH_Amb_Selva: 12 s of noise band-passed 3–7 kHz with a 9 Hz amplitude tremolo at −20 dB, plus brown noise low-passed at 200 Hz.
   - PH_Amb_Celestial: 16 s of brown noise low-passed at 150 Hz, plus noise band-passed 400–1200 Hz with a 0.03 Hz swell (−24 dB).

   Import: mono, Compressed In Memory, Vorbis quality 60.
5. Create the mesh builders `R/Scenarios/MeshGen/{LatheBuilder,RibbonBuilder,HemisphereBuilder,HexPrismBuilder,DisplacedIcosphereBuilder,WingBuilder}.cs`.
6. Create the Abyss scripts in `R/Scenarios/Abyss/`: `AbyssLayout.cs` (GM-21), `JellyRise.cs`, `Orbit.cs` (constant angular speed), `PlanktonEmitter.cs` (high-note emit via ParticleSystem.Emit(EmitParams, count) with no allocations), `MantaPass.cs` (straight path per Surge).
7. Create the Crystal Cavern scripts in `R/Scenarios/CrystalCavern/`: `CrystalCavernLayout.cs` (GM-22), `GlintSpawner.cs` (cluster tip positions cached at Awake), `SurgeScale.cs` (generic: scales the target by lerp(1, s, Surge)).
8. Create `E/Setup/SetupPhase4.cs` (`Tools/NeonMarimba/Setup/Phase 4 - Switching, Abyss & Cavern`): build Scenario_Abyss and Scenario_CrystalCavern from their layouts (materials, BatchingStatic, ScenarioRoot); assign reverb presets and ambience clips in all 3 definitions; add ScenarioService, AmbiencePlayer, the ReverbController zone, ScenarioQuickSwitch and the TitleCard to Bootstrap; GameBootstrap now boots through ScenarioService; build scenes [Bootstrap, SynthHorizon, Abyss, CrystalCavern].
9. Run the ambience generator, then SetupPhase4, compile, test and build.

**Files:** Create: `R/Scenarios/Common/{IScenarioLoader,ScenarioSwitcher,SceneScenarioLoader,ScenarioService,ScenarioQuickSwitch}.cs`, `R/Audio/{AmbiencePlayer,ReverbController}.cs`, `R/XR/HoldButton.cs`, `R/UI/TitleCardPlaceholderView.cs`, `E/Audio/AmbienceGenerator.cs`, `R/Scenarios/MeshGen/{LatheBuilder,RibbonBuilder,HemisphereBuilder,HexPrismBuilder,DisplacedIcosphereBuilder,WingBuilder}.cs`, `R/Scenarios/Abyss/*.cs`, `R/Scenarios/CrystalCavern/*.cs`, `E/Setup/SetupPhase4.cs`, `T/Fakes/FakeScenarioLoader.cs`, tests / Modify: `R/Core/GameBootstrap.cs`, `R/Reactive/RippleBuffer.cs` (Clear), `E/Setup/SetupRunner.cs`
**EditMode tests:**
- `ScenarioSwitcherTests.Next_WrapsToFirst`, `Prev_WrapsToLast`, `SwitchWhileBusy_Ignored`, `SwitchToCurrent_NoReload`, `Sequence_FadeUnloadLoadApplyFade`, `Visited_Recorded`.
- `HoldButtonTests.Hold0_4s_FiresOnce`, `ReleaseEarly_NoFire`.
- `AbyssLayoutTests.TwelveJellies_FifthsOrder_Radius11`, `Kelp48_MinSpacing3_OutsideRadius5`, `WhaleOrbit_1_2DegPerSecond`.
- `CrystalCavernLayoutTests.Clusters12_EvenOnFloor_OddOnWall`, `Stalactites_AboveY8`, `DomeVertices_OutsideRadius15Horizontal`.
- `JellyRiseTests.EnergyCrossing0_4_RaisesTarget_CapsAt1_5`, `SinksAt0_1`.
- `AmbienceGeneratorTests.LoopSeam_Continuous` (|last − first| < 0.01), `Peak_Minus12dBFS`.
- `MeshGenTests.HexPrism_PointedTip`, `Lathe_ClosedEnds`, `Ribbon_SegmentCount`.

**Human editor steps:** Listen to the 5 ambience beds. Open the Abyss and Crystal Cavern scenes and look over the layouts. Run Project Validation.
**Device acceptance (PICO Swan; PICO Emulator until hardware is available):**
- [ ] Holding B for about half a second fades to Abyss, with the title card; holding Y goes back; a quick tap does nothing.
- [ ] The marimba sounds spacious in Synth Horizon, longer and darker in Abyss, and cave-like in the Cavern.
- [ ] Each world's ambience crossfades on switch with no click.
- [ ] Abyss: jellyfish pulse and rise with their notes; kelp glows with the mid register; plankton bursts on high notes; the whale glows with the bass; a Surge lights the seabed and a manta passes overhead.
- [ ] Cavern: crystal clusters glow in circle-of-fifths order; high notes sparkle on that note's cluster; veins pulse with the bass; a Surge grows the crystals and raises a light column.
- [ ] Notes keep sounding during the fade, and a switch takes under 1.5 s.
- [ ] Nothing rotates around you faster than the slow whale orbit.

**Perf gate:** 90 Hz in each world during a Surge; ≤ 120 draw calls; ≤ 800 particles; switch ≤ 1.5 s.
**Out of scope:** Selva, Celestial, menus, persistence, looper.

### Phase 5 — Selva Neón & Celestial Observatory
**Goal:** All five worlds are playable and switchable. Selva Neón's steles, temple, fireflies, flowers and jaguar constellation, and Celestial Observatory's orbs, aurora, nebulae, constellation stars and galaxy all react per their specs.
**Depends on:** Phase 4
**Implements:** GM-23, GM-24
**Claude Code tasks:**
1. Create the mesh builders `R/Scenarios/MeshGen/{StepPyramidBuilder,SlabBuilder,MotifQuadBuilder,TreeBuilder,PetalClusterBuilder,TorusBuilder,AnnulusBuilder}.cs`.
2. Create `R/Scenarios/Selva/SelvaLayout.cs` (GM-23, with the 4 motifs and 14 jaguar points as static readonly data), `R/Scenarios/Selva/FlowerBloom.cs` (24 clusters; the high-note index mapping; open/hold/close timing in plain C# `BloomTimeline`) and `R/Scenarios/Selva/ConstellationDraw.cs` (LineRenderer positionCount animation over 2 s, alpha from Surge; the points are set once at Awake).
3. Create `S/NM_Nebula.shader` (additive, 3-octave value noise, palette tint, safe Low boost; TECH-10).
4. Create `R/Scenarios/Celestial/CelestialLayout.cs` (GM-24), `R/Scenarios/Celestial/OrbHaloSpawner.cs` (pool of 12; v ≥ 0.6; all fire at SurgeStarted), `R/Scenarios/Celestial/StarFlareSet.cs` (48 flares, attack 0.03, decay 0.5) and `R/Scenarios/Celestial/AuroraWave.cs` (if the vertex wave isn't done in shader, pass time via the global only; no per-frame mesh edits).
5. Create `E/Setup/SetupPhase5.cs` (`Tools/NeonMarimba/Setup/Phase 5 - Selva & Celestial`): build Scenario_Selva and Scenario_Celestial from their layouts (Celestial has no ground deck; its platform carries the ripple surface); assign reverb and ambience in their definitions; build scenes in ScenarioId order (indices 1–5).
6. Run it in batchmode, then compile, test and build.

**Files:** Create: `R/Scenarios/MeshGen/{StepPyramidBuilder,SlabBuilder,MotifQuadBuilder,TreeBuilder,PetalClusterBuilder,TorusBuilder,AnnulusBuilder}.cs`, `R/Scenarios/Selva/{SelvaLayout,FlowerBloom,BloomTimeline,ConstellationDraw}.cs`, `R/Scenarios/Celestial/{CelestialLayout,OrbHaloSpawner,StarFlareSet,AuroraWave}.cs`, `S/NM_Nebula.shader`, `E/Setup/SetupPhase5.cs`, tests / Modify: `E/Setup/SetupRunner.cs`
**EditMode tests:**
- `SelvaLayoutTests.Steles12_Radius8_5_FacingOrigin`, `Motifs_InsideFaceGrid8x20`, `Jaguar_14PointsInUnitBox`, `Flowers24_Radius2_6To5`, `Trees64_Radius25To60`.
- `BloomTimelineTests.Open0_15_Hold1_5_Close1_5`, `Retrigger_WhileOpen_ExtendsHold`.
- `FlowerIndexTests.C5_0_B6_23_C7_0`.
- `CelestialLayoutTests.Orbs12_Radius18_HeightFormula`, `StarsOnSphere300_Elevation15To75`, `NoGeometryBelowPlatformWithin5m`.
- `StarFlareSetTests.MidiMod48`, `DecayTau0_5`.
- `MeshGenTests.StepPyramid_7Tiers`, `Annulus_48Segments`.

**Human editor steps:** Open both scenes. In Selva, confirm the temple sits straight ahead past the steles; in Celestial, confirm the platform floats with nothing beneath it. Run Project Validation.
**Device acceptance (PICO Swan; PICO Emulator until hardware is available):**
- [ ] B/Y cycles through all 5 worlds in order and wraps.
- [ ] Selva: steles light their motifs per note; the temple's edges climb with the bass; fireflies brighten with the mid register; flowers around the deck open on high notes; a Surge draws the jaguar constellation above the temple.
- [ ] Celestial: the platform feels solid underfoot (no vertigo); orbs glow and throw halos on hard hits; the aurora brightens with the mid register; nebulae swell with the bass; high notes flare stars; a Surge reveals the galaxy.
- [ ] Forest reverb in Selva and concert-hall reverb in Celestial are audible.
- [ ] Nothing strobes on fast rolls in either world.

**Perf gate:** 90 Hz, ≤ 120 draw calls and ≤ 250k environment triangles in Selva (the treeline is the risk) and Celestial during a Surge.
**Out of scope:** Menus, persistence, labels, highlighting, looper.

### Phase 6 — Menus, options, practice aids & persistence
**Goal:** First launch walks through a safety notice (with a Calm option) and height calibration to a world-select panel. The pause menu offers Worlds, Options, Adjust Instrument and Re-center. Options change range, mallets, labels, scale highlighting, reactivity, sound and comfort live. Everything persists across restarts.
**Depends on:** Phase 5
**Implements:** UI-01–UI-07, UI-09 (restyle), UI-11, GM-28, GM-29, XR-07 (levels), XR-14, TECH-08, AUD-04, AUD-05 (UiPress)
**Claude Code tasks:**
1. Create `R/Persistence/{SaveData,ISaveStorage,FileSaveStorage,SaveSerializer,SettingsModel,ProgressService,SaveService}.cs` per 5.6 and TECH-08 (corrupt or unknown-version files → defaults + backup; SettingsModel.Changed(SettingField) only on real changes; SaveService saves per 5.6). Register them in GameBootstrap.
2. Make the systems read SettingsModel (configs remain the first-run defaults): InstrumentView (Range → rebuild, resample, re-clamp slide; RangeChanged notice), StrikeConfig hardness and angle (MalletRig), InstrumentAnchor (PlayHeight, Distance), ReactiveGlobals (Reactivity → FlashLimiter, gains, ripple shape), ReverbController, the audio categories, HapticsService, ComfortApplier (seated) and the console side (XR-14, used in Phase 7).
3. Create `R/Instrument/ScaleMath.cs` (plain C#), and extend InstrumentGlobals to fill _NM_BarHighlight from ScaleMath when highlighting is on.
4. Create `E/Setup/LabelAtlasBaker.cs` (renders the 24 label strings with a temporary TMP + orthographic camera into a 1024 × 512 RenderTexture, 8 × 4 cells, white on transparent; saves `Art/UI/PH_LabelAtlas.png`, imported as an uncompressed-alpha sprite atlas without mipmaps), `R/Instrument/BarLabelMeshBuilder.cs` (plain C#: one quad per bar per GM-28, UVs into the atlas cell for the label mode) and `S/NM_BarLabels.shader` (alpha blend, TextPrimary tint × (0.5 + 0.5 × highlight); TECH-10). InstrumentView owns the label renderer.
5. Create `R/UI/{UIConfig,UITheme,ButtonStateModel,UiButtonVisual,UiToggle,UiSegmented,StepperControl,PanelPlacement,UiButtonFeedback}.cs`, `E/Setup/UiSpriteGenerator.cs` and `E/Setup/UiFactory.cs` (CreatePanel, CreateButton(style), CreateToggle, CreateSegmented, CreateStepper, CreateLabel(role), CreateTile, CreateNoticePill, CreateTabs; every value comes from UITheme and UIConfig).
6. Create `R/UI/CalibrationModel.cs` (plain C#: hold timer, mean head height, clamp) and `R/UI/{SafetyPanelView,CalibrationPanelView,ScenarioSelectPanelView,PauseMenuView,OptionsPanelView,NoticeQueue,NoticeView,TitleCardView}.cs` per UI-02–UI-07 and UI-09. Delete `R/UI/TitleCardPlaceholderView.cs` and `R/XR/PausePlaceholderView.cs`.
7. Create `R/UI/GameFlow.cs` (plain C#: Safety → Calibrate → Play; first run shows the select panel on entering Play; later runs boot straight into Play in LastScenario) and `R/UI/PanelRouter.cs` (one primary panel per state, pause over anything; the instrument is hidden in Calibrate; strikes are disabled in Safety and Calibrate).
8. Generate PH_UiPress per AUD-05 (extend `E/Audio/AmbienceGenerator.cs` or add `E/Audio/UiSoundGenerator.cs`); UiButtonFeedback plays it and the UiPress haptic.
9. Make ReactiveDebugPanel follow the dev-only Options toggle (default off).
10. Create `E/Setup/SetupPhase6.cs` (`Tools/NeonMarimba/Setup/Phase 6 - Menus & Persistence`): sprites and the label atlas; UIConfig and UITheme assets; build the Safety, Calibration, ScenarioSelect, PauseMenu, Options, Notice and TitleCard prefabs; place them in Bootstrap; remove the placeholders; wire everything.
11. Run it in batchmode, then compile, test and build.

**Files:** Create: `R/Persistence/*.cs`, `R/Instrument/{ScaleMath,BarLabelMeshBuilder}.cs`, `S/NM_BarLabels.shader`, `R/UI/{UIConfig,UITheme,ButtonStateModel,UiButtonVisual,UiToggle,UiSegmented,StepperControl,PanelPlacement,UiButtonFeedback,CalibrationModel,SafetyPanelView,CalibrationPanelView,ScenarioSelectPanelView,PauseMenuView,OptionsPanelView,NoticeQueue,NoticeView,TitleCardView,GameFlow,PanelRouter}.cs`, `E/Setup/{LabelAtlasBaker,UiSpriteGenerator,UiFactory,SetupPhase6}.cs`, `E/Audio/UiSoundGenerator.cs`, `T/Fakes/MemorySaveStorage.cs`, tests / Modify: `R/Instrument/{InstrumentView,InstrumentAnchor,InstrumentGlobals,MalletRig}.cs`, `R/Reactive/{ReactiveGlobals,ReactiveDebugPanel}.cs`, `R/Audio/{VoicePool,AmbiencePlayer,ReverbController}.cs`, `R/XR/{HapticsService,ComfortApplier}.cs`, `R/Scenarios/Common/ScenarioService.cs`, `R/Core/GameBootstrap.cs`, `E/Setup/SetupRunner.cs` / Delete: `R/UI/TitleCardPlaceholderView.cs`, `R/XR/PausePlaceholderView.cs`
**EditMode tests:**
- `SaveSerializerTests.RoundTrip_Equal`, `CorruptJson_DefaultsAndBackup`, `UnknownVersion_DefaultsAndBackup`, `MissingField_Default`.
- `SettingsModelTests.SameValue_NoEvent`, `NewValue_OneEvent`.
- `SaveServiceTests.SettingChange_Writes`, `ScenarioSwitch_Writes`, `Pause_Writes`, `Periodic60s_OnlyIfNotesChanged` (MemorySaveStorage).
- `ProgressServiceTests.Visited_Mask`, `TotalNotes_LiveOnly`, `Surges_Counted`.
- `ScaleMathTests.CMajorPentatonic_InScaleSet`, `ARootBlues`, `HighlightOff_AllOnes`.
- `BarLabelMeshBuilderTests.QuadPerBar`, `Letters_C4UsesCellC`, `Solfege_F#UsesFa#`, `OffMode_NoQuads`.
- `CalibrationModelTests.Hold1s_SetsMeanHeightMinusRadius`, `ReleaseEarly_NoChange`, `Clamped`.
- `NoticeQueueTests.NewerReplacesOlder`, `ExpiresAfter1_5s`.
- `GameFlowTests.FirstRun_SafetyThenCalibrateThenPlayWithSelect`, `LaterRun_PlayDirect_LastScenario`, `UseCalm_SetsCalm`.
- `ButtonStateModelTests.Hover_Lift2mm_RingOn`, `Pressed_Base1mm`, `Disabled_NoBase`.
- `PanelPlacementTests.Select_1_5mAlongInstrumentForward`, `Pause_1_2mYawOnly`.
- `RangeChangeTests.Compact_RebuildsAndClampsSlide`.

**Human editor steps:** Open Bootstrap and check each panel prefab in the Scene view. Delete the app's data on the headset (`adb shell pm clear com.uaybalam.marimba`) before the first-run checks. Run Project Validation.
**Device acceptance (PICO Swan; PICO Emulator until hardware is available):**
- [ ] First launch: the safety panel (with the flashing-light warning) → calibration → hold A with the mallets at a comfortable height → bars appear there → the world-select panel.
- [ ] Relaunching skips safety and calibration and opens the last world.
- [ ] Pause → Worlds switches; Adjust Instrument recalibrates; Re-center works; Quit exits.
- [ ] Options: Range rebuilds the instrument live; Mallets Hard sounds brighter; Mallet angle changes the mallet pitch; labels show letters, then solfège, on the bars; scale highlight dims the bars outside C major pentatonic.
- [ ] Reactivity Calm visibly softens reactions; Vivid intensifies them without strobing large areas.
- [ ] Volume steppers and the Reverb and Haptics toggles apply instantly; seated mode works.
- [ ] Everything persists after quitting from the PICO menu, and the save exists under `/sdcard/Android/data/com.uaybalam.marimba/files/`.
- [ ] Only notices follow the head.

**Perf gate:** ≤ 120 draw calls with Options open in Selva; the label mesh is one draw call; saving causes no visible hitch.
**Out of scope:** Looper, metronome, platform services.

### Phase 7 — Looper & metronome
**Goal:** From a console at their side, tapped with the mallet tip (or with A and X), the player records a loop, overdubs up to 4 layers, undoes or clears layers, and toggles a metronome. Loops play back sample-accurately, light the bars and drive the world at reduced strength while the player plays over them.
**Depends on:** Phase 6
**Implements:** GM-26, GM-27, UI-08, AUD-05 (clicks), XR-11 (LooperToggle), XR-13 (poke), XR-14
**Claude Code tasks:**
1. Re-read the XRPokeInteractor and XRPokeFilter 3.x APIs for poke-to-select on uGUI buttons (or on a simple interactable), poke depth, and direction filtering. Record them.
2. Create `R/Config/LooperConfig.cs`, `R/Looper/IDspClock.cs` + `R/Looper/AudioDspClock.cs` (AudioSettings.dspTime), `R/Looper/LoopLayer.cs` (preallocated event arrays), `R/Looper/LoopRecorder.cs` (GM-26 states and transitions), `R/Looper/LoopPlayer.cs` (scheduling window, once-per-cycle bookkeeping, pause and resume offset) and `R/Looper/Metronome.cs` (beat times, accent, LoopStart/length snapping per GM-27).
3. Extend `R/Audio/VoicePool.cs` with PlayScheduled (the voice is reserved from its schedule time; scheduled voices stop on pause), and `R/Audio/VoiceAllocator.cs` so scheduled voices count toward MaxVoicesPerNote at their start time.
4. Create `R/Looper/LooperService.cs` (adapter: live strikes → recorder; player → VoicePool.PlayScheduled + StrikeBus with FromLoop = true; metronome clicks through a 2D source; pause handling) and `R/Looper/LooperInputRouter.cs` (A, X tap, X hold, via HoldButton).
5. Generate PH_Click and PH_ClickAccent (AUD-05) in `E/Audio/UiSoundGenerator.cs`.
6. Create `R/UI/LooperConsoleView.cs` (UI-08 buttons, layer pips, progress ring, beat light, REC color states, BPM display; side from SettingsModel.DominantHand), and extend UiFactory with CreateConsoleButton (50 mm, poke only).
7. Make BarGlowState and ReactiveState honor FromLoop scaling (GM-11, GM-13), and make SurgeMeter ignore loop strikes. ProgressService records MaxLoopLayers.
8. Create `E/Setup/SetupPhase7.cs` (`Tools/NeonMarimba/Setup/Phase 7 - Looper`): LooperConfig asset; the LooperConsole prefab and pedestal under InstrumentAnchor; poke filters; LooperService and LooperInputRouter; wire everything.
9. Run it in batchmode, then compile, test and build.

**Files:** Create: `R/Config/LooperConfig.cs`, `R/Looper/{IDspClock,AudioDspClock,LoopLayer,LoopRecorder,LoopPlayer,Metronome,LooperService,LooperInputRouter}.cs`, `R/UI/LooperConsoleView.cs`, `E/Setup/SetupPhase7.cs`, `T/Fakes/FakeDspClock.cs`, tests / Modify: `R/Audio/{VoicePool,VoiceAllocator}.cs`, `R/Instrument/BarGlowState.cs`, `R/Reactive/{ReactiveState,SurgeMeter}.cs`, `R/Persistence/ProgressService.cs`, `E/Audio/UiSoundGenerator.cs`, `E/Setup/{UiFactory,SetupRunner}.cs`
**EditMode tests:**
- `LoopRecorderTests.Rec_Arms_FirstStrikeStarts`, `RecAgain_SetsLength_Plays`, `MinMaxLength_Clamped`, `AutoCloseAt32s`, `Overdub_AddsLayer_SameLength`, `FifthLayer_Refused`, `Undo_RemovesLast_EmptyWhenNone`, `Clear_Empty`, `EventsOver512_Dropped`, `OffsetsWrapModLength`.
- `LoopPlayerTests.SchedulesEachEventOncePerCycle`, `LookaheadWindow_0_06`, `VisualsFireAtEventTime`, `PauseResume_ContinuesFromOffset`, `StopThenPlay_RestartsAt0`.
- `MetronomeTests.Bpm100_BeatEvery0_6s`, `AccentOnBeat1`, `SnapLength_ToNearestBar_Min1Bar`, `SnapStart_ToNearestBeat_NegativeWraps`.
- `LoopReactiveTests.LoopStrike_DoesNotFeedSurge`, `LoopStrike_GlowScaled0_6`.
- `VoiceAllocatorTests.Scheduled_CountsTowardPerNoteLimit`.
- `AllocationTests.LoopPlayer_4Layers_NoAlloc`.

**Human editor steps:** Open Bootstrap and check the console's position at the right of the instrument. Run Project Validation.
**Device acceptance (PICO Swan; PICO Emulator until hardware is available):**
- [ ] Tapping REC with the mallet tip (or pressing A) arms it; the first note starts recording; pressing REC again loops the phrase seamlessly.
- [ ] Overdubbing adds a second, third and fourth layer; a fifth shows "Loop: 4 layers max".
- [ ] UNDO removes the last layer; holding CLEAR (or holding X) empties the loop.
- [ ] Loop notes light their bars more dimly and ripple the world more gently than live notes; Surges come only from live playing.
- [ ] Turning on the metronome at 100 BPM clicks in time; a loop recorded with it lands on whole bars and stays in sync with the clicks for 2 minutes.
- [ ] Pausing stops the loop; resuming continues where it left off; switching worlds keeps it playing.
- [ ] Striking near the console never presses its buttons by accident during normal play.

**Perf gate:** 90 Hz and 0 B GC with a 4-layer, dense loop plus live rolls; audio DSP ≤ 25%; loop timing drift ≤ 1 ms per minute (log dspTime deltas).
**Out of scope:** Saving loops, quantizing notes, MIDI export.

### Phase 8 — Performance & comfort
**Goal:** Every world holds 90 Hz within the 5.5 budget during dense playing, a Surge and a 4-layer loop. Flash safety and comfort are audited, strike-to-sound latency is measured, and the prediction and bloom experiments are recorded.
**Depends on:** Phase 7
**Implements:** PERF-01–PERF-08, XR-06 (audit), XR-07 (audit), GM-05 (PredictionSeconds experiment)
**Claude Code tasks:**
1. `E/Setup/SetupPhase8.cs` (`Tools/NeonMarimba/Setup/Phase 8 - Performance`): in every scenario scene, mark static geometry BatchingStatic (not reactors that transform); renderers cast no shadows and receive none; set realtime and baked GI off; delete any light; enforce 5.2/PERF-04 on URP and quality; a single Android quality level.
2. Same script: consolidate each scenario onto ≤ 10 materials by relying on UV2 lane stamping (one material per shader mode per scenario), so static batching merges lane elements.
3. Same script, PICO: confirm and set foveated rendering (the SDK's middle level) and 90 Hz in PXR_Manager or the PICO settings, using the names confirmed in the source.
4. Create `E/Setup/TextureImportAudit.cs`: every texture under Assets/_Project gets an Android ASTC 6x6 override, max 512 (label atlas 1024, no mipmaps; UI sprites no mipmaps).
5. Audit allocations in every Update, LateUpdate, onBeforeRender and event-handler path, including the spawners, ParticleSystem.Emit, TMP updates and the looper, and fix every finding.
6. Create `R/Core/FrameTimeLogger.cs` (dev builds: average and max frame time every `PerformanceConfig.FrameTimeLogIntervalSeconds = 10`) and `R/Audio/LatencyProbe.cs` (dev builds: logs the DSP buffer size, output sample rate, and the frame delta between detection and Play() for 200 strikes; asserts 0 frames).
7. Prediction experiment: implement GM-05's PredictionSeconds path (default 0) with tests. Build dev APKs at 0, 0.010 and 0.020, and record the human's feel and phantom-note results in PROGRESS.md. Keep 0 unless the human chooses otherwise.
8. Bloom experiment (gated): a temporary dev build with URP Bloom (threshold 0.9, intensity 0.6, high-quality filtering off, downscale half) in Synth Horizon. Record frame time. If ≤ 10.0 ms in the worst view, log it as a candidate for a PRD revision; never ship it in this phase.
9. Write the tests below. Run SetupPhase8 and TextureImportAudit in batchmode, then compile, test, and build a dev APK.

**Files:** Create: `E/Setup/{SetupPhase8,TextureImportAudit}.cs`, `R/Core/FrameTimeLogger.cs`, `R/Audio/LatencyProbe.cs`, `T/{AllocationTests,ComfortAuditTests,FlashSafetyAuditTests}.cs` / Modify: `R/Config/PerformanceConfig.cs`, `R/Instrument/StrikeDetector.cs`, any file with allocation findings, `E/Setup/SetupRunner.cs`
**EditMode tests:**
- `AllocationTests`: after warm-up, GC.GetAllocatedBytesForCurrentThread doesn't change over 1,000 calls each of StrikeDetector.Process, DeadStrokeDetector, VoiceAllocator, ReactiveState.Tick and OnStrike, HarmonyAnalyzer, FlashLimiter, RippleBuffer, DensityMeter, SurgeMeter, PaletteBlender, BarGlowState, LoopPlayer.Tick, Metronome.Tick, NoticeQueue and ScaleMath.
- `ComfortAuditTests`: SnapTurnDegrees == 45; menu distances (UIConfig) in [1.0, 2.0]; scene fades ≤ 0.4 s; every Orbit and SinusoidSweep speed in scenario layouts ≤ 2°/s for elements in rings around the player; no ScenarioLayout places geometry within 2.5 m of the origin except decks and Selva flowers; no ground or sky material property scrolls (UV speed properties are 0).
- `FlashSafetyAuditTests`: for every scenario definition and every reactivity level, a 10 s simulated stream of random strikes at 12/s and a 10 Hz single-note roll keep RegisterSafe × boost peak-to-trough ≤ 0.10 in every 1 s window after the first 2 s; KeyColor and Mood change ≤ 0.5 per 0.33 s.
- `StrikePredictionTests.Prediction0_Unchanged`, `Prediction10ms_TriggersOneFrameEarly_NoDouble`, `Prediction_StoppingAbove_NoPhantomWithin2cm`.

**Human editor steps:** Run SetupPhase8 if it wasn't run in batchmode. Run Project Validation. Build with `NM_DEV_BUILD=1`, then connect the Profiler and Metrics HUD. For task 7, play the same 2-minute phrase on each prediction build and report.
**Device acceptance (PICO Swan; PICO Emulator until hardware is available):**
- [ ] In every world, 3 minutes of dense two-mallet playing, a Surge and a 4-layer loop stay at 90 on the Metrics HUD with no hitches.
- [ ] LatencyProbe logs 0 frames between detection and Play().
- [ ] Bar labels and panel text are sharp at the view center with foveation on.
- [ ] A 15-minute session with default settings causes no discomfort for 2 internal testers, and a Calm session is reported as gentle (record in PROGRESS.md).

**Perf gate:** Every row of 5.5 is met in every world. If 90 Hz is unreachable after all fixes, set 72 Hz and log it.
**Out of scope:** New features, final art, shipping bloom.

### Phase 9 — Platform services & store readiness
**Goal:** A signed release APK passes the entitlement check, unlocks 4 achievements, and is versioned for PICO Store submission.
**Depends on:** Phase 8
**Implements:** TECH-07 (release), TECH-11, UI-10
**Claude Code tasks:**
1. Read `Packages/com.unity.xr.picoxr/Platform/` (resolved from LocalPackages). Record in docs/PROGRESS.md the exact APIs, with signatures, for platform initialization, the entitlement check, achievement unlock and callback dispatch, and where the App ID is configured. If any is missing, stop and report.
2. Create `R/Platform/PlatformConfig.cs` (TECH-11 names, `EntitlementRequiredInRelease = true`, UI-10 values).
3. Create `R/Platform/IPlatformServices.cs` (Initialize, CheckEntitlement, UnlockAchievement; results through C# callbacks), `R/Platform/NullPlatformServices.cs` and `R/Platform/PicoPlatformServices.cs` (an adapter over the task-1 APIs).
4. Create `R/Platform/EntitlementGate.cs` (plain C#): GameFlow gains EntitlementCheck (before Safety/Play, release builds only) and EntitlementFailed (UI-10, quit after 10 s).
5. Create `R/Platform/AchievementReporter.cs`: WORLD_TOUR when VisitedMask == 0b11111; FIRST_SURGE on the first SurgeStarted; LAYER_CAKE when a 4th layer is recorded; THOUSAND_NOTES when TotalNotes ≥ 1000. Unlocks are idempotent, and conditions are re-checked at boot.
6. Create `R/UI/EntitlementFailedPanelView.cs` (UI-10).
7. Extend `E/BuildScript.cs`: with `NM_RELEASE=1`, read the keystore from `NM_KEYSTORE_PATH`, `NM_KEYSTORE_PASS`, `NM_KEY_ALIAS` and `NM_KEY_PASS`, read bundleVersionCode from `NM_VERSION_CODE`, and output `Builds/NeonMarimba-release.apk`. Never write secrets to files.
8. Create `docs/STORE_CHECKLIST.md`: the App ID set; achievement API names matching PlatformConfig; a signed release build; the version code bumped; Project Validation clean; the comfort rating to declare (stationary, no artificial locomotion); a photosensitivity disclosure (reactive flashing lights, Calm mode available); and a pointer to the PICO Developer Center publishing requirements, which the human verifies there.
9. Create `E/Setup/SetupPhase9.cs`: build the EntitlementFailed panel with UiFactory, then wire everything. Run it in batchmode, then compile, test, and build both the dev and release APKs.

**Files:** Create: `R/Platform/{PlatformConfig,IPlatformServices,NullPlatformServices,PicoPlatformServices,EntitlementGate,AchievementReporter}.cs`, `R/UI/EntitlementFailedPanelView.cs`, `E/Setup/SetupPhase9.cs`, `docs/STORE_CHECKLIST.md`, `T/Fakes/FakePlatformServices.cs`, tests / Modify: `E/BuildScript.cs`, `R/UI/{GameFlow,PanelRouter}.cs`, `R/Core/GameBootstrap.cs`, `E/Setup/SetupRunner.cs`
**EditMode tests:**
- `EntitlementGateTests.Success_Proceeds`, `Failure_FailedStateAndQuitAfter10s`, `NonRelease_Skips`.
- `AchievementReporterTests.AllFiveVisited_WorldTour`, `FirstSurge_Unlocks`, `FourthLayer_LayerCake`, `Notes1000_ThousandNotes`, `RepeatUnlock_Idempotent`, `Boot_RecheckUnlocksMissed`.

**Human editor steps:**
- Before Claude Code starts: in the PICO Developer Console, create the app and copy the App ID; create achievements WORLD_TOUR, FIRST_SURGE, LAYER_CAKE and THOUSAND_NOTES; add test accounts; create a release keystore outside the repo.
- After: enter the App ID where task 1 recorded it (PICO XR Portal / platform settings). Run Project Validation. Set the NM_* environment variables and run the release build.

**Device acceptance (PICO Swan hardware, test account):**
- [ ] The release APK launches past the entitlement check. A non-entitled account sees the failure panel, and the app quits after 10 s.
- [ ] Visiting all 5 worlds unlocks WORLD_TOUR; a Surge unlocks FIRST_SURGE (both visible in the Developer Console).
- [ ] Everything in docs/STORE_CHECKLIST.md is checked.

**Perf gate:** Platform callbacks cause no frame drops (Metrics HUD at 90 during an unlock).
**Out of scope:** Leaderboards, IAP, DLC, cloud save, sharing loops, multiplayer.

## 8. Risks & open questions
| # | Risk / question | Blocks | Fallback |
|---|---|---|---|
| R1 | Strike-to-sound latency feels late on device (Android output path) | Phase 2, Phase 8 | Smallest DSP buffer that doesn't crackle; the PredictionSeconds experiment (Phase 8); if still late, evaluate PICO's native audio path in a PRD revision |
| R2 | Swept detection misses or double-triggers at 90 Hz under jitter | Phase 2 | Tune RearmHeight (up to 0.02) and MinRestrikeInterval (up to 0.04); add a 2-frame velocity average |
| R3 | Controllers lose tracking when mallets go low and close to the body | Phase 2 | Raise the HeightFromEyeRatio default to 0.62, and the calibration lower clamp; document in the safety text |
| R4 | PICO doesn't report userPresence for HMD removal | Phase 1 | Use a PICO SDK proximity event if present; otherwise focus loss only, logged |
| R5 | The system recenter doesn't fire trackingOriginUpdated | Phase 1 | Use a PICO SDK recenter event if present; otherwise detect a > 30° camera yaw jump in one frame |
| R6 | Neon without bloom looks flat | Phase 3, Phase 8 | Additive halo cards per lane element; the Phase 8 bloom experiment feeds a PRD revision |
| R7 | Flash safety: combined small-element flashes still read as a large flash | Phase 3, Phase 8 | Cap the total lane emission sum per frame in ReactiveGlobals; make Calm the default |
| R8 | Expanding ripples feel like optic flow to sensitive players | Phase 3 | Halve RippleSpeed and alpha; Calm drops to 4 ripples |
| R9 | Voice stealing clicks during dense rolls | Phase 2 | Raise the pool to 40 voices and Real Voices to 56; a 1-frame fade before reuse |
| R10 | AudioReverbZone too costly or unsupported on device | Phase 4 | A per-voice AudioReverbFilter on 8 "tail" voices, or no reverb with ambience doing the space |
| R11 | Global shader arrays misbehave (size fixed at first set, or a stereo variant missing) | Phase 2, Phase 3 | Set every array at boot before scene load; split into Vector4 packs if needed |
| R12 | 90 Hz unsustainable in Selva (treeline) or with particles | Phase 5, Phase 8 | Halve the treeline count; 72 Hz logged |
| R13 | The looper console gets poked by accident | Phase 7 | Raise the poke depth to 15 mm and move the console 10 cm further aside |
| R14 | Unity 6.3 compatibility with PICO SDK 3.4.0 | Phase 0 | Unity 6000.0 LTS, logged |
| R15 | Platform API differences in SDK 3.4.0 | Phase 9 | Entitlement only; achievements move to a later PRD version |
| R16 | PICO Swan specs aren't public yet (supported refresh rates, controller layout and buttons, performance headroom) | Phase 1, Phase 8 | Confirm each item in the installed PICO SDK source (it has a `ProjectSwan` device profile) and on hardware; adjust bindings and the 5.5 budget in a PRD revision |
| R17 | The PICO Emulator differs from Swan hardware (tracking, controllers, performance) | Phases 0–8 | Use the Emulator for build/install/launch, stereo and scene checks; run perf gates and feel checks (strike latency, haptics) on hardware before release |
| Q1 | Recorded marimba samples: source and license (for example a commissioned recording of a Chiapas marimba)? | Post-v1 | Modal synthesis placeholder; MarimbaSampleBank swaps clips without code changes |
| Q2 | Should PICO 4 Ultra or PICO 4 also be supported? | Phase 8 | PICO Swan only; on a yes, re-run every device checklist on those headsets in a PRD revision |
| Q3 | Hand-tracked mallets as an option (needs a PICO SDK 3.4.0 hand-tracking check)? | Post-v1 | Controllers only |
| Q4 | Final title, art direction and UI mockups | — | "Neon Marimba" with PH_ art and UI-11 tokens |
| Q5 | Song lessons, call-and-response or MIDI export? | Post-v1 | Out of scope for v1 |
| Q6 | Does PICO spatial audio improve the instrument's presence on SDK 3.4.0? | Phase 8 | Unity built-in 3D audio |

## Appendix A — CLAUDE.md
Project: Neon Marimba. A VR marimba for PICO Swan: play a real, tuned marimba with two tracked mallets while every note recolors, pulses and ripples through one of five neon worlds; a looper lets you layer over yourself. Full spec: docs/PRD.md. Progress: docs/PROGRESS.md.
Stack: exact installed versions of Unity, PICO SDK, XRI, URP, and Input System, recorded in Phase 0.
Unity editor path: <recorded in Phase 0>

Commands:
- Compile check: "<UNITY>" -batchmode -nographics -quit -projectPath . -logFile -
  This fails if the Editor has the project open. In that case, ask the human to check the Console.
- EditMode tests: "<UNITY>" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults/editmode.xml -logFile -
  Don't pass -quit together with -runTests.
- Build APK: "<UNITY>" -batchmode -nographics -quit -projectPath . -executeMethod UayBalam.NeonMarimba.Editor.BuildScript.BuildAndroid -logFile -
- Install: adb install -r Builds/NeonMarimba.apk

Rules:
- Work one phase at a time. Stop at the end of each phase and wait for the human.
- Never hand-edit .unity, .prefab, .asset, or .meta files, and never invent GUIDs. Use idempotent Editor setup scripts under Tools/NeonMarimba/Setup.
- Confirm every PICO SDK and XRI API in the installed package source before using it. Stop and report if it's missing. XRI is 3.x.
- Don't add packages or change project settings unless the current phase says to.
- Game logic lives in plain C# (testable in EditMode). MonoBehaviours are thin adapters.
- All gameplay numbers live in ScriptableObjects.
- No runtime Find* or SendMessage, no per-frame allocations, and no singletons beyond the service registry.
- Placeholder assets use the PH_ prefix.

Definition of done: the project compiles, tests pass, the APK builds, docs/PROGRESS.md is updated, and the human checklist is printed.

## Appendix B — Changelog
v1.0 — Initial PRD.
v1.1 — Target device changed from PICO 4 Ultra to PICO Swan, which isn't on the market yet. Device acceptance runs in the PICO Emulator until hardware is available, and perf gates wait for hardware. XR-12 queries the supported refresh rates instead of assuming 90 Hz. The Swan's controllers keep the controller-based input design. Q2 reworded; R16 (Swan specs) and R17 (Emulator vs hardware) added. Affects completed Phase 0 only in its device-acceptance target.
