# Twin Bridge City: Unleashed — Unity Build 002
**Development preview, not a release.** Unity 6000.7.0f1, URP 17.7.0. Original web game is untouched.

## Play locally
1. In GitHub Desktop choose this repository, Fetch origin, switch to `build-001/foundation` (or use the corresponding PR branch), Pull origin.
2. Open the existing Unity project, wait for package and asset imports. In the Project panel double-click `Assets/Scenes/Build001.unity` or use **TBC Tools > Open Build 001**.
3. Press Play. This new scene intentionally starts with only a bootstrap object; the runtime builds the prototype district when Play begins. On stopping Play it returns to the bootstrap scene.
4. WASD / left touch pad move; right mouse drag / touch look; E enter/exit the coupe; Space jump/brake; Shift sprint; V toggle camera; F training strike; L change lighting; R reset. Exit only while stopped. The witness timer is a deliberately simplified test triggered by a close-range strike near a resident: report delay then officer travels towards reported location. No full pursuit/arrest or citywide pathfinding yet.

## Build 002 — River Lights & Drive
- Revised dynamic Rigidbody controller uses direct horizontal velocity control, low-friction contact, reverse, braking, turn-rate limiting and visual wheel rotation. W/S/A/D or arrow keys when driving. The HUD shows throttle, steering and measured speed to diagnose input. Click Game view to focus keyboard controls.
- Provisional downtown now features McMorran's clock tower/entrance, Sperry's marquee/blade sign, individually detailed storefronts, pavement/brick procedural textures, street signage, traffic signals, lights, parking and trees. These are handmade interpretations and not real building scans.
- Follow four amber checkpoints for a repeatable driving loop, with minimap on sufficiently large screens. The existing Build001.unity scene name remains unchanged for easy upgrades.
- **TBC Tools > Legacy Models > 1 - Download original GLB pack** decodes the original user-owned game files from pinned GitHub revision to a directory adjacent to your Unity project. The source is never executed. Then optionally install glTFast (step 2), let Unity finish resolving packages, and import staged GLBs (step 3). Inspect selected model and animations; use the existing Save selected prefab tool only after model calibration. Models need rights review; do not commit the entire pack blindly. .glb files are now LFS-tracked.
- Reported Build 001 local Unity compile/Play succeeded, but driving did not move. Build 002 is not yet compiled or playtested. Its car controller is a proposed fix, not confirmed on a device.

## Included
- New native C# CharacterController, Rigidbody arcade coupe, camera sphere cast, input and multi-touch, mobile debug HUD, day/night switch.
- Provisional modular downtown block with McMorran/Sperry's-inspired proxies, shop windows, sidewalks, signs, lane markings, lamps, trees and collision. This is NOT a surveyed or accurate full city.
- Three residents using simple waypoint walking and a testing officer with delayed incident response. These are not complete NPC AI.
- A separate QGIS/Edison reference preview tool using the original 47 UTM-coordinate CSV points; **TBC Tools > Geography > Preview Edison surveyed centerline** creates an unsaved reference scene. Width/elevation are arbitrary. The original survey.js road/water reference data is included in normalized JSON as data for future district mapping, not drawn in Build 001.
- Lightweight primitive stand-ins for all models until calibrated assets are imported. Placeholder posing is NOT production animation.

## Import existing assets
Original repo: https://github.com/officialclepto/tbc-unleashed at audited commit faf0c73fe8fdfa341d9c48f8d00f9692c45b1fbe. From the Unity project root, using an existing local checkout of the old game:
```powershell
python Tools/extract_legacy_glb.py "E:\Original Games\tbc-unleashed" "E:\Unity Asset Staging\Unleashed"
```
Replace example paths with your actual old repo checkout. The script extracts valid GLBs from model.js, cast.js, and flight.js without evaluating JS; it checks headers, chunks, checksums and writes manifest.json. Inspect every asset/license. Convert GLB to FBX with Blender or test a compatible GLB importer; do not rely on Unity's base importer automatically supporting GLB. Preserve scale (1 unit=1m), +Z forward, feet/root at ground and texture color space. Add model to the scene, configure Avatar/Animator, then **TBC Tools > Assets > Save selected prefab as Clepto/Coupe/Civilian 1**. Resource slots also exist for Characters/Civilian2, Characters/Civilian3 and Characters/Officer. Prefabs must be calibrated and contain correctly sized visuals; runtime supplies collision. Controller parameters (Float Speed, Float Attack, Float AttackPhase, Bool Guard, Bool Down) are optional; implement an Animator Controller to use them. No automatic retargeting claimed. Do not commit unlicensed content, recognizable third-party likenesses without rights, or private source assets.

## Test build
Use Unity Build Profiles and switch to Android. **TBC Tools > Build Android test APK** makes `Builds/Build001/Build001.apk` when the active target and module are ready. The build menu sets a separate preview application ID before building. For iOS select iOS and **TBC Tools > Export iOS Xcode project**; a macOS/Xcode build/signing step is required to install an IPA. No Unity license CI or iOS build has been tested here; do not upload passwords. Local APK builds are the first milestone.

## Acceptance checklist
- Scene opens and scripts compile in installed Unity version. No pink objects or red errors.
- Walk, sprint, turn, jump; collide with building/coupe rather than pass through.
- Enter, accelerate, turn, reverse, brake, stop, exit; reset.
- Two simultaneous touches work, HUD visible around safe area. Test camera look/collision.
- Test witness report near a resident and check delayed officer movement. Report any obstruction or path issues.
- Test graphics on iPhone 14 Pro Max and Android for 15 minutes; report FPS, heat, dropped frames, crashes.
- Local Build 001 was reported to compile and run; Build 002 changes are untested in Unity. Local compile/play and APK validation are required before merging.

## Next
Real asset conversion & animation Unity import, fully georeferenced downtown source data and footprints, improved road geometry, NPC navigation and true traffic, weather, police search states, build CI after license/runtime verification. Keep main stable.
