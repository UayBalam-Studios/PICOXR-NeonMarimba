<#
.SYNOPSIS
    Creates the local development keystore used to sign Neon Marimba builds for headset testing.

.DESCRIPTION
    Writes Keystores/NeonMarimba-dev.keystore and Keystores/dev-signing.json (keystore path, alias and a
    random password). Both stay out of git (.gitignore). The Unity editor loads them automatically
    (Assets/_Project/Scripts/Editor/DevSigning.cs). Not for PICO store releases; see docs/SIGNING.md.

.PARAMETER Force
    Replace an existing dev keystore. APKs signed with the old key must be uninstalled from the headset first.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts/create-dev-keystore.ps1
#>
param([switch]$Force)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$keystoreDir = Join-Path $root 'Keystores'
$keystoreRelative = 'Keystores/NeonMarimba-dev.keystore'
$keystorePath = Join-Path $root $keystoreRelative
$configPath = Join-Path $keystoreDir 'dev-signing.json'
$alias = 'neonmarimba-dev'

if ((Test-Path $keystorePath) -and -not $Force) {
    Write-Host "Dev keystore already exists: $keystoreRelative (use -Force to replace it)."
    exit 0
}

# keytool from JAVA_HOME, else from the project's Unity editor (Android Build Support OpenJDK).
$keytool = $null
if ($env:JAVA_HOME -and (Test-Path (Join-Path $env:JAVA_HOME 'bin\keytool.exe'))) {
    $keytool = Join-Path $env:JAVA_HOME 'bin\keytool.exe'
} else {
    $versionLine = Select-String -Path (Join-Path $root 'ProjectSettings\ProjectVersion.txt') -Pattern '^m_EditorVersion: (.+)$'
    $unityVersion = $versionLine.Matches[0].Groups[1].Value.Trim()
    $candidate = "C:\Program Files\Unity\Hub\Editor\$unityVersion\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe"
    if (Test-Path $candidate) { $keytool = $candidate }
}
if (-not $keytool) { throw 'keytool not found. Set JAVA_HOME or install Android Build Support (OpenJDK) for the project''s Unity editor.' }

# Random password (PKCS12 uses one password for the store and the key).
$bytes = New-Object byte[] 24
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$password = [Convert]::ToBase64String($bytes).Replace('+', 'A').Replace('/', 'B').TrimEnd('=')

New-Item -ItemType Directory -Force $keystoreDir | Out-Null
if (Test-Path $keystorePath) { Remove-Item $keystorePath }

# keytool reports progress on stderr, which Windows PowerShell 5.1 turns into a terminating error under 'Stop'.
$ErrorActionPreference = 'Continue'
$keytoolOutput = & $keytool -genkeypair -noprompt -keystore $keystorePath -storetype PKCS12 -alias $alias `
    -keyalg RSA -keysize 2048 -validity 10000 -storepass $password -keypass $password `
    -dname 'CN=Neon Marimba Dev, O=Uay Balam Studios' 2>&1
$keytoolExit = $LASTEXITCODE
$ErrorActionPreference = 'Stop'
if ($keytoolExit -ne 0 -or -not (Test-Path $keystorePath)) {
    throw "keytool failed (exit $keytoolExit): $($keytoolOutput | Out-String)"
}

$config = [ordered]@{
    keystorePath = $keystoreRelative
    keystorePass = $password
    keyAlias     = $alias
    keyPass      = $password
}
[IO.File]::WriteAllText($configPath, ($config | ConvertTo-Json), (New-Object System.Text.UTF8Encoding($false)))

Write-Host "Created $keystoreRelative (alias $alias) and Keystores/dev-signing.json. Both are git-ignored."
Write-Host 'Reopen the Unity project (or let it recompile) so DevSigning picks them up.'
