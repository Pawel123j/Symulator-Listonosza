# Android build

[English](android-build.en.md) · **Polski**

Projekt ma gotowy skrypt buildu APK:

- `Listonosz.EditorTools.MobileBuild.BuildAndroid`
- wynik: `Builds/Listonosz.apk`

## Jednorazowy krok: licencje Android SDK

Wbudowany Android SDK Unity lezy w `C:\Program Files`, wiec akceptacja licencji wymaga administratora.

Uruchom PowerShell jako administrator w katalogu projektu (`<PROJEKT>` = katalog z tym repozytorium) i wykonaj:

```powershell
powershell -ExecutionPolicy Bypass -File "<PROJEKT>\tools\Accept-UnityAndroidLicenses.ps1"
```

Przy pytaniach `sdkmanager` wpisuj `y`.

## Build APK z batchmode

Po zaakceptowaniu licencji (ścieżka do `Unity.exe` to domyślna lokalizacja Unity Hub — dostosuj ją):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe" -batchmode -nographics -quit -accept-apiupdate -buildTarget Android -projectPath "<PROJEKT>" -executeMethod Listonosz.EditorTools.MobileBuild.BuildAndroid -logFile "<PROJEKT>\unity_apk.log"
```

## Build i próba na emulatorze w GitHub Actions

Workflow `Android (Unity)` (`.github/workflows/android.yml`) działa przy każdym pushu do `main`,
dla pull requestów i ręcznie (Actions → Android (Unity) → Run workflow):

1. **EditMode + PlayMode** (`Assets/_Project/Tests`): pierwszą sceną buildu jest Playground,
   identyfikator to `com.listonosz.symulator`, a prawdziwa scena przechodzi DayStart → Working →
   DayEnd → kolejny DayStart.
2. **Testowy APK**: `MobileBuild.BuildAndroid` (IL2CPP, ARM64 + x86_64, klucz debug Unity, nie do
   dystrybucji), wysyłany jako artefakt `Listonosz-test-apk`.
3. **Jedna zmiana na emulatorze** (Android 14, x86_64): instalacja, briefing, dotknięcie, praca aż
   skończy się 300 s, podsumowanie. Zrzuty ekranu, linie `[Listonosz]` z logcata i opis urządzenia są
   w artefakcie `emulator-shift-proof`. Ten sam skrypt działa z telefonem po USB:
   `bash .github/scripts/emulator-shift.sh Listonosz.apk proof`.

Licencja: dodaj sekrety repozytorium `UNITY_EMAIL`, `UNITY_PASSWORD` oraz `UNITY_LICENSE`
(Personal, cała zawartość pliku `.ulf`, patrz game-ci „Activation”) albo `UNITY_SERIAL` (Pro/Plus).
Bez nich zadania Unity są pomijane, a przebieg pokazuje ostrzeżenie z nazwami brakujących sekretów.
