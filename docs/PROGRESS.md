# Neon Marimba — Progress

PRD: [`docs/PRD.md`](PRD.md) (v2.2; earlier versions in `docs/archive/`). Release **1.1.6** (`PlayerSettings.bundleVersion`; Android version code 1), package `com.uaybalam.marimba`, Uay Balam Studios.

## Status

The game the PRD describes is built. One block of work is still to be added: **platform services and store readiness** (see [Pending](#pending-to-be-added)). It waits for the PICO Developer Center items.

| Area | State |
|---|---|
| Project, XR rig, comfort and session | Done |
| The marimba: playing, sound, haptics, the Blender kit in three sizes | Done |
| The reactive engine: channels, Surge, Idle, flash safety | Done |
| Selva Lacandona | Done |
| Tumba de Pakal | Done |
| Kiosco de Jovel | Done |
| Interface, options, practice aids, saving | Done |
| Looper, metronome and drum loops | Done |
| Songs, lessons, warm-up and tour | Done |
| Languages: English, Spanish, Simplified Chinese | Done |
| Performance and comfort | Done in the Editor and on the Swan devkit |
| App icon | Done |
| Platform services and store readiness | Pending |

## What ships

- **Platform.** PICO Swan, PICO XR mode, Android (IL2CPP, ARM64, Vulkan, multiview, ASTC), Unity 6000.3.25f1 with URP 17.3.0, PICO Unity SDK `com.bytedance.pico.xr` 6.1.1, XR Interaction Toolkit 3.4.0, Input System 1.20.0. The PICO event guard (TECH-14) keeps the SDK's log-level broadcast from crashing the app at launch on the latest PICO OS.
- **The rig.** The XRI Starter XR Origin with PXR_Manager on a floor origin; the instrument anchor, recentring, the screen fade, the session monitor; snap turn, no artificial locomotion (a stationary comfort design).
- **The marimba (GM-01 – GM-11b, GM-28).** A tuned Chiapas marimba in three sizes (Compact, Standard, Concert), from the Blender kit: wood, hardware, brocade inlays that flash white-hot when struck, a contact ring under each mallet, the looper console's stand. Two tracked mallets strike, damp and roll; a mallet slides along the bars only while its grip is held, its force fading bar by bar. 183 synthesized samples (soft, medium, hard per note, with the charleo buzz), 64 voices with a 48-note polyphony and fading take-backs, a −1 dBFS mix limiter, haptics on each strike. Note labels (letters or solfège) and scale highlighting with a preview.
- **The reactive engine (GM-12 – GM-18).** Six bands, rms, onset, the twelve pitch classes and the harmony drive every world through shader globals; sonochromatic note colours (Neil Harbisson's scale); the Surge after sustained playing; Idle after silence; flash-safe large areas (GM-15).
- **Selva Lacandona (GM-20).** An industrial Lacandon jungle at night: the hex deck, steel ceiba towers, circuit-leaf plants, speaker stacks, machinery, drones, four Maya numeral stelae and a megastructure temple crowned by a Maya calendar wheel; baked lighting; Chiapas brocade throughout.
- **Tumba de Pakal (GM-30).** Pakal's crypt at Palenque with a cyber twist: the vault, the carved lid, the jade mask, the Nine Lords, the relics, the stairway and its Ascension Surge, live screens; the crypt's own soundscape.
- **Kiosco de Jovel (GM-35).** The bandstand of San Cristóbal de las Casas' 1897 kiosk on a fiesta night: the iron bandstand, the paper-dahlia garland closed round the eave, papel picado, the cathedral, the portales, faroles and trees, castillos on every walk (the front-right one fires in the Surge), globos; the plaza's soundscape.
- **Switching (GM-25).** Pause › Choose a world, or B/Y; each world brings its fog, key light, ambience and reverb. Later runs reopen the last world played.
- **The interface (UI-01 – UI-18).** The safety notice, the height setup, the pause menu with its Controls page, Options (practice aids, the instrument, visuals, sound, comfort and the language), the notice pill, the title card, the RESONADOR; menus at eye level that follow the view, drawn over the world, reached by the controller's ray; a menu hint on the left controller. Every string in English, Spanish and Simplified Chinese (`Config/Localization/Strings.txt`).
- **The looper (GM-26, GM-27, GM-34).** Four layers of up to 32 s on a console beside the marimba: record, overdub, undo, clear, play/stop; a metronome with a click or one of four drum loops (Cumbia, Pop, Vals, Son) on the BEAT row, the world pulsing gently to the beat.
- **Songs (GM-31 – GM-33).** La Cucaracha, La Golondrina, Sobre las Olas and Jarabe Tapatío, all public domain, to listen to or learn phrase by phrase with follow-the-lights lessons; a first-run warm-up (strike, follow the lights, soft and loud, a roll, the slide, a loop) and a skippable tour of the whole app.
- **Saving.** Settings and progress in a local JSON save (no cloud save).
- **Development builds only.** Frame-time logging, strike-to-sound latency logging, and `neonmarimba_dev.json` experiments (strike prediction, a foveation level) read from the app's files folder; all inert in release builds.

## How it's built

- **Setup.** Every scene, prefab, config and material comes from the idempotent setup scripts in `Assets/Scripts/Editor/Setup`. **Tools › NeonMarimba › Setup › Run All** runs them in order: `SetupProject` (player, audio, XR loader and URP settings, the app icon), `SetupXrRig`, `SetupInstrument`, `SetupReactive`, `SetupScenarios`, `SetupInterface`, `SetupMarimbaKit`, `SetupSelva`, `SetupLooper`, `SetupPerformance`, `SetupPakal`, `SetupSongs`, `SetupDrums`, `SetupTour`, `SetupKiosco`, `SetupMenuRay`, `SetupLanguages`. Each one also runs on its own from the same menu.
- **Generated content.** The marimba samples, drum sounds, UI sounds, the three worlds' ambience beds, the UI sprites and fonts, the note-label atlas and the songs are synthesized or built by code (**Tools › NeonMarimba › Generate**); a missing one is regenerated by the setup that needs it. The string table is `Config/Localization/Strings.txt`.
- **Art.** Blender 5.2 LTS build scripts under `ArtSource/Blender` (`build_all.py`; see `docs/ART_PIPELINE.md`) export the kits; the setups bake and place them. Each world's lighting is baked on demand (**Bake Selva / Pakal / Kiosco Lighting**); a lighting stamp tells the setup and the tests when the lightmaps are stale.
- **Build.** `UayBalam.NeonMarimba.Editor.BuildScript.BuildAndroid` writes `Builds/NeonMarimba.apk`, signed with the development keystore (`docs/SIGNING.md`).

## Verification

- **EditMode tests:** 670 tests over the plain-C# game logic, the setups' output (scenes, prefabs, configs, materials), the art pipeline's contract, the three worlds' layouts, motion and comfort, the flash-safety audit, the allocation audit, and the build's budgets.
- **Budgets (PERF-02, PERF-07, PERF-09):** each world's worst view within 300k triangles, 100 draws and 40 transparent draws (Kiosco de Jovel's, the heaviest, 294k triangles and 97 draws); the whole build with the marimba and the interface within 400k triangles and 150 draws; the build's textures within 320 MB.
- **Latest run (2026-11-26, the project cleanup), all in batch Unity 6000.3.25f1:** compile clean (no warnings from the project's code); Run All end to end with no exception; EditMode 669/670, the one failure Selva's lighting stamp after its stelae moved under `World`, rewritten (same meshes, materials and world transforms) and then reading current, as Pakal's and Kiosco's already did; `BuildScript.BuildAndroid` succeeded in 38 min with 0 errors, `Builds/NeonMarimba.apk` 236.1 MB (a copy kept as `NeonMarimba_ProjectCleanup.apk`), and the build left no tracked file changed. `adb install -r` on the Swan succeeded (versionName 1.1.6); the launch from adb waited for the PICO Guardian because the headset was asleep.
- **On the PICO Swan devkit:** the studio tests each release on its devkit; 1.1.6 is installed there.

## Pending (to be added)

**Platform services and store readiness** (PRD §7, "Pending"). It waits for the human's PICO Developer Center items: the app and its App ID, the achievements, test accounts, a release keystore kept outside the repo, and the store art's sizes. Then:

- [ ] Confirm the platform APIs in the installed PICO SDK source (initialization, entitlement, achievements, callbacks, where the App ID is set) and record them here.
- [ ] Platform services behind `IPlatformServices` (a null version for the Editor, a PICO adapter).
- [ ] The entitlement check in release builds, before the safety notice; the entitlement failure panel (UI-10), then quit after 10 s.
- [ ] Four achievements: FIRST_SURGE, LAYER_CAKE, THOUSAND_NOTES, FULL_SPECTRUM (and whether WORLD_TOUR returns for the three worlds).
- [ ] The signed release build (`NM_RELEASE=1`, the keystore and version code from environment variables).
- [ ] The store's cover art from the game's renders, like the app icon.
- [ ] `docs/STORE_CHECKLIST.md`: App ID, achievement names, signed build, version code, Project Validation, comfort rating, photosensitivity disclosure, art licensing, China and US regions.
- [ ] Their EditMode tests and the device acceptance on the Swan with a test account.

## Notes

- **Editor.** The Editor opens and plays from `Assets/Scenes/Bootstrap.unity`. Batch-mode Unity can't run while the Editor has the project open.
- **Lighting.** A change to a world's static geometry, lights or emissive materials makes its lightmaps stale: rerun its bake (the GPU lightmapper needs a graphics device, so not with `-nographics`).
- **Saves.** The save version is 1; missing fields load as their defaults. A save that names a retired world boots into Selva Lacandona.
