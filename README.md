# Neon Marimba

A VR marimba for **PICO Swan** by Uay Balam Studios. The player stands on a glowing hex deck in **Selva Lacandona** — an artificial Lacandon jungle of steel ceiba towers, circuit-leaf plants, speaker stacks, machinery, drones and a megastructure temple — and plays a full-size, tuned, Chiapas-style marimba with two tracked mallets. Two more worlds take the marimba elsewhere in Chiapas: **Tumba de Pakal**, Pakal's crypt at Palenque with a cyber twist, and **Kiosco de Jovel**, the bandstand of San Cristóbal de las Casas' 1897 kiosk on a fiesta night. Every note drives the world through audio-reactive channels, a looper lets the player layer phrases over themselves (or over a drum loop), and four public-domain Mexican songs can be heard or learnt phrase by phrase.

PICO Swan isn't on the market yet: the studio tests on a Swan devkit (since 2026-11-18) and in the PICO Emulator's Swan image. Release targets are the PICO China and US stores.

## Status

Built phase by phase, then feature by feature, from [`docs/PRD.md`](docs/PRD.md) (v2.2). Progress, deviations and device checklists are in [`docs/PROGRESS.md`](docs/PROGRESS.md).

| Phases | State |
|---|---|
| 0–6: setup, XR rig, playable marimba, reactive engine, five worlds, menus, options and saving | Done in the emulator; controller and performance checks wait for Swan hardware |
| 7–8: Selva-only build, reactive channels, Blender art pipeline, V2 interface | Done in the emulator |
| 9: the marimba (Blender kit, brocade inlays, woven mallet grips, sonochromatic note colours) | Built; checks with the simulated controllers pending |
| 10: Selva Lacandona (the world: Blender kit, baked night lighting, the calendar wheel, brocade across the world) | Built; checks with the simulated controllers pending |
| 11: looper and metronome (record, overdub 4 layers, undo, clear, play/stop on a console beside the marimba; sample-accurate playback; clicks on a bar grid) | Built; emulator and controller checks pending |
| 12: performance and comfort (foveation, no realtime shadows, an atlased UI, budgets and flash/comfort audits, development frame-time and latency logging, prediction and bloom experiments as development switches) | Done in the Editor and emulator; frame-rate and feel checks wait for Swan hardware |
| 13: platform services, store | Waiting for the PICO Developer Center items (App ID, achievements, test accounts, release keystore, store art); the app icon is made |
| 14–16: Tumba de Pakal (two worlds and switching, the crypt's kit and bake, its motion, Ascension Surge and soundscape) | Built; checks on the headset pending |
| Features: songs and lessons, launch fixes, drum loops, menus at eye level and the tour, texture quality | Built; checks on the headset pending |
| Feature: Kiosco de Jovel (three parts: the third world and its gray box; the plaza; motion and the castillo) | Built; checks on the headset pending |
| Feature: the menu ray (reaches and shows over the menus) and mallet slides (play each bar a mallet slides onto; a ceiling on every note) | Built; checks on the headset pending |
| Feature: Kiosco realism (three parts: the spot, the bandstand and the sky; the canopy overhead; the plaza round the kiosk) | All three parts built |
| Feature: Kiosco visual quality (castillos turning and lit on every walk, the cathedral carved and weathered with lights and neon, the bandstand's iron joined in glossy enamel, the portales in relief, trees on real bark, faroles, bark, corners and town, coloured bulbs, the roof) | Built |
| Feature: grip slides (a mallet slides along the bars only while its grip is held, the strike's force fading bar by bar) and the stick's direction (the marimba moves the way the left stick is flicked) | Built; checks on the headset pending |

PRD v2.0 refocused v1 on one hand-crafted world, v2.1 added Tumba de Pakal and v2.2 adds Kiosco de Jovel. The four other worlds built in Phases 3–5 (Synth Horizon, Bioluminescent Abyss, Crystal Cavern, Celestial Observatory) were removed from the project on 2026-11-19; git history keeps them.

## Art direction & inspirations

Neon Marimba is a Chiapas marimba played in imagined futures of three Chiapas places: the Lacandon jungle, Pakal's crypt
at Palenque and the kiosk of San Cristóbal de las Casas. Three sources shape how it looks and sounds; the full rules are in [`docs/PRD.md`](docs/PRD.md) (section 2, GM-11b, GM-12) and
[`docs/ART_PIPELINE.md`](docs/ART_PIPELINE.md).

**Selva Lacandona, the reference demo.** The world, the marimba's build and the light come from the studio's reference
demo: an audio-reactive industrial jungle of steel ceibas, circuit-leaf plants, speaker stacks, Maya stelae and a
megastructure temple, in a teal and magenta night. Its style references are Syd Mead's megastructures and chrome and
Katsuhiro Otomo's industrial plating and hazard paint (references only; nothing of theirs is reproduced). Everything is
rebuilt in Blender from Python build scripts, lit with baked light for a mobile VR GPU, and every light listens to the
music through the reactive channels. The jungle also moves with it: plants bounce, lanterns bob, speaker cones punch,
solar panels flutter and drones hop, light runs up the towers and the temple and along the cables, screens show the
live spectrum, and the temple and the big surfaces take on the colour of the notes being played, all driven by shader
globals and kept flash-safe for large surfaces.

**Tumba de Pakal and Kiosco de Jovel.** Each later world has its own reference standalone, built by the studio before
the Unity port: the crypt follows the real crypt's plan, the carved lid's line drawing (public domain) and the museum's
photographs of Pakal's stucco head; the kiosk follows the real 1897 kiosk and its plaza (the onion dome of the
"kiosco morisco", the iron bandstand where a marimba still plays) and Chiapas's own fiesta: paper flowers, papel picado,
a castillo of fireworks and globos de cantoya, in rosa mexicano and cempasúchil under an indigo highland sky. Both use
the same brocade and the same reactive channels as the jungle.

**Chiapas brocade.** The marimba's decoration is Tzotzil and Tzeltal brocade, taken from Walter S. Morris Jr.,
*Diseño e iconografía de Chiapas: geometrías de la imaginación*, and from a traditional band the project owner chose as
the reference for the frieze. The symbols keep their meaning:

| Where | Symbol | Meaning |
|---|---|---|
| Frieze along the back board | **BE CHON** zigzags enclosing a chain of **PEJEL** rhombi with spirals | The serpent's path; the world, its four sides bounding time and space |
| Emblem | **XOCOM BALUMIL** | The sides of the Earth: East and West (where the sun rises and sets) joined to the world, North and South apart |
| Display | **C'ANALETIC** | Stars reflected in the water; the zigzag is the water and the serpent's path to the underworld |
| Status LEDs, grip rings | **SAT** | The seed in the earth, the eye in the sky: the origin |
| Mallet grips | **PEPEN**, **PEJEL**, **XPOCOC**, **C'ANALJ'NAL** | The butterfly (the sun, a door to the underworld), the world, the toad (who sings for the rain), the star |

The inlays are drawn as line art and the grips are woven cell by cell, every row a float of weft. Each pattern is drawn
in white first and coloured afterwards in the weavers' palette: red first, with green, blue, gold and wine. Never a
rainbow. The build script is `ArtSource/Blender/kit/Marimba/_brocade.py`.

**The world's symbols.** The same brocade runs through Selva Lacandona: the deck's rim carries the marimba's frieze, the
speaker stacks fly woven banners with the grips' figures, the signs are framed by it, and a frieze runs along every tier
of the temple, which takes the stepped terraces and roof comb of Yaxchilán and Bonampak, the Lacandon region's own
cities. The temple is crowned by a **Maya calendar wheel**: the K'in sun at its heart, a ring of the 13 numbers of the
tzolk'in in bar-and-dot, and a ring of the 20 day signs, Imix to Ajaw, drawn from Mark Pitts's *The Maya Days*
(FAMSI). The two rings turn against each other the way the 13 numbers and 20 names mesh in the Calendar Round; four
signs that are heads too fine for line art (Manik', Ok, Eb, Men) hold SAT seeds instead; the same day signs glow in a
column beside each speaker stack. The hero trees are ceibas, the Yaxché, the Maya world tree, raised as the demo's
steel towers under solar canopies.

| Where | Symbol | Meaning |
|---|---|---|
| Deck rim, signs, temple tiers | **BE CHON** around **PEJEL** (the marimba's frieze) | The serpent's path; the world |
| Speaker banners | **PEPEN**, **PEJEL**, **XPOCOC**, **C'ANALJ'NAL**, **SAT** (woven) | The butterfly, the world, the toad, the star, the seed |
| The temple's crown | **K'in**, the 13 numbers, the 20 day signs | The sun and the day; the sacred count of 260 days |
| Beside the speakers | Eight of the day signs, Imix to Muluk | The first days of the count |

**Neil Harbisson's Sonochromatic Scale.** The colour a bar shows when it's struck comes from the Sonochromatic Music
Scale of Neil Harbisson, the artist who hears colour: F red, F♯ orange, G yellow, G♯ chartreuse, A green, A♯ spring,
B cyan, C azure, C♯ blue, D violet, D♯ magenta, E rose. As in his chart, the middle octave (F4–E5) is full colour, lower
octaves are darker and higher octaves paler. The same colours run through the labels, the contact rings, the lanes and
the world's reactions (`PitchColorMap`).

## Getting started

Full guide: [`docs/SETUP.md`](docs/SETUP.md). In short, on Windows:

1. Install Git, **Unity 6000.3.25f1** with Android Build Support (OpenJDK, Android SDK & NDK), Node.js and `npm install -g @picoxr/pico-cli`; Android Studio for the PICO Emulator.
2. Clone, then `git config core.autocrlf true`.
3. Open the project in Unity Hub (packages resolve from GitHub on first open).
4. `powershell -ExecutionPolicy Bypass -File scripts/create-dev-keystore.ps1` (PICO blocks unsigned builds; see [`docs/SIGNING.md`](docs/SIGNING.md)).
5. Check the machine: `powershell -ExecutionPolicy Bypass -File scripts/check-setup.ps1`.

The Editor opens on the Bootstrap scene, and Play always starts from it.

## Tech

Unity 6000.3.25f1 · URP 17.3.0 · PICO Unity SDK `com.bytedance.pico.xr` 6.1.1 · XR Interaction Toolkit 3.4.0 · Input System 1.20.0 · uGUI + TextMeshPro · Android (IL2CPP, ARM64, Vulkan). Art from Phase 7: Blender 5.2 LTS with the official Blender Lab MCP server.

## Repository layout

```
Assets/
  Art/ Audio/ Config/ Input/ Prefabs/ Scenes/ Shaders/   project content (placeholders use the PH_ prefix)
  Scripts/Runtime/      game code (plain C# logic, thin MonoBehaviours)
  Scripts/Editor/       build script, signing, idempotent setup scripts (Tools > NeonMarimba > Setup)
  Tests/EditMode/       EditMode tests
docs/                   PRD, progress log, setup, signing, art pipeline (archive/ holds PRD v1.1, v2.0 and v2.1)
ArtSource/              Blender build scripts (kit/<Area>/) and the worlds' layouts exported by Unity
scripts/                create-dev-keystore.ps1, check-setup.ps1
CLAUDE.md               rules and commands for Claude Code, which builds the project phase by phase
.mcp.json, .claude/     MCP servers and the PICO agent plugin (see docs/SETUP.md)
```

## Working on it

- One PRD phase or feature per branch (`phase-N-…` or `feature/…` from `origin/main`), finished with a compile check, passing EditMode tests, an updated `docs/PROGRESS.md` and the human checklist (a development APK when the human asks for one), then a PR merged with a merge commit.
- Never hand-edit `.unity`, `.prefab`, `.asset` or `.meta` files: change the setup scripts and rerun them (they're idempotent).
- The design sources (product PRD, VR UI mockups, the reference demos of Selva Lacandona, Tumba de Pakal and Kiosco de Jovel) live outside the repo; ask the project owner for them. Every PRD change is mirrored there.

## Repository

Private repository of Uay Balam Studios.
