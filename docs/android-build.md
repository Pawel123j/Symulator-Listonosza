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

## macOS / Linux (batchmode)

```bash
"/Applications/Unity/Hub/Editor/6000.3.14f1/Unity.app/Contents/MacOS/Unity" \
  -batchmode -nographics -quit -accept-apiupdate -buildTarget Android \
  -projectPath "$PWD" -executeMethod Listonosz.EditorTools.MobileBuild.BuildAndroid \
  -logFile unity_apk.log
# Linux: ~/Unity/Hub/Editor/6000.3.14f1/Editor/Unity zamiast ścieżki macOS
```

Wynik: `Builds/Listonosz.apk`; w batchmode nieudany build kończy się kodem 1. Moduł **Android Build
Support** (z OpenJDK i Android SDK & NDK) musi być doinstalowany w Unity Hub.

## Testowanie wersji mobilnej

Trzy poziomy, od najtańszego. Każdy sprawdza co innego — wyższy nie jest wykonany tylko dlatego,
że niższy przeszedł.

| Poziom | Wymaga | Co sprawdza | Czego nie sprawdza |
|---|---|---|---|
| 1. Testy logiki | .NET 8 | `dotnet run --project tools/LogicTests` → `PASSED: 229 checks`: pętla dnia, briefing/podsumowanie, blokada tapu, `TouchRouter` (joystick, tap, ignorowanie trzymanych palców) | renderowania, fizyki, prawdziwego `Touchscreen` |
| 2. Edytor + Simulator | Unity 6000.3.14f1 | Playground → Play w **Game view → Simulator** (np. Pixel/iPhone w poziomie); mysz emuluje jeden palec | multitouch (joystick + tap jednocześnie), wydajności telefonu |
| 3. Telefon albo emulator | APK z tej instrukcji | lista kontrolna poniżej, albo `bash .github/scripts/emulator-shift.sh Listonosz.apk proof` z telefonem po USB (`adb devices`) | — |

### Lista kontrolna na telefonie

Zainstaluj: `adb install -r Builds/Listonosz.apk` (albo skopiuj APK na telefon i zezwól na instalację
z nieznanych źródeł). Logi gry: `adb logcat -s Unity | grep "\[Listonosz\]"`.

1. Start: ekran **DZIEN PRACY** z celem `dostarcz 5 przesylek w 5:00`, rekordem, listą adresów i
   podpowiedzią sterowania; listonosz nie rusza się przy przeciąganiu palca.
2. Tap od razu po pojawieniu się briefingu nic nie robi; tap po ~1 s zaczyna pracę (log
   `[Listonosz] Praca rozpoczeta`), a ten sam tap **nie** odbiera przesyłek.
3. Lewy kciuk: joystick pojawia się pod palcem, listonosz idzie w stronę wychylenia; po puszczeniu staje.
4. Prawy tap przy poczcie: komunikat `Odebrano N przesyłek …`; przy złych drzwiach
   `Nie masz przesyłki na adres …`; przy właściwych confetti, dźwięk i `Dostarczono …`.
5. Joystick i tap jednocześnie (dwa palce) — ruch nie przerywa się przy tapie.
6. Koniec dnia (wszystko doręczone albo 0:00): ekran **KONIEC DNIA** z rozbiciem wyniku, gwiazdkami,
   rekordem; kciuk trzymany na joysticku nie porusza listonosza; szybki tap nie przeskakuje wyniku.
7. Tap po ~1 s: nowy briefing, wynik 0, rekord zachowany (także po zamknięciu i ponownym uruchomieniu).
8. Obrót telefonu: gra zostaje w poziomie; brak crasha w `adb logcat` (`FATAL EXCEPTION`, `SIGSEGV`).

Wyniki wpisuj tutaj, z modelem telefonu i datą. **Żaden test na urządzeniu nie został jeszcze
wykonany** — w środowisku, w którym przygotowano tę wersję, nie ma Unity ani telefonu, a w repo nie
ma sekretów licencji Unity, więc zadania Unity w CI są pomijane.

| Data | Urządzenie / Android | Kroki 1–8 | Uwagi |
|---|---|---|---|
| — | — | nie wykonano | — |
