# Andhra Pradesh Bus Simulator

Unity 6 Android-first bus simulator project.

## Current playable prototype

The first prototype is generated at runtime by `Assets/Scripts/Prototype/PrototypeGameBootstrap.cs`. It creates a simple 3D highway environment, a placeholder passenger bus, chase camera, speed HUD and touch controls. Keyboard controls are also available in the Unity Editor.

### Controls
- **Mobile:** LEFT / RIGHT, ACCELERATE, BRAKE and LIGHTS buttons.
- **Editor:** W / Up = accelerate, S / Down = brake, A / Left = steer left, D / Right = steer right, H = lights toggle.

## Open in Unity
1. Install Unity Hub and a Unity 6 editor (the project version is recorded in `ProjectSettings/ProjectVersion.txt`).
2. Add this repository folder as a Unity project.
3. Open `Assets/Scenes/Prototype.unity` and press Play.
4. For Android, install the Android Build Support module (SDK/NDK and OpenJDK) through Unity Hub.
5. In Build Profiles, select Android, set a unique application identifier, configure orientation and minimum API level, then build an APK.

## Existing systems
The original vehicle, engine, air-brake, mobile UI, audio, lighting, passenger, route and traffic scripts are retained under `Assets/Scripts`. The runtime prototype is deliberately isolated so it does not overwrite those systems.


## Prototype gameplay controls
- Hold **W / Up** or touch **ACCELERATE** to move.
- Hold **A / Left** and **D / Right** or touch steering controls.
- Hold **S / Down** or touch **BRAKE** to slow down.
- Press **H** or tap **LIGHTS** for headlights.
- Stop near a marked bus stop and press **E** or tap **BOARD PASSENGERS**.
- Boarding adds passengers and Rs. 25 per passenger to the prototype fare counter. This is a simple gameplay placeholder, not a real fare economy.
- Three route stop markers are laid out along the test road.

## Important status
This is an early playable foundation using Unity primitives, not a finished commercial simulator. It has not yet been opened or tested in the Unity Editor or built as an APK in this environment. Production bus models, animations, detailed Andhra Pradesh maps, traffic behaviours, passenger gameplay, career progression, optimisation, QA, store assets and release compliance remain future work.

## Commercial use
Use only original assets or assets whose licences explicitly permit commercial use. Unity Personal commercial eligibility and Google Play Console registration/testing requirements must be checked before release.

## Automated Android APK build

A GitHub Actions workflow is included at `.github/workflows/unity-android.yml`. It can build the Android APK and upload it as a workflow artifact after Unity licensing secrets are configured in the repository:

- `UNITY_LICENSE`: Unity Personal licence serialisation / activation file contents supported by GameCI.
- `UNITY_EMAIL`: Unity account email.
- `UNITY_PASSWORD`: Unity account password.

Add them under **GitHub repository → Settings → Secrets and variables → Actions → New repository secret**. Create each secret with the exact name shown above. Never paste credentials into chat, README files or source code. Then open **Actions → Unity Android APK → Run workflow**. After it completes, open the run and download the `Andhra-Pradesh-Bus-Simulator-APK` artifact if the build succeeds. The latest run currently stops at licence activation, before C# compilation; no APK has been produced yet.
