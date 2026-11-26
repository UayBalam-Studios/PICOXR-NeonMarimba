Project: Neon Marimba. A VR marimba for PICO Swan (not on the market yet; test in the PICO Emulator until hardware is available): play a real, tuned Chiapas-style marimba with two tracked mallets in three audio-reactive worlds, Selva Lacandona (an industrial jungle), Tumba de Pakal (Pakal's crypt) and Kiosco de Jovel (San Cristóbal's kiosk on a fiesta night); a looper lets you layer over yourself. Full spec: docs/PRD.md. Progress: docs/PROGRESS.md. Art pipeline: docs/ART_PIPELINE.md.
Stack: Unity 6000.3.25f1 · PICO Unity SDK com.bytedance.pico.xr 6.1.1 (git, Pico-Developer/PICO-Unity-SDK#main) · XRI 3.4.0 · XR Core Utils 2.6.0 · XR Management 4.6.1 · URP 17.3.0 · Input System 1.20.0 · uGUI 2.0.0 (TextMeshPro included) · Test Framework 1.6.0 · Blender 5.2 LTS + Blender Lab MCP v1.0.3 (art; the `blender` server in .mcp.json)
Unity editor path: C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe
Blender path: C:/Program Files/Blender Foundation/Blender 5.2/blender.exe

Commands:
- New machine: follow docs/SETUP.md and check it with powershell -ExecutionPolicy Bypass -File scripts/check-setup.ps1
- First time on a machine: powershell -ExecutionPolicy Bypass -File scripts/create-dev-keystore.ps1 (dev signing; PICO blocks unsigned Android builds; see docs/SIGNING.md)
- Build art: "<BLENDER>" --background --factory-startup --python ArtSource/Blender/build_all.py (options after --: --only <Asset>, --force, --render). Then Run All imports and bakes it.
- Compile check: "<UNITY>" -batchmode -nographics -quit -projectPath . -logFile -
  This fails if the Editor has the project open. In that case, ask the human to check the Console.
- EditMode tests: "<UNITY>" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults/editmode.xml -logFile -
  Don't pass -quit together with -runTests.
- Build APK: "<UNITY>" -batchmode -nographics -quit -projectPath . -executeMethod UayBalam.NeonMarimba.Editor.BuildScript.BuildAndroid -logFile -
- Install: adb install -r Builds/NeonMarimba.apk

Rules:
- Work one feature at a time. Stop at the end of each feature and wait for the human.
- Never hand-edit .unity, .prefab, .asset, or .meta files, and never invent GUIDs. Use idempotent Editor setup scripts under Tools/NeonMarimba/Setup.
- Confirm every PICO SDK and XRI API in the installed package source before using it, and every bpy API with the Blender MCP's API docs. Stop and report if it's missing. XRI is 3.x.
- Don't add packages or change project settings unless the current feature says to.
- Game logic lives in plain C# (testable in EditMode). MonoBehaviours are thin adapters.
- All gameplay numbers live in ScriptableObjects.
- No runtime Find* or SendMessage, no per-frame allocations, and no singletons beyond the service registry.
- Art comes from Blender build scripts under ArtSource/Blender; never hand-edit exported FBX, textures or baked meshes. Unity code writes every reactive shader channel.
- Placeholder assets use the PH_ prefix; final Blender art doesn't.
- Every PRD change is mirrored in the UI mockups and the product PRD (D:\Freelance\PICO_XR_SpatialApps\05_MarimbaSimulator).

Definition of done: the project compiles, tests pass, the APK builds, docs/PROGRESS.md is updated, and the human checklist is printed.

@./PICO-UNITY-AGENTIC-TOOLS.AGENTS.md
@./PICO-GENERAL-AGENTIC-TOOLS.AGENTS.md
