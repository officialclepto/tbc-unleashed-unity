# 048 · Bridge & Waterfront Polish — review candidate
Parent: build-047/city-look at 410f1da141d72f92c078a6b928e8e4a9b511bb5d. Unity 6000.7.0f1 / URP. Does not promote 046 or 047, change the versioned scene, replace the player rig, or release an IPA.

## Install safely on Christopher's Windows PC
1. Finish the current build, exit Play Mode, close Unity. Keep the current project, its local assets, current stash(es), and the previous confirmed-working IPA. Do not discard changes, reset, clean, or force-pull. Back up the project, including ignored owner-local Assets and .meta files, before switching branches.
2. GitHub Desktop: Fetch origin, choose branch `build-048/bridge-polish`. If it warns about local changes, stop and inspect the conflicts. Do not apply or drop the old stash automatically.
3. Extract the separately delivered `TBC-048-Owner-Bridge.zip` into the existing Unity project root (the folder containing Assets, Packages, and ProjectSettings). The ZIP adds only a new folder: Assets/TBC/LocalLandmarks043/Bridge048. Do not replace original model files. The licensed/owner-local source and generated outputs are ignored by Git.
4. Reopen Unity and allow imports to finish. In Edit Mode choose **TBC Tools > Assets > 048 Bridge > Install owner Blue Water Bridge**. Wait for the completion dialog. Choose **Audit both bridge slots**; expect Arch: APPROVED and Truss: APPROVED. Missing/invalid slots use their original procedural spans independently. Older uncontrolled legacy bridge replacements are not used by 048.
5. Press Play in the existing Build033PortHuron scene; compare with 045.1, and test 046/047 settings independently (keep off initially). Screenshots required before export.

## Visual and gameplay acceptance tests (not yet run)
- Riverwalk from both directions, dawn/day/dusk/night, rain and snow: two parallel structures, textured steel/concrete, correct relative placement, no blank planes, holes, floating piers, severe shimmer, or abrupt LOD pop. Check that the deck's road surfaces and lane paint do not fight with source geometry.
- Drive up both approaches, across both original collision decks, around the turnaround, and back. Test on foot and in camera views. No snag, invisible obstacles, missing lane paint, fall-through, or changes in vehicle physics. Source mesh is visual-only; current rail and deck colliders remain authoritative.
- Switch Performance/Balanced/Quality and look at bridge from close/medium/distance; profile frame time, main/render thread, GPU and memory on iPhone 14 Pro Max. Record actual before/after numbers; do not promise 60 fps. Mesh LODs have 112,575 near / 25,804 far total triangles, vs 1,088,082 original. Texture atlas, normal and mask are 2K. Runtime shadows on owner mesh are disabled to limit mobile cost.
- With 047 enabled, set F8 bypass, leave Play, enter a new session with Unity domain reload off; settings and bypass should reset normally. Switch quality tiers repeatedly near lamps and observe fading, no stale lights. 046 movement remains unchanged by 048.
- Regression circuit: Poplar house, Clepto idle/walk/run/arms, vehicle enter/exit prompt, Da Gym fighter, TBC Royal/parachute, Baby Driver, downtown/night lighting, save/reload. Compare baseline. Review console red errors and warnings.
- If bridge visuals fail, leave Play and click **Disable owner bridge (keep source)**, then Play to restore procedural structures. Existing private/generated art is archived locally, not deleted. A new install requires the source pack to remain present.

## Source checks
`python Tools/validate_build048.py`
For the asset pack use: `python Tools/validate_build048.py --pack Assets/TBC/LocalLandmarks043/Bridge048`
Checks validate wiring, placement, binary geometry, bounds, normals, indices, hash and conservative traffic-clearance envelope. They cannot guarantee shader appearance, actual physics or Unity compile.

## Owner asset provenance and compromise
Source supplied by Christopher: Blue_Water_Bridge_Twi.glb, SHA-256 7517f5df820110593fb9f966bf4667939d6a4bcb2f6675a8e2ead109f7d9d587. Original remains unchanged. The scanned/generated artwork is not a survey: its double-hump arch is an artistic interpretation. Both spans were fitted independently to the existing compressed game crossing, retaining the source design; they were not moved onto a new real-world route. Do not treat the offline Blender preview as a Unity screenshot. No new app package until device QA.
