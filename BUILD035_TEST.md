# Build 035 — Cinematic: first playtest

**Keep your tested 033 IPA.** This is source, not a device-verified binary. The review branch retains the existing 033 scene and generates the updated city through the shared runtime. No saved scenes or render-pipeline assets are overwritten.

## 1. Install on Windows
1. Exit Play Mode and close Unity. Back up your local changes and owner assets; do not discard them. In GitHub Desktop select `tbc-unleashed-unity`, branch `build-001/foundation`, Fetch origin then Pull origin. If conflicts occur, stop instead of discarding assets.
2. Open the project with Unity 6000.7.0f1. Wait for import and compilation. Resolve any red Console errors before proceeding.
3. Put the four original uploaded ZIPs, still zipped, in **one** folder outside Assets:
   - FBX_Pistol_Starter_27A (1).zip
   - Guns.zip
   - FBX-20261217T180642Z-1-001.zip
   - Pro Rifle Pack.zip
4. Choose **TBC Tools > Assets > Import Build 035 weapon and animation ZIPs**. Select that folder. Confirm only if you have permission to use the assets in this game. The importer creates local FBX assets and six standardized gear prefabs; it logs compatible Humanoid clips and missing/fallback items. Do not commit these binary packs unless their redistribution rights and Git LFS setup are verified.
5. Choose **TBC Tools > Open Build 035 - Cinematic**, then Play. Select Quality in Settings on desktop first. No manual scene component setup is needed: the scene bootstrap constructs the systems.

## 2. What you should see
- A real nearby layer of grass blade geometry, animated by wind, on grass land only (not roads). Balanced and Quality enable it within a bounded radius; Performance disables it. Snow and wetness affect its appearance.
- URP camera post-processing, HDR, ACES color grading, bloom, quality-specific render scale, cascade count and shadow range; improved cloud lighting and weather-surface microdetail. Existing owner textures and models remain. These are actual renderer changes, not a photoreal reference image. Runtime quality presets restore pipeline settings on teardown.
- Seven fictional firearm/equipment slots and fists, including added close-range, precision and compact automatic options. Test the weapon shop and Last Signal loot. The launcher keeps its existing custom model; shotgun-style weapon uses one broad-spread hit test, not a pellet simulation.

## 3. Controls and feedback
- **G** weapon selection, **F / FIRE** fire, **T / right mouse button / aim** focus/ADS, **X** reload, **V** camera switch, **C** crouch; sprint then C to slide. Touch: use the weapon, aim, fire, sprint and CROUCH controls.
- Pause settings: aim assist on/off; manual, hip-to-ADS, or optional centered-target auto-fire while aiming. Auto-fire is disabled in the shooting range. Test steady aim versus moving/sprinting/crouch. Test a close target and distant target, normal vs. critical hit, firing against a wall, empty magazine and reload.
- Try both first-person and over-the-shoulder views. Verify muzzle, grip, cover blocking, recoil recovery and hit reaction. Imported rigs vary: hand and shoulder offsets may need adjustment. Pistol aim/fire and rifle locomotion clips are selected via playable blending if the existing avatar is a valid Humanoid. Rifle fire/reload currently use procedural fallback; the longer Guns.zip sequences are staged for future animation editing, not assigned wholesale.
- Last Signal: test deploy, parachute, collect gear and armor, safe zone and end-of-match. Free roam: verify police chase, jail and hospital recovery still work.

## 4. Inspector / code setup for tuning
- `Assets/TBC/Resources/Combat035/WeaponBalance.json`: edit per-slot magazine, fictional damage, cadence, falloff, accuracy, zoom, recovery, and sprint-delay values. Keep the slot order and valid ranges. Runtime loads this config and falls back to built-in values on invalid data.
- `PortArsenal.cs`: ammo, cadence, reload and tuning; `SurveyGear.cs`: input, target ray, view recoil and effects; `CrossfireView.cs`: ADS/view camera; `CombatModels.cs`: optional imported meshes and sockets; `CombatMotionSet.cs`: animation clip asset and runtime playable layer.
- On imported character FBX, Inspector > Rig > Animation Type **Humanoid**, Avatar Definition **Create From This Model**. Apply, Configure and verify the avatar. Do not change a working Clepto rig without a backup. Generic rigs use existing fallback motion.
- Importer creates `Assets/TBC/Resources/Combat035/MotionSet.asset`: inspect pistol/rifle slots and animation previews. Loops for locomotion, non-loop for fire/air clips, root motion kept in place. Runtime movement remains authoritative.
- Imported local weapons: `Assets/TBC/Resources/Combat035/Prefabs/Slot1.prefab` etc.; open in Prefab Mode. Check forward +Z, model root scale, muzzle child and material. Adjust grip/model transform against the character in Play Mode before saving. Keep the original fallback slots untouched. 
- Existing URP Lit PBR materials: use Base Map (color), Normal Map (texture type Normal map), Metallic and Smoothness (roughness inverted to smoothness), AO (linear). No new external material downloads in this revision. Prioritize scanned asphalt, lawn, brick, siding, concrete and bark, and actual high-detail architecture/trees over simply increasing post-processing.
- Use Unity Profiler and Frame Debugger on desktop: compare render-thread/GPU time, batches, shadows and FPS. On iPhone use Balanced first, then Quality; verify no memory pressure or overheating.

## 5. iPhone after desktop pass
1. Stop Play mode. Select **TBC Tools > Export iOS Xcode project**. Build output: `Builds/Build035/iOS`.
2. Select **TBC Tools > Mobile test > Package iOS handoff for GitHub Mac**. Use the generated Build035-iOS-Xcode.zip and .sha256, not 033 or 034.
3. Create a fresh draft release tag `unity-build035-handoff` with both files, keep draft, run the Build 035 iOS workflow from build-001/foundation. This follows the dedicated 033/034 handoff pattern; it does not guarantee runner availability. Inspect preflight and package logs. An unsigned IPA is the workflow output; the owner's existing signing/sideload process is still required.
4. Android test: **TBC Tools > Build Android test APK** produces `Builds/Build035/Build035.apk`.
5. Do not overwrite or delete the tested 033 package until 035 has passed actual device QA.

## Evidence
Python source/fixture checks are not Unity compilation or graphical testing. Run the Actions source checks and local editor/device tests. The current code environment has no Unity editor, Xcode or actual phone; graphics and animation import compatibility cannot be visually verified here.

