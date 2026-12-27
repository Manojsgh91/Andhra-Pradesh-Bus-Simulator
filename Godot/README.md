# Andhra Pradesh Bus Simulator — Godot Android edition

The Godot 4 project is developed on the `godot-android` branch. The original Unity project is preserved separately in the repository.

## Open the project
1. Install the free Godot 4.4 editor on a supported computer.
2. Import `Godot/project.godot`.
3. Run `Godot/scenes/main.tscn`.

## Current prototype features
- 3D coach prototype with right-hand-drive cockpit, steering wheel, passenger seats, luggage racks, door and wheels.
- Third-person, close-follow, cockpit and front-facing camera modes.
- Keyboard and multitouch Android driving controls.
- Acceleration, braking, reverse, handbrake, steering, indicators, headlights and horn.
- Andhra-inspired roadside settlement, fields, highway signs, kilometre stones, toll-plaza landmark, diesel stations and eight route stops (Vijayawada, Guntur, Tenali, Ongole, Chirala, Bapatla, Ponnur and Mangalagiri).
- Traffic vehicles, basic collision response, visible waiting passengers and stop boarding.
- Passenger fares, wallet, fuel use, station-only refuelling, stop-based mission rewards, collision fines and saved career progress.
- Day/night cycle and clear, rain and fog weather modes.
- Speed, distance, route, gear, RPM, fuel and fare HUD.
- GitHub Actions workflow for headless project validation and Android debug APK export.

## Mobile controls
The screen includes independent left/right steering and accelerator/brake touch areas. Secondary controls are grouped separately: reverse, handbrake, indicators, lights, door, weather, horn, save and refuel. Use CAMERA to cycle viewpoints. The door must be opened while stopped before passengers board.

## Build
GitHub Actions validates the project and exports a debug APK using Godot 4.4 Android export templates and Android SDK build tools. Open the repository's Actions tab, choose a successful `Godot Android Prototype` run, then download the `APBS-Android-debug` artifact.

## Known limitations
This is still an evolving prototype, not a finished commercial simulator. The bus, passengers, traffic, buildings and scenery are currently procedural placeholder 3D models; they are not licensed, high-detail production assets. Traffic AI, advanced vehicle physics, animated passenger boarding, route map, menus, engine/traffic audio, accessibility, detailed licensed 3D assets, performance tuning and extensive device testing remain to be developed. A successful headless validation or APK export does not replace testing on a real Android device.

## Project principles
- Preserve the original Unity project.
- Prefer free/open-source tooling and assets with clear commercial-use licences.
- Do not add paid services, assets or subscriptions without approval.
- Do not claim gameplay or device testing that has not actually been performed.
