# ASTRAL FORGE — Godot 4.8 / C#

ASTRAL FORGE is the standalone 3D spacecraft design application. The future ASTRAL GAME will be a separate project that imports ships exported by this application.

## Prerequisites

- Godot 4.8 .NET (C# edition, not the standard edition).
- .NET 10 SDK.

## Open the project

1. Extract the archive.
2. Launch Godot 4.8 .NET.
3. Import the project.godot file from this folder.
4. Let Godot restore and compile the C# project.
5. Run the main scene.

## Project files

- Native editable projects currently use the versioned .astral.json document.
- The exchange exporter writes a separate .astralship.json file.
- The native project remains the source of truth; exporting never overwrites it.
- Exchange format v1 stores units, coordinate convention, stable part IDs, transforms and current parametric primitive definitions.
- Native projects store 2D sketch planes, closed polygon profiles and parametric extrusion definitions. **Dessiner une esquisse 2D** opens an interactive viewport overlay: left click adds a point (snapped to 0.1 m), right click or Backspace removes the last point, Enter validates and extrudes the closed contour, and Escape cancels. Profiles are validated before they are added to the project. **Extrusion rectangle** remains available as a sample. The inspector lets you change extrusion length and reverse its direction. Duplicating an extrusion creates an independent copy of its sketch and feature. The sketch toolbar provides Stylo, Rectangle, Cercle, Ellipse and Sélection. Rectangle, circle and ellipse are drawn by click-drag; circles and ellipses are currently approximated as 64-point polygon contours, not exact analytic curves. The preview supports one simple polygon profile per feature; it is not an exact B-rep solid and is not yet exported to the game.
- The geometry layer now defines a kernel adapter contract, disposable exact-shape handles and separate viewport tessellation data. There is not yet a concrete Open CASCADE adapter.
- The exporter is an initial contract implementation. It does not yet include tessellated meshes, STEP solids, assembly constraints, textures or game-ready collision/LOD data.

## Editor guide

In the editor, click Aide / Touches or press F1.

- Left click: select a part.
- Right mouse drag: orbit the camera.
- Mouse wheel: zoom.
- 3D modeling toolbar: choose Déplacer, Tourner or Échelle, then drag a colored axis handle. Move snapping uses 0.5 m, rotation snapping uses 15°, and scale snapping uses 0.1.
- Library on the left: add a primitive or start a custom 2D sketch.
- Inspector on the right: edit transforms, primitive dimensions, and extrusion length/direction.
- Toolbar: duplicate, delete, undo, redo and reset the view.

## Current development status

The current viewport is an early modeling prototype with primitives, selection, move/rotate/scale axis interactions, editable dimensions, duplication, deletion, a part list, basic undo/redo and an interactive polygon sketch-to-extrusion workflow. Sketch editing supports reopening an extrusion profile from the inspector, dragging existing vertices, adding points and removing the last point. It remains limited to straight polygon segments. The Ligne tool creates chained straight segments; there are not yet editable arc entities or dimensional/geometric constraints. Multiple profiles/holes, curved sketch entities, a concrete parametric CAD kernel, robust booleans, assembly constraints and precise neutral CAD export remain future work. The native sketch/profile/extrusion data model is an initial foundation, not a working CAD feature pipeline.

## Build

From this directory:

```powershell
dotnet build .\AstralForge.csproj --configuration Release
```
