# Revert To Stone Age

A BepInEx mod for **Nuclear Option** that models air-defense operator reaction, gun lead uncertainty, laser endurance, and missile reliability. The default `Realistic` preset uses moderate penalties; every faction is affected, including AI-controlled aircraft, ground SAMs, and ships.

**Build version:** 1.11.2. Built against Nuclear Option **0.35**. Published downloads are listed in [Releases](https://github.com/XBarni999/Revert-To-Stone-Age/releases/latest).

## What the mod changes

### Role-based air defense

Section 10 enables different gun, point-defense and area-defense behavior. Classification uses native weapon flags, nominal range and interceptor speed, so native-component modded weapons are included without a name whitelist. The defaults classify missile weapons as area defense only if range is at least 25 km AND interceptor speed is at least 1100 m/s; other missile weapons are point defense. These thresholds are a gameplay heuristic, not proof of real-world anti-ballistic capability. They can be adjusted.

- **Guns:** native traverse/elevation rates, 0.3-second Realistic reaction, 1.1x native lock time and at most 0.25-second baseline settling. Added lead uncertainty starts above 330 m/s and increases with speed, bullet flight time and transverse motion, using actual muzzle velocity. No extra lead error applies to slower targets. Native gravity, projectile flight and impact logic remain intact. A faster head-on target is not automatically immune.
- **Point defense:** longer reaction and settling times.
- **Area defense:** 0.5-second Realistic reaction, 1.1x native lock time, native drives, at most 0.25-second baseline settling, 1.25x salvo planning and intervals, and a 0.5-second minimum between launches.
- **Terminal launch budget:** each launching vehicle or ship can expend up to two rounds per fast descending missile target below 12 km native radar altitude across its stations. The default threat speed threshold is 700 m/s. Zero disables the cap. The counter counts rounds spent and expires after 45 seconds without a shot.

Radar detection and missile guidance are handled by the game or by an optional mod such as [CNO-EVIL v1.1.6](https://github.com/croezus/CNO-EVIL/releases/tag/v1.1.6). Revert To Stone Age models operator timing, gun lead uncertainty and the terminal launch budget.

### Turret acquisition and settling

Turrets receive an acquisition delay after switching targets and a multiplier on native lock time. Optional settling time increases with the target's relative angular motion: transverse relative velocity divided by range, including the observer's velocity.

Reaction and settling delays run in parallel, followed by native lock-time accumulation. Settling accumulates while native aiming is aligned and relative angular motion is within the tracking limit. After a brief loss of alignment on the same target, settling progress drops in proportion to the time lost. Losing the track for **0.25 seconds** or switching targets restarts acquisition. Setting the memory to zero restores the immediate settling reset. At the angular limit, settling accumulates at half speed. The default angular limit is **18 degrees per second**. These changes apply to turret firing readiness.

With section 10 enabled, turret traverse and elevation rates remain native. The legacy slew multiplier is only used when section 10 is disabled. Native aiming and firing checks remain in control; manual turret control retains native slew rates. The original rate fields are restored after each aim call, including exceptions, so repeated calls do not compound the reduction. The mod does not grant high-speed missiles a price-based or Mach-based interception exemption.

### Operator timing for queued salvos

Some SAMs launch queued salvos through `FireControl` without passing through `Turret.AimTurret`. The mod also covers `PlanSalvo` and `LaunchSalvo`, keeping their native queues, ammo accounting and target selection intact.

Point-defense Realistic uses **2.5x planning time**, with a **1.2-second minimum per queued shot**, and **2x salvo intervals**, with a **0.8-second minimum between launches**. Floors cover zero native timings. Section 9 stores these timing controls under its existing `Radar Fire Control` config name. They share the section 2 Enabled toggle. Changes refresh registered controllers immediately; a wait already scheduled by the game's async state machine finishes at its original duration.

### Laser thermal budget

Lasers build heat while emitting a beam and cool during pauses. After overheating, a laser resumes accepting fire commands once its heat drops to the restart threshold.

- Default firing budget: **4 seconds**.
- Default cooldown from full heat to the **25%** restart threshold: **5 seconds**.
- A laser that resumes at 25% heat has 75% of its cold firing budget. Waiting longer before firing again gives it more time to cool.
- Damage output decreases gradually from **100% to 55%** as heat accumulates.
- Native electrical consumption remains unchanged.
- Damage fields are restored after each simulation tick, including exceptions.
- The mod does not change the safety switch or beam scale.

### Six missile malfunctions

A malfunction is rolled once per launch on the authoritative simulation. The same hook is reached by player and AI launchers; it does not filter by player ownership. A failed launch still consumes ammunition.

| Malfunction | Share of malfunction events | Effect |
|---|---:|---|
| Ignition failure | 10% | Motor thrust remains zero. |
| Delayed ignition | 15% | Motor logic is held for an additional 0.6 seconds after ejection, then resumes. |
| In-flight motor cutout | 20% | Motor stops after a delayed onset. |
| Reduced thrust | 20% | Motor produces 55% of native thrust; native fuel consumption continues. |
| Actuator jam | 15% | One control input is stuck at +0.25 or -0.25; other axes retain native response. |
| Reduced control authority | 20% | Control inputs are reduced to 40% of their native values. |

The default onset window for the four in-flight malfunctions is **0.8-3 seconds** after launch. These shares divide the total failure probability; they do not add six separate failure rolls.

**Seeker lock loss is not included.** The mod does not disable the seeker, clear the missile target, or intercept native `Seek`, `SetTarget`, `SetAimpoint` or `SetProxyFuse` calls. Motor and actuator defects can cause a miss through flight behavior while retaining native targeting logic.

## Presets

| Preset | Gun / missile reaction (s) | Base settling (s) | Native lock-time multiplier | Laser firing / cooldown (s) | Base missile failure chance |
|---|---:|---:|---:|---:|---:|
| ModernDefense | 0.195 / 1.17 | 0.52 | 1.52 | 6.15 / 3.25 | 0.65% |
| Realistic (default) | 0.3 / 1.8 | 0.8 | 1.8 | 4 / 5 | 1% |
| WornEquipment | 0.42 / 2.52 | 1.12 | 2.12 | 2.86 / 7 | 8% |
| ArcadeEasy | 0.54 / 3.24 | 1.44 | 2.44 | 2.22 / 9 | 1.8% |
| Custom | Configured values | Configured value | Configured value | Configured values | Configured base or legacy cost tiers |

The table lists legacy and point-defense lock and settling values. Gun and area-defense roles use their own timings as described above. Area reaction scales by preset severity.

`ArcadeEasy` makes attacking air defenses easier; it affects every side equally. `WornEquipment` represents degraded readiness through settings, not a simulated maintenance history.

Feature toggles and the shared settings below apply to every preset. Selecting a named preset writes all numeric preset values directly to BepInEx settings and saves them together. Displayed values and runtime values now match. Editing any numeric entry selects Custom and preserves the edit; selecting Custom keeps the currently displayed numbers. Feature toggles remain independent. Named presets are also applied on startup, so an older named configuration receives the new values.

## Installation

Requires a working BepInEx installation for Nuclear Option, including its Harmony dependency. These dependencies are not bundled.

1. Close the game.
2. Download `RevertToStoneAge-<version>.zip` and extract its `BepInEx` folder into the game directory. Alternatively, copy `RevertToStoneAge.dll` into `BepInEx/plugins`.
3. Replace older copies of this mod; keep only one installed DLL.
4. Launch the game once to generate `BepInEx/config/com.xbarni.reverttostoneage.cfg`.
5. Choose a preset in `[0. General]`, or close the game and copy a template from `Presets` over that configuration file, renaming it to `com.xbarni.reverttostoneage.cfg`.

The ZIP does not overwrite your configuration automatically. Back up custom settings before replacing them with a template.

## Configuration

Important shared controls:

| Section | Key | Default |
|---|---|---:|
| `7. Physical Limits` | `AngularTrackingLimitDegPerSecond` | 18 |
| `4. CIWS Tracking Jitter` | `TrackingMemorySeconds` | 0.25 |
| `3. Laser Thermal Budget` | `LaserRestartHeatFraction` | 0.25 |
| `7. Physical Limits` | `LaserMinimumOutput` | 0.55 |
| `5. Munition Malfunctions` | `DelayedFailureEarliestSeconds` | 0.8 |
| `5. Munition Malfunctions` | `DelayedFailureLatestSeconds` | 3 |
| `5. Munition Malfunctions` | `FaultyIgnitionDelaySeconds` | 0.6 |
| `5. Munition Malfunctions` | `DegradedMotorThrustMultiplier` | 0.55 |
| `6. Diagnostics` | `VerboseLogging` | false |

Named presets use family multipliers with a base chance of 0.65% in ModernDefense, 1% in Realistic, 8% in WornEquipment and 1.8% in ArcadeEasy. The defaults group AAM-29/AAM-36/NL-98 at 0.85×, MMR-S3/IRM-S1/IRM-S2 at 0.9× and ARAD-116/ARAD-45 at 1.1×. These values are gameplay tuning. Rounds with no matching profile use the preset's base chance.

Edit `MissileFamilyMultipliers` in `[5. Munition Malfunctions]` using a list such as `AAM-29=0.85;My Mod Missile=1.1`. Names match the game's weapon short or full name, ignoring case. In Custom, `StandardMunitionFailRatePercent` supplies the base chance. Old Custom configurations default to `UseLegacyPriceTiers = true` to preserve their configured rates. Set it to false to use profiles in Custom.

Changes made through BepInEx `ConfigEntry` objects update immediately. Editing the file externally requires a configuration reload through your BepInEx tools or a game restart.

Existing configs keep their supported settings and preset selection. Removed radar coverage, clutter, horizon and missile interception settings can be deleted from old config files. The legacy `4. CIWS Tracking Jitter` section name is retained; its toggle now controls acquisition settling.

## Validation and limitations

The Release build and structural checks use Nuclear Option 0.35 assemblies. Laser heat scales the game's damage values and keeps native beam tracking. Reduced-thrust failures scale throttle before the game applies force and restore it after the motor tick. Live mission behavior and multiplayer synchronization need in-game verification.

In the CNO-EVIL v1.1.6 source, the radar detection and AI target-assessment hooks match the hooks removed in Revert To Stone Age 1.10.0. Both mods still run a `Missile.StartMissile` postfix. CNO-EVIL initializes launch dispersion and tracks the launch for its AI, while Revert To Stone Age rolls for motor or actuator failure. A combined mission test is still pending.

To observe malfunction effects in a test mission, select Custom, set the base failure chance to 100%, and enable verbose logging. When legacy price tiers are enabled, set all three rates to 100%. Restore your normal settings afterward.

## Compatibility with modded weapons and air defenses

**Yes, when the added content uses the game's native components and execution paths.** Revert To Stone Age patches game component methods, not lists of vanilla weapon names, prefab names or IDs. It does not require separate registration of each added weapon.

| Added content | Coverage | Conditions |
|---|---|---|
| Missiles using native `Missile` | Launch malfunction roll, motor defects and actuator defects | Authoritative `StartMissile`, `MotorThrust` and `Steering` paths execute. |
| Automatic turrets using native `Turret` | Acquisition delay, lock-time scaling, slower slew and continuous settling | Native `AimTurret(WeaponStation)` executes; manual control retains native slew. |
| Radar-controlled launchers using native `FireControl` | Salvo planning and launch-interval penalties | Native `PlanSalvo` / `LaunchSalvo` execute and the controller has an attached radar. |
| Lasers using native `Laser` | Thermal budget, cooldown and damage derating | Native fire and simulation methods execute. |
| Independently implemented projectiles, sensors or launch controllers | Not automatically guaranteed | Components that replace these native methods need a specific integration review. |

Blueprinter content that reuses the native components is covered by the same hooks. Source inspection of the local Apex-6 project confirms that its drone is based on a native missile prefab, and its TEL uses `MissileLauncher` and `Turret`. The local HSM-290 Killjoy project also uses `Missile`, but includes additional runtime Harmony guidance logic, so the combined behavior still needs an in-mission check.

These are **structural compatibility findings, not a claim that every mod combination has been tested in a live mission**. Another plugin may skip a patched method or overwrite thrust, control inputs, timings or damage after this mod applies its effect. Such cases require checking the specific mod and patch ordering. Native seeker lock remains unchanged by Revert To Stone Age.

To check a particular combination, enable verbose logging and temporarily use Custom with 100% failure rates, launch the added missile, and inspect the scheduled-failure message. This confirms that the launch hook sees it; observing its flight is still required to establish that another mod does not override the selected defect. Restore a normal preset afterward. For an added SAM, separately check its native turret path and radar FireControl path; support for its missile alone does not prove that every launcher penalty applies.

## Building

The source targets .NET Framework 4.7.2. Supply your game directory to resolve the game's and BepInEx's assemblies:

```powershell
dotnet build RevertToStoneAge.csproj -c Release -p:GameDir="C:\Games\Nuclear Option"
```

The DLL is written to `bin/Release/RevertToStoneAge.dll`. Building does not install it unless `-p:DeployToGame=true` is explicitly supplied. Game assemblies and decompiled game source are not included in this repository.

This project is an unofficial community modification and is not affiliated with, sponsored by, or endorsed by Shockfront Studios Pty Ltd. Original Nuclear Option assets, vehicle designs, audio, and code are Copyright (c) 2026 Shockfront Studios Pty Ltd. All rights reserved. Nuclear Option and Shockfront Studios are trademarks or registered trademarks of Shockfront Studios Pty Ltd. Original mod content and all other trademarks belong to their respective owners.


Numerical penalties and failure rates are configurable for gameplay.
