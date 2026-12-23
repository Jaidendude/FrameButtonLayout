> **Disclaimer:** this mod was written by AI.

# FrameButtonLayout

A [ResoniteModLoader](https://github.com/resonite-modding-group/ResoniteModLoader) mod for [Resonite](https://resonite.com/) that puts the Steam Frame controllers' unused buttons to work.

| Action | Right hand | Left hand | Resonite's own button |
|---|---|---|---|
| Jump | A | D-pad down | Stick press (still works) |
| Tool secondary | B | D-pad left | Stick press (moved, see below) |
| Dash | Y | D-pad up | Menu / View (still works) |
| Context menu | X | D-pad right | Unchanged |

Resonite normally puts jump and tool secondary on the same stick press, and blocks the jump while you hold a tool that uses secondary. With secondary on its own button, the stick press can always jump.

Only the actions move. ProtoFlux that reads the Frame controller's buttons directly still sees the real ones. Nobody else in the session needs the mod.

## Installing

1. Install [ResoniteModLoader](https://github.com/resonite-modding-group/ResoniteModLoader).
2. Download the zip from [Releases](https://github.com/Jaidendude/FrameButtonLayout/releases) and put `FrameButtonLayout.dll` in the `rml_mods` folder inside your Resonite folder.
3. Restart Resonite.

## Settings

Every action can be changed for each hand, including to the bumpers, for example with [ResoniteModSettings](https://github.com/badhaloninja/ResoniteModSettings). There, each button is picked from a dropdown. `GameDefault` leaves that action as Resonite has it.

- **Enabled**: off gives you Resonite's own layout.
- **StickSecondary**: the stick press does tool secondary as well. While such a tool is held, it then can't jump.

## Status

Built for Resonite 2026.12.17.1160. Tested and working on a Steam Frame. Please open an issue if a button does the wrong thing.

See the [changelog](CHANGELOG.md) for what changed in each version.

## Building

Needs the .NET 11 SDK and Resonite with ResoniteModLoader installed. If Resonite isn't in Steam's default folder, set a `ResonitePath` environment variable first.

```
dotnet build -c Release src
dotnet build -c Release test
dotnet test/bin/Release/net11.0/LayoutTest.dll src/bin/Release/net11.0/FrameButtonLayout.dll "<Resonite folder>"
```

The check runs outside the game, so errors from the mod loader are expected in its output. Look for `ALL PASSED` at the end.

## Licence

Released under the [GNU General Public License v3.0](LICENSE). You can use, change and share this mod, but if you share your own version, its source code must be available under the same licence. It comes with no warranty. The source is at https://github.com/Jaidendude/FrameButtonLayout.
