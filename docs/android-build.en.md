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

## macOS / Linux (batch mode)

```bash
"/Applications/Unity/Hub/Editor/6000.3.14f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -nographics -quit -accept-apiupdate -buildTarget Android \
  -projectPath "$PWD" -executeMethod Listonosz.EditorTools.MobileBuild.BuildAndroid \
  -logFile unity_apk.log
# Linux: ~/Unity/Hub/Editor/6000.3.14f1/Editor/Unity instead of the macOS path
```

Output: `Builds/Listonosz.apk`; in batch mode a failed build exits with code 1. The **Android Build
Support** module (with OpenJDK and Android SDK & NDK) must be installed in Unity Hub.

## Testing the mobile version

Three levels, cheapest first. Each checks something different — a higher level is not done just
because a lower one passed.

| Level | Needs | Checks | Does not check |
|---|---|---|---|
| 1. Logic tests | .NET 8 | `dotnet run --project tools/LogicTests` → `PASSED: 229 checks`: day loop, briefing/summary, tap guard, `TouchRouter` (joystick, tap, ignoring held fingers) | rendering, physics, a real `Touchscreen` |
| 2. Editor + Simulator | Unity 6000.3.14f1 | Playground → Play in **Game view → Simulator** (e.g. a phone in landscape); the mouse emulates one finger | multi-touch (joystick + tap at once), phone performance |
| 3. Phone or emulator | the APK from this guide | the checklist below, or `bash .github/scripts/emulator-shift.sh Listonosz.apk proof` with a phone over USB (`adb devices`) | — |

### Phone checklist

Install: `adb install -r Builds/Listonosz.apk` (or copy the APK to the phone and allow installing
from unknown sources). Game logs: `adb logcat -s Unity | grep "\[Listonosz\]"`.

1. Start: **DZIEN PRACY** screen with the goal `dostarcz 5 przesylek w 5:00`, best score, list of
   stops and a controls hint; dragging a finger does not move the postman.
2. A tap right after the briefing appears does nothing; a tap after ~1 s starts work (log
   `[Listonosz] Praca rozpoczeta`) and that same tap does **not** pick up parcels.
3. Left thumb: the joystick appears under the finger, the postman walks that way and stops on release.
4. Right tap at the post office: message `Odebrano N przesyłek …`; at a wrong door
   `Nie masz przesyłki na adres …`; at the right one confetti, sound and `Dostarczono …`.
5. Joystick and tap at once (two fingers) — movement is not interrupted by the tap.
6. End of day (all delivered or 0:00): **KONIEC DNIA** screen with the score breakdown, stars, best
   score; a thumb held on the joystick does not move the postman; a quick tap does not skip it.
7. Tap after ~1 s: new briefing, score 0, best score kept (also after closing and reopening the app).
8. Rotating the phone: the game stays in landscape; no crash in `adb logcat` (`FATAL EXCEPTION`, `SIGSEGV`).

Record results here with the phone model and date. **No device test has been run yet** — the
environment this version was prepared in has no Unity and no phone, and the repository has no Unity
licence secrets, so the Unity jobs in CI are skipped.

| Date | Device / Android | Steps 1–8 | Notes |
|---|---|---|---|
| — | — | not run | — |
