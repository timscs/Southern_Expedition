# Southern Expedition

Single-player wilderness exploration built in Godot 4.8 .NET and C#. The editable project in [Southern](Southern) is v3.

| Version | Changes | Complete source |
| --- | --- | --- |
| v1 | Procedural terrain, menu, collision and saves | [Godot v1](archives/Southern-Expedition-Godot-Source-v1.zip) |
| v2 | Jog, sprint, jump and landing animations | [Godot v2](archives/Southern-Expedition-Godot-Source-v2.zip) |
| v3 | Directional animation, rifle toggle, 30% fewer scattered objects | [Godot v3](archives/Southern-Expedition-Godot-Source-v3.zip) |

## Play on Windows x64

1. [Download the full backup](https://github.com/timscs/Southern_Expedition/archive/refs/heads/main.zip) and extract it to a writable directory.
2. Double-click **Restore-Windows.cmd**. Keep the parts folder beside the script. The script joins 24 parts, checks the archive checksum and restores all three builds using Windows tar and robocopy. It stops if Restored already exists.
3. Open **Restored** and choose **Win** for v1, **Win2** for v2 or **Win3** for v3. Start **Southern Expedition.exe** inside that folder.

All versions share a single save location. Back up the save before switching versions or starting a new game.

## Edit the game

Install the .NET 10 SDK and Godot 4.8 .NET. Import Southern/project.godot, build the solution and press F5. To edit an earlier version, extract its source ZIP into a separate folder. See [the project notes](Southern/README.txt) for controls and save location.

## Backup layout

The three source ZIPs are the original archives. The Windows files are packed together to store identical files only once. The version-specific folders contain their own README, object list, game pack and Southern.dll. The restore script copies the shared executable and runtime files from Win3. No engine installation or additional downloads are required to restore the builds.

To restore on Linux with GNU tar, use a fresh directory from the repository root.

```sh
mkdir Restored && cat parts/part-* | tar -xJf - -C Restored
cd Restored
cp -rn Win3/. Win/
cp -rn Win3/. Win2/
sha256sum -c ../windows-files.sha256
```

[windows-files.sha256](windows-files.sha256) covers all 585 restored files. [source.sha256](source.sha256) covers the three original source packages.
