# Andhra Pradesh Bus Simulator — Godot edition

This is the Godot 4 migration workspace. The original Unity project remains preserved in the repository root and under `Assets/`, `Packages/`, and `ProjectSettings/`.

## Open the project
1. Install the free Godot 4 editor.
2. Import the `Godot/project.godot` file.
3. Run the main scene.

## Prototype controls
- W / Up: accelerate
- S / Down: brake
- A / Left: steer left
- D / Right: steer right
- Touch controls are displayed along the bottom of the screen on mobile.

## Current prototype scope
- Procedurally created test road and roadside trees.
- Basic 3D bus body, wheels, chase camera and sun lighting.
- Keyboard and touch driving controls.
- Speed and distance HUD.

## Important
This is a first playable foundation, not a finished simulator. The bus model is a temporary procedural placeholder. Real Indian bus models, detailed Andhra Pradesh environments, traffic, passenger systems, route progression, sound, weather, and optimisation will be added in later milestones.

The project targets Android. A reproducible Android export requires matching Godot export templates and Android build tools. Godot supports headless command-line export for CI; see the official [Android export guide](https://docs.godotengine.org/en/stable/tutorials/export/exporting_for_android.html) and [command-line export guide](https://docs.godotengine.org/en/stable/tutorials/editor/command_line_tutorial.html).
