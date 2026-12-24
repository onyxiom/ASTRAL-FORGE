# ASTRAL FORGE

**ASTRAL FORGE is a standalone 3D spacecraft design application.** Its purpose is to let users design detailed ships and export them for use in a future, separate product: **ASTRAL GAME**.

The active application is being rebuilt with Godot 4.8 and C#. The previous Three.js/Vite application remains in the repository as a legacy prototype/reference; it is not the long-term CAD foundation.

## Product split

- **ASTRAL FORGE:** native editable design projects, parametric geometry, assemblies, materials, modeling tools and export.
- **ASTRAL GAME (future separate project):** imports exported ships and provides runtime simulation, flight, world, navigation and gameplay.

See [ARCHITECTURE.md](ARCHITECTURE.md) for the technical boundaries and exchange contract.

## Current implementation

The Godot prototype currently provides a 3D viewport, primitive parts, selection, transform editing, editable dimensions, duplication, deletion, a parts list and basic undo/redo.

An initial versioned ship exchange contract is being established. At this stage it exports parametric primitive descriptions and transforms; it does **not** yet produce complete CAD solids or game-ready meshes.

## Open the Godot project

Requires Godot 4.8 .NET and the .NET 10 SDK.

1. Download the repository archive.
2. Extract it.
3. Open Godot 4.8 .NET.
4. Import godot/project.godot.
5. Build and run the project.

## Build from a terminal

```powershell
dotnet build godot/AstralForge.csproj --configuration Release
```

## Important limitations

ASTRAL FORGE is an early modeling prototype, not yet a complete CAD application or a validated spacecraft engineering tool. The current geometry system is primitive/mesh-based. A dedicated geometry kernel, feature history, sketches, robust boolean operations, assembly constraints and STEP export still need to be implemented.

No spacecraft design produced by the prototype should be treated as certified for real-world construction or operation.
