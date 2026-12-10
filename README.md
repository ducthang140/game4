# Trail Tile

A cozy grid puzzle for phones, made with Unity. Walk a single trail from **START** to **FINISH** without
crossing your own path. Bend through pipes, ride teleport pads, and collect every gem on the way.

<p align="center">
  <img src="Branding/preview_start_tile.png" alt="Trail Tile gameplay: a 6×5 board with START, FINISH, gems, walls, pipes and rotators, the D-pad and the gadget bar" width="320">
</p>

## How to play

Move with the D-pad (or the arrow keys / WASD on a keyboard). Every step adds a tile to your trail, and the trail
can never cross itself. To undo, step back the way you came. The stage is cleared as soon as you reach
**FINISH**, but a *perfect* clear also collects every gem.

| Tile | What it does |
| --- | --- |
| **Start / Finish** | Where the trail begins and ends. |
| **Gem** | A reward. Each one collected pays coins at the end of the stage. |
| **Wall** (✕) | Cannot be entered. |
| **Pipe** | A straight or corner piece: you can only enter and leave through its openings. |
| **Rotator** (↻) | Stepping on it turns every pipe you haven't walked yet a quarter turn clockwise. |
| **Teleport pad** | Entering one moves you to its matching pad. |

### Gadgets

Each gadget has limited uses. You can win more with coins or a rewarded ad.

| Gadget | Unlocks after | Effect |
| --- | --- | --- |
| **Claim** | Start | Collect a gem without walking to it. |
| **Teleport** | 10 stages | Place a linked pair of pads on two empty tiles. |
| **Clear** | 20 stages | Turn a wall, pipe, rotator or pad into an empty tile. |

Gadgets only ever change tiles that are not on your trail, so the moves you've made so far always stay valid.

## Features

- **Campaign:** 500 pre-baked stages, every one checked by a solver to be solvable.
- **Daily stage:** one fixed stage for each of the 366 calendar dates. It resets at 03:00 UTC+7 and runs on a 7-day
  easy → hard rhythm, with a streak counter.
- **Economy:** 1 coin per gem, multiplied by your streak of perfect clears (up to ×5). Coins buy gadget
  uses in the shop.
- **Feel:** a tile wave when a stage starts, a cascade along the trail on a clear, sound effects, music,
  and haptics (graded pulses on Android). Volumes and vibration are in Settings.

## Project layout

```
Assets/
  Scenes/Game.unity            the only scene
  _Game/
    Scripts/Core/              pure game logic: rules, solver, stage generator/curator, economy, daily schedule
    Scripts/Runtime/           Unity views and services: board, HUD, menu, popups, audio, haptics, ads stub
    Scripts/Editor/            Stage Baker window
    Tests/EditMode/            NUnit tests for the rules, gadgets, generator, curator, economy and daily schedule
    Resources/StageLibrary.asset   the baked campaign and daily stages
    UI/, Audio/                sprites, fonts, theme and sound
Branding/                      app icon, title logo, sound samples
```

`GridPuzzle.Core` has no Unity UI dependencies. Gameplay and the solver both use the same `Rules.TryForward`,
so the two can never disagree about which moves are legal.

## Getting started

1. Open the project in **Unity 6000.3.14f1** (Unity 6.3).
2. Open `Assets/Scenes/Game.unity` and press Play. A portrait Game view (for example 1080×1920) looks right.
3. To regenerate stages, use **Tools → Grid Puzzle → Stage Baker**.
4. To run the tests, open **Window → General → Test Runner → EditMode**.

Editor and development builds include a test stage picker and a fake "Ad (test)" overlay. Real ads and
in-app purchases are not integrated yet.

### Save data

Progress, coins and settings are stored in Unity `PlayerPrefs`, not in the repository. Copying the project
to another machine starts with a fresh save. In the editor on Windows, the save is in the registry under
`HKCU\Software\Unity\UnityEditor\DefaultCompany\game4`.
