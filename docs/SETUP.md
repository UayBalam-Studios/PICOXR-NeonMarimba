# Setting up Neon Marimba

This guide is for a developer picking the project up on a new machine. It covers what to install, the first build, testing in the PICO Emulator, the AI-assisted workflow the project was built with, and the known pitfalls.

Check a machine at any time (read-only):

```powershell
powershell -ExecutionPolicy Bypass -File scripts/check-setup.ps1
```

## 1. What you need

| Tool | Version | Why | How |
|---|---|---|---|
| Windows | 10 or 11, x64, virtualization on | The tools and scripts are Windows-only; the PICO Emulator needs Windows virtualization | BIOS virtualization + Windows Hypervisor Platform |
| RAM / disk | 16 GB+ RAM, ~40 GB free | Unity, IL2CPP builds and the emulator run together | — |
| Git for Windows | Any recent | Unity resolves the PICO SDK and other packages from GitHub | `git config core.autocrlf true` (the repo was made with it) |
| Unity Hub + Unity | **6000.3.25f1** exactly | The project's editor | Unity Hub → Installs → 6000.3.25f1 with **Android Build Support**, **OpenJDK** and **Android SDK & NDK Tools** |
| Node.js | LTS (tested 24.21) | Runs pico-cli and the pico-dev-knowledge MCP server | nodejs.org installer |
| pico-cli | Tested 0.6.0 | PICO emulator, app install/launch, screenshots, logs, the PICO agent plugin | `npm install -g @picoxr/pico-cli` |
| Android Studio | Any recent | Android SDK Platform 35, platform-tools (`adb`) and the emulator runtime for the PICO Emulator | Install, then let `pico-cli emulator setup` list anything missing |
| PICO Emulator | 6.1 image (PICO Swan) | Device testing until Swan hardware exists | Section 4 |
| Python + uv | Python ≥ 3.10, uv | Launch the Blender Lab MCP server (PRD Phase 7 on) | python.org; uv's official installer |
| Blender | 5.2 LTS | The art pipeline (PRD Phase 7 on, `docs/ART_PIPELINE.md`) | blender.org, plus the Blender Lab "Blender MCP" add-on |
| Claude Code | Optional, recommended | The project is built phase by phase with it (`CLAUDE.md`) | claude.com/claude-code |

