# AGENTS.md

Notes for anyone, human or AI agent, changing this code. `README.md` covers playing the game, its controls and
what the tests check; this file covers how the code is put together and the rules that keep it working.

## What this is

A first-person castle shooter in C# on .NET 10 and Avalonia 12, in the style of Wolfenstein 3D: nine floors of a
castle, its guards, keys, doors, secret push walls and treasure, and the Baron at the top. An original game in the
genre: its castle, guards and look are its own. The engine began as the author's AVA Deep Vault. The 3D view is a
software ray caster that writes a pixel buffer, shown through a `WriteableBitmap`; the weapon, the status bar and
its face are drawn with Avalonia's `DrawingContext`. Every texture and sprite is drawn in code (`Render/Art*.cs`),
and the sounds and music are synthesised by `tools/make_sounds.py`. One self-contained executable per platform
(Windows, macOS and Linux, x64 and ARM).

## Commands

```bash
dotnet build AVAWolf3D.slnx                 # the SDK version is in global.json (10.0.400 or later)
dotnet test AVAWolf3D.slnx                  # every test runs headless: no window opens
dotnet run --project src/AVAWolf3D          # play it; --no-audio for silence
WOLF3D_SHOTS=$PWD/Images dotnet test tests/AVAWolf3D.Tests --filter ScreenshotTests   # refresh the README's pictures
WOLF3D_BALANCE=1 dotnet test tests/AVAWolf3D.Tests --filter BalanceProbe --logger "console;verbosity=detailed"
python3 tools/make_sounds.py                # rebuild src/AVAWolf3D/Sounds (standard-library Python only)
```

`Directory.Build.props` sets `TreatWarningsAsErrors`, nullable reference types and implicit usings for every
project: a warning fails the build, so keep it at zero.

## Layout

- `src/AVAWolf3D/Engine/`: the game, with no Avalonia drawing in it.
  - `GameEngine.cs` runs the states (title, difficulty, demonstration, play, high scores), the floors in order,
    lives (and medals), the tally at each lift and the fixed-step loop.
  - `World.cs` is a floor in play: `Map` (the grid, its `Door`s and `PushWall`s), the `Thing`s lying about, the
    `Enemy` guards and their thinking, and the `Player`. It moves the player, fires the guns, works the doors, push
    walls and pickups, and keeps a walking-distance field from the player that roused guards follow. Gunshots
    flood a separate field through open floor and open doors to find who hears them.
  - `Castle.cs` holds the nine floors. `Generate` builds floors 1 to 8 from fixed seeds: a BSP split into rooms,
    a random spanning tree of doors from the start, the deepest dead end as the lift room behind the gold door, a
    silver-locked wing holding the gold key, dead ends turned into secret rooms behind push walls, a few extra
    doors only within a region, then furniture, things and guard posts. `BaronsHall` lays out the last floor by
    hand. A floor is a `LevelPlan`: map rows (legend on the record), `Item`s and `Post`s.
  - `Raycaster.cs` walks a ray across the grid, through the open part of doors and against push walls where they
    have slid to, and answers line of sight.
  - `Autopilot.cs` plays through `Controls` like a person: the demonstration, the test that every floor can be
    finished, and the balance probe.
  - `InputHandler.cs` (keys) and `ControllerManager.cs` (an SDL2 gamepad) produce `Controls`.
  - `HighScoreTable.cs`, `InitialsEntry.cs` and `SoundManager.cs` do what their names say.
- `src/AVAWolf3D/Render/`: pure pixel work, no Avalonia. `Renderer` draws the view into a 512x320 buffer; `Art`
  (helpers), `Art.Walls` (five looks of three walls, the doors, the lift) and `Art.Sprites` (things, guards in
  front, back and side views, the Baron) make every 64x64 picture. `Art.FrameOf` picks a guard's frame and flip
  from what he's doing and which way he faces.
- `src/AVAWolf3D/Views/`: `GameCanvas` (split over partial files) shows the view and draws the 1024x768 frame,
  scaled to the window, and runs the 60 Hz timer. `GameCanvas.Draw.cs` copies the view into the bitmap and draws the
  weapon and the face; `GameCanvas.Screens.cs` the status bar and the screens.
