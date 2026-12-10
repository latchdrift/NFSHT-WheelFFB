# How it works

## Big picture

```
 Game (Unity 2018.3, Mono)                          Plugin                         Wheel
 ─────────────────────────                          ──────                         ─────
 SteeringManager.SendCarInfo(CarInfo)  ──Postfix──► Telemetry ─┐
 SteeringManager.SendForceFactor(...)  ──Postfix──►            │
 SteeringManager.EnableWheel(bool)     ──Postfix──►            ├─► Plugin.Update (60 Hz) ─► SdlHaptic ─► SDL2 ─► DirectInput
 CarController.SendPhysicToSteering()  ──Postfix──► Rigidbody Δv│     spring / constant / sine
 CarController.OnCollisionEnter/Stay   ──Postfix──► collisions ─┘
```

The arcade build talks to a proprietary steering board through `SBK.SteeringSystem.SteeringManager`. On PC that board does not exist, so TeknoParrot's own plugin (`NFSHTTPPlugin.dll`) either forwards the data to its paid FFB Blaster or lets the original (no-op) code run. We add **Harmony postfixes** on the same methods, so we always see the data no matter what TeknoParrot does, and we never block the original code.

## Data sources

### 1. `SteeringManager.SendCarInfo(SteeringTypes.CarInfo)`

Sent every physics step by `CarController.SendPhysicToSteering`. The struct (nested type `SBK.SteeringControllerLib.SteeringTypes+CarInfo`) is read through reflection:

| Field | Meaning | Range seen in play |
|---|---|---|
| `fSpeed` | speed / max speed | 0 – 1 |
| `fHitProps` | destructible-prop hit and jump landing intensity (`VibrationCollision × 1.1`, decays) | 0, 11, 22, 44… |
| `fHitSide` | lateral acceleration, clamped by the game | −50 – 50 |
| `VibrationFrequence` | vibration frequency (Hz) | 30 |
| `VibrationIntencity` | vibration intensity | 0 – ~0.22 |
| `iOffroad` | off-road flag | 0 / 1 |
| `EnableVibration` | set while drifting or off-road during a race | 0 / 1 |

### 2. `SteeringManager.SendForceFactor(force, outOfTrack, hitObstacle, differential)`

Called once at `InitSteering` with `(1, 0.5, 0.5, 1)`. `force` scales the spring.

### 3. `SteeringManager.EnableWheel(bool)`

When false (attract mode, transitions) the plugin releases all forces.

### 4. Car physics — the part the cabinet never sent to the wheel

Reading `CarController.OnCollisionEnter` in the game shows that **car-to-car (AI/CAR layers) and wall (WALL layer) impacts only drive the pneumatic seat** (`BumpSpring.ApplyForce`). Only `BaseDestructable` props and jump landings feed `VibrationCollision`, which is what reaches the wheel. To fill that gap:

- **`CarController.SendPhysicToSteering` postfix** — the instance is the local player's car. We read `CarController.RigidBody.velocity` every physics step and compute the velocity change Δv in the car's local frame:
  - lateral `Δv.x` and *backward* `Δv.z` → impact magnitude and side (forward Δv is ignored so nitro/boost does not trigger jolts);
  - upward `Δv.y` → landing magnitude;
  - values above 40 m/s per step are discarded (respawns / teleports);
  - `CarController.IsJumping` → airborne flag.
- **`CarController.OnCollisionEnter` postfix** — for collisions on WALL, CAR, AI, TAKEDOWN and CARBUMPER layers (`NFSUtils.*_LAYER`): impact speed = |relativeVelocity · contact normal|, side = which side of the car the contact point is on. Catches glancing hits that barely change velocity.
- **`CarController.OnCollisionStay` postfix** — continuous contact with those layers → scrape rumble.

## Effect mixing (`Plugin.Update`, 60 Hz)

| Output | Formula |
|---|---|
| Spring | `lerp(SpringMin, SpringMax, speed) × force`; `× AirSpring` while airborne; `+ landing × 0.5` briefly after a landing; `MenuSpring` outside races; 0 when the wheel is disabled |
| Constant | `fHitSide / 50 × LateralGain` (0 while airborne) **+** jolt (props, impacts) held for `*DurationMs` |
| Sine | max of: game vibration, impact/landing burst (45 / 70 ms period), scrape rumble (35 ms) |

Impact strength = `max(map(Δv, ImpactMinDv, ImpactMaxDv), map(collisionSpeed, CollisionMinSpeed, CollisionMaxSpeed))`.

## SDL2 layer (`SdlHaptic.cs`) and the pitfalls we hit

1. **Use a real SDL2, not `sdl2-compat`.** TeknoParrot's `FFBBlaster\x64\SDL2.dll` is the *sdl2-compat* shim, which needs `SDL3.dll` next to it ("Failed loading SDL3 library"). Even with SDL3 present it did not drive the wheel reliably. The release ships the official **SDL 2.28.5 x64** build (SHA-256 `de23db1694a3c7a4a735e7ecd3d214b2023cc2267922c6c35d30c7fc7370d677`, identical to `SDL2-2.28.5-win32-x64.zip` from libsdl-org/SDL releases).
2. **Open the wheel through the joystick API.** `SDL_HapticOpen(index)` listed the G920 three times; two entries failed with *"Haptic error Resetting device"* and the third opened but produced no force. `SDL_JoystickOpen` + `SDL_HapticOpenFromJoystick` (what FFB Arcade Plugin does) works.
3. **Effect struct offsets** are written by hand into a 96-byte buffer (see comment in `SdlHaptic.cs`). Direction is Cartesian X.
4. **No infinite effects.** Each effect lasts 300 ms and is re-triggered every 100 ms while the game runs. If TeknoParrot kills the game process, the wheel stops by itself instead of staying stuck in the last effect.
5. Opening is retried every 3 s (up to 40 times) in case the device is busy while the game boots.
6. Updates are only sent when a value changes by more than ~1% to avoid flooding the driver.
