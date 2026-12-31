# AwesomeRunner — Wayfinder: Open World Adventure

AwesomeRunner has evolved into **Wayfinder**, a stylized, mobile-friendly 3D island exploration game built with Unity 2021.3 LTS.

## Current game

- Explore a procedurally sculpted island surrounded by ocean.
- Third-person character movement with camera-relative controls.
- Sprint with a regenerating stamina meter and jump over terrain.
- Discover and collect 18 floating crystals.
- Activate three ancient beacons to restore the island.
- Explore a central temple, winding stone trail, tree groves, and rock formations.
- Lightweight primitive-based art direction designed to run on mid-range Android devices.

## Controls

### Android
- Drag on the left half of the screen to move.
- Drag on the right half of the screen to rotate the camera.
- Tap **JUMP** to jump.

### Keyboard
- WASD / arrow keys: move.
- Hold Shift: sprint.
- Space: jump.
- Hold right mouse button and move the mouse: rotate camera.

## Build

The existing CircleCI configuration remains in place and builds the Android player using Unity 2021.3.6f1 and the Game CI Unity orb.

The new startup scene is `Assets/Scenes/OpenWorldAdventure.unity`. The original runner scene remains in the project as `Assets/Scenes/GameScene.unity`.

## Implementation

The procedural island, player controller, third-person camera, collectibles, objectives, and HUD are created by `Assets/Scripts/OpenWorldAdventure.cs` at runtime. No new external packages are required.
