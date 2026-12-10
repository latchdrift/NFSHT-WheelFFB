# Changelog

## 1.0.0 — 2026-12-10
First public release.
- Centering spring scaled by speed, cornering weight from the game's lateral acceleration.
- Directional jolts for destructible props (game telemetry) and for car / wall / takedown impacts (car physics).
- Landing thump and light wheel while airborne.
- Scrape rumble on wall / car contact; drift and off-road vibration from the game.
- Opens the wheel via `SDL_JoystickOpen` + `SDL_HapticOpenFromJoystick`, retries while the game boots.
- Finite, re-triggered effects so the wheel never stays stuck if the game is killed.
- All strengths and thresholds configurable through BepInEx config.
