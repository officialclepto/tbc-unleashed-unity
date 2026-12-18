# Build 044 — Downtown Renaissance

**Start from the verified 043 Visual Polish project.** Close Unity before fetching. Do not discard, stash, reset or commit imported owner assets. If pulling is blocked, stop and inspect just the named conflicting files. All 043 services, UI and game mode paths intentionally remain intact.

1. Fetch and fast-forward the source branch. In Unity, open TBC Tools > Open Build 044 - Downtown Renaissance. Play before installing any optional models.
2. Extract the private TBC-044-Downtown-Assets ZIP into the Unity project root (alongside Assets). Wait for Unity imports. Stop Play.
3. TBC Tools > Assets > 044 Landmarks > Install Sperry. Play, visit Huron Avenue and verify the building faces the street, fits its lot, retains textures and allows access to the marker. Stop Play.
4. Install McMorran, then Bank, repeating the visit after each. The Bank replaces only the existing fictional River National Bank exterior. These are game-scale concept placements, not newly surveyed building footprints. Each model has a lighter distance mesh and a single simple exterior collider. If a model looks wrong, stop Play and use its matching Disable command. The old model returns; the source and generated asset files are preserved.
5. At night on Huron Avenue, confirm the overhead festoon lights illuminate, remain out of the roadway and fade during daylight. Balanced/high quality uses one extra shadowless nearby light, not hundreds.
6. Optional: TBC Tools > Assets > 044 Locomotion Lab. Find suggestions, select actual forward in-place looping idle/walk/run clips and preview them in Inspector. Enable only if Clepto's avatar is valid and all three clips are compatible. Test idle/walk/turn/run/stop, then jump, fight, enter vehicle, enter house, select gear. If foot sliding, snapping or rig distortion occurs, disable to recover previous motion. No source packages are deleted or uploaded.
7. Test Poplar safehouse/garage, Edison detail, driving, refuel/towing, Da Gym, Deadshot, Royal drop and Baby Driver. Check Console and FPS before export.
8. Export iOS Xcode project and package using TBC Tools. Upload Build044-iOS-Xcode.zip and Build044-iOS-Xcode.sha256 to unpublished draft tag unity-build044-handoff. Use GitHub Actions Build 044 — native iOS test (select build-001/foundation if needed). Download unsigned IPA from the separate output draft and sign locally. Android: switch build target and use Build Android test APK. Version 0.44.0 / 440; existing save identity retained.
9. On iPhone confirm app icon, loading, movement, mode switching, thermal performance, map markers and all prior working features. Do not publish until validated.

The bridge, lighthouse and house source dioramas are deliberately not forced into this build. They need separate segmentation and placement QA. Unity runtime/device and visual integration testing cannot be substituted with static source checks.
