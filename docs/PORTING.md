# Porting to another game

Many recent arcade titles are Unity + Mono and run on PC through TeknoParrot with BepInEx. The approach here is reusable.

## 1. Keep these files as-is
- `SdlHaptic.cs` — game-independent (spring, constant, sine, auto-stop).
- Most of `Plugin.cs` — config and mixing. Rename the GUID/name.

## 2. Find the game's force feedback entry points
Decompile `Game_Data\Managed\Assembly-CSharp.dll` with [ILSpy](https://github.com/icsharpcode/ILSpy) or [dnSpyEx](https://github.com/dnSpyEx/dnSpy) and search for:
- `Steering`, `ForceFeedback`, `FFB`, `Wheel`, `Haptic`, `Vibration`, `Rumble`, `Motion`, `Seat`;
- classes that talk to I/O boards (serial ports, `DllImport` to vendor DLLs);
- whatever TeknoParrot's own BepInEx plugin patches (open it in ILSpy too — it points straight at the interesting methods).

Arcade games usually have **one method that sends a telemetry struct every physics tick** (here `SendCarInfo`). Postfix it and read the struct with reflection.

## 3. Fill the gaps with physics
If impacts are routed to a seat or another device instead of the wheel, read the player's `Rigidbody` velocity every `FixedUpdate`-driven call and/or postfix `OnCollisionEnter`. See `GameHooks.OnPhysicsTick` and `GameHooks.OnCollision`.

## 4. Replace `GameHooks.cs`
Write the patches for the new game and fill `Telemetry`. Adjust the mixer in `Plugin.Update` to the fields you have.

## 5. Tips
- Use `[HarmonyPatch]` classes with `TargetMethod()` + `AccessTools.TypeByName` so the plugin compiles without referencing `Assembly-CSharp.dll` (and you never redistribute it).
- Use `object[] __args` in postfixes when parameter types live in the game assembly.
- Log value ranges first (`DebugStats`) and only then choose scales.
- Never block the original method (always postfix, never `return false` in a prefix) so TeknoParrot keeps working.
