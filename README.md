# Postman Simulator (Symulator Listonosza)

[![Logic tests](https://github.com/Pawel123j/Symulator-Listonosza/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/Pawel123j/Symulator-Listonosza/actions/workflows/tests.yml)
[![Android (Unity)](https://github.com/Pawel123j/Symulator-Listonosza/actions/workflows/android.yml/badge.svg?branch=main)](https://github.com/Pawel123j/Symulator-Listonosza/actions/workflows/android.yml)
[![License: All rights reserved](https://img.shields.io/badge/license-All%20rights%20reserved-red.svg)](LICENSE)

**English** · [Polski](README.pl.md)

A mobile game prototype in Unity 6: you play a postman who picks up parcels at the post office and
delivers them across town before the working day ends. Free movement in the world, with a grid used
only as a logical layer (world position ↔ cell).

## Features

- **Workday loop** as a state machine: briefing → work → summary (`DayStart → Working → DayEnd`),
  with a timer, score by parcel priority, speed bonus, combo and a persistent best score.
  - **Briefing**: day name, goal and time limit (e.g. "deliver 5 parcels in 5:00"), best score, the
    day's stops (urgent ones marked) and a controls hint.
  - **End of day**: goal reached or time up, delivered / undelivered (and how many were left in the
    bag), score breakdown (parcels, time bonus, streak bonus, longest streak), stars and a
    **new record** flag.
  - The postman stands still on both screens; a tap advances only after 0.75 s, so a tap from
    gameplay cannot skip the summary (Enter / gamepad Start work at once).
- **Deliveries**: pick-up point, delivery targets bound to address assets, a bag with an optional
  capacity limit, failed parcels at the end of the day.
- **Mobile controls**: touch joystick on the left half of the screen, tap to interact on the right
  half, follow camera; keyboard and gamepad work in parallel. A finger that is on the screen when
  the day state changes (the tap that closes the briefing, a thumb on the joystick when time runs
  out) is ignored until lifted. The touch logic lives in `TouchRouter` and is unit-tested.
- **Feedback**: target beacon, confetti and a procedural sound on delivery, HUD with active parcels
  and the direction to the nearest target, and an on-screen message after every interaction
  (e.g. "no parcel for this address", "bag full"), so the player on a phone is not left guessing.

## Tech stack

- **Unity 6 `6000.3.14f1`**, URP 17.3.0, Input System 1.14.1, C#
- Target platform: **Android / iOS**
- Architecture: ScriptableObject-driven data + **event channels** (no hard references between
  systems), manager pattern, assembly definitions per layer
- No paid assets: primitives and simple meshes as placeholders

## Architecture

```
Assets/_Project/
  Scripts/
    Core/      GameManager, event channels                     -> Listonosz.Core
    Data/      ScriptableObjects: parcels, addresses, day DB   -> Listonosz.Data
    Grid/      logical grid (world <-> cell)                   -> Listonosz.Grid
    Gameplay/  player, deliveries, day loop, interactions      -> Listonosz.Gameplay
    UI/        HUD, day screens, interaction prompt            -> Listonosz.UI
    Editor/    scene builder, Android build
  Scenes/      Playground.unity (game, build entry), Bootstrap.unity (stage 0)
docs/adr/      Architecture Decision Records
tools/LogicTests/  headless regression tests (.NET 8)
```

Assembly dependencies enforce the direction of the architecture:
`Data → Core`, `Grid → Core, Data`, `Gameplay → Core, Data, Grid`, `UI → Core, Data`.
Design decisions are recorded in [docs/adr](docs/adr/README.en.md).

## Tests without Unity

`tools/LogicTests` compiles the **real** gameplay scripts against a minimal stand-in of the Unity
API (lifecycle, in-memory `PlayerPrefs`, simulated input, record-only audio/particles) and checks
the day loop, the day screens, touch controls, deliveries, event-channel subscriptions and the
build entry scene — 229 checks in about 5 seconds. It runs in CI on every push and pull request.

Requirements: .NET SDK 8 (`apt install dotnet-sdk-8.0` or `winget install Microsoft.DotNet.SDK.8`).

```bash
dotnet run --project tools/LogicTests
```

Expected: the last line is `PASSED: <n> checks` and the exit code is `0`. A 3-minute demo script
is in [docs/demo.md](docs/demo.md).

Behaviour covered by the tests:
- two starts of the same fixture give the same initial state (`DayStart`, score/counter/combo 0,
  full time, empty bag, a single `GameManager`); the **best score is intentionally kept** between starts;
- from `DayEnd` one "advance" goes to the next day's `DayStart` (the briefing is not skipped unless
  `autoStartWork`), resets counter/score/combo/time and makes the same parcels available again;
- a parcel is bound to its address by the **`AddressPointSO` asset reference**, not by text: similar
  or identical `DisplayName`/`AddressId` of two addresses never cause a wrong delivery;
- `DeliveryDatabaseSO.Count` (the day goal when `dailyGoal = 0`) counts unique, non-empty entries —
  an empty list slot or a repeated parcel does not block finishing the day; a parcel without an
  address still counts but can never be delivered (it fails at the end of the day);
- returning to the pick-up point hands out only parcels that are neither delivered nor carried (up
  to the `maxItems` bag limit); a delivered parcel does not come back the same day;
- correct point: one confetti burst + one sound (`DeliveryFeedback`) above the parcel's address cell;
  wrong point: no effects or events, bag and score unchanged — the only information is a Console log;
- `EventChannelSO` channels (assets) outlive the scene: every listener subscribes in `OnEnable` and
  unsubscribes in `OnDisable`, so re-entering the scene keeps the same number of subscriptions and
  one event gives one reaction;
- build entry scene: the first enabled scene in `ProjectSettings/EditorBuildSettings.asset` is
  `Playground.unity`, the same scene `MobileBuild.BuildAndroid` builds (`ScenePath`), and the
  manifest GUID matches the scene's `.meta`.

- briefing and summary screens: a tap is ignored for 0.75 s after they appear (Enter is not),
  movement is locked on both; the summary report (delivered/undelivered/left in bag, score
  breakdown that adds up to the score, stars, new record only when beaten) and the exact screen
  texts, including Polish plural forms and the m:ss clock;
- every interaction produces an on-screen notice (pick-up, nothing new, bag full, wrong address,
  delivered);
- touch: left half = floating joystick scaled by its radius and capped at 1, released on lift or
  when the finger disappears; a second left finger does not steal it; a right-half tap gives
  exactly one interaction; the tap that closes the briefing does not also pick up parcels; a
  thumb held on the joystick when the day ends is ignored until lifted.

These tests do not replace Play Mode or a device test: there is no rendering, physics or real touch
input.

## Running the game

1. **Unity Hub → Open** this folder; it opens in `6000.3.14f1` and resolves the packages.
2. Accept enabling the **new Input System backend** when asked (the editor restarts).
3. Open `Assets/_Project/Scenes/Playground.unity` and press **Play**. To regenerate the scene and
   its assets use the menu **Listonosz → Zbuduj scenę testową**.
4. Without a phone: **Game view → Simulator** emulates touch with the mouse.

Android build and mobile testing (editor Simulator, phone checklist, CI emulator run): see
[docs/android-build.en.md](docs/android-build.en.md). The APK is signed with the Unity debug key.

### How to play

1. **Briefing** — read the goal and the stops, then tap the screen (or press Enter).
2. **Work** — walk to the post office (the building with the postal van) with the joystick on the left half of the
   screen (WASD / left stick) and tap the right half (E / gamepad A) to pick up parcels. The beacon
   and the HUD arrow point to the nearest stop; tap at the right door to deliver.
3. **End of day** — reached when every parcel is delivered or the timer hits 0:00. Parcels still in
   the bag fail. Tap (after a moment) or press Enter for the next day.

## License

All rights reserved. © 2026 Paweł Jankowicz. No use, copying, modification or distribution without written permission. See [LICENSE](LICENSE).
