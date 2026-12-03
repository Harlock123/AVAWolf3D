# AVA Wolf 3D

[![Build](https://github.com/Harlock123/AVAWolf3D/actions/workflows/build.yml/badge.svg)](https://github.com/Harlock123/AVAWolf3D/actions/workflows/build.yml)

A first-person castle shooter in the style of the 1992 classic Wolfenstein 3D, in C# on .NET 10 and Avalonia 12,
drawn by a software ray caster. Caught at last, the agent from AVA Wolf Castle wakes in the cells under the
Baron's castle. Break out with a knife and a pistol, and fight up nine floors of sentries, hounds, Iron Guards and
officers. Find the keys, push the walls that give, and take the treasure. Reach each lift up, and settle with the
Baron at the top.

## Features

- **A ray caster written for the game.** The walls are cast a screen column at a time (the grid DDA walk). The
  ceiling and floor are flat colours, as they were then. Sprites are drawn back to front and clipped against each
  column's wall depth. It all goes into a pixel buffer that's shown through a bitmap, its pixels left sharp.
- **Nine floors of Wolf Castle**, each with its own look:
  - **The cells**: blue stone, barred cells and moss.
  - **The guardrooms** and **the Baron's quarters**: grey stone, the castle's banners and torches.
  - **The kitchens** and **the barracks**: red brick, painted shields and plaster.
  - **The great hall** and **the library**: oak panelling, the Baron's portrait and bookshelves.
  - **The armoury**: iron plate, gun racks and grilles.
  - **The Baron's hall**, laid out by hand, where he waits with his guard.

  The first eight are built from a fixed seed each, so they're the same every game. Rooms are split off one
  another, with doors between them and a few loops. Each floor has a locked wing or two: a silver door, a gold door
  to the lift, and the keys somewhere behind you. Every floor also has secret rooms, and furniture, treasure and
  supplies.
- **Secret push walls.** Some walls give when you push them: one slides back two squares into a hidden room of
  treasure, supplies and sometimes a medal or a gun. They look like every other wall.
- **Guards at their posts**, drawn from the front, back or side, whichever way they face:
  - They see only what's in front of them.
  - Some stand watch, and some walk a beat and turn about at the end of it.
  - A gunshot carries through open floor and open doors, and a shut door stops it. The knife makes no sound.
  - Once roused, they hunt you down the corridors, opening doors as they come, and stop to aim and fire.
- **Four kinds of guard, and the Baron**:
  - The **sentry** in grey with a rifle.
  - The **hound**, fast, which bites.
  - The **Iron Guard** in black, who fires in bursts and drops his machine gun.
  - The **officer** in white, quick on the trigger.
  - **The Baron**, in armour, with a rotary gun and the gold key.
- **Four weapons**: the **knife** (silent, no ammunition), the **pistol**, the **machine gun** and the **rotary gun**
  (hold to fire both). All the guns share one supply of rounds.
- **Things to find**: hot meals and first-aid kits, clips of rounds (guards drop half a clip), candlesticks, goblets,
  caskets of jewels and crowns, the keys and the guns. A **medal** is an extra life, full health and 25 rounds.
- **The face in the status bar** glances about. It looks toward the last shot, takes more of a battering as your
  health falls, and grins at a new gun.
- **Four difficulties**: **Recruit**, **Agent**, **Commando** and **Iron Nerve**. The harder ones bring more
  guards, who react sooner and hit harder.
- **Scoring**:
  - Treasure and guards.
  - At each lift, a tally of the guards downed, the secrets found and the treasure taken, each as a percentage.
    100% of any of them earns a 5,000 bonus, and every second under par earns 25 more.
  - Three lives, and an extra one every 40,000 points.
  - Dying starts the floor again with a knife, a pistol and 8 rounds.
- **A top-ten high-score table** with arcade-style initials entry.
- **A demonstration** after the title has been left alone: the game plays itself through the first floor.
- **Keyboard or gamepad**, **any window size** (the 4:3 screen scales to fit), and **Ctrl+S** for a screenshot.
- **Synthesised sound**: every gun, door, push wall and pickup, each guard's alarm, and three tunes of its own.

## Screenshots

| Title | Difficulty | The floor card |
|:-----:|:----------:|:--------------:|
| ![Title](Images/AVAWolf3D-title.png) | ![Difficulty](Images/AVAWolf3D-skill.png) | ![Intro](Images/AVAWolf3D-intro.png) |
| A slow look round the Baron's hall. | Four ways in. | Each floor begins with its name. |

| The cells | The great hall | The armoury |
|:---------:|:--------------:|:-----------:|
| ![Cells](Images/AVAWolf3D-cells.png) | ![Hall](Images/AVAWolf3D-hall.png) | ![Armoury](Images/AVAWolf3D-armoury.png) |
| A sentry by the barred cells. | An officer in the panelled hall. | Iron Guards and the suits of armour. |

| A firefight | On his beat | A secret |
|:-----------:|:-----------:|:--------:|
| ![Firefight](Images/AVAWolf3D-firefight.png) | ![Beat](Images/AVAWolf3D-beat.png) | ![Secret](Images/AVAWolf3D-secret.png) |
| A sentry fires as you do. | An Iron Guard seen from the side, unaware. | A push wall sliding back. |

| The Baron | The tally | High scores |
|:---------:|:---------:|:-----------:|
| ![Baron](Images/AVAWolf3D-baron.png) | ![Tally](Images/AVAWolf3D-tally.png) | ![High scores](Images/AVAWolf3D-high-scores.png) |
| The rotary gun against the rotary gun. | Guards, secrets, treasure and time. | The top ten. |

The screenshots are made by the tests, which play the game in a real (headless) window; see [Tests](#tests).

## Download and run

Ready-to-run builds for Windows, macOS and Linux, on both Intel/AMD and ARM, are on the
[Releases page](https://github.com/Harlock123/AVAWolf3D/releases). **Latest build** is rebuilt on every push to
`main`. Each download is one self-contained executable: no .NET install is needed.

| Platform | Archive |
|---|---|
| Windows | `AVAWolf3D-win-x64.zip`, `AVAWolf3D-win-x86.zip`, `AVAWolf3D-win-arm64.zip` |
| macOS | `AVAWolf3D-osx-arm64.tar.gz` (Apple silicon), `AVAWolf3D-osx-x64.tar.gz` (Intel) |
| Linux | `AVAWolf3D-linux-x64.tar.gz`, `AVAWolf3D-linux-arm64.tar.gz`, `AVAWolf3D-linux-arm.tar.gz` |

```bash
tar -xzf AVAWolf3D-linux-x64.tar.gz     # or linux-arm64, linux-arm, osx-arm64, osx-x64
./AVAWolf3D
```

On Windows, unzip and run `AVAWolf3D.exe`. On macOS, if Gatekeeper refuses to open it, run
`xattr -d com.apple.quarantine AVAWolf3D` once. Run with `--no-audio` for silence.

**Sound** comes through OpenAL Soft, built in for every platform. In a virtual machine the game detects it and uses
a larger audio buffer, so the sound doesn't break up.

**Gamepads** use SDL2, which is bundled for Windows, macOS and Intel/AMD Linux. ARM Linux builds need it installed;
without it the keyboard still works:

```bash
sudo apt install libsdl2-dev            # Debian / Ubuntu / Raspberry Pi OS
sudo pacman -S --needed sdl2-compat     # Arch / Omarchy
```

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Start | Enter | Start |
| Choose the difficulty | Up and down, then Enter | Left stick or D-pad, then Start |
| Walk forward and back | Up and down, or W and S | Left stick up and down, or D-pad |
| Turn | Left and right | Right stick, or D-pad left and right |
| Step aside | A and D | Left stick left and right |
| Run | Shift (held) | Left trigger |
| Fire | Ctrl or F | Right trigger or X |
| Open a door, push a wall, pull the lift's lever | Space or E | A |
| Choose a weapon | 1 to 4; Q and Tab step through them | Shoulder buttons |
| Pause | P or Esc | Start |
| Sound on/off | M | |
| Screenshot | Ctrl+S (to your Pictures folder) | |

On the high-score table, type your initials, or use up/down and Space, then Enter.

## The rules

| Guard | Health | Speed | Attack | Points |
|-------|-------:|------:|--------|-------:|
| Sentry | 25 | 1.5 | one rifle shot | 100 |
| Hound | 15 | 3.2 | a bite, close up | 200 |
| Iron Guard | 50 | 1.7 | bursts of three | 500 |
| Officer | 50 | 2.3 | one quick shot | 400 |
| The Baron | 510 to 890 | 1.15 | bursts of five | 5,000 |

Speeds are in squares a second; you walk at 3.4 and run at 5.6. The Baron is tougher at each difficulty.

- **Seeing**: a guard at his post sees the half of the world in front of him, up to 20 squares, and anything
  within arm's reach. Once roused he sees all round.
- **Hearing**: every gunshot rouses each guard it can reach through open floor and open doors. The knife is silent.
- **Hits**: a guard's chance to hit falls with distance, and is lower while you run. A guard caught unaware by a shot
  takes more damage.
- **Push walls**: Use on a wall that gives, and it slides away from you, two squares at most, if nothing is in the
  way. Each one counts as a secret in the tally.
- **Keys**: the silver key opens the silver door into a locked wing, which holds the gold key. The gold key opens the
  door to the lift. On the last floor the Baron carries the gold key.

## Tests

`dotnet test` runs them all headless. The gameplay tests check the following:

- That every floor is closed and well formed, with one start, a lift, properly hung doors and push walls, and a key
  for every lock. That the floors come out the same every time and each has its secrets. That every open square of
  every floor can be walked to, and nothing worth having is out of reach.
- The ray caster: distances to walls, doors stopping a ray when shut and letting it through when open, and a push
  wall stopping a ray wherever it has slid to.
- Movement: walls stop you, and you slide along them.
- Doors open and shut again, and the gold door needs its key.
- A push wall slides back two squares, counts as a secret, leaves the room open, and won't move into something in
  the way.
- Every kind of pickup, and a medal's extra life.
- The guards:
  - They see in front and not behind or through walls.
  - A sentry wakes and shoots.
  - A shot rouses those in earshot, but not through a shut door.
  - The knife is silent.
  - A guard on his beat walks it and turns about.
  - The pistol drops a sentry, who leaves half a clip, and an Iron Guard leaves his machine gun.
  - A hound runs you down.
  - Harder difficulties bring more guards, and the Baron drops the gold key.
- The difficulty menu, the lift and its tally, a perfect floor's bonuses, losing lives and the game, and the
  high-score table.
- That the keys walk, turn, step, fire and use the right way, through the real key handler.
- That **every floor can be finished at the hardest difficulty**: the demonstration's player plays each one from the
  start to the lift.
- That the renderer draws walls at their distance and hides guards behind them, and that a guard is drawn from the
  side he shows you.
- That the demonstration hands over to the high scores.

The screenshot tests draw the README's pictures (`WOLF3D_SHOTS=$PWD/Images dotnet test tests/AVAWolf3D.Tests
--filter ScreenshotTests`). `WOLF3D_BALANCE=1 dotnet test --filter BalanceProbe --logger "console;verbosity=detailed"`
has the demonstration's player play every floor for real at each difficulty, as a rough guide to how hard it is.

## Building

```bash
dotnet build AVAWolf3D.slnx
dotnet test AVAWolf3D.slnx                 # headless: no window opens
dotnet run --project src/AVAWolf3D
```

Needs the .NET 10 SDK. The sounds and music are made by `tools/make_sounds.py` (standard-library Python):
`python3 tools/make_sounds.py` rewrites `src/AVAWolf3D/Sounds`.

## Project structure

```
AVAWolf3D/
├── AVAWolf3D.slnx
├── src/AVAWolf3D/
│   ├── Engine/
│   │   ├── GameEngine.cs        # States, the difficulty, floors, lives, the tally, scoring
│   │   ├── World.cs             # A floor in play: the map, doors, push walls, things, guards, the player
│   │   ├── Castle.cs            # The floor generator, and the Baron's hall by hand
│   │   ├── Raycaster.cs         # The grid ray walk, doors and push walls included; line of sight
│   │   ├── Autopilot.cs         # The player that plays itself, for the demonstration
│   │   ├── HighScoreTable.cs, InitialsEntry.cs
│   │   ├── InputHandler.cs, ControllerManager.cs  # Keys and an SDL2 gamepad
│   │   └── SoundManager.cs      # Effects and music through OpenAL
│   ├── Render/
│   │   ├── Renderer.cs          # The view into a pixel buffer: ceiling, floor, walls, sprites
│   │   └── Art*.cs              # Every texture and sprite, drawn in code
│   ├── Audio/                   # The OpenAL engine (from the author's AVABand)
│   ├── Views/GameCanvas*.cs     # The view through a bitmap, the weapon, the status bar, the face, the screens
│   └── Sounds/                  # The synthesised effects and tunes
├── tests/AVAWolf3D.Tests/       # Gameplay, screenshot and balance tests
├── tools/make_sounds.py
└── Images/                      # Screenshots
```

## About and licence

AVA Wolf 3D © 2026 Lonnie Watson, under the [MIT License](LICENSE). An original game in the style of the 1992
first-person shooter. Its castle, guards, the Baron, graphics, sounds, music and code are its own, and its engine
began as the author's [AVA Deep Vault](https://github.com/Harlock123/AVADeepVault). The VT323 font is © 2011 The
VT323 Project Authors, under the SIL Open Font License (`src/AVAWolf3D/Assets/Fonts/VT323-OFL.txt`).
