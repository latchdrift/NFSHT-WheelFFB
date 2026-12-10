# NFSHT Wheel FFB

Force feedback for Need for Speed Heat Takedown (the 2023 Adrenaline arcade) on PC steering wheels, running through TeknoParrot. Free and open source.

[Leer en español](README.es.md)

## Why this exists

I play arcade racers at home on a Logitech G920. Heat Takedown runs great in TeknoParrot, but the only force feedback option for it is behind the paid FFB Blaster membership, and without it the wheel is dead. So I spent a few nights digging into the game and wrote my own plugin.

Along the way I found out the original cabinet only sends a few things to the wheel (hits on cones and barriers, jump landings, drift vibration). Crashes against other cars and walls go to the pneumatic seat instead. Since most of us don't have a moving seat at home, the plugin also reads the car physics directly, so you feel those crashes in the wheel too.

## What you feel

- Centering that gets heavier the faster you go
- Weight in the corners
- A jolt to the side when you hit a car or a wall, or when someone rams you, scaled by how hard the hit was
- Hits on props (cones, barriers) as reported by the game
- The wheel goes light in the air and you get a thump when you land
- Rumble while scraping walls or cars
- Drift and off-road vibration using the game's own values

## What you need

- Need for Speed Heat Takedown running in TeknoParrot. The TeknoParrot build already comes with BepInEx 5, which is what the plugin uses.
- A force feedback wheel that works with DirectInput. I tested it on my G920 with G HUB. Other wheels (G29, G923, Thrustmaster, Fanatec...) should work, but I can't test them myself, so please tell me how it goes.
- Windows 64 bit.

## Install

1. Grab the zip from [Releases](../../releases).
2. Extract everything into the game folder, the one with `Game.exe`. You should end up with `SDL2.dll` next to `Game.exe` and `NFSHT.WheelFFB.dll` inside `BepInEx\plugins`.
3. In TeknoParrot, open Game Settings for this game and make sure FFB Blaster and Force Feedback are both OFF. Otherwise two things fight over the wheel.
4. Play.

If you already copied `SDL2.dll` and `SDL3.dll` from TeknoParrot's `FFBBlaster\x64` folder, replace the `SDL2.dll` with the one in the zip. That one from TeknoParrot is a compatibility shim that needs SDL3 and it never drove my wheel properly (more in [Troubleshooting](docs/TROUBLESHOOTING.md)).

## Tuning

After the first run you get `BepInEx\config\latchdrift.nfsht.wheelffb.cfg`. Edit it with the game closed. The defaults are what felt right on my G920. The ones you'll probably touch first:

- `MasterGain` (0 to 100) for overall strength
- `ImpactGain` for crashes and `LandGain` for jumps
- `LateralGain` for the weight in corners
- `InvertLateral` / `InvertImpacts` if something pulls the wrong way on your wheel
- `DeviceName` if you have more than one FFB device connected, for example `G29`

Everything else is explained in [docs/CONFIGURATION.md](docs/CONFIGURATION.md). If you set `DebugStats = true`, the plugin writes the raw game values to `BepInEx\LogOutput.log` every few seconds, which helps a lot when tuning.

## Building it yourself

You need the .NET SDK and a copy of the game with BepInEx. No NuGet packages, it compiles against the game's own DLLs:

```
cd src
dotnet build -c Release -p:GameDir="D:\Games\NFS Heat Takedown"
```

The DLL ends up in `src\bin\Release`.

## Porting it to other games

I tried to keep the NFS specific stuff in one file (`src/GameHooks.cs`). The SDL2 part (`src/SdlHaptic.cs`) doesn't know anything about the game, so it should be reusable for other Unity arcade racers. I wrote down how it works and what I learned in [docs/HOW_IT_WORKS.md](docs/HOW_IT_WORKS.md) and [docs/PORTING.md](docs/PORTING.md). If you port it to something else, I'd love to hear about it.

## Thanks

To Boomslang and everyone behind the [FFB Arcade Plugin](https://github.com/Boomslangnz/FFBArcadePlugin). Seeing it work on Mario Kart DX is what made me try this. Also [SDL](https://www.libsdl.org/), [BepInEx](https://github.com/BepInEx/BepInEx) and [Harmony](https://github.com/pardeike/Harmony).

## The boring part

This is a fan project with no commercial purpose. It's not affiliated with Electronic Arts, Adrenaline Amusements or TeknoParrot. There's no game code or assets in here, the plugin only talks to the game while it runs, so you need your own copy of the game.

MIT license, see [LICENSE](LICENSE).
