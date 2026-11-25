# Neon Marimba — Progress

PRD: docs/PRD.md (v2.2; v2.1 archived in docs/archive/PRD_v2.1.md, v2.0 in docs/archive/PRD_v2.0.md, v1.1 in docs/archive/PRD_v1.1.md)

## PRD versions
- **v2.2 (2026-11-20): Kiosco de Jovel.** A third shipping world: the 1897 kiosk in the Parque Central of San Cristóbal de las Casas on a fiesta night, the player on its bandstand. It's built from its reference standalone (`05_MarimbaSimulator/Reference/kiosco_de_jovel_src`, `marimba_kiosco_de_jovel_standalone.html`).
  - The human's choices: the player on the bandstand; a night fiesta (paper flowers, papel picado, a castillo for the Surge); the standalone first; the name. For the port: the art pipeline of the other two worlds, the interfaces a third world needs, and every reference updated; a raised texture cap (256 → 320 MB) rather than a squeezed plaza; one card picture per world.
  - It's a feature in three parts, not numbered phases, each its own branch and PR: the third world and its gray box; the plaza; motion and the castillo.
  - New: 2.4, GM-35 (the plaza's elements, lighting, fog, playing, Surge, Idle, comfort, ambience), "Feature — Kiosco de Jovel", R26, R27.
  - Changed: §1, 0.8, 2.2, §3, GM-19 (an open world's sky), GM-21 – GM-24 (Kiosco = 6, seed 6007), GM-25 (three worlds), GM-29, UI-04 (three cards with their own pictures; the line counted in words), UI-05, UI-06 (the World reverb line made generic), UI-09, AUD-02 (City), AUD-03, TECH-10 (worlds through interfaces), TECH-11, PERF-09 (320 MB), 5.2, 5.3, 5.4, 5.5, 5.6, 5.7, §6, Q9, Appendix A.
  - **Affected completed work:**
    - Phase 4: switching over three worlds.
    - Phase 8: three cards, one picture per world, the generic reverb line.
    - Phases 14–16: the crypt's look and light pools are now read through the interfaces. Nothing changes on screen.
    - Phase 10: Selva's look unchanged.
    - The app icon's renderer takes its config from the scenario definition.
  - The product PRD (`NeonMarimba_Product_PRD_v2.2.md`), the external copy (`NeonMarimba_PRD_v2.2.md`) and the UI mockups were updated to match. In the mockups: World select's third card with a kiosk picture, its banner and line, and the pointer moved onto it; Hold B over three worlds; Options › Sound's reverb line; the title. The backup is "(backup before Kiosco de Jovel)".
- **v2.1 (2026-10-28): Tumba de Pakal.** A second shipping world, Pakal's crypt under the Temple of the Inscriptions with a cyber twist, built from its reference standalone (`05_MarimbaSimulator/Reference/tumba_de_pakal_src`, `marimba_tumba_de_pakal_standalone.html`).
  - The human's choices: Pause › Choose a world plus the B/Y quick switch (the first run still plays straight into Selva, and later runs reopen the last world); the crypt as Phases 14–16, with Phase 13 (store) keeping its number and waiting for the store items; the lid's line drawing as public-domain art, with no line-art fallback.
  - New: 2.3, GM-30 (the crypt's elements, lighting, fog, playing, Surge, Idle, comfort), Phases 14–16, R24, R25. Changed: GM-19 (an enclosed world's sky), GM-25, XR-11, UI-04, UI-05, UI-09, AUD-02, TECH-03, TECH-10 (planned shader modes), TECH-11 (WORLD_TOUR waits for Phase 13), PERF-02/07 (per world), 5.2, 5.3, 5.4, 5.5, 5.7, §6, Q9.
  - **Affected completed phases:** Phase 4 (switching active again), Phase 6 (the first-run world select removed), Phase 7 (Build Settings take the shipping scenes that exist), Phase 8 (two cards, a per-world eyebrow), Phase 10 (fog and key light come from the active world; Selva's look unchanged).
  - The product PRD (`NeonMarimba_Product_PRD_v2.1.md`), the external copy (`NeonMarimba_PRD_v2.1.md`) and the UI mockups (World select's second card, the B/Y hints, the pause Controls' world row, the old worlds' banners; backup "(backup before Tumba de Pakal)") were updated to match.
- **v2.0 (2026-10-22): Selva Lacandona.** v1 refocuses on one hand-crafted world, **Selva Lacandona**, in the art direction of the reference demo (`05_MarimbaSimulator/Reference/marimba_selva_lacandona_standalone.html`) and the V2 design language of the updated UI mockups.
  - One shipping world. Synth Horizon, Abyss, Crystal Cavern and Celestial stay in the repo, out of the build, for a later update. Selva Neón is replaced by Selva Lacandona (same ScenarioId and scene).
  - A lit, baked PBR-lite look within mobile budgets (PERF-02/03/09 revised), built with Blender and the official Blender Lab MCP (5.7).
  - Reactive channels from the demo (6 bands, rms, onset, pitch classes; GM-13b, GM-18), chromatic note colours (GM-12), the charleo buzz (GM-10), the marimba kit (GM-11b), the world (GM-20), and the V2 UI (UI-02/03/05/06/08/11/12).
  - Phases 7–13 replace v1.1's 7–9: 7 Selva-only build, channels and art pipeline; 8 V2 interface; 9 the marimba; 10 Selva Lacandona; 11 looper; 12 performance; 13 store.
  - **Affected completed phases** (no rework of finished work; later phases replace parts of it): Phase 2 (note colours and samples in P7, bar visuals in P9); Phases 3–5 (four worlds out of the build, Selva Neón removed in P7); Phase 6 (every panel restyled in P8; calibration becomes the height setup; the world-select panel hidden while one world ships).
  - The product PRD (`NeonMarimba_Product_PRD_v2.0.md`) and the UI mockups were updated to match. The mockups' world pages are marked "Later update · not in v1"; the pause menu lost "Choose world" and the world-switch control; the art pages point to the demo. A backup of the pre-v2.0 mockups is in the same folder.
- **v1.1:** target device changed from PICO 4 Ultra to **PICO Swan** (not on the market yet). Device acceptance runs in the **PICO Emulator** until hardware is available, and perf gates wait for hardware. XR-12 now queries the supported refresh rates. The Swan's controllers keep the controller-based input design. New risks R16 (Swan specs) and R17 (Emulator vs hardware). Affected completed phases: **Phase 0**, only its device-acceptance target (PICO 4 Ultra → PICO Swan in the Emulator). `.pico-cli/config.json` `devices` is now `["pico swan"]`. The PICO SDK 6.1.1 already in use has a `ProjectSwan` device profile, and PICO XR mode stays the right mode for an immersive game.
- v1.0: initial PRD.

| Phase | Status |
|---|---|
| 0 — Project setup | in progress: APK built; emulator Library and stereo/6DoF checks pending (human) |
| 1 — XR foundation & gray-box stage | done in the emulator; controller checks deferred until the Swan devkit |
| 2 — Core mechanic: a playable marimba | done in the emulator; strike, audio and haptics checks deferred until the Swan devkit |
| 3 — Reactive engine & Synth Horizon | done in the emulator; play-driven checks deferred until the Swan devkit; Synth Horizon removed 2026-11-19 |
| 4 — Switching, ambience & reverb; Abyss and Crystal Cavern | done in the emulator; switching and play-driven checks deferred until the Swan devkit; Abyss and Crystal Cavern removed 2026-11-19 |
| 5 — Selva Neón & Celestial Observatory | done in the emulator; switching and play-driven checks deferred until the Swan devkit; Celestial and SetupPhase5 removed 2026-11-19 |
| 6 — Menus, options, practice aids & persistence | done in the emulator; panel interaction and play checks deferred until the Swan devkit |
| 7 — Selva-only build, reactive channels & art pipeline | done in the emulator; play-driven checks deferred until the Swan devkit |
| 8 — V2 interface | done in the emulator; panel interaction and placement checks deferred until the Swan devkit |
| 9 — The marimba | done in the emulator; strike, contact-ring and stand checks with the simulated controllers pending (human); headset look deferred until the Swan devkit |
| 10 — Selva Lacandona | done in the emulator; play-driven checks with the simulated controllers pending (human); headset look deferred until the Swan devkit |
| 11 — Looper & metronome | done in the emulator; looper and metronome checks with the simulated controllers pending (human) |
| 12 — Performance & comfort | done in the Editor and emulator (audits, settings, budgets, dev probes and experiments); frame-rate gate and experiments deferred until the Swan devkit |
| 13 — Platform services & store readiness | not started (waits for the human's PICO Developer Center items) |
| 14 — Tumba de Pakal: two worlds and the gray box | done in the Editor and emulator (boots into the crypt); world switching with the simulated controllers pending (human) |
| 15 — Tumba de Pakal: the crypt | done in the Editor (kit, materials, bake, render checks, tests, APK); the crypt in the emulator and play-driven checks pending (human) |
| 16 — Tumba de Pakal: motion, Surge and polish | done in the Editor and emulator (motion, Surge, Idle, screens, bed, render checks, tests, dev APK); play-driven checks pending (human) |

## Phase 0 — Project setup

### Recorded versions
- Unity 6000.0.73f1 (`C:\Program Files\Unity\Hub\Editor\6000.0.73f1\Editor\Unity.exe`)
- PICO Unity SDK `com.bytedance.pico.xr` 6.1.1 (git `Pico-Developer/PICO-Unity-SDK?path=/XR#main`); runtime asmdef `ByteDance.PICO.XR`; loader `ByteDance.PICO.XR.PXR_Loader`
- XR Interaction Toolkit 3.4.0, XR Core Utils 2.5.3, XR Plug-in Management 4.6.1
- URP 17.0.4, Input System 1.20.0, uGUI 2.0.0 (TextMeshPro included), Test Framework 1.6.0
- Android minimum API level: 29 (from the PICOXR template)

### Deviations from the PRD
- **Unity 6000.0.73f1, not 6.3 LTS.** The user chose the installed editor. It is the PRD's own fallback (R14), and PICO MCP Extensions requires >= 6000.0.73f1.
- **PICO SDK.** The project was created with the PICO CLI guide (`pico-cli setup` + `/pico-unity-init`, PICOXR template), so it uses the unified git package `com.bytedance.pico.xr` 6.1.1, not `com.unity.xr.picoxr` 3.4.0 under `LocalPackages/` (TECH-01, Phase 0 task 1).
- **Packages.** The template's package set is kept: XRI 3.4.0, required by PICO MCP Extensions, and the PICO MCP, AI Assistant, Spatial Adapter and template packages. The PRD's "only 5.1 packages" and "XRI 3.6.1" are not applied. Post-init package changes go through the PICO `pico_xr_package` MCP tool.
- **Android package id `com.uaybalam.marimba`** (user choice; PRD updated to match).
- **Release regions: China and US PICO stores** (user requirement; Phase 9).

### Done
- Tasks 2–8: folder tree (5.3) with `.gitkeep`, the 3 asmdefs, `SetupUtils`, `SetupRunner`, `SetupPhase0`, `ProjectValidationFixer`, `BuildScript`, `DevSigning`, `AssemblyMarker`, `SmokeTests`, CLAUDE.md, docs/PRD.md, docs/SIGNING.md, this file, `.gitignore`.
- Task 9: `SetupPhase0.Run` in batch mode applied 5.2 PlayerSettings, ASTC, AUD-06, the PICO loader (`ByteDance.PICO.XR.PXR_Loader`, Initialize XR on Startup), the URP version alignment, the URP `Mobile_RPAsset` settings (Android default quality level) and Bootstrap.unity. A second run changes nothing. Compile check: 0 errors. EditMode: 1/1 passed (`SmokeTests.RuntimeAssembly_Loads`).
- Audio settings are applied through the AudioManager **SerializedObject** (`ProjectSettings/AudioManager.asset`): m_SampleRate 48000, m_DSPBufferSize / m_RequestedDSPBufferSize 256, 48 real and 64 virtual voices, no spatializer.
- **Checkpoint (done by Claude Code in batch mode at the human's request).** PICO is the Android XR loader. PICO Project Validation "Fix All" is reproduced by `ProjectValidationFixer` (Tools/NeonMarimba/Setup/Project Validation - Fix All). **0 issues remain.** Settings it changed:
  - [XR Plug-in Management] Run In Background on.
  - [PICO Recommend] Install Location automatic, Run Without Focus, Pixel Light Count 1, Anisotropic Textures per-texture, SSAO off (PC renderer).
  - [PICO Required] scene rules (one XR Origin holding the only MainCamera, PXR_Manager on its root) are met by SetupPhase0's rig. [PICO Required] keystore and key are met by dev signing (below).
- **Signing.** PICO's build processor fails Android builds without a project keystore. A per-machine dev keystore (`scripts/create-dev-keystore.ps1`, loaded by `DevSigning`, git-ignored) signs headset builds. See docs/SIGNING.md. The release keystore (China and US stores) is Phase 9.
- Task 10 (build): `Builds/NeonMarimba.apk`, 48 MB, 0 errors, 15 warnings (532 s with a warm IL2CPP cache; the first build took 51 min). The build saved URP prefiltering flags, the URP graphics settings list and PICO's `PXR_PlatformSetting.asset`.
- Task 10 (device, PICO Emulator): the PICO 6.1 emulator image is the Swan (`adb devices -l`: `product:swan model:swan_x86_64`). It's an x86_64 image that runs our ARM64-only APK through its native bridge (`libhoudini`, ABIs `arm64-v8a,x86_64`), so no x86_64 build is needed.
  - `pico-cli emulator start --avd PICO_6.1 --watch`, then `pico-cli app install Builds/NeonMarimba.apk`: Success.
  - `pico-cli app launch com.uaybalam.marimba`: PICO OS first held the launch with `Intercepted for ControllerOnly: Controller paired but not connected`. The app is controller-only (no hand tracking, as the PRD intends), so the emulator's virtual controllers must be connected. The launch then went ahead.
  - Running (pid alive). The screenshot shows PH_Cube ahead at eye height against the default sky.
  - App log: no Unity exceptions. The PICO XR plugin initialises on Vulkan through its OpenXR loader. The only error lines are Android `BoostFramework` ClassNotFound (Qualcomm perf classes missing on the emulator).

### Additional deviations found in Phase 0
- **XR Origin in Phase 0.** PICO Project Validation requires the Bootstrap scene to have exactly one XR Origin holding the only MainCamera, with PXR_Manager on its root. So Phase 0 uses XRI's "XR Origin (VR)" (Floor tracking origin, XR-01) instead of a bare camera with a TrackedPoseDriver. Phase 1 replaces it with the Starter Assets rig.
- **URP asset versions.** The PICOXR template's URP assets were saved by URP 17.3 (Unity 6.3). SetupPhase0 lowers their serialized versions to URP 17.0.4's (asset 13 → 12, global settings 10 → 8); otherwise URP refuses to build. The higher versions only mark 6.3-only migrations, so no data used here is lost.

### Device acceptance (PICO Swan in the PICO Emulator)
- [ ] Neon Marimba appears in the Library (Unknown Sources) and launches straight into VR. Launch into VR is verified with `pico-cli app launch` (once the virtual controllers are connected); the Library entry is still to be checked by the human in the emulator.
- [ ] PH_Cube is visible in correct stereo, with 6DoF tracking. The cube is verified in an emulator screenshot; stereo and 6DoF are still to be checked by the human by moving the emulator's head pose.
- [x] `adb logcat -s Unity` shows no exceptions during launch.
- Perf gate: none in Phase 0. Later perf gates need Swan hardware (PRD v1.1, R17).

### Known issues
- ~~The template's `PICO_SPATIALIZER` scripting define is still set.~~ Resolved in Phase 1. The PICO SDK adds or removes it automatically (`Editor/PXR_Utils.cs`, `[InitializeOnLoadMethod]`, based on the spatializer asmdef existing), and it only gates editor Building Blocks. The spatializer plugin stays None (AUD-06/07).
- Batch-mode logs show harmless "fallback shader … FallbackError not found" lines while URP shaders import, `[Script Updater]` pre-pass compile errors that don't affect the real compile, and "Could not resolve host" for Unity cloud endpoints.
- On PICO OS (Swan), a controller-only app waits for connected controllers before launching. In the emulator, connect the virtual controllers first, or choose **Continue Anyway** on the "Controllers Required" prompt.
- Start the emulator without `--watch` (`pico-cli emulator start --avd PICO_6.1`). Watch mode restart-looped the emulator and killed the app.
- On this machine, Unity's Package Manager server sometimes starts too slowly for batch mode ("Could not connect to IPC stream"; Unity exits with code 1). Rerunning the same command works.

## Phase 1 — XR foundation & gray-box stage

### Prerequisites
- XRI 3.4.0 sample "Starter Assets" (`Assets/Samples/XR Interaction Toolkit/3.4.0/Starter Assets`) and TMP Essential Resources (`Assets/TextMesh Pro`) were imported in the open Editor through the Unity MCP bridge, at the human's request.
- The Starter Assets runtime asmdef `Unity.XR.Interaction.Toolkit.Samples.StarterAssets` is referenced by `NeonMarimba.Runtime` (task 1).
- The PC quality level was removed by the developer. Mobile is the only level (Android).

### Confirmed APIs (task 1, read from the installed source)
- **XR Core Utils 2.5.3:**
  - `Unity.XR.CoreUtils.XROrigin`: `Camera`, `CameraFloorOffsetObject`, `RequestedTrackingOriginMode`, `CameraYOffset`, `Origin`.
  - Nested enum `XROrigin.TrackingOriginMode { NotSpecified, Device, Floor, Unbounded }`.
- **Starter "XR Origin (XR Rig)":**
  - Under Camera Offset: Main Camera, plus Left and Right Controller. Each controller has a `ControllerInputActionManager`, a `HapticImpulsePlayer`, a Poke Interactor (`XRPokeInteractor`, attach "Poke Point"), a Near-Far Interactor and a Teleport Interactor (`XRRayInteractor`).
  - Under Locomotion: Turn (`SnapTurnProvider` and `ContinuousTurnProvider` on the same object), Move (`DynamicMoveProvider`), Grab Move (inactive), Teleportation, Climb, Gravity, Jump. There's no tunneling vignette.
- **XRI 3.4.0 types and members:**
  - `UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider`: `turnAmount`, `enableTurnLeftRight`, `enableTurnAround`, `leftHandTurnInput` / `rightHandTurnInput`. The input readers are `XRInputValueReader<Vector2>`, with `inputSourceMode` of type `XRInputValueReader.InputSourceMode` (`Unused`, …).
  - `...Interactors.NearFarInteractor`: `enableNearCasting`, `enableFarCasting`, `enableUIInteraction`.
  - `...Interactors.XRPokeInteractor`: `pokeDepth`, `pokeWidth`, `attachTransform`.
  - `...Filtering.XRPokeFilter`: `pokeConfiguration.Value` is a `PokeThresholdData`; it has no `pokeDepth`.
  - `...Inputs.Haptics.HapticImpulsePlayer.SendHapticImpulse(float amplitude, float duration[, float frequency])`.
  - `...UI.XRUIInputModule`.
  - Starter `ControllerInputActionManager`: `smoothMotionEnabled`, `smoothTurnEnabled`, `uiScrollingEnabled`. With smooth motion off it re-enables Teleport Mode and shows the teleport arc when the stick is pushed forward, so ComfortApplier disables these managers.
- **PICO SDK 6.1.1** (namespace `ByteDance.PICO.XR`; `ENABLE_PICO_XR_SDK` is defined):
  - `PXR_Manager : MonoBehaviour` has no refresh-rate or session events.
  - Refresh rate: `PXR_System.GetDisplayFrequenciesAvailable() : float[]` (`{0}` in the Editor), `PXR_Plugin.System.UPxr_SetSystemDisplayFrequency(float) : int`, `PXR_System.GetSystemDisplayFrequency() : float`, and the `PXR_Plugin.System.DisplayRefreshRateChangedAction` event (`Action<float>`). Unity has no `TrySetDisplayRefreshRate` in 6000.0.
  - HMD presence: `PXR_Plugin.System.UserPresenceChangedAction` (`Action<bool>`).
  - Recenter: `PXR_Plugin.System.RecenterSuccess` (`Action`). The SDK never references `trackingOriginUpdated`, so both are subscribed.
  - Focus: `FocusStateAcquired` / `FocusStateLost` exist but can fire twice per transition, so `Application.focusChanged` is used instead.
  - These are static `Action` fields, raised from a native callback, so components set a flag and act in `Update`.
  - Controllers: Input System layout `ByteDance.PICO.XR.Input.PXR_Controller`. `primary2DAxis` → `thumbstick`, `primary2DAxisClick` → `thumbstickClicked`, `primaryButton`, `secondaryButton` and `gripPressed` all resolve. Menu is the control `menu`, so Pause binds both `<XRController>{LeftHand}/menuButton` and `<PXR_Controller>{LeftHand}/menu`.
  - There's no Swan-specific controller type yet (`PxrControllerType` ends at `PxrInputPICO_4U`).

### Interpretations and deviations
- **OctaveWidth.** Phase 1 has no InstrumentConfig, so slides use `PlacementConfig.PlaceholderOctaveWidth = 0.392` (7 × 0.056) and `TotalWidth = PlaceholderWidth = 1.73`. Phase 2 replaces both with InstrumentLayout.
- **Named thresholds.** The unnamed GM-03 thresholds became `PlacementConfig.FirstHeightMinCameraY = 0.5` and `FirstHeightStableSeconds = 0.5`. The XR-12 floor is `PerformanceConfig.MinRefreshRateHz = 72`.
- **`SlideStep` signature.** It takes the current offset: `SlideStep(current, dir, totalWidth, octaveWidth)`.
- **Snap turn.** Right stick only; the left-hand turn input is `Unused`, and turn-around is off (XR-03 names left/right only).
- **Locomotion.** Also disabled beyond the PRD list:
  - Jump: it's bound to the right primary button, the same button as LooperRec.
  - Gravity: with no colliders, the rig would sink, breaking XR-06.
  - Climb: nothing is climbable.
- **Logging.** Refresh-rate and audio logs use `Log.Info` (TECH-12), so they only appear in Editor and development builds. Phase 1 device checks use an `NM_DEV_BUILD=1` APK.
- **SetupRunner.** No change needed: it already discovers `SetupPhaseN.Run` by reflection.
- **Where setup ran.** `SetupPhase1` ran in the open Editor through the MCP bridge, at the human's request. Two runs leave every scene and setting byte-identical.

### Results
- Compile: 0 errors. EditMode: **25/25 passed**:
  - the 19 Phase 1 tests the PRD lists (ServiceRegistry 3, SessionState 4, InstrumentPlacement 6, StickFlick 3, SeatedHeightMath 3);
  - RefreshRateChooser 3;
  - SceneWiringTests 2 (Bootstrap and Scenario_SynthHorizon have no unwired object references on project components);
  - the Phase 0 smoke test.
- Development APK (`NM_DEV_BUILD=1`): `Builds/NeonMarimba.apk` built with 0 errors (923 s).
- **Fixed: null config wiring.** The first emulator run threw at startup: GameBootstrap's `Register(null)`, then NullReferenceExceptions in ComfortApplier, PlayInputRouter and InstrumentAnchor, with a black view. SetupPhase1 loaded the config assets before opening the Bootstrap scene, and the Single-mode scene open unloaded them, so null was wired. The configs now load after the scene opens. SceneWiringTests failed before the fix and passes after it.
- **Swan emulator run** (no controllers; "Controllers Required" → Continue Anyway). Log (`adb logcat -s Unity`):
  - no exceptions;
  - `Audio: DSP buffer 256 x 4, output 48000 Hz`;
  - HMD `userPresence` = True;
  - system recenter received;
  - `Seated False: Camera Offset Y 0.000 m (camera floor height 1.644 m)`;
  - `First-run PlayHeight 0.953 m from eye height 1.644 m` (0.58 × 1.644, within the clamp);
  - `Scenario 'Scenario_SynthHorizon' loaded and active`;
  - `No supported refresh rate >= 72 Hz (supported: )`: the emulator reports no display rates, so the system default stays (XR-12 fallback path).
- Emulator screenshot: the deck, the ground, the horizon and the G / D / A markers with readable labels at 20 m all render. The frame is out of this view: at hip height, 30 cm ahead, it sits about 66° below eye level.
- PICO Project Validation (human step "Run PICO Project Validation"), first report: 2 recommendations.
  - Pixel Light Count was set to 1 on the Mobile level; the Phase 0 fix had gone to the PC level, which no longer exists.
  - Texture compression: PICO checks the machine-local `androidBuildSubtarget`, which had drifted from ASTC, and its fix picks ETC2. SetupPhase0 now also sets the project-level `PlayerSettings.Android.textureCompressionFormats = ASTC` (5.2), and the fixer skips that rule.
  - After Run All, Fix All and Report: **0 issues**, and the scenes are unchanged.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator, without controllers:
- [x] The app launches into VR (Continue Anyway), loads the scenario, and logs no exceptions.
- [x] The deck, the horizon and the note markers render; the labels read correctly.
- [x] The log shows the refresh-rate request (the emulator reports no rates) and the audio DSP buffer size (dev build).
- [x] First placement measures the eye height and sets PlayHeight (0.953 m at 1.644 m).
- [ ] Human, in the emulator: look down to see the frame about 30 cm ahead at roughly hip height. After a recenter you should face the C marker.

#### Deferred until Swan devkit
The human has no Swan devkit or controllers yet (2026-10-20). These checks need controllers or real hardware, and they don't block the next phases:
- [ ] Each right-stick flick turns exactly 45°; the markers move and the frame stays in front.
- [ ] No teleport arc appears, and the left stick doesn't move you.
- [ ] Left flick up/down moves the frame 1 cm per flick; left/right slides it smoothly by about 39 cm, stopping at the clamp.
- [ ] Walk 50 cm sideways and click the left stick → the frame jumps back in front of you.
- [ ] Hold the PICO button to recenter while facing sideways → the frame reappears in front.
- [ ] Removing the headset for 3 s and putting it back → PAUSED shows and stays until Menu is pressed. The system menu also pauses.
- [ ] Temporarily set SeatedModeDefault = true and rebuild: the seated view is at about 1.55 m. Revert afterwards.
- [ ] The 90 Hz request succeeds and the log shows the rate the Swan applied.
- Perf gate (90 Hz on Metrics HUD): needs Swan hardware (R17).

## Phase 2 — Core mechanic: a playable marimba

### Confirmed APIs (task 1, read from the installed source)
- **Starter "XR Origin (XR Rig)" controllers.** Camera Offset holds "Left Controller" and "Right Controller". Each has:
  - Components: `ControllerInputActionManager`, `XRInteractionGroup`, `HapticImpulsePlayer` and the Input System `TrackedPoseDriver`.
  - Children: "Poke Interactor", "Near-Far Interactor", "Teleport Interactor", and "Left/Right Controller Visual" (the XR Controller model).
- **HapticImpulsePlayer** (XRI 3.4.0, `UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics`). Its methods are `SendHapticImpulse(float amplitude, float duration[, float frequency]) : bool` and `amplitudeMultiplier`. It sends through the "XRI Left/Right/Haptic" action.
- **XRPokeInteractor** (`...Interaction.Toolkit.Interactors`).
  - Its attach transform is the child "Poke Point", at local z 0.0075, which carries the "Poke Point Affordances" visual.
  - It pokes from `GetAttachTransform(null)` along the attach transform's forward, with `pokeDepth` 0.1. So MalletRig moves Poke Point to the mallet tip and points it along the shaft (XR-13).
- **Tracking state** (Input System 1.20.0, `UnityEngine.InputSystem.XR.TrackedPoseDriver`).
  - `trackingStateInput` is bound to "XRI Left/Right/Tracking State"; it's an `InputTrackingState` int, and Position = 1.
  - The driver reads that action when it has a resolved control. Otherwise it treats a resolved position binding as tracked, and with no binding at all the controller counts as untracked.
  - MalletRig mirrors this logic, because the driver's own state is private.

### Interpretations and deviations
- **Resonators + frame mesh.** Rebuilt on range change and also when PlayHeight changes, because the legs reach the tracking floor and the resonators are clipped above it (GM-02). It's a discrete event (first placement, nudges) and allocation-free (reusable lists). The bars mesh is rebuilt only on range change (TECH-09).
- **Back rail.** It follows the accidentals' back ends, BackZ − 0.06, which taper with the range. So it's a slanted straight rail through the lowest and highest accidentals, extended to the rail ends.
- **Mesh channels.** UV0 is a Vector4 (u, v, faceWidth, faceHeight) in meters per face; NM_Bars draws the edge line from it. UV2 is `TEXCOORD1` (Unity's `mesh.uv2`) = (bar index, 0), with −1 for frame parts.
- **`BarSpec.CenterLocal`** is the center of the bar's top face, which is the strike WorldPos.
- **New named values in the configs.** These are numbers the PRD leaves implicit:
  - InstrumentConfig: ResonatorFloorClearance 0.10, ResonatorSides 12, the frame sizes, BarGlowStrikeBase/Scale 0.35/0.65, BarGlowDampedTau 0.08, BarEdgeWidth 0.0025, FrameColor, the mallet colors, MalletFlashTau 0.15, MalletKeyColorWeight 0.3, InitialKeyColor.
  - StrikeConfig: MinVelocity01 0.02.
  - AudioConfig: VoiceCount 32.
- **Phase 3 values used early.**
  - HueOffset is the constant 0 until ReactiveConfig exists.
  - InstrumentGlobals sets `_NM_KeyColor` once, to the starting KeyColor HSV(0, 0.85, 1), until ReactiveGlobals drives it.
- **`StrikeBus.Damped`** carries a `DampEvent` {Midi, BarIndex, Hand}, so the dead-stroke haptic reaches the right hand and the glow damps the right bar.
- **`InstrumentAnchor.Adjusted`** (Slide, HeightNudge, Recenter) drives the left-hand haptics.
  - The left stick click calls `Recenter()`, which gives the InstrumentSlide haptic (5.4). A system recenter stays silent.
  - A slide or nudge blocked at the clamp has no haptic.
- **Instrument visibility.** It stays hidden until the anchor's first placement, so it never shows at floor level.
- **Placeholder frame removed.** PlacementConfig's placeholder widths are gone, and slides clamp to InstrumentLayout. SetupPhase1 no longer builds PH_InstrumentFrame; SetupPhase2 removes it and PH_InstrumentFrameMat.
- **SetupRunner.** Run All generates the marimba samples if any is missing before SetupPhase2. SetupPhase2 itself fails loudly when a clip is missing.
- **Prediction.** `StrikeConfig.PredictionSeconds` is implemented with a per-mallet lockout of the predicted bar, and stays off (0) until the Phase 8 experiment.
- **Voice stealing.** A stolen voice stops at once (GM-09 gives no steal fade). Listen for clicks in Phase 8.
- **Generated WAVs are committed** (183 clips, 27 MB). Unity deletes orphaned `.meta` files, so the clips can't be git-ignored while the bank references them.

### Results
- Compile: 0 errors. EditMode: **91/91 passed**: the 66 Phase 2 tests the PRD lists, plus the 25 from Phases 0–1. They include `NoAllocations_1000Frames`, which uses Unity's `Is.Not.AllocatingGCMemory()`.
- Run All (Phases 0–2, with sample generation) runs cleanly. A second run leaves every file unchanged (idempotent).
- Render check (a temporary batch script, not committed) confirms:
  - NM_Bars draws the 52 bars with neon edges in their GM-12 pitch colors (C red, G orange, D yellow, E green, C# blue, A# magenta, F# cyan);
  - struck bars fill with color, and accidentals sit raised in the back row;
  - the resonators taper, the legs reach the floor, and the mallet head glows.

- Development APK (`NM_DEV_BUILD=1`): built with 0 errors (105 MB, 794 s). The Performance Testing build hook's temporary `Assets/Resources/PerformanceTestRun*.json` and `preloadedAssets` entries are removed again when a build completes; an interrupted build leaves them behind (delete them and revert `ProjectSettings.asset`).
- PICO Project Validation report: 1 warning, "Texture compression: ETC2 or ASTC". This is the known false alarm from Phase 1: the project-level Android format is ASTC, so the APK uses ASTC, but PICO's rule reads the machine-local build subtarget, which was reset. Don't apply its fix, which picks ETC2.
- Swan emulator run (Continue Anyway). Log:
  - no exceptions;
  - `First-run PlayHeight 0.957 m from eye height 1.650 m`;
  - `Scenario 'Scenario_SynthHorizon' loaded and active`.
- Emulator screenshot: the 52-bar marimba renders at hip height with neon pitch-colored edges, raised accidentals, resonators, rails and legs, low notes on the left. A mallet is visible near the camera, so the emulator reports a tracked controller pose.
- Run Project Validation's Fix only with Bootstrap open: on an Untitled scene it added an XR Origin, a `Camera0` tag and a `Teleport` interaction layer (cleaned up).

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator:
- [x] A 52-bar marimba with resonators sits at hip height, low notes on the left and accidentals raised in the back row.
- [ ] Human, editor steps: listen to PH_Marimba_36_S, 60_M and 96_H in the Inspector; open Bootstrap and check the mallet under each controller.

#### Deferred until Swan devkit
These need tracked controllers or hardware (no devkit yet, 2026-10-20) and don't block the next phases:
- [ ] Striking each bar plays its pitch from its side of the instrument (C4 against a tuner: ±5 cents).
- [ ] Soft taps are quiet and mellow; hard strikes are loud and bright; resting a mallet makes no sound.
- [ ] Fast single strokes never miss or double-trigger.
- [ ] A two-mallet roll on one bar sounds continuous; alternating thirds work.
- [ ] Accidentals can be hit at their front edge without triggering the natural below.
- [ ] Swinging up from under the instrument makes no sound.
- [ ] Resting a mallet on a ringing low bar damps it within about 0.2 s.
- [ ] Each strike buzzes the striking controller in proportion to how hard it was.
- [ ] Struck bars glow in their pitch color and fade; resonators glow faintly.
- [ ] Sliding the instrument and nudging its height never trigger notes.
- [ ] Snap turning mid-roll keeps the notes going without phantom hits.
- [ ] Sound feels simultaneous with the visual hit (note any lag here).
- Perf gate (90 Hz during a two-mallet roll; 0 B GC in InstrumentController, VoicePool and InstrumentGlobals; audio DSP ≤ 25%): needs Swan hardware (R17).

## Phase 3 — Reactive engine & Synth Horizon

### Interpretations and deviations
- **LooperConfig now.** LooperConfig exists from this phase, with only `LoopReactiveScale` and `LoopVisualScale` (GM-11, GM-13 and GM-16 already use them). Phase 7 adds the rest.
- **Newly named values.**
  - ReactiveConfig: `StartHue` 0, `MoodStart` 0.5, `IntensityTau` 1.0 (GM-17's "smoothed τ 1.0") and `HighOneShotMinMidi` 72 (the "midi ≥ 72" in GM-20 – GM-24).
  - DebugConfig: the debug panel's distance 1.6 m, azimuth −40°, height 1.4 m, 10 Hz refresh and FPS smoothing.
- **NM_NeonUnlit.**
  - A fourth emission source, `Line` (the palette line color), for the horizon band's "line color × (0.4 + safe × boost × 2)".
  - Extra properties: `_Lane`, `_IdleBreathPeriod`, `_WireWidth`, `_FillStrength` and `_RimPower`.
- **ScenarioRoot.** The registry holds one instance per type, so ScenarioRoot registers itself with its definition and reactor list, and reactors are reached through it. It registers in Awake, unregisters in OnDestroy, and applies its palette on enable. In Phase 3 Bootstrap also applies Synth Horizon at boot (`ReactiveGlobals._startScenario`).
- **Generated root.** It's rebuilt from the layout by updating objects in place by name and deleting anything else, instead of destroying and recreating them. A rerun then leaves the scene file byte-identical (TECH-06).
- **Mountains.**
  - All 12 cones are one combined mesh (lane in UV2), so they're one draw call. Each gets a seeded yaw.
  - In "22 + 8 × (i mod 3)", i is the ring (fifths) index.
  - They're lane elements per GM-20, although the tallest subtend about 15° vertically. Their fill follows visible lane energy, which saturates under a roll, so it doesn't strobe; this is flagged for the device check.
- **Horizon band.** Its center is at y = 0.5 (0.2 – 0.8 m).
- **Lasers.**
  - 8 quads, 1.2 × 300 m, pivoting at their base 10 m behind the sun, rolled −35° … +35°, each with its own sweep phase.
  - Peak sweep speed is 3.1°/s. XR-06's 2°/s limit is for rings around the player.
- **Shooting stars.**
  - Their direction starts from the instrument anchor's yaw, the way the player faced at placement.
  - "Down-sideways" is 0.8 toward the struck side plus 0.6 down.
  - Trails last 0.25 s and taper from 0.6 m to 0.
- **Debug panel.** It sits under Camera Offset, so it turns with snap turn, at 1.4 m high.
- **KeyColor ownership.** `_NM_KeyColor` is written only by ReactiveGlobals, and `InstrumentConfig.InitialKeyColor` is gone. InstrumentGlobals reads `HueOffset` and `LoopVisualScale` from the registry.
- **Surge haptic.** HapticsService plays `FeedbackConfig.SurgeStart` on both hands when a Surge starts (XR-11).
- **Time.** Reactive time (frozen on pause) drives ripples, sweeps and the sun's breath. Ambient time drives the shaders' idle breathing.
- **Clearance.** Floors (deck, ground) are exempt from the 2.5 m rule; the GM-20 ground plane spans the origin by design.
- **Stars.** About 12% of the 2° cells × StarDensity hold a star, 0.05 cell in radius. They're antialiased with the grid's derivative to avoid seams at cell edges.
- **Palette color space.** PaletteBlender blends in gamma (authoring) space, and the globals are pushed as linear.

### Results
- Compile: 0 errors. EditMode: **132/132 passed**: 41 new ones plus the 91 from Phases 0–2.
  - New: ReactiveState 6, HarmonyAnalyzer 5, KeyColor 3, Mood 2, FlashLimiter 4, RippleBuffer 3, DensityMeter 2, SurgeMeter 6, IdleTracker 2, PaletteBlender 2, SynthHorizonLayout 2, MeshGen 4.
  - The GM-15 flash proofs pass at every reactivity level with the starting SafeSmoothing values, so none had to be raised.
- Run All (Phases 0–3) runs cleanly, and a second run leaves every file unchanged.
- Render check (a temporary batch script, not committed), from the play position, confirms:
  - the mountain ring in circle-of-fifths order (C ahead, G 30° right, F 30° left) with lane-colored wire edges and energy fills;
  - the grid ground with ripple rings;
  - the sun's Mood gradient and cut bands;
  - stars, and the Surge lasers fanned behind the sun.
- Development APK (`NM_DEV_BUILD=1`): built with 0 errors (105 MB, 1508 s). No build leftovers.
- PICO Project Validation report: only the known "Texture compression: ETC2 or ASTC" false alarm (see Phase 2).
- Swan emulator run (Continue Anyway). Log:
  - no exceptions;
  - `First-run PlayHeight 1.067 m from eye height 1.840 m`;
  - `Scenario 'Scenario_SynthHorizon' loaded and active`.
- Emulator screenshot: Synth Horizon renders around the marimba. You can see the wire mountains in their lane colors, the sun with its cut bands, the grid ground with Idle-dimmed lines and the dev debug panel ("Chord C · Mood 0.50 · Idle 1.00 · Surge ready").
- **Emulator frame rate is not representative.** The PICO metrics show 2–3 FPS. The app's own frame takes about 19–33 ms CPU and 18 ms GPU, and the runtime reports `Stuck` frames. The PICO system's own home environment (`com.pico.spatial.runtime`) logs the same 2–3 FPS in this emulator (`-gpu angle_indirect`), so the bottleneck is the emulator. Performance is judged on Swan hardware (R17).

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator, without controllers:
- [x] The new shaders (NM_NeonUnlit wire/fill, NM_RippleSurface grid, NM_NeonSky, NM_Sun) render, with no pink or black materials, in the captured eye.
- [x] With no playing, Idle rises to 1 and the debug panel updates (dev build).
- [ ] Human, in the emulator: check both eyes (the capture shows one eye), and look around: the mountain ring with C straight ahead and G 30° to the right, the sun on the horizon, the grid.

#### Deferred until Swan devkit
These need strikes from tracked controllers or real hardware, and they don't block the next phases:
- [ ] Each note flares its mountain; a C major scale lights a contiguous arc of mountains from F around to B.
- [ ] Ripples run across the grid from under the struck bar: low notes from the left, high from the right.
- [ ] A held C major chord warms the sky; A minor cools it within a few seconds; the debug panel names the chords.
- [ ] Low notes pulse the sun; high notes (C5 and up) shoot stars in the direction of the bar.
- [ ] A fast roll on one note doesn't strobe the sky or ground.
- [ ] 10–20 s of dense playing triggers the laser Surge, and holding both grips (dev) forces it, with both controllers buzzing; the camera never moves.
- [ ] After 8 s of silence the world dims into slow breathing; the first note brings it back.
- [ ] Nothing in the scene scrolls or spins around you.
- Perf gate (90 Hz during a Surge with dense playing; ≤ 120 draw calls; 0 B GC in ReactiveGlobals and the spawners): needs Swan hardware (R17).

## Phase 4 — Scenario switching, ambience & reverb; Abyss and Crystal Cavern

### Interpretations and deviations
- **Available scenarios.** ScenarioSwitcher cycles only through the scenarios whose scenes are in this build: Synth Horizon, Abyss and Crystal Cavern until Phase 5 adds Selva and Celestial. ScenarioService finds them with `Application.CanStreamedLevelBeLoaded`.
- **Boot.** The first scenario loads behind a black fade, with no fade-out or unload, then fades in and shows its title card. GameBootstrap no longer loads a scene itself. Until Phase 6 restores the saved scenario, `ScenarioService._bootScenario` is Synth Horizon.
- **Transition.** `IScenarioTransition` sits beside `IScenarioLoader`, so the GM-25 sequence (fade, unload, load, apply, fade, title) is plain C# and fully tested with one fake.
- **Newly named values.**
  - AudioConfig: `AmbienceCrossfadeSeconds` 0.5, `PauseAmbienceDuckDb` −12, `AmbienceDuckFadeSeconds` 0.3, `ReverbZoneMinDistance` 50, `ReverbZoneMaxDistance` 60.
  - New UIConfig: the UI-09 title card values, plus a placeholder font size and color until UITheme (Phase 6).
- **Ambience.**
  - The beds are dry (`reverbZoneMix` 0), and only the instrument voices go through the reverb zone.
  - Crossfades are equal-power.
  - All five definitions get their clips, not only the three Phase 4 worlds.
- **Loop seams.** Within ±5 ms of the nominal length, the generator picks the loop end where neighboring samples are closest, so the loops are 12 s (Celestial 16 s) ± 5 ms. Every bed's seam step is under 0.01.
- **Deck.** Abyss and Crystal Cavern have no separate GM-19 deck: their seabed and floor at y = 0 carry the ripples, so they serve as the deck.
- **Abyss.**
  - Each jelly is its own mesh with its lane in UV2, sharing one material: 12 draws with the SRP Batcher.
  - All 48 kelp ribbons are one mesh. Sway and the rising glow band run in NM_NeonUnlit, with the band in the key color (lane 13's color).
  - The whale's side stripe is a slightly larger lathe band over the body's middle, glowing in the palette line color with the Low safe register.
  - The seabed Surge sparkle is a layer of NM_RippleSurface, not a separate mesh.
  - Light shafts are flipped so they fade toward the bottom.
- **Crystal Cavern.**
  - Each cluster is its own object so SurgeScale grows it in place.
  - Glints are a 32-particle pool with a 0 → 1 → 0 size curve (one draw call) instead of 32 quad objects.
  - Cluster "i" is the ring (fifths) index.
  - Vein width is 0.035 of a 1.5 m cell. At 0.06 the veins buried the crystals in the render check.
  - The column runs from the floor to the dome surface above it, about 21 m.
- **Shaders.**
  - NM_NeonUnlit gained sway, a rising glow band, an idle glow floor and idle shimmer.
  - NM_Glow gained Round, Star and Flat shapes and a palette line-color source.
  - NM_RippleSurface gained a line base level and the Surge sparkle.
- **Shared code.** `InstrumentAnchor.LateralFraction` (which side of the instrument a strike is on) is shared by the shooting stars, plankton and glints. The scene-building helpers moved to `ScenarioSetupUtils`, and SetupPhase3 delegates to them with the same asset paths.

### Results
- Compile: 0 errors. EditMode: **155/155 passed**: 21 new plus 2 new scene-wiring cases.
  - New: ScenarioSwitcher 6, HoldButton 2, AbyssLayout 3, CrystalCavernLayout 3, JellyRise 2, AmbienceGenerator 2, MeshGen 3.
  - The new scene-wiring cases cover Abyss and Crystal Cavern.
- Run All (Phases 0–4, with ambience generation) runs cleanly, and a second run leaves every file unchanged, particle systems included.
- Render check (a temporary batch script, not committed):
  - Abyss: jellyfish in lane colors, kelp with the key-colored glow band, light shafts, and the manta in the Surge view.
  - Crystal Cavern: the veined dome, crystal clusters in fifths order, stalactites filling from their tips, and the Surge column.
- Development APK (`NM_DEV_BUILD=1`): built with 0 errors (105 MB, 1653 s). No build leftovers.
- PICO Project Validation report: only the known "Texture compression: ETC2 or ASTC" false alarm (see Phase 2).
- Swan emulator run (Continue Anyway). Log:
  - no exceptions;
  - the boot goes through ScenarioService: `Scenario 'Scenario_SynthHorizon' loaded and active` comes from SceneScenarioLoader;
  - `First-run PlayHeight 0.957 m from eye height 1.650 m`.
- Emulator screenshot: Synth Horizon around the marimba after the boot fade.
- The emulator quit once during the 27-minute build and was restarted from its terminal tab.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator, without controllers:
- [x] Boot fades in from black into Synth Horizon through ScenarioService, with no exceptions.
- [ ] Human, in the emulator: the "Synth Horizon" title card appears right after the boot fade, and the ambience bed is audible.
- [ ] Human, editor steps: listen to the 5 PH_Amb beds; open Scenario_Abyss and Scenario_CrystalCavern and look over the layouts.

#### Deferred until Swan devkit
Switching needs held B/Y buttons, and the world reactions need strikes:
- [ ] Holding B for about half a second fades to Abyss with the title card; holding Y goes back; a quick tap does nothing.
- [ ] The marimba sounds spacious in Synth Horizon, longer and darker in Abyss, and cave-like in the Cavern.
- [ ] Each world's ambience crossfades on switch with no click.
- [ ] Abyss: jellyfish pulse and rise with their notes; kelp glows with the mid register; plankton bursts on high notes; the whale glows with the bass; a Surge lights the seabed and a manta passes overhead.
- [ ] Cavern: crystal clusters glow in circle-of-fifths order; high notes sparkle on that note's cluster; veins pulse with the bass; a Surge grows the crystals and raises a light column.
- [ ] Notes keep sounding during the fade, and a switch takes under 1.5 s.
- [ ] Nothing rotates around you faster than the slow whale orbit.
- Perf gate (90 Hz in each world during a Surge; ≤ 120 draw calls; ≤ 800 particles; switch ≤ 1.5 s): needs Swan hardware (R17).

## Phase 5 — Selva Neón & Celestial Observatory

### Interpretations and deviations
- **"i" in the GM-23/GM-24 formulas** is the ring (circle-of-fifths) index, as in Phase 4: stele motif = ring mod 4; orb radius and height follow the ring index.
- **Selva deck.** GM-19's deck (disc r 2.0, grid cell 0.5) sits on the sand ground, which is 5 mm lower so the two never z-fight.
- **Treeline.**
  - Seeded with a 4 m minimum spacing.
  - Kept out of a ±14° sightline toward the temple and out of the pyramid's footprint plus 6 m, so the temple stays in view (the human editor step).
  - All 64 trees are one mesh: one draw call.
- **Pyramid tier edges.** "Fill bottom to top with safe × boost × 2.5" is read as the fill level.
  - New NM_NeonUnlit `_FillScale` (2.5) sets that level. `_FillGate` lights the energy part only inside the fill, so the lit edges glow at 0.08 + 2.5 × safe × boost in the line color.
  - The temple's edges are included, and all edges are one mesh stamped bottom (0) to roof (1).
- **Steles.**
  - The 12 slabs are one mesh, and the motifs another, each motif stamped with its stele's lane.
  - Motif quads sit 1 cm in front of the face. Grid cell (0, 0) is the face's bottom-left as seen from the player.
  - Idle: the motif material breathes at 0.1 Hz.
- **Fireflies.** "One persistent ParticleSystem, 220 particles" is read as a steady population, so the 0.2 m/s noise drift never carries them away:
  - each firefly lives 8 s, fading in and out;
  - it respawns at one of 220 seeded points: the vertices of `PH_Selva_FireflyPoints`, emitted by the Mesh shape in Vertex mode, with no script;
  - NM_Glow's new `_LaneBase` gives brightness 0.4 + lane 13 energy, in the palette line color.
- **Flowers.**
  - Flower (midi − 72) mod 24 always has pitch class index mod 12, so each flower is lane-stamped and glows in the note's color without per-object colors.
  - The 24 flower objects share 12 meshes and one material, and FlowerBloom scales them. The index walks clockwise around the deck.
  - BloomTimeline (plain C#): a retrigger while opening or open restarts the hold; while closing, it reopens from where it is.
- **Jaguar constellation.**
  - The line is 0.3 m wide, as specified. The star quads are 3 m (the size is unspecified; 1.8 m read too faint in the render check).
  - While drawing, the moving tip slides along the current segment.
- **Celestial platform.**
  - The top disc carries the Plain ripple surface. The side and underside are a separate dark mesh.
  - Rim torus (tube 0.04) and railing torus (r 2.45, tube 0.03, at 1.0 m).
  - **8 thin posts were added** so the railing reads as attached and solid underfoot (not in GM-24).
- **Celestial sky.** New NM_NeonSky `_Mirror` repeats the gradient and the stars below the horizon, since nothing but the sky lies below the platform.
- **Orbs.**
  - The 12 spheres are one mesh and the 12 rings another.
  - Rings are tilted 20° about the horizontal axis across the line of sight, so they open toward the player.
  - "Emission banding" is 6 latitude stripes (new NM_NeonUnlit `_StripeCount`, gaps at 25%). Idle breath is 0.1 Hz.
  - **Flash note for Phase 8:** the largest orbs (r 1.75 at 18 m) subtend about 11°, just over the 10° large-element line. They keep GM-24's lane drive, and the stripes keep the lit area to about half the disc.
- **Halos.**
  - Billboard particles from a pool of 12, drawn by NM_Glow's new Ring shape.
  - The size curve takes them from 1× to 3× the orb radius, and the color curve fades them out over 1.2 s.
  - At SurgeStarted the pool is cleared so all 12 orbs fire.
- **Constellation stars.** 48 persistent particles in one draw. StarFlareSet rewrites sizes and colors only while a flare is live; the flare levels are plain C# (`StarFlareState`).
- **Aurora.**
  - The vertex wave runs in NM_Glow (new `_WaveAmplitude`/`_WaveHz`/`_WaveCycles`) on the ambient-time global, so the PRD's optional `AuroraWave.cs` isn't needed.
  - Brightness uses NM_Glow's new safe-register scale, 0.3 + safe × boost × 2 on Mid.
  - Four arcs, 90° apart ±20°, with soft top, bottom and ends.
- **Nebulae and galaxy.**
  - NM_Nebula tints between the palette line color and the KeyColor.
  - The three nebula quads aren't static-batched, because the shader seeds its noise with each object's position.
  - The galaxy is NM_Nebula's spiral mode, 400 m away (the distance is unspecified).
- **Shared sky fix.** Stars near the zenith were streaked and crowded: azimuth cells narrow by cos(elevation). Celestial's upward views exposed it. NM_NeonSky now thins them by that factor and measures the star disc in true angle. This changes every sky, near the zenith only.
- **Reverb and ambience.** Selva (Forest) and Celestial (Concerthall) already had their presets (Phase 3) and beds (Phase 4). SetupPhase5 checks them and fixes them if needed.
- **SetupRunner** needed no change: it already runs every SetupPhaseN. **Build scenes** are Bootstrap plus the five worlds in ScenarioId order (indices 1–5), now checked by a test.
- **Budgets.** Neither world needed the R12 fallback (halving the treeline):
  - Selva: about 21k environment triangles and 35 draws (24 of them flowers, SRP-batched).
  - Celestial: about 23k triangles and 13 draws.

### Results
- Compile: 0 errors. EditMode: **173/173 passed**, 18 of them new:
  - MeshGen 2, SelvaLayout 5, BloomTimeline 2, FlowerIndex 1, CelestialLayout 3, StarFlareSet 2;
  - scene wiring for Selva and Celestial, and the build-scene order.
- Run All (Phases 0–5) runs cleanly, and a second run leaves every file unchanged.
- Render check (a temporary batch script, not committed):
  - Selva: steles with their motifs in lane colors, the temple straight ahead past the C stele, tier edges half filled, the treeline's KeyColor rims, fireflies, open and closed flowers, and the jaguar constellation in the Surge view.
  - Celestial: the floating platform with rim and railing and stars below the horizon, striped orbs with tilted rings, halos, nebulae, the aurora, and the spiral galaxy in the Surge view.
  - Edit-mode particles need SetParticles to show, so the halos and flared stars were placed by hand for the check.
- Development APK (`NM_DEV_BUILD=1`): built with 0 errors (105 MB, 1676 s). No build leftovers.
- PICO Project Validation report: only the known "Texture compression: ETC2 or ASTC" false alarm (see Phase 2).
- Swan emulator run. Log:
  - no exceptions;
  - `Scenario 'Scenario_SynthHorizon' loaded and active`;
  - `First-run PlayHeight 0.600 m from eye height 1.035 m` (the emulator's head pose was lower this time).
- Emulator screenshot: Synth Horizon with the marimba in view. Selva and Celestial need B/Y switching to reach, so on the device they wait for controllers.
- The Unity Editor's AI-assistant relay crashed during the phase, and the Editor then sat blocked for 30 minutes on its close request. It was force-quit with only an empty, unmodified scene open; nothing was lost.
- The branch switch to the old `main` had rewritten Phase 4 assets with different line endings. Staging normalized them, and no content changed.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator, without controllers:
- [x] The build with all five worlds boots through ScenarioService into Synth Horizon with no exceptions.
- [ ] Human, editor steps: open Scenario_Selva and confirm the temple sits straight ahead past the steles; open Scenario_Celestial and confirm the platform floats with nothing beneath it; run Project Validation (expect only the ETC2/ASTC false alarm).

#### Deferred until Swan devkit
Reaching Selva and Celestial needs held B/Y buttons, and their reactions need strikes:
- [ ] B/Y cycles through all 5 worlds in order and wraps.
- [ ] Selva: steles light their motifs per note; the temple's edges climb with the bass; fireflies brighten with the mid register; flowers around the deck open on high notes; a Surge draws the jaguar constellation above the temple.
- [ ] Celestial: the platform feels solid underfoot (no vertigo); orbs glow and throw halos on hard hits; the aurora brightens with the mid register; nebulae swell with the bass; high notes flare stars; a Surge reveals the galaxy.
- [ ] Forest reverb in Selva and concert-hall reverb in Celestial are audible.
- [ ] Nothing strobes on fast rolls in either world. Watch the largest Celestial orbs (see the flash note above).
- Perf gate (90 Hz, ≤ 120 draw calls and ≤ 250k environment triangles in Selva and Celestial during a Surge): needs Swan hardware (R17). The R12 fallback (halving the treeline) is ready if Selva misses 90 Hz.

## Phase 6 — Menus, options, practice aids & persistence

### Interpretations and deviations
- **Persistence.**
  - `SettingsData` has every 5.6 field plus `ReactiveDebug` (dev builds only, default off), so the Options debug toggle persists like the other settings.
  - First-run values and clamping live in `SettingsRules` (CreateDefaults, Sanitize, the grid snaps), not a `SettingsDefaults` class.
  - A loaded file is laid over the defaults (`JsonUtility.FromJsonOverwrite`), so fields missing from an older file keep their defaults. Every loaded value is then clamped and snapped.
  - Writes go to a flushed `.tmp`, then `File.Replace` (or `File.Move` for the first save). If the main file is missing, a leftover `.tmp` is recovered. Storage errors are logged, never thrown into gameplay.
  - SaveService: a setting change saves after a 0.5 s debounce (`PerformanceConfig.SaveDebounceSeconds`), so a run of stepper presses writes once. A scenario switch, pause or quit saves at once (Android can suspend the app right after a pause). The periodic save runs every 60 s while playing, only if TotalNotes changed.
  - `PersistenceDriver` (on GameServices) ticks the SaveService and forwards strikes, pauses, scenario changes and Surges to ProgressService. TotalNotes counts live strikes only.
  - **LooperConfig BPM fields** (default 100, 50–200 in steps of 5) were added now, because `BpmLast` is in SettingsData; Phase 7 uses them.
- **Systems follow the settings.** Each reads SettingsModel in Awake (falling back to its config when there's no registry entry, as in tests) and follows `SettingsModel.Changed`.
  - InstrumentAnchor applies PlayHeight and Distance; a Distance change moves the instrument along its last placement yaw.
  - Nudges (Phase 1 thumbstick) now write `settings.PlayHeight`, so they persist too.
  - A Mallet angle change resets the strike samples, so the angle jump never reads as a swing.
- **RangeChangeTests** uses the existing InstrumentLayout and placement classes (rebuild, then re-clamp the slide). No separate `RangeChange` class was needed.
- **Test name `Solfege_FSharpUsesFaSharp`**: C# identifiers can't contain `#` (PRD: `Solfege_F#UsesFa#`).
- **Label atlas.** LabelAtlasBaker composes the 24 labels on the CPU from a temporary dynamic TMP font asset, not a camera render. This works in `-nographics` batch mode and writes the same file every time.
  - Imported as a single-channel alpha texture without mipmaps, not a sprite atlas (NM_BarLabels samples it directly).
  - Wide labels shrink to fit their cell (94% of its width).
- **Bar labels** are one mesh and one draw call: a flat quad per bar, 3 cm from the front edge, 18 mm cap height, with UV2.x carrying the bar index for the highlight. The values are in InstrumentConfig.
- **UI kit.**
  - Prefabs are `Prefabs/UI/{SafetyPanel, CalibrationPanel, ScenarioSelectPanel, PauseMenu, OptionsPanel, Notice, TitleCard}.prefab`. The PRD's inventory names some without "Panel". They aren't placeholder art, so there's no PH_ prefix. The sprites, label atlas and UI sound keep PH_.
  - `PH_UI_Ring` (the calibration hold ring) replaces the inventory's `PH_UI_Circle`. A filled circle is the rounded sprite at full radius.
  - **Seam fix:** stacked rounded shapes (panel base, frame and fill; button ring, base and face; notice frame and fill; toggle knob) get corner radii 1 mm apart (`UITheme.SliceSeparation`). When two 9-slice images' edges coincide exactly, 4× MSAA left hairline seams; the render check found them.
  - `UiButtonVisual` serializes its selected state, so a prefab stores the selection it shows.
  - **Options tabs are title case** ("Instrument", …). "INSTRUMENT" in capitals is wider than a 180 mm tab at LabelFontSize 28.
  - Options has a **Back** button (top left). It returns to the pause menu at the same pose.
  - World-tile names share one font size (22 mm): the largest at which the longest word, "Bioluminescent", fits the tile.
- **Flow (GameFlow + PanelRouter).**
  - The first launch goes Safety → Calibrate → Play, with the world-select panel on entering Play. Later launches boot straight into Play in LastScenario.
  - If safety was accepted but calibration never finished, the next launch resumes at Calibrate.
  - In Safety and Calibrate the instrument is hidden and strikes are off. PlayInputRouter (moves, nudges) and ScenarioQuickSwitch act only in Play while not paused.
  - **Calibration reveal:** a completed 1 s hold shows the bars at the new height, with strikes still off, so the player sees where they landed before pressing Done. This is the reading of "bars appear there".
  - The pause menu overlays any state. Options replaces it at the same pose.
  - Pause actions:
    - Worlds resumes and opens the select panel.
    - Adjust Instrument resumes into Calibrate.
    - Re-center stays paused and shows the notice.
    - Quit saves first.
  - The pause menu is re-placed in front of the head when the app regains focus after the PICO system menu.
  - The title card shows only in Play, so it never covers the safety or calibration panels.
- **Notices.** The 1.5 s lifetime includes the 0.2 s fade in and out. Text is formatted with TMP `SetText`, so posting a notice allocates nothing.
- **UI press feedback.**
  - PH_UiPress plays on a 2D source with ignoreListenerPause, at the Master gain only: AUD-04 has no UI category.
  - The UiPress haptic goes to the hand that pressed, taken from the XRI tracked-device event's interactor handedness.
- **Ray line (XR-13).** XRI's CurveVisualController has no "only on UI" option. New `UiRayLineGate` shows each controller's line only while its ray ends on UI.
- **SceneWiringTests** now skips serialized fields inherited from Unity's own components (`m_…`, e.g. UiButton's `m_Navigation`). Those are optional by design; project fields are `_camelCase`.

### Results
- Compile: 0 errors. EditMode: **208/208 passed**, 35 of them new:
  - SaveSerializer 4, SettingsModel 2, SaveService 4, ProgressService 3;
  - ScaleMath 3, BarLabelMeshBuilder 4, RangeChange 1;
  - CalibrationModel 3, NoticeQueue 2, GameFlow 3, ButtonStateModel 3, PanelPlacement 2;
  - UiPrefabTests 1 (a regression test from the render check).
- Run All (Phases 0–6) runs cleanly, and a second run leaves every file unchanged, prefabs included.
- Render check (a temporary batch script, not committed). Every panel prefab was rendered in front of a camera, plus the bars with labels and a C major pentatonic highlight.
  - Safety, Calibration, Pause, Notice and the title card looked right.
  - It found the Options pages overlapping in the prefab, wrapped tab and segment labels, "Bioluminescent" broken mid-word, the MSAA seams, and a segment selection that didn't redraw. All of these are fixed and re-rendered.
  - Letters and solfège read on both rows, and out-of-scale bars and labels are dimmed.
- Development APK (`NM_DEV_BUILD=1`): built with 0 errors (105 MB, 1051 s). No build leftovers.
- PICO Project Validation report: only the known "Texture compression: ETC2 or ASTC" false alarm (see Phase 2).
- Swan emulator run, first launch after `pm clear`:
  - The launch needs the emulator's virtual controllers connected (or "Continue Anyway"): PICO holds controller-only apps (`ControllerOnly`) until then.
  - Log: `Save Missing` (expected on a first launch), `First-run PlayHeight 0.957 m from eye height 1.650 m`, `Scenario 'Scenario_SynthHorizon' loaded and active`. No managed exceptions.
  - Screenshot: Synth Horizon with the "Before you play" safety panel, its body text and both buttons.
  - `neonmarimba_save_v1.json` (836 bytes) was written under `/sdcard/Android/data/com.uaybalam.marimba/files/` right after the first-run height was set.
  - **Known issue (PICO SDK):** Unity's crash handler logged native SIGSEGV reports from `libPxrPlatform.so` (`SysActivity_NativeLogLevelChange` calling into IL2CPP) on PICO log-level events. They weren't fatal: the process kept running and loaded the world after them. Watch for it on hardware; it's inside the PICO platform library, not project code.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator, without controllers:
- [x] A first launch with cleared data boots into Synth Horizon and shows the safety panel, with no managed exceptions.
- [x] The save file is created under `/sdcard/Android/data/com.uaybalam.marimba/files/`.
- [ ] Human, editor steps: open Bootstrap and check each panel prefab in the Scene view (under `UI`); run Project Validation (expect only the ETC2/ASTC false alarm).

#### Deferred until Swan devkit
Every panel button needs a controller ray or a mallet poke, and calibration needs A:
- [ ] First launch: the safety panel (with the flashing-light warning) → calibration → hold A with the mallets at a comfortable height → bars appear there → the world-select panel.
- [ ] Relaunching skips safety and calibration and opens the last world.
- [ ] Pause → Worlds switches; Adjust Instrument recalibrates; Re-center works; Quit exits.
- [ ] Options: Range rebuilds the instrument live; Mallets Hard sounds brighter; Mallet angle changes the mallet pitch; labels show letters, then solfège, on the bars; scale highlight dims the bars outside C major pentatonic.
- [ ] Reactivity Calm visibly softens reactions; Vivid intensifies them without strobing large areas.
- [ ] Volume steppers and the Reverb and Haptics toggles apply instantly; seated mode works.
- [ ] Everything persists after quitting from the PICO menu, and the save exists under `/sdcard/Android/data/com.uaybalam.marimba/files/`.
- [ ] Only notices follow the head. The controller ray line shows only when pointing at a panel; buttons click and buzz the pressing hand.
- Perf gate (≤ 120 draw calls with Options open in Selva; the label mesh is one draw call; saving causes no visible hitch): needs Swan hardware (R17).

## Between phases — project structure (2026-10-22)
- **Folders.** At the human's request, the project's folders moved from `Assets/_Project/` to `Assets/`: Art, Audio, Config, Input, Prefabs, Scripts, Shaders and Tests. The scenes joined the template's `Assets/Scenes/` (next to its unused SampleScene).
  - Every file moved with its .meta file, so all GUIDs and references are unchanged (1,220 renames, no content changes).
  - The path constants in the setup scripts, generators and tests now use `Assets/…`, and Run All rewrote the Build Settings paths.
  - Earlier sections of this file keep the old `_Project` paths.
- **Start scene.** `E/BootstrapSceneStartup.cs` makes Play always start from Bootstrap (`EditorSceneManager.playModeStartScene`), whatever scene is open, because the scenario scenes need its services. An Editor that opens on an empty Untitled scene opens Bootstrap instead (once per session, never in batch mode).
- **Onboarding.** `README.md`, `docs/SETUP.md` (prerequisites, first build, the PICO Emulator, daily commands, the Claude Code and MCP setup, known pitfalls) and `scripts/check-setup.ps1` (a read-only prerequisite check; all required items pass on the development machine). `docs/SIGNING.md` now points the release keystore at Phase 13.
- **Results.** Compile: 0 errors. EditMode: **209/209 passed** (new: `SceneWiringTests.EditorStartScene_IsBuildScene0`). Run All runs cleanly, and a second run leaves every file unchanged.

## Phase 7 — Selva-only build, reactive channels & art pipeline

### Art toolchain (task 6)
- Blender **5.2.3 LTS** at `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`; the human installed it and the Blender Lab "Blender MCP" add-on **1.0.3** (auto-start off; localhost:9876).
- `.mcp.json` gains the `blender` server: `uvx --from "git+https://projects.blender.org/lab/blender_mcp.git@v1.0.3#subdirectory=mcp" blender-mcp`, with `BLENDER_PATH` for the `*_for_cli` tools. Tag **v1.0.3** (commit 2cea8d5), server package 1.0.3, MCP protocol 2025-06-18.
- Verified by a stdio handshake: the server starts and lists **26 tools**: execute_blender_code(_for_cli), get_blendfile_summary_{datablocks, missing_files, of_linked_libraries, path_info, usage_guess}(_for_cli), get_object_detail_summary, get_objects_summary, get_python_api_docs, get_screenshot_of_area_as_image, get_screenshot_of_window_as_image, get_screenshot_of_window_as_json, jump_to_tab_by_name, jump_to_tab_by_space_type, jump_to_view3d_object_by_name, jump_to_view3d_object_data_by_name, render_thumbnail_to_path, render_viewport_to_path, search_api_docs, search_manual_docs.
- Claude Code loads `.mcp.json` servers at startup, so the `blender` tools appear after the next restart. This phase checked the bpy APIs through the same server's `get_python_api_docs` / `search_api_docs` (called over stdio).
- `docs/ART_PIPELINE.md` (setup, MCP use, layout, commands, rules); CLAUDE.md records the Blender path and the build command; `.gitignore` adds `*.blend`, `*.blend1`, `ArtSource/Blender/renders/` and `__pycache__/`.

### Confirmed APIs
- **bpy (Blender MCP API docs):** `bpy.ops.export_scene.fbx` (use_selection, object_types, apply_unit_scale, apply_scale_options, bake_space_transform, axis_forward/up, mesh_smooth_type, use_tspace, add_leaf_bones, bake_anim, path_mode, use_metadata), `bpy.ops.object.bake` (type, margin, use_clear, normal_space, target), `bpy.ops.wm.read_factory_settings(use_empty)`, `bpy.ops.uv.smart_project`, `bpy.ops.uv.lightmap_pack`, `bpy.ops.object.mode_set`, `BlendDataImages.new(…, is_data)`, `Image.save/pixels/filepath_raw/file_format`, `UVLoopLayers.new`, `bmesh.ops.create_cube/bevel/inset_individual/translate`, `BMesh.to_mesh`, `BMFaceSeq.new`, the shader node classes used, and `view_layer.objects.active`.
  - **`Material.use_nodes` is deprecated in 5.0** (always true; setting it does nothing), so the scripts don't touch it.
  - Not in the bundled reference (add-on and inherited members), so checked by running Blender: `scene.cycles.{samples, device, seed, use_denoising}`, `Object.select_set`, socket names (5.x renamed Noise `Fac` to `Factor`).
- **URP 17.0.4 (installed source):** `SampleLightmap(float2, half3)`, `SampleSHVertex/SampleSHPixel`, `GlossyEnvironmentReflection(half3, half, half)`, `MetaInput` / `MetaVertexPosition` / `MetaFragment`, `UnpackNormalScale`.

### Interpretations and deviations
- **One shipping world (task 1).** `ScenarioDefinition.Shipping` is set by SetupPhase3's definitions (only Selva). ScenarioService offers only shipping scenarios whose scenes are in the build, and boots Selva (`_bootScenario` wired by SetupPhase7). GameBootstrap passes `catalog.ShippingCount > 1` to GameFlow, so the first-run world select is skipped; PauseMenuView hides Worlds; ScenarioQuickSwitch does nothing with fewer than two worlds.
- **Selva Neón removed.** Its runtime code, its three mesh builders (trees, motifs, petals; nothing else used them), its tests and its 34 PH_Selva_ meshes and materials (SetupPhase7 deletes them). SetupPhase5 now builds only Celestial and no longer sets the build scenes.
- **Gray box.** SetupPhase7 builds `PH_Lacandona_*`: a hex deck (NM_RippleSurface Hex mode: 0.8 m tiles, teal seams on safe presence, an amber hazard rim on safe onset), a ground annulus to 40 m, the sky dome, 24 chromatic heliconia markers, and dark rim-lit blocks for the speakers, lamps, signs, ceibas, temple (magenta edges on the safe Low register) and mandala. Lantern pods, understory, skyline, fireflies and lianas have no fixed demo positions and come with Phase 10.
- **NM_Sky** is a placeholder gradient: palette horizon to top, a haze band in the fog colour, the ground colour below the horizon. The demo's sky texture and stars come in Phase 10.
- **Chromatic colours.** `PitchColorMap.Hue = pc × 30°`; the KeyColor tests now use chromatic hues (G 210°; the shortest-arc test goes B 330° → C♯ 30°).
- **Channels (GM-13b).** Onset on a loop strike is LoopReactiveScale (0.6) rather than 1, so a loop strike scales every channel by 0.6 (LoopStrike_Scaled0_6). rms rises with τ 1/12 s and falls with τ 0.20 (the PRD; the demo's strike fallback uses 1/12 both ways).
- **PRD test name fixed:** `C4_FundamentalInMid…` became `C4_FundamentalInLowMid_PartialsInPresenceAndBrilliance`. C4 is 261.6 Hz, in the lowmid band (200–330 Hz), with the demo's standard MIDI tuning. Mirrored into the external engineering PRD; the product PRD and mockups don't name tests.
- **Fog and key light.** `SelvaConfig` (named in GM-20) holds the fog (#090B0B, density 0.012, 25 % toward the horizon) and the key light (the cyan overhead fill at (0, 5.5, −0.5), intensity 1). NM_Lit tints the key's specular with the palette line colour (cyan in minor).
- **Charleo.** As specified. Note that k ≤ 1, so T60_b never reaches the 0.15 s floor (the highest notes get 0.30 s).
- **NM_Lit.** Phase 7 implements the static (`_NM_LIGHTMAP` + a baked lightmap) and probe paths, GGX from the reflection probe and `_NM_KeyLight`, the demo's reactive emission (x = min(1, v)^1.4; idle → peak × 0.45) and albedo tint, pitch-class dimming by `_NM_ScaleMask`, exp² fog, instancing and a Meta pass for the Phase 10 bake. `_NM_ALPHACLIP`, `_NM_WIND` and `_NM_INLAY` come with the phases that need them (10 and 9).
- **Until Phase 10's bake**, Scenario_Selva's ambient is a Trilight (sky #1A0B2E, equator #0E2A2A, ground #070D13) so probe-lit NM_Lit objects aren't black.
- **Reactive material table.** `Config/ReactiveMaterialTable.asset` is seeded once from `ArtSource/reactive_groups.json`: the demo's 81 `AR_*` groups, extracted from its glTF material extras (channel, emissive colour and strength, albedo idle/peak). It is seeded only while empty, so Phase 10's tuning in the asset stays. 14 groups are large-area by GM-15 (deck, terrain, river, the six canopy groups, megastructure windows and edges, mandala spikes, halo and core) and read their safe channel. The per-note groups (`note:<midi>`) keep `Channel −1, Note <midi>` for the Phase 9 bars. The material for a row has the row's name (`Art/Materials/Selva/AR_Stela_Glyphs.mat`).
- **Facing.** With the PRD's FBX axes (+Y up, −Z forward), Blender **+Y** becomes Unity +Z. Kit scripts therefore model an asset's front toward Blender +Y (ART_PIPELINE.md), and the scene turns each instance's +Z toward the deck. The first stela export had its panel on Blender −Y and faced away from the deck. The Unity render check caught it, and `Stela_BudgetAndChannels` now checks the panel is on +Z.
- **Exports.** `_Emissive` maps are linear masks (NM_Lit tints them), like `_ORM`. The FBX doesn't carry tangents; Unity computes Mikk tangents. Unity's baked mesh assets stay readable (2k triangles at most for the stela).
- **The stela pilot.** `kit/Selva/MayaStela.py`: a beveled slab (1.10 × 0.38 × 2.75 m) on a plinth with a cap, and a recessed front panel with ten seeded dots-and-bars numerals and a frame. 140 triangles (budget 2,000). Smart UV Project for UV0, Lightmap Pack for UV1. Baked with Cycles from procedural nodes: albedo (weathered concrete, darker carving), normal (8 mm carving + grain), ORM and the glyph mask. The four instances are static (BatchingStatic, ContributeGI) and probe-lit until Phase 10.

### Results
- Compile: 0 errors. EditMode: **218/218 passed**. 18 are new and 9 are gone:
  - New: ShippingTests 2, SelvaLacandonaLayoutTests 2, ChannelStateTests 7, FlashSafetyTests.Bands_5Hz10Hz 1, ScaleMaskTests 1, ModalMarimbaSynthTests.Charleo 1, ArtMeshBakerTests 3, ReactiveMaterialTableTests 1.
  - Gone: Selva Neón's SelvaLayout, BloomTimeline and FlowerIndex tests (8) and the five-world build-scene test.
  - PitchColorMapTests became Chromatic_C_Red_B_Rose, and the KeyColor tests use chromatic hues.
- Run All (Phases 0–7) runs cleanly, and a second run leaves every file unchanged. A second Blender build exports nothing ("Built 0, unchanged 1").
- The 183 marimba clips were regenerated with the charleo.
- Adding ArtTextureImporter made Unity reimport every texture in the project once, packages included (a postprocessor is an import dependency). Later imports are normal.
- **Blender:** the stela builds in about 18 s (140 triangles; maps 1024² albedo and normal, 512² ORM and emissive). Its Cycles review render shows the carved panel with amber numerals.
- **Unity render checks** (temporary scripts through unity-mcp, not committed):
  - The gray box: hex deck and hazard rim, chromatic heliconias in both rings (C on the left), temple edges, mandala.
  - The stelae at idle and at full onset. The first check caught the panel facing away from the deck (see Facing). After the fix, the glyphs face the deck, glow amber at idle and brighten on onset.
- Development APK (`NM_DEV_BUILD=1`): built with 0 errors (105 MB). The build took 3,698 s, most of it the IL2CPP link waiting on memory: the machine had 0.2 GB of RAM free with the emulator and other apps open. Stopping the emulator for the link helped. No build leftovers.
- PICO Project Validation report: only the known "Texture compression: ETC2 or ASTC" false alarm (see Phase 2).
- Swan emulator run, first launch after `pm clear`:
  - The "Controllers Required" gate appeared. `adb shell input tap` doesn't reach it, but `adb shell input keyevent KEYCODE_DPAD_DOWN` twice, then `KEYCODE_ENTER`, chooses "Continue Anyway".
  - Log: `Save Missing` (expected), `First-run PlayHeight 0.957 m from eye height 1.650 m`, `Scenario 'Scenario_Selva' loaded and active`. No managed exceptions; no PICO platform SIGSEGV this run.
  - Screenshot: the Selva gray box with the hex deck and hazard rim, the temple, the heliconias, and two stelae with lit glyph panels facing the player (the other two are behind). The safety panel shows above.
  - `neonmarimba_save_v1.json` (836 bytes) was written.
- At the human's request, the stela FBX was also copied to `D:\Freelance\PICO_XR_SpatialApps\05_MarimbaSimulator\MayaStela.fbx`. The repo's export in `Assets/Art/Models/Selva/` stays the source the game uses.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator, without controllers:
- [x] Boots into the Selva gray box with no exceptions.
- [x] The deck, sky and four stelae render (two face the start pose; two stand behind the player).
- [x] No world switching: Build Settings hold Bootstrap and Scenario_Selva only; ScenarioService offers one world, so quick switch is inactive and Worlds is hidden.
- [ ] Human, editor steps:
  - Restart Claude Code so it loads the `blender` MCP server.
  - In Blender: start the Blender MCP add-on's server when a session needs it.
  - Look at the stelae in Scenario_Selva (Generated/Stelae) and approve the pilot's look (ART_PIPELINE.md, Review).

#### Deferred until Swan devkit
Playing needs the controllers:
- [ ] Hear the charleo buzz in every register, stronger with Hard mallets.
- [ ] The stelae glyphs flash on each strike (onset); the deck seams brighten with the upper notes (safe presence) and the rim on strikes (safe onset), never strobing.
- [ ] Calm visibly softens the deck and stelae; Vivid intensifies them without flashing large areas.
- [ ] The first calibration goes straight to play (no world select), and Pause has no Worlds button.
- Perf gate: none (hardware).

### Follow-up: realistic stela, crisp glyphs (2026-10-23)
- **Why.** The human found the visuals blocky. There were two causes:
  - **Stela textures (a bug).** Smart UV Project gave the glyph panel ~12% of the atlas, so a numeral dot was ~4 px in the 512 px glow mask, and ASTC 6×6 blocked the thin shapes.
  - **Gray-box markers (intended).** The heliconias, speakers, lamps, ceibas, temple and mandala are the PRD's `PH_Lacandona_` placeholders until Phase 10.
- **Texel budget.** `nm_blender.unwrap(fixed_island=...)` lays the panel out by hand (u 0–0.37 at the full height) and pins it; `pack_islands` packs everything else around it. All four maps are 1024², and `_Emissive` uses ASTC 4×4 on Android.
- **Shape.** A tapered monolith (1.10 → 1.00 m wide, 2.58 m tall) with an arched crown, a two-step plinth and a base chunk sunk 9 cm into the ground. 692 triangles; flat undersides and the body top under the crown are deleted.
- **Realism.** Every map is baked selected-to-active from a high-poly source (`nm_blender.high_poly`: a 1 cm voxel remesh, then cloud erosion, 122,576 faces). The source carries:
  - the numerals carved 12 mm deep in raised cartouches;
  - a border band;
  - relief glyph columns on the sides;
  - weathered limestone: stains, rain streaks, dirt in the cavities (local AO), worn edges (pointiness), lichen on upward faces and near the ground.
  - Only the numerals glow.
- **Blender 5.2 findings** (in ART_PIPELINE.md):
  - `MeshUVLoopLayer.pin` returns the UV values, so pins are written to the `.pn.UVMap` attribute.
  - Adding an attribute or switching modes invalidates earlier `uv_layers` references; a stale `Lightmap` reference had made Lightmap Pack repack UV0.
- **Results.**
  - EditMode: 218/218 passed. `Stela_BudgetAndChannels` now checks the new bounds and a panel UV0 span ≥ 0.3 × 0.9; the import test checks ASTC 4×4 for normal and emissive and 1024² maps.
  - Run All runs cleanly, and a second run leaves every file unchanged. A second Blender build exports nothing. The build takes ~35 s.
  - Unity render check: at 1.3 m the numerals have clean edges and the cartouche rims show; from the deck the new silhouette reads. The stone stays dark until Phase 10 bakes the lighting.
  - The FBX copy in `05_MarimbaSimulator` was replaced with the new export.
  - Dev APK: built with 0 errors (105 MB) in 470 s with the emulator stopped; the first Phase 7 build took 3,698 s with it running.
  - Swan emulator: boots into Scenario_Selva with no managed exceptions. The two front stelae show the arched crown, the stepped plinth and the cartouche grid with crisp numerals.

## Phase 8 — V2 interface

### Fonts and confirmed APIs
- **Fonts (task 1).** At the human's OK, Chakra Petch Medium and Bold and IBM Plex Mono Medium (with their OFL.txt) were downloaded from the google/fonts repository into `Art/UI/Fonts/`. `UiFontBuilder` makes static TMP SDF assets from them once (64 pt sampling, 1024² atlas): Basic Latin, Latin-1 (the Spanish accents) and · – — ’ … › × ° ± ← ↑ → ↓. Chakra Petch has no ♯, ↕ or µ and Plex Mono no ♯, so `UI_Symbols SDF` (256² atlas, from the project's Liberation Sans, OFL) holds ♯ ↕ µ and the arrows and is every font's fallback.
- **TMP (com.unity.ugui 2.0 source):** `TMP_FontAsset.CreateFontAsset(Font, samplingPointSize, atlasPadding, GlyphRenderMode, atlasWidth, atlasHeight, AtlasPopulationMode, enableMultiAtlasSupport)`, `TryAddCharacters(string, out string, bool)`, `atlasPopulationMode`, `atlasTextures`, `fallbackFontAssetTable`, `HasCharacter(char, bool, bool)`; `TMP_Text.SetCharArray(char[], int, int)` and `SetText(string, float)`.
- **XRI 3.4:** `XRBaseInteractor.handedness` (`InteractorHandedness` None/Left/Right). **PICO SDK:** the controller layout's `triggerPressed` (`Runtime/InputSystem/DeviceLayouts.cs`, `PICO4ControllerProfile`).
- **bpy (Blender MCP API docs):** `BlendDataImages.new(name, width, height, alpha=…)` and `remove(image)`; the image calls Phase 7 already confirmed.

### Interpretations and deviations
- **Units (UI-01).** The mockups' panel sizes are px (Options 1240 px wide), but their type is far smaller than the PRD's mm sizes: at 1 unit = 1 mm the PRD's 30 mm body text wouldn't fit its own 900 × 640 mm Safety panel, and the mockups' 64 px buttons would miss the 80 mm minimum. So every panel is built from the mockups' numbers with **1 canvas unit = 1 mockup px = 1.25 mm** (`UIConfig.CanvasScale` 0.00125): 64 px buttons are 80 mm, body text 22 mm (16 mm at 1 m), and at the v1.1 poses the panels fill the view about as the mockups show. The PRD now gives sizes in units with mm in brackets. Option chips are 52 px (65 mm) tall, so they're treated as console-class targets (≥ 50 mm).
- **Measured, not guessed.** The mockup pages were decoded, served on localhost and measured in the browser (every element's rect, font size, weight and colour), and the setup places each element at those coordinates, top-left based like the CSS.
- **Sliders (UI-06).** The human chose the mockup's sliders over the PRD's steppers for mallet angle, height, distance and the four volumes. They snap to the settings' existing steps (angle 10°, height 1 cm, distance 2.5 cm, volume 10%), so the mockup's −30…+30° and 60–130 cm ranges aren't used: the configs' ranges stay.
- **Primary buttons** cut their top-left and bottom-right corners (the mockups' clip-path), not top-right/bottom-left as the PRD said.
- **Linear blending.** The project renders in linear colour space, where a 6% Presence wash comes out near 25% (the mockups blend in sRGB). `UITheme.Fade` picks the alpha that gives the mockup's result over a dark panel, so cards and rows read as in the mockups. The reverse also holds: the first emulator run showed the temple's neon edges clearly through a 92% panel, so `UITheme.Veil` raises panel and display faces to the opacity that hides the world as the mockups' blend does (92% → 98.5%, 82% → 96%).
- **Glows** use hollow 9-slice sprites whose clear inside follows the chamfer, so they hug cut corners (CSS box-shadow follows the radius).
- **Icons** are rendered in Blender from the mockups' own SVG paths (`kit/UI/LineIcons.py`, see ART_PIPELINE.md), including the Safety notice's Flash, Space and Eye and a globe for Choose world, which the mockups don't draw.
- **Height setup (UI-03).** The panel is 800 × 297 units. The readout plate has its own canvas (560 × 76 units at 0.786 mm = 440 × 60 mm); it stays on the panel's bearing 0.8 m ahead and follows the mallets' height smoothly. The ghost bars are dashed Presence outlines of the chosen size, rebuilt only when the size changes. A trigger places the marimba unless that hand's ray ends on UI (`UiRayLineGate.IsOnUi`, now registered); then it's a UI click. Placing goes straight to Play (no Done button). `Play/TriggerLeft` and `Play/TriggerRight` were added to NeonInput, keeping every action's id.
- **Pause (UI-05).** The menu and Controls share one canvas. Choose world sits below Quit, so hiding it (one world) leaves no gap; the world-switch Controls row hides the same way. Re-center left the menu (the left-stick click does it).
- **Options (UI-06).** Done returns to the pause menu. The World reverb description became "The forest's own space around you." (the mockup's "from a cave to a concert hall" spoke of five worlds); mirrored into the mockup bundle. Reactive debug is a toggle row under the flash-safety note (development builds only; the mockup doesn't show it).
- **RESONADOR (UI-12).** 560 × 360 units at 0.75 mm (420 × 270 mm), a child of the InstrumentAnchor at (∓0.78, 0.05, 0.10), turned 35° toward the player and tilted 20° back, on the non-dominant side (it moves when handedness changes). Its readouts are written into a char buffer and shown with `SetCharArray`. The signage's frequency range waits for the Phase 10 signage.
- **Prefab migration.** SetupPhase8 clears a Phase 6 prefab's children once (its canvas still has the V1 Base or Fill) and then builds by name, so the prefabs keep their GUIDs and scene references and reruns change nothing. SetupPhase6 no longer builds panels. The CalibrationPanel prefab, its scene instance, `PH_UI_CalibrationGhost` and its material are deleted; `PH_UI_Rounded`/`PH_UI_Ring` were renamed `UI_Rounded`/`UI_Ring` (same GUIDs). UITheme and UIConfig are reset once to their V2 defaults (their new `Version` field).
- **GameFlow.** `FlowState.Calibrate` became `HeightSetup` and `CompleteCalibration` `CompleteHeightSetup`; the saved `CalibrationDone` flag keeps its name.
- **PRD.** These decisions are in docs/PRD.md (UI-01 – UI-03, UI-05, UI-06, UI-11, UI-12, 5.4, the Phase 8 tasks and a changelog revision), copied to the external engineering PRD. The product PRD gained the sliders and the 8 cm buttons. In the mockup only the World reverb text changed.

### Results
- Compile: 0 errors. EditMode: **235/235 passed**. 21 are new and 4 are gone:
  - New: HeightSetupModelTests 3 (Trigger_PlacesAtMeanMinusRadius, Clamped, SizeChoice_WritesRange), ScalePreviewTests 2 (CMajorPentatonic_LitBars, Labels_UseSharps), ResonadorFormatTests 2 (Readouts_0To99, NoAllocations), HeightGhostBuilderTests 1, and UiPrefabTests 13 (every panel's view fully wired ×8, canvas scales, theme fonts with every glyph shown, ♯ and arrows via the fallback, group selection, Options rail and pages).
  - Gone: CalibrationModelTests 3 and the Phase 6 segmented-control prefab test. ButtonStateModelTests now check the V2 states (hover hairline and 2-unit lift, 1-unit drop, 40% opacity).
  - SceneWiringTests skips fields marked `[OptionalReference]` (a button's glow, ring and knob, which some styles don't have).
- Run All (Phases 0–8) runs cleanly, and a second run leaves every file unchanged. Adding ArtIconImporter made Unity reimport every texture once, as ArtTextureImporter did in Phase 7.
- Blender: `kit/UI/LineIcons.py` renders the 18 icons in about 5 s. A forced rebuild is byte-identical, and a normal second build exports nothing ("Built 0, unchanged 2").
- PICO Project Validation report: 0 failing.
- **Render checks** (temporary scripts through unity-mcp, not committed): every prefab rendered in a preview scene and compared with its mockup page. They match in layout, type, colours and states. The renders caught three bugs, all fixed: the toggle knob was anchored to a corner, the slider knob sat above its track (uGUI's Slider stretches the handle over its area), and faint fills came out four times too strong (linear blending; see Fade).
- The mockup bundle (backed up first) has the new World reverb description in all five Options pages; the patched page renders.
- Development APK (`NM_DEV_BUILD=1`): built with 0 errors (105 MB). The first build took 1,677 s and the rebuild after the opacity fix 1,293 s, with the emulator stopped; the IL2CPP link was still short of memory (0.4 GB free with the human's other apps open).
- Swan emulator runs, first launch after `pm clear`:
  - The V2 safety notice renders in Chakra Petch with its icons, the Calm toggle (off) and the glowing Continue with the TRIGGER chip. The emulator's head pose looks down, so only the panel's lower half is in view. In the first run the temple's neon edges showed through the panel; after `UITheme.Veil` they're barely visible.
  - With a pushed save (SafetyNoticeSeen, no CalibrationDone) the app boots into the height setup: no safety notice, the instrument and the RESONADOR hidden, and no ghost bars or plate without tracked mallets. The panel is above the emulator's view (its top edge is at eye height + 0.25 m), and pico-cli has no head-pose control.
  - Log: `Save Missing` (expected) / `Save Loaded`, `Scenario 'Scenario_Selva' loaded and active`, no managed exceptions. One run logged the known non-fatal `libPxrPlatform` SIGSEGV (Phase 6); the process kept running.
  - Right after a cold boot the launcher keeps focus and the "Controllers Required" prompt ignores the D-pad. Waiting about 40 s after boot before launching fixes it.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator, without controllers:
- [x] First launch shows the V2 safety notice over the Selva gray box, with no exceptions.
- [x] After the notice, the app enters the height setup (the instrument stays hidden).
- [ ] Human, editor steps:
  - In the Editor, open each prefab under `Prefabs/UI` (or play Bootstrap) and compare it with its mockup page; approve the look or list changes.
  - Read the panels at their real size in the headset view: text uses the mockups' sizes at 1.25 mm per px (body ~22 mm at 1.2–1.4 m). If it's too small or large, `UIConfig.CanvasScale` scales every panel together.

#### Deferred until Swan devkit
Playing needs the controllers:
- [ ] Continue with the trigger; the Calm toggle applies Calm.
- [ ] Height setup: the ghost bars follow the mallets, the plate reads the height, a size card changes the ghost, and a trigger away from the panel places the marimba (Calibrated haptic and notice) and starts play. A trigger on a size card only selects it.
- [ ] Pause: Resume, Adjust instrument (back to the height setup), Options, Quit; the Controls panel beside it.
- [ ] Options: every card, chip, toggle and slider changes its setting at once and persists; the Practice preview follows the key, scale and labels; Done returns to the pause menu.
- [ ] RESONADOR: on the non-dominant side, meters and readouts move with playing, and it switches sides with handedness.
- [ ] Hover lifts and outlines buttons; pressing drops them with the UiPress sound.
- Perf gate: none (hardware).


### Follow-up: whole-marimba preview, one-world Choose a world (2026-10-23)
- **Why.** The human read the Practice preview's single octave as the marimba mapping only one octave or one scale. The key and scale controls already matched the mockup, and the highlight always covered every octave. The fix is in what the preview shows.
- **Whole-marimba preview (UI-06).** The preview shows every bar of the chosen size (37, 52 or 61), laid out like a concert marimba from the player's side:
  - naturals along the bottom and accidentals along the top;
  - low notes on the left, with bars shortening toward the high end;
  - lit and dimmed by the key and scale, naturals named when they're wide enough (Compact and Standard), and every bar with its note-colour underline.
  - `MarimbaPreviewLayout` (plain C#) holds the formula, and the mockup uses the same one. The view lays the bars out again only when the size changes; 61 bars are built into the prefab.
- **Choose a world (UI-04, UI-05).** The mockup's "World select" replaces the Phase 6 five-tile panel. It is built from the shipping worlds only, so v1 shows one card: Selva Lacandona, marked NOW.
  - Pause › Choose world opens it. The row is second, with the current world as its hint.
  - The first-run world select and B/Y switching stay off while one world ships.
  - The card's copy lives on `ScenarioDefinition` (`Description`, `CardTags`). Its chip reads "Notes · Heliconias", since heliconias are what the notes light in Selva; the mockup said Ceibas.
  - The card picture is drawn from the world's palette with UI shapes: sky, mandala ring, stepped temple, the six channel colours at the horizon. It's simpler than the mockup's illustration, and a render of the real world can replace it in Phase 10.
- **PRD and mockups.**
  - docs/PRD.md: UI-04, UI-05, UI-06 and 2.2, plus the changelog revision; copied to the external engineering PRD. The product PRD has the same changes.
  - The mockup bundle (backed up first):
    - every Options page draws the whole-marimba preview;
    - World select shows one centered card, NOW, and Close in place of the B/Y hints, under a banner saying v1 ships Selva only;
    - Pause has the Choose world row.
  - Each edit was matched by exact count and scoped to its page, and the patched pages were rendered to check them.
- **Pause.** Choose world is now the menu's second row and always shown, which replaces the Phase 8 note above (below Quit, hidden with one world).
- **Results.**
  - EditMode: **239/239 passed**. The 4 new tests:
    - MarimbaPreviewLayoutTests ×3 (Compact 37, Standard 52, Concert 61), each checking that every bar is inside the area, chromatic from low to high, with naturals on the bottom edge, accidentals on the top edge, and graduated heights;
    - `ChooseAWorld_OneCardPerShippingWorld`.
  - Updated tests: `CMajorPentatonic_LitBars` counts 22 lit bars across Standard, and the Options prefab test checks for 61 preview bars.
  - Run All runs cleanly, and a second run leaves every file unchanged.
  - Render checks: Practice (Standard, C major pentatonic, Letters), Choose a world and Pause were each rendered in a preview scene and compared with the patched mockup pages.
  - Dev APK: built with 0 errors (105 MB) in 1,095 s, with the emulator stopped.
  - Swan emulator, first launch after `pm clear`: the V2 safety notice over Selva, `Save Missing`, then `Scenario 'Scenario_Selva' loaded and active`, with no managed exceptions or crashes. Choose a world and the Practice preview sit behind Pause, which needs the Menu button, so they wait for the devkit.
- **Device acceptance, deferred until the Swan devkit:**
  - [ ] Pause › Choose world resumes play and opens Choose a world 1.5 m along the instrument's forward; the instrument stays playable. Selecting Selva Lacandona (NOW) or pressing Close closes it.
  - [ ] Options › Practice: changing the size (Instrument › Size) redraws the preview with 37, 52 or 61 bars; key, scale, labels and the highlight toggle change it at once.

### Follow-up: RESONADOR beside the instrument's end (2026-10-24)
- **Why.** Using the emulator's simulated controllers, the human placed the marimba and found the RESONADOR cutting through the low bars.
  - It stood at a fixed InstrumentAnchor x of ±0.78 m, the PRD's UI-08 looper pose mirrored.
  - But the frame reaches about ±0.65 m on Compact, ±0.88 m on Standard and ±1.05 m on Concert.
  - The octave slide also moves the bars along x under it (up to about ±0.44 m on Standard).
- **Fix.** `SidePanelPose` (plain C#) stands the panel just past the frame's end on its side:
  - its nearest possible edge is 6 cm beyond the frame;
  - its center is 10 cm above the naturals' top and 40 cm along the bars;
  - it turns to face the player's standing point and tilts 20° back.
  - The view recomputes the pose whenever the InstrumentAnchor moves (size change, slide, distance) and when handedness changes.
  - UIConfig's `ResonadorPosition` and `ResonadorYaw` became `ResonadorEndGap`, `ResonadorHeight` and `ResonadorDepth`; UIConfig version 4 resets the asset once.
- **PRD.** UI-08 and UI-12 are updated, with the looper console taking the mirror pose in Phase 11, and copied to the external engineering PRD. The product PRD ("a panel beside the marimba") and the mockups (which draw no poses) needed no change.
- **Results.**
  - EditMode: **257/257 passed**, run from the open Editor through the Test Runner API.
    - The 18 new cases are `SidePanelPoseTests.ClearOfTheFrame_AtEverySizeAndSlide_FacingThePlayer`: 3 sizes × 2 sides × 3 slides (full left, center, full right).
    - Each case checks that every corner of the panel clears the frame's end, and that the panel faces the player.
  - Run All, run twice in the open Editor: the first run reset UIConfig to version 4, and the second changed nothing.
    - The first run also logged `Not allowed to call RecalculateBounds() on mesh 'MayaStela'` from `ArtMeshBaker`. It's Editor-only: batch runs never logged it, and the second run didn't either. The stela asset was unchanged.
    - The likely cause: the stela FBX imports with Read/Write off, so the open Editor can drop the mesh data that the bake reads.
  - Dev APK: built with 0 errors (105 MB) in 1,066 s, with the emulator stopped.
  - Swan emulator: the human's save booted straight into Play. With nothing over the bars, the view ahead is clear, and the log shows no exceptions.
    - The human checked it with the simulated controllers and approved the new position ("The new look is better!").

## Phase 9 — The marimba

### Confirmed APIs
- **bpy and bmesh** (Blender MCP API docs):
  - Loop layers: `BMLayerAccessLoop.float_color` and `.uv`.
  - Mesh building: `BMFaceSeq.new`, `BMFace.normal_flip`, `BMEdge.calc_face_angle` and `.smooth`.
  - Colour attributes: `Mesh.color_attributes` and `AttributeGroupMesh.active_color`.
  - FBX export: `bpy.ops.export_scene.fbx(colors_type='LINEAR', prioritize_active_color=True)`.
  - Shader nodes: `ShaderNodeTexWave` (`bands_direction`, `wave_profile`), `ShaderNodeVertexColor.layer_name`.
  - `bmesh.ops.create_cone`, `create_uvsphere` and `bevel` were looked up but not used: every module is a loft.
- **Unity:**
  - `Mesh.SetUVs(2, …)`, `SetColors`, `SetTangents` and `indexFormat`;
  - `ReflectionProbe` in Custom mode with `customBakedTexture`; `LightProbeGroup.probePositions`;
  - `Cubemap.SetPixels` and `Apply(true)`;
  - the Test Runner API (`TestRunnerApi.Execute`) for test runs inside the open Editor.

### Interpretations and deviations
- **The kit.** There are three Blender scripts, one per texture set: `MarimbaWood`, `MarimbaHardware` and `MarimbaEmissive`. They share `kit/Marimba/_marimba.py`, which lofts 2D profiles along an axis with per-face trim UVs.
  - Each module exports as its own FBX, with a JSON sidecar describing how it stretches.
  - Vertex colour R is the emission mask.
  - `build_all` now hashes an area's `_*.py` helpers into its assets.
- **Assembly at runtime.** The resonators and legs depend on the play height, so the kit is assembled when it's built, not baked per size. The modules import readable, and SetupPhase9 bakes them into `Config/MarimbaKit`.
- **One material per texture set.** Per-vertex reactive data (`_NM_INLAY`) takes the place of one material per part, which gives 11 draws for the whole instrument.
  - The bars, membranes and mallet rims follow their glow (the rims on glow slots 62 and 63, so no extra keyword is needed).
  - The frame lights follow their table rows.
- **Hot core.** The demo's struck inlay gets its punch from bloom. Without bloom, idle (0.3) and peak (8.0) both saturate to the same pure colour, and a strike barely shows. So a glowing inlay now whitens toward its peak (`InlayWhiten` 0.6): a strike flashes white-hot and fades back through its colour. The mockup's halo stays as drawn; Phase 12's bloom experiment may lower `InlayWhiten`.
- **Frame layout.**
  - **Back board.** It stands behind the accidentals and rises 9.5 cm above their tops. It carries the frieze in two spans around the emblem, plus the display at the low end and the status LEDs at the high end; the PRD gave those two no place.
  - **LED strip.** It runs on a new front fascia, because the front rail sits under the bars where nobody sees it.
  - **Copper.** The PRD's "copper fins" became copper rings on the resonators and ferrules on the mallets.
- **Resonators.** They have a fixed 1.9 cm radius, because modules stretch only along their length. The gray box scaled the radius with the bar's width (1.8–2.1 cm).
- **Bars and labels.**
  - The bar's front rigid zone (9.5 cm) holds the front cross strip and the label's wood; the lengthwise strip starts at 9.2 cm.
  - `LabelFrontInset` moved from 0.03 to 0.064 m (migrated once).
  - The label atlas is re-baked in Chakra Petch Bold, with the glyph in red and the underline in green. It moved from `PH_LabelAtlas.png` to `LabelAtlas.png`, keeping its GUID.
  - The labels' material keeps its Phase 6 path, because SetupPhase6 builds it.
- **Reactive table.** It gains 5 rows, not the 7 in the plan: the demo's hull and cord groups have no light in this kit. It now has 86 rows.
- **Probes.**
  - Bootstrap has a light probe group (0.5 m grid, 168 probes) and a box reflection probe.
  - Nothing is baked yet, so the marimba is lit by the ambient probe (the active scenario's Trilight). It reflects `PH_Marimba_EnvCubemap`, a night-sky gradient that the setup code makes once. Phase 10 bakes both.
- **Review renders.** Blender renders each script's modules. The per-size renders are Unity render checks, because the assembly is C# and a Python copy would duplicate it.
- **Setup.**
  - SetupPhase2's mallet objects are now `MalletShaft` and `MalletHead`; the old `PH_` objects are removed once. Phase 9 swaps in the kit's meshes and the hardware material. `InstrumentMeshBuilder` keeps the placeholder mallet builders that Phase 2 uses.
  - `ArtMeshBaker` takes an optional baked name, so one FBX can be baked into several meshes (the left and right heads).
  - It no longer recalculates bounds on unreadable copies, which fixes the Editor-only stela error noted in Phase 8.
- **FBX determinism.** A forced Blender rebuild writes byte-identical PNGs but not byte-identical FBX: the header and the last bits of a few floats differ. The stela's FBX was restored from git after the `build_all.py` change forced its rebuild (ART_PIPELINE.md).

### Results
- **Blender**, about a minute per script; a second build exports nothing:
  - `MarimbaWood`: the bar (284 triangles) and the 2048² wood atlas.
  - `MarimbaHardware`, 10 modules on a 1024² trim sheet: resonator 306, rail 76, back board 16, end frame 20, leg 116, cable run 208, fascia 16, mallet shaft 124, mallet head 304, stand 208.
  - `MarimbaEmissive`, 5 modules on a 1024² set with an emissive map: frieze 2, LED strip 2, emblem 70, display 10, status LEDs 10.
- **Budgets** (instrument, both mallets, the stand and the two rings): Standard 32,844 triangles in 11 draws; Compact 23,964; Concert 38,172.
- **EditMode: 268/268 passed.** 14 are new and 3 are gone:
  - New: MarimbaKitTests 11 (EverySize_Budget ×3, Bootstrap_MarimbaDrawCalls, BarsCarryBarIndex, ModulesStretchAlongLengthOnly, Hardware_StandsOnTheFloor_ResonatorsAboveIt ×3, EndFrames_HazardSidesFaceOutward, Bar_MatchesTheLayoutThickness) and ContactRingModelTests 3.
  - Gone: the gray box's InstrumentMeshBuilderTests 3.
  - Updated: the label quad's inset and its clearance from the cross strip; the reactive table's 86 rows and the `_NM_INLAY` exemption.
- **Setup.** Run All runs cleanly in the open Editor, and a further run leaves every file unchanged.
- **PICO Project Validation:** only the known ETC2/ASTC texture-compression false alarm (Phase 7).
- **Render checks** (a temporary script through unity-mcp, not committed), in a preview scene under a dim ambient with the reflection probe:
  - Standard from the player's eye, from three-quarters, in a close-up and from above; Compact and Concert from the front;
  - struck bars against idle ones, which led to the hot core;
  - the scale highlight dimming the bars outside the scale;
  - a mallet over a bar with its contact ring;
  - the stand past the high end.
- **Dev APK:** built with 0 errors (105 MB) in 1,253 s, with the emulator stopped.
- **Swan emulator:** the human's save boots straight into Play, with the new marimba on the deck. The screenshot shows the wood bars and inlays, the back board's frieze, emblem and display, the LED strip, the membranes under the resonators and the RESONADOR past the low end. No managed exceptions.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator:
- [x] The marimba renders at the placed height with wood, inlays, frieze, emblem, display and LED strip, and the RESONADOR stands past the low end.
- [ ] Human, with the emulator's simulated controllers:
  - a struck bar's inlay flashes white-hot and fades back to its colour;
  - the contact ring appears under a mallet head about to land;
  - the mallet rims flash in the struck note's colour;
  - the stand stands past the high end;
  - a size change rebuilds the frame and moves the stand.
- [ ] Human, editor: approve the look from the render checks, or list changes (wood tone, the hot core's strength `InlayWhiten`, the label size).

#### Deferred until Swan devkit
- [ ] The marimba's look and brightness in the headset at its real size, and the contact ring's timing against real strikes.
- Perf gate: none (hardware); Phase 12 measures the marimba against PERF-02.

### Follow-up: Chiapas brocade and sonochromatic colours (2026-10-24)
At the human's request, reviewed through a preview FBX and Blender renders (`ArtSource/Blender/renders/`, ignored):
- **Brocade.** The decoration now follows W. S. Morris Jr.'s catalogue of Chiapas brocade and the human's reference
  band (`kit/Marimba/_brocade.py`, drawn white, then coloured): the frieze (BE CHON zigzags around a chain of PEJEL
  rhombi, one tile per 0.19 m), the XOCOM BALUMIL emblem, the C'ANALETIC display, SAT-seed status LEDs and rhombus
  LEDs on the strip. The mandala and the generic display and lamps are gone.
- **Back board.** Raised 2.5 cm with its lights, so the emblem's bottom clears the accidentals (it was hidden).
- **Mallets.** Rebuilt denser (24 sides, a rounded knob, a barrelled grip; shaft 860 and head 716 triangles, budgets
  1000 and 800) with a woven brocade grip (PEPEN, PEJEL, XPOCOC and C'ANALJ'NAL between rings of SAT seeds) on a new
  WOVEN band of the hardware sheet; the bands below the hazard band shrank to make room (hazard, rubber and glow are
  where they were, so `MarimbaKitTests.IsHazard` holds).
- **Note colours (GM-12).** Neil Harbisson's Sonochromatic Music Scale: F red … E rose, the middle octave F4–E5 at full
  colour, darker below and paler above. `PitchColorMapTests` and the key-hue tests follow it.
- **Docs.** The PRD (GM-11b, GM-12, revision line), the external PRD copy, the product PRD and the UI mockups (note
  colours, the marimba's red-and-gold frieze and XOCOM BALUMIL emblem, the kit legend) were updated, and the README
  now describes the art direction and its inspirations.
- **In Unity.** Run All re-baked the kit (16 meshes and `MarimbaKit`); a second run changed nothing. Render checks
  from the Editor (the Standard marimba built by `InstrumentMeshBuilder` with both mallets, two bars mid-flash):
  sonochromatic inlays, labels and membranes, white-hot struck bars, the emblem clear of the accidentals, the frieze,
  display, teal status seeds, orange LED rhombi and the woven grips. EditMode tests: 269/269. Measured: Standard
  35,140 triangles (Compact 26,260, Concert 40,468), draw calls unchanged.
- **No APK** for this follow-up, as the human chose: the next APK (and the emulator check) carries it.
- [x] Human: approved the brocade, the grips and the sonochromatic colours (with Harbisson's octave shading).

## Phase 10 — Selva Lacandona

The human chose (2026-10-24): a **Maya calendar wheel** crowns the temple instead of the demo's mandala; **Chiapas brocade** on the key world pieces (temple tiers, the deck rim, speaker banners, signs); and reviews **only in Unity render checks and the emulator** (no Blender preview stops). Four commits: M1 foundations, M2 ground, sky and lighting, M3–M7 the rest of the world, M8 this close-out.

### Confirmed APIs
- **bpy and bmesh** (Blender MCP API docs): `BMLayerCollection.get`/`new` for the `Slots` corner colour; `bpy.types.Image.pixels` and `Image.save` for numpy maps (a byte image stores pixels as given, so colour maps are encoded to sRGB before saving: checked by decoding a written PNG); `bpy.ops.uv.smart_project` and `MeshUVLoopLayer.uv[…].vector` for the lightmap UVs (planar for height fields); `bpy.ops.export_scene.fbx` as in Phase 9.
- **Unity:** `LightingSettings` (`lightmapper`, `lightmapResolution`, `lightmapMaxSize`, `lightmapCompression`, `ao`, `directionalityMode`, sample counts, `autoGenerate`), `Lightmapping.Bake`, `Get`/`SetLightingSettingsForScene` and `lightingDataAsset`; `Light.lightmapBakeType`, `shadowRadius`, `shadowAngle`; `MeshRenderer.receiveGI` and `scaleInLightmap`; `LightProbes.Tetrahedralize(Async)`; `AssetDatabase.GetAssetDependencyHash` and `Hash128.Compute`; `ParticleSystem.SetParticles` with a cached `Particle[]`; `TMP_Text.SetText(format, a, b)` (no allocation); `GC.GetAllocatedBytesForCurrentThread` in tests.
- **Day signs:** Mark Pitts, *The Maya Days* (FAMSI), read through PDF.js in the browser pane (drawings pp. 4–7, descriptions pp. 8–36).

### Interpretations and deviations
- **The demo corrects the PRD** (from its decoded `jungle.json`): exponential fog in #35383C (linear 0.035/0.04/0.045), × 0.4 on the megastructure, none on the sky; a hexagonal deck of 0.505 m tiles with six sodium bollards (the baked sodium lights moved to their lenses, 0.93 m); one band per hero ceiba for canopy and sap; three firefly sets (click, brilliance, onset). GM-20 is rewritten to match, and its table now records the as-built budgets.
- **Merged static scenery instead of instancing (PERF-03).** The SRP Batcher takes precedence over GPU instancing and the player never leaves the deck, so `StaticCombiner` merges placed copies per material and front/back half: each copy keeps its own lightmap cell (`LightmapGrid`) and its channel in TEXCOORD3. LOD is picked once by radius (understory LOD1 past 12 m); no LODGroups.
- **NM_Lit's emission modes.** One table row per material was not enough for the world: `_NM_EMISSIVE_SLOTS` (up to three rows weighted per vertex) and `_NM_VCHANNEL` (the channel per vertex: the heliconias' pitch classes, the ceibas' bands). A material's rows are recorded in its `NMRows` tag, and the table test checks every slot against its row. `_NM_INLAY` with `_NM_LIGHTMAP` is a compile error (they share TEXCOORD1).
- **Lighting lives in Scenario_Selva.** The light probes and the reflection probe moved there from Bootstrap; the loader tetrahedralizes after the additive load. The bake is not part of Run All: `SelvaLighting` hashes everything the lightmaps depend on into `SelvaLightingStamp.asset` and bakes only when it changes (in the Editor, or `BakeLightingBatch` in batch mode with a graphics device). A test fails when the lightmaps are stale.
- **The layout is the single source.** `SelvaLacandonaLayout` (seed 3007) gains the scatter (60 understory with a 9° sightline to the temple, 12 lantern pods, 22 far ceibas, 96 fireflies); `SelvaLayoutExport` writes it to `ArtSource/selva_layout.json`, which the Blender kit reads (`INPUTS` in its hash).
- **Brocade keeps its colours.** The brocade rows (the deck rim, the temple frieze, banners, signs) emit white, so the picture's red, gold, green and blue survive the tint.
- **Art fixes after the first render check:** the skyline was too big and close (now 150–230 m out, 30–75 m tall, sparser windows, full fog); the ceiba canopies too large, low and dark (taller trees, smaller and smoother pads, mossier green, brighter rims); the heliconia bracts too small (about 60 % bigger).
- **Signs** use TextMeshPro on the boards; the CEIBA·NET line shows the marimba's range in whole Hz (the mockup shows one decimal).
- **The far ceiba cards read safe channels** (they span more than 10° both ways, GM-15).
- **Phase 7's gray box** is now fully replaced: its `Markers` mesh was split into hardware and ceiba markers so each could be replaced on its own, and once the World replaces every piece Phase 7 deletes its `PH_Lacandona_` assets.
- **Not done:** a dedicated `FlashSafetyAuditTests` class (the table test checks every Selva material's slots against the large-area rule, and the v1.1 flash tests cover the channels); the PRD's demo comparison at five poses was done by eye against the demo's look, not side by side.

### Results
- **Blender** (all Selva scripts, numpy textures, no Cycles bakes except the stela): deck 72 + 2,928 triangles; terrain 3,168 + 5,760; sky dome 1,920; heliconia 916; monstera 760 (LOD1 168); fern 672 (224); palm 492 (204); mushrooms 272; lantern pod 12 + 184; speaker 1,126; lamp post 300; sign boards 24; hero ceibas 4,376 + 718 glow each; bromeliad 168; shelf fungus 48; far-ceiba cards 2; temple 570; skyline 888; calendar 384 + 768 × 3. `build_all` now hashes declared `DEPENDS` and `INPUTS`; the Marimba and stela FBX re-exported by the hash change were restored from git (their PNGs were byte-identical).
- **Budgets** (the whole World with nothing culled): **110,108 triangles in 40 draws** (PERF-02: 300k and 100); **textures 111.6 MB** on Android with the lightmaps (PERF-09: 256 MB).
- **Lighting:** one 2048 lightmap, 693 light probes, the deck's reflection probe; a bake takes 15 s in the Editor, about 2 minutes in batch mode.
- **EditMode: 297/297 passed** (269 before the phase). New: SelvaLacandonaLayoutTests 4, SelvaLayoutExportTests 1, ReactiveMaterialTableTests 2, ReactiveEmissionModelTests 3, StaticCombinerTests 2, SelvaWorldTests 6, SelvaBudgetTests 3, ComfortAuditTests 2, FireflyFieldTests 3, SelvaBedTests 1, SelvaSignageTests 1. Updated: the table's 90 rows and the per-slot rule.
- **Setup.** Run All runs cleanly in the open Editor and in batch mode; a second run changes nothing, and the bake check finds the lighting current.
- **Render checks** (unity-mcp, `EditorGlobals.PushIdle`): the player view, the temple, left, behind, a ceiba, the heliconias and an aerial view; at rest, during a strike (C, E, G and the bands), in a Surge (the lasers, flooding edges) and in Idle. No pink or black materials.
- **Docs:** the PRD (GM-20 rewritten as built, the Surge and XR-06 for the wheel, GM-15, AUD-03, TECH-10, PERF-03, 5.2, 5.7, section 6, the Phase 10 tests, the changelog), mirrored to the external copy; the product PRD; the UI mockups (the calendar wheel crowns the temple in the world backdrops; backup "(backup before Phase 10 world)"); ART_PIPELINE (the Selva kit, declared inputs, lightmap UVs, atlases, facing); README (the world's symbols).
- **Dev APK:** built with 0 errors (95 MB) in 1,500 s, with the emulator stopped.
- **Swan emulator:** the human's save boots straight into Play in Selva Lacandona. The player view shows the temple with its brocade friezes, lit windows and roof comb under the calendar wheel; the heliconias in their sonochromatic colours; the stelae, the speaker stacks with a woven banner, the sodium bollards and the lamp post; the ceibas' canopies and the skyline in the fog; the deck's brocade rim and the marimba. No pink or black materials. Two frames 6 s apart show Idle: the heliconias sway and the wheel's day-sign ring has turned. No managed exceptions.
- **Known issue (PICO SDK), diagnosed further.** Phase 6's `libPxrPlatform` SIGSEGV came back, and it is a loop, not a single report: the system sent one `SDKLoglevelChanged` event, which arrives on the Java main thread; `SysActivity_NativeLogLevelChange` calls the SDK's managed `XrEventDataBufferFunction` (`PXR_Loader.cs`) into IL2CPP from that thread and faults; Unity's handler logs the report and forwards the signal, and the same instruction faults again, about once a second. The app keeps rendering, but the Java main thread stays busy (about 87 % of a core). It's inside the PICO SDK 6.1.1, not project code, and it doesn't happen on every launch (Phase 7's run had none).

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator:
- [x] The world renders from the save in the player view: lightmaps, fog and emissives; the temple, the calendar wheel, the heliconias, ceibas and skyline; no pink or black materials; the Idle sway and the wheel's turn.
- [ ] Human, with the emulator's simulated controllers:
  - a strike lights the heliconia of the struck note's pitch class (C at the left … B at the right), and the notes outside a chosen scale dim to 45 %;
  - the fireflies answer clicks, brilliance and onsets, and the deck and ground ripple under strikes;
  - a Surge: the eight lasers fan from the roof comb and sweep slowly, the temple's edges flood magenta, and the calendar wheel turns faster (still slow);
  - Idle: the foliage sways, the wheel breathes and the fireflies drift wider;
  - the night bed (crickets, katydids, frogs, a low hum) plays under the marimba without a pitch of its own;
  - the CEIBA·NET sign shows the marimba's range and follows a size or range change.
- [ ] Human, editor: approve the world's look from the render checks (the player view, the temple, the ceibas, the heliconias, the aerial view), or list changes.

#### Deferred until Swan devkit
- [ ] The world in the headset at its real scale: fog density, emissive brightness, the lightmaps' resolution on the deck, and the comfort of the laser sweep and the wheel's spin.
- [ ] The PICO SDK's `NativeLogLevelChange` fault loop (above): check for it on the Swan devkit and with a newer PICO SDK, and report it to PICO.
- Perf gate: none (hardware); Phase 12 measures the world against PERF-02 (110,108 triangles and 40 draws in the Editor).

### Follow-up: the world to the reference (2026-10-25)
The human compared the world with the reference demo: the building's textures too plain, many of the demo's elements
missing; "add more complexity", "add the drones", "make everything feel more realistic". They chose (2026-10-25): the
**calendar wheel stays on the pyramid** (only its texture follows the demo; the coloured brocade bands stay), **tower
ceibas** like the demo's, and the demo's **drones** in place of the fireflies. Six commits on this branch: F1 the
pyramid and skyline, F2 the trim sheet, towers, canopies, cables and ground, F3–F4 plants, note lanterns, machinery,
river and speakers, F5 drones and props, F6 this close-out.

#### Confirmed APIs
- **Unity 6** (`UnityEngine.CoreModule.xml` of 6000.0.73f1): `Graphics.RenderMeshInstanced(in RenderParams, Mesh, int,
  T[], int, int)`, `RenderParams` (`worldBounds`, `layer`, `shadowCastingMode`, `receiveShadows`, `lightProbeUsage`,
  `reflectionProbeUsage`, `motionVectorMode`, `matProps`), `LightProbeUsage.CustomProvided`,
  `MaterialPropertyBlock.CopySHCoefficientArraysFrom(SphericalHarmonicsL2[])`,
  `LightProbes.CalculateInterpolatedLightAndOcclusionProbes(Vector3[], SphericalHarmonicsL2[], Vector4[])`,
  `LightProbes.tetrahedralizationCompleted`; URP's `UnityInstancing.hlsl` reads per-instance SH when `UNITY_INSTANCED_SH`
  (so NM_Lit's instanced variant lights each drone from its own probe).
- **bpy** as in Phase 10 (the `Builder`'s lathes, beams and boxes; numpy maps).

#### Interpretations and deviations
- **One industrial trim** (`SelvaTrim`, `_trim.py`) for every hardware piece, ordered dark to light so thin, far parts
  sample clean mips; its emissive bands light only through slots (displays, hazard lamps, sodium lamps).
- **Note lanterns.** The demo's 25 note beacons replace the 12 lantern pods: NM_Lit's per-vertex channel mode gains a
  note mode (TEXCOORD3.y = MIDI), so a lantern lights by its bar's own glow and colour, whitening when struck.
- **Drones, instanced.** `DroneSwarm` draws three `RenderMeshInstanced` calls (one per set, AR_Drone_A/B/C) from cached
  matrices, with each drone's light probe sampled at its home; a glow card at each nose (one particle system, written in
  place) stands in for the demo's bloom, so a drone's lamp reads from across the clearing. Homes keep their drift clear
  of the lamps, gantries and palms (and, under 4.2 m, of the heliconias, lanterns, speakers and machines).
- **Sightlines.** The street lamps moved off the temple's axis and the signs (−125°, −100°, 72°, 125°); the left sign
  moved to −76° and the lantern arc narrowed to ±60° so no lantern stands in front of a board (a test checks both).
- **Selva models import readable.** The first setup after a domain reload read the non-readable kit meshes as empty
  (every merged mesh came out with 0 vertices, and the scene saved that way until the next run); the Selva kit now
  imports readable like the marimba kit's. The scenes reference only the merged meshes.
- **Windows file writes.** `build_all` and `SelvaLayoutExport` write a new file and swap it in: truncating in place
  failed (EINVAL / error 1224) while another process mapped the file.
- **PERF-02 as written.** The budget test now counts what a 120° × 100° frustum at eye height touches in the worst of
  eight headings (whole merged meshes count once any part shows; the drones in full), and the whole scene ≤ 700k.
- **Speakers.** The demo's stacks carry glyph panels; ours carry the tzolk'in day signs from the calendar wheel
  (`SelvaHardware` reads `SelvaCalendar`'s drawing, declared in `DEPENDS`), lit amber on the rms slot.
- **The product PRD's glyph note** ("invented glyphs, not real inscriptions") was wrong since Phase 10's wheel; it now
  says the symbols follow Pitts and Morris and the architecture is invented after Yaxchilán and Bonampak.

#### Results
- **Blender** (triangles, budgets in the sidecars): temple 4,566 + rig 3,736, skyline 3,512; ceiba towers 3,862 / 2,822,
  canopies 1,280 each, sap 886–996, cables 6,008, fibres 210–530 per band, ground cables 2,208; heliconia 1,092, monstera
  996 (LOD1 232), fern 1,024 (280), palm 1,648 (432), mushrooms 492, lantern stalk 84 + pod 404; speakers 1,798 (both
  hands); machines 204–522, pipe rack 688, catwalk 556, street lamp 144, gantry 1,040, sluice 846, river 324, props
  68–200; drone 412; terrain 3,168 + 5,760. A full `build_all` after the build script's own change re-exported every
  kit: every PNG and sidecar came out byte-identical and the FBX differed only in their timestamps (MayaStela by a few
  bytes, as in Phase 10), so they were restored from git; a second build exported nothing.
- **Budgets** (`SelvaBudgetTests`, PERF-02 as written): the worst view from the deck **254,934 triangles in 49 draws**
  (heading 45°; limits 300k and 100), **257,010 triangles in the whole scene** (700k), **textures 139.5 MB** on Android
  with the lightmaps (256 MB). Phase 10 had 110,108 triangles in 40 draws.
- **Setup.** Run All in the open Editor (302 s, then a bake); a second Run All changed nothing and found the lighting
  current.
- **EditMode: 304/304 passed** in batch mode (297 before the follow-up). New or changed: NoteBeacons_C3ToC5_LowLeftHighRight
  (with the signs' sightlines), NoteMode_LightsOnlyItsBar, Drones_ClearOfWhatTheyCouldHit,
  Props_ClearOfDeckCatwalkAndCorridor, Towers_KeepTheTempleAndWheelInView, DroneFieldTests ×6 (replacing
  FireflyFieldTests ×3), Environment_WorstVisibleView_300k_100Draws, the lamp azimuths, the table's 91 rows, the kit
  list (SelvaMachinery, SelvaDrone) and the readable Selva import; the signage's two lines are `[OptionalReference]`.
- **Render checks** (unity-mcp, `EditorGlobals.PushIdle`, the drones drawn through `DroneSwarm.Draw`): the player view,
  the temple, the towers from above, the clearing, the catwalk, the river side, the left sign, a speaker, the lanterns
  struck (C, E, G whiten) and the drones close up and from the deck; at rest and during a strike. No pink or black
  materials. Shared with the human per milestone.
- **Docs:** the PRD (GM-20's table and notes, TECH-09, TECH-10's note mode, PERF-02, PERF-03, 5.7's trim and kits and
  the readable import, the Phase 10 tasks and tests, the revision line) and its external copy (identical); the product
  PRD (the world table, the intro, the symbols note, a revision line); the UI mockups (the world backdrop's fireflies
  are drones; the kit legend; backup "(backup before the world follow-up)", checked with headless Edge); ART_PIPELINE
  (the trim, kits that read each other); README (the world, the speakers' day signs).
- **Dev APK:** built with 0 errors (110.6 MB) in 881 s, with the emulator stopped. The first attempt failed in Burst's
  Android AOT step: Windows' application control (Smart App Control) blocked Burst's unsigned `Unity.Burst.Cecil.Rocks.dll`
  (Code Integrity event 3077) while Unity's cloud hosts didn't resolve; the retry passed. No setting was changed.
- **Swan emulator:** the human's save boots straight into Play. The player view shows the temple's steel facade, lit
  window slits and stair under the calendar wheel, the cranes' beacons, the tower ceibas and their platforms, the
  speakers with their day-sign columns, the note lanterns behind the heliconias, the deck's brocade rim and the
  marimba, and dozens of drones with their glowing lamps over the clearing; two frames 6 s apart show the drones moving.
  No pink or black materials, no managed exceptions, and this run had no `NativeLogLevelChange` fault loop.

#### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator:
- [x] The world renders from the save in the player view, the drones fly, no exceptions.
- [ ] Human, with the emulator's simulated controllers: a struck note's lantern lights (C3 far left … C5 far right) and
  whitens; the drones' halos pulse on clicks, brilliance and onsets and their drift widens in Idle; the temple's
  RESONANCIA ACTIVA screen follows a size or range change.
- [ ] Human, editor: approve the world's look from the render checks shared per milestone, or list changes.

#### Deferred until Swan devkit
- [ ] The drones' halos, the lanterns' and glyph columns' brightness, and the denser world's frame time in the headset
  (PERF-01/02 on hardware: 254,934 triangles and 49 draws in the Editor's worst view).

### Follow-up 2: a more audio-reactive world, the speakers, the ruins (2026-10-26)
The human played in the emulator and saw only the deck's ripple answer the mallets: "I want more assets in the
environment to be audio reactive too." They chose **light + motion, keeping flash safety (GM-15)**. Along the way they
asked for the rubble's rebar to go and the rubble to read as **old ruins like Palenque's**, and for the **speakers** to
stop looking low-poly ("they are close to the player").

#### What changed
- **Energy (GM-13b).** `ChannelState` keeps a slow energy per band, overall and for onsets: each strike adds to it
  (saturating at 1), so it builds while you keep playing, then falls over 1.5 s (onsets 0.5 s). Small lit parts read
  max(channel, energy), so they glow on after a strike's flash; large areas never read it.
- **Strike notes (GM-18).** `RippleBuffer` records each strike's MIDI note, its fundamental's band, strength and loop
  flag beside its ripple (`_NM_RippleNotes`); with `_NM_Energy` and `_NM_PulseShape` (speed, length, lifetime, the
  Intensity lift) these are the new globals.
- **NM_Lit (TECH-10).** `_NM_REACT`: motion weighted per vertex by TEXCOORD2 (weight, phase): a damped bounce from rest
  per matching strike (up with a nod toward the deck), a pump toward the deck, or a flutter on a band's energy, each
  optionally waiting for the strike's ripple. `_NM_PULSE`: light travelling along world height, UV0.x or the distance
  from the deck, on the emissive map (or everywhere, for thin cables). `_NM_EQ`: six bars of band energy in LED cells
  inside a UV rect. A material picks its strikes: any, band, pitch class, note, its vertex's own channel or note, or
  bands up to one. The idle glow lifts with Intensity. `ReactiveEmissionModel` mirrors the bounce and pulses.
- **The world (GM-20).** Heliconias bounce on their pitch class (7 cm, the tips most); the understory lifts as each
  ripple passes (5 cm); a note lantern bobs on its note (6 cm, the stalk from its foot, the pod on top); the woofer
  cones punch toward the deck on low and low-mid strikes (1.8 cm); the solar panels flutter with their tree's band's
  energy (8 cm at the corners); the drones hop as a strike's ripple reaches them (12 cm), their halos flaring. Pulses
  run up the sap lines in their band, up the temple's tier edges, out along the fibres and over the ground's traces with
  the ripples, and the low notes along the black cables. The machines' displays and a strip under the temple screen's
  text show the live spectrum. All of it is in the shaders and `StaticCombiner`'s UV2 except the drones (`DroneField.Hop`).
- **Blender's Motion UV set.** `_selva.Builder.moving(weight, phase)` writes it for the faces built inside;
  `export_module` moves it behind the lightmap UVs so Unity reads it as UV2. The woofer cones (by radius) and the solar
  panels (signed across each panel, so it tilts) use it; plants and lanterns get theirs from `StaticCombiner` (height,
  or the whole copy).
- **The speakers rebuilt** (1,798 → 7,106 triangles a stack): tolex cabinets with rounded edges (`bmesh.ops.bevel`, the
  flat faces kept flat), perforated grille baffles cut for their drivers (`tessellate_polygon`, so cones and the horn show
  their depth: the old flat front hid them), steel grille frames, corner protectors and handles; woofers with a bolted
  cast flange, a rolled surround glowing magenta, a curved paper cone and a domed cap (28–40 sides); an exponential horn
  with a glowing lip; two bass ports; tolex and grille mapped at true scale (no stretched faces) on a re-laid atlas.
- **The ruins.** The concrete rubble (with rebar) became weathered limestone after Palenque: bevelled, moss-crusted
  blocks (`Builder.bevel_box`) in a wall stub and a platform's corner, on their own tiling limestone (`AR_Ruins`, its
  lichen glowing with brilliance).

#### Interpretations and deviations
- **The pump pushes toward the deck, not along the normal.** Hard edges split vertices with different normals, so a
  normal-driven pump cracked the cone open; an offset from the position alone keeps split vertices together, and the
  speakers face the deck.
- **The bounce is clamped to ±1** (it was ±1.5), so a material's `_ReactAmplitude` is the furthest it moves (XR-06's
  8 cm cap means what it says).
- **Overlapping pulses share one pulse's brightness.** In the first renders a chord's three pulses summed to a white
  blowout on the ground cables; `NM_Pulse` now divides by the total weight past 1 (colours mixed). The cables pulse only
  on the low band, so a fast run doesn't light them whole.
- **GM-15.** A pulse on a large area lights only its emissive map's lines (an audit checks every Selva material); the
  Intensity lift is slow (τ 1 s) and passes the trains. Motion isn't flashing.
- **ReactiveConfig's new fields** reached the asset on the first save after the setup, which changed the lighting hash
  once; the bake after it holds.

#### Confirmed APIs
- bpy (Blender Lab MCP docs): `bpy.types.UVLoopLayers.new` / `remove`, `MeshUVLoopLayer.uv[i].vector`,
  `bmesh.ops.bevel` (geom, offset, offset_type, segments, profile, affect, clamp_overlap → faces),
  `bmesh.ops.delete(context="FACES_ONLY")`, `mathutils.geometry.tessellate_polygon` (nested outlines are holes).

#### Results
- **Blender:** speakers 7,106 triangles a stack (budget 8,000; was 1,798); canopies 1,280 each (unchanged, now with
  Motion UVs); ruins 308 and 352. Only the speakers, the canopies and the ruins changed: the other re-exported FBX
  differed only in their timestamps (MayaStela by Blender's version, as before) and were restored from git.
- **Budgets** (`SelvaBudgetTests`): the worst view from the deck **278,314 triangles in 50 draws** (heading 45°; limits
  300k and 100; was 254,934 in 49: the speakers and the ruins' draw), **280,390 in the whole scene** (700k),
  **textures 143.3 MB** on Android (256 MB).
- **Setup and bake.** Run All, then the bake (72–124 s each time here); a second Run All changed nothing and found the
  lighting current.
- **EditMode: 319/319 passed** in batch mode (304 before). New: `ReactiveMotionTests` ×12 (energy builds, saturates,
  falls and scales for loops; the fundamental's band; strike notes without allocations; every match kind; the bounce
  from rest, its lag and ripple wait, within ±1; pulses travel and fade, a chord as bright as one; the Intensity lift
  under the 5 and 10 Hz trains; small slots held up by energy, safe slots never), `ReactiveWorldTests` ×2 (every
  moving material within XR-06's cap, large-area pulses on their map, the moving merged meshes carry their weights),
  `DroneFieldTests.Hop_WavesOutFromTheStrike_AndSettles`; the table's 92 rows (the ruins). One expectation of mine was
  wrong on the first run (the energy after four soft strikes) and was corrected to what it means.
- **Render checks** (unity-mcp; `EditorGlobals.PushStrikes` plays a C–E–G chord and a six-note run through the game's
  own reactive state; frames at rest, 0.1, 0.3 and 0.8 s after the chord, during the run and after; amplified frame
  differences show what moved and lit): the player view, the towers from below, the catwalk side, a speaker close up,
  a woofer, the temple screen (its spectrum strip), the ruins. Fixed from them: the chord's white blowout on the cables;
  the dark first frame after opening a scene was the render's warm-up, not the world. No pink or black materials.
  Shared with the human: the speakers before and after.
- **Docs:** the PRD (GM-13b, GM-15, GM-18, GM-20's speakers, props and "Playing", XR-06, TECH-10, 5.7's Motion UV set,
  the Phase 10 tests, the revision line) and its external copy (identical); the product PRD (the world table, how the
  world reacts, a revision line); the UI mockups' band legend (the cones, the calendar instead of the mandala, no
  fireflies; backup "(backup before the reactive world)"); ART_PIPELINE (audio motion, rounded shapes); README.
- **Dev APK:** built with 0 errors (116.8 MB) in 1,140 s, the emulator stopped.
- **Swan emulator:** the human's save boots into Play: the temple with its screen's spectrum strip, the new speaker
  stacks either side (rounded cabinets, horns, glowing woofers), the lanterns, heliconias, drones and the marimba. No
  managed exceptions; only the emulator's usual OpenXR extension probes and PICO OS telemetry without a network.

#### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator:
- [x] The world renders from the save in the player view, the new speakers and the spectrum strip show, no exceptions.
- [ ] Human, with the emulator's simulated controllers: strike notes and chords and watch the heliconias of that note
  bounce, its lantern bob, the speaker cones punch on low notes, light climb the temple's tiers and the trees, the
  drones hop, the machines' and temple screen's spectrum move; play a fast run and see the glow build and fall.
- [ ] Human, editor: approve the speakers and the ruins from the renders, and the reactions' strength, or list changes.

#### Deferred until Swan devkit
- [ ] The motion's comfort and the pulses' brightness in the headset; frame time with the vertex motion and the
  heavier speakers (PERF-01/02 on hardware: 278,314 triangles and 50 draws in the Editor's worst view).

### Follow-up 3: the notes' colour, a stronger temple and speakers (2026-10-26)
After follow-up 2 the human asked for the pyramid to react more strongly and take the colour of the note being played,
for the whole environment to react more heavily and show more colour, and for the speakers to react more strongly
**without** changing colour.

#### What changed
- **The note tint (GM-18).** `NoteTint` (plain C#, allocation-free) keeps the hue of the notes just played (each at full
  brightness, a 0.4 s memory, the latest weighted most) eased over 0.3 s, and the swell: the overall energy × 2.5
  eased over 0.3 s. `_NM_NoteTint` = (hue, swell). A melody paints each note's colour; fast playing blends them.
- **NM_Lit.** Per material, `_TintAmount` and `_TintSlots` lean the slots toward the hue at their own brightness, and
  `_SwellLift` lifts them with the swell. No keyword: zero turns it off. The fill (`_FillHeight` > 0, the temple)
  lifts the emission below a soft line that rises with Intensity × 1.5 + the swell × 0.3. Pulses keep more of their
  note's colour (15 % whitened, was 35 %). Mirrors: `ReactiveEmissionModel.Tinted`, `SwellLift`, `FillLevel`.
- **The world.**
  - The temple takes the notes' colour most: 0.85, lifting 0.5, its fill 0.8 to its ~43 m.
  - The cranes 0.6 and the skyline's windows and edges 0.5 follow.
  - So do the canopies, the ground's traces, the river and the calendar wheel (0.6), and the deck's seams (0.4).
  - Pulses in the note's colour run up the whole temple (windows, edges, friezes; gain 5, was edges only at 2.5), and
    brighter elsewhere (sap and fibres 4.5, ground 3.5, cables 2); pulses are 2 m long (was 1.4).
  - Energy builds faster (0.5 a strike, was 0.35); the Intensity lift is 1.0 (was 0.8).
- **The speakers keep their magenta.**
  - Their rings answer every note: the row moved from the low band to rms, held up by the overall energy. Only the low
    band's notes (110–200 Hz) used to light them.
  - Their cones pump on every strike (3 cm, was 1.8 cm on the low bands only).
- **Setup migrations, so later tuning stays:** ReactiveConfig values still at follow-up 2's defaults take the new ones,
  and the ring row moves off the low band once (Phase 9's pattern).

#### Interpretations and deviations
- **GM-15 holds.** The temple is a large area, so its colour glides rather than jumps: a test runs alternating red and
  blue strikes at 5 and 10 Hz at every reactivity level, and the hue and swell each swing ≤ 0.10. Renormalising the
  blended hue (to keep a fast run saturated) doubled that swing, so a fast run stays a pastel blend.
- **The first temple render washed out** under a fast run (the swell lift and fill boost multiplied up to 5×); they
  were lowered to 0.5 and 0.8.
- **`line` is reserved in HLSL** (a geometry-shader primitive): the fill's variable is `fillLine`.

#### Results
- **Render checks** (unity-mcp, `EditorGlobals.PushStrikes` now plays the tint too). Frames: at rest, after an F4, after
  a B4 and during a fast run, from the player view, the temple, a speaker, the towers from below and the catwalk side.
  - After F4 the tint is (1.00, 0.01, 0.01) and the swell 0.73: the temple turns red, roof comb and calendar included.
  - After B4 it is (0.24, 0.77, 0.77) at 0.92: teal, the lower tiers brightest as the fill rises.
  - A fast run blends to a pastel and lights the temple to its summit.
  - The speakers stay magenta, their rings lit on every note. No pink or black materials.
  - Shared with the human: the temple at rest, after F4, after B4 and during the run.
- **Setup and bake.** Run All, then the bake; a second Run All changed nothing and found the lighting current.
- **EditMode: 324/324 passed** in batch mode (319 before). New `NoteTintTests` ×5: a note's own hue at full brightness,
  swelling within 0.3 s and fading; a melody's colours; the alternating red/blue trains at 5 and 10 Hz at every level;
  the mirror (brightness kept, amount and swell, fill level, swell lift); no allocations. `ReactiveWorldTests` now lists
  the tinted materials (not the speakers) and only the temple filling; the energy tests read the config's gain.
- **Budgets** unchanged: the worst view 278,314 triangles in 50 draws; the tint and fill are a few ALU per vertex and
  per pixel, no draws.
- **Docs.**
  - The PRD (GM-13b, GM-15, GM-18, GM-20's speakers and "Playing", XR-06, TECH-10, the tests, the revision line) and
    its external copy (identical).
  - The product PRD (the speakers and temple rows, "the world takes your notes' colour", a revision line).
  - The UI mockups' band legend (the rings left the low line; backup "(backup before the note tint)"); README.
- **Dev APK:** built with 0 errors (117.0 MB) in 806 s on the second try. The first failed in Burst's Android step:
  Windows' application control blocked `Unity.Burst.Cecil.dll` again (the 2026-10-25 block). No setting was changed.
- **Swan emulator:** the new build installs and boots from the save into play: the temple, the speakers, lanterns,
  heliconias and the marimba. No managed exceptions. The emulator stays open for the human's controller checks.

#### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the emulator:
- [x] The world renders from the save, no exceptions.
- [ ] Human, with the simulated controllers:
  - play single notes: the temple takes each note's colour within half a second and the lower tiers light up;
  - play fast: the temple lights to its summit and the colours blend;
  - the canopies, the ground's circuits, the river and the calendar follow the colour;
  - the speakers keep their magenta, their rings flaring and cones punching on every note.
- [ ] Human: whether the colour and the reactions are strong enough now, or what to change.

#### Deferred until Swan devkit
- [ ] The tint's and the temple's brightness in the headset, and the motion's comfort.

## Phase 11 — Looper & metronome

The human chose (2026-10-26) a **PLAY/STOP tile** on the console beside UNDO and CLEAR (the mockup gets it too).

### Confirmed APIs (read from the installed source)
- **XRI 3.4.0:** `XRPokeInteractor.pokeDepth` (default 0.1 m) goes into `TrackedDeviceModel.pokeDepth`, which `TrackedDeviceGraphicRaycaster` uses as its sphere-cast radius for poke. Poke direction filtering: its poke logic presses along the canvas's −z within 89.9°. The raycaster skips graphics with `depth == -1` or `raycastTarget` off, and reversed graphics with `ignoreReversedGraphics`.
- **Unity:** `AudioSource.PlayScheduled(double)` and `AudioSettings.dspTime`; `Selectable.IsPressed()` (protected; `UiButton.IsHeld` exposes it); `InputAction.IsPressed()`; `TMP_Text.GetPreferredValues(string)` and `SetCharArray`; `VertexHelper.AddVert`/`AddTriangle` in `Graphic.OnPopulateMesh`.

### Interpretations and deviations
- **One time base (GM-26).** `LoopStart` is the DSP time of offset 0. Each event keeps an integer next-cycle index, and every occurrence is LoopStart + k × length + offset computed fresh in doubles, so a 10-minute run doesn't drift. Notes recorded in an overdub first play on the next cycle (never doubling the live strike). Occurrences missed in a hitch longer than the 60 ms lookahead are skipped (`LoopPlayer.Dropped`).
- **The cases the spec leaves open**, decided and recorded in GM-26:
  - REC while Armed disarms; REC while Stopped restarts at offset 0 and overdubs.
  - PLAY/STOP while Recording closes the loop and stops; while Overdubbing it commits the layer and stops. An overdub with no notes is dropped.
  - UNDO while Armed or Recording → Empty; while Overdubbing it drops that layer.
  - A pause during a recording excludes the paused time; the loop and the metronome's grid shift by the pause. PLAY realigns the metronome so offset 0 falls on the beat it was recorded on.
  - The metronome starts off each session; turning it on puts beat 1 a lookahead ahead. A BPM change keeps the count from the next beat. BPM is saved (`BpmLast`).
- **Scheduled voices.** `VoiceAllocator` gains a `Scheduled` state: the voice counts toward its note's limit from the moment it's reserved, a dead stroke or StopAll doesn't fade it, and it's promoted to Playing 50 ms after its DSP start (so the clip-ended check never sees it before it starts). `VoicePool` ignores loop strikes on the bus (the looper scheduled them) and cancels every scheduled voice on pause.
- **Loop notes and the world.** A loop note sounds at its bar (the nearest end bar after a range change) and, when heard, goes back on the StrikeBus with FromLoop for bars in range. The 0.6 scaling of the glow, reactive state, ripples and RESONADOR channels, and Surge ignoring loops, were already in place (Phase 3); `LoopReactiveTests.LoopStrike_GlowScaled0_6` adds the glow's.
- **Haptics.** A or X plays LooperToggle on that hand; console buttons keep UiPress (no double buzz). The console's CLEAR needs the same 1.0 s hold as X, and its fill shows whichever hold is further along.
- **The console (UI-08)** is 560 × 360 units at 0.929 mm per unit (520 × 335 mm), so a 54-unit target is 50 mm (UI-01). From the mockup:
  - REC is 96 units; the tiles shrank from the mockup's 76 to 64 so PLAY/STOP fits; the BPM buttons grew from 44 to 54.
  - The metronome toggle (60 × 34) gets an invisible 60 × 54 hit area (`UiHitArea`).
  - The status chip resizes to its text on state changes only. The time reads position / loop length, or / 0:32 while there is no loop.
  - Lanes are one mesh each (`LooperLaneGraphic`), rebuilt only when a layer or its note count changes; the playhead and recording fill are images.
- **Poke depth.** Both XRPokeInteractors now poke 10 mm deep (`UIConfig.PokeDepthMm`; they were at XRI's 0.1 m default).
- **The stand.** Phase 9's stand stood beside the instrument where the v1.1 console was meant to go. It now stands under the console, turned with it (`SidePanelPose.StandUnder`), at every size and on either side. `StandBehind` replaces `StandEndGap` and `StandDepth`.
  - The kit's bracket is a plate tilted 20° from horizontal (made for v1.1's lectern), and the V2 console stands 20° from vertical. At 2 cm behind, the plate's front edge came through the panel in the render check.
  - At 5 cm behind, it meets the console's back about 1 cm behind the panel: from the player's view the console is clean, and the bracket reads as a mount.
  - A bracket made for this pose (parallel to the panel) would need a Blender kit change: a possible follow-up.
- **Not done:** a scripted run against the real DSP clock in the Editor (the FakeDspClock tests cover the scheduling arithmetic; the device checks cover the audio).

### Results
- **EditMode: 370/370 passed** in batch mode (324 before). New:
  - `LoopRecorderTests` ×11, `LoopPlayerTests` ×8, `MetronomeTests` ×5, `LooperEngineTests` ×3, `LooperAllocationTests` ×1;
  - `VoiceAllocatorTests.Scheduled_CountsTowardPerNoteLimit`, `TapHoldButtonTests` ×4, `LooperLaneTests` ×3, `LooperFormatTests` ×2, `LoopReactiveTests` ×1, `LooperStandTests` ×4 (two sizes × two sides);
  - `UiPrefabTests`: the console wired, at its scale, its glyphs, every target ≥ 54 units; `[OptionalReference]` fields may stay empty in a prefab.
- **Setup.** Run All runs cleanly in batch mode; a second run changed no asset. It generates `PH_Click` and `PH_ClickAccent` and the REC's `UI_RoundLine` and `UI_GlowRound`, and builds `Prefabs/UI/LooperConsole`. In Bootstrap it adds the Looper root (LooperService with two click sources, LooperInputRouter) and the console under the InstrumentAnchor, and wires the PanelRouter, the stand and the poke depth.
- **Render checks** (batch mode with graphics, a temporary script driving the engine on a fake clock):
  - the console in every state: Ready, Armed, Recording on the metronome's grid, Playing 1 of 4, Overdub · layer 2, Playing 4 of 4 with REC dimmed, Stopped with PLAY;
  - the player's view of the Standard marimba with the console and its stand at the high end, and side and back views.
- **Docs.** The PRD (GM-11b's stand, GM-26/GM-27's decisions, UI-08 as built, the tests, the revision line) and its external copy (identical); the product PRD (section 8 and a revision line); the UI mockups ("Looper console" and "Looper states": the PLAY/STOP tile, a Stopped state, 64 px tiles, 54 px BPM buttons, BPM 100 ± 5; backup "(backup before Phase 11 looper)"), checked in headless Edge.
- **Dev APK:** built with 0 errors (117.0 MB) in 781 s, with the emulator stopped; `ProjectSettings.asset` restored after the batch build.
- **Smart App Control.** From about 20:44 on 10-26 Windows blocked the emulator's unsigned `qemu-system-x86_64.exe` (Code Integrity event 3077, shown as "Could not launch … Invalid argument"); it had started at 17:08. Retries, the VPN off, a DNS flush and a Windows restart didn't change it, and no security setting was changed. It still blocked at 01:24 on 10-27 and allowed it at 01:26, with nothing changed on our side.
- **Swan emulator** (10-27): the APK installs and boots from the save into Play.
  - Turned toward the high end, the console stands beside the marimba on its stand: the post behind the panel, the bracket hidden.
  - It shows "Armed · play a note" (one of the injected key presses reached REC), PLAY dimmed with no loop, UNDO and CLEAR live, the metronome off with "Free timing" and 100 BPM.
  - The lanes' 1-unit outlines are faint at real scale, as in the mockup. No managed exceptions.
- **The PICO SDK's fault loop (Phase 10's known issue) now causes an ANR.**
  - On the first launch `SysActivity.NativeLogLevelChange` (the `loglevel_refresh` broadcast) faulted in a loop on the Java main thread. An injected key press then waited 5 s, and Android showed "Neon Marimba isn't responding" (`/data/anr`: "Input dispatching timed out").
  - The system dialog outlived a force-stop. `adb reboot` shut the emulator down instead of restarting it. Starting it again gave a clean launch.
  - A player who presses a button during the loop would see the same dialog; it's in the PICO SDK 6.1.1, not project code.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
- [x] Emulator boot into Play with the console and its stand at the dominant side; no managed exceptions.
- [ ] Human, with the simulated controllers (the v1.1 Phase 7 checklist):
  - tapping REC with the mallet tip (or pressing A) arms it; the first note starts recording; REC again loops the phrase seamlessly;
  - overdubbing adds a second, third and fourth layer; a fifth shows "Loop: 4 layers max";
  - UNDO (or tapping X) removes the last layer; holding CLEAR (or X) for a second empties the loop, and the tile fills while held;
  - PLAY/STOP stops the loop and starts it again from the top;
  - loop notes light their bars more dimly and ripple the world more gently than live notes; Surges come only from live playing;
  - the metronome at 100 BPM clicks in time (accent on beat 1, the beat dots follow); a loop recorded with it lands on whole bars and stays in sync with the clicks for 2 minutes; − and + step by 5;
  - pausing stops the loop and the clicks; resuming continues where it was;
  - no accidental pokes while playing the high notes.
- [ ] Human: approve the console and its stand from the render checks, or list changes.

#### Deferred until Swan devkit
- [ ] The console's reach and poke feel at its real scale, the clicks' level against the marimba, and the loop's timing on device audio.
- [ ] The PICO SDK's `NativeLogLevelChange` fault loop, now able to raise an ANR: check it on the Swan devkit and with a newer PICO SDK, and report it to PICO.
- Perf gate: none (hardware); Phase 12 measures a 4-layer loop with a Surge.

## Phase 12 — Performance & comfort

The human chose (2026-10-27) **everything but the device**:
- do the audits, settings, budgets, logging and probes now;
- build the prediction and bloom experiments as development switches;
- leave the frame-rate gate and the feel tests for the Swan devkit. The emulator renders at 2–3 FPS (since Phase 3).

When the UI was over PERF-07, the human chose **a sprite atlas for the UI**.

### Confirmed APIs (read from the installed source)
- **PICO SDK 6.1.1:**
  - `FoveationLevel` (None = −1, Low, Med, High, TopHigh), `PXR_ProjectSetting.foveationLevel` and `.enableETFR`;
  - `PXR_Manager` applies the project setting on Unity 6 (`PXR_SrpFoveationRendering.TryApplyProjectSettings`, retried until the display runs);
  - `PXR_FoveationRendering.SetFoveationLevel(level, isETFR)` / `GetFoveationLevel()`; `PXR_System.GetSystemDisplayFrequency()`.
- **URP 17:**
  - `Bloom` (`threshold`, `intensity`, `highQualityFiltering`, `downscale` with `BloomDownscaleMode.Half`);
  - `VolumeProfile.Add<T>` / `TryGet<T>`, `VolumeParameter<T>.Override`;
  - `UniversalRenderPipelineAsset.supportsMainLightShadows` (set through `m_MainLightShadowsSupported`); `GetUniversalAdditionalCameraData()`.
- **Unity:**
  - `SpriteAtlasAsset` (`Add`, `Save`), `SpriteAtlasImporter` (`packingSettings`, `textureSettings`, `SetPlatformSettings`, `includeInBuild`), `SpriteAtlasUtility.PackAtlases`, `EditorSettings.spritePackerMode = SpriteAtlasV2`, `SpriteAtlas.CanBindTo`;
  - `TextureImporter.GetAutomaticFormat("Android")`; `AudioSettings.GetDSPBufferSize`; `Is.Not.AllocatingGCMemory()`.

### Interpretations and deviations
- **Most of PERF-04 was already enforced** (Phase 0: MSAA 4, HDR off, scale 1, SRP Batcher, no depth or opaque texture, Vulkan, multiview; Phase 1: 90 Hz with a 72 Hz floor). New: fixed foveation at **Med** (it was off), and **no main-light shadows** on the URP asset (PERF-03; nothing cast them). Now tested (`PerformanceSettingsTests`).
- **The UI atlas (PERF-07).** The whole worst view had 57 transparent draws against 40. The panels alone took 39, since every shape sprite and icon was its own texture.
  - The shape sprites and line icons are now one uncompressed Sprite Atlas (`Assets/Art/UI/UI_Atlas`: no rotation, no tight packing, padding 4, no mipmaps), and the Sprite Packer mode is Sprite Atlas V2 (a project setting the human approved).
  - Options draws in 5 batches (was 16), the looper in 5 (14), the RESONADOR in 4 (6).
- **The flash audit's random stream.** A seeded random stream at 12/s swings a register by up to 0.16 within a second, because the notes wander between registers. That's the music's rise and fall, not flicker.
  - So random playing is held to WCAG 2.3.1's general-flash count: at most 3 flashes a second, a flash being a pair of opposite changes of at least 0.10. It passes at every level.
  - The 10 Hz roll and the trains keep the stricter ≤ 0.10 swing in every 1 s window.
- **The key colour's speed (GM-13).** The first note far from the start hue moved a colour channel 0.502 in 0.33 s at Calm (limit 0.5), and easing it more slowly didn't bound it.
  - The hue now turns at most `KeyHueMaxSpeed` 90°/s; `KeyHueTau` stays 0.8.
  - The field is new, so `ReactiveConfig.asset` is unchanged.
- **LatencyProbe** measures what the PRD asks (frames from detection to `Play()`, 0 by construction since VoicePool plays in the strike's call) and logs the output buffering (DSP 256 × buffers / 48 kHz). The real strike-to-ear latency needs the devkit.
- **Prediction** (GM-05) was implemented in Phase 2 and stays at 0. New tests prove 10 ms fires one frame early with no double, and that stopping 2 cm above the bar never fires at 10 or 20 ms. The feel test needs a headset.
- **LOD.** `SelvaConfig.CeibaLod1Radius` was never read and is gone from the code. The asset keeps the stale field, because rewriting it would change the bake's inputs. Understory LOD1 stays at 12 m; far ceibas are impostor cards at 30–73 m, and NM_Impostor reads only flash-limited channels (now tested).
- **GM-20's exclusion list** is already empty since the Phase 10 follow-up: nothing to restore.
- **The bake.** The lighting stamp hashes `ReactiveConfig` and `SelvaConfig`'s scripts, so the code changes made it stale; the lighting was re-baked in batch mode.
- **`PH_Fade.mat`'s render queue** flips from 4000 to 3000 when URP's material postprocessor reimports it; Phase 1's setup puts it back (Run All).

### Development builds: the experiments (for the devkit)
`DevExperiments` reads `neonmarimba_dev.json` from the app's files folder at start (development builds on a device only):

```json
{ "PredictionMs": 10, "Bloom": true, "Foveation": "High" }
```

- Push it with `adb push neonmarimba_dev.json /storage/emulated/0/Android/data/com.uaybalam.marimba/files/` and restart the app.
- Delete it to go back to the shipped settings.
- Build the development APK with `NM_DEV_BUILD=1`.
- `adb logcat -s Unity` shows `[NeonMarimba] Dev experiments: …`, `Frame time: …` every 10 s, and `LatencyProbe: …`.

The matrix to run on the Swan:

| Experiment | Settings | Measure | Keep if |
|---|---|---|---|
| Prediction | 0, 10, 20 ms | the same 2-minute phrase: feel, and phantom notes when stopping just above a bar | the human prefers it with no phantom notes; else 0 |
| Bloom | on vs off | `Frame time` in the worst view (the temple during a Surge, Options open, 4-layer loop) | ≤ 10.0 ms: a candidate for a PRD revision, never shipped in this phase |
| Foveation | Med (shipped) vs High | bar labels and panel text sharp at the view centre; frame time | Med unless High is as sharp and faster |

### Results
- **EditMode: 401/401 passed** in batch mode (370 before). New:
  - `AllocationTests` ×9: DeadStrokeDetector; VoiceAllocator; ReactiveState with FlashLimiter, DensityMeter and SurgeMeter; HarmonyAnalyzer; PaletteBlender; BarGlowState; NoticeQueue; ScaleMath; the looper console's formatting and lanes. 0 B over 1,000 calls each; no findings to fix.
  - `FlashSafetyAuditTests` ×5, `StrikePredictionTests` ×3, `PerformanceBudgetTests` ×4, `PerformanceSettingsTests` ×3, `DevToolsTests` ×3.
  - `ComfortAuditTests` +4: every sweep in the scenes ≤ 2°/s, no orbits ship; no scrolling material; snap turn 45°, menus 1.2–1.8 m, fades ≤ 0.35 s; far-ceiba cards on safe channels.
  - `SelvaBudgetTests` now shares `SceneBudget` with the whole-view test.
- **Budgets:**
  - PERF-02's whole worst view: **318,374 triangles** (world 278,314 at 45°, marimba 35,140, UI 4,920) in **98 draws** (world 50, Bootstrap 32, UI 16); limits 400k and 150.
  - PERF-07: **34 transparent draws** (limit 40; 57 before the atlas) and **96 particles** at most (the drone halos; limit 800).
  - PERF-09: **170.7 MB** of textures for everything the build scenes use (limit 256 MB); every project texture is ASTC on Android except the named uncompressed set.
- **Setup:**
  - Run All, then the lighting bake (36 s in batch mode, re-stamped), then Run All again: the second run changed no asset.
  - Phase 12's setup sets foveation Med and turns main-light shadows off; it builds `UI_Atlas`, `PH_BloomExperiment` and Bootstrap's `DevTools` root (FrameTimeLogger, LatencyProbe, DevExperiments, the disabled bloom Volume).
- **Docs:**
  - the PRD (GM-13's hue speed, GM-15's audit, PERF-02/03/04/07/09 as built, Phase 12's as-built list, the revision line) and its external copy;
  - the product PRD (a milestone 12 line). No UI mockup change: nothing a player sees changed.
- **APKs** (with the emulator stopped; `ProjectSettings.asset` restored after each):
  - release built with 0 errors (116.2 MB, 1,082 s), at `Builds/NeonMarimba.apk`;
  - development (`NM_DEV_BUILD=1`) built with 0 errors (145.0 MB, 1,728 s), at `Builds/NeonMarimba-dev.apk`.
- **Swan emulator, development build:**
  - It boots from the save into Play. With `{ "PredictionMs": 10, "Bloom": true }` pushed, its log shows `Dev experiments: prediction 10 ms`, `bloom on`, `LatencyProbe: output buffering 256 × 4 samples at 48000 Hz ≈ 21.3 ms` and a `Frame time` line every 10 s.
  - The emulator's frame times are meaningless: it reports a 60 Hz display and renders at a few FPS. The world renders with the bloom on; there are no managed exceptions.
  - The PICO SDK's `NativeLogLevelChange` fault loop ran on this launch too (40 reports, no ANR).
  - Afterwards the file was removed and the release build reinstalled.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the Editor and the emulator:
- [x] Budgets (PERF-02, PERF-07, PERF-09), settings (PERF-03, PERF-04), allocations (PERF-05), flash safety (GM-15), comfort (XR-06) and prediction logic, in EditMode tests.
- [x] Emulator: the development build boots into Play, and its log shows the experiment, latency and frame-time lines.

#### Deferred until Swan devkit
- [ ] 3 minutes of dense two-mallet playing, a Surge and a 4-layer loop hold 90 Hz on the Metrics HUD and in `Frame time` lines (no frames over budget).
- [ ] `LatencyProbe` reports 0 frames on device; the strike-to-ear latency by ear.
- [ ] Bar labels and panel text sharp at the view centre with foveation Med (and the High comparison).
- [ ] The prediction (0/10/20 ms) and bloom experiments above.
- [ ] Two 15-minute sessions at the default settings cause no discomfort, and a Calm session reads as gentle.
- Perf gate: PERF-01 needs the devkit. If 90 Hz is unreachable after the fixes, set 72 Hz and log it.

### Follow-up: the side panels beside the player, bigger; the stand's shading (2026-10-27)
At the human's request from the emulator: the looper console was too far to reach (about 1.5 m, past the marimba's high end). Move it beside the player so they just turn to their right, keep it out of the marimba, and do the same for the RESONADOR. Make both bigger, and fix a streak in the stand's base.

- **Placement** (`SidePanelPose.BesidePlayer`, replacing the end-of-frame pose, UI-08 and UI-12):
  - each panel's center is 0.75 m from where the player stands, straight out to the side and facing them: the console on the dominant side, the RESONADOR on the other;
  - its nearest point stays 0.08 m on the player's side of the naturals' front edge (5 cm clear of the front fascia's lip). When the marimba is too close for 90°, the panel swings back just enough. With the 700 mm panels: 90° at 0.45 m (the farthest distance), 100.6° at the default 0.30 m, 108.4° at the closest 0.20 m;
  - it no longer depends on the size or the octave slide, only on the distance and handedness. The stand follows the console.
- **Height:** then, at the human's request (the marimba felt too big beside them), both panels rose from 10 cm to 40 cm above the naturals' top, like monitors over the marimba. The height follows the play height. The stand's bracket rose with the console (`StandHeight` 0.085 → 0.385, migrated by Phase 11's setup).
- **Size:** both panels use UI-01's 1.25 mm per canvas unit, so 700 × 450 mm (the console was 520 mm wide, the RESONADOR 420 mm). Their layouts in canvas units are unchanged; the console's smallest target is now 67.5 mm. `UIConfig` version 5 resets the asset to the defaults; only the side panels' fields changed.
- **The stand's shading:**
  - The base's top was a shallow cone lofted into the post. Its texture band ran 4 mm along the loft but was stretched across the 13 cm top, so the trim's normal map turned into radial streaks, with the band's wrap seam on one side.
  - The base is now a puck with a bevelled edge and a flat top, capped and mapped from above; the post stands on it.
  - It stands within reach now, so its outlines are round: 24 sides for the base, 16 for the post (208 → 406 triangles; budget 450).
  - Rebuilt with `build_all.py --only MarimbaHardware`. The other hardware FBXs differed only in their export timestamps, so they were restored.
- **Docs:** the PRD (GM-11b's stand, UI-08, UI-12, a revision line), its external copy and the product PRD. The mockups needed no change: they lay out the panels in canvas units and don't show where they stand.
- **Verified:**
  - EditMode: 395/395 in batch mode. The old end-of-frame pose test (18 cases) is replaced by `SidePanelPoseTests.BesideThePlayer_ClearOfTheMarimba_FacingThem` (12 cases: both panels, both sides, the closest, default and farthest distances). It checks every corner clear of the marimba, the radius, 90° when there's room, swinging back only as far as needed, at most 115°, and facing the player. `LooperStandTests` now checks the stand's base clear of the fascia; `UiPrefabTests` checks the 700 mm panels.
  - Run All (UIConfig reset to version 5, both prefabs rebuilt, the new stand imported).
  - Renders in the Editor (before the height change) in Selva at the default distance: turned right to the console, turned left to the RESONADOR, top-down, from behind, and the stand's base, which now shades evenly.
  - After the height change: Run All (UIConfig reset again, `StandHeight` migrated) and EditMode 395/395. The release APK built with 0 errors (116.2 MB, 1,711 s) and is installed in the Swan emulator; how it looks and feels is for the human to check with the simulated controllers.

## Phase 14 — Tumba de Pakal: two worlds and the gray box

PRD v2.1 (2026-10-28). The human asked to build the standalone's second world, Tumba de Pakal, in the project "as close as possible to the standalone", and chose:
- Pause › Choose a world plus the B/Y quick switch;
- Phases 14–16, with Phase 13 keeping its number;
- the lid's line drawing as public-domain art, with no line-art fallback.

### Confirmed APIs
- No new PICO SDK, XRI or bpy APIs this phase. Unity: `FormerlySerializedAs` (renaming `ReactiveGlobals._selva` to `_defaultWorld` keeps Bootstrap's reference), `EditorBuildSettings`, and the `SerializedObject` wiring the setup already uses.

### Interpretations and deviations
- **A look per world without touching Selva's bake.** The fog and key light come from the active world's config.
  - `WorldLook` reads them from `SelvaConfig` or `PakalConfig`, and `ScenarioDefinition.World` names the config.
  - `SelvaConfig.cs` is unchanged: an interface on it could have changed the lighting stamp's inputs and made Selva's lightmaps stale. Its asset is unchanged too.
  - `ReactiveGlobals` copies the look on every `ApplyScenario` (a struct, nothing allocated per frame) and falls back to its `_defaultWorld` (SelvaConfig) when a definition has none.
- **No first-run world select.** The human's choice says the first run plays straight into Selva. `GameFlow.SelectPending` and the router's first-run branch are gone (they were only reached with more than one shipping world). Pause › Choose a world and B/Y are on, because two worlds ship (`OffersWorldSelect`).
- **Setup order.** Phase 3 marks Pakal as shipping before Phase 14 has built its scene, so Phase 7's Build Settings take only the shipping scenes whose files exist. Phase 14 rewrites Build Settings once it has saved `Scenario_Pakal`.
- **Coordinates.** `PakalLayout` is the standalone's `LAYOUT` with z negated (it looks down −Z; the player here faces +Z, toward the lid). `PakalLayoutTests` pins the conversion against the standalone's numbers.
- **The crypt's bed.** It's `AmbienceGenerator`'s placeholder `PH_Amb_Pakal` this phase: the stone's hum, drips and air, all unpitched. The plan's `PakalBedGenerator` (its own bed) moves to Phase 16 with the rest of the sound. The other worlds' beds regenerate byte-identical.
- **The gray box** uses the v1.1 unlit shaders, as Selva's did in Phase 7. So the crypt's fog shows only on the marimba until Phase 15's NM_Lit art.
  - GM-19 is met by the gray box: the hex-tiled ripple dais, the sky card up the stairway, the mask's twelve pitch-class columns from C (left) to B (right).
  - The Low/Mid/High reactors are the lid (safe low), the lords (safe global) and the mask (its lanes). Surge and Idle come in Phase 16.
- **Budgets per world.** `PerformanceBudgetTests` takes the scenes from Build Settings: the worst view is each world in turn with Bootstrap, and particles are Bootstrap plus the busiest world. Textures stay a whole-build sum (PERF-09). The comfort audits (sweeps, scrolling) cover every built scene.
- **`PH_Fade.mat`** flipped from 3000 to 4000 again in Run All (Phase 12's note). It's restored to the committed state, as is `ProjectSettings.asset` after each batch run.

### Results
- **EditMode: 407/407 passed** in batch mode (401 before). New tests:
  - `ShippingTests`, rewritten: Selva and Pakal ship; Build Settings are Bootstrap, Selva, Pakal; their looks and eyebrows; the first run plays without a select.
  - `WorldLookTests` ×3.
  - `PakalLayoutTests` ×5: the z flip, the lid rising toward the mask, the lords facing the middle in channel order, moving elements outside 2.5 m, `LayoutJson_UpToDate`.
  - `ScenarioSwitcherTests.TwoShippingWorlds_WrapBetweenSelvaAndPakal`, `ProgressServiceTests.Pakal_RecordedAndKept`.
  - `SceneWiringTests` for `Scenario_Pakal`.
  - `UiPrefabTests`: two cards, the eyebrow wired.
- **Budgets:**
  - Selva's worst view is unchanged at 318,572 triangles and 98 draws.
  - Pakal's gray box: 41,676 triangles and 58 draws, 22 transparent.
  - Textures: 170.7 MB for the build.
- **Setup:** Run All through Phase 14: `PakalConfig`, `Pakal.asset` and its card, `ArtSource/pakal_layout.json`, 12 PH_Pakal_ meshes and 7 materials, and `Scenario_Pakal.unity` in Build Settings. `selva_layout.json` and Selva's scene and lightmaps are unchanged.
- **Docs:**
  - the PRD v2.1 (2.3, GM-30, Phases 14–16 and the rest; v2.0 archived), its external copy and `CLAUDE.md`'s summary line;
  - the product PRD v2.1, with the milestone statuses brought up to date;
  - the UI mockups (backup "(backup before Tumba de Pakal)"): World select's Tumba de Pakal card, its line for two worlds, the B/Y hints and the ray on the new card; the pause Controls' "Next / previous world · B · Y"; the old worlds' banners. Verified with headless Edge screenshots.
  - In the standalone's notes, the lid drawing is no longer called a placeholder.
- **APK:** the release built with 0 errors (116.4 MB, 886 s) with the emulator stopped.
- **Swan emulator:** the build is installed. With the save's `LastScenario` set to 5, it boots straight into the Tumba de Pakal gray box (the vault, the lid at 68°, the mask's columns, the lords' markers, the sarcophagus) with the marimba on the dais; the log shows no managed exceptions.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the Editor and the emulator:
- [x] Both worlds ship and are in Build Settings; the switcher wraps between them; the visited mask and last world include Pakal (EditMode).
- [x] The build boots into the crypt's gray box from the save.

Human, with the emulator's simulated controllers:
- [ ] Pause › Choose world shows two cards, Selva Lacandona (NOW) and Tumba de Pakal; choosing Tumba de Pakal fades to the crypt with its title card.
- [ ] B and Y step between the worlds while playing; the QuickSwitch haptic plays.
- [ ] The pause eyebrow reads "TUMBA DE PAKAL · CRYPT" in the crypt and "SELVA LACANDONA · FOREST" in the jungle.
- [ ] Switching back to Selva restores its fog and look.
- [ ] After a relaunch, the last world played opens.

#### Deferred until Swan devkit
- [ ] The switch's fade and loading time on hardware.
- Perf gate: none this phase (gray box).

## Phase 15 — Tumba de Pakal: the crypt

The crypt of GM-30 from the standalone, built by a Blender kit, lit by a bake on demand and reacting through its channels; it replaces Phase 14's gray box. Selva is unchanged: no rebake, no change to its meshes, scene or lightmaps.

### Confirmed APIs
- bpy (Blender Lab MCP's API reference): `BlendDataImages.load(filepath, check_existing)` (reading the lid's drawing), `Image.pixels.foreach_get`, `bmesh.ops.remove_doubles` (checked, not used), and the bake and decimation calls the Selva kit and `pakal_head.py` already use.
- Unity: `TextMeshPro` (`textWrappingMode`, rich-text `<pos>`, `<size>`, `<color>`) for the plaque's and labels' words; `Shader.SetGlobalVectorArray` for the light pools. No new PICO SDK or XRI APIs.

### Interpretations and deviations
- **The bake's stamp reads what the bake reads (formula 2).** Adding the crypt's shader paths changes NM_Lit's import hash, and its new properties land in every Selva material, so the Phase 10 stamp would have called Selva's lightmaps stale. `WorldLighting` (shared by both worlds; `SelvaLighting` and `PakalLighting` are thin wrappers) now hashes, for NM_Lit materials, only what the Meta pass reads (keywords, albedo and emissive maps, the idle colours) plus `WorldLighting.MetaPassVersion`. Selva's stamp moved to formula 2 once, after checking it still matched its Phase 10 formula, before any shader change: no rebake. `LightingStamp` replaces `SelvaLightingStamp` (renamed with its .meta, so the asset keeps its script).
- **The kit ports the standalone line by line.** `kit/Pakal/_pakal.py`'s `Part` is crypt.js's `Mesh` (the same primitives and transform stack, in the standalone's frame, written to Blender as (x, −z, y)), and `L_()` is its `LAYOUT` from `pakal_layout.json`. Sixteen scripts, as 5.7 lists them; each exports its parts in place (world space), one module per material, so Unity places them without merging. The moving pieces (the mask, the scanner, the scan sheet) and the head are built round their own pivots, with anchors. The flight cases moved into `PakalLayout` (and the layout file).
- **Draw calls by material, not by element.** About 30 materials: the stone, floor, basalt, dais, frieze, lid, bands, panels and signs atlas; cinnabar; LED flows (trays, nosings, the duct: pulses along u in metres from the marimba) and lines; SelvaTrim's industrial trim for every steel part (Selva's texture set, shared); the lords on three slot materials (three lords each, rows with the standalone's colours and channels; G9 the harmony); the niches; jade, clay, the head and the sky; and eleven NM_Glow additives.
- **The lid** is the drawing (public domain by the owner's ruling) through `lidFromDrawing` in numpy: strokes kept by connected components, each given the figure its pixels fall in, the lines upscaled at their own widths. Zones 0–2 (the maw, Pakal, the World Tree) glow jade on low, lowmid and mid; zone 3 (the frame and ground) rose at 80 % on presence; all safe channels (a large area).
- **The niches** glow in their lords' colours from the floor up on rms's safe channel (one material; the standalone gives each its lord's channel, which a large area can't take raw). The rings and horn strips take the raw channels.
- **The head** is `pakal_head.py` (copied into `kit/Pakal/head/`), decimated part by part to 18k: the single collapse the standalone uses kept the 54 parts' open edges and spent the cuts on the face. The grooved locks get three times the share, and their skirts under the skin are trimmed so the collapse can't fan them out through it. Its ambient occlusion is baked on itself, with smooth normals and a flat normal map, and it's probe-lit: its overlapping parts left lightmap texels inside one another, black.
- **Light pools** carry the reactive part of the four channel-driven lights that light large areas (the cinnabar, the mask, the two violet washes); the lords' harmony light bakes only. The lights' colours are the standalone's normalised to their brightest channel and their intensity that channel over π (its shading is colour × N·L / (1 + d²), a baked Unity light's intensity × N·L / d²); the pools use its falloff.
- **No bloom on the device** (PERF-04), so the emissives read thinner than in the standalone's renders; the lamps' light cones are fainter than its (0.05 instead of 0.12), since the nearest hang beside the dais.
- **Budgets:** the stone and floor sheets went from 2048² to 1024² (the floor's traces stay 2048² in its emissive map), the lords' sheet too, and the signs' normal and ORM maps, to keep the build under 256 MB.
- **Glow parts write white vertex colour.** NM_Glow multiplies by the corner colour, which the kit uses for emission slots: the first render check had the mask, halos and cones invisible.
- **Out of this phase (Phase 16):** motion (the woofers' Motion UVs are in place), the console's live screens, the motes and the copal smoke, Surge and Idle.

### Results
- **EditMode: 421/421 passed** in batch mode (407 before). New: `PakalWorldTests` ×8 (kit contracts, the gray box replaced, the lid's four safe zones in jade and rose, the mask's 12 pitch classes C left to B right, the lords' channels and colours, large areas and pools on safe channels, twelve baked lights, lightmaps current), `PakalBudgetTests` ×2, `CryptEmissionTests` ×4 (the harmony, the pools, the pitch-class lean, the pools' globals). The table audit takes steady rows, the harmony and the zones' fourth slot.
- **Budgets:** the crypt's worst view 75,511 triangles and 59 draws (88,013 in all); with Bootstrap and the marimba 115,769 triangles, 107 draws, 38 transparent. Textures: the crypt 44.9 MB, the build 215.4 MB. Selva's worst view is unchanged (318,572 triangles, 98 draws).
- **Bake:** `PakalLighting` bakes in 12–17 s on the GPU; Selva's lightmaps stay current under formula 2.
- **Render checks** from the standalone's nine views (player, marimba, lid, mask, lords, relics, bust, stairway, vault) and the player's eye, at rest and at a strike, compared with its renders: the vault, the glyph bands and panels, the lid's jade figures on rose, the mask's columns lighting by pitch class, the lords' rings and niches, the cinnabar bed's grid and scan sheet, the vitrines' jade, the day-sign ring, the psychoduct, the scaffold and scanner, the incensarios' embers and the stucco head on its plinth all read as in the standalone.
- **Setup:** Run All through Phase 15 builds the kit's meshes, ~30 materials, 43 table rows and the crypt; a second run changes nothing (only `PH_Fade.mat` and `ProjectSettings.asset` flip, as before, and are restored). Selva's 23 materials gain the new shader properties at their defaults; its scene, meshes, stamp hash and lightmaps are unchanged.
- **APK:** the release built with 0 errors (134.9 MB, 1325 s) with the emulator stopped. In the Swan emulator, the save's last world opens the crypt: lit, with its fog, the jade mask's hologram over the lid, the Long Count's words, the lamps' and scaffold's cones, the lords and the marimba on the dais; the Unity log shows no errors.

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the Editor:
- [x] The crypt renders lit, with fog and emissives, from the dais (render checks); no PH_ materials remain.
- [x] Selva unchanged: its lightmaps current, its budgets as before.

Human, with the emulator's simulated controllers:
- [ ] Choose world › Tumba de Pakal (or B/Y): the crypt loads lit, with its fog; no pink or black materials.
- [ ] Strikes: the lid's figures and frame answer their bands; pulses run out along the trays, the stair nosings and the psychoduct; the lords' rings flare on their channels.
- [ ] The mask's tiles light in the struck notes' colours, C on the left to B on the right, and dim outside the highlighted scale (Options › Practice).
- [ ] Back in Selva Lacandona, it looks as before.

#### Deferred until Swan devkit
- [ ] The crypt's look on the headset (no bloom: the emissives' strength); frame rate in the crypt.

## Phase 16 — Tumba de Pakal: motion, Surge and polish

The crypt moves with the music within XR-06, as the standalone does: the woofers pump, the mask floats, sways and breathes, the scanner sweeps, the bust's ring and the cinnabar's scan sheet travel, motes and copal smoke drift, the console shows the live spectrum and a scope; the Ascension Surge, Idle, and the crypt's own bed. Selva is unchanged: no rebake, no change to its meshes, scene or lightmaps.

### Confirmed APIs
- Unity: `AudioListener.GetOutputData(float[], int)` (the scope; a buffer made once, a power of two), `Shader.SetGlobalFloatArray`, `Mesh.SetUVs(int, List<Vector4>)` (the lords' TEXCOORD3), `Lightmapping.BakeReflectionProbe(ReflectionProbe, string)` (a probe rendered again after the GI bake). No new PICO SDK, XRI or bpy APIs (`PakalMotion.py` uses the kit's own `Part`).

### Interpretations and deviations
- **The standalone's tick, cut to XR-06.** crypt.js moves the mask (±8 cm at 0.6 rad/s, ±0.07 rad at 0.23 rad/s), the scanner (±0.24 rad at 0.55 rad/s), the bust's ring (0.55 m, 0.9 rad/s) and the scan sheet (the box's length, 0.45 rad/s). Phase 16 keeps them on reactive time (they hold still while paused), the scanner cut to ±6° at 0.05 Hz (1.9°/s) as GM-30 says. Plain C#: `MotionCurves` (a sine swing, a rise and fall, their peak speeds), `AscentModel`, `ScopeTrace`; thin components: `SinusoidSlide` (new), `SinusoidSweep` and `IdleScaleBreath` (Phase 4/10), `StairAscent` (a `SurgeSetPiece`), `ScopeFeed`. The numbers live in `PakalConfig`.
- **The mask floats always**, as in the standalone (GM-30 lists it under Idle); in Idle it also breathes (3 % over 8 s). Its tiles, shell, spools and cone hang from `World/Mask/MaskPivot`, and the scanner's three parts from `World/Scaffold/ScannerPivot`.
- **The scans are light, not bodies.** XR-06's 8 cm is for things that move with the music; the bust's ring rises 0.55 m and the scan sheet travels ±1.72 m, slowly (≤ 0.8 m/s), as in the standalone. The mask, a body here, floats 8 cm.
- **The lords' cones pump on their own channels.** Each of the three Lords materials holds three lords, so the match is per vertex: Unity writes TEXCOORD3 when it bakes the Lords modules (`PakalWorldBuilder.LordChannels`: the nearest lord's channel from the table's AR_PakalLord rows, and the way that lord faces). NM_Lit's pump went toward the deck (Selva's speakers face it); `_ReactVertexAxis` pumps along TEXCOORD3.zw instead, since the lords face the vault's middle. G1–G6 answer strikes in their band; G7–G9 (rms, onset, the harmony) every strike, through a new match kind 7 (per vertex, or any): kind 4 is unchanged, so Selva's per-vertex reactions are too. 3 cm, a damped spring (Selva's speakers' 6 Hz and 0.22 s), a phase per lord (Blender's Motion).
- **Drift: the mesh fills its volume.** The standalone sets the motes on the floor and lifts them in its shader; here `PakalMotion.py` stands each at its phase × the drift's height above its base (from its UV), so the renderer's bounds hold every place it drifts to (frustum culling) and the mesh at rest is the standalone's first frame. NM_Glow's `_Drift` lifts, wraps, sways and fades it on ambient time.
- **The scope is the live mix** (`AudioListener.GetOutputData`): 1024 samples from the first rising zero crossing in 2048, 64 points each averaging its share, scaled by a peak that falls over 0.6 s and never below 0.05 (silence stays flat). The spectrum keeps `_NM_EQ`'s six bars of band energy, now in G1–G6's colours (`_EqPalette`); the standalone draws 32 bars from its analyser.
- **The console has its own material** (`AR_PakalConsole`, SelvaTrim like `AR_PakalIndustrial`), so no other steel's display faces show a spectrum; its screens split SelvaTrim's display band at u 0.5 (the spectrum's, the scope's).
- **The Ascension:** the lid's four zones and the lords' rings and horn strips flood with the KeyColor (`_SurgeFlood`); the lords' beams (`PakalMotion_SurgeBeams`: strips stepping up each wall's corbels, G9's up the near wall) fill with the envelope (NM_Glow `_SurgeRise`); a column climbs the stairway over the attack and hold (6.5 s) and waits at the landing while the Surge fades; the holo cone lifts × (1 + 2 × the envelope) (`_SurgeBoost`). Beams and column are `SurgeSetPiece`s, drawn only in a Surge.
- **The lid's fill** is NM_Lit's (the temple's): from the maw (the pivot, y 2.15) a soft line rises 5 m with Intensity and the swell; the lid keeps its own colours (no note tint).
- **The crypt bed** (`PakalBedGenerator`) shares Selva's DSP helpers (made `internal`; Selva's bed is unchanged). Phase 4 still assigns `PH_Amb_Pakal` first in Run All and Phase 16 puts the bed back, as Phase 10 does for Selva.
- **Lighting:** Pakal re-baked (the Lords meshes' new TEXCOORD3, their keywords and PakalConfig's new fields change its stamp). Selva's stamp is unchanged: the shader edits add properties only, and the Meta pass is the same (MetaPassVersion stays 1).
- **The first build was washed white (found in the emulator by the human).** The full GPU bake wrote the crypt's reflection probe with its +X face saturated (65504 in every texel). The Editor's render checks were right, but on the device every NM_Lit surface took a near-white reflection. A probe baked alone (`Lightmapping.BakeReflectionProbe`) right after came out clean, so `WorldLighting.Bake` now renders every baked probe again after the GI bake (Selva's next bake too). `EditorGlobals.PushIdle` also sets the new `_NM_Scope`, the console's scope guards against a non-finite sample, and `CryptEmissionTests.PushIdle_SetsEveryGlobalArray_NothingNonFinite` fills every global array NM_Common declares with NaN and checks PushIdle replaces them all.
- **An APK build leaves the machine-local Android texture subtarget at Generic**, which changes every texture's import hash: the lighting stamps then read stale (Selva did, with nothing changed) and a bake made then stamps the wrong hashes. `SetupPhase0` sets ASTC again on every Run All, so the order is Run All, bake, tests, APK.
- **Two glows merged for PERF-07** (41 transparent draws in the crypt's whole worst view, over the 40 cap): the mask's shell and ear spools share `AR_PakalMaskAccents` (their channels in UV1, their colours per vertex, the shell's × 0.875 for its lower range; `AR_PakalMaskShell` and `AR_PakalMaskSpools` are deleted), and the beams' and the scaffold's lamp cones are one renderer, `Pakal_Shafts`. Both merged meshes are written by `PakalWorldBuilder.MergedGlow` into `Assets/Art/Meshes/Pakal/Merged/`.
- **The motes read as bright specks in the emulator**, without bloom; their strength (0.8 idle, 3 at full rms, as the standalone's) is worth judging on the headset.

### Results
- **EditMode:** **432/432 passed** in batch mode (421 before). New: `PakalMotionTests` ×10 (sweeps under 2°/s, bodies within 8 cm, nothing within 2.5 m moving; the mask's float, sway and breath; the lords' cones on their lords' channels toward the middle; match kind 7; the drift and its meshes' heights; the scope (crossing, peak, silence, no allocations); the console's colours and screens; the Ascension; the lid's fill; the crypt bed unpitched and assigned).
- **Budgets:** the crypt's worst view 80,825 triangles and 60 draws (93,331 in all); with Bootstrap and the marimba 121,083 triangles, 108 draws, 39 transparent (41 before the two merges below). Textures: the crypt 44.9 MB, the build 215.4 MB, as before. Selva's worst view is unchanged (318,572 triangles, 98 draws, 34 transparent).
- **Bake:** Pakal re-baked (11–18 s on the GPU), its reflection probe rendered again on its own after the GI bake; all six faces checked. Selva's lightmaps current, not re-baked.
- **Render checks** from the player's eye, the console, the lords, the vault, the stairway and the mask, at rest, at a strike and in a Surge: the lords' beams step up the corbels, the column climbs the stairway behind the door, the lid and the rings flood with the key colour, the holo cone brightens, the console shows six bars in the lords' colours and the scope's trace, the motes and smoke stand through the air, the bust's ring circles the head; the mask with its merged accents renders as before.
- **Setup:** Run All through Phase 16 builds the motion and assigns the bed; a second run settles the new glow materials' toggle keywords (as Phase 15's did); a third changes nothing (only `PH_Fade.mat` and `ProjectSettings.asset` flip, as before, and are restored).
- **APK:** the dev build (`NM_DEV_BUILD=1`, so both grips force a Surge) built with 0 errors (165.6 MB) with the emulator stopped. In the Swan emulator the save's last world opens the crypt, lit as in Phase 15, the motes drifting; the Unity log shows no errors.
- **Docs:** the PRD v2.1 (GM-30's motion, Surge, Idle, comfort and ambience as built; TECH-10; AUD-03; 5.2; 5.7; §6; Appendix B) and its external copy; the product PRD (the crypt's Ascension, dust and copal, soundscape, Surge and Idle per world, milestones 15–16); ART_PIPELINE.md's moving lights. The UI mockups needed no change (no interface changed).

### Device acceptance (PICO Swan; PICO Emulator until hardware is available)
Verified in the Editor:
- [x] The motion within XR-06 and nothing within 2.5 m moving (EditMode); the Surge's and the screens' looks (render checks).

Human, with the emulator's simulated controllers:
- [ ] Phase 15's checks (the crypt lit; the lid, pulses and lords at a strike; the mask's tiles by pitch class; Selva as before).
- [ ] While playing: the lords' cones pump on their bands; the console's left screen shows the bands in the lords' colours, the right the waveform of what you play.
- [ ] A Surge (dev build: hold both grips 1 s): the lid and the lords' rings flood with the key colour, beams climb the corbels from the lords, a column of light climbs the stairway behind you, the holo cone brightens.
- [ ] Idle (8 s without playing): the mask breathes; the motes and copal smoke keep drifting; then playing again fills the lid from the jaws upward.
- [ ] The crypt's sound: the stone's hum, drips echoing in the vault, air down the stairway, the occasional hydraulic sigh; nothing that sounds like a note.

#### Deferred until Swan devkit
- [ ] The motion's comfort on the headset (the mask's sway, the scanner); the frame rate in the crypt during a Surge.

### Follow-up: the room answers every note (2026-10-28, at the human's request "make the room more audio-reactive")
- **The strikes' ripples run on through the vault's stone** (`AR_PakalStone`: the walls, corbels, niches, beams, stairway, tiers, door): each is a sphere from the strike, so thin arcs in the note's colour climb the walls and the corbels and fade toward the capstone, meeting the floor's ring at the walls' feet. NM_Lit's `_Ripples3D` (new; Selva's materials take it at 0) measures them in 3D: measured across the floor, as the deck's are, they lit each corbel's whole face at once, thick blocks on the vault (a render check). `StoneRippleGain` 2.5 lifts them for the fade by the time they reach the walls 8 m out (in Calm, whose ripples live 2.5 s, they stop short of the side walls).
- **The note tint** (Selva's) on the glyph friezes, the inscription panels (all four zones: `TintSpec.Slots` is now a Vector4, w for zone 4, defaulting to 0) and the floor's traces: they lean toward the notes just played (0.6) and swell (0.6). The lid, the niches and the dais frieze keep their own colours.
- **The panels fill upward** from their foot (1.2 m) as Intensity builds, like the lid.
- **Pulses on the LED lines** (`AR_PakalLines` slot 1: the beams' strips, the dais edges, the day-sign ring's lines) by the distance from the deck, since their strips are box-mapped: light runs out from the marimba with every strike.
- All within GM-15: ripples and pulses are thin moving lines, the tint and the fill slow. Pakal re-baked (the stone's and the lines' keywords), its probe checked per face; `PakalMotionTests.Room_RipplesClimbTheStone_SurfacesTakeTheNotesColours_LinesPulse`; EditMode 433/433; render checks at rest and in play (two rings in flight, the tint at full swell).
- Human, in the emulator: play and watch the rings climb the walls, the friezes and panels shift toward the notes' colours, the light run out along the beams.

### Follow-up: the demo song (GM-31, 2026-10-29, the client's request: "a sample song which autoplays the marimba so that it can be observed how the environment reacts when a song is played")
The human chose a traditional tune, both a menu item and an attract mode, and reactions as strong as live playing.
- **The song:** La Cucaracha, the traditional Mexican tune (an anonymous folk melody in the public domain), in our own arrangement (`DemoSongBuilder`, Editor code; its output `Assets/Config/Demo/DemoSong.asset`): C major, 4/4 at 132 bpm, 74.5 s, every note within C3–C6 (Compact's range, so it shows on every size).
  - The sections: an intro of bass and offbeat chords; the tune; our variation in arpeggios from A4 up to C6 and back (every band, so every lord); the tune in thirds with its long notes in tremolo (six strokes a beat, the Chiapas marimba's way); a walking-bass bridge under high sparkles; the tune again, louder, the bass doubled; a closing roll and chord.
  - Velocities vary a little (seeded). Where two parts would strike one bar at once (an accompaniment's dyad and the tune's third), it is struck once, at the louder.
  - Fed through the Surge meter it fires twice (16.4 and 59.2 s).
- **Playing it:** `DemoPlayer` (plain C#, allocation-free) schedules the notes on the DSP clock within a 0.12 s lookahead, as the looper does (`ILoopSink`), so the song keeps time whatever the frame rate. `DemoService` (Bootstrap's Demo root) sounds them through `VoicePool.PlayScheduled` and, when each is heard, puts it on the StrikeBus with `StrikeEvent.FromDemo`. The bars light and the world answers as to live playing, the Surge included.
- **What a demo note isn't:** the player's (`StrikeEvent.IsPlayer`). The voice pool doesn't start it again, and it brings no haptics, no mallet flash, no looper recording (`LooperService`), no note count (`ProgressService`) and no latency sample.
- **Starting it:** Pause › Play demo song ("La Cucaracha · hands-free", above Quit; disabled outside Play) resumes and plays it. The attract mode (`AttractTimer`) starts it after 30 s in Play without a strike while no loop plays or records, and again 30 s after each song.
- **Stopping it:** a strike of the player's own stops it, as does a pause or its end. A notice names it ("Demo song · La Cucaracha (traditional)").
- **The pause menu:** grew a row; both its panels are 704 units tall (620 before). `SetupPhase8` brings the UIConfig asset up to that once. The Controls panel gains "Stop the demo song · Strike a bar". The UI mockup's pause page is updated to match (backup "(backup before the demo song)"); the PRD (GM-31, UI-05, §6), its external copy and the product PRD describe it.
- **Setup:** the pause row changes the UI's sprite atlas, and Phase 12's repack hung a `-nographics` Run All. Run with a graphics device, it completes.
- **Tests:** `DemoSongTests` ×7 (scheduling ahead and firing when due, stopping and dropping after a hitch with no allocations, the attract timer, the song's range, length, order and credit, the Surge filling, demo notes as not the player's, the wiring). EditMode 440/440.
- **APK:** the dev build (both grips force a Surge) built with 0 errors (165.6 MB). In the Swan emulator the crypt loaded and, 30 s later with nobody playing, the attract mode started La Cucaracha: the struck bars glow, the lid, the friezes and panels, the lords and the mask answer it; the Unity log shows no errors.

Human, with the emulator's simulated controllers:
- [ ] Pause › Play demo song: the menu closes and La Cucaracha plays on the marimba; the bars light, the world answers (rings, lords, mask, friezes), and a Surge comes about 16 s in and again near the end.
- [ ] Strike any bar while it plays: it stops at once.
- [ ] Leave the controllers still for 30 s in Play: the song starts by itself, with its notice.
- [ ] No vibration from the demo's notes; the looper doesn't record them.


### Follow-up: the app icon (2026-11-18 and 19, at the human's request "create a custom app icon for Neon Marimba")
Made ahead of Phase 13's store art; Phase 13 keeps the cover art and the store's own icon sizes. No APK was built for this follow-up (the human's call).

**Two earlier versions, rejected:**
- A flat 2D brocade emblem, drawn with numpy. The human said it "was going in the right direction, but it felt too flat".
- A render of the Selva scene. The human: "the icon shouldn't be a render, but feel similar [to] the aesthetics of the game", with the marimba and the mallets in it, looking like the app's own. Renders could be combined with 2D assets.

**The icon:**
- PEJEL, the Chiapas brocade rhombus, as a neon window onto the game's own marimba.
  - The frame is Presence teal outside and Low magenta inside, with SAT seeds at its corners.
  - In the window, two bars are just struck: B4, whose note colour is cyan, and E5, magenta. Ripples spread from them in those colours.
- The game's brocade-gripped mallets break out of the window toward the player.
- All of it sits on the night's brocade lattice, with a magenta haze from below.

**Unity: `AppIconRenderer`** (Tools › NeonMarimba › Art › Render App Icon Layers; Editor code):
- Opens Bootstrap with Selva lighting it.
- Builds the marimba into `InstrumentView` and places it as a first run does.
- Poses the mallets on the struck bars and pushes the reactive state through `EditorGlobals`.
- Draws only the marimba and the mallets (moved to an unused layer), on a clear background, with 8× MSAA at 2048 px.
- Hides what play never shows: the menus, the debug panel, the contact rings, and XRI's stock controller models.
- Writes `ArtSource/Images/AppIcon/`:
  - `Marimba.png`: the marimba with the mallets.
  - `Mallets.png`: the mallets alone, for the break-out.
  - `Strikes.json`: where the heads land in the image, with the ripple ellipses' radii and the notes' colours.

**Blender: `kit/Store/AppIcon.py`** (its `INPUTS` are those three files):
- `_icon.py` (numpy) is built on the first version's canvas, distance fields and glows.
- The window: the marimba render inside it, darkened toward the frame, with its LED lines blooming.
- The ripples, then the frame. The frame's glow is kept off the marimba: spilling inward, it had washed the wood grey.
- Last, the mallets, over a soft shadow outside the window.
- The 2D art is drawn at every size; the renders are filtered down to it.
- Exports:
  - The 1024 px master.
  - The adaptive icon at 432 … 81 px: the night as the background, the emblem as the foreground, scaled 0.616 into the 66 dp safe zone. At every size its solid parts stay within 1 px of the safe circle (132.5 at 432 px against 132), and nothing past the shown 72 dp is above alpha 2.
- A second build changes nothing.

**Android:** Unity 6.3 deprecates the legacy and round icon kinds (CS0618). `AppIconSetup` fills only the adaptive icon (API 26+; the app's minimum is 29) and the default icon.

**Removed:** the scene-render version (its review sheet and its adaptive field-of-view widening), and the Round and Legacy PNGs.

**Tests:** `AppIconTests` ×6:
- The default icon is the opaque master.
- Every adaptive slot holds the export of its size.
- The 13 exports import uncompressed at their size.
- The background is opaque.
- The foreground's solid parts stay inside the safe zone.
- The rendered layers are present.

The project compiles with no errors or warnings. The safe-zone checks pass on every export, applied with the test's own criteria outside Unity. The EditMode run is still pending, at the human's call.

**Docs:** the PRD (§5.3, §6, Phase 13's cover art, the revision) and its external copy, the product PRD's revision, and ART_PIPELINE. No interface changed, so the mockups are unchanged.

Human:
- [ ] Look at `Assets/Art/Store/AppIcon.png`: approve it or say what to change.
- [ ] Run the EditMode tests (Test Runner › EditMode › Run All).
- [ ] On the next APK, find Neon Marimba in the Swan's library and check the icon there.
- [ ] Phase 13: the PICO store's own icon sizes come from the 1024 master; tell me which the Developer Center asks for.

## Unity 6000.3.25f1 migration (2026-11-18, at the human's request)
The human opened the project in Unity 6000.3.25f1. This records the upgrade on branch `unity-6000.3-migration`.
- **Packages the new editor resolved:**
  - URP and Shader Graph 17.0.4 → 17.3.0, render-pipelines.core 17.3.0.
  - XR Core Utils 2.5.3 → 2.6.0.
  - Minor bumps: Burst 1.8.30, Collections 2.6.8, Mathematics 1.3.3, Newtonsoft Json 3.2.2, Searcher 4.9.5, Test Framework Performance 3.5.0, XR Legacy Input Helpers 2.1.13, Multiplayer Center 1.0.1.
  - Built-in modules: Adaptive Performance and Vector Graphics added; `rendering.light-transport` dropped.
  - Unchanged: the PICO SDK (6.1.1, the same locked commit), PICO MCP Extensions, XRI 3.4.0, XR Management 4.6.1 and Input System 1.20.0.
- **Re-serialized by the upgrade, no hand edits:**
  - The URP assets (asset version 12 → 13, global settings 8 → 10). Phase 0's `AlignUrpAssetVersions` clamps only above the installed URP's latest, so on 17.3 it does nothing.
  - The model and texture import settings (FBX importer 22200 → 24300; textures gain a WebGL platform entry; sprite name tables).
  - `ProjectSettings.asset` (new 6.3 fields) and XRI's interaction layers ("Teleport").
- **Code:** Unity 6.3 deprecates `LightingSettings.autoGenerate` because it no longer supports Auto Generate lighting. `WorldLighting` stops setting it to false, which was already the only mode.
- **Not part of the migration, left uncommitted:**
  - The paused pause-menu session's edits (`UIConfig`, `UiPrefabTests`, its PRD lines).
  - `PXR_ProjectSetting.asset`: viewing the PICO Manager inspector copied the scene's `foveationLevel` (None) into the project setting. PERF-04 wants Med, and Phase 12's setup restores it on the next Run All.
- **Docs:** CLAUDE.md, README, SETUP, `.pico-cli/config.json`, the PRD (§5.1, R14 closed, the stack lines, a revision), its external copy and the product PRD.
- **Verification:** the project compiles in the open 6000.3.25f1 Editor, with no script errors or warnings from our code. EditMode tests and an APK on 6.3 are pending: the Editor was open, so batch runs were blocked, and the Unity MCP bridge refuses to start a test run.

Human:
- [ ] Test Runner › EditMode › Run All in 6000.3.25f1, or close the Editor so the batch run can go. Expect all to pass: 440 on main, plus the pause-menu session's test while its edits sit uncommitted in the folder.
- [ ] Build the APK on 6.3 (`BuildScript.BuildAndroid`) and check that the app starts on the Swan: the crypt loads and the marimba plays.

## Feature: Songs, lessons and the warm-up (2026-11-19, the client's request: an onboarding that teaches how to play, and at least two more copyright-free Mexican classics)
A feature after Phase 16, not a numbered phase (the human's choice). The human chose: an onboarding of "basics, then songs" (a first-run warm-up, then song lessons); "follow the lights" lessons; La Golondrina, Sobre las Olas and Jarabe Tapatío beside La Cucaracha; Pause › Songs. A first build on 2026-11-18 was lost with its worktree before it was committed; this is a rebuild in the main checkout, on branch `feature/songs`. No APK for this feature (the human's call).

- **The songs (GM-31):** one `SongArrangement` per song (Editor code, on a shared `SongScore`); `DemoSongBuilder` writes `Assets/Config/Demo/Song_<Name>.asset` with the notes, the lesson tune and its phrases. GM-31's `DemoSong.asset` is moved to `Song_LaCucaracha.asset` with `AssetDatabase.MoveAsset`, so its id (and every reference) stays. Every note sits in C3–C6 (Compact's range).
  | Song | Melody source | Ours | Length, Surges |
  |---|---|---|---|
  | La Cucaracha | Traditional | As GM-31 built it (the same notes, now in `LaCucarachaArrangement`) | 74.5 s; 16.4, 59.2 s |
  | La Golondrina | Narciso Serradell (d. 1910): its verse read from the 1883 Galveston edition (Levy collection 058.032, scans and PDF) and checked bar for bar against Nigel Gatherer's transcription; F → C, the dotted rhythms evened to eighths | 4/4, 80 bpm: music-box arpeggios, the verse over an oom-pah, the verse in thirds with tremolo, a roll and chord | 63.0 s; 16.5, 58.3 s |
  | Sobre las Olas | Juventino Rosas (d. 1894): themes A and B from John Chambers's ABC (trillian.mit.edu); G → C | 3/4, 168 bpm: vamp, A, A in thirds with tremolo, B, A louder with the tune an octave below, a roll and chord | 73.9 s; 10.9, 55.4 s |
  | Jarabe Tapatío | Traditional (after González Rubio, d. 1874): both strains from The Session's tune 25950 (its JSON API); G → C | 6/8, 116 dotted quarters: vamp, A twice, B, A, B in thirds, A in thirds with tremolo, a roll and chord | 52.8 s; 6.0, 46.0 s |
  - The ABC was parsed by a small script into note lists, not copied by hand; only the melodies are used, the arrangements are ours.
- **Playing them:** `DemoPlayer` now plays a run of notes at a tempo, moved by octaves (a whole song, or a lesson's phrase). `DemoService` holds DemoConfig's `Songs`, plays one by index (Songs › Listen, the notice "Now playing · <song>"), and its attract mode plays them in turn. It waits while a lesson or the warm-up is on.
- **Lessons (GM-32):** `LessonModel` (plain C#, allocation-free) runs the how-to card, hear-then-play, wrong notes that just sound, "Well played!", learnt, Hear again and Restart. `LessonCue` holds the octave fit, the breathing glow and the highlight. `LessonService` (Bootstrap's Demo root) plays each phrase at the song's `LessonBpm` through the DemoService. It calls `InstrumentGlobals.SetLessonFocus` every frame: the next bar lit and breathing (0.18–0.55 at 1.1 Hz), the next two at 0.55, every other bar at GM-28's dimming. When it stops calling, the scale highlight comes back. It also fills the stand, keeps `LearntMask` and `LessonIntroSeen`, and posts the once-only hint "Learn a song · Pause › Songs" after 12 s in Play.
- **The warm-up (GM-33):** `WarmupModel` (plain C#, allocation-free) runs six steps:
  1. Strike C4.
  2. Follow C E G E C with the lesson's cue.
  3. A strike on G4 in the Soft sample layer and one in the Hard layer, by `VoiceAllocator.SelectLayer` with the mallet setting.
  4. Six strokes on E4 alternating hands, within 0.3 s of each other.
  5. A slide each way, skipped when `InstrumentAnchor.CanSlide` is false.
  6. A loop played back in full.

  "Nice!" comes between steps, then the end card. `WarmupService` begins it on the Safety → height setup → Play path, only when `WarmupDone` is false. Finishing, ending or skipping it sets `WarmupDone`, `LessonIntroSeen` and `SongsHintSeen`. Pause › Songs › Warm-up replays it, and Learn a song pauses straight into the Songs panel.
- **UI:**
  - The pause menu's row is now Songs ("Listen or learn · 4 songs"), and the Controls row is "Stop a song".
  - `SongsPanelView` (UI-13) replaces the pause menu at its pose: four rows built from the song assets, each with Listen, Learn and a LEARNT tag, plus Warm-up and Back.
  - `LessonStandView` (UI-14) is a child of the InstrumentAnchor over the bars' far edge, poked or pointed at. Its modes are the lesson, the how-to card, the learnt card, a warm-up step and the end card.
  - `LessonCueView` (UI-14) is ray-transparent and glides over the next bar.
  - New notices: "Now playing", "Learnt", the hint (4 s) and "Warm-up done".
- **Persistence (§5.6):** four progress fields (`LearntMask`, `LessonIntroSeen`, `SongsHintSeen`, `WarmupDone`). A change asks `SaveService` for a debounced write. The save version stays 1, and an old save loads with them off.
- **Setup:** `SetupSongs` builds the songs and DemoConfig, the SongsPanel, LessonStand and LessonCue prefabs, and the Bootstrap wiring: the panel and cue under UI, the stand under the anchor, and the LessonService and WarmupService beside the DemoService. `SetupRunner.RunAll` runs the features' setups after the phases. `SetupPhase8` builds the Songs row and removes the old Demo row. `SetupPhase16` gets its songs from `SetupSongs.EnsureDemoConfig`. Run twice, the second run changes nothing (checked by file hashes).

### Interpretations and deviations
- **No new line icons** (they come from the Blender build): Warm-up uses Practice; Learn, Start, Skip step and Learn a song use Resume; Restart and Play again use Undo; End, Not now and Play freely use Quit; Done uses Check.
- **Soft and Loud are words that turn Mid when done**, rather than tick marks: the UI fonts have no ✓ glyph.
- **PERF-07:** with the stand and the cue up, the crypt's worst view came to 42 transparent draws. Their square rects now draw from the atlased White sprite, so the stand and the cue cost 6 UI draws together (Options alone costs 5). The budget test takes the costliest front panel: Options, Songs, or the stand with its cue.
- **The surge comes earlier** than the arrangement comments first said (in the first verse or strain, not the thirds section). The PRD only asks that it fill after the intro, and the comments were corrected.
- **Jarabe Tapatío's beat** is a dotted quarter (two beats a bar); its eighths are thirds of a beat.
- **Left alone:** the pause menu's 0.25 m height (the GitHub Desktop stash on main, with its `UIConfig` and test edits) is not part of this branch. The repo's PRD keeps main's UI-05 pose line; the external PRD copy has the stash's.

### Results
- Compiles in the open 6000.3.25f1 Editor with no errors or warnings from our code.
- EditMode 473/475, run in the open Editor through the Test Runner API. The two failures are `SelvaWorldTests` and `PakalWorldTests.Lightmaps_BakedFromTheCurrentWorld`. The lighting stamp hashes the lighting settings and the meshes' and materials' import hashes, and the Unity 6.3 migration changed those. This feature touches none of them, so the worlds need a re-bake on 6.3.
- New tests: `LessonTests` ×12, `WarmupTests` ×9, `DemoSongTests` ×10 (four songs, the phrase player, the lesson tunes, the Surge after each intro, the wiring), and `UiPrefabTests` (three new panels, the stand's 64-unit buttons, the Songs rows). `PerformanceBudgetTests` now counts the costliest front panel.
- Docs: the PRD (GM-31–GM-33, UI-03/05/07/13/14, PERF-02, §5.6, §6, the feature's section, a revision), its external copy, the product PRD, and the UI mockup (a "12c · Warm-up" page and the Songs page's Warm-up button; backup "(backup before the warm-up)").

Human, in the emulator or on the Swan devkit (needs an APK built from this branch):
- [ ] Clear the save and launch: after the safety notice and the height setup, the warm-up's stand appears over the marimba. Step 1's bar glows and the others dim; the cue chip floats over it.
- [ ] Steps 2–6: the tune's bars light in turn; a gentle tap ticks Soft and a hard swing ticks Loud; alternating mallets fill the six roll dots; the marimba slides both ways (Standard); a recorded loop plays back. Then "Warm-up done" and the end card.
- [ ] Skip step and End warm-up work. Quit and relaunch: the warm-up doesn't come back. Pause › Songs › Warm-up replays it.
- [ ] Pause › Songs lists the four songs. Listen plays each hands-free with the world answering; a strike stops it.
- [ ] Learn on a song: the first time (without the warm-up) the how-to card shows. A phrase is heard, then the next bar glows and breathes, the next two are dimmer and the rest dim. The right bar moves on; a wrong one just sounds.
- [ ] Hear again, Restart and End lesson work. Pausing hides the stand and the cue and brings back the scale highlight. After the last phrase: the learnt card, the notice, and the LEARNT tag in Songs.
- [ ] Leave the controllers still for 30 s: the songs start by themselves, one after another.
- [ ] Listen to La Golondrina, Sobre las Olas and Jarabe Tapatío and check that the melodies sound right.

## Feature: Launch fixes (2026-11-19, the client's report "Neon Marimba is crashing when launched on the latest OS", and the human's requests "the main menu starts too high up" and "show the menu when the game is launched")
A fix after the Songs feature, not a numbered phase, on branch `fix/launch-crash-and-menu`. No APK yet (the human's call). The branches `fix-pico-log-level-crash` and `pause-menu-lower` from an earlier attempt are empty (still at Phase 16's merge); that attempt's work was lost before it was committed, apart from two lines in the external PRD copy (a pause pose 0.25 below eye height), which this feature replaces.
### The crash (TECH-14)
- **The log** (`logcat_20261112_104551.txt`, a development build on 6000.0.73f1, Swan OS `20261109033049`): Unity's main thread stalled about 10 s before XR started: "Direct connection to host time out" after 2.5 s (the development build's `ConnectWithProfiler` looking for the build machine), then the profiler buffering its 128 MB. At 7.5 s without a frame the OS dumped diagnostics and sent `android.intent.action.loglevel_refresh` (Unity log level 8). The SDK's `SysActivity` received it on Android's UI thread and called `libPxrPlatform`'s `NativeLogLevelChange`, which called `PXR_Loader.XrEventDataBufferFunction`. For XR_TYPE_EVENT_LOG_LEVEL_CHANGE that handler sets `PLog.logLevel` (to 3, Debug), then logs with `PLog.d`, which reads `Time.frameCount`. That threw `UnityException: get_frameCount can only be called from the main thread`, the exception reached native code ("terminating due to uncaught exception of type Il2CppExceptionWrapper"), and the app aborted (SIGABRT, 11 s after launch). It's the same fault as Phase 6's SIGSEGV reports, Phase 10's fault loop and the ANR noted after it; the new OS makes it fatal.
- **Does the Unity migration fix it? No.** The fault is in the PICO SDK's C#, not in Unity: the installed SDK (6.1.1, `7569935`) and the latest upstream `main` (v6.2.0, `673b0f8`, 2026-11-10) have the same lines (`PXR_Loader.cs` 761–764, `PXR_Log.cs`). In the open 6000.3.25f1 Editor, `Time.frameCount` on a worker thread still throws, and so does the SDK's handler on a log-level event (`PicoEventGuardTests`).
- **The fix:** `PicoEventGuard` registers its own callback in the SDK's place (`PXR_Plugin.System.UPxr_SetXrEventDataBufferCallBack`) at `BeforeSplashScreen`, right after XR Management initializes the PICO loader at `AfterAssembliesLoaded`, and again in GameBootstrap's Awake. `PicoEventRouter` applies a log-level change itself (the SDK's assignment, without its log line), forwards every other event to the SDK's handler (found by reflection on its exact signature; without it the guard stays off and warns), and reports any exception from it instead of letting it reach native code. Neither allocates. Assumption to verify on the headset: the native call replaces the SDK's callback rather than adding a second one (the SDK's own name for it is "Set…", and it registers once per loader initialization).
- **Repro on the headset:** `adb shell am broadcast -a android.intent.action.loglevel_refresh --ei xrUnityLogLevel 8` sends what the OS sent (the SDK's receiver reads `xrUnityLogLevel`). It should crash the build the client has and not this branch's.
- **Not changed:** `BuildScript`'s development builds still add `ConnectWithProfiler`, which costs seconds at launch on a headset that can't reach the build machine, and that slow start is what made the OS send the event. Give the client release builds (no `NM_DEV_BUILD`).
### The menu (UI-05)
- **Lower:** `UIConfig.PauseHeightBelowEye` 0.15 → 0.35. The v1.1 offset was set for a 700 mm panel; at 880 mm (GM-31's row) the menu's top edge reached 0.29 above the eyes. It now sits 0.09 above them, with the center about 16° below the horizon at 1.2 m. Options and Songs share the pose. The marimba's far edge (bars at about 0.58 × eye height) stays below the line of sight to the menu's bottom row, and the UI ray ignores 3D occlusion anyway. `UIConfig.CurrentVersion` 6, so SetupPhase8 reset the asset to the defaults: the diff is the version, the pause height and the Songs fields written out at their default values (they were missing from the asset).
- **At launch:** `GameFlow.MenuAtLaunch` is true when a launch starts in Play (every launch after the first). PanelRouter then calls `SessionState.OpenUserMenu` once `ScenarioService` has loaded the boot world, so the pause menu names it and the fade-in and title card play behind it. A first launch keeps the safety notice → height setup → warm-up (GM-33), and a launch that resumes an unfinished height setup starts there. The attract mode and the Songs hint already wait while paused.
### Results
- Compiles in the open 6000.3.25f1 Editor; no errors or warnings in the Console.
- **EditMode: 482/484**, run in the open Editor through the Test Runner API (473/475 + 9 new). The two failures are the pre-existing `SelvaWorldTests` and `PakalWorldTests.Lightmaps_BakedFromTheCurrentWorld` (the stamps read stale since the 6.3 migration; the Songs feature recorded them too; the Android subtarget is ASTC). New: `PicoEventGuardTests` ×6 (the SDK's handler is found; off the main thread it throws on a log-level event, so the bug reproduces; the router with the real handler applies that event off the main thread; it forwards every other event; it reports an exception from the SDK instead of throwing; it takes a short event), `GameFlowTests` +1 (+1 assert), `SessionStateTests` +1, `PanelPlacementTests` +1 (the pose's top edge within 0.10 above the eyes, its center 10–20° below the horizon).
- Setup: SetupPhase8 migrated UIConfig; no prefab or scene changed.
- Docs: the PRD (§3, UI-05, TECH-14, R23, "Feature — Launch fixes", a revision), its external copy and the product PRD (Pause, the features table, a risk, a revision). No UI mockup change: the mockups draw the panels, not where they're placed or when they open.

Human, on the Swan devkit (needs an APK built from this branch):
- [ ] Build the APK when you're ready (release for the client; the dev build only for profiling).
- [ ] With the client's current APK running, send the broadcast above: it crashes (confirms the repro). With this branch's APK: no crash, and the log shows no `Il2CppExceptionWrapper`.
- [ ] Cold-launch this branch's APK on the latest OS a few times: it reaches the menu with no crash.
- [ ] A later launch (not the first) opens on the pause menu once the world has faded in, with the world's name on it. Resume and MENU start playing, and the menu's top edge sits just above eye level, standing and seated.
- [ ] Clear the save and launch: safety notice → height setup → warm-up, with no menu in between.
- [ ] Report the SDK bug to PICO (the handler logging through `PLog.d` off the main thread on `XR_TYPE_EVENT_LOG_LEVEL_CHANGE`).

## Feature: Drum loops (2026-11-19, the client's request "Add some drum loop I can play along to")
A feature after the Launch fixes, not a numbered phase, on branch `feature/drum-loops` (from `main` with the Songs feature and the Launch fixes merged). No APK (as for the last two features; the human builds it when ready). The human chose: four grooves (Cumbia, Pop, Vals, Son), a BEAT row of buttons on the looper console, the world pulsing gently, and the existing Metronome slider for the drums' level.

- **Grooves (GM-34):** `DrumGrooveBuilder` writes `Assets/Config/Drums/Groove_{Cumbia, Pop, Vals, Son}.asset` from our own patterns, in steps (sixteenths in 4/4 and 3/4, eighths in 6/8), each two bars:
  | Groove | Meter | Hits |
  |---|---|---|
  | Cumbia | 4/4 (4 beats × 4 steps) | the guacharaca's long scrape on each beat and two short ones after it, the kick on 1 and 3, a rim click on 2 and 4, the conga's "dum-dum" into the next bar |
  | Pop | 4/4 | eighth-note hi-hats, the snare on 2 and 4, the kick on 1, 3 and the "and" of 3, a push before 3 in the second bar |
  | Vals | 3/4 (3 × 4) | the kick on 1, snare and hi-hat on 2 and 3, a shaker between, a conga pickup |
  | Son | 6/8 (2 dotted quarters × 3 eighths) | a shaker on every eighth, bar 1 accented in two and bar 2 in three (the sesquialtera), the kick on the accents, a rim click between |
- **The kit (AUD-05):** `DrumSampleGenerator` synthesizes `Assets/Audio/Placeholder/Drums/PH_Drum{Kick, Snare, Rim, Hat, Shaker, Scrape, ScrapeShort, Conga}.wav` (seeded noise through RBJ biquads, swept sines, six square waves for the hi-hat), mono 48 kHz PCM, peaks −3 to −10 dBFS. Nothing is licensed.
- **Playing them:** `Metronome` plays the click or a groove on its `BeatGrid`, step by step within the looper's lookahead (`GroovePattern` indexes a groove's hits by step, so it allocates nothing). Choosing another beat while it plays waits for the next bar line. A groove's bar sets the grid, so loops snap to its bars (3 beats in a vals, 2 dotted quarters in a son). A BPM change keeps the step that's due. `IClickSink.ScheduleHit` is new; `LooperService` plays the hits round-robin on ten 2D sources at Master × Metronome × `DrumConfig.Level` × the sound's gain × velocity, and raises `DrumHeard` as each hit sounds. Cancelling (a pause, PLAY's realignment, off) stops only the hits not yet heard, so a drum already sounding rings out.
- **The world:** `ReactiveGlobals` passes each heard hit to `ChannelState.Hit`: the six bands by the sound's weights × velocity × `WorldScale` 0.4 and the onset by velocity × 0.25. No bars, ripples, energy, density, Surge or Idle reset.
- **Songs and lessons:** `DemoService.Play` and `LessonService.Begin` turn the metronome off (`LooperService.StopMetronome`, from any state, paused included); the attract mode waits while it's on.
- **UI (UI-08):** the console is 430 units tall (`UIConfig.CurrentVersion` 7, so SetupPhase8 reset the asset; only `LooperSize` and `Version` changed). Under a hairline at y 340: the mono label BEAT and five 86 × 54 option cards (a `UiSegmented`) named from the grooves, with their meters. Choosing one calls `LooperService.SelectBeat`, which turns the metronome on. The beat dots show the beats of the bar playing (4, 3 or 2), centred where the four sat.
- **Setup:** `SetupDrums` (Run All runs it after `SetupSongs`) makes the kit if missing, writes the grooves and `Assets/Config/DrumConfig.asset` (created once with its defaults; the grooves and clips wired every run, tuned values kept), and adds the Looper root's ten drum sources and their wiring to Bootstrap. SetupPhase11 builds the BEAT row with the console, asking `SetupDrums.EnsureDrumConfig` for the names. Running SetupPhase8, SetupPhase11 and SetupDrums twice gives byte-identical files; the console prefab keeps all 407 objects it had and adds the row's 166.

### Interpretations and deviations
- **The chosen beat isn't saved:** each session starts on Click with the metronome off, as GM-27's metronome does. Only the BPM is saved.
- **A song or a lesson turns the drums off** rather than playing over them at another tempo. The warm-up leaves them alone.
- **6/8's BPM counts dotted quarters** (two to a bar), as Jarabe Tapatío's tempo does, so Son at 100 BPM is quicker than Cumbia at 100.
- **Ten drum sources** at priority 32, like the clicks: 32 marimba voices, two clicks and ten drums come to 44 of the 48 real voices before the ambience and UI sounds; if everything rang at once, Unity would drop the quietest.

### Results
- Compiles in the open 6000.3.25f1 Editor with no errors or warnings from our code.
- **EditMode: 494/496**, run in the open Editor through the Test Runner API (484 + 12 new). The two failures are still `SelvaWorldTests` and `PakalWorldTests.Lightmaps_BakedFromTheCurrentWorld` (stale since the 6.3 migration; they need a re-bake).
- New: `DrumLoopTests` ×12 (the grooves and kit as built, a groove's steps over both bars, the bar-line switch, a vals' and a son's bars, a BPM change, a groove chosen while off and PLAY's realignment, the click alone, no allocations, a hit's gentle push on the bands, the BEAT row and Bootstrap's sources). `UiPrefabTests` counts the console's 12 controls, each at least 54 units. `PerformanceBudgetTests` pass with the taller console.
- Docs: the PRD (§1, §3, GM-27, GM-34, UI-08, AUD-04, AUD-05, §6, "Feature — Drum loops", a revision), its external copy, the product PRD (a try-it step, §8, the scope, Sound, the features table, a revision) and the UI mockups ("Looper console" with a `beat` prop and the BEAT row, "Looper console · states" and the board frames 70 units taller; backup "(backup before drum loops)").

Human, in the emulator or on the Swan devkit (needs an APK built from this branch):
- [ ] On the looper console, BEAT › Cumbia: the metronome turns on and the cumbia starts on the next bar. Pop, Vals and Son each sound right and switch on a bar line.
- [ ] The beat dots show 4 beats for Click, Cumbia and Pop, 3 for Vals and 2 for Son; − and + change the tempo without a stumble.
- [ ] Record a loop over Vals: it lands on whole bars and stays with the drums for a couple of minutes; PLAY after STOP keeps them together.
- [ ] Options › Sound › Metronome sets the drums' level; the drums sit well under the marimba at the defaults.
- [ ] Selva's speakers and the crypt's lords pulse with the kick and hi-hat while the bars stay dark; drums alone never start a Surge.
- [ ] Pause and Resume: the drums stop and carry on. Pause › Songs › Listen and Learn turn them off; the attract mode doesn't start while they play.

## Feature: Menus at eye level and the tour (2026-11-19, the human's first playtest on the PICO Swan)
A feature after the Drum loops, not a numbered phase, on branch `feature/playtest-feedback` (from `main` at 26ca5b8, the drum loops plus the settings Unity 6.3 writes on its first Android build). No APK (the human's call). The playtest's seven points and the human's choices: the menus follow the view at eye level (asked for as a "2D element"), a controller tag plus the tour for the pause menu, and a hands-on tour.

- **Menus at eye level, following the view (UI-15, points 1 and 3):** `PanelFollow` (plain C#) opens a menu `MenuCenterBelowEye` 0.05 m under the eyes, ahead along the head's yaw; it stays still while it's read and glides back around the head (bearing, height and distance eased) when the head turns more than 25°, the eyes move more than 0.12 m or the player steps 0.30 m, settling within 2° / 0.015 m / 0.02 m. `PanelRouter` follows the safety notice, the height setup and the pause group with it (it replaces `SafetyHeight`, `HeightSetupTopAboveEye` and `PauseHeightBelowEye`; `UIConfig.CurrentVersion` 8). The pause menu, Options, Songs and the tour card are on a new **Menu** layer; `SetupTour` adds a URP overlay camera under the XR camera (culling only Menu, depth cleared, in the XR camera's stack, which now culls Menu out), and the router turns it on only while one of them shows, so the marimba no longer cuts into the menu.
- **Menu hint (UI-16, point 2):** `MenuHintView`, a 150 × 26 mm "MENU · PAUSE MENU" tag 8.5 cm over the left controller, turned to the player, in Play while unpaused and tracked, until the Menu button has opened the menu 3 times (`ProgressData.MenuOpens`, counted by `PauseInputRouter` through `SessionState.ToggleUserMenu`'s new return value; the menu at launch and focus loss don't count). It breathes at the tour's Menu step.
- **The stuck-looking cue (point 4):** the code had no lost strikes; three things made a counted strike look ignored. Step 1 asked for C4 and step 2's tune began on C4, so after "Nice!" the label came back on the same bar. Step 3 wanted the Hard sample layer — with the default soft mallets a velocity of 0.81, about a 3 m/s swing. Step 4 wanted six strokes within 0.3 s. And in lessons a repeated note (La Cucaracha opens with three) left the label where it was, while a first note struck during the phrase didn't count. Now step 1 is G4; soft and loud are by velocity (≤ 0.30, ≥ 0.50: a 0.9 m/s tap, a 2.2 m/s swing); the roll is 4 strokes within 0.45 s; the chip pops on every counted strike (`LessonCueView.Pop`) and shows "×3" counting down a repeated note (`LessonModel.RepeatsAhead`); a first note struck while the phrase is heard counts. `DemoConfig.CurrentVersion` 2 moves the asset's numbers (`SetupTour`).
- **No autoplay (point 5):** the attract mode is gone (`AttractTimer` and `DemoConfig.AttractIdleSeconds` removed); songs play only from Songs › Listen.
- **Songs on every size (point 6):** every shipped melody already fits Compact (C3–C6), so lessons never moved; now Listen also fits the range (`LessonCue.FitShift` over all its notes) and folds any note still outside by octaves onto a bar (`LessonCue.Fold`), so every note sounds and lights, and a range change mid-lesson refits the tune (`LessonModel.SetShift`).
- **The tour (GM-33, point 7):** `WarmupModel` and `WarmupService` (names kept so Bootstrap's references stay) run a welcome card (Skip tour, Start tour) and twelve steps: Strike, Follow, Soft and loud, Roll, Slide, Loop, then Beat (a groove on the BEAT row), Menu (the Menu button), Note names (Options › Practice › Note labels), Scales (Scale highlight on), Change the world (a world chosen or the panel closed) and Songs (the Songs panel opened), then the end card. At the marimba the stand shows the step (twelve dots, the welcome card, End tour); while paused the stand and cue hide and `TourCardView` (UI-17) hangs under the pause menu, Options or Songs with the step's instruction, Skip step and End tour. Songs › Tour replays it from step 1.
- **Setup:** `SetupTour` (Run All runs it after `SetupDrums`): the Menu layer, the menu camera, the TourCard and MenuHint prefabs, the menu prefabs moved to the Menu layer (after Phase 8 and SetupSongs build them on UI), DemoConfig's migration, and Bootstrap's wiring. `SetupSongs` builds the stand's welcome card and twelve dots, the cue's "×3" text and the Songs panel's Tour button. The menu prefabs' diff is layers only.

### Interpretations and deviations
- **"Make the pause menu a 2D element":** read as a flat menu that keeps to the player's eye level and isn't cut by the 3D world. A head-locked HUD would be the literal reading; the human chose "follows your view", which stays still while read (head-locked text is uncomfortable in VR). The safety notice and the height setup follow too but stay on the UI layer (nothing stands in front of them there).
- **"The initial menu is still too high":** the safety notice was centered 0.10 m under the eyes with its title 0.34 m above them, the height setup 0.06 m above them, and a panel placed once kept the height of the head at that moment. Both now center at eye level and follow the eyes.
- **The tour's app steps are hands-on** (the human's choice): the player does each thing; the tour card says where. Adjust instrument, Comfort and the marimba sizes are named on the end card's line rather than asked for.
- **A world counts as chosen when the world-select panel closes**, even on the current world, so a player who likes the world they're in isn't stuck.

### Results
- Compiles in the open 6000.3.25f1 Editor with no errors.
- **EditMode: 505/507**, run in the open Editor through the Test Runner API (496 before, +11 new or rewritten). The two failures are still `SelvaWorldTests` and `PakalWorldTests.Lightmaps_BakedFromTheCurrentWorld` (stale since the 6.3 migration; they need a re-bake). On the way: `PerformanceBudgetTests` caught Pakal's worst view at 41 transparent draws when the cue's "×3" used the mono font; it uses the name's font now and batches (40).
- New or rewritten: `WarmupTests` ×13 (the tour), `LessonTests` +5 (first note while hearing, ×3, a range change, `Fold`, every song on every size), `UiLogicTests` three new in place of the old pause-height test (eye level for three heights; still while read, then following a sit and a turn without passing through the player; the hint's rule), `UiPrefabTests` +1 (the menus on the Menu layer, the tour card's buttons, the hint ray-transparent; the stand's 14 buttons and 12 dots), `DemoSongTests` (no attract mode).
- Docs: the PRD (§3, GM-31 – GM-34, UI-01 – UI-03, UI-05, UI-07, UI-13, UI-14, UI-15 – UI-17 new, 5.2, 5.6, §6, "Feature — Menus at eye level and the tour", a revision), its external copy, the product PRD (§4, the controls, Songs, the tour, lessons, the scope, the features table, a revision) and the UI mockups (12c "Tour · the first launch", renamed from the warm-up page, with the welcome card, twelve dots, the new step 3 and 4 lines and the end card; 12 "Pause menu" with a UI-15 caption; 12a "Songs" with Tour; 12b "Lesson" with the cue's "×3" inset; new 12d "Tour card · under the pause menu" and 12e "Menu hint · over the left controller"; backup "(backup before the tour)").

Human, on the Swan devkit (needs an APK built from this branch):
- [ ] First launch (clear the app's data): the safety notice and the height setup open at your eye level, seated and standing, and follow you if you turn or sit down.
- [ ] After the marimba is placed, Menu opens the pause menu at eye level with nothing cutting into it; Options and Songs too. Turn away, sit or stand: it glides back in front and stays still while you read.
- [ ] The "MENU · PAUSE MENU" tag shows over the left controller in play and goes after the third time you open the menu.
- [ ] The tour opens on its welcome card; Skip tour ends it. Start tour: step 1's label moves to a new bar after one strike; soft and loud and the roll pass at an easy strength and pace.
- [ ] The tour reaches the beat, the menu (the tag breathes), note names and scales in Options, a world, and Songs, with the tour card under the menu; Skip step and End tour work on the stand and on the card; Songs › Tour replays it.
- [ ] No song starts by itself, however long you wait.
- [ ] Learn La Cucaracha: its repeated first notes count down "×3, ×2" and the label pops on each counted strike; striking the first note while the phrase plays counts it.
- [ ] Listen and Learn on Compact, Standard and Concert: every note sounds and lights.
- [ ] Frame rate with the pause menu open stays at the target (the menu camera is a second camera pass while it shows).

## Feature: Texture quality (2026-11-19, the human's request "enhance the visual quality of every 3D asset of the environments using the Blender MCP")
A feature after the playtest, not a numbered phase, on branch `feature/texture-quality` (from `main` at 938dc4e, the playtest merge). No APK (the human's call). Then, from the human's review: "make all speakers have a proper texture for the speaker … Inside the circle, mainly!", and keep the lords' frieze out of the lower woofer's ring.

- **Why the surfaces read flat:** NM_Lit lights static scenery from a non-directional lightmap (or probes), so a texture's relief reaches the diffuse light only through the albedo and the ORM's occlusion; the normal map shapes only the specular. Most sets had flat occlusion. Now every set derives its occlusion from the height field it paints and darkens its albedo a little in the creases. The shared helpers are in `kit/Selva/_selva.py` (`blur`, `occlusion`, `convexity`, `cells`, `run_down`, `scratches`, `ids_random`) and documented in `docs/ART_PIPELINE.md` ("Surface detail", with the aliasing rules: nothing finer than about five texels, and beta ≥ 3 for thresholded blobs).
- **Selva Lacandona:** heliconia leaves with midribs, veins, torn and dried edges; palm bark with leaf-scar rings and lichen; monstera veins under the circuit traces; scaled mushroom caps and ringed bracket fungi. The shared trim sheet (towers, machines, pipe rack, cranes, and the crypt's steel): a shade per panel, worn edges, rust running from the bolts, chipped paint, galvanized spangle, concrete tie holes weeping rust, blotchy rather than streaked rust (streaks turned sideways on vertical pipes). The deck's hex tiles brushed each its own way, with scuffs and dust in the grooves; the ground's aggregate, chipped edges, cracks, cushioned moss and leaf litter with twigs. Also the solar cells (busbars, dust), the temple facades (soot and rust runs), the calendar plate, the stela's pits and lichen, the ruins, river, far trees and clouds.
- **Tumba de Pakal:** `_pakal.stone_set` gains `tooling` (chisel lines, each block dressed its own way), `damp` (mould along the joints, calcite weeping from the bed joints) and `scuffs` (scratched, dulled polish, dust in the joints): the vault's walls take tooling and damp, the floor and the dais scuffs. The incensarios' clay at twice the canvas (`CLAY_SCALE`) with soot and chipped paint; jade with pale clouds, dark specks and healed cracks; Pakal's head a stucco grain and pores as a normal map (it was flat); wear and grain on the lid's stone, the glyph bands, the lords, the LEDs and the cinnabar bed. The lid's albedo stays as it was (a faint speckle only); it keeps the new occlusion and relief.
- **The speakers:** the lords' cabinet fronts were solid faces hiding the sunken woofers, horn and ports. `Part.cabinet(..., open_front=True)` leaves the front open and PakalLords cuts a baffle for the drivers (`mathutils.geometry.tessellate_polygon`), 9,228 triangles per group of three lords (budget 14,000). Inside each ring: a charcoal paper cone with pressed rings, a glossy dust cap, a satin surround and a crinkle gasket, the surround and the cone's rim lit by the lord's LED ring; the cabinet's covering is a fine vinyl grain instead of 4–6 cm pebbles. The relic flight cases, which share the lords' bands, were re-exported with them. Selva's stacks got the same cone and cap treatment. The frieze is trimmed so it no longer shows inside the lower woofer's ring (Friezes' budget 30 → 200; it uses 162).
- **Build and bake:** 30 assets rebuilt into `Assets/Art` (85 maps across 28 texture sets). Only the speakers' geometry changed; the other meshes' sidecars are identical and their FBX files, which differed only in header noise, were restored from git. Both worlds re-baked after the speakers' change (Selva 216 s, the crypt 50 s, then each probe on its own), every reflection-probe face clean; Unity 6.3's re-serialization of unrelated mesh assets and Bootstrap's input references was reverted and the stamps refreshed, so both worlds read current.

### Interpretations and deviations
- **Subtle in the headset's light:** in game the difference is about 1–3 grey levels per view on average; it shows most on the deck, the trim columns, the ground and the crypt's walls. The night lighting, texture compression and distance soften the rest.
- **The incensario body still looks stretched:** that's its UV layout, which this pass didn't change.
- **No review renders after the speakers** (the human asked to skip them).

### Results
- **EditMode: 507/507** after the bakes, in the open Editor (the texture-memory budget and both worlds' lightmap tests included; the two lightmap failures since the 6.3 migration are gone). Not re-run after the frieze trim (the human asked to skip it).
- Docs: `docs/ART_PIPELINE.md` (surface detail, the crypt's stone, the lords' drivers), the PRD and its external copy (a revision), the product PRD (a revision).

Human, in the Editor or on the Swan devkit (needs an APK built from this branch):
- [ ] Selva: the deck's tiles, the trim columns, the ground's moss and litter, and the plants' leaves show their detail at arm's length without shimmering.
- [ ] The crypt: the walls' chisel lines and damp joints, the scuffed floor and dais, the jade and the incensarios.
- [ ] The lords and Selva's stacks: cones, dust caps and surrounds inside the rings, the surround lit by the ring; no frieze inside the lower woofer.

## Removing the v1.1 worlds (2026-11-19, at the human's request)
The human asked about Scenario_Abyss, Scenario_Celestial, Scenario_CrystalCavern and Scenario_SynthHorizon ("Can you remove these and all of the references to them from the project?"). They were v1.1's other four worlds (Phases 3–5), out of the build since v2.0. Done on branch `feature/texture-quality`, alongside the texture pass. No APK, and no EditMode run (the human asked to skip it).

- **Removed:** the four scenes, their scenario definitions (`Config/Scenarios/{SynthHorizon, Abyss, CrystalCavern, Celestial}.asset`), their runtime code (`Scenarios/{SynthHorizon, Abyss, CrystalCavern, Celestial}/`: the layouts, Orbit, JellyRise, MantaPass, PlanktonEmitter, OrbHaloSpawner, StarFlareSet, GlintSpawner, SurgeScale, the shooting stars), their 52 PH_ meshes and 34 PH_ materials, their PH_Amb_ beds, `SetupPhase5`, the parts of Phases 1, 3 and 4 that built them, and the mesh builders only they used (Cone, Hemisphere, HexPrism, Lathe, Ribbon, Torus, Wing, DisplacedIcosphere, ValueNoise, BarycentricBaker). Also NM_NeonSky, NM_Sun and NM_Nebula, and the shader options only their materials used: NM_NeonUnlit's wire edges (`_NM_WIRE`, the UV3 barycentrics) and latitude stripes, and NM_RippleSurface's Surge sparkle. `LaneStamp` lost its stalactite `invert` flag. Everything went through `AssetDatabase.DeleteAssets` (116 paths, with their .meta files); before that, a GUID scan found only `ScenarioCatalog.asset` referring to them.
- **The ids stay (GM-21 – GM-24):** `ScenarioId` is now `Selva = 3, Pakal = 5`. Saves (`LastScenario`, the visited mask) and the layout seeds (`ScenarioDefinition.DefaultSeed`: 3007, 5007) store or derive from the numbers, so renumbering would have moved the worlds' layouts and misread old saves. `ScenarioCatalog` lists the definitions in id order and looks them up by `Id` (`Get`, `Step`), and `SetupPhase3` builds it that way; `SetupPhase8`'s world select walks the catalog instead of assuming contiguous ids; `SetupUtils.WireEnum` writes an enum's value (`intValue`), since a gapped enum has no index for it.
- **Old saves (5.6):** `ProgressService` boots a save whose `LastScenario` names a removed world into Selva, and masks the visited bits with `AllVisitedMask` (Selva's and Pakal's bits), replacing `ScenarioCount`. `SaveData`'s and `GameBootstrap`'s defaults are Selva.
- **Setup:** Phase 1 builds Bootstrap alone (no Synth Horizon gray box); Phase 3 defines Selva and Pakal only; Phase 4 builds no worlds and assigns only the beds that are missing; `AmbienceGenerator` renders Selva's and Pakal's placeholder beds (12 s loops). The catalog was rebuilt to [Selva, Pakal] with Phase 3's catalog step in the open Editor. Build Settings already held Bootstrap, Scenario_Selva and Scenario_Pakal, so they didn't change, and neither did the world select (it lists only shipping worlds).
- **Tests:** the four worlds' layout, Orbit, JellyRise and StarFlareSet tests and the Synth Horizon layout tests are gone, along with the tests of the deleted builders. `SceneWiringTests` checks Bootstrap, Selva and Pakal. `SelvaWorldTests` no longer looks for orbits. `ScenarioSwitcherTests` switch between Selva and Pakal. `AmbienceGeneratorTests` render Selva's and Pakal's beds. `LaneStamp_WritesUv2` stamps a step pyramid. New: `PersistenceTests.RemovedWorlds_DroppedOnLoad`.

### Results
- Compiles in the open 6000.3.25f1 Editor with no errors. `ScenarioId` is {Selva, Pakal}; the catalog steps Selva → Pakal → Selva; both definitions keep Id 3 and 5, seeds 3007 and 5007, their World configs and their beds.
- Lighting: both worlds' stamps are still current (`IsStale` false with each world as the active scene), so no rebake. None of Selva's or the crypt's static renderers use the two shaders that changed.
- EditMode tests not run (the human asked to skip them).
- Docs: the PRD (§1's scope, 2.2, GM-21 – GM-24, 5.6, §6, §7's completed phases, Q9 closed, a revision), its external copy, the product PRD (the worlds paragraph, Not in v1, decision 4, a revision) and the UI mockups: the six boards of the four worlds removed (27 → 21; the other boards keep their numbers, which this log cites), World select's four hidden cards and its "later update" line, the Hold B board over Selva with Tumba de Pakal as next and previous, and the unused Synth Horizon scene dropped from the menu boards' bundles; backup "(backup before removing the v1 worlds)". README.

Human, in the Editor:
- [ ] The Project window has no Scenario_SynthHorizon, Scenario_Abyss, Scenario_CrystalCavern or Scenario_Celestial, and Tools › NeonMarimba › Setup has no Phase 5.
- [ ] Play from Bootstrap: it boots into the last world. Pause › Choose a world shows Selva Lacandona and Tumba de Pakal, and B/Y switches between them.
- [ ] Run the EditMode tests when you're ready (skipped here at your request).

## Feature: Kiosco de Jovel, part 1 of 3 — the third world, its interfaces and the gray box (2026-11-20)
- **The request:** the human asked for a third world inspired by the kiosk of San Cristóbal de las Casas, then "Plan the Unity port".
- **What it is:** a feature after the texture-quality pass, not a numbered phase. It's on branch `feature/kiosco-world` (from `main` at 4ba19ef), with no APK.
- **The design:** the world was designed first as a standalone, `05_MarimbaSimulator/Reference/marimba_kiosco_de_jovel_standalone.html` with its sources in `kiosco_de_jovel_src/`. The human approved it ("looks good, refine it").
- **The plan:** three parts like Pakal's Phases 14–16, each its own branch and PR, each stopping for the human.
  1. This part: the PRD and every reference, the plumbing, the interfaces and the gray box.
  2. The plaza: the Blender kit under the texture-quality rules, the world builder and the bake.
  3. Motion: the flowers, the castillo Surge, Idle's mist and the plaza's bed.

- **The world (GM-35):**
  - `ScenarioId.Kiosco = 6` (seed 6007; GM-21's rule that new worlds take numbers from 6).
  - SetupPhase3 defines it: shipping, reverb City, its palettes from plaza.js. It's the third in catalog order, and Selva stays the first-run world.
  - `KioscoConfig` (`Assets/Config/KioscoConfig.asset`) holds the standalone's light:
    - fog #34374A at 0.011, blended 15 % toward the horizon;
    - the key light over the chandelier, at (0, 4.2, 0.2);
    - a trilight ambient: sky #444A5E, ground #473E34;
    - the eleven lights to bake: the chandelier, four café lights, four lamp groups, the cathedral's floodlight and the castillo;
    - four light pools: the chandelier and the lamps ahead on rms, the cathedral on the low band, the castillo on the onset;
    - lightmaps at 10 texels/m near and 3 far.
  - `KioscoLayout` (plain C#) is plaza.js's LAYOUT with z negated, so the cathedral is straight ahead. The octagon's face 0 looks at it, the columns stand at 22.5° + k × 45°, and the castillo is front-right at azimuth +43.5°.
  - `KioscoLayoutExport` writes `ArtSource/kiosco_layout.json` through `LayoutJsonWriter`.
- **Interfaces (TECH-10):** `IWorldLookSource` and `ILightPoolSource`, in `Runtime/Config/WorldSources.cs`.
  - SelvaConfig is a look source; PakalConfig and KioscoConfig are both.
  - `WorldLook.TryRead` reads any look source. Before, it switched on Selva and Pakal, and any other config silently got Selva's look.
  - `LightPoolsView._config` is any ScriptableObject that carries pools. It's the same field, so Scenario_Pakal's reference holds.
  - `EditorGlobals` pushes any world's pools.
  - `AppIconRenderer` takes the config from the scenario definition, and its `World` gains Kiosco.
- **Choose a world (UI-04):** three cards, each with its own picture (the human's choice). The row is 848 of the panel's 1440 units.
  - `Thumbnail` draws the shared background, then the world's own picture:
    - `TemplePicture` (Selva): the mandala over the stepped temple.
    - `CryptPicture` (Pakal): the corbelled vault, the lid tilted on its struts, the mask and its beam.
    - `KioskPicture`: the café's glow, the plinth, the body with its windows, the deck, the railing and columns, the umbrella roof in five rings, the valance, the drum, the onion dome, the finial and spire, and papel picado.
  - The line counts the worlds in words: "All three are open from the start. Every note you play changes the one you’re in."
- **Elsewhere in the UI:** the pause eyebrow ("Kiosco de Jovel · Plaza") and the title card come from the definition. Options › Sound's World reverb line is now "Each world's own space around you." (it was "The forest's…").
- **Ambience:** `AmbienceGenerator` renders `PH_Amb_Kiosco`, unpitched:
  - a crowd's murmur: brown noise low-passed at 350 Hz with a slow swell;
  - crickets: band-passed 4–6 kHz, gated at 14 Hz;
  - wind;
  - a distant cohete every 4–11 s.

  Before, a world it didn't know threw and stopped Run All at Phase 4.
- **Gray box:** `SetupKiosco` (Tools/NeonMarimba/Setup/Kiosco - The third world; Run All runs it after `SetupTour`):
  - creates KioscoConfig and writes the layout json;
  - builds `Scenario_Kiosco.unity` from PH_Kiosco_ meshes: the octagonal deck, railing, columns, umbrella roof, dome and spire, body, plinth with steps, the plaza at y −4.3, the garland's twelve discs lane-stamped C → B, and blocks for the cathedral, castillo, portales and trees, under an NM_Sky dome;
  - uses the unlit gray-box shaders, as the crypt's gray box did;
  - wires `ScenarioRoot._definition`;
  - sets Build Settings to Bootstrap, Selva, Pakal and Kiosco.
- **Texture cap (PERF-09):** raised from 256 to 320 MB (`PerformanceBudgetTests.TextureMemory_WholeBuild_Under320MB`). The build measures **217.1 MB** today (Selva 143.3 MB of it), so a plaza within its 96 MB keeps the build near 313 MB.

### Interpretations and deviations
- **Kiosco = 6:** the ids aren't renumbered (GM-21 – GM-24). The visited mask gains bit 6.
- **The castillo's pinwheels (planned for part 3):** fireworks spin fast. XR-06's ≤ 2°/s is for set pieces that fill the view. These stand 28 m away, and the largest covers about 5° of view, so the PRD has the audit take them by their size in view. The human may prefer slow wheels.
- **The pause boards in the mockups** keep Selva as their example eyebrow. The PRD lists all three eyebrows.
- **No lighting in part 1:** the gray box is unlit, like the crypt's was. KioscoLighting and the bake come in part 2.
- **Bootstrap's two InputActionReference fileIDs**, rewritten by the setup on Unity 6.3, were reverted as noise (memory: run-all noise).

### Results
- Compiles in the open 6000.3.25f1 Editor with no errors or warnings from our code. The setups ran clean: SetupPhase3, SetupPhase8, SetupSongs, SetupTour, SetupKiosco.
- **EditMode: 494/494**, run in the open Editor through the Test Runner API, twice: after the setup, and again after the select line's wording.
  - New: `KioscoLayoutTests` ×6. They check the z flip, the castillo front-right facing the kiosk, the garland C → B left to right inside the eave, the octagon with face 0 ahead, moving elements outside the still radius, and `LayoutJson_UpToDate`.
  - Extended: `ShippingTests`, `ScenarioSwitcherTests`, `PersistenceTests` (`Kiosco_RecordedAndKept`), `UiPrefabTests`, `WorldLookTests`, `WorldLayoutTests`, `SceneWiringTests` and `PerformanceBudgetTests`.
    - `ShippingTests`: three worlds in order, four build scenes, the look and City reverb.
    - `ScenarioSwitcherTests`: the three-world cycle.
    - `UiPrefabTests`: three cards, each with its own picture, and the line.
    - `WorldLookTests`: the plaza's look and pools, and every shipping config a look source.
    - `WorldLayoutTests`: the plaza's bed.
    - `SceneWiringTests`: Scenario_Kiosco.
    - `PerformanceBudgetTests`: 320 MB.
  - Selva's and the crypt's world, budget and lightmap tests pass unchanged. No rebake was needed.
- **Docs:**
  - The PRD v2.2, with v2.1 archived, and its external copy.
  - The product PRD v2.2.
  - The UI mockups (boards 03, 07, 13–17, the title), checked with headless Edge.
  - `CLAUDE.md`'s summary line, the README (refreshed: three worlds, the phases and features since v2.0), `docs/ART_PIPELINE.md`'s layout (`kit/Kiosco`, `kiosco_layout.json`), and the standalone's CONCEPT.md ("For Unity").

Human, on the Swan devkit (needs an APK built from this branch; I didn't build one):
- [ ] Pause › Choose a world shows three cards, each with its own picture, under "All three are open from the start."
- [ ] Selecting Kiosco de Jovel fades to the plaza's gray box:
  - the octagonal bandstand round you;
  - the plaza 4.3 m below;
  - the cathedral's block straight ahead and the castillo front-right;
  - its fog and the title card KIOSCO DE JOVEL;
  - City reverb and the placeholder crowd-and-crickets bed.
- [ ] B and Y cycle Selva → Pakal → Kiosco and round again, both ways.
- [ ] The pause eyebrow reads KIOSCO DE JOVEL · PLAZA. Options › Sound › World reverb reads "Each world's own space around you."
- [ ] Relaunch: the last world played opens.
- [ ] Selva and the crypt look and sound as before: their fog, the crypt's light pools.

## Feature: Kiosco de Jovel, part 2 of 3 — the plaza (2026-11-20)
- **The request:** the human's "Start part 2", after part 1 merged (PR #28).
- **Where:** branch `feature/kiosco-plaza`, from `main` at 9bbb63d. No APK.
- **Goal (PRD GM-35, part 2):** the full static plaza within budget, baked and reacting through its channels, replacing
  the gray box.

- **The Blender kit (`ArtSource/Blender/kit/Kiosco/`, 14 scripts, PRD 5.7):** the reference standalone's `plaza.js`
  ported piece by piece. The shared helper `_kiosco.py` holds:
  - `KPart`: `_pakal.Part` plus plaza.js's own builders (surface, quad_out, fan, card, vstrip, beam_path, paper_flower,
    tetra, band_box) and two-sided faces;
  - the standalone's mulberry32 `rng`, so the trees, palms, shrubs, flags and fronts land where the standalone puts
    them;
  - a numpy `Canvas` with common.js's `Pen` and `star`, for plaza.js's canvas textures, and a neon tube font for the
    signs and the vane's N S E O;
  - the bands, regions and emission slots the scripts share.
- **The scripts and their triangles** (90 modules, **183,320 triangles in all**, every module within its budget):
  - KioscoBandstand 27,776: the cement-tile deck, the PEJEL fascia, the railing, the eight fluted columns, the lace
    arches, the valance, the LED channels, the globes.
  - KioscoRoof 11,016: the umbrella roof's boards and brocade zones, rafters and purlins, the ribs, the drum, the onion
    dome and its ribs, the gilt spire and the vane.
  - KioscoChandelier 6,402. KioscoGarland 16,260: the twelve dahlias, the rope.
  - KioscoBody 20,832: the café's body, the plinth and its fence, the fiesta's paper flowers.
  - KioscoPlaza 17,714: the paving, the street, the curbs and their neon, the planters.
  - KioscoTrees 38,672: ash and laurel, Canary palms, Washingtonias, the fairy lights and wraps.
  - KioscoStreetLife 20,472: lampposts, benches, the café's terrace, the stalls, the balloons.
  - KioscoPapel 11,136. KioscoCathedral 4,464. KioscoPortales 530 (27 fronts, 22 signs). KioscoCastillo 5,292 (the
    tower, the chase, five wheels and the crown on their own origins). KioscoValley 1,730. KioscoSky 1,024.
- **Texture sets:** 25 sets under `Assets/Art/Textures/Kiosco`, each with the surface-detail pass (height → normal and
  occlusion, creases darkened).
- **Unity:**
  - **`KioscoWorldBuilder`** places every module under `Scenario_Kiosco/ScenarioRoot/World` in 15 groups:
    - 29 NM_Lit materials and 6 NM_Glow ones;
    - one renderer per module: 72 draws in the worst view;
    - the cut-outs (lattice, lace, papel picado, leaves, shrubs) alpha-clipped, probe-lit and shadowless;
    - the small lights merged into three glow renderers with their channels in UV1;
    - the vane and the castillo's wheels and crown on pivots at their anchors (the wheels facing the kiosk);
    - the eleven baked lights, the probes (the bandstand, the eave and roof, a 6 m grid over the plaza), one
      reflection probe, the light pools.
  - **Channels Unity writes:** the garland's TEXCOORD3, C on the left to B on the right; each lamppost's collar's band
    by its sector.
  - **`SetupKiosco`:** 45 rows in the ReactiveMaterialTable, transcribed from the standalone's reactive materials. The
    large areas (the roof's and the cathedral's zones, the dome, the curbs' neon) are on safe channels. It builds the
    World and retires the gray box.
  - **`KioscoLighting`:** the bake on demand. It baked in 27 s into two 512² lightmaps; the reflection probe's six faces
    are clean (no saturated face).
  - **`ArtModelPostprocessor`:** the Kiosco kit is readable (version 2).
- **NM_Glow:** channel 24, the harmony, is now read (it was 0 in the glow shader), and a new colour source, Harmony,
  lights the chandelier's crystals in the strongest pitch class's colour, as the standalone's do.
- **Docs:**
  - PRD: GM-35's budgets as built and its trees without far impostors; the external copy matches.
  - docs/ART_PIPELINE.md: the Kiosco kit section.
  - README: the status row.

### Interpretations and deviations
- **One renderer per module, not merged.** Selva's `StaticCombiner` gives every merged piece an equal share of the
  lightmap, which would starve the plaza-wide pieces. The worst view's 72 draws fit the 100 cap without merging.
- **Budgets moved within the whole** (PRD GM-35 updated):
  - the garland 8k → 16k: the dahlias at 3 × 4 per petal, one-sided toward the player;
  - the body and plinth 15k → 21k: the fiesta's flowers;
  - the lampposts 10k → 16k;
  - the papel picado and lights 10k → 12k.

  The cathedral and the portales took far less than planned, and the plaza is about 183k of its 254k.
- **No far impostor trees:** the standalone has none beyond the plaza.
- **Cut-outs are two-sided geometry** (NM_Lit culls; the standalone draws them unculled), probe-lit and shadowless: a
  baked shadow would treat a lattice as a solid sheet.
- **Overlays folded in:** the roof's brocade zones are on the underside itself and the cathedral's light lines on its
  façade (zones maps), not additive overlays as in the standalone. The vane's arms and letters stay fixed; only its
  arrow will sway (part 3).
- **Signs:** the portales' signs are neon tube letters on dark boards (no font is rasterized in the build); the
  balustrades are drawn as their average shade (their balusters would be finer than five texels).
- **The sky** is a `_Sky` map (sRGB) in AR_KioscoSky's emission slot, so its dark gradient keeps its precision.
- **Smaller savings:**
  - 200 leaf cards per tree (230 in the standalone), fronds as 1 × 6 strips;
  - agapanthus heads of 6 florets;
  - lampposts at 6 segments;
  - the skipped draws of the rng still taken, so the rest lands where the standalone puts it.
- **The helpers:** three helper agents wrote the scripts in parallel from one spec, building one at a time; their
  shared code was then moved into `_kiosco.py` and everything rebuilt once.

### Results
- **Compile:** no errors in the open Unity 6000.3.25f1 Editor.
- **Setup:** `SetupKiosco.Run` built the World. Its only warning was the stale lightmaps, which the bake then cleared.
- **The art build:** `build_all.py` built the 14 Kiosco assets and left the other worlds' 35 unchanged.
- **The bake:** `KioscoLighting` baked in 27 s into two 512² lightmaps (no invalid values); the reflection probe's six
  faces are clean.
- **EditMode:** 505/505.
  - 504 passed in the full run. `PerformanceBudgetTests.TextureMemory_WholeBuild_Under320MB` timed out there (the
    Editor ran throttled in the background) and passed on its own in 119 s, against a 180 s timeout.
  - New: `KioscoWorldTests` (8) and `KioscoBudgetTests` (2); the reactive table's row count includes the plaza's.
- **Budgets:**
  - Scenario_Kiosco's worst view is 172,994 triangles and 72 draws (heading 0°), out of 183,144 in all.
  - With the marimba and the UI, the frame is 212,968 triangles, 121 draws and 33 transparent (limits 400k, 150, 40).
  - The plaza's textures are 55.0 MB on Android (≤ 96), and the whole build's 271.7 MB (≤ 320).
- **Not checked:** nothing on the Swan or in the emulator (no APK), and no renders (the human's standing rule).

Human, on the Swan devkit (needs an APK built from this branch; I didn't build one):
- [ ] Choosing Kiosco de Jovel opens the lit plaza from the bandstand:
  - the cement tiles, the railing's lattice, the columns, the roof's boards and brocade overhead;
  - the chandelier, the garland;
  - the plaza below in fog with its lampposts, trees and lights;
  - the cathedral straight ahead, the castillo front-right, the portales and the hills.
- [ ] The garland's flowers light in their pitch classes, C on the left to B on the right, and dim outside the
  highlighted scale.
- [ ] Each strike's pulse climbs the columns, runs along the roof's ribs and out along the papel picado and the curbs.
- [ ] The cathedral's light lines and the roof's brocade answer their bands; the chandelier's crystals glow in the
  harmony's colour.
- [ ] The lattice, lace, papel picado and leaves read cleanly at arm's length (no shimmer, no missing backs).
- [ ] 90 Hz holds looking all round (R27).
- [ ] Selva and the crypt look and sound as before.

## Feature: Kiosco de Jovel, part 3 of 3 — motion and the castillo (2026-11-20)
- **The request:** the human's "Okay, continue", then their choice to commit part 2 and build part 3 on top of it.
- **Where:** branch `feature/kiosco-motion`, from `feature/kiosco-plaza` at 5ba0843 (part 2, not yet merged). No APK.
- **Goal (PRD GM-35, part 3):** the plaza moves with the music within XR-06: the flowers open, the globos rise, the vane
  sways; the castillo Surge; Idle's mist; the plaza's own bed.

- **The flowers open:** each dahlia opens toward the player on a strike of its own pitch class (NM_Lit's pump along
  TEXCOORD3.zw, StrikeMatch.PerVertex, 4 cm). Blender writes each petal's Motion weight (0 at the heart, 1 at the tips).
- **The vane** sways ±14.3° at 0.011 Hz (the standalone's), a peak of 1°/s (SinusoidSweep).
- **The globos de cantoya** (`KioscoMotion.py`, new): 46 rise always (rms) and 80 more in the Surge, from the
  standalone's seeds, round the plaza 8–53 m out (NM_Glow's drift; 6-sided lanterns of 24 triangles).
- **The castillo Surge:**
  - `CastilloModel` (plain C#) holds the standalone's timings in KioscoConfig: the wheels light from the bottom tier up
    and spin fast, then go dark; the crown lights, spins and flies 22 m up; the burst grows and fades at the top.
  - `CastilloSurge` (a SurgeSetPiece) drives the pivots and each piece's glow through a property block, with no
    per-frame allocations. Its renderers (the sparks, the burst, the Surge's globos) show only while the Surge plays.
  - The wheels turn slowly (0.15 rad/s) at all times, as in the standalone.
  - `KioscoCastillo.py` adds the wheels' sparks (one mesh, 1,800 triangles) and the burst (640).
- **Idle:**
  - The fog closes in (0.011 → 0.03) and turns a lamplit grey-violet: `WorldLook` gains an optional Idle fog, and
    `ReactiveGlobalsWriter.Fog` leans to it by the Idle level. Selva and the crypt have none, so their fog is unchanged.
  - 38 mist sheets on the Idle channel thicken round the plaza and over the valley (NM_Glow).
- **NM_Glow:** a negative drift speed falls (the sparks), mirrored in `ReactiveEmissionModel.DriftOffset`.
- **The plaza's bed (AUD-03):** `KioscoBedGenerator`, `Audio/Kiosco/Kiosco_PlazaBed.wav`, replaces part 1's
  placeholder. It's a 24 s seeded loop at −12 dBFS of filtered noise only:
  - the crowd's murmur and chatter;
  - two crickets;
  - the air in the palms;
  - distant cohetes and their crackle.
- **Docs:**
  - PRD GM-35: the globos as built, Idle's dimming by the fog, the sparks' falling drift. The external copy matches.
  - The product PRD's row and wording.
  - README; ART_PIPELINE's moving lights.

### Interpretations and deviations
- **Branching:** part 3 sits on part 2's branch, as the human chose; both PRs can merge in order.
- **The sparks are one renderer, not five.** They don't turn with the wheels, and five would take the plaza's frame to
  42 transparent draws, over PERF-07's 40.
- **The globos rise all round the plaza** as in the standalone (the approved design), not from the balloon seller's
  bunch as the PRD first said. The PRD is corrected; their budget is 3k, not 1k.
- **The flowers open, not grow:** the standalone scales each flower by up to 16 %. NM_Lit has no scale about a point, so
  the petals open toward the player along the flower's facing, tips most, within XR-06's 8 cm.
- **Idle's lanterns and strings dim through the thicker fog**, not on their own: NM_Lit's slots have no Idle term. The
  mist sheets stand still (the standalone sways them slowly far off).
- **The castillo's pinwheels** spin as fireworks do. The audit takes them by their size in view: at most 6° each from
  the player's eyes; the bottom wheel is about 5.9°.

### Results
- **Art:** `build_all.py` built KioscoCastillo, KioscoGarland and the new KioscoMotion; the other 47 assets were
  unchanged. Every module is within budget; the plaza is now 188,684 triangles.
- **Compile:** no errors in the open Editor.
- **Setup and bake:**
  - `SetupKiosco.Run` built the World and set the plaza bed as the ambience.
  - The re-bake took 90 s (the flowers' mesh and materials changed); the reflection probe's six faces are clean.
- **EditMode:** 513/513.
  - The full run passed 512. Its one failure was `KioscoMotionTests.NothingNearThePlayerMoves…`, which measured the
    globos by their bounds, and those hold the player's axis since the globos ring the plaza. The test now checks
    every vertex, and the Kiosco tests (25) pass.
  - New: `KioscoMotionTests` (8).
- **Budgets:**
  - Scenario_Kiosco's worst view: 177,894 triangles and 76 draws (heading 0°).
  - With the marimba and UI: 217,868 triangles, 125 draws and 37 transparent (limits 400k, 150, 40).
  - Textures: 55.0 MB.
- **Not checked:** nothing on the Swan or in the emulator (no APK), and no renders.

Human, on the Swan devkit (needs an APK built from this branch; I didn't build one):
- [ ] Each flower opens a little toward you when its pitch class is struck, in its colour; nothing near you moves.
- [ ] The globos rise slowly all round the plaza; the vane on the spire turns slowly.
- [ ] A Surge fires the castillo:
  - the wheels light and spin from the bottom up, their sparks falling;
  - the crown spins up and bursts in a ring of light;
  - many more globos rise;
  - it reads as fireworks, not discomfort.
- [ ] Stop playing: after about 8 s the mist closes in grey-violet round the plaza; playing again clears it.
- [ ] The plaza's bed (crowd, crickets, cohetes) plays under City reverb and never sounds like a note.
- [ ] 90 Hz holds in the Surge and in Idle.
- [ ] Selva and the crypt look, sound and fog as before.

## Feature: The menu ray and mallet slides (2026-11-20)
- **The request:** the human's report "There is still an error when the pause menu is opened. The raycast of the controller does not appear at all, and the user gets stuck trying to select an option. Please force the raycast to be active when the user enters the Pause Menu", and "The user should be able to drag the mallet on the marimba and the key should be active … add volume depending on the strength of the hit … put a max volume for each sound."
- **Where:** branch `feature/menu-ray-and-drags`, from `main` at adbb63e (Kiosco part 3 merged). An APK, built and installed at the human's request (see Results).
- **Goal (PRD "Feature — The menu ray and mallet slides"):** the ray reaches and always shows over the menus; a mallet slid along the bars plays each bar it reaches, as loud as it slid; no note louder than a ceiling.

### The ray (UI-15, XR-13)
- **The cause:** XRI's UI raycast (`TrackedDeviceGraphicRaycaster.ShouldTestGraphic`) skips every graphic whose layer isn't in the far caster's raycast mask, and the Near-Far Interactors' masks held Default, UI and layer 31, not Menu. Since the tour feature moved the pause menu, Options, Songs and the tour card to the Menu layer, the ray never hit them: `UiRayLineGate` (which shows a line only on UI) never showed it, and the trigger pressed nothing; only the Menu button (resume) still worked. The tests of that feature checked the layers and the camera, not the rays' reach.
- **A second cause, behind the first:** the menu camera draws the Menu layer after the XR camera with its depth cleared, so the ray line, the controllers and the mallets (all on Default) were painted over wherever a menu covered them, the ray's tip on the menu included.
- **The fix:**
  - `SetupMenuRay` (new, in Run All after `SetupKiosco`): every far caster in Bootstrap takes the layers of the canvases the ray can press (a `TrackedDeviceGraphicRaycaster`: UI and Menu). The Bootstrap diff is the two masks (0x80000021 → 0x80000421).
  - `UiRayLineGate.SetMenuRays`, called by `PanelRouter.Refresh` with the menu camera's state: while the pause menu, Options or Songs shows, both rays show whether or not they point at a menu (the user's "force the raycast to be active"), resting at `UIConfig.MenuRayLength` 1.0 m when they point at nothing (0.25 m otherwise); the rays, the controller models and the mallets go to the Menu layer, so the menu camera draws them over the menu with depth among themselves; the casters' masks take the Menu layer again at runtime. Closing the menu puts each renderer back on its own layer and gates the rays as before. Allocation-free (the renderers are gathered once in Awake).
  - Every world light's culling mask is Everything, so the controllers and mallets stay lit on the Menu layer; nothing under the controllers has a collider.

### Slides (GM-05b)
- **Before:** only a downward crossing of a bar's hit plane at ≥ 0.25 m/s sounded, and a struck mallet stayed disarmed until it rose 1.2 cm above the bar, so a mallet dragged along the marimba was silent (a v1.1 test, `LateralMoveBelowPlane_IntoNeighbor_NoStrike`, even required it).
- **Now, in `StrikeDetector` (plain C#):** a head inside a bar's footprint from `DragDepth` 0.04 m below its hit plane to `DragAbove` 0.004 m above it is on that bar (the nearer plane wins where both rows qualify). Sliding onto a bar it wasn't on, from bar level (another bar, a gap, past an end), at `DragMinSpeed` 0.15 m/s or faster along the bars, no steeper than `DragMaxSlope` 1, sounds it; off a bar and back onto it is silent, back and forth sounds each way. A slide disarms like a strike, and never sounds in the same frame as one.
- **How loud:** `DragVelocity01` = 0.6 × clamp01((speed − 0.15) / (2.0 − 0.15)) ^ 0.8: about 0.12 at 0.4 m/s, 0.38 at 1.2 m/s, 0.6 from 2 m/s. It's an ordinary `StrikeEvent`, so the bar glows, the world answers, the mallet buzzes, the looper records it and lessons count it; `StrikeHit.Dragged` marks it.

### Volume (GM-09b)
- **Already there:** the strength of a hit set its gain (−24 dB × (1 − v^0.6), 0 dB at v = 1, with the sample layer by velocity). Every sample is normalized to −1 dBFS, so the velocity gain is the only loudness.
- **Now:** `AudioGain.NoteGain` caps it at `AudioConfig.MaxNoteDb` −3 dB, before Master and Instrument. Hits softer than v ≈ 0.8 (≈ 3.1 m/s) are unchanged; harder ones play at the ceiling. It covers every marimba voice (strikes, slides, loop notes, songs), not the drum loops.

### The app version
- **The request:** "Can you also update the version of the project to be 1.1.3" (asked during this feature).
- `SetupPhase0.AppVersion` = "1.1.3" replaces the hard-coded "0.1.0" (Run All would have set it back), applied to the Player settings in the open Editor: the `ProjectSettings.asset` diff is `bundleVersion` alone. The Android version code stays 1; nothing has been uploaded to a store yet (Phase 13).

### Interpretations and deviations
- **"Force the raycast to be active":** both rays always on while a menu on the Menu layer shows. The world-select panel, the safety notice and the height setup stay on the UI layer with the gated ray (the ray reached them all along).
- **The controllers and mallets go over the menus too:** without it the ray would start from a hidden controller whenever a hand is in front of a menu.
- **"Volume depending on the strength of the hit":** already true of strikes (GM-06, GM-09); slides now follow their speed, and "a max volume for each sound" is one ceiling on every marimba note, not one per bar or register.
- **No UI text change:** the pause Controls card still says "Play · Swing a mallet", so no prefab rebuild and no mockup change. The mockups already draw a controller ray over their menu pages, the pause menu's among them.
- **Names:** "slide" in the code and PRD (the user's "drag"); `StrikeConfig`'s section is "Drag".
- **The config assets** were saved once in the Editor so the eight new values are in StrikeConfig, AudioConfig and UIConfig (no version bump; the defaults are the values).

### Results
- **Compile:** no errors in the open Editor (6000.3.25f1).
- **Setup:** `SetupMenuRay.Run` widened both far casters' masks; the Bootstrap diff is those two values. The three config assets gained the eight values.
- **EditMode:** 530/530 in the open Editor (513 before). New: `SlideTests` ×12, `AudioGainTests` +3, `VelocityTests` +1, `SceneWiringTests.Bootstrap_EveryRayReachesEveryMenu`; `StrikeDetectorTests.LateralMoveBelowPlane_IntoNeighbor_Slides` replaces `…_NoStrike`. The version constant (Editor-only) came after this run; it compiled and set the version.
- **The headset:** before this build, the Swan's `com.uaybalam.marimba` was `Builds/NeonMarimba.apk` of 2026-11-20 23:02 (same MD5), built from main before this feature; it's kept as `Builds/NeonMarimba_2026-11-20-2302.apk`.
- **APK (the human's "Yes, build + install"):** built from this branch in the open Editor (`BuildScript.BuildAndroid` queued from RunCommand, the Editor in front), 24.5 min with about 1 GB of RAM free: `Builds/NeonMarimba.apk`, 191 MB, version 1.1.3. `adb install -r` on the Swan succeeded; the installed APK's MD5 matches and it reports versionName 1.1.3 (versionCode 1). The build left `preloadedAssets` (PXR_Settings, the input actions, the XR settings) in `ProjectSettings.asset` and the subtarget at Generic: both restored (the in-memory list was already empty; ASTC set again), so the settings diff is the version alone.
- **Not checked:** the app hasn't been launched on the Swan by me, nothing in the emulator, no renders.

Human, on the Swan devkit (this branch's APK is installed):
- [ ] Menu opens the pause menu with both controller rays showing over it: a faded 1 m line pointing past it, brighter on a button. Controllers and mallets in front of the menu show over it.
- [ ] The trigger presses Resume, Choose world, Adjust instrument, Options (its tabs, sliders, toggles, Done), Songs (Listen, Learn, Back) and the tour card's Skip step and End tour.
- [ ] After closing the menu the rays go, and show again only when pointing at the looper console, the lesson stand or the world-select panel.
- [ ] Hold a mallet down on the bars and slide it along the naturals: each bar sounds as the mallet reaches it, gently quiet, quickly firm; back and forth sounds each way; off a bar and back onto it is silent.
- [ ] Slide along the accidentals (lifted to their height): each sounds.
- [ ] Ordinary strokes don't sound a neighbour as the mallet follows through, also near the naturals' back ends; rolls still work.
- [ ] Soft taps are quiet, firm strokes loud, and the hardest strokes stop getting louder; loops and songs are no louder than before.
- [ ] Record a loop of slides: it plays back with them.
- [ ] The installed app reports version 1.1.3 (the headset's app info, or `adb shell dumpsys package com.uaybalam.marimba` → versionName).

### Rework after the first Swan test (2026-11-21)
- **The human's report:** "When the mallet goes in a space between a key, the mallet moves downwards, making a glitch on the placement and preventing the next key from being played. As well, the dragging … isn't working. Please rework the logic here, and prevent the mallet from ever going down if it goes between the keys, even if there's technically an 'empty' space. For context, it's when the circle under the mallet's end appears or starts being rendered."
- **What was wrong:**
  - The visual clamp (GM-11) and the contact ring looked only for a bar's own footprint. Over the gaps between bars (0.4–1.2 cm) they let go: the drawn mallet dropped to the tracked head under the bars, and the ring blinked off and back on at the next bar.
  - A push deeper than the clamp's 25° drew the mallet through the bar.
  - Slides counted only down to 4 cm under a bar's top and from 0.15 m/s, and a gentle one played at about −18 dB. A mallet that looks like it rests on the bars can be many centimetres under them (the clamp hides it), so pushed-in or slow drags were silent or near silent.
- **The rework:**
  - **The surface:** `InstrumentLayout.FindBarBridged` gives a gap between neighbouring bars no wider than the head (`StrikeConfig.GapBridge` = 2 × `HeadRadius`, 3.2 cm) to the nearer bar, where both bars are. The 6 cm spaces with no accidental stay spaces.
  - It's used by strikes, slides, dead strokes, the visual clamp and the ring. A stroke into a gap now sounds the nearer bar (it was silent: `GapCenterBetweenNaturals_NoStrike` is now `IntoTheGapBetweenNaturals_StrikesTheNearerBar`).
  - **The clamp:** up to `VisualClampMaxDegrees` 40° (25°); deeper pushes hold the mallet at the limit instead of drawing it through. An unreachable plane lifts the head as high as the limit allows.
  - **Slides:**
    - `DragDepth` 0.10 m (0.04), `DragAbove` 0.006 m (0.004), `DragMinSpeed` 0.05 m/s (0.15).
    - The accidentals first, as the clamp draws them (the nearer plane won before, so the bar heard could differ from the bar drawn).
    - A follow-through is now a fast and steep path: faster than `DragSteepSpeed` 0.4 m/s up or down and steeper than `DragMaxSlope` 1. Before, any path steeper than 1 failed, which a slow drag while sinking into the bars did.
  - **Loudness:** `DragVelocity01` runs from `DragMinVelocity01` 0.2 (about −15 dB, always audible) to `DragMaxVelocity01` 0.7 at `DragMaxSpeed` 1.5 m/s (it was 0 to 0.6 by 2 m/s).
  - `StrikeConfig.asset` holds the new values (written through the Editor).
- **Interpretation:** "prevent the mallet from ever going down … between the keys" is read as the whole playing surface. The gaps can't swallow the head, a push can't draw it through a bar, and off the instrument (past the ends, in front, behind) it still goes down as before; in the accidental row's E–F and B–C spaces it goes down onto the naturals, or past their ends.
- **Results:**
  - **Compile:** no errors in the open Editor.
  - **EditMode:** 542 tests. The full run passed 541; its one failure, `DemoSongTests.Player_StopCancelsWhatHasntSounded_DropsAfterAHitch_NoAllocations` (the song player's allocation probe, which this rework doesn't touch), passed when re-run alone.
  - New or changed: `InstrumentLayoutTests.Bridged_…` ×3, `MalletVisualSolverTests` (four, in place of `BeyondMaxDegrees_Unclamped`), `ContactRingModelTests.OverTheGap…`, `StrikeDetectorTests.IntoTheGap…` and `…IntoTheSpaceWithNoAccidental_NoStrike`, `SlideTests` (+6: into the gap and back, the neighbour from halfway, slow, slower than the minimum, 8 cm deep, sinking), `VelocityTests.Drag_…`.
  - **APK:** built in the open Editor in 41 min (low free RAM) and installed on the Swan: version 1.1.3, the installed MD5 matches. The settings diff is still the version alone (the build's preloaded assets and Generic subtarget restored in the build callback).
  - **Shared checkout:** the Kiosco realism session works on its own paths in this folder; none of them are in this feature, and it kept out of Unity during this build.
  - **Not checked:** the app hasn't been launched on the Swan by me.

Human, on the Swan devkit (the reworked APK is installed):
- [ ] Slide a mallet across the naturals: it glides over the gaps without dipping, the ring under it stays on, and every bar sounds as the mallet reaches it, also slowly and also pushed well into the bars.
- [ ] A stroke that lands between two bars sounds the nearer one.
- [ ] Push a mallet deep into the bars: it tilts up and stays on top instead of going through.
- [ ] Ordinary strokes, fast passages and rolls don't add notes from the follow-through.
- [ ] The earlier checks still hold: the rays over the menus, soft and loud strokes, the ceiling, loops of slides, version 1.1.3.

### The contact ring under the drawn head (2026-11-21)
- **The human's second Swan test:** the slides "work perfect", but "the circle that is rendered below the mallet when it's close to a key doesn't properly follow the mallet's head end."
- **Why:** two causes.
  - The ring was placed under the tracked head. The head is drawn turned about the grip by the visual clamp, which moves it along the bar as well as up: about 3 cm at an 8 cm push, and more with this feature's 40° clamp.
  - It was placed in LateUpdate. The controllers (and their mallets) take one more pose just before rendering (the TrackedPoseDriver's before-render update), so the ring trailed a moving mallet.
- **The fix:**
  - `MalletVisualSolver.DrawnHead` gives the head as drawn.
  - `InstrumentController.OnBeforeRenderVisuals` (`Application.onBeforeRender`, at XRI's `k_BeforeRenderLineVisual` order, as the ray line) applies the clamp and places each ring from the controllers' final poses.
  - Strikes, slides and dead strokes stay in LateUpdate on the tracked head.
  - The clamp now uses the final pose too, so the drawn head no longer dips under a bar for a frame on a fast stroke.
- **Test:** `MalletVisualSolverTests.TheRingSitsUnderTheDrawnHead_NotTheTrackedOne`.
- **Results:** compiles; EditMode 543/543 in the open Editor. APK built in 37.6 min and installed on the Swan (version 1.1.3; the installed MD5 matches). The settings diff is still the version alone. The Kiosco session's brief dry-run slip (02:35–02:36, reverted) came after the tests and after the build compiled its scripts; the Editor log shows no file changes, compile or reload during the build, so none of it is in the APK.

Human, on the Swan devkit (this APK is installed):
- [ ] The glowing ring under each mallet sits right under the head you see, as you approach a bar, while resting on it pushed in, and while sliding or striking fast.
- [ ] The mallet still stays on top of the bars and across the gaps, and slides still play.

## Feature: Kiosco realism, part 1 of 3 — the spot, the bandstand's ornaments, the sky and the air (2026-11-21)
- **The request:** the human, after seeing Kiosco de Jovel on the Swan:
  - "The environment still looks very unpolished and low-effort … improve the world with more details, and as well improve the models … more realistic … Currently it feels very cartoonish."
  - "Move the placement of the marimba a bit further. Not at the center, but closer to the edge."
  - "The sky also looks very unpolished, please give it more texture and populate it with more stars."
  - "Every element should have more details. Specifically the ornaments."
- **The human's choices:**
  - real fixtures instead of neon outlines, keeping every reaction;
  - the spot 1.5 m toward the cathedral, not 2.5 m, so the garland stays in view;
  - three parts, nearest first.

  During part 1 the human also asked for more detailed paper decorations ("improve the stars color papers … give them more details"), then: "Then wait until Part 2". The paper flowers and papel picado are part 2's.
- **Where:** branch `feature/kiosco-realism-1`, from `main` at 19db58c (the menu-ray feature merged).
- **Goal (PRD "Feature — Kiosco realism", part 1):**
  - The player stands 1.5 m toward the cathedral.
  - The bandstand around them is real cast iron and tile, lit by its fixtures.
  - The sky is a rich highland night.

### The spot
- `KioscoLayout.PlayerSpot` = (0, 0, 1.5), in the kiosk's frame and in the layout file as `player`.
- `SetupKiosco` stands the World at −PlayerSpot, so the rig, and the marimba placed in front of it, stay at the scene's origin. Everything in the World moves with it.
- The light pools follow through `ILightPoolSource.PoolOrigin`, in `LightPoolsView` and the Editor's globals (the bake's probe); Pakal's origin is zero.
- The castillo's wheels face the spot.
- From the spot:
  - the front railing is 2.93 m ahead;
  - every garland flower is over 3 m from the eyes, so they keep opening within XR-06;
  - the castillo's bottom wheel is 5.8° across, within the ≤ 6° audit.

### The bandstand (KioscoBandstand.py, rebuilt)
- **New helpers in `_kiosco.py`:**
  - `sweep`: a section along a path, mitred, capped;
  - `scroll_path`: a C or S body with an eye at each end;
  - `moulding`: a profile mitred round the octagon;
  - `fluted`, `leaf` (acanthus that rolls over) and `lathe_at`;
  - `KPart.washing`: each corner's slot weights from a fixture's falloff.
- **Railing:** a moulded handrail on a top rail, a bottom rail and square balusters, four bays a face.
  - Each bay holds a cast PEJEL rosette (a rhombus in a rhombus round a boss, four small eyes) and C-scrolls.
  - Pattern levels: all four quarters on the three faces in front of the player; the baluster scrolls only beside; rosettes and bars behind.
- **Columns:** a square plinth, an Attic base, a fluted shaft (16 flutes) with a swell, a banded collar, an astragal, a bell capital in two rings of acanthus with four volutes, a square abacus; an uplight at each foot.
- **Above:** the eave beam mitred round the octagon, its inner face a bead, the frieze's recessed band and an ovolo.
  - Pierced spandrels: an arched chord doubled, a C- and an S-scroll in each haunch, a gallery of cast rings, a rosette, a turned drop.
  - The valance: a pressed sheet whose scallops are the geometry and whose punched holes are its alpha, with turned drops.
  - The globes: opal glass on scrolled brackets.
- **Tiles:** cement tiles at true scale (2048² over 1.6 m, 20 cm tiles), four turned to a rosette in oxblood and charcoal with ochre petals; quiet wear, sunk grout.
- **Frieze:** the brocade stencilled in muted weavers' colours on an aged cream ground, flaked and crazed, lit from below.
- **The light:**
  - AR_KioscoIron is a slot material with three warm rows, each falling off from its fixture: the rail (lowmid, the LED strip under the handrail), the columns (rms, the uplights) and the spandrels (mid, a cove under the beam).
  - Its emissive map is the paint lit (six times the paint's colour, less on chips), so lit iron reads as iron; the roof's, the chandelier's and the plaza's iron carry no weights.
  - The valance keeps its own row (brilliance, lit from behind the eave).
  - The fences' lattice no longer lights.
  - The railing's lattice cards and the column strips are retired.

### The sky and the air
- **The map:** `KioscoSky.py` builds a 4096 × 2048 map in direction space (3D value noise, no seam or pole streaks):
  - the night's gradient;
  - the town's warm glow, stronger toward the valley;
  - the Milky Way from the front-left horizon over the player's head, with its core, grain and the Great Rift;
  - a faint airglow;
  - perspective cirrus and altocumulus, warm underneath and silver toward the moon;
  - the moon front-right, 33° up, with maria and a halo.
- **The stars:** the map's alpha says where NM_Sky's stars show (0.35 in clear sky, up to 1 in the Milky Way, none under cloud).
  - `NM_Sky` gains optional layered stars: three octaves sized in true degrees, a steep magnitude spread, each star its own colour.
  - Selva's default path is unchanged.
- **The sky material and texture:**
  - The sky is an NM_Sky material at full map weight, barely answering the music (a safe channel × 0.05).
  - `ArtTextureImporter` takes a `_Sky` map up to 4096 with its alpha: ASTC 6×6, no mipmaps, 3.7 MB.
- **The air:**
  - `KioscoConfig` revision 2: the fog is a thin blue-grey haze (#2C303A, 0.008; it was #34374A, 0.011), and the ambient a cooler, dimmer moonlit sky over a warm ground bounce (× 0.85).
  - `SetupKiosco.MigrateConfig` moves an older asset once.
  - `SetupKiosco`'s rows now follow the code (an existing row is brought to its definition).

### Interpretations and deviations
- **"Closer to the edge":** the World moves, not the rig, because the marimba anchors to the camera. The layout stays in the kiosk's frame, and every world-space number (lights, probes, pools) moves with the World.
- **Real fixtures:**
  - Every former outline is now a lit surface, its slot weights falling off from a fixture (the rows are warm, still leaning toward the notes' colours).
  - The roof's line art, the cathedral's outlines and the confetti lights are parts 2 and 3.
- **Budgets:** the bandstand's iron is 73k triangles, more than planned (about 65k), because of the spandrels' ring gallery. The worst view is still 229k of 300k.
- **No cantera border on the deck:** a border would break the tile texture's repeat.
- **No mockup change:** the world card's copy and picture are unchanged.
- **An Editor pitfall, worked round:** `ArtMeshBaker.Bake` copies a rebuilt model into the existing mesh asset (`CopySerialized`).
  - The saved assets were right, but the open Editor kept drawing the old static meshes, and the first bake (20 s) used them.
  - Re-uploading or reimporting didn't help. Unloading the Kiosco meshes and reopening the scene did; the re-bake took 38 s.
  - Builds read the saved assets, so they're unaffected. Bake only after the meshes reload (reopen the scene, or restart the Editor).

### Results
- **Art:** `build_all.py` rebuilt the 15 Kiosco assets (the shared helper changed). KioscoBandstand:
  - Iron 73,008 triangles;
  - Lace 3,360;
  - Globes 2,624;
  - Deck 16, Brocade 32, Halos 16.

  KioscoSky: Sky 1,024. Retired: the bandstand's Lattice and Leds modules, and the sky's placeholder maps.
- **Setup:** `SetupKiosco.Run` in the open Editor (41 s).
  - The config migrated; the table gained `AR_KioscoLattice` and brought the bandstand's rows to their new values.
  - The World is at (0, 0, −1.5).
  - No errors; the lightmaps were stale until the bake.
- **Bake:** Kiosco re-baked (the final bake 13 s, after the meshes reloaded); the reflection probe's faces are clean (max 3.0).
- **EditMode:**
  - 550/550 in the open Editor: 549 on the full run, then `WorldLookTests` updated for the new fog, and the Kiosco and WorldLook tests 37/37.
  - New: `KioscoRealismTests` ×7.
  - Changed: `KioscoMotionTests`' castillo audit from the spot, and `WorldLookTests`' fog.
- **Budgets:**

  | Budget | Measured | Cap | Before |
  |---|---|---|---|
  | Kiosco worst view | 229,142 triangles (heading 0°), 74 draws | 300k, 100 draws | 177,894, 76 |
  | Whole frame | 269,116 triangles, 123 draws, 37 transparent | 400k, 150, 40 | — |
  | Plaza textures | 66.2 MB | 96 MB | — |
  | Build textures | 282.9 MB | 320 MB | — |
- **Renders (my own check of the geometry and light, from the spot):**
  - The railing reads as cast scrollwork, the valance as scalloped pressed metal, the columns as fluted iron with their uplights.
  - The fog is thinner, and the Milky Way and stars show between the trees.
- **Not checked:** nothing on the Swan or in the emulator; no APK built.

Human, on the Swan devkit (an APK on request):
- [ ] The marimba stands 1.5 m toward the cathedral: the front railing about 3 m ahead, the plaza and cathedral in view over it.
- [ ] Look at the railing, the columns and capitals, the spandrels and the valance up close: cast and pressed iron, with no glowing outlines.
- [ ] Play: the railing, the columns and the spandrels brighten warm with the music and lean toward the notes' colours; the valance with the highs.
- [ ] Look up past the eave: thousands of stars, the Milky Way overhead from the front-left, clouds and the moon front-right, with no seam or shimmer as you turn your head.
- [ ] The fog is a thin blue-grey haze (no purple); Idle still closes it in.
- [ ] The garland's flowers and the castillo's wheels still face you; comfort holds.

## Feature: Kiosco realism, part 2 of 3 — the canopy overhead (2026-11-21)
- **The request:** "Start Part 2". During part 1, looking at the paper flowers and papel picado, the human wrote: "These still look very low poly and bad quality. Can you improve the stars color papers?" and "Give them more details", then "Then wait until Part 2".
- **Where:** branch `feature/kiosco-realism-2`, stacked on `feature/kiosco-realism-1` (part 1, fd24c70, not yet merged).
- **Goal (PRD "Feature — Kiosco realism", part 2):** the roof's underside, the chandelier, the garland, the papel picado and the small lights as the real things.

### The paper
- **The garland's twelve dahlias (`kk.crepe_flower`):**
  - Five rings of broad oval petals (18, 15, 13, 10, 8): each cupped along its length, curled up at its edges and creased down its middle, with a rounded tip and a gentle wave across. Every petal has its own length, turn and cup.
  - Round a fringed centre in ochre paper (`kk.fringe_centre`: two rows of strips over a domed button).
  - They still open on their pitch class within XR-06, the tips most.
- **The garland's twine and paper:**
  - The rope is a twisted twine of two strands, a turn every 9 cm, with crepe leaves folded on their midribs every 17 cm.
  - The crepe texture: crinkles running from the heart to the tips, a ridge about every 2 mm at the heart, spreading and smoothing toward the tip as the paper was stretched; the cut edges a hair lighter.
  - The neutral paper is a warm white that the pitch class's light shines through, lit from within: the emissive is brightest at the heart and falls to a third at the tips.
- **The papel picado:**
  - 2048 × 1024 (256 px cells, twice before), each design cut as papel picado is: a row of holes along the fold, a border of triangles cut up and down, a lattice of small diamonds, a lace medallion (the SAT rhombi, PEJEL, the star or the flower), a scalloped hem with a hole in each scallop.
  - Tissue: fibres, the crease where the stack was folded to cut it, a soft crumple; lit through.
  - Each flag hangs from its fold, turned a little on the string, its lower half curling out at its own angle.

### The lights
- **Festoon bulbs (`kk.bulb`):** a soft round card turned to the player's eyes on the bandstand (NM_Glow's Round shape: AR_KioscoSparkles now Round at intensity 2), two triangles each.
- **Where:**
  - the strings tented from the dome (720 bulbs: mostly warm white, some ámbar, a soft rosa);
  - the trees' fairy lights and the palms' wraps and frond tips (warm white, soft warm and ámbar; no more rosa, turquesa or neon-green confetti);
  - the stalls' bulbs.
- **Channels:** unchanged.

### The roof and the chandelier
- **The underside:**
  - The rafters are iron I-beams swept along the roof's curve (`kk.sweep`, 15 cm on the hips, 11 on the mid-faces), with a slim LED diffuser under each bottom flange carrying the pulses into the lantern.
  - A moulded plaster rose (new module Rose, AR_KioscoPlaster) follows the slope round the lantern.
  - The lantern's glazed panes (the window band, radial) moved to the lamps (slot WINDOW, rms, warm), so the dome no longer glows red-orange over the bandstand.
  - The boards are painted tongue-and-groove (V-grooves, the grain under the paint, nails at the purlins, damp at the eave), with a stencilled border, a chain of PEJEL rhombi with hooks in muted oxblood and indigo, along the hips, beside the mid rafters and along the eave.
  - The four zones are a concealed cove's warm wash up the boards (brightest at the eave), the lantern's spill and the stencils; the zone rows are warm, softly on at rest (idle 0.22), still large areas on their safe channels.
- **The chandelier:**
  - A turned vase under a crown of eight small scrolls.
  - Each arm smoother, curling into an eye at its root, with a cast leaf at its bend; bobeches, candle sleeves with a drip, flame-shaped bulbs.
  - Two swags of crystal beads per bay with a pear drop where they meet, and cut teardrops with eight facets.

### Interpretations and deviations
- **The paper first:** the human's mid-part-1 request is part 2's heart, so the flowers carry most of the new triangles. Garland flowers 30,720 triangles (14k before), cores 2,328, rope 3,072.
- **The flowers' size:** the petals stay 0.27 m (the dahlias about 0.54 m across); the PRD's 0.74 m was the standalone's sprite.
- **No ring truss:** the purlins stay as they were; the I-beams and diffusers carry the structure.
- **Budgets:** the chandelier's budgets rose to what it uses (gilt 8.9k, crystals 5.6k, flames 0.9k, candles 1.3k).

### Results
- **Art:** `build_all.py` rebuilt the 15 Kiosco assets (the shared helper changed):
  - Garland: Flowers 30,720, Rope 3,072, Cores 2,328;
  - Papel: Flags 3,120 (390 flags), Fairy 1,440 (720 bulbs);
  - Roof: Rafters 6,720, Ribs 2,176, Rose 960, Lamps 336;
  - Chandelier: Gilt 8,908, Crystals 5,584, Candles 1,344, Flames 896;
  - Trees: Lights 2,976, Wraps 1,120.
- **Setup:** `SetupKiosco.Run` (121 s). The meshes were then unloaded and the scene reopened before baking (the part 1 trap).
- **Bake:** re-baked (23 s, then 13 s after the leaves' colour); the reflection probe's faces are clean (max 3.0).
- **EditMode:** 553/553 in the open Editor; new: `KioscoRealismTests` +3.
- **Budgets:**

  | Budget | Measured | Cap | After part 1 |
  |---|---|---|---|
  | Kiosco worst view | 249,588 triangles (heading 0°), 74 draws | 300k, 100 draws | 229,142, 74 |
  | Whole frame | 289,562 triangles, 123 draws, 37 transparent | 400k, 150, 40 | — |
  | Plaza textures | 73.1 MB | 96 MB | 66.2 MB |
  | Build textures | 289.8 MB | 320 MB | 282.9 MB |
- **Renders (my own check, from the spot):** the dahlias read as layered crepe paper with fringed centres and a glow at the heart; the papel picado's lace and curl; warm round bulbs everywhere the confetti was; the painted ceiling, iron rafters and warm lantern; the chandelier's arms, candles and crystal.
- **Not checked:** nothing on the Swan or in the emulator; no APK built.

Human, on the Swan devkit (an APK on request):
- [ ] The paper flowers up close: layers of cupped, crinkled crepe petals round a fringed centre, glowing from the heart in their notes' colours as you play, opening a little on each hit.
- [ ] The papel picado shows its lace cuts (border, lattice, medallion, scalloped hem) and curls; no flat cards.
- [ ] The small lights over the plaza, in the trees and on the palms are soft warm bulbs; no coloured confetti.
- [ ] Look up: painted boards with stencilled borders, iron rafters with light strips, a plaster rose round a warm glazed lantern; the cove's warm light swells with the music.
- [ ] The chandelier: gilt arms with scrolls and leaves, candles with flame bulbs, crystal swags and drops glowing in the strongest note's colour.

## Feature: Kiosco realism, part 3 of 3 — the plaza round the kiosk (2026-11-21)
- **The request:** "Start Part 3".
- **Where:** branch `feature/kiosco-realism-3`, stacked on `feature/kiosco-realism-2` (part 2, 52eeab6) and part 1 (fd24c70), none merged yet.
- **Goal (PRD "Feature — Kiosco realism", part 3):** the cathedral, the portales, the castillo, the trees and the plaza's last neon as the real things.

### The cathedral
- **The façade's map:**
  - weathered ochre lime render: a patchy wash, grime run down from every cornice and sill, the splash and salts at its foot, hairline cracks;
  - the argamasa's vines, leaves and rosettes in white and their frames in oxblood, standing proud in the relief; the doors, niches and windows set back;
  - no outlines: the relief's own shading draws it.
- **Its light (the four zones):**
  - three floodlight washes, each storey lit from below and brightest at its foot, on the white and on the relief's undersides: storey 1 from eight floods on the atrium (low), storey 2 from uplights on the first cornice (lowmid), the upper band and the remate from the upper cornices (mid);
  - the fourth zone is what is lit from within: the choir window's leaded glass, the óculo, the niches' candlelight and the doors' crack (presence);
  - the rows are golden (#FFBE5C, idle 0.42, peak 1.4), so the ochre still reads under them; the glass #FFC98A. All still large areas on their safe channels.
- **Its geometry:** paired Solomonic columns (`solomonic`: the shaft's axis wound round a helix, two grooves wound with it) on turned bases under bell capitals; a carved saint in each niche (`saint`) with candles at its feet; the belfry's two bronze bells on their yokes; drips and bed mouldings on the cornices; the eight floodlights on the atrium.

### The portales
- **Arcades:**
  - round arches in a 0.6 m wall, with their soffits and jambs, on pillars with imposts;
  - a 3 m walk under a beamed ceiling, a glass lantern in every bay, and the lit shops at its back: a café, a bakery, textiles, crafts, amber and jade, a restaurant, a grocer, one closed for the night;
  - fronts without an arcade have their doors set back: carved, ajar onto a lit hall, a lit glass shop door.
- **Upstairs:** windows set back in the wall with frames and mullions (lit curtains, lace, shutters, dark glass, a lamp behind half-open shutters), most on a stone balcony slab with an iron railing (new module Balconies, the PEJEL lattice, probe-lit); a string course at the floor and a moulded cornice.
- **KioscoFacades** (2048 × 1024):
  - each front's wall in its colour, its trims round the arches and windows, weathered, with the arcade's lantern light spilling out round its arches and the street lamps low on the wall;
  - shared cells: eight shops, eight windows, four doors, the walk's ceiling and floor, the lantern's glass;
  - the signs painted boards washed by a lamp (cream letters on green, oxblood, navy, brown); ÁMBAR, the jewellers', a real neon in amber.

### The castillo
- Lashed carrizo: each leg a bundle of three canes, a ring every 1.2 m, crossed braces on every face of every level.
- The five pinwheels and the crown in cane (new modules WheelCane1–5 and CrownCane, probe-lit on their pivots, turning with them), with ten paper firework tubes on each wheel's rim.
- Their fire is dark at rest (`KioscoConfig.WheelRestGlow` and `CrownRestGlow`, 0) and lights in the Surge as before; the chase up the legs is a fuse's faint glow at rest (idle 0.1).

### The plaza
- **No neon:** the curbs' neon is a 5 cm warm LED strip set in the paving 0.3 m inside the curb, the planters' a 4 cm strip along their lips; the stalls' a warm LED strip under each awning's edge. Their rows are warm white (the curbs still a large area on its safe channel).
- **The trees** are lit from uplights in their planters: the leaves' and bark's emissive maps are their own colours, and each vertex carries its share of the light (`uplit`), the trunks brightest at their feet, the canopies from below, the palms' fronds from under the crown. AR_KioscoFoliage and AR_KioscoBark are slot materials on new warm rows (AR_KioscoFoliageLit, AR_KioscoBarkLit, steady 0.8).
- **The kiosk's fiesta flowers** are crepe flowers like the garland's: three rings for the plinth's large flowers, two for the doors' and the festoon's, at the same triangles.

### Interpretations and deviations
- **Kept as they were:** the valley and its lights, the plaza's paving, the lampposts and benches, and the lightmaps' size. The triangles went to what stands in view.
- **No baked spots:** the floodlights and uplights are in the zone maps and the vertices, so they cost nothing at run time and react with the music.
- **The cathedral's colour:** a zones map's light isn't multiplied by the albedo, so warm-white washes turned the ochre cream; the rows are golden instead, and the washes carry the relief and the render's lightness.
- **One neon:** of the portales' signs only ÁMBAR stays a neon (the jewellers', in amber), as the plan's "a few real neon shop signs".

### Results
- **Art:** `build_all.py` rebuilt seven Kiosco assets: Cathedral (White 9,628, Wood 300, Rails 408), Portales (Fronts 8,310, Balconies 792), Castillo (Cane 2,236, WheelCane 520 each, CrownCane 328), Plaza, StreetLife, Trees, Body (Fiesta 18,000).
- **Setup:** `SetupKiosco.Run` (62 s, then 56 s after the golden rows), the meshes unloaded and the scene reopened before each bake.
- **Bake:** 23 s, then 20 s; the reflection probe's faces are clean (max 3.0).
- **EditMode:** 557/557 in the open Editor; new: `KioscoRealismTests` +4.
- **Budgets:**

  | Budget | Measured | Cap | After part 2 |
  |---|---|---|---|
  | Kiosco worst view | 268,686 triangles (heading 0°), 81 draws | 300k, 100 draws | 249,588, 74 |
  | Whole frame | 308,660 triangles, 130 draws, 37 transparent | 400k, 150, 40 | 289,562, 123, 37 |
  | Plaza textures | 79.6 MB | 96 MB | 73.1 MB |
  | Build textures | 296.3 MB | 320 MB | 289.8 MB |
- **Renders (my own check, from the spot):** the cathedral floodlit in gold with its columns, saints and lit glass; the portales' arches onto lit shops, balconies and windows; the castillo a dark cane tower; the trees green and warm from below.
- **Not checked:** nothing on the Swan or in the emulator; no APK built.

Human, on the Swan devkit (an APK on request):
- [ ] The cathedral reads as floodlit ochre stone, not a drawing: twisted columns, saints and candles in the niches, the choir window glowing; each storey's light swells with its part of the music.
- [ ] The portales have depth: arches onto lit shops, a lantern in each walk, balconies with iron railings, lit windows; painted signs, one amber neon.
- [ ] The castillo is a cane tower with cane wheels, dark at rest; in a Surge the wheels and crown take fire, spin and burst.
- [ ] The curbs and stalls show warm LED strips, with no red or orange neon.
- [ ] The trees are lit from below, green and warm, not black silhouettes.
- [ ] Comfort and frame rate hold looking round the whole plaza.

## Feature: Kiosco visual quality (2026-11-21)
- **The request:** after the realism feature, the human listed what still looked wrong:
  - the castillo "is not centered on the street";
  - the cathedral "looks very bad and low-quality … improve the texturing and give it more detail … place neon ornaments and lights that make it feel more alive";
  - the lamps "look very bad and out of place";
  - the trees' textures, "specifically to the bark";
  - at the corners the user "can see that there is nothing there";
  - the hanging LED lights "more color diverse, similar to the papel picado";
  - the kiosk's roof, which the user might focus on, "the quality should be very good".
  Mid-way: "Place another castillo as well on each walk, so that the scene feels more populated." And: "Please use the Blender MCP for this."
- **Where:** branch `feature/kiosco-visual-quality`, from main f92c97a.
- **How:** every kit was built and previewed in the live Blender through the Blender MCP (the bridge on 9876; a helper runs a kit's `build()` with `nm.reset_scene` clearing only the build's objects, exports to the scratchpad, long builds in a timer job), then exported into the project with `build_all.py`.

### The castillos
- The castillo stood 0.7 m off its diagonal walk's centreline, against the planter: `KioscoLayout.CastilloBase` is now (19.5, 19.5), on the walk's centre (about 1 m clear of the planters each side).
- A castillo stands on each of the other three diagonal walks (`KioscoLayout.CastilloOthers`, in the layout file as `castilloOthers`): the same tower, five pinwheels, hubs and crown in cane, one static mesh each (Tower2–4, 5,164 triangles). They stand unlit; only the front-right castillo fires in the Surge (more fire would cost draws and transparent passes past PERF-07).

### The cathedral
- The façade's map at 2048 (its albedo and relief; the ORM and zones at 1024): the argamasa, the panels' flowers and the stone sharper.
- Relief: the argamasa panels stand out from the render; the remate's scrolls and the óculo's ring in stone.
- Dressed for the fiesta:
  - festoon bulbs (Bulbs, merged into Kiosco_Sparkles, brilliance) in the papel picado's colours along the three cornices, up the outer pilasters, along the remate's outline and on every pinnacle (324 bulbs, 20 cm across);
  - neon ornaments (Neon, AR_KioscoChurchNeon, NM_Glow, mid): an ámbar star crowning the remate, a turquesa ring round the óculo, the portal's arch in rosa, brocade stars in green and violet by the choir window, the cross outlined in warm white.

### The lampposts
- Colonial cast-iron faroles: turned posts (a stepped plinth, a torus base, a slim shaft, a capital) at 8 segments, scrolled arms with a curl, and square lanterns tapering out to the top: four glazed panes on the window band (glazing bars, the light behind), corner posts, a pyramid roof with a drip and a ball finial. Iron 15,968 and glass 640 triangles (12,608 and 2,880 before).

### The trees
- **Bark:** corky plates between deep fissures running up the trunk that part and rejoin in long diamonds, fibres, cross-cracks, worn grey ridges, dark reddish fissure floors, crusts of lichen.
- **Palms:** each leaf base a weathered scar (a raised rim, a dished fibrous face, the petiole's stub, its own size and tint) in matted fibre; the Washingtonias' skirts a thatch of dead fronds.
- **Leaves:** leafy twig clusters: the laurel's glossy pointed leaves, the ash's pinnate leaves (paired leaflets), the shrubs'; each leaf with a midrib, side veins and a dome, crowded round eleven twigs.
- **Trunks** flare into five buttress roots and lean a little (Trunks 10,512 triangles).

### The corners and the town
- A taller corner house (12 m) fills each gap between two rows, its face across the gap turned to the kiosk: an arcade below, two storeys of balconied windows, a belvedere tower with arched, lit openings and a tiled dome.
- Behind every row the town goes on: blocks 10.5–15 m high set back 12–19 m, their fronts on four town cells (windows lit here and there), tiled roofs, side walls, and two church towers; none behind the cathedral.

### The festoon bulbs
- The strings over the plaza, the trees' and palms' bulbs, the stalls' and the cathedral's: painted glass in the papel picado's six colours (rosa, cempasúchil, green, turquesa, ámbar, violeta), in turn.

### The roof's underside
- 2048² (a texel about 5 mm): tongue-and-groove boards of varnished cedar at 11 cm, each its own honey to amber, the grain and knots, V-grooves, nails, damp near the eave, a satin varnish (a glossier one mirrored the night's dark probe and greyed the wood).
- Painted borders on a cream ground with gilt pinstripes (metallic) along the hips, either side of the mid rafters and a wider frieze along the eave, each with the PEJEL chain in oxblood and indigo; a stencilled brocade star medallion in each half-face.
- The cove's wash is golden now (#FFBE5C), so the cedar stays honey; the zones at 1024.

### Interpretations and deviations
- **"Each walk":** the four diagonal walks, where the castillo stood; the axes' walks stay clear (the cathedral's view, the steps).
- **The cathedral's neon** answers the human's new request on top of the realism feature's floodlights; the rest of the plaza keeps real fixtures.
- **Kept as they were:** the valley, the paving, the benches.

### Results
- **Art:** seven Kiosco kits rebuilt: Castillo (Tower2–4), Cathedral (White 10,732, Bulbs, Neon 960), StreetLife, Trees, Papel, Roof, Portales (Fronts 9,730, Roofs 1,350).
- **Setup and bake:** `SetupKiosco.Run`, the meshes unloaded and the scene reopened, then baked (three lightmaps now); the reflection probe's faces are clean (max 3.0).
- **EditMode:** 562/562 in the open Editor; new: `KioscoVisualQualityTests` (4) and `KioscoLayoutTests.Castillos_OneOnEachDiagonalWalk_Centred`.
- **Budgets:**

  | Budget | Measured | Cap | Before |
  |---|---|---|---|
  | Kiosco worst view | 283,534 triangles (heading 0°), 82 draws | 300k, 100 draws | 268,686, 81 |
  | Whole frame | 323,508 triangles, 131 draws, 38 transparent | 400k, 150, 40 | 308,660, 130, 37 |
  | Plaza textures | 93.3 MB | 96 MB | 79.6 MB |
  | Build textures | 309.8 MB | 320 MB | 296.3 MB |
- **APK:** built in the open Editor (17.4 min, 217.2 MB; no tracked settings changed) and installed on the Swan devkit with `adb install -r` (Success).
- **Not checked:** nothing seen on the headset yet; not in the emulator. The plaza's texture budget is nearly spent (2.7 MB left).

Human, on the Swan devkit (an APK on request):
- [ ] A castillo stands on the centre of each diagonal walk; in a Surge only the front-right one fires.
- [ ] The cathedral looks finely carved and alive: coloured festoon bulbs along its lines, the neon star, ring, arch, stars and cross, all swelling with the music.
- [ ] The lampposts read as colonial faroles with glazed lanterns, at home in the plaza.
- [ ] The trees' bark and leaves hold up when you look at them.
- [ ] Turning to each corner shows a house with a domed tower and the town's roofs beyond, never the edge.
- [ ] The hanging bulbs are as colourful as the papel picado.
- [ ] Looking up, the roof is warm cedar with painted, gilt borders and star medallions, sharp.

### Round 2: every castillo turning, the cathedral carved (2026-11-21)
- **The request**, after the APK on the Swan: "Only the original castillo is animated, can you animate all the remaining ones. As well, the cathedral still feels too cartoonish. Can you make the mesh more complex? And also, imrpve the textures to make it look more realistic."
- **The castillos:**
  - Tower2–4 are now each standing castillo's tower and hubs (static, 2,236 triangles), with six anchors: its five wheels' and its crown's.
  - `KioscoWorldBuilder` hangs WheelCane1–5 and CrownCane (the front-right one's meshes) on pivots at those anchors, facing the kiosk as the tower does.
  - `CastilloSurge` turns them: wheel k of each as the front-right one's wheel k, the crowns with its crown's spin. They don't fly; only the front-right one's crown rises and bursts.
  - Each one's fire is one glow in place (Fire2–4, 1,616 triangles: its wheels' rings and jets in their colours, its crown's ring), dark at rest and lit through the Surge on the middle wheel's timing (`CastilloModel.OthersGlow`); their sparks (24 a wheel) fall with the front-right one's in Sparks (3,240).
  - Each standing castillo is about 7k triangles and 8 draws.
  - XR-06: measured from the pivots (they stand out in front of the towers), the bottom wheels were 6.12° across, over the audit's 6°. The bottom wheel is now 1.3 m in radius (1.35 before), and every wheel of all four castillos is audited from its pivot.
- **The cathedral's carved stone:**
  - The stone is real geometry now, not boxes carrying the façade's painted relief (White 24,780 triangles, 10,732 before):
    - the paired Solomonic columns on pedestals and turned bases under bell capitals;
    - the three cornices carved with their dentils and returns;
    - the portal's three archivolts, jambs, imposts and keystone;
    - the niches framed with pilasters, finials, keystones and ledges, their saints;
    - the choir window's mouldings, sill and keystone;
    - the argamasa's vines and rosettes in relief;
    - the remate's coping, scrolls and the óculo's rings;
    - turned pinnacles;
    - the bell tower's cornices, pilasters, framed belfry, ribbed cupola and lantern.
  - It stands on `AR_KioscoCathedralStone`, a slot material on the cathedral's three flood rows. Each vertex carries its storey's wash, brightest at its foot, the cornices' lips catching the most, so the carving is floodlit as the façade is. Its map is KioscoStone (512², the lime wash over cantera at 2 m a repeat, weathered; its emissive the stone lit).
  - The façade's render is weathered: a cooler lime white and a deeper oxblood, trowel marks, grime settled in the relief's hollows, chips off the argamasa down to the render, soot under the three cornices.
  - The façade's boxes now only carry the pilasters and the argamasa panels (Facade 134 triangles).
- **Results:**
  - **Art:** Castillo, Cathedral, Body and Trees rebuilt in the live Blender through the Blender MCP, then exported with `build_all.py`. The castillo was exported again after the wheel's change.
  - **Setup and bake:** `SetupKiosco.Run`, the meshes unloaded and the scene reopened, then baked. The reflection probe's faces are clean (max 2.97). After the wheel's change only the setup ran again; the lighting was still current (the wheels aren't lightmapped).
  - **EditMode:** 563/563 in the open Editor. New: `KioscoVisualQualityTests.Castillos_AllAnimated_FireInTheSurge`. `Cathedral_DressedForTheFiesta_FinerTexture` now also checks the carved stone (over 20k triangles, its storeys' washes, its slot material on the three flood rows).
  - **Budgets:**

    | Budget | Measured | Cap | Round 1 |
    |---|---|---|---|
    | Kiosco worst view | 291,508 triangles (heading 0°), 88 draws | 300k, 100 draws | 283,534, 82 |
    | Whole frame | 331,482 triangles, 137 draws, 39 transparent | 400k, 150, 40 | 323,508, 131, 38 |
    | Plaza textures | 94.2 MB | 96 MB | 93.3 MB |
    | Build textures | 310.8 MB | 320 MB | 309.8 MB |
  - **APK:** built in the open Editor on request (17.4 min, 218.9 MB, 0 errors) and installed on the Swan devkit with `adb install -r` (Success). The build left its preloaded XR and input settings in the saved `ProjectSettings.asset` (its domain reload cut off the post-build step) and reset the texture subtarget to Generic: the file was restored from git and the subtarget set back to ASTC.
  - **Not checked:** nothing of round 2 seen on the headset yet (installed, not yet played); the castillos' turning only shows in Play mode or on the Swan. One transparent pass is left in the frame and 1.8 MB of the plaza's textures.

Human, on the Swan devkit (round 2, an APK on request):
- [ ] All four castillos' pinwheels and crowns turn slowly at rest; in a Surge all four take fire, and only the front-right one's crown flies and bursts.
- [ ] No turning wheel feels large or uncomfortable from the bandstand.
- [ ] The cathedral reads as carved, weathered stone, not a cartoon: deep cornices with dentils, framed niches, the portal's archivolts, the twisted columns, the bell tower's belfry and cupola, floodlit storey by storey.

### Round 3: the castillos lit, the iron joined, real trees, the buildings in relief (2026-11-21)
- **The request**, after looking at round 2 in the Editor: "The 3 castillos that were added later still don't have the lights that the original one has, so they still look dark. Can you give the same level of detail to all of other the other buildings, like the church? The others now feel a bit out of place with the cathedral having now more details." Then, during the work: "the kiosk metal bars and all of that don't look like metal at all now. Can you also improve its visual quality?"; "There's some parts of the metal bars in the kiosk that look like they're floating and not connected to the mesh. Can you remodel this so that it's joined together?"; "The same goes to the trees still, they don't feel real at all. They look very out of place now."; "Pleace make the bark texture realistic, this looks so bad." (with a screenshot of the laurels' and palms' trunks).
- **The castillos:** the front-right one's light at rest is its Chase, the LEDs up its two front legs that run on the onsets. The standing three now have theirs, in the same Chase mesh (160 triangles, no more draws). Their fire (Fire2–4) carries the front-right one's rings, spokes and jets (2,872 triangles each, 1,616 before).
- **The bandstand's iron:**
  - **What floated:** on the faces in front of the player, each bay's rosette and its four C-scrolls touched nothing (no bar through the rosette, the scrolls stopping 3–6 cm short of the rosette and the rails). The spandrels' scrolls, rings and rosette hung between the chords and the beam, their inner chord ended in the air, and the chords stopped short of the columns. The capitals' acanthus were single-sided cards splaying out like shards.
  - **Joined:**
    - A centre bar runs rail to rail through every bay's rosette.
    - An oval of four C-scrolls springs from the rosette's side corners (gilt bosses there) and arrives along the rails.
    - The scrolls by the balusters are collared to them (to the column at a face's end).
    - Small scrolls sprout from the centre bar inside the oval; behind the player the oval itself rests on the balusters, collared.
  - **The spandrels:** the chord springs from both shafts, an inner chord merges into it at the haunches, and each haunch's C- and S-scroll rises off the inner chord, its end solved so its crown touches the beam. The rings stand between the inner chord and the beam, touching both and each other; the rosette runs from chord to beam.
  - **The capitals:** the bell is cast with its acanthus in relief, two rings of leaves turning out at rounded tips; the volutes rise off the bell to the abacus.
  - **Metal:** the enamel is glossy (roughness about 0.22) and dielectric, so the bars mirror the plaza's lights along their edges, as painted iron does. It wears through at 4.5 % to bare iron (metallic, 0.3), with rust in the deeper chips; its lit wash is two-thirds what it was. The bars in front are flattened hexagons whose two front facets catch the light (square behind the player). Gilt accents sit on AR_KioscoTrim's gilt band, as the chandelier's brass: the rosettes' bosses, the bosses where the ovals meet the rosettes, the columns' collars and astragals, a bead under each abacus, the spandrels' drops.
  - **Sectors:** Iron1–8 (one face's railing, column, bracket and spandrel each; 15,660 in front, 10,060 beside, 8,812 behind), IronRing (the beam, the deck's edge, the valance's drops, 1,968) and Gilt (6,432). The old single Iron mesh (73k) counted whole in every view; the view ahead now draws about 47k of iron.
- **The trees:**
  - **The bark:** each broadleaf species has its own sheet, 1024², 1 m a repeat both ways, tiling round the trunk at true scale. Before, one band was squeezed round every trunk and branch, and the palms carried a diamond grid five round that read as a woven basket.
    - KioscoBarkAsh: corky ridges interlacing between deep fissures (warped Worley cells 17 by 4 cm), the plates' shallow fissures, cross-checks, pale grey ridge tops, cinnamon walls, dark floors, grey-green and yellow lichen, moss in the fissures.
    - KioscoBarkLaurel: smooth pale grey mottled fawn and green-grey, lenticels as short raised dashes round the trunk, folds round it, lichen crusts, a fused stem's seam.
    - The palms' bands on KioscoBark: the Canary's leaf bases 26 rows by 13 round, overlapping like shingles, each standing out at its upper edge as the cut petiole; the Washingtonia's ringed, fissured trunk; the skirt.
    - The ORM and emissive maps at 512.
  - **The trees themselves:**
    - Each trunk is a lofted surface that flares smoothly into the bed (the laurel's fluted into five buttresses, the ash's nearly round); no spike roots.
    - It forks at 42 % of the height into three limbs and a leader that curve up and out, each limb parting into the branches that carry the canopy's clusters. The canopy and its lights stay where the standalone hung them (the same draws).
    - The laurels' aerial roots run down their trunks.
  - **Modules:** TrunksAsh (5,152), TrunksLaurel (5,920), Trunks (the palms, 5,104).
- **The portales and the town:**
  - **Fronts:** in real relief:
    - a stepped archivolt and a keystone round every arch;
    - imposts at the spring, and a pilaster on a plinth up each pier;
    - architraves, hoods and keystones round the windows and doors;
    - quoins up the fronts' ends;
    - a classical cornice, its dentils carved in the wall cells' relief.
  - **Colour:** every dressing projects onto its front's cell, where the trims are painted to match.
  - **Belvederes and towers:** the belvederes and the town's two church towers gain corner pilasters, a moulded cornice, a balustrade and turned finials. The towers' shafts get corner pilasters and a cornice, and the town's blocks a cornice.
  - **Sectors:** the fronts are in eight sectors round the plaza (Fronts1–8, 31.3k in all, 9.7k before).
- **Texture memory:** the cathedral's normal map is back at 1024 (its carved stone carries the relief), which paid for the two barks.
- **Results:**
  - **Art:** Castillo, Bandstand, Trees, Portales and Cathedral rebuilt. The iron and the barks were previewed in the live Blender through the Blender MCP, the iron flat-on in Workbench and the barks lit by their own normals. The old KioscoBandstand_Iron and KioscoPortales_Fronts outputs were removed (their sectors replace them). Two exports first failed while the Editor was compiling ("Invalid argument"); they passed on a re-run.
  - **Setup and bake:** `SetupKiosco.Run` (179 s), the meshes unloaded and the scene reopened, then baked (223 s). The reflection probe's faces are clean (max 3.03).
  - **EditMode:** 567/567 in the open Editor. New in `KioscoVisualQualityTests`: Castillos_AllLit_AsTheFrontRightOne, Bandstand_Iron_InSectors_WithGilt, Trees_TheirOwnBark_BranchesIntoTheCanopy, Portales_DressedInRelief_InSectors. The realism tests read the iron and the fronts across their sectors.
  - **Budgets:**

    | Budget | Measured | Cap | Round 2 |
    |---|---|---|---|
    | Kiosco worst view | 285,048 triangles (heading 0°), 97 draws | 300k, 100 draws | 291,508, 88 |
    | Whole frame | 325,022 triangles, 146 draws, 39 transparent | 400k, 150, 40 | 331,482, 137, 39 |
    | Plaza textures | 93.6 MB | 96 MB | 94.2 MB |
    | Build textures | 310.1 MB | 320 MB | 310.8 MB |
  - **APK:** built in the open Editor on request (21.0 min, 221.2 MB, 0 errors) and installed on the Swan devkit with `adb install -r` (Success). As before, the build reset the texture subtarget to Generic (set back to ASTC) and left its preloaded assets in the saved `ProjectSettings.asset` (restored from git).
  - **Not checked:** nothing of round 3 seen on the headset yet (installed, not yet played).
- **Follow-up, the castillos' light** (the human, on the Swan: "The wheels in the castillos are still not lit like the original one..."): the front-right castillo stands in a baked rosa point light (`KioscoConfig.PointLights` "Castillo", #FF2E88, 1.91, 14 m, 3 m in front of its tower) that colours its cane tower and wheels at rest; the standing three had none, so they stood dark. Each now has its own (Castillo2–4, the same colour, intensity and range, mirrored to its walk; the front-right one's moved 0.6 m onto its centred tower's diagonal, its pool with it). `KioscoConfig` revision 3: `SetupKiosco.MigrateConfig` takes the new lights and pools into the asset once. The onset pool (the castillo's pink flash on each note) stays on the front-right one: the shader takes four pools at most and all four are used; the standing castillos flash with their LEDs. Setup, then baked (37 s), probe clean (max 3.03); the scene's light test now expects fourteen baked lights, and `Castillos_AllLit_AsTheFrontRightOne` checks each castillo's light. Rendered in the Editor at rest: the front-left castillo's tower and wheels lit rosa as the front-right one's. APK built in the open Editor on request (0 errors, 221.2 MB) and installed on the Swan devkit (`adb install -r`, Success); the subtarget set back to ASTC and `ProjectSettings.asset` restored from git, as after every in-Editor build. Not yet played on the headset. The draws are close to their caps (3 left in the worst view, 4 in the frame), and one transparent pass is left.

Human, on the Swan devkit (round 3, an APK on request):
- [ ] All four castillos' LEDs chase up their legs as you play; none stands dark. In a Surge the standing three's fire is as full as the front-right one's.
- [ ] The railing, columns and spandrels read as painted cast iron: glossy, worn at the edges, gilt bosses and collars catching the light.
- [ ] No piece of the iron floats: the rosettes, scrolls, rings and capitals all touch what they hang from.
- [ ] The trees look real: smooth grey laurels and fissured ash on flared trunks forking into the canopy, palms with shingled leaf bases.
- [ ] The portales and the town's towers carry relief to match the cathedral's.

## Feature: Languages — English, Spanish and Simplified Chinese (2026-11-23)
- **The request:** "Can you add support for the following languages for Neon Marimba? Chinese, English, Spanish". The human's choices: download Noto Sans SC (OFL) in both weights for Chinese; language chips on the safety notice and in the Options rail; the worlds' and songs' names kept as they are in every language. PRD: UI-18 (new), UI-02, UI-06, UI-11, GM-28, 5.6, §1, §6, "Feature — Languages", R29, Q10.
- **How it works:**
  - **The table:** `Config/Localization/Strings.txt` (tab-separated: context, en, es, zh, note; 318 rows). A row's id is its English text; a context separates two uses of one English text ("Soft" mallets / a soft strike, "Medium" mallets / a song's level, the key names). Unity doesn't import `.tsv` as a TextAsset, hence `.txt`.
  - **The language:** `SettingsData.Language` is System by default and follows the headset (any Chinese → Simplified, Spanish → Spanish, anything else → English) until the player taps a chip. `LocalizationService` (registered by GameBootstrap from `LocalizationConfig`) resolves it and raises `Changed`; the choice is saved with the other settings (an old save reads System).
  - **Setup-built panels:** `SetupPhase8.BuildPrefab` builds each panel three times (Spanish, Chinese, then English, which the prefab keeps), so whatever setup measures (a chip as wide as its word, the pause Controls' chips, the songs' level chips, the looper's key hints) is measured in each language. `LocalizedPanelBaker` stores in the root's `LocalizedPanel`: each static text's row, every text's UI-11 role (Chinese swaps in Noto Sans SC Bold for titles and Medium for body and mono), the fitting texts, and the rects that differ by language. `UiFactory.Text` looks every string up in the table and records its row; a static worded text that isn't a row is logged (none now).
  - **Runtime texts:** fields a view writes carry `[RuntimeText]` (setup leaves their text alone; they still take the language's face); the strings they show carry `[Localized]` and are read through the table: notices, the tour and lesson texts (WarmupService, LessonService, LessonStandView), the looper's states (`LooperFormat`, built once per language), the pause eyebrow, the Practice preview (`ScaleTexts`). Each listens to `Changed` and redraws on the next frame; nothing runs per frame and nothing allocates when a notice or a status shows.
  - **Fitting:** in Spanish and Chinese a worded text shrinks to fit its box (TMP auto-size, down to 0.8 of its size); English shows every text as built. The lesson stand's status line also shrinks in English (down to 0.65): three tour lines ("Play the basics… About three minutes.", the end line, the BEAT step) were up to 806 units wide in a 552 box and ran off the 600-unit stand. The scale chips' title boxes now reach the chip's edge (or the DEFAULT tag), and the looper's key words are as wide as their word, so Spanish needn't shrink there; English renders the same.
  - **Chinese faces:** `UiFontBuilder.EnsureChinese` bakes NotoSansSC-Bold and -Medium (from notofonts/noto-cjk, OFL, 8.5 and 8.3 MB, committed with their license) into static SDF assets: the Latin set plus the table's 710 characters, 2048 × 1024 each at 40-px sampling, with Chakra Petch's ascent, descent and line height so a Chinese line fills the same boxes. It rebuilds a face in place (same GUID) when the table needs a character it lacks. The static assets don't carry the source fonts into the APK.
  - **Solfège:** Spanish names keys Do … Si (the key chips, the preview title "DO PENTATÓNICA MAYOR"); in Spanish and Chinese B's solfège label reads "Si" on the bars, the preview and the lesson chips and cue (the label atlas's cell 24, re-baked); English keeps "Ti".
  - **The picker:** English · Español · 中文 (中文 always in its Chinese face) at the right end of the safety notice's title row (76 × 52 cards) and under the Options tabs (67 × 52, a LANGUAGE label above), through `LanguagePickerView`.
  - **Not translated:** world, song and RESONADOR names, the world signage, REC, BPM, controller buttons. Chinese bylines carry the songs' Chinese titles (《燕子》, 《越过波浪》, 《墨西哥草帽舞》, 《蟑螂》).
- **Results:**
  - **Setup:** `SetupLanguages.RebuildUi` (Phase 8, Phase 11, Songs, Tour, MenuRay, Languages) in the open Editor in 33 s; no untranslated static text; Bootstrap gained one wiring line (`GameBootstrap._localization`).
  - **EditMode:** 637/638 in the open Editor, then 638/638 with the Kiosco stamp fixed (below). New: `StringTableTests` (10) and `LocalizationContentTests` (61), among them every worded text of the 14 panels a row or its view's, every static text and every runtime string fitting its box in every language (Spanish's tightest: 0.88; the stand's welcome line 0.68 in English and Spanish), Chinese using no more faces than English (PERF-02's UI draws), and a panel returning to English exactly. `UiPrefabTests` allow the 中文 chip's face; `UiLogicTests` read the preview titles from `ScaleTexts`.
  - **The one failure was older than this feature, and is fixed:** `KioscoWorldTests.Lightmaps_BakedFromTheCurrentWorld`. PR #36 committed `KioscoPortales_Fronts6.fbx.meta` with only its GUID (the only stub among the 298 committed `.fbx.meta` files); Unity fills in the importer settings on import, which changes the mesh's import hash, so the Kiosco stamp read stale on any checkout where Unity did. Only that `.meta` differed among the lighting inputs and the geometry is the same, so the full `.meta` is kept and `KioscoLightingStamp.asset` restamped (`WorldLighting.InputsHash`, formula 2) without a rebake. The Kiosco tests: 49/49, the stamp current whether the plaza opens alone or beside Bootstrap.
  - **Renders:** the safety notice, Options, the pause menu, the lesson stand and Songs rendered in the Editor in all three languages; Chinese sits in the Chakra-built boxes with room to spare.
  - **Mockups:** the language chips added to "Safety notice" and to the Options rail on "Options" and its four sub-pages (backup "(backup before languages)"). The product PRD and the external PRD copy updated.
  - **APK:** built on request in the open Editor (33.7 min with 0.6 GB of RAM free, 233 MB, 0 errors; `Builds/NeonMarimba_Languages.apk`) and installed on the Swan devkit with `adb install -r` (Success). As after every in-Editor build, the texture subtarget was set back to ASTC and `ProjectSettings.asset` restored from git. The human's verdict on the Swan: "Nice, this is awesome"; PR #37 merged on their word.
  - **Not checked:** the translations are Claude's (R29): a native reading of Strings.txt, the safety warning above all, should come before store submission.

Human, on the Swan devkit:
- [ ] With the headset's system language set to 中文 (or Español), a first launch shows the safety notice in that language; in any other language, in English.
- [ ] Tapping a chip on the safety notice or in Options switches the open panel at once; the choice survives a restart.
- [ ] Chinese reads crisp at arm's length on every panel; no text runs past its panel or button in Spanish or Chinese.
- [ ] Spanish: key chips Do … Si; Options › Practice › Solfège shows "Si" on the B bars (Chinese too).
- [ ] The tour, a lesson, the notices and the looper's states follow the chosen language.
- [ ] A native speaker reads Strings.txt's Spanish and Chinese (the seizure warning first).

## Feature: Independent voices (2026-11-23)
- **The request:** "There is a slight bug that happens when the user plays many notes too quickly, causing some slight but noticeable audio problems … implement the possibility of having each sound be played independently and not have the system be clogged … The game should feel like the user is playing a real marimba, meaning they can play multiple notes at once." PRD: GM-09c (new), AUD-06 (the voice counts), AUD-08 (new), TECH-09, §2, "Feature — Independent voices", R30. Branch `feature/independent-voices` from main 7c1f0e4.
- **The cause:** a note never got a voice of its own once the pool was busy. `VoicePool.Play` restarted the voice the allocator stole with `Stop()` then `Play()` on the same AudioSource, so a note still ringing was cut dead, which clicks. It happened on the third strike of a bar while two of its voices still rang (`MaxVoicesPerNote` 2), which is every strike of a fast tremolo from the third on, and on any note once all 32 voices were busy (low notes ring 3 s, so fast runs and loops fill the pool). Nothing protected the output either: a hard note peaks near −8 dBFS at the default volumes (−1 dBFS samples, GM-09b's −3 dB ceiling, Master 8) and −4 dBFS at Master 10, so two or three loud notes peaking together pass full scale and clip.
- **How it works now:**
  - **More voices than sound at once:** `AudioConfig.VoiceCount` 64 AudioSources, `Polyphony` 48 sounding; the other 16 are spares for the voices fading out.
  - **A voice is taken back, not cut** (`VoiceAllocator`, GM-09c): the bar struck past its limit fades its oldest started voice (a re-struck bar, as on a real marimba); at 48 sounding, the started voice with the lowest estimated level fades; the new note always starts on a free voice. Only when all 16 spares are still fading is the quietest fading voice cut, and only with more scheduled notes than voices the quietest of all. Scheduled loop and song notes count toward both limits but are never taken back.
  - **The fade:** `VoicePool` ramps a taken-back voice over `StealFadeSeconds` 0.05 (per-frame writes, like the dead stroke's 0.06); for a loop or song note scheduled ahead it holds until that note's DSP time, so the old ring and the new note cross. A fading voice whose clip already ended frees at once.
  - **Unity's own limit:** AUD-06's Real Voices 48 → 96 and Virtual Voices 64 → 128 (`SetupPhase0.RealVoices`, `VirtualVoices`), above every source that can sound (64 voices, 2 beds, 10 drums, 2 clicks, the UI's one-shots). At 48, the 64-voice pool alone would have let Unity virtualize, and so cut, the quietest voices.
  - **The mix limiter** (AUD-08): `MixLimiterFilter` on the XR camera's AudioListener runs `MixLimiter` (plain C#) in OnAudioFilterRead over the whole mix. Zero latency, linked across channels: its envelope follows each frame's loudest sample instantly and releases with a 0.1 s time constant; above −1 dBFS every channel is scaled to the ceiling, below it the mix passes bit for bit. `LimiterEnabled` turns it off.
  - **Setup:** `SetupVoices` (Run All, after `SetupLanguages`): `VoiceCount` still at 32 takes 64, the new AudioConfig fields are written, the AudioManager's voices applied, and the filter added to Bootstrap's listener and wired.
- **Results:**
  - **Setup:** `SetupVoices` in the open Editor: AudioConfig written (`VoiceCount` 32 → 64, the five new fields), `ProjectSettings/AudioManager.asset` Real/Virtual Voices 96/128 (Unity 6.3 also wrote three fields it now serializes: `m_AudioFoundation` 0, `m_OutputChannelLayout` 2, `m_OutputSamplingRate` 48000), and Bootstrap gained one component (the filter on the XR camera, a prefab-instance added component). The running Editor reports 96 real and 128 virtual voices, DSP buffer 256 at 48 kHz.
  - **EditMode:** the voice and audio tests 42/42, then the whole suite 650/650 (638 before; 12 new) in the open Editor. New: `VoiceAllocatorTests` (8, among them 30 s of tremolos and runs at 20 strikes a second under a 12-notes-a-second loop that never cut a voice), `MixLimiterTests` (5), `VoiceSetupTests` (3), `AllocationTests.MixLimiter_Process`.
  - **Mockups:** unchanged (no UI changes). The product PRD (the instrument's sound, a risk, the changelog) and the external PRD copy updated.
  - **APK:** built on request in the open Editor (`Builds/NeonMarimba_IndependentVoices.apk`, 223 MB, 0 errors, 39.8 min) and installed on the Swan devkit with `adb install -r` (Success). The first attempt failed after 26 min: IL2CPP's build backend crashed (exit 0xC0000005, "Backend did not emit BuildFinishedMessage") with the machine's commit charge at 58 of 63.7 GB and 0.1 GB of RAM free (the Editor alone held 10.9 GB after three days open); no Smart App Control block. The incremental retry passed. Afterwards the texture subtarget was ASTC, and the Input System's build-time preloaded asset was cleared and `ProjectSettings.asset` restored from git. The human's verdict after playing it on the Swan: "Sounds good".
- **Not checked by Claude:** how it sounds; the cause is read from the code, the fixes are checked by tests, and the listening was the human's on the Swan. R30: 48 voices sounding (32 before) and the limiter cost the Swan's audio thread more; if a crackle remains under heavy playing, lower `Polyphony` before touching the 256-sample DSP buffer.

Human, on the Swan devkit:
- [ ] A fast tremolo on one bar with both mallets rings smoothly, no tick on each strike; then on two bars at once.
- [ ] Fast runs over the whole marimba, then a held low chord: every note rings out, none drops or clicks, low notes keep ringing under the run.
- [ ] With a fast loop playing and Master and Instrument at 10, playing hard over it: no crackle or distortion.
- [ ] Normal playing sounds as before: a single note's level and tail, the dead stroke, the drum loops, the ambience.

## Feature: Grip slides and the stick's direction (2026-11-24)
- **The request:** "When the user uses the left control stick to the left or to the right, the marimba moves to the opposite direction. Can you make it so that, when the user moves the stick to the left, the marimba moves to that direction instead?" and "When the user drags the mallet to the sides and it plays various notes (like a keyboard) still feels unpolished … they need to hold the Grip button. If the user is not holding the Grip button, then the mallet should hit the note and not allow for dragging. This should also make the force of the hit only appliable when the user hits the first note … If the user hits the first note with force, then volume goes up. As they drag, the volume of the next note should decrease slowly and so on." PRD: GM-03, GM-05b, GM-33's step 5, UI-05, §2.1, §3, R28, "Feature — Grip slides and the stick's direction". Branch `feature/grip-slides` from main a074a9f.
- **The stick:** `PlayInputRouter` called `InstrumentAnchor.Slide(+1)` for a flick right. `Slide(+1)` brings the high notes to the player by moving the Instrument to the left (its local x is −SlideOffset), so the marimba moved against the stick. Now `StickFlick.SlideSign` maps Left → +1 and Right → −1: the marimba moves the way it's flicked. The tour's step 5 follows: "Flick the left stick ← to bring the high notes to you, then → back.", its chips "←  High notes" and "→  Back" (Spanish and Chinese too).
- **The grip:** `InstrumentController` samples Play/GripLeft and GripRight (already in NeonInput) into `StrikeDetector.SetGrip` every frame before `Step`. `TrySlide` returns at once without the grip, so a mallet whose grip isn't held only strikes.
- **The fading force:** the detector keeps each mallet's slide velocity. A strike with the grip held sets it to the strike's own velocity (GM-06); each slide note sounds `NextDragVelocity01` = max(previous × `DragDecay` 0.9, min(previous, `DragMinVelocity01` 0.2)) and becomes the new previous. About 1 dB softer a bar (0.9 in velocity under GM-09's −24 dB × (1 − v^0.6) curve), down to 0.2 (≈ −15 dB) on a long slide, never louder than the note before. A slide with no strike first (gripped with the head already at bar level) starts at `DragVelocity01` by its speed, as before, and fades the same way. A strike without the grip clears it (its force is its own note's), as do letting go of the grip, leaving bar level and `ResetMallet`. Above about v 0.8 GM-09b's −3 dB ceiling flattens the first notes of a very hard hit's slide: they all play at the ceiling until the velocity falls under it.
- **The dev Surge:** in development builds holding both grips for a second forced a Surge, which a two-mallet drag would now trigger. `DebugInputRouter` now also needs both triggers (Play/TriggerLeft, TriggerRight, which SetupPhase8 added for the height setup).
- **Controls:** a row "Drag across the bars — Hold grip" after Play in Pause › Controls (`SetupPhase8.ControlRows`; Spanish "Arrastrar la baqueta" / "Mantén el grip", Chinese "拖动琴槌" / "按住握持键"). Eleven rows with the worlds' row; the last ends at y 675 of the 704-unit panel.
- **Setup:** `SetupGripSlides` (Run All, after `SetupVoices`) wires the two grips on the InstrumentController and the two triggers on the DebugInputRouter in Bootstrap, saving only when one changed, and writes `DragDecay` into StrikeConfig. Languages - Rebuild Localized UI rebuilt the panels with the new text; the Chinese faces gained the new characters (握, 持, 键, 拖 …), so the Noto SC SDF assets and the materials they hand the panels changed.
- **Results:**
  - **Setup:** in the open Editor: Languages - Rebuild Localized UI, then `SetupGripSlides` (Bootstrap: 4 references; StrikeConfig: `DragDecay: 0.9`). The rebuild also regenerated `ScenarioSelectPanel.prefab` with new file IDs and nothing else (checked with the IDs normalized), so it was reverted. NeonInput.inputactions is unchanged: Input System 1.20 imports two references per action (the earlier one DebugInputRouter's grips use, and the one the setup picks), both valid.
  - **EditMode:** the whole suite 662/662 in the open Editor (650 before; 12 new): `StickFlickTests.SlideSign_…`, `StrikeDetectorTests.LateralMoveBelowPlane_IntoNeighbor_WithoutTheGrip_Silent` (and `…_WithTheGrip_Slides`, renamed), nine new `SlideTests` (no slide without the grip; the strike’s force its own without it; the force carries and fades; a harder strike a louder slide; C3 → C6 fades to the floor; a soft strike stays soft; gripped after the strike, a fresh slide; letting go ends it; lifted off and struck again, a new force), `VelocityTests.NextDrag_…`; the existing `SlideTests` run with the grip held and the allocation test toggles it.
  - **Mockups:** the pause page and its copy (two pages) gain the Controls row; rendered with headless Edge, the panel holds all eleven rows. The tour's slide step isn't in the mockups. The product PRD (playing, moving the marimba, Controls, the features table, a risk, the changelog) and the external PRD copy updated.
  - **APK:** not built (not asked).
- **Not checked by Claude:** how slides feel and sound on the Swan; whether 0.9 a bar fades "slowly" enough (tune `StrikeConfig.DragDecay`: higher fades slower), and whether players press the grip before the mallet lands (the strike's force carries only if it's down then; a grip pressed just after starts a fresh, speed-based slide).

Human, on the Swan devkit:
- [ ] Flick the left stick ←: the marimba moves left and the high notes come to you; → moves it right. The tour's slide step reads ← for the high notes and ticks both ways.
- [ ] Without the grip: strikes sound as before; a mallet held on the bars and moved along them plays nothing more.
- [ ] Holding a mallet's grip, strike hard and slide along the bars: the first note is loud, each next bar a little softer, settling soft but audible on a long slide. Strike gently and slide: it stays gentle. Each grip works for its own mallet; letting go mid-slide stops it.
- [ ] Pause › Controls shows "Drag across the bars — Hold grip" in English, Spanish and Chinese, all rows inside the panel.

### Swan test 1 (2026-11-24)
- **The report:** "The Grip button being held is not detected on many occassions, making a strong hit on the marimba only play once even if the user is holding the button while this is happening."
- **Causes (read from the code; not seen on the headset):**
  - The grip came only from Play/GripLeft and GripRight, bound to `gripPressed`, which PICO sets in its native code (no threshold in the SDK's C#). A grip held lightly may never report pressed.
  - A hard hit's follow-through carries the tracked hand well past `DragDepth` (10 cm under the hit plane) while the visual clamp still draws the mallet on the bar. Past 10 cm the detector dropped both the bar the slide came from and the strike's force, so dragging on at that depth was silent. Coming back up, the first bar was entered from below and skipped, and the rest played at the unstruck, speed-based level.
  - A bar reached during the follow-through (steeper than `DragMaxSlope` and faster than `DragSteepSpeed`), or within `MinRestrikeInterval` of the strike, was marked as passed and never sounded.
- **Fixes:**
  - `StrikeDetector.SampleGrip(mallet, button, value)`: held while the button reports pressed or once the grip's analog travel reaches `GripHoldValue` 0.3, until it eases under `GripReleaseValue` 0.15. The new Value actions Play/GripLeftValue and GripRightValue read `<XRController>{LeftHand}/grip` and `{RightHand}/grip` (`PXR_Controller.grip`, an AxisControl).
  - Once a slide has begun (a strike with the grip held, or its first note), the head counts as on the bars down to `SlideHoldDepth` 0.30 m. A slide still begins only within `DragDepth`, and lifting the head over the bars, going past 0.30 m or letting go of the grip ends it.
  - A bar reached in a follow-through or too soon after a note is deferred, not skipped: it sounds once the head moves along it.
  - `SetupGripSlides` adds the two actions to NeonInput (ids kept; 42 lines added, nothing else changed), wires them on the InstrumentController and writes the three new StrikeConfig fields.
- **Results:** EditMode 667/667 in the open Editor (662 before). Five new `SlideTests`: grip hysteresis; a hard hit following through 18 cm under the bars, the slide goes on with the strike's force; 18 cm under with no slide begun, silent; past `SlideHoldDepth` the slide ends; a steep follow-through onto the neighbour, then along it, the neighbour sounds.
- **Not checked by Claude:** the Swan's grip travel values (if a light hold still isn't seen, lower `GripHoldValue`), and how a 30 cm hold feels. The visual clamp still holds the drawn mallet at its 40° limit, so a slide pushed far under the bars can sound while the mallet is drawn through them (PR #35 reworks the clamp).

Human, on the Swan devkit:
- [ ] Holding a grip lightly (not squeezed all the way), strike and slide: the slide plays.
- [ ] Holding a grip, strike hard and let the hand follow through, then drag along the bars: each bar plays, the first loud, then softer.
- [ ] Without the grip, a hard strike plays only its note.

### Swan test 2 (2026-11-24)
- **The report:** "the mallet now moves to the right or left when the end hits a key in the marimba and makes a weird visual glitch that makes the user feel a bit dizzy … The mallet should not move that crazy towards the left or the right. It should feel more natural and realistic." The human chose a fix on top of this branch's logic over bringing in the open steady-mallets branch (PR #35).
- **The headset:** `adb shell screencap`, `screenrecord` and `pico-cli capture` all fail on the Swan with the game in front and the display awake ("Capturing failed"; a 0-byte recording). Its own recorder saves to `/sdcard/DCIM/ScreenRecording`, which adb can pull. Nothing was recorded this round.
- **Causes (read from the code):**
  - The visual clamp turned the drawn mallet about the controller's own right (`MalletRig.PitchAxisWorld`). A rolled wrist tilts that axis, so lifting the head onto the bar also moved it sideways, by about lift × tan(roll): a 6 cm push at 40° of roll threw it about 5 cm. Hard hits and grip slides push the hand deeper, so the throw grew.
  - Of the two turns that put the head on the plane, `SolvePitch` took the smaller each frame. As the shaft passes upright the two are nearly equal and opposite, so the mallet flipped from leaning one way to the other.
- **Fixes:**
  - `MalletVisualSolver.LevelAxis(sideways, shaft)`: the controller's right with its tilt taken out (past about 84° of roll, the level axis across the shaft). About a level axis the head only rises and moves along its heading.
  - `SolvePitch(pivot, head, axis, previousDegrees)` takes the turn nearer this mallet's last one (0 when unclamped: the smaller, as before).
  - `MalletRig.SetVisualTurn(degrees, worldAxis)` turns the drawn mallet about that axis through the grip (as a local rotation, so it stays with the controller), and `ClearVisualTurn`. `InstrumentController` keeps each mallet's last turn and straightens the mallets when the game pauses or strikes are off.
- **Results:** EditMode 670/670 in the open Editor (667 before). Three new `MalletVisualSolverTests`: a 40° roll lifts the head onto the plane without a millimetre to the side (about the rolled right it swung over 1 cm); a right pointing up falls back to the axis across the shaft; a shaft rocking past upright keeps turning to the same side (no memory: it flips).
- **Not checked by Claude:** how it looks on the Swan. The head still moves a little along its own heading as it lifts (2–5 cm toward the bar's far end on a deep push), along the bar it struck. Pushes deeper than the 40° limit still draw the head under the bar.

Human, on the Swan devkit:
- [ ] With the wrist rolled either way, strike gently and hard: the mallet lifts straight onto the bar, never jumping left or right, never flipping sides.
- [ ] Grip slides still drag across the bars as before.

### Swan test 3 (2026-11-25)
- **The report:** "The mallet goes below the height of the higher row of keys in the marimba, causing a similar issue than before with the empty space between each key. This causes the mallet to render lower that what is supposed to be on there."
- **Causes (read from the code; not seen on the headset):**
  - The raised row has a 6–7 cm space between its groups (E–F, B–C). Past the naturals' far ends nothing lies under it, so the visual clamp found no surface and the drawn head sank with the hand, as it did in the narrow gaps before GM-05b's rework. Those gaps were bridged; these spaces weren't (2 × the head's radius is 3.2 cm).
  - The clamp finds the surface under the tracked head, then lifts the head along its arc, which carries it a few cm along its heading: from a natural's far end onto the accidental behind it (12 cm in at 30°: about 4 cm). The head was then drawn at the natural's height, inside the accidental.
- **Fixes (visual only; strikes and slides unchanged):**
  - `MalletVisualSolver.SolvePitch` solves again onto a higher bar's top when the lift carries the drawn head over it.
  - `InUpperRowSpace`: in the raised row's spaces up to `StrikeConfig.UpperRowSpaceBridge` 0.08 m wide, with no natural beneath, the head is held at the accidentals' height. Over a natural's far end it rests on the natural, lower, as before. A stroke into a space still sounds nothing.
  - `SetupGripSlides` writes the new field.
- **Results:** EditMode 672/673 in the open Editor, which the human had just reopened (a batch run was refused while it was opening). The one failure is a timeout, not a failed check: `PerformanceBudgetTests.TextureFormats_AstcOnAndroid` ran past its 180 s limit (211 s, then 283 s alone), with 0.6 GB of RAM free. It checks the build's texture import formats, which this change doesn't touch (no texture or .meta in the diff; subtarget ASTC), and it passed in the run before (670/670). Re-run it alone once the Editor has warmed up. Three new `MalletVisualSolverTests`: the head held at the accidentals' height in the E–F space past the naturals; over E4's far end under that space it rests on E4; a turn carrying the head from C4 onto C#4 puts it on C#4's top.
- **Not checked by Claude:** how it looks on the Swan. Where the space meets a natural's far end, the head steps up 2.2 cm onto the space's height, as it does onto an accidental.

Human, on the Swan devkit:
- [ ] Slide or rest a mallet along the raised row across the gaps between its groups: the head stays at the raised bars' height.
- [ ] Strike near a lower bar's far end and push in: the head is never drawn inside the raised bar behind it.

## Feature: Kiosco garland ring (2026-11-25)
- **The request:** "On the Kiosko de Jovel, can you make sure all the flowers in the kiosk are around the player, not just the front view of them? In this case, if the user turns around and faces the back, there won't be any flowers. These flowers should behave exactly like the ones that are already in. IF possible, just duplicate them on the scene. Just make sure they form a closed circle around the player." Then: "can you also make sure the app version is 1.1.6". PRD: GM-35, 5.2, "Feature — Kiosco garland ring". Branch `feature/kiosco-garland-ring` from main 26ffe1e.
- **Why not copies in the scene:** the garland is one Blender mesh over the kiosk's three front faces (azimuth −62° to +62°, four dahlias a face, a twine sagging column to column). The octagon has eight faces, so copies of the whole three-face garland turned round the axis can't close the ring without two of them overlapping a face (flowers inside flowers), and the garland is lightmapped, so scene copies would sit outside the bake. The repeats are duplicates made where the art is made instead: the kit builds them from the front's own flowers.
- **The ring:** `KioscoLayout.GarlandRepeats` = the front garland turned 135° with its first 8 flowers (C to G over the right side, after the front's B) and turned 225° with all 12 (C to B behind and over the left side, its B beside the front's C). 32 flowers, four to every face, every gap 11.0–11.3°. The chromatic run breaks once, G to C at the back-right column (157.5°), behind the player. The front's twelve stay exactly where they hung (`Flower(pc)` = `RingFlower(pc)`).
- **The art:** `KioscoGarland.py` builds `Flowers2` … `Flowers6` (each face's four dahlias; each flower uses its pitch class's seed, so it's that front flower's twin, petal for petal) and `Paper2` … `Paper6` (that face's twine and crepe leaves, and the dahlias' fringed centres), 10,240 + 1,800 triangles a face. The front's `Flowers`, `Rope` and `Cores` re-exported byte-identical but for the FBX timestamp (kept as they were). The layout file gains `ringFlowers`.
- **Behaviour:** the ten modules are static, lightmapped placements in the Garland group on the front's materials (AR_KioscoGarland, AR_KioscoPaper). `WriteFlowerChannels` now runs over every Flowers module and the whole ring (`NearestRingFlower`), so each petal carries its flower's pitch class (lit in that colour, dimmed outside the highlighted scale) and opens toward the middle on that pitch class's strikes, exactly as the front's. Each face is its own pair of meshes so only the faces in view are drawn.
- **Version:** `SetupPhase0.AppVersion` 1.1.6 (PlayerSettings.bundleVersion; the Android version code stays 1).
- **Results:**
  - **Art:** Blender 5.2 in the background, `--only KioscoGarland` (built 1, failed 0).
  - **Setup:** in the open Editor, `SetupPhase0` and `SetupKiosco` (not the whole Run All). Phase 0 alone also put its PH_Cube in Bootstrap and cut the build scenes to Bootstrap (later phases normally undo both): the build scenes were put back with `SetupPhase7.ApplyBuildScenes` and Bootstrap restored from main, so the settings diff is the version alone. A first `SetupPhase0` ran before Unity had recompiled (the Editor in the background) and wrote 1.1.3; it ran again after the recompile.
  - **Bake:** Kiosco lighting rebaked in 80 s (3 lightmaps, as before); the reflection probe's six faces checked (max 3.0, none saturated).
  - **EditMode:** 676/676 in the open Editor (3 new: `KioscoGarlandRingTests` — the ring closes with one break behind the player; each repeated face's flowers are the front's twins, lit and opened by their pitch classes, in the front's materials; the ten renderers static and baked).
  - **Budget:** Scenario_Kiosco's worst view 294,260 triangles at heading 225° (285,048 at 0° before), 97 draws (unchanged), 446,926 in all; plaza textures 93.6 MB; with the marimba and UI 334,972 triangles and 146 draws (≤ 400k, ≤ 150).
  - **Docs:** PRD (2.4, GM-35's garland row, 5.2's version, "Feature — Kiosco garland ring", the changelog), its copy in the product folder, the product PRD (the pitch, the flowers' row, the features table, the changelog) and ART_PIPELINE. The mockups name the flowers but not where they hang and show no version, so they're unchanged.
  - **APK (the human's request after the PR):** built in the open Editor in 48 min (`BuildScript.BuildAndroid` queued from RunCommand, the Editor in front; most of it the IL2CPP link with 0.9–2.7 GB of RAM free): `Builds/NeonMarimba.apk`, 236.1 MB (a copy kept as `NeonMarimba_GarlandRing.apk`). `adb install -r` on the Swan succeeded; it reports versionName 1.1.6 (versionCode 1) and the installed APK's MD5 matches. The build left no tracked file changed, the subtarget at ASTC and no preloaded assets.
- **Not checked by Claude:** how the ring looks and plays on the Swan, and the frame rate looking behind (the worst view moved behind-left, still under budget).

Human, on the Swan devkit:
- [ ] On Kiosco de Jovel, turn all the way round on the bandstand: paper dahlias hang from the eave on every side in a closed ring, each face's twine sagging from column to column.
- [ ] Play each note C to B: its front flower blooms in its colour and opens a little, and so do its twins on the sides and behind; a note outside the highlighted scale dims all of its flowers.
- [ ] The app's info shows version 1.1.6; 90 Hz holds looking in every direction.
