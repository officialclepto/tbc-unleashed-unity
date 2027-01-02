# Build 043 — Harborline recovery
Unity 6000.7.0f1 • Native 0.43.0 (430) • source candidate, not yet engine-compiled or phone-tested

## Recovery after failed visual QA
The 043 converted landmarks were visibly distorted or rotated in Unity. Recovery restores the 042 world geometry, road anchors, riverwalk, bridge and animation playback; the new branding, contextual HUD and safehouse/vehicle services remain in the source. No original or generated owner asset is deleted. Do not build an IPA/APK until the Windows Play test passes. The menu **TBC Tools > Assets > Quarantine 043 generated landmarks** moves only generated Resources prefabs back to the local source folder, preserving metadata. The install command now imports branding only; the seven converted models are deferred pending individual visual approval. Existing licensed packages, original Meshy uploads and stash remain untouched. Do not use the previous 043 model pack for live landmarks.

## Install safely
1. Close Unity. Back up the whole existing project (including .git, Assets, Packages, ProjectSettings and untracked imported packages). Do not discard changes or restore the old stash wholesale. GitHub Desktop: Pull origin on build-001/foundation. If blocked, stop and report the conflicting paths. Build 042 exports are unchanged.
2. Extract **TBC-043-Harborline-Assets.zip** into the project root (the root already contains Assets). It only adds Assets/TBC/LocalLandmarks043. It does not replace 041/042 assets.
3. Open Unity and wait for imports. Choose **TBC Tools > Assets > Quarantine 043 generated landmarks**, then **TBC Tools > Open Build 043 - Harborline**. Branding is preserved; no need to reinstall the previous ZIP.
4. In Package Manager, verify the suggested animation and living-room packs were actually imported (not just downloaded in My Assets). **TBC Tools > Assets > Build 042 Asset Workbench** can audit and find local humanoid clip candidates. Preview in Inspector: in-place forward walk and run, idle, freefall and glide. Select the exact clip in the workbench and copy into its slot. Generic/legacy clips are rejected; configure a valid Humanoid Avatar in FBX Rig tab. No forced changes to Clepto's existing rig. Without clips, the previous fallback remains.
5. Select the furniture-only prefab/group from the vintage living room (not its whole demo scene). Choose **TBC Tools > Assets > Bind selected living room prefab (043)**. Check size and colliders in Play. Fallback room remains if not bound. Clothing and weapon inventory storage are reserved for future wardrobe work.

## Play test (stop if a red Console error appears)
- Menu: new full-screen panel layout and logo, Free Roam and all four modes, settings/resume on both 16:9 and iPhone aspect ratios. Old intro/studio branding retained. Verify selected icon in Player Settings > iOS and Android.
- Walk away from car, house and arena: no blue ENTER icon. Approach the coupe, helicopter, front porch and retail entrance: correct contextual label. Walking away hides the icon; touch hotbar still shows fists and guns.
- Walk/run/idle: 042 motion playback is restored for recovery. Check it against the previously working build. Do not change rigs or rebind clips during recovery.
- Poplar: enter porch; leave only at door; sleep heals/saves time after wanted clears. If wanted, hide inside for 18 seconds. At cash safe transfer $100 to/from local saved balance. Garage door lifts near a car, repair triggers when slow and parked inside; confirm through all three driving cameras.
- Fuel: stop beside a pump, USE/REFUEL begins 4-second hose sequence; cancel without charge. $2.25 per missing percent, cost on completion. Empty car outside pump area for 14 seconds tows to station; $175 release includes 20% fuel. This is a session-local impound (reset/mode selection clears it).
- Visit Poplar, McMorran, Sperry, Edison waterfront, the bank, the bridge and lighthouse. Verify the previous 042 geometry and gameplay; the new landmark models and expanded coast are intentionally disabled.
- After sunset, confirm the restored 042 street lamps and bounded light pools. Inspect actual iPhone FPS/thermals before raising quality. 
- Retest Da Gym, Royal, Deadshot and Baby Driver. 042 fighter helper filter and parachute remain. 
- Source checks: Tools/validate_build043.py; QGIS Python Tools/audit_harbor043_qgis.py. Engine compile and visual QA required.

## Mobile exports
Android: switch to Android in Build Profiles, TBC Tools > Build Android test APK. Output Builds/Build043/Build043.apk. For iOS switch to iOS; TBC Tools > Export iOS Xcode project; then TBC Tools > Mobile test > Package iOS handoff for GitHub Mac. Upload Builds/Build043/Build043-iOS-Xcode.zip and Build043-iOS-Xcode.sha256 to an unpublished release draft tag **unity-build043-handoff**. Do not publish the source/export draft: imported third-party assets may have redistribution restrictions. GitHub workflow **Build 043 — native iOS test** on build-001/foundation, re-run all jobs after both files finish upload. Preflight skips the Mac job until the draft is complete. Download unsigned IPA from separate draft after a successful Xcode job; sign locally with Sideloadly. No IPA/APK has been compiled in the assistant environment.

## 043 visual polish — isolated Edison and Poplar update
- Pull the source update with Unity closed. Stop if Git reports a conflict. Do not reset or discard local changes.
- Extract **TBC-043-Visual-Polish.zip** into the existing Unity project root (contains Assets). It adds only Assets/TBC/LocalLandmarks043/EdisonDetail.
- Reopen the project, wait for import, choose **TBC Tools > Assets > Install detailed Edison statue (043 polish)**. It creates a separate local prefab, never reuses the quarantined seven-landmark converter. No automatic installation on build or scene load.
- Press Play and visit the Edison plaza. Compare original textured statue from front and rear, verify that the pedestal sits on the plaza and has no duplicate base. If necessary, exit Play and select **Disable detailed Edison statue (043 polish)**; it moves the generated prefab outside Resources and preserves the original sources.
- Inspect the new broadleaf hedges at Poplar and waterfront; approach the porch and use the existing entry marker. The left and right plant groups leave an opening at the stairs. No plant colliders or changes to the gameplay / terrain / lighting pipeline.
- Test iPhone balanced quality before fresh APK/IPA export. The statue LODs have 125,000 and 21,999 triangles plus a 2048-pixel color map. Source/mesh checks and standalone Blender asset previews are not Unity device QA. The export workflow stays on 043.0; export again, rather than reusing the previous ZIP.
