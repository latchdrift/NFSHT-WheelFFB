# Troubleshooting

Always check `<game>\BepInEx\LogOutput.log` first. A healthy start looks like:

```
[Info   :NFSHT Wheel FFB] Patched: P_SendCarInfo
...
[Info   :NFSHT Wheel FFB] SDL 2.28.5
[Info   :NFSHT Wheel FFB] Joystick 0: Logitech G HUB G920 Driving Force Racing Wheel USB
[Info   :NFSHT Wheel FFB] Opened: Logitech G HUB G920 Driving Force Racing Wheel USB caps=0xD7FB effects=128
[Info   :NFSHT Wheel FFB] Force feedback ready (attempt 1)
```

## "Failed loading SDL3 library"
The `SDL2.dll` in the game folder is TeknoParrot's *sdl2-compat* shim (from `FFBBlaster\x64`). Replace it with the `SDL2.dll` from this release (official SDL 2.28.5 x64). The `SDL3.dll` is then not needed.

## No force at all
- Log says `Wheel not available, retrying…` → another program holds the wheel exclusively, or `DeviceName` does not match. Leave `DeviceName` empty and check the `Joystick N:` lines.
- Log says `Opened` but nothing is felt → make sure TeknoParrot's **FFB Blaster** and the profile **Force Feedback** option are both off; check the wheel software strength.
- `HapticOpenFromJoystick… Resetting device` → close other FFB tools (FFB Arcade Plugin GUI, sim racing utilities) and restart the game.

## Wheel keeps vibrating after closing the game
Fixed in 1.0.0 (effects are finite and re-triggered). If it happens with an older build, unplug and replug the wheel (with the game closed).

## Inputs freeze / wheel stops responding
Do not change the wheel software settings or replug the wheel while the game is running: the game keeps a stale handle. Close the game first.

## Wrong direction
Use `InvertLateral` (cornering) and/or `InvertImpacts` (crashes).

## Reporting a bug
Open an issue with: wheel model and software version, `LogOutput.log` with `DebugStats = true`, and what you expected to feel.
