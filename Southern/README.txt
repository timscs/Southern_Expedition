SOUTHERN EXPEDITION   •   Version 3 — Directional animation
Windows x64   /   Godot 4.8 .NET   /   C#

WINDOWS
Extract the complete Windows ZIP to a folder. Run Southern Expedition.exe.
Keep the PCK and data_Southern_windows_x86_64 directory beside the EXE.

CONTROLS
WASD or arrow keys     Jog
Hold Shift             Sprint
Space                  Jump while standing or moving
H                      Stow or draw rifle (also while moving)
Mouse wheel            Zoom
Escape in the world    Save and return to menu
Escape in Settings     Back
Escape on main menu    Quit

New Game creates a random seed. There is one save slot. Returning to the
menu or closing the game normally while exploring replaces that slot.
Load Game continues from the stored seed and position.
The save is in %APPDATA%\Godot\app_userdata\Southern Expedition\expedition.cfg

EXPLORE
The river and footbridge are north-west of the starting point. Look east
and a little north for a lake. Walk south to find the sea. The shoreline
and vegetation vary with each seed. Trees and boulders block your path.
Stones and plants are walkable. Walk over planks to cross the water.

This prototype covers exploration. No combat, harvesting, NPCs,
multiplayer or crafting yet. Jumping preserves terrain collisions.
Release Space before jumping again. Menu version lettering is artwork.
The explorer faces north or south on vertical input and turns sideways
on diagonal input. Jogging remains the default. Rifle state is saved with
the world. Older saves begin with the rifle drawn. About 30 percent of
scattered objects have been removed. Bridges and terrain are unchanged.

SOURCE
Install Godot 4.8 .NET and the .NET 10 SDK x64. Import project.godot,
build the C# solution and run Main.tscn with F5. The first restore can
require access to NuGet. For Windows export install matching .NET export
templates and set the output path in the Windows Desktop preset.
Run Godot .NET from this folder with --headless -- --test for smoke tests.
The test save is separate. Add preview after --test for a software layout
preview in user://preview.png. This omits the controls and some draw effects.

Main.cs            Menu, display mode, scene lifecycle and local save
Landscape.cs       World fields, biome colour, chunk generation, placement
Expedition.cs      Chunk cache, movement, collisions and depth ordering
ExplorerMotion.cs   Movement, leg animation, jumping and landing
ExplorerDirections.cs   North and south poses, arm swing and rifle transitions
Atlas.cs           Silhouette coordinates in Art/0.webp
Art/1.webp         Original menu background at 2048 by 1152
objects.txt        Catalogue of terrain and world objects

The mainland spans roughly 100,000 tiles in each direction. A 9 by 9
window of 64 by 64 tile chunks holds object records. Only nearby terrain
textures are built on worker tasks and uploaded by the main thread.
Ground and objects use world coordinates, with relative positions for
drawing. This is a seeded procedural map. River courses, trails and
crossings use repeating patterns with noise variation.
