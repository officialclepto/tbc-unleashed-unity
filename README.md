# Twin Bridge City: Unleashed — Unity Build 006
**Development preview, not a release.** Unity 6000.7.0f1, URP 17.7.0. Original web game is untouched.

## Play locally
1. In GitHub Desktop choose this repository, Fetch origin, switch to `build-001/foundation` (or use the corresponding PR branch), Pull origin.
2. Open the existing Unity project, wait for package and asset imports. In the Project panel double-click `Assets/Scenes/Build001.unity` or use **TBC Tools > Open Build 006 - Downtown & Waterfront**.
3. Press Play. This new scene intentionally starts with only a bootstrap object; the runtime builds the prototype district when Play begins. On stopping Play it returns to the bootstrap scene.
4. WASD / left touch pad move; right mouse drag / touch look; E enter/exit the coupe; Space jump/brake; Shift sprint; V toggle camera; F training strike; L change lighting; R reset, Q / USE interact, P graphics preset, K show/hide desktop touch controls; N temporarily flips the imported coupe visual if a custom asset is facing backwards. Exit only while stopped. For the separate survey scene, stop Play and choose **TBC Tools > Open Build 003 - Edison survey drive**. In an APK built with the editor tools, use the district button or M (keyboard) to switch maps. The incident system begins only on confirmed close-range contact with a resident and a witness, uses the officer already patrolling the district, then resolves after a delayed response and limited search. It remains a game prototype, not full citywide police AI.

## Build 006 — Coupe alignment & NPC locomotion
Owner reported Build 005 works except player coupe visual faces backwards and some NPCs glide. This is a focused compatibility patch; no changes to the underlying map or drivetrain.
- Rotate the reconstructed original coupe shell 180 degrees relative to Build 005; front steering pivots, lighting, camera, collider and movement remain aligned with gameplay +Z. N toggles only the imported coupe visual at runtime for calibration. It does not persist or modify source models. Other traffic variants are unchanged because the owner has only tested the player coupe.
- Inspected the original officer GLB in flight.js at the pinned source revision: its only animation is Armature|Idle_11|baselayer, and its skin contains named upper legs, shins, feet, hips and arms. NPCs with compatible bones but without walk/run clips receive a speed-driven procedural two-bone gait, alternating stance/swing feet, pelvis motion and opposite arm swing. Apply after Animator evaluation; stop gait when the controller stops moving. This is not motion capture or cross-rig clip retargeting.
- Existing imported Clepto controller is unchanged; NPCs with usable locomotion clips continue to use them. NPC speed parameters now select walking near normal walking speed. No re-import or saved prefab edits required.
- Pull foundation in GitHub Desktop, stop Play, open **TBC Tools > Open Build 006 - Downtown & Waterfront**. Check W forward, S reverse, A/D steering, camera and officer walking. If the coupe still faces backwards, press N once and report the result. Check other traffic cars separately. Static tests only; Unity compile and device tests pending.

## Build 005 — Original Wheels & City Lights
The owner reported both Build 003 maps worked and showed Build 004 running with imported Clepto and officer meshes, no console errors, and working Clepto walk/run clips. The coupe was visibly too small with detached display wheels. Build 005 specifically addresses that integration issue.

- Reconstruct named original sliced vehicle meshes at runtime, using the original user's web-game buildCar() part roles from pinned source revision faf0c73fe8fdfa341d9c48f8d00f9692c45b1fbe. Crimson coupe uses body part 1, wheels 0/2/3/4; pickup uses body part 0 and wheels 1/2/3/4; sedan uses side 12, lower body 11 and wheels 3/4/5/6. This bypasses the original exploded preview calibration wrapper, fits parts independently, and adds steering and rolling axle pivots to the coupe. The whole-model SUV and custom assets retain their calibrated slot. If recognized parts cannot be rebuilt, use the existing slot. No imported source or prefab file is modified; no model download or re-import is necessary for the owner who already activated slots.
- All parked cars can now use the alternate imported vehicle slots. Additional rear lamps and night spotlights are runtime visual enhancements; source meshes are unchanged.
- Add original runtime procedural sky (solid-color fallback if shader is unavailable), day/night fog and directional/ambient lighting, speed-dependent camera FOV, and Performance/Balanced/Quality controls via P or Graphics button. Presets change draw distance, sun shadows, auxiliary light activation and frame-rate targets; they do not mutate URP package settings. Desktop vsync may override frame-rate target; mobile profiling still required.
- Improve HUD panel contrast, simpler driving status, high-contrast touch button labels, hide touch overlay on desktop (K toggles). Preserve mobile controls and all previous missions.
- Preserve verified imported character animation controller and same-rig clips rather than replacing working walking/running logic. Real motion/collision verification and source asset QA remain required.

