# ASTRAL FORGE — Godot architecture

Native Godot 4 / C# implementation. The existing Three.js + Electron prototype at the repository root remains preserved as a reference.

## Toolchain
- Godot 4.8 stable **.NET edition**.
- .NET SDK 10 or later.
- C# application/domain/editor/simulation code.
- C++ GDExtensions only when profiling justifies them.
- Initial renderer: Mobile, with Compatibility fallback testing on target hardware.

## Architecture rules
1. Domain/project data never depends on Godot scene nodes or rendering.
2. Editor UI, viewport and interaction orchestration are separate from domain data.
3. Geometry is accessed through a kernel interface; initial mesh operations are not B-rep CAD.
4. Model edits are commands and should support undo/redo.
5. Project files are versioned and migrations explicit.
6. Simulations operate on domain data, not editor nodes.
7. Godot scenes are presentation/adapters, not the source of truth.

## Structure
- Scripts/App: startup and navigation.
- Scripts/Domain: documents, parts, assemblies, units.
- Scripts/Editor: viewport, camera, selection and tools.
- Scripts/Geometry: geometry kernel boundary and mesh adapters.
- Scripts/Commands: undo/redo.
- Scripts/Persistence: versioned serialization.
- Scripts/Simulation: independent simulation modules.
- Scenes: scene composition.
- Addons: pinned extensions after compatibility checks.

## Extensions
Effekseer is an optional presentation adapter. Recast Navigation is for later interior navigation. Voxel Tools is for volumetric/voxel environments, not CAD. Terrain3D is deferred until planetary terrain editing is in scope. Pin and test exact releases before adding them.

## CAD caveat
Godot is not a SolidWorks-equivalent B-rep kernel. The geometry subsystem is a separate engineering project. We will not describe mesh booleans or voxel operations as true parametric CAD.

## Milestones
1. Native project boots and displays a shell.
2. Viewport, camera, grid and selection.
3. Document model, transforms and undo/redo.
4. Mesh geometry operations and feature history.
5. Save/load and import/export.
6. Interior navigation and modular systems.
7. Simulation, profiling and Windows packaging.

Current status: architecture and first interactive viewport prototype. No B-rep kernel or validated engineering simulator yet.