- `src/AVAWolf3D/Audio/`: the OpenAL Soft audio engine, shared with the author's other AVA games.
- `tests/AVAWolf3D.Tests/`: xUnit v3 with `Avalonia.Headless.XUnit`: gameplay tests (most on a small hand-drawn
  test floor), screenshot tests that draw the game in a headless window, and the balance probe.
- `tools/make_sounds.py` writes the sounds.

## Rules that keep it working

- **Fixed steps.** `GameEngine.Update` turns frame time into fixed 1/60 s steps, and `World.Tick` advances the
  floor by one. Everything random (the guards' aim, damage, waking) comes from the seeded `Random` the world is
  given, so tests are repeatable.
- **Fixed floors.** `Castle.Floor(i)` always gives the same floor: its seed is fixed and `Generate` uses only its
  own `Random`. If a seed can't make a sound floor (no wall for the lift, no room for a key), `Generate` tries the next.
- **Space.** The map is unit squares, `x` across and `y` down the rows. An angle of 0 faces +x and angles grow
  clockwise as seen on the map (toward +y), so turning right adds to the angle. The camera plane is the facing
  turned a quarter right, times `Renderer.Plane`.
- **Up means forward.** `Controls.Move` is +1 forward, `Turn` +1 right, `Strafe` +1 right. On the difficulty menu,
  up (+1) moves up the list. Test controls through `InputHandler`, not by building `Controls` alone.
  `Controls.Select` is 1 to 4, and 0 means no choice, because a `default` `Controls` must change nothing.
- **One ray walk.** Drawing, line of sight and the guns all use `Raycaster.Cast`. A door is a panel across the
  middle of its square and slides open sideways (`Door.Open`, 0 to 1); keep `Map.Solid` and `DoorHit` agreeing
  about what's open. A moving push wall marks both squares it spans as `Cell.Push`, each mapped to it in the map's
  push table; when it stops it becomes the wall it looks like.
- **Every floor can be finished.** A test has the `Autopilot` play each floor to its lift at the hardest difficulty.
  The generator must keep: every lock's key outside the door it opens, no key in a secret room, no loop door
  across a region's boundary, and the squares a push wall slides into clear. Furniture goes in only where every
  square stays reachable.
- **Pure renderer.** `Render/` and `Engine/` never touch Avalonia; `Views/` only reads the game and draws it.
- **Engine first, drawing second.** Gameplay belongs in `Engine/`, where tests can reach it without a window.
- **Input goes through `InputHandler`.** Keys and the gamepad stick must agree, and up must mean up.
- **SDL under one lock.** `ControllerManager` starts, polls and stops SDL only inside `lock (Sdl)`. The tests
  create many handlers in parallel, and unlocked SDL calls corrupt its heap.
- **Audio.** OpenAL Soft through Silk.NET. `Directory.Build.targets` swaps in the official Windows `soft_oal.dll`
  from `Audio/native/`, which needs no Visual C++ runtime. In a virtual machine `OpenAlConfig` writes a larger
  mixing period to `ALSOFT_CONF` so the sound doesn't break up. Every `Sfx` needs a WAV of the same name.
- **Tests never touch the player's files.** High scores live in the app-data folder
  (`SpecialFolder.ApplicationData`, `AVAWolf3D`); tests load the table from a fresh temporary folder and run with
  `Silent = true`.
- **Line endings.** The sources are LF; `app.manifest` is CRLF. Keep each file's existing line endings so diffs
  show only real changes.

## Making a change

- Add or update tests with every gameplay change. `dotnet test` must pass, with no warnings.
- If the change shows on screen, refresh the screenshots with the command above, and look at them.
- If it changes how hard the game is, run the balance probe before and after.
- Update `README.md` (features, controls, the rules, the test list) to match.
- New sounds go into `tools/make_sounds.py`, not as hand-edited WAV files.

## CI and releases

`.github/workflows/build.yml` builds and tests every push and pull request. It then publishes self-contained
single-file builds for win-x64/x86/arm64, linux-x64/arm64/arm and osx-x64/arm64, kept as workflow artifacts.
Only pushes to `main` replace the assets of the `latest` pre-release, and a `v*` tag makes a proper release.
A release also asks the portfolio site to rebuild, if the `SITE_REFRESH_TOKEN` secret is set.
