# ASTRAL — Product and technical architecture

## Product boundary

ASTRAL FORGE is a standalone 3D design application. It is not the game and it must not depend on game runtime systems.

A future, separate product named ASTRAL GAME will consume ships exported by ASTRAL FORGE. The game must never need to load a native editable CAD project to run a ship.

## Source of truth and pipeline

1. **Native design document** — editable source of truth. Stores design intent: stable part IDs, parametric definitions, dimensions, transforms, assembly relationships, material assignments, 2D sketch planes, closed sketch profiles and extrusion feature parameters.
2. **Geometry kernel** — responsible for exact/parametric geometry operations. Godot is the application shell and viewport, not the CAD kernel. Open CASCADE is an evaluation target for B-rep operations and STEP interoperability; no integration is claimed yet. The C# adapter contract now separates exact kernel shapes from disposable viewport tessellation, but no concrete kernel adapter exists yet.
3. **Exchange document** — versioned, engine-independent description of a finished ship. It carries units, coordinate convention, stable IDs, hierarchy, geometry references, materials, and component metadata.
4. **Game build** — a separate importer converts exchange data into optimized runtime meshes, collision, LODs, navigation and game-specific systems.

## Product modules

### ASTRAL FORGE
- Domain: native design document and stable design entities.
- Geometry: CAD kernel adapter and modeling operations.
- Features: sketch, extrusion, revolve, boolean, fillet/chamfer and other feature history. The first native records for sketch planes, polygon profiles and extrusion parameters exist; they are not yet evaluated by a geometry kernel.
- Assemblies: component hierarchy, constraints and references.
- Materials: physical and visual material definitions.
- Exchange: versioned export contract, validation and exporters.
- Editor: Godot UI, viewport, selection and tools.
- Analysis: later engineering checks, clearly separated from validated engineering certification.

### ASTRAL GAME (future separate repository/application)
- Exchange importer and runtime asset pipeline.
- Ship physics, flight, simulation, gameplay and world systems.
- Navigation and character movement.
- Runtime VFX and environment.

## Interchange contract v1

- Format identifier: astral-ship.
- Version: integer 1.
- Linear unit: metre.
- Coordinate convention: right-handed, Y-up, forward along -Z (Godot convention).
- Every part has a stable GUID, definition identifier, display name, local transform, parametric geometry definition and optional parent/material references.
- Export is a derived artifact; it does not replace or mutate the native project.
- Breaking contract changes require a new version and an explicit migration path.

The first implementation exports the currently supported parametric primitives. It does **not** yet export a tessellated production mesh, STEP solid, evaluated sketch/extrusion geometry, full assembly constraints, or game-ready physics. Export is blocked when unevaluated sketch or extrusion records are present, rather than silently dropping design data. Those require later geometry-kernel and assembly work.

## External project policy

- Terrain3D: optional planetary/terrain module, not a dependency of the CAD core.
- Voxel Tools: optional volumetric sculpting workflow; voxel data is not a substitute for precise B-rep CAD.
- Effekseer: runtime visual effects; belongs primarily to ASTRAL GAME.
- Recast Navigation: runtime navigation; belongs primarily to ASTRAL GAME.
- Each dependency must be checked for Godot version compatibility, platform support, license and packaging impact before adoption.

## Engineering principles

- Keep the native format independent from Godot scene serialization.
- Keep exchange format independent from both Godot and the future game engine.
- Preserve stable IDs across save/load/export/import.
- Validate units, coordinate conventions and schema versions at boundaries.
- Never claim CAD-grade accuracy until the geometry kernel and operations actually provide it.
- Keep the editor usable on modest integrated graphics; expensive analysis and tessellation must be configurable.