### First Build 005 check
1. Stop Play; preserve all local GLBs, prefab/controller assets and package changes. Fetch/pull the existing foundation branch without discarding local imported asset files.
2. Open Build 005 - Downtown & Waterfront and press Play. The original coupe should now have full-sized body and four attached wheels; check facing, front wheel steering and wheel roll. Console logs detected source part roles. Report any model that cannot be assembled or faces backwards.
3. Check Clepto walk/run/strike, original civilian animations, moving and parked imported cars, daylight/night (L), brake lamps (Space) and P graphics presets. K toggles the PC touch-control overlay.
4. Retest a delivery and the Edison map. Static geometry/source checks pass; actual Unity compile/play and native device tests remain pending for Build 005.

## Build 004 — First Shift
Both Build 003 scenes were confirmed working by the project owner. The Build 004 compile hotfix was followed by a clean Console screenshot with imported models and confirmed walking/running.

- Expand the original downtown eastward from a roughly 118 m wide block to approximately 170 m of playable width, keeping the existing intersection layout and coupe controls. New connecting roads, Harbor Supply, Riverside Market, Marine Works, riverfront park, waterfront promenade, static lightship-inspired scenery and open service garage are fictionalized originals. The existing Edison survey drive and its source CSV are unchanged.
- Follow the **green marker** to Harbor Delivery near the garage. Leave the vehicle and press Q / USE, take cargo to the riverwalk drop, return paperwork to the next green marker, and earn $250–350 in fictional credits. Repeat. Credits and completed deliveries persist locally between Play sessions and maps through PlayerPrefs. Amber circuit and Edison rewards continue to accrue. No cloud save, server, or real money.
- Vehicle condition decreases on substantial horizontal collisions, affecting top speed but not immobilizing the car. Stop inside the blue service bay marker and press Q / USE to repair (normally $50; complimentary preview recovery if funds are insufficient). R cancels current jobs and resets the vehicle and player while preserving earned credits.
- At the waterfront park, face the heavy bag and press F within range. Hits resolve during the animated attack, move the bag, and award $60 per six-hit set. Sprint/strike stamina, resident recoil and delayed officer response are prototypes. The officer uses a precomputed static occupancy grid and unobstructed links; no dynamic navigation mesh or full arrest/vehicle chase yet. A resolved contact can produce a small fictional fee.
- Added original synthesized preview engine loop, footstep, impact and reward effects. These are not production-recorded vehicle or Foley sounds. HUD is now scaled against the safe area for mobile and desktop; touch/device rendering still needs testing.
- After running Legacy Models menu steps 1–3, use **5 - Activate imported original models**. It creates missing player, civilian, officer and four vehicle slots in one batch, preserving pre-existing calibrated prefabs. Three moving traffic cars use their own resource slots. Use step 4 to correct the visual facing/size, select exact-rig non-legacy clips, or inspect original legacy Animation fallback. The helper can infer vehicle long axis, not front direction. Source model binaries are not bundled and no animation retargeting is claimed.

### Build 004 test pass
1. Open Downtown & Waterfront, Play. Confirm existing driving loop and controls. Drive east on the upper/lower cross street past the old edge and along the new Riverside Avenue to the riverwalk. Look for green job and blue service markers on the minimap.
2. Park near each green marker, exit, press Q / USE. Complete all three job stages; verify reward and count. Stop/re-enter Play to verify local credit persistence.
3. Drive into the open repair bay, brake, press Q / USE. Check the car condition readout, repair, and reset. Test sound at low volume.
4. Test the red training bag and normal NPC interaction; confirm delayed report/dispatch and that the officer never teleports into view. Report blocked officer paths.
5. Open Edison survey drive and retest it. Build 004 retains both scenes in the native test build tool.
6. Optionally activate the original models after import. Inspect every model, especially orientation, rig animation and textures. No actual Unity compilation, build, or mobile hardware test was performed here.

