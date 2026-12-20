# 1.11.2

- Raise the Worn Equipment base missile failure rate to 8%.
- Start ignition delay at the first motor tick after ejection and log both scheduled and applied failures in verbose mode.

# 1.11.1

- Update for Nuclear Option 0.35 and Unity 6.
- Update the missile motor hook for the new ignition state and apply reduced thrust before native force calculation.

# 1.11.0

- Cache missile defense roles and reuse the malfunction lookup between the motor patch prefix and postfix.
- Retain part of a turret's settling progress through brief alignment losses on the same target.
- Build laser heat during beam emission and keep residual heat after an overheat cooldown.
- Apply configurable missile family profiles and preset readiness multipliers, with legacy price tiers available for Custom.

# 1.10.0

- Remove radar clutter, horizon and upper-coverage patches and their preset settings.
- Remove the custom missile engagement envelope and terminal altitude floor.
- Keep the terminal shot budget, operator reaction and salvo timing, gun lead uncertainty, laser heat and all six munition malfunctions.

﻿# 1.9.0

- Add native-component gun, point-defense and area-defense roles using configurable range/speed thresholds.
- Restore native turret drives; preserve subsonic gun prediction and add correlated high-speed lead uncertainty after native AimSolver prediction.
- Give area defense shorter reaction/lock/settling and lighter FireControl timing and radar penalties.
- Add approach/closest-passage and meeting-time eligibility for fast missile threats in native CombatAI assessment and recheck before individual MissileLauncher firing. Preserve native queues, seeker lock, flight limits and impact logic.
- Add configurable area-defense 2 km terminal altitude floor and two-round per-vehicle/per-target terminal budget; never delete airborne interceptors or force a two-target salvo to succeed.
- Preserve visible presets and expand them to 40 numeric values. Pass 137 model and 174 BepInEx configuration assertions; verify 13 target methods and fields. Live mission balance remains unverified.

# 1.8.0

- Write named preset values into visible BepInEx entries on selection/startup; numeric edits select Custom, toggles remain independent. Batch preset saves and avoid recursive events.
- Strengthen preset reaction, lock-time, clutter, heat and failure settings. Realistic automatic turret slew is 62.5% of native speed.
- Make acquisition settling persistent: native alignment loss or excessive angular motion resets stability during established tracking, without changing missile seeker lock.
- Cover radar FireControl PlanSalvo/LaunchSalvo paths that bypass turret aiming. Add planning/interval multipliers and minimum times; refresh registered controllers on configuration changes. Existing async waits retain their scheduled duration.
- Pass 118 model and 118 actual BepInEx configuration assertions. Ten patch targets and typed fields verified. Live mission balance remains unverified.

# 1.7.0

- Add independent surface radar upper coverage: 70-degree default elevation limit, actual antenna origin, early request rejection and final signal gate. Preserve aircraft/missile antennas, visual detection and shared tracks.
- Expand missile malfunctions to ignition failure, ignition delay, in-flight motor cutout, reduced thrust, actuator jam and reduced control authority. Preserve the total failure probability.
- Preserve seeker lock and all native target/aimpoint/fuse updates; no seeker dropout feature.
- Trace bot/SAM launch routing through the same authoritative StartMissile hook. Confirm eight method targets and typed delegates; pass 94 pure behavior assertions. Live mission and Unity patch installation remain unverified.

# 1.6.0

- Replace price-gated Mach immunity and hard terminal deadzones with angular-motion acquisition settling.
- Preserve native radar return evaluation; add gradual clutter scaling and optional sea-relative radar horizon.
- Replace random optical penalties with laser heat, idle cooling and gradual damage derating; preserve native safety and beam scale.
- Add ModernDefense and WornEquipment presets, configuration templates and live ConfigEntry updates.
- Reduce preset missile failures, evaluate only on authoritative simulation and reset launch state.
- Replace per-tick boxed reflection with cached typed field delegates; remove unused profiling and obsolete configuration options.
- Validate seven patch targets and private field delegates against installed game assemblies. Mission balance, frame-time impact and multiplayer behavior remain unverified.
