# ASTRAL FORGE

A browser-based, real-scale spacecraft construction sandbox.

## Current prototype

- 3D shipyard built with Three.js and WebGL.
- 1 world unit = 1 metre.
- Place, select, move and delete structural modules, engines, reactors and weapons.
- Orbit camera, grid, snapping, undo/redo and save/load through JSON files.
- Live engineering readouts: mass, thrust, thrust-to-weight ratio and estimated acceleration.
- Responsive dark industrial interface.

## Run locally

Requires Node.js 20 or newer.

```bash
npm install
npm run dev
```

Open the local URL printed by Vite.

## Controls

- Left click: select a module.
- Click a part in the catalog, then click the grid: place it.
- W/A/S/D or arrow keys: move the camera target.
- Mouse wheel: zoom.
- Right mouse drag: orbit.
- Delete: remove selected module.
- Ctrl/Cmd + Z: undo.
- Ctrl/Cmd + Shift + Z: redo.

## Engineering model

This is an interactive engineering-oriented prototype, not a validated spacecraft simulator. Mass and thrust are estimated from the selected part definitions; orbital mechanics, structural stress, thermal systems, life support and detailed fluid dynamics are future modules.

## Technology

- Vite
- TypeScript
- Three.js
