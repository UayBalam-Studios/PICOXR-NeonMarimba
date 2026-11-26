# Android signing

Neon Marimba APKs have to be signed with a project keystore. The PICO Unity SDK's Project Validation has two **required** rules, "Project Keystore needs to be set up" and "Project Key needs to be set up". Its build processor (`PXR_BuildProcessor`) **fails every Android build** while either one is unset. Unity's "Ignore build errors" option doesn't bypass it. PICO links these rules to its note on [the number of APKs associated with a key exceeding the limit](https://developer.picoxr.com/document/unity/number-of-apks-associated-with-a-key-exceeds-limit/), which is why Unity's shared debug key isn't accepted.

There are two keystores, with different jobs:

| | Dev keystore | Release keystore |
|---|---|---|
| Purpose | Sideloading builds onto a headset for testing | PICO store uploads (China and US stores) |
| Who makes it | Each developer, with `scripts/create-dev-keystore.ps1` | The studio, once (the pending store work, PRD §7) |
| Where it lives | `Keystores/` in the project, git-ignored | Outside the repo, backed up securely |
| Passwords | Random, in `Keystores/dev-signing.json` (git-ignored) | Never in files in the repo; environment variables or CI secrets |

**Never commit a keystore or its passwords.** `.gitignore` excludes `/Keystores/`, `*.keystore` and `*.jks`.

## Dev keystore (headset testing)

### First-time setup on a machine

```powershell
powershell -ExecutionPolicy Bypass -File scripts/create-dev-keystore.ps1
```

This creates:

- `Keystores/NeonMarimba-dev.keystore`: PKCS12, alias `neonmarimba-dev`, RSA 2048, valid 10,000 days, owner `CN=Neon Marimba Dev, O=Uay Balam Studios`.
- `Keystores/dev-signing.json`: keystore path, alias and a random 32-character password (one password for the store and the key, as PKCS12 requires).

The script uses `keytool` from `JAVA_HOME` or, failing that, the OpenJDK that ships with the project's Unity editor (Android Build Support). It won't overwrite an existing keystore unless you pass `-Force`.

### How it is applied

Unity never saves keystore passwords in the project, so they would otherwise have to be typed into Player Settings every session.

- `Assets/Scripts/Editor/DevSigning.cs` (`[InitializeOnLoad]`) reads `Keystores/dev-signing.json` each time the editor loads, including batch mode. It turns on **Custom Keystore** and fills in the keystore, alias and both passwords.
- `BuildScript.BuildAndroid` calls `DevSigning.Apply()` before building. It stops with a clear message if no signing is configured.
- `ProjectSettings/ProjectSettings.asset` (committed) keeps only the project-relative keystore path (`{inproject}: Keystores/NeonMarimba-dev.keystore`), the alias, and *Use Custom Keystore*. It never holds passwords.

To check: **Project Settings > XR Plug-in Management > Project Validation** (Android) shows no keystore or key issues. In batch mode, run `Tools/NeonMarimba/Setup/Project Validation - Report` (`UayBalam.NeonMarimba.Editor.Setup.ProjectValidationFixer.Report`).

### Things to know

- **Each developer's dev key is different.** A headset can't update an app that was signed by another key. Uninstall it first:
  ```bash
  adb uninstall com.uaybalam.marimba
  ```
  Uninstalling deletes the app's save data on the headset.
- Replacing your own dev key (`-Force`) has the same effect: uninstall builds signed with the old key.
- The dev keystore is **not** for store releases. Never upload a dev-signed APK to the PICO Developer Platform.

## Release keystore (pending, PRD §7)

The pending store work (TECH-07 `NM_RELEASE=1`, TECH-11 platform services) adds signed release builds for the China and US PICO stores. Plan:

- Create one release keystore for `com.uaybalam.marimba` with Unity's Keystore Manager or `keytool`. Store it **outside the repository**, with at least one offline backup. If the key is lost, the app can never be updated on the store.
- Supply its path, alias and passwords to `BuildScript` through environment variables or CI secrets, never through committed files.
- Register the release key's certificate fingerprint wherever the PICO Developer Platform asks for it, for each region's app.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| Build log: `PXR SDK validation failed: Project Keystore needs to be set up.` / `There are unresolved PXR configuration errors` | No keystore configured, or `Keystores/dev-signing.json` is missing | Run `scripts/create-dev-keystore.ps1`, then reopen Unity |
| `[Build] No Android signing configured…` | Same as above | Same as above |
| `[Signing] Keystore '…' … not found` | The JSON points to a deleted keystore | `scripts/create-dev-keystore.ps1 -Force` |
| `adb install` → `INSTALL_FAILED_UPDATE_INCOMPATIBLE` | The installed app was signed with a different key | `adb uninstall com.uaybalam.marimba`, then install again |
| Player Settings shows the keystore but "Wrong password" | Keystore regenerated while the editor was open | Reopen the project so `DevSigning` reloads the JSON |
