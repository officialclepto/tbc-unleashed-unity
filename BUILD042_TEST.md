# Build 042 — Airbridge (source preview, version 0.42.0 / build 420)
 
## Changes
- Six owner fighter FBXs were inspected: each has a separate static 80-triangle Icosphere helper. The gym runtime hides only that exact helper; the importer also keeps it hidden on future prefab generation. No replacement of original body mesh, rig, texture, or source FBX.
- TBC Royal and helicopter exit now share an original 10-cell ram-air wing with 680 triangles, three shared materials, suspension lines, ~1.1-second inflation, and no canopy collision or shadow draw. Royal uses terrain-relative automatic opening, smoother drop poses, wider airborne camera, steering/flare, slower staggered rival drops, and a 1.5-second post-landing grace. Optional humanoid Freefall, Glide and Land clips can replace the procedural poses; generic models retain the procedural fallback.
- Local asset workbench inventories actual resource geometry and copies explicitly selected, compatible humanoid clips to slots. No packages, scene, project settings, or original asset files are changed by this update. Required player/coupe geometry is checked before export.

## Safely update the existing Windows project
1. Close Unity. Keep the previous working backup and stash. In GitHub Desktop on `build-001/foundation`, Fetch origin and inspect changes. If there are incoming conflicts, STOP and share them. Do not discard all, restore stash, reset, copy source ZIPs, or commit all local assets.
2. Pull the 042 source update. Open existing project. **TBC Tools > Open Build 042 - Airbridge**. No art re-import is needed for the fighter fix; do not run destructive broad reimports.
3. **TBC Tools > Assets > Build 042 Asset Workbench > Audit project resources**. If core models are missing, fix the glTFast/legacy importer before continuing. My Assets includes downloaded Asset Store products, not necessarily installed assets.
4. Optional: import individual wanted animations from the Package Manager using selective import, not the entire demo scene or package settings. Expand the imported FBX, check Rig/Avatar, preview its motion, choose a compatible humanoid clip in the workbench, bind to Freefall or Glide. Do not modify the original model. Test existing animations and confirm the source clip is in-place. Do not commit local downloaded assets.

## Asset priorities and references
- Human Basic Motions FREE: try falling, walking and running; brawler and Fighting Motions Vol.1: test humanoid punches, blocks, dodges and hit reactions one at a time. The huge FBX collections should be searched selectively, never imported en masse; sitting/lying poses can help future ambient NPCs. 
- Big Oak Tree FREE: examine LODs and convert materials to URP on a duplicate; trees can be very heavy. Demo City (mobile friendly), Terrain Asset Pack and Vintage Living Room: inspect individual prop meshes, URP materials, collision, LOD and texture sizes; don't replace the Port Huron geography. 
- FREE Health Armor UI System and Camera Shake FX: learn from their concepts; TBC already has an original HUD and feedback, so don't import a second competing controller/UI. Blood decals: optional pooled and quality-capped fictional-game feedback. Pure Volumetric Fog and URP Dynamic Weather: test separately on Metal before considering integration; preserve current dynamic weather. Haptic plugin is for Geomagic hardware, not a phone vibration solution.
- Vehicle Physics Pro Community Edition is desktop-only and single vehicle per publisher; preserve native WheelCollider implementation for iOS. https://vehiclephysics.com/about/licensing/
- Open-source/reference reading (no code or game content copied): https://github.com/nicholas-maltbie/OpenKCC (collision/movement separation), https://github.com/dbrizov/Unity-CharacterController (controller fundamentals). Developer discussions: https://www.reddit.com/r/Unity3D/comments/1jtr676 (tree LOD and profiling), https://www.reddit.com/r/Unity3D/comments/13ewxk2 (device draw calls and skinned meshes), https://www.reddit.com/r/Unity3D/comments/ycavcd (streaming/lighting). Keep original game designs; do not take proprietary IP.

## Play checklist (required before iPhone export)
- DA GYM: start fight, verify six opponents in successive matches; inspect that character bodies, textures, colliders, health, strikes and knockouts still work without the cage-like helper.
- TBC Royal: jump early and late, steer with stick, rotate camera; test manual and automatic canopy opening, inflate, pull back to flare near ground, land on dry ground and restart. Verify rival visual chutes and no immediate unfair fire; verify supplies and shrinking zone.
- Free roam: helicopter exit shows same new wing; existing third-person chase/close chase/hood driving, blue enter button, weapon hotbar and menu art must remain. Verify Clepto visible and no Console errors. 
- Phone: test landscape safe area and simultaneous steering/camera input; play at least 15 minutes on iPhone 14 Pro Max, compare Balanced/Quality and temperatures. No measured FPS claim.

## Fresh iOS handoff
After zero red Console errors and successful Play test, switch iOS target. **TBC Tools > Export iOS Xcode project** then **TBC Tools > Mobile test > Package iOS handoff for GitHub Mac**. Outputs are `Builds/Build042/Build042-iOS-Xcode.zip` and `Build042-iOS-Xcode.sha256`. The prior 041 folder remains unchanged.
Create an **unpublished draft** release, tag `unity-build042-handoff`, attach both files and save draft; never publish source art, packages or credentials. Run **Build 042 — native iOS test** on `build-001/foundation`. It checks the handoff revision, hash, native arm64 executable and version, then produces a separate draft release with `Build042-iOS-unsigned.ipa`. Sign/install locally with Sideloadly. No Apple ID or signing credentials are submitted to GitHub. Do not start the Mac runner until both handoff files are present.

Static checks: `python Tools/validate_build042.py` and `python Tools/validate_build041.py <original-art-pack.zip>`. A clean Unity compile, Play test and device test are still required.
