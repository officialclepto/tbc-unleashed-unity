# Build 045.1 — Motion & Detail

Source candidate on build-001/foundation, Unity 6000.7.0f1. The verified 044 follow-up (4ff56501f6129817773dcc8d4b1221810e822b10) remains the recovery reference. No imported meshes, source animations, saved scenes, road graph, package manifest or project settings were changed. The 044 local gait selection and landmark installs remain intact.

## Install and test the baseline
1. Close Unity. From the existing project in Command Prompt run `git fetch origin && git merge --ff-only --no-autostash --no-overwrite-ignore origin/build-001/foundation`. If blocked, stop and send the named files. Do NOT discard changes, reset, pop the stash, or import the landmark ZIP again.
2. Reopen Unity and let asset indexing finish. Verify there are zero red Console errors. Open **TBC Tools > Open Build 045 - Motion & Detail**.
3. Play free roam with the existing 044 native gait first. Try idle, slow walk, sprint, stop, turning, hills, crouch, jump and land. Casual movement has softer acceleration and blending; the generic rig has conservative local foot-contact correction when walking. If it looks wrong, stop Play and turn off Generic foot contact assist in Motion Studio. Compare the hedge, grass, close pavement and night lighting.
4. Check McMorran/Bank/Sperry, Poplar porch and garage, car and helicopter, refuel and tow, Da Gym, Deadshot, Royal parachute/landing and Baby Driver. Confirm controls and gameplay match the working 044 build.

## Protected 045.1 gait hotfix
The 045 Play test exposed crossed arms with a valid temporary humanoid avatar. A valid mapping does not guarantee a natural pose. Old full-body samples are blocked automatically. The installed local bank stays intact.
1. Stop Play. Confirm the native three clips are enabled in **044 Locomotion Lab**. Play once and check that idle/arms are normal, then stop.
2. Open **045 Motion Studio**. If the existing Walk/Run bank has six unique leg roles, click **Enable protected 045 leg gait**. No rebake is needed. The previously sampled idle is not used. Stride and timing follow 044. Only thigh, shin and foot on each side can be blended, at up to 45% weight and only while moving; excessive mismatches skip the entire optional layer. Native idle, hips, upper body and all other motion remain intact.
3. Test idle, walking, turning, running and stop. Disable protected 045 gait if any lower-body pose looks worse. If unavailable, keep 044 enabled; no source import change needed.
4. For a fresh candidate, use Check temporary humanoid mapping and Find humanoid gait suggestions. Select distinct looping forward in-place clips and bake, then opt in as above. Generic full-body action samples are blocked until calibrated; legacy combat remains active. No new source imports or rig conversion required.

## iPhone / Android test
Use the same mobile export and handoff procedure as 044 only after completing the baseline Play tests. New export path is Builds/Build045/iOS, and ZIP/checksum are Build045-iOS-Xcode.zip and Build045-iOS-Xcode.sha256. Create an unpublished draft with tag unity-build045-handoff and both files. Use the Build 045 native iOS test workflow on build-001/foundation; if needed re-run all jobs on its initial preflight run after upload. Download the unsigned IPA from the separate test draft and sign locally. Android export Builds/Build045/Build045.apk. Both have version 0.45.1, build 451 and unchanged app identity. Preserve 044 exports and do not publish the input draft.

Source/math checks are not engine compilation or actual rendering. Retargeting success, foot correction, graphical quality and performance must be verified locally. Do not force import new landmark geometry or enable a full weather/vehicle engine package during this update.