Accounts and access:
- GitHub: [UayBalam-Studios/PICOXR-NeonMarimba](https://github.com/UayBalam-Studios/PICOXR-NeonMarimba).
- The design sources, which live outside the repo in the studio's `05_MarimbaSimulator` folder: the product PRD, the "Neon Marimba — VR UI Mockups" and the reference demo `Reference/marimba_selva_lacandona_standalone.html`. Ask the project owner for a copy. `docs/PRD.md` section 0 explains how they rank.
- PICO Developer account (only for store work, PRD Phase 13).

## 2. First-time setup

1. **Clone** and set line endings:
   ```bash
   git clone https://github.com/UayBalam-Studios/PICOXR-NeonMarimba.git
   cd PICOXR-NeonMarimba
   git config core.autocrlf true
   ```
2. **Open in Unity.** Add the folder in Unity Hub and open it with 6000.3.25f1. The first open resolves the git packages (PICO SDK, PICO MCP Extensions and others; it needs Git and GitHub access) and imports everything, which takes a while. The project is Android-only: if Unity asks, switch the build target to Android.
3. **Create your dev signing key** (PICO blocks unsigned Android builds; details in `docs/SIGNING.md`):
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/create-dev-keystore.ps1
   ```
4. **Look around.** The Editor opens on `Assets/Scenes/Bootstrap.unity`, and Play always starts from Bootstrap, which loads the shipping world (`Assets/Scripts/Editor/BootstrapSceneStartup.cs`). Everything the setup scripts generate (meshes, prefabs, samples, ambience, sprites, the label atlas) is committed, so a fresh clone is ready.
5. **Rebuild generated content when setup scripts change:** **Tools → NeonMarimba → Setup → Run All**, or in batch mode with the Editor closed:
   ```powershell
   & "C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath . -executeMethod UayBalam.NeonMarimba.Editor.Setup.SetupRunner.RunAll -logFile -
   ```
   Every setup script is idempotent: a second run leaves git clean.

## 3. Daily commands

Batch commands need the Editor **closed** (Unity refuses a second instance on the same project). `<UNITY>` is `C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe`.

| Task | Command |
|---|---|
| Compile check | `"<UNITY>" -batchmode -nographics -quit -projectPath . -logFile -` |
| EditMode tests | `"<UNITY>" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults/editmode.xml -logFile -` (no `-quit` with `-runTests`) |
| Development APK | Set `NM_DEV_BUILD=1`, then `"<UNITY>" -batchmode -nographics -quit -projectPath . -executeMethod UayBalam.NeonMarimba.Editor.BuildScript.BuildAndroid -logFile -` → `Builds/NeonMarimba.apk` (about 20–30 min with a cold IL2CPP cache) |
| PICO validation report | `-executeMethod UayBalam.NeonMarimba.Editor.Setup.ProjectValidationFixer.Report` |
| Install / launch | `pico-cli.cmd app install Builds/NeonMarimba.apk`, `pico-cli.cmd app launch com.uaybalam.marimba` (or `adb install -r Builds/NeonMarimba.apk`) |
| Clean first launch | `adb shell pm clear com.uaybalam.marimba` |
| Logs | `adb logcat -s Unity` |
| Screenshot | `pico-cli.cmd capture screenshot --out shot.png` |
| Build art (Phase 7 on) | `"<BLENDER>" --background --factory-startup --python ArtSource/Blender/build_all.py` |

`adb` lives in the Android SDK (`%LOCALAPPDATA%\Android\Sdk\platform-tools`) if it isn't on PATH.

## 4. PICO Emulator (PICO Swan)

PICO Swan isn't on the market yet, so device acceptance runs in the PICO Emulator's Swan image.

```powershell
pico-cli.cmd emulator setup                 # lists anything missing (Android SDK 35, virtualization, PICO plugin, emulator bundle)
pico-cli.cmd emulator install               # downloads the emulator bundle if needed
pico-cli.cmd emulator create --avd PICO_6.1
pico-cli.cmd emulator start --avd PICO_6.1  # don't add --watch: it restart-loops the emulator
pico-cli.cmd emulator doctor                # health check
```

- The app is controller-only, so PICO OS shows **"Controllers Required"** until the emulator's virtual controllers are connected. Connect them in the emulator window, or choose **Continue Anyway**.
- The emulator runs our ARM64 APK through its native bridge and renders at 2–3 FPS. It's fine for boot, scene and log checks, not for performance or feel.
- Unity's crash handler may log native `SIGSEGV` reports from `libPxrPlatform.so` on PICO log-level events. They aren't fatal (the app keeps running); see PRD R23.

## 5. Working on the project

- **Read first:** `CLAUDE.md` (rules and commands), `docs/PRD.md` (the spec, v2.0; v1.1 in `docs/archive/`), `docs/PROGRESS.md` (what each phase built, deviations, device checklists, known issues).
- **Phases:** work one PRD phase at a time on a branch named `phase-N-…`, cut from `origin/main`. Finish with compile, tests, the APK, `docs/PROGRESS.md`, and the phase's human checklist, then a PR merged with a merge commit and a full message.
- **Rules that matter:** never hand-edit `.unity`, `.prefab`, `.asset` or `.meta` files (change the idempotent setup scripts under `Assets/Scripts/Editor/Setup` and rerun them); game logic in plain C# with EditMode tests; tunables in ScriptableObjects (`Assets/Config`); no per-frame allocations; placeholder assets use the `PH_` prefix; confirm every PICO SDK, XRI and bpy API against its source or docs before using it.
- **Layout:** the project's folders sit directly under `Assets/` (Art, Audio, Config, Input, Prefabs, Scenes, Scripts, Shaders, Tests). From Phase 7, Blender build scripts live in `ArtSource/Blender/`.
- **Design sources:** every PRD change is mirrored in the product PRD and the UI mockups (outside the repo).

### Claude Code (optional)

The repo is set up for Claude Code: `CLAUDE.md`, the PICO agent plugin in `.claude/` (skills and hooks from `pico-cli setup`) and three MCP servers in `.mcp.json`:

- `pico-dev-knowledge`: PICO documentation search (`npx -y @picoxr/pico-cli knowledge:server`). Nothing to configure.
- `unity-mcp`: drives the open Unity Editor through the Unity AI Assistant relay. **Its path is per machine:** change `.mcp.json` to `C:\Users\<you>\.unity\relay\relay_win.exe` (the AI Assistant package installs the relay when the project first opens). In Unity, enable the PICO MCP tools under **Edit → Project Settings → AI → Unity MCP** and check the bridge shows **Running**.
- `blender`: the official Blender Lab MCP server (tag v1.0.3), launched with `uvx` from its git source. It needs Blender 5.2 running with the "Blender MCP" add-on's server started (localhost:9876); `BLENDER_PATH` in `.mcp.json` points at `blender.exe` for the background tools. Setup and rules: `docs/ART_PIPELINE.md`.

To refresh the PICO plugin: `pico-cli.cmd setup --agent-tool claude-code --platform unity --region us`.

## 6. Known pitfalls

- **Batch mode with the Editor open fails.** Close the Editor first (or work through the Unity MCP bridge).
- **"Could not connect to IPC stream"** in batch mode: Unity's Package Manager started slowly; rerun the command.
- **Line-ending-only changes** appear after Unity rewrites files; `git add` normalizes them (no content change).
- **Don't switch to an old branch with the Editor open.** Unity reimports the older tree and rewrites assets. Close the Editor or create new branches straight from `origin/main`.
- **PICO Project Validation:** the "Texture compression: ETC2 or ASTC" warning is a known false alarm (the project uses ASTC; don't apply its fix). Run "Fix" only with Bootstrap open; on an Untitled scene it adds a stray XR Origin, tag and layer.
- **Dev keys differ per developer.** Uninstall someone else's build before installing yours: `adb uninstall com.uaybalam.marimba` (this deletes the app's save data on the device).
- **PowerShell execution policy:** if `pico-cli` fails in a restricted shell, call `pico-cli.cmd`.
- **Unity MCP bridge:** the AI Assistant relay can crash and leave "Unity not detected". Close the Editor from its own menu (or the bridge) rather than killing it, unless it's hung with nothing unsaved.
