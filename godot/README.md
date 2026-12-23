# ASTRAL FORGE — Godot 4.8 / C#

This folder contains the in-progress Godot desktop application.

## Requirements

- Godot **4.8 .NET** (the C# edition, not the standard edition).
- .NET SDK **10.0 or later**, x64 on a 64-bit Windows installation.

## Open the project

1. Extract the repository ZIP.
2. Launch Godot 4.8 .NET.
3. Choose **Import** and select this folder's `project.godot`.
4. Let Godot restore/build the C# project.
5. Press **F6** or the Run button to start the main scene.

The project entry point is `project.godot`; the main scene is `Scenes/Main.tscn`.

## Current scope

This is an early development build: a start menu and a basic 3D editor with primitive parts, selection, transform controls, editable dimensions, duplication, deletion, and basic undo/redo. It is not yet a complete CAD system or a finished spacecraft simulator.

## Build from a terminal

From this folder, run:

```powershell
dotnet build .\AstralForge.csproj --configuration Release
```
