# PeekaPlate XR infrastructure

This repository contains the native PICO delivery path for PeekaPlate: the existing PICO/Android sample under `pico/`, the WebXR content under `dist/`, and the Unity/OpenXR project under `unity/`.

## Current source of truth

- Unity: `6000.4.11f1`
- Android package: `com.peekaplate.nightmarket`
- XR runtime: Unity OpenXR `1.14.3`
- PICO Unity XR package: `com.bytedance.pico.xr` from the PICO Unity SDK repository
- Input System: `1.19.0`
- Android architecture: ARM64 with IL2CPP
- Graphics: Vulkan on the target headset
- XR rendering: MultiPass, with explicit left/right presenter cameras
- Hand tracking: enabled in both PICO project-setting assets and the OpenXR hand interaction profile
- Target headset used for validation: PICO device serial is kept out of source control

The project intentionally excludes Unity `Library`, `Logs`, `UserSettings`, APK/build output, Gradle caches, and local environment files. Unity regenerates these after opening the project.

## Runtime architecture

1. `MarketDirector` owns the market state and transitions between the night market, menus, and AR portal.
2. `DeviceXr` adapts OpenXR/PICO tracking into the app's device abstraction. It supports controller input and hand-tracking fallback features.
3. `ArPortalStage` creates the portal view and places the selected dish in the user's live camera-relative view.
4. `DishModels` resolves the existing dish assets and preserves material color/texture data when converting them for portal rendering.
5. `DishPortal.shader` and `DishHologram.shader` render the portal dish with the source texture and color.
6. `NativePicoBuild` applies Android, Vulkan, icon, manifest, and build settings before producing `Peekaplate.apk`.

## Build prerequisites

Install the exact Unity editor version in `ProjectSettings/ProjectVersion.txt` with Android Build Support, Android SDK/NDK, and OpenJDK. Open the repository's `unity/` folder as a Unity project, allow Package Manager to resolve dependencies, and verify that the local NimbleFox packages referenced by `Packages/manifest.json` are available. Those packages are currently external dependencies and are not silently replaced.

For a local build, select Android, confirm ARM64/IL2CPP and Vulkan, then use the project's native PICO build menu or the documented build script. The output should be treated as a build artifact, not committed to Git.

## Validation gates

- Editor import: no compile errors after package resolution.
- Android build: APK produced with package `com.peekaplate.nightmarket`.
- Display: both eyes render the same scene; MultiPass remains enabled unless a tested PICO runtime makes Single Pass safe.
- Input: controller ray/trigger, thumbstick locomotion/snap turn, pinch/pointer activation, squeeze/grasp, recenter/pause.
- AR portal: live camera placement, portal bounds, dish model identity, texture/material visibility, scale, and return navigation.
- Performance: measure on the target headset; hold the target refresh rate without sustained frame-time spikes.
- Release: install the signed APK on a clean headset profile and repeat the smoke test from the roadmap.

## CI/CD recommendation

Use GitHub Actions for source validation and documentation checks on every push. Run Unity Android builds on a self-hosted runner with the pinned Unity editor, Android modules, PICO package cache, and signing secrets. Keep signing keys and PICO credentials in GitHub Actions secrets; never put them in `ProjectSettings`, `local.properties`, or the repository. Upload APKs as workflow artifacts and create a release only after a real-headset smoke test.

The existing native `pico/` workflow can remain as a compatibility/reference build until the Unity pipeline becomes the release path. Do not let the two pipelines silently overwrite one another's package IDs or version codes.
