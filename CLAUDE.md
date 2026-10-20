Project: Neon Marimba. A VR marimba for PICO Swan (not on the market yet; test in the PICO Emulator until hardware is available): play a real, tuned marimba with two tracked mallets while every note recolors, pulses and ripples through one of five neon worlds; a looper lets you layer over yourself. Full spec: docs/PRD.md. Progress: docs/PROGRESS.md.
Stack: Unity 6000.0.73f1 · PICO Unity SDK com.bytedance.pico.xr 6.1.1 (git, Pico-Developer/PICO-Unity-SDK#main) · XRI 3.4.0 · XR Core Utils 2.5.3 · XR Management 4.6.1 · URP 17.0.4 · Input System 1.20.0 · uGUI 2.0.0 (TextMeshPro included) · Test Framework 1.6.0
Unity editor path: C:\Program Files\Unity\Hub\Editor\6000.0.73f1\Editor\Unity.exe

Commands:
- First time on a machine: powershell -ExecutionPolicy Bypass -File scripts/create-dev-keystore.ps1 (dev signing; PICO blocks unsigned Android builds; see docs/SIGNING.md)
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

@./PICO-UNITY-AGENTIC-TOOLS.AGENTS.md
@./PICO-GENERAL-AGENTIC-TOOLS.AGENTS.md
