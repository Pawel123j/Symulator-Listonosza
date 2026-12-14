# Android build

**English** · [Polski](android-build.md)

The project has a ready APK build script:

- `Listonosz.EditorTools.MobileBuild.BuildAndroid` (menu **Listonosz → Build APK (Android)**)
- output: `Builds/Listonosz.apk` (signed with the Unity debug key — for testing, not for store release)

## One-time step: Android SDK licences

Unity's bundled Android SDK lives in `C:\Program Files`, so accepting the licences requires administrator rights.

Run PowerShell as administrator in the project folder (`<PROJECT>` = the folder with this repository) and execute:

```powershell
powershell -ExecutionPolicy Bypass -File "<PROJECT>\tools\Accept-UnityAndroidLicenses.ps1"
```

Answer `y` to the `sdkmanager` prompts.

## APK build in batch mode

After accepting the licences (the path to `Unity.exe` is the default Unity Hub location — adjust it):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe" -batchmode -nographics -quit -accept-apiupdate -buildTarget Android -projectPath "<PROJECT>" -executeMethod Listonosz.EditorTools.MobileBuild.BuildAndroid -logFile "<PROJECT>\unity_apk.log"
```

The log file is git-ignored; do not attach it raw anywhere, it contains local machine paths.

## Build and emulator run in GitHub Actions

The `Android (Unity)` workflow (`.github/workflows/android.yml`) runs on every push to `main`, on
pull requests and by hand (Actions → Android (Unity) → Run workflow):

1. **EditMode + PlayMode** (`Assets/_Project/Tests`): the first build scene is Playground, the
   package id is `com.listonosz.symulator`, and the real scene goes DayStart → Working → DayEnd →
   next DayStart.
2. **Test APK**: `MobileBuild.BuildAndroid` (IL2CPP, ARM64 + x86_64, Unity debug key, not for
   distribution), uploaded as the `Listonosz-test-apk` artifact.
3. **One shift on an emulator** (Android 14, x86_64): install, briefing, tap, work until the
   300 s timer ends, summary. Screenshots, the `[Listonosz]` log lines and the device line are in
   the `emulator-shift-proof` artifact. The same script works on a USB phone:
   `bash .github/scripts/emulator-shift.sh Listonosz.apk proof`.

Licence: add repository secrets `UNITY_EMAIL`, `UNITY_PASSWORD` and either `UNITY_LICENSE`
(Personal, the whole `.ulf` file, see game-ci "Activation") or `UNITY_SERIAL` (Pro/Plus). Without
them the Unity jobs are skipped and the run shows a warning naming the missing secrets.