## Build 003 — Downtown Comes Alive / Edison Survey Drive
- Keeps the Build 002 dynamic coupe drivetrain, which the project owner confirmed drives in the Unity editor. Both Build 003 maps were subsequently reported working by the project owner.
- Downtown now has three yielding traffic vehicles, eight pedestrians with individual walking speeds, improved turn/obstruction behavior, new buildings filling empty north/south blocks, side elevation detailing, segmented sidewalks, edge markings and updated day/night fog. Driving controls are unchanged.
- New mission timing and session-only credits: $100 per downtown circuit; $250 for completing the Edison survey route. No persistent economy yet. Route timer starts when entering the car.
- **TBC Tools > Open Build 003 - Edison survey drive** opens a separate scene. It loads all 47 original Edison Parkway CSV vertices in EPSG:32617 local meters, checks both endpoints, and creates a stitched flat road ribbon over collision terrain. Drive approximately 1.276 km with eight checkpoints and a north-up route map. The CSV is bundled unchanged (same Git blob as the source). Width, terrain heights, vegetation, road furniture and appearance are illustrative, not survey data. This scene is separate from the fictionalized downtown; not a seamless connected open world yet.
- **TBC Tools > Legacy Models > 4 - Setup model and animations** works after staging, installing an importer as needed, and importing the files. Select a suggested original asset (or your own imported model), correct yaw and choose animation clips for the exact rig. It fits a calibration wrapper, creates a prefab in the correct Resources slot and optionally generates a generic Animator locomotion blend/strike controller. Does not retarget a different skeleton or automatically determine model facing. Verify each preview before saving/committing. The player and civilians use the calibrated prefabs automatically. Placeholder joints were improved as a fallback, not a replacement for mocap.
- No new compulsory dependencies, no legacy binary models copied into the branch, no modifications to the source survey or main branch. New local prefab/controller assets should be reviewed and versioned separately if permitted.

### First test pass
1. Open Downtown, Play, walk to the coupe, enter and drive. Confirm W/S/brake/turn/reverse, three traffic cars yield rather than drive through you, residents move and stop when obstructed, and all four checkpoint locations work. Check day/night with L.
2. Stop Play, open Edison survey drive, Play, enter the coupe. Follow the eight amber checkpoints and verify final reward, reset, and safe ground. The survey scene is intentionally sparse until buildings, DEM and shoreline layers arrive.
3. After confirming both scenes, install/import originals using the Legacy Models menu, then open step 4. Start with Clepto, then Coupe. Check visual +Z forward, correct feet/wheel height, textures and clip loops in Play. Use an actual animation for the matching rig; imported clips may need trimming/loop settings.
4. Use the built-in test menu to generate a local native APK, then check frame time, heat, touch controls and map switching. No APK or IPA was compiled here.

## Build 002 — River Lights & Drive
- Revised dynamic Rigidbody controller uses direct horizontal velocity control, low-friction contact, reverse, braking, turn-rate limiting and visual wheel rotation. W/S/A/D or arrow keys when driving. The HUD shows throttle, steering and measured speed to diagnose input. Click Game view to focus keyboard controls.
- Provisional downtown now features McMorran's clock tower/entrance, Sperry's marquee/blade sign, individually detailed storefronts, pavement/brick procedural textures, street signage, traffic signals, lights, parking and trees. These are handmade interpretations and not real building scans.
- Follow four amber checkpoints for a repeatable driving loop, with minimap on sufficiently large screens. The existing Build001.unity scene name remains unchanged for easy upgrades.
- **TBC Tools > Legacy Models > 1 - Download original GLB pack** decodes the original user-owned game files from pinned GitHub revision to a directory adjacent to your Unity project. The source is never executed. Then optionally install glTFast (step 2), let Unity finish resolving packages, and import staged GLBs (step 3). Inspect selected model and animations; use the existing Save selected prefab tool only after model calibration. Models need rights review; do not commit the entire pack blindly. .glb files are now LFS-tracked.
- Reported Build 001 local Unity compile/Play succeeded, but driving did not move. The project owner subsequently confirmed Build 002 driving worked in the editor. Device builds are still untested.

