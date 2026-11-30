# v1.10.0 – CNO-EVIL compatibility

Revert To Stone Age 1.10.0 is designed to work alongside [CNO-EVIL v1.1.6](https://github.com/croezus/CNO-EVIL/releases/tag/v1.1.6). CNO-EVIL handles radar detection and missile guidance when enabled. This update removes Revert To Stone Age's radar clutter, extra radar horizon, upper blind cones, and custom interception-window and minimum-altitude checks. CNO-EVIL is optional.

Operator reaction and salvo delays, turret settling, high-speed gun lead uncertainty, the terminal shot budget, laser overheating, and all six random missile malfunctions are included.

The CNO-EVIL v1.1.6 source was checked for overlapping patches. A mission test with both mods is still pending.

## Downloads

- `RevertToStoneAge-1.10.0.zip` contains the plugin, documentation, and presets. Extract it into the game folder.
- `RevertToStoneAge.dll` is the standalone plugin. Copy it to `BepInEx/plugins`.
- `SHA256SUMS.txt` contains the download checksums.

Close the game before replacing the previous DLL. The plugin requires BepInEx with Harmony and was built against Nuclear Option 0.34.1. Existing configs keep their supported settings and preset selection.
