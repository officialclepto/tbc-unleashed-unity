# First native mobile playtest — Build 007
This is a development preview, not an app store release. Test the small connected city before building the entire map. The exact home and actual helicopter flight are subsequent phases.

## Step 1 — establish a working editor baseline
- In GitHub Desktop, fetch/pull build-001/foundation. Preserve your imported GLBs, calibrated prefabs and generated controllers.
- Stop Unity Play, let scripts compile, then TBC Tools > Open Build 007 - Downtown & Waterfront.
- Confirm the coupe, traffic models, F strike, bag reward and civilian/officer gait. Drive past the former west edge to the Poplar safehouse. Use Q at the cyan pad. Optional: activate staged helicopter preview with Legacy Models step 6.
- Press K to inspect the touch overlay. P cycles Performance / Balanced / Quality; L day/night. Confirm both daytime and nighttime.
- Capture any red Console errors before moving to device builds.

## Step 2 — fastest Android test from Windows
1. Unity Hub: verify Android Build Support, Android SDK & NDK Tools and OpenJDK for this editor.
2. In Unity, File > Build Profiles, select Android, activate the profile. Keep the original project settings unless required; test preview identity is separate.
3. Stop Play and choose TBC Tools > Build Android test APK.
4. Expected output from this project root: Builds/Build007/Build007.apk. Wait for "Build succeeded"; if errors occur, do not assume an APK was produced.
5. Install the actual APK on a compatible Android device with USB debugging/ADB or transfer the APK and approve installation. Test both scenes. Do not use a previous Three.js release as proof of native Unity gameplay.
6. If the old tablet is incompatible, use a supported Android phone rather than spending the whole phase on that device.

## Step 3 — iPhone 14 Pro Max
1. Ensure iOS Build Support is installed and activate the iOS build profile.
2. TBC Tools > Export iOS Xcode project writes Builds/Build007/iOS. This can be generated on Windows.
3. Build the exported project with a compatible Xcode installation on macOS, or configure a licensed cloud Unity/macOS CI build. A compatible SDK, signing and provisioning are required; the exported folder isn't an IPA. Verify the older iMac can support the required tools before investing time. No credentials in GitHub source, logs or build artifacts.
4. Test on your phone using Xcode device deployment or a properly signed test IPA, following your signing method.
5. Do not commit local native build folders or automatically publish them as releases. Once local native build/signing works, configure repeatable CI and downloadable test releases.

## Test matrix
- Open world and Edison scenes launch. Portrait is not supported in this preview; inspect landscape safe area on both device orientations.
- Two fingertips: hold move stick, steer camera, strike; repeat jump and sprint. Enter/exit, accelerate/reverse, brake and steering. Confirm on-screen controls match their hit areas.
- Compare Performance (30 target FPS), Balanced (60 target FPS) and Quality (60 target FPS) at daylight/night. Record achieved FPS, severe frame drops, heat, battery drain and memory/crashes during a 15-minute drive. Targets are not guarantees.
- Test walking near traffic and houses; safehouse Q, garage, repair and harbor delivery.
- Confirm fourth strike returns to normal movement. Look for frozen/drifting arms, feet or animation errors. Report with screenshot or short video.
- Verify original vehicle and character visuals on device; source assets must be in the build via their local Resources prefabs. If the helicopter visual is absent, use optional stage/activate menu.
- Keep Performance selected for first smoke test; raise preset only when stable.

## Next work
008: early native QA and resolution, draw-call/mesh/texture tuning.
009–010: accurately recreate owner-provided safehouse asset, garage persistence, flyable helicopter using verified independent rotor meshes, landing and flight UI.
011–013: georeferenced district imports using QGIS source road/elevation/building/shoreline data; streaming/chunking, bridge and landmark models, traffic and pedestrian paths. Preserve real geographic assets and use LODs. Add places in playable connected sections; avoid importing the full city as one unoptimized mesh.
Later: enterable interiors, real animation library, additional missions, vehicles, menu/audio, optimization, signing and repeatable CI. Dates and build numbers depend on test results and asset readiness.
