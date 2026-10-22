# Neon Marimba

A VR marimba for **PICO Swan** by Uay Balam Studios. The player stands on a glowing hex deck in **Selva Lacandona** — an artificial Lacandon jungle of steel ceibas, circuit-leaf plants, speaker stacks and a megastructure temple — and plays a full-size, tuned, Chiapas-style marimba with two tracked mallets. Every note drives the jungle through audio-reactive channels, and a looper lets the player layer phrases over themselves.

PICO Swan isn't on the market yet: device testing runs in the PICO Emulator's Swan image until hardware is available. Release targets are the PICO China and US stores.

## Status

Built phase by phase from [`docs/PRD.md`](docs/PRD.md) (v2.0). Progress, deviations and device checklists are in [`docs/PROGRESS.md`](docs/PROGRESS.md).

| Phases | State |
|---|---|
| 0–6: setup, XR rig, playable marimba, reactive engine, five worlds, menus, options and saving | Done in the emulator; controller and performance checks wait for Swan hardware |
| 7: Selva-only build, reactive channels, art pipeline | Next |
| 8–13: V2 interface, the marimba, Selva Lacandona, looper, performance, store | Planned |

PRD v2.0 refocused v1 on one hand-crafted world. The four other worlds built in Phases 3–5 (Synth Horizon, Bioluminescent Abyss, Crystal Cavern, Celestial Observatory) stay in the repo, out of the build, for a later update.

## Getting started

Full guide: [`docs/SETUP.md`](docs/SETUP.md). In short, on Windows:

1. Install Git, **Unity 6000.0.73f1** with Android Build Support (OpenJDK, Android SDK & NDK), Node.js and `npm install -g @picoxr/pico-cli`; Android Studio for the PICO Emulator.
2. Clone, then `git config core.autocrlf true`.
3. Open the project in Unity Hub (packages resolve from GitHub on first open).
4. `powershell -ExecutionPolicy Bypass -File scripts/create-dev-keystore.ps1` (PICO blocks unsigned builds; see [`docs/SIGNING.md`](docs/SIGNING.md)).
5. Check the machine: `powershell -ExecutionPolicy Bypass -File scripts/check-setup.ps1`.

The Editor opens on the Bootstrap scene, and Play always starts from it.

## Tech

Unity 6000.0.73f1 · URP 17.0.4 · PICO Unity SDK `com.bytedance.pico.xr` 6.1.1 · XR Interaction Toolkit 3.4.0 · Input System 1.20.0 · uGUI + TextMeshPro · Android (IL2CPP, ARM64, Vulkan). Art from Phase 7: Blender 5.2 LTS with the official Blender Lab MCP server.

## Repository layout

```
Assets/
  Art/ Audio/ Config/ Input/ Prefabs/ Scenes/ Shaders/   project content (placeholders use the PH_ prefix)
  Scripts/Runtime/      game code (plain C# logic, thin MonoBehaviours)
  Scripts/Editor/       build script, signing, idempotent setup scripts (Tools > NeonMarimba > Setup)
  Tests/EditMode/       EditMode tests
docs/                   PRD, progress log, setup, signing (archive/ holds PRD v1.1)
scripts/                create-dev-keystore.ps1, check-setup.ps1
CLAUDE.md               rules and commands for Claude Code, which builds the project phase by phase
.mcp.json, .claude/     MCP servers and the PICO agent plugin (see docs/SETUP.md)
```

## Working on it

- One PRD phase per branch (`phase-N-…` from `origin/main`), finished with a compile check, passing EditMode tests, a development APK, an updated `docs/PROGRESS.md` and the phase's human checklist, then a PR merged with a merge commit.
- Never hand-edit `.unity`, `.prefab`, `.asset` or `.meta` files: change the setup scripts and rerun them (they're idempotent).
- The design sources (product PRD, VR UI mockups, the Selva Lacandona reference demo) live outside the repo; ask the project owner for them. Every PRD change is mirrored there.

## Repository

Private repository of Uay Balam Studios.
