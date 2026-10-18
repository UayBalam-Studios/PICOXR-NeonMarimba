# Neon Marimba — Progress

PRD: docs/PRD.md (v1.0)

| Phase | Status |
|---|---|
| 0 — Project setup | in progress |
| 1 | not started |
| 2 | not started |
| 3 | not started |
| 4 | not started |
| 5 | not started |
| 6 | not started |
| 7 | not started |
| 8 | not started |
| 9 | not started |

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
- (filled in as tasks complete)

### Known issues
- (none yet)
