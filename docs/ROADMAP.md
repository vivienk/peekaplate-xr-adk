# PeekaPlate XR roadmap

## Now — restore a reproducible baseline

- Open `unity/` in Unity `6000.4.11f1` with Android Build Support installed.
- Resolve the external NimbleFox packages referenced by `Packages/manifest.json`.
- Confirm a clean Android build for `com.peekaplate.nightmarket`.
- Install the APK on a PICO headset and record a short smoke-test checklist.
- Verify both eyes, controller input, hand tracking, live camera portal placement, and dish textures.

## Next — make the AR portal production-ready

- Replace any placeholder dish fallback with the final pipeline contract and stable dish IDs.
- Add explicit portal enter/exit state, recenter behavior, and recovery when camera permissions or tracking are unavailable.
- Validate dish scale and placement against a real table/floor reference on the target headset.
- Add automated checks for missing model aliases, missing textures, and unsupported materials.
- Measure CPU/GPU frame time, memory, thermal behavior, and loading time on the target PICO model.

## Then — release engineering

- Pin the PICO SDK commit instead of tracking a moving branch.
- Pin all Unity package revisions and document the supported PICO firmware range.
- Add GitHub Actions source validation and a self-hosted Unity Android build runner.
- Configure secure signing, version-code management, APK artifact retention, and release notes.
- Maintain separate debug, staging, and release application IDs/signing profiles.

## Submission gate

The submission candidate is ready when a clean checkout can build the APK, the APK installs on the target headset, both eyes render correctly, controller and hand input work, the AR portal uses the live camera placement, the selected 3D dish is visible with correct materials, return navigation works, and the measured frame rate is acceptable for the target headset. Attach the APK checksum, Unity/PICO versions, test headset model/firmware, and a short test report to the release.

## Deferred work

- Do not commit generated `Library`, Gradle caches, APKs, or device-specific recordings.
- Do not regenerate 3D dish models as part of portal work; preserve the existing dish-pipeline interface.
- Do not change the live WebXR behavior while the native PICO path is being stabilized.
