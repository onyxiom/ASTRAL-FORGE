# ASTRAL FORGE

A browser-based, metre-scale spacecraft construction sandbox.

## Prototype features

- Three.js shipyard with orbit camera, grid, snapping, selection and placement.
- Parametric parts: chamfered pressure hull, blocks, wedges, nose cones, wings, cylinders, rooms, corridors, engines, reactors, cockpit and turrets.
- Per-part position, dimensions and rotation editing.
- Undo/redo and JSON import/export.
- First-person interior preview inside a room module (currently a basic room-bound walk mode).
- Experimental flight model: Newtonian gravity, midpoint integration, atmospheric drag, finite propellant, attitude controls and orbital-element estimates.
- Experimental ship systems: electrical generation/storage, heat balance and simplified cabin oxygen/pressure estimates.

## Run locally

Requires Node.js 20 or newer.

```bash
npm install
npm run dev
```

## Controls

- Left click: select a part or place the currently selected catalogue part on the work plane.
- Right mouse drag: orbit camera.
- Mouse wheel: zoom.
- WASD: move in the interior preview.
- Arrow keys: pitch/yaw during flight; Q/E: roll.
- Throttle slider: set engine power.
- Delete: remove selected part.
- Ctrl/Cmd + Z: undo; Ctrl/Cmd + Shift + Z: redo.
- Export JSON / Import: save and restore ship layouts.

## Engineering caveats

This remains an experimental construction prototype, not a validated spacecraft design or flight simulator. The flight model treats the ship as a point mass with a simplified thrust direction and drag area; it does not yet solve full rigid-body inertia, multi-engine gimbaling, structural loads, staging or detailed aerodynamics. Interior navigation is limited to a single room volume and does not yet implement connected rooms, doors, collision meshes or life-support zoning. Electrical, thermal and cabin systems are estimates rather than validated engineering models.

## Technology

- Vite + TypeScript
- Three.js / WebGL
