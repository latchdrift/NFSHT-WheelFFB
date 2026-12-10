# Configuration reference

File: `<game>\BepInEx\config\latchdrift.nfsht.wheelffb.cfg` — created on first run. Edit it with the game closed.

Values marked *0–1* are fractions of the wheel's maximum force, then scaled by `MasterGain`.

## [General]
| Key | Default | Description |
|---|---|---|
| `Enabled` | true | Turn the plugin on/off |
| `DeviceName` | *(empty)* | Part of the wheel name (`G920`, `G29`, `T300`…). Empty = first force feedback device. If nothing matches, any FFB device is used |
| `MasterGain` | 100 | Overall strength, 0–100 (SDL haptic gain) |
| `DebugStats` | false | Logs game values every 5 s to `BepInEx\LogOutput.log` while racing |

## [Spring]
| Key | Default | Description |
|---|---|---|
| `MenuSpring` | 0.20 | Centering outside a race |
| `SpringMin` | 0.20 | Centering at standstill |
| `SpringMax` | 0.80 | Centering at top speed |

## [Lateral]
| Key | Default | Description |
|---|---|---|
| `LateralGain` | 0.60 | Cornering weight (from the game's lateral acceleration) |
| `InvertLateral` | false | Flip the cornering direction |

## [Hits] — destructible props reported by the game
| Key | Default | Description |
|---|---|---|
| `HitGain` | 1.0 | Jolt strength |
| `HitScale` | 22 | Game value that gives full strength (the game reports 11, 22, 44…) |
| `HitThreshold` | 0.05 | Ignore smaller values |
| `HitDurationMs` | 200 | Jolt duration |

## [Vibration] — drift / off-road
| Key | Default | Description |
|---|---|---|
| `VibGain` | 0.80 | Strength |
| `VibScale` | 0.25 | Game value that gives full vibration (game peaks ≈ 0.22) |
| `FrequencyOverride` | 0 | Force a frequency in Hz; 0 = the game's (30 Hz) |

## [Impacts] — cars, walls, takedowns (from physics)
| Key | Default | Description |
|---|---|---|
| `ImpactGain` | 1.0 | Directional jolt strength |
| `ImpactRumble` | 0.7 | Shake that comes with the jolt |
| `ImpactMinDv` / `ImpactMaxDv` | 0.8 / 7 | Velocity change per physics step (m/s) for zero / full strength |
| `CollisionMinSpeed` / `CollisionMaxSpeed` | 1.5 / 12 | Collision normal speed (m/s) for zero / full strength |
| `ImpactDurationMs` | 220 | Jolt duration |
| `InvertImpacts` | false | Flip the jolt side |
| `ScrapeGain` | 0.35 | Rumble while scraping walls or cars |

## [Jumps]
| Key | Default | Description |
|---|---|---|
| `LandGain` | 1.0 | Landing thump strength |
| `LandMinDv` / `LandMaxDv` | 1 / 7 | Upward velocity change (m/s) for zero / full strength |
| `LandDurationMs` | 250 | Thump duration |
| `AirSpring` | 0.3 | Spring multiplier while airborne (light wheel) |

## Tuning tips

1. Set `DebugStats = true`, race, and look at the `stats:` lines in `BepInEx\LogOutput.log`.
2. Too weak overall → check your wheel software (G HUB / Logitech Profiler / Thrustmaster Control Panel) strength first, then `MasterGain`.
3. Impacts firing on small bumps → raise `ImpactMinDv`. Big crashes feel the same as small ones → raise `ImpactMaxDv`.
4. Gear-driven wheels (G29/G920) rattle with strong sine effects; lower `ImpactRumble` / `VibGain` if it is too noisy.
