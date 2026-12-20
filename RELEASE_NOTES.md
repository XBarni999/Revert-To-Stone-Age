# Revert To Stone Age v1.11.2

Built for Nuclear Option 0.35 and Unity 6 with BepInEx and Harmony.

- Updates the missile motor hook for 0.35. Reduced-thrust failures now affect force through the native throttle, and ignition delays start when the motor could first fire.
- Raises the WornEquipment base malfunction chance from 1.4% to 8%. Missile-family multipliers still apply.
- Verbose logging records when a malfunction is scheduled and when it takes effect.

Extract the ZIP into the game folder or place the standalone DLL in BepInEx/plugins. Build, model tests, and compatibility checks passed against the 0.35 assemblies. Mission testing is pending.