## Included
- New native C# CharacterController, Rigidbody arcade coupe, camera sphere cast, input and multi-touch, mobile debug HUD, day/night switch.
- Provisional modular downtown block with McMorran/Sperry's-inspired proxies, shop windows, sidewalks, signs, lane markings, lamps, trees and collision. This is NOT a surveyed or accurate full city.
- Twelve residents using simple waypoint walking and a testing officer with delayed incident response. These are not complete NPC AI.
- A separate QGIS/Edison reference preview tool using the original 47 UTM-coordinate CSV points; **TBC Tools > Geography > Preview Edison surveyed centerline** creates an unsaved reference scene. Width/elevation are arbitrary. The original survey.js road/water reference data is included in normalized JSON as data for future district mapping, not drawn in Build 001.
- Lightweight primitive stand-ins for all models until calibrated assets are imported. Placeholder posing is NOT production animation.

## Import existing assets
Original repo: https://github.com/officialclepto/tbc-unleashed at audited commit faf0c73fe8fdfa341d9c48f8d00f9692c45b1fbe. From the Unity project root, using an existing local checkout of the old game:
```powershell
python Tools/extract_legacy_glb.py "E:\Original Games\tbc-unleashed" "E:\Unity Asset Staging\Unleashed"
```
Replace example paths with your actual old repo checkout. The script extracts valid GLBs from model.js, cast.js, and flight.js without evaluating JS; it checks headers, chunks, checksums and writes manifest.json. Inspect every asset/license. Convert GLB to FBX with Blender or test a compatible GLB importer; do not rely on Unity's base importer automatically supporting GLB. Preserve scale (1 unit=1m), +Z forward, feet/root at ground and texture color space. Add model to the scene, configure Avatar/Animator, then **TBC Tools > Assets > Save selected prefab as Clepto/Coupe/Civilian 1**. Resource slots also exist for Characters/Civilian2, Characters/Civilian3 and Characters/Officer. Prefabs must be calibrated and contain correctly sized visuals; runtime supplies collision. Controller parameters (Float Speed, Float Attack, Float AttackPhase, Bool Guard, Bool Down) are optional; implement an Animator Controller to use them. No automatic retargeting claimed. Do not commit unlicensed content, recognizable third-party likenesses without rights, or private source assets.

## Test build
Use Unity Build Profiles and switch to Android. **TBC Tools > Build Android test APK** makes `Builds/Build006/Build006.apk` when the active target and module are ready. The build menu sets a separate preview application ID before building. For iOS select iOS and **TBC Tools > Export iOS Xcode project**; a macOS/Xcode build/signing step is required to install an IPA. No Unity license CI or iOS build has been tested here; do not upload passwords. Local APK builds are the first milestone.

## Acceptance checklist
- Scene opens and scripts compile in installed Unity version. No pink objects or red errors.
- Walk, sprint, turn, jump; collide with building/coupe rather than pass through.
- Enter, accelerate, turn, reverse, brake, stop, exit; reset.
- Two simultaneous touches work, HUD visible around safe area. Test camera look/collision.
- Test witness report near a resident and check delayed officer movement. Report any obstruction or path issues.
- Test graphics on iPhone 14 Pro Max and Android for 15 minutes; report FPS, heat, dropped frames, crashes.
- Local Build 001 compiled and ran; Build 002 driving was confirmed. Both Build 003 maps were confirmed working; Build 004 has passed static source/data checks only. Local compile/play and APK validation are required before merging.

## Next
Real asset conversion & animation Unity import, fully georeferenced downtown source data and footprints, improved road geometry, NPC navigation and true traffic, weather, police search states, build CI after license/runtime verification. Keep main stable.
