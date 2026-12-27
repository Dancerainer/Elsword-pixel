# Elsword Pixel 1.1.3

An independently developed, noncommercial fan project for a single-player pixel action RPG. This English-language build covers Ruben, Elder, Bethma and Altera. Select Lord Knight or Blade Master before entering. Choose a dungeon from the map and fight through its rooms to the final boss.

## Install the APK

1. Copy the 1.1.3 APK to an Android 6.0 (API 23) or newer device.
2. Open the APK in the device's file manager. If prompted, allow installation from that source and confirm **Install**.
3. Open **Elsword Pixel** and choose a dungeon from the map.

Download the APK asset from the [latest release](https://github.com/Dancerainer/Elsword-pixel/releases/latest). To update an existing release, install it in place to keep local progress. Allow space for the download, the installed app and temporary installation files. If an installer reports a damaged package, compare the APK size and SHA-256 checksum with the release before retrying.

## Dungeons

| Region | Dungeons |
| --- | --- |
| Ruben | Tree of El, Forest Ruins, White Mist Swamp |
| Elder | Dark Forest, Banthus Cave, Underground Waterway, Wally Castle Outskirts, Wally Castle Center |
| Bethma | Dragon Road, Besma Lake, Besma Lake Night, Dragon Nest, Richie Mine, Cargo Airship |
| Altera | Battle Airship, Below Tunnel, Altera Plain, Altera Plain Recycle, Nasod Factory, Altera Core (Hard) |

Clear the current objective or break the exit gate to advance. After a dungeon clear, the results show your clear time, highest combo, hits taken, and rank. You can return to the map immediately or wait for the 30-second countdown. Best results, equipped skills, and settings save locally on the device.

In Richie Mine, break fallen rocks to clear the path. On the Cargo Airship, watch the missile spread and move away from the impact points.

In Below Tunnel, destroy the central cover and both missile launchers. The exposed core takes only one point of damage per hit while either launcher is active. Watch for lasers on the lower, upper and middle platforms before the launchers return.

In Altera Core, destroy the four extractors to expose the power plant. Keep clear of falling fists and jump as they land to dodge the ground shock. Watch the chest light for the laser sweep. The edges of the arena and a jump from the upper center platform offer escape routes. Stop healers from repairing the exposed core.

## Controls

| Action | Touch | Hardware keyboard |
| --- | --- | --- |
| Move and sprint | Drag the stick left or right. Push it to the outer ring to sprint. | Left / Right arrows. Hold Shift or double-tap a direction to sprint. |
| Jump or drop | Push up to jump or down to drop. Choose **Settings > Touch Jump > Right Button** to replace stick-up with a separate Jump button. | Up / Down arrows |
| Attacks | **Light** and **Heavy** | `Z` and `X` |
| Skills | Tap a slot on the skill wheel. | `Q W E R` and `A S D C` |
| Awakening | **Awaken** | Left Ctrl |
| Potions | Tap the potion rack. | `1`, `2`, `3`. `T` also uses the full recovery potion. |
| Menus | Use the on-screen **Map**, **Skills**, and **Commands** buttons. | `Tab` for the map, `K` for skills, `F1` for commands, `F2` for settings. |

Select **Commands** for combo instructions or **Skills** to change your loadout. You can switch input modes in Settings.

## Updates

The Android app checks for a newer stable GitHub release once on the first lobby visit per launch. Choose Open to visit the release page or dismiss the prompt to keep playing. Installation is manual.

## Build the Android APK

Install the Unity Editor version in [ProjectVersion.txt](unity/ProjectSettings/ProjectVersion.txt) with Android Build Support, its SDK and NDK tools, and OpenJDK. From the repository root, run PowerShell with your installed Unity executable path.

```powershell
.\unity\tools\build-unity.ps1 -Target Android -EditorPath "C:\path\to\Unity.exe"
```

The build script prints the APK path after validation. The Editor build log is saved to `unity/Reports/editor-android.log`.

## License

The original project code is available under the [MIT License](LICENSE). Elsword game audio, trademarks, and game-derived assets retain the terms of their respective rights holders.

Silkscreen is by the Silkscreen Project Authors and distributed under the [SIL Open Font License 1.1](unity/Assets/Resources/Pixel/ui/OFL.txt).
