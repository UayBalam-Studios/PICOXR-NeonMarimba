<#
.SYNOPSIS
    Checks that this machine has everything Neon Marimba needs. Changes nothing.

.DESCRIPTION
    Prints one line per prerequisite (OK, MISSING or OPTIONAL) with a hint, following docs/SETUP.md.
    Exits with 1 when a required item is missing. Blender, uv and Claude Code are needed from PRD Phase 7 on.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts/check-setup.ps1
#>
$ErrorActionPreference = 'Continue'

$root = Split-Path -Parent $PSScriptRoot
$script:missing = 0

function Report([string]$name, [bool]$ok, [string]$detail, [string]$hint, [switch]$Optional) {
    if ($ok) {
        Write-Host ('[ OK ]       {0}: {1}' -f $name, $detail) -ForegroundColor Green
    } elseif ($Optional) {
        Write-Host ('[ OPTIONAL ] {0}: {1}' -f $name, $hint) -ForegroundColor Yellow
    } else {
        Write-Host ('[ MISSING ]  {0}: {1}' -f $name, $hint) -ForegroundColor Red
        $script:missing++
    }
}

function FirstLine([string]$exe, [string[]]$arguments) {
    try { return ((& $exe @arguments 2>&1) | Select-Object -First 1).ToString().Trim() } catch { return $null }
}

# Git (Unity resolves the PICO SDK and other packages from git URLs).
$git = Get-Command git -ErrorAction SilentlyContinue
Report 'Git' ($null -ne $git) (FirstLine 'git' @('--version')) 'Install Git for Windows and keep it on PATH (Unity Package Manager needs it).'
if ($git) {
    $autocrlf = FirstLine 'git' @('config', '--get', 'core.autocrlf')
    Report 'git core.autocrlf' ($autocrlf -eq 'true') 'true' 'Run: git config core.autocrlf true (the repo was made on Windows with it; other values show line-ending-only diffs).' -Optional
}

# Unity editor and Android Build Support.
$versionLine = Select-String -Path (Join-Path $root 'ProjectSettings\ProjectVersion.txt') -Pattern '^m_EditorVersion: (.+)$'
$unityVersion = $versionLine.Matches[0].Groups[1].Value.Trim()
$unityEditor = "C:\Program Files\Unity\Hub\Editor\$unityVersion\Editor\Unity.exe"
Report "Unity $unityVersion" (Test-Path $unityEditor) $unityEditor "Install Unity $unityVersion with Unity Hub (exact version)."
$android = "C:\Program Files\Unity\Hub\Editor\$unityVersion\Editor\Data\PlaybackEngines\AndroidPlayer"
foreach ($module in @('SDK', 'NDK', 'OpenJDK')) {
    Report "Android Build Support: $module" (Test-Path (Join-Path $android $module)) (Join-Path $android $module) "Add the module in Unity Hub: Installs > $unityVersion > Add modules > Android Build Support (with OpenJDK and Android SDK & NDK Tools)."
}

# Node.js and pico-cli.
$node = Get-Command node -ErrorAction SilentlyContinue
Report 'Node.js' ($null -ne $node) (FirstLine 'node' @('--version')) 'Install Node.js LTS (pico-cli and the pico-dev-knowledge MCP server run on it).'
$pico = Get-Command pico-cli.cmd -ErrorAction SilentlyContinue
$picoVersion = $null
if ($pico) { $picoVersion = FirstLine 'pico-cli.cmd' @('--version') }
Report 'pico-cli' ($null -ne $pico) $picoVersion 'Run: npm install -g @picoxr/pico-cli   (then: pico-cli.cmd setup --agent-tool claude-code --platform unity --region us)'

# Android SDK and adb (installing APKs, logcat; the PICO Emulator).
$sdk = $env:ANDROID_HOME
if (-not $sdk) { $sdk = $env:ANDROID_SDK_ROOT }
if (-not $sdk) { $sdk = Join-Path $env:LOCALAPPDATA 'Android\Sdk' }
$adb = Join-Path $sdk 'platform-tools\adb.exe'
Report 'Android SDK platform-tools (adb)' (Test-Path $adb) $adb 'Install Android Studio (SDK Platform 35 + platform-tools), or set ANDROID_HOME. Then run: pico-cli.cmd emulator doctor'

# PICO Emulator.
$picoHome = $env:PICO_HOME
if (-not $picoHome) { $picoHome = Join-Path $env:LOCALAPPDATA 'PICO\sdk' }
$emulators = @(Get-ChildItem -Path $picoHome -Filter emulator.exe -Recurse -Depth 3 -ErrorAction SilentlyContinue)
$emulatorDetail = $null
if ($emulators.Count -gt 0) { $emulatorDetail = $emulators[0].FullName }
Report 'PICO Emulator bundle' ($emulators.Count -gt 0) $emulatorDetail 'Run: pico-cli.cmd emulator setup, then pico-cli.cmd emulator create --avd PICO_6.1 (see docs/SETUP.md).' -Optional

# Dev signing keystore (PICO blocks unsigned Android builds).
$signing = Join-Path $root 'Keystores\dev-signing.json'
Report 'Dev keystore' (Test-Path $signing) 'Keystores/dev-signing.json' 'Run: powershell -ExecutionPolicy Bypass -File scripts/create-dev-keystore.ps1 (docs/SIGNING.md)'

# Unity MCP relay (Unity AI Assistant), used by Claude Code through .mcp.json.
$relay = Join-Path $env:USERPROFILE '.unity\relay\relay_win.exe'
Report 'Unity MCP relay' (Test-Path $relay) $relay 'Open the project once in Unity (the AI Assistant package installs it), then point .mcp.json "unity-mcp" at this path.' -Optional

# Art pipeline (PRD Phase 7 on): Python, uv, Blender.
$py = Get-Command python -ErrorAction SilentlyContinue
$pyVersion = $null
if ($py) { $pyVersion = FirstLine 'python' @('--version') }
Report 'Python 3.10+' ($null -ne $py) $pyVersion 'Install Python 3.10 or newer (the Blender Lab MCP server needs it).' -Optional
$uv = Get-Command uv -ErrorAction SilentlyContinue
$uvVersion = $null
if ($uv) { $uvVersion = FirstLine 'uv' @('--version') }
Report 'uv' ($null -ne $uv) $uvVersion 'Install uv with its official installer (it launches the Blender Lab MCP server).' -Optional
$blender = @(Get-ChildItem 'C:\Program Files\Blender Foundation' -Filter blender.exe -Recurse -Depth 2 -ErrorAction SilentlyContinue)
$blenderDetail = $null
if ($blender.Count -gt 0) { $blenderDetail = $blender[0].FullName }
Report 'Blender 5.2 LTS' ($blender.Count -gt 0) $blenderDetail 'Install Blender 5.2 LTS and the Blender Lab "Blender MCP" add-on (docs/SETUP.md, PRD 5.7).' -Optional

# Claude Code (the project is built phase by phase with it; see CLAUDE.md).
$claude = Get-Command claude -ErrorAction SilentlyContinue
Report 'Claude Code CLI' ($null -ne $claude) $null 'Optional: install Claude Code to continue the PRD phases the way they were built (CLAUDE.md).' -Optional

Write-Host ''
if ($script:missing -gt 0) {
    Write-Host "$($script:missing) required item(s) missing. See docs/SETUP.md." -ForegroundColor Red
    exit 1
}
Write-Host 'All required items are present. See docs/SETUP.md for the first build.' -ForegroundColor Green
exit 0
