# NFSHT Wheel FFB

**Free force feedback for *Need for Speed Heat Takedown* (Adrenaline arcade, 2023) on PC steering wheels.**

A small BepInEx plugin that reads the game's own steering telemetry *and* the car's physics, and turns them into force feedback on any DirectInput force feedback wheel through SDL2. No paid membership, no extra launcher.

[Leer en español](README.es.md)

---

## What you feel

| Situation | Effect |
|---|---|
| Driving | Centering spring that gets heavier with speed |
| Cornering | Weight pulling against the turn (lateral G) |
| Car-to-car hits, wall hits, getting rammed | Directional jolt + shake, scaled by impact strength |
| Destructible props (cones, barriers) | Jolt reported by the game itself |
| Jumps and ramps | Light wheel while airborne, thump on landing |
| Scraping walls or cars | Rumble while in contact |
| Drifting / off-road | Vibration driven by the game's own values |

> The original cabinet only sends prop hits, landings and drift vibration to the wheel; car and wall impacts go to the pneumatic seat. This plugin reads the car's physics directly so those impacts reach your wheel too.

## Requirements

- *Need for Speed Heat Takedown* running through **TeknoParrot** (the TeknoParrot build already ships **BepInEx 5.x**, which this plugin uses).
- A force feedback wheel that works with DirectInput. Tested on **Logitech G920** (G HUB). Other wheels (G29, G923, Thrustmaster, Fanatec…) should work but are untested — reports welcome.
- Windows x64.

## Install

1. Download the latest zip from [Releases](../../releases).
2. Extract it into the **game folder** (the one with `Game.exe`). You should end up with:
   ```
   <game>\SDL2.dll
   <game>\BepInEx\plugins\NFSHT.WheelFFB.dll
   ```
   If the folder already has an `SDL2.dll` and an `SDL3.dll` copied from TeknoParrot's `FFBBlaster\x64`, replace `SDL2.dll` with the one from this release (see [Troubleshooting](docs/TROUBLESHOOTING.md#failed-loading-sdl3-library)).
3. In TeknoParrot → *Game Settings* for this game: keep **FFB Blaster disabled** and the profile's **Force Feedback** option **off**. This plugin replaces both.
4. Play. The first run creates `BepInEx\config\latchdrift.nfsht.wheelffb.cfg`.

## Configure

All settings live in `BepInEx\config\latchdrift.nfsht.wheelffb.cfg` (edit with the game closed). The ones most people touch:

| Setting | Default | What it does |
|---|---|---|
| `MasterGain` | 100 | Overall strength (0–100) |
| `DeviceName` | *(empty)* | Part of the wheel's name, e.g. `G920`. Empty = first FFB device |
| `SpringMin` / `SpringMax` | 0.2 / 0.8 | Centering at standstill / top speed |
| `LateralGain` | 0.6 | Cornering weight |
| `ImpactGain` | 1.0 | Car / wall impact jolt |
| `LandGain` | 1.0 | Landing thump |
| `VibGain` | 0.8 | Drift / off-road vibration |
| `InvertLateral`, `InvertImpacts` | false | Flip direction if your wheel feels backwards |

Full list: [docs/CONFIGURATION.md](docs/CONFIGURATION.md).

## Build from source

Requires the [.NET SDK](https://dotnet.microsoft.com/download) (any recent version) and a copy of the game with BepInEx. No NuGet packages are needed: the project compiles against the game's own assemblies.

```bat
cd src
dotnet build -c Release -p:GameDir="D:\Games\NFS Heat Takedown"
```

The DLL lands in `src\bin\Release\NFSHT.WheelFFB.dll`. Copy it to `<game>\BepInEx\plugins\`.

## How it works / adapting it

- [docs/HOW_IT_WORKS.md](docs/HOW_IT_WORKS.md) — hooks, data sources, effect mixing and the SDL2 pitfalls we hit.
- [docs/PORTING.md](docs/PORTING.md) — how to reuse this for another Unity arcade game.

The code is split so the game-specific part is isolated:

| File | Role |
|---|---|
| `src/GameHooks.cs` | Harmony patches and telemetry extraction (**the only NFS-specific file**) |
| `src/Telemetry.cs` | Shared state between hooks and the mixer |
| `src/Plugin.cs` | BepInEx entry point, config, effect mixing at 60 Hz |
| `src/SdlHaptic.cs` | Game-independent SDL2 haptic wrapper (spring, constant, sine) |

## Credits

- [FFB Arcade Plugin](https://github.com/Boomslangnz/FFBArcadePlugin) by Boomslangnz & co. — the inspiration and proof that SDL2 is the right tool for wheels.
- [SDL](https://www.libsdl.org/) (zlib license), [BepInEx](https://github.com/BepInEx/BepInEx), [Harmony](https://github.com/pardeike/Harmony).

## Disclaimer

Fan-made, non-commercial project. Not affiliated with or endorsed by Electronic Arts, Adrenaline Amusements, or TeknoParrot. This repository contains **no game code or assets**; it only interacts with the game at runtime. You need your own legally obtained copy of the game.

## License

[MIT](LICENSE)
