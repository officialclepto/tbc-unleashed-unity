# Build 045 — Motion & Detail

Source candidate on build-001/foundation, Unity 6000.7.0f1. The verified 044 follow-up (4ff56501f6129817773dcc8d4b1221810e822b10) remains the recovery reference. No imported meshes, source animations, saved scenes, road graph, package manifest or project settings were changed. The 044 local gait selection and landmark installs remain intact.

## Install and test the baseline
1. Close Unity. From the existing project in Command Prompt run `git fetch origin && git merge --ff-only --no-autostash --no-overwrite-ignore origin/build-001/foundation`. If blocked, stop and send the named files. Do NOT discard changes, reset, pop the stash, or import the landmark ZIP again.
2. Reopen Unity and let asset indexing finish. Verify there are zero red Console errors. Open **TBC Tools > Open Build 045 - Motion & Detail**.
3. Play free roam with the existing 044 native gait first. Try idle, slow walk, sprint, stop, turning, hills, crouch, jump and land. Casual movement has softer acceleration and blending; the generic rig has conservative local foot-contact correction when walking. If it looks wrong, stop Play and turn off Generic foot contact assist in Motion Studio. Compare the hedge, grass, close pavement and night lighting.
4. Check McMorran/Bank/Sperry, Poplar porch and garage, car and helicopter, refuel and tow, Da Gym, Deadshot, Royal parachute/landing and Baby Driver. Confirm controls and gameplay match the working 044 build.

## Optional 045 animation motion studio (no rig conversion)
1. Stop Play. **TBC Tools > Assets > 045 Motion Studio**.
2. Click **Check temporary humanoid mapping**. It copies the skinned bone hierarchy to a temporary preview scene, builds an avatar and checks all required mapped bones. Nothing in the original Clepto asset changes. If rejected, leave the 044 gait active. Optional: try the temporary T-pose checkbox and check again. If still rejected, click Copy rig diagnostics and share the text.
3. Click **Find humanoid gait suggestions**. In the source motion's Inspector preview select three distinct *looping, in-place*, forward idle/walk/run clips. The editor excludes preview copies; it cannot infer visual quality. If no compatible clips found, use the object fields to select actual humanoid clips.
4. **Bake gait candidate (does not enable)**; this samples exact local rotations from the temporary skeleton and stores a separate local bank. Only after success click **Enable 045 gait for next Play**. Compare against 044. Tune cycle distance for foot sliding and re-bake to save a new candidate. Disable 045 gait if worse; the 044 configuration is retained.
5. Optional action clips: preview Human Basic Motions/Brawler/Fighting Motions clips; choose a humanoid single jab/cross/hook/kick/crouch/jump/land clip with compatible motion timing. Bake one action and only then opt in to action previews. Check each action individually, including return to walk. Actual hit timing and movement are unchanged. Not every downloaded clip is suitable or humanoid. The new bank is local, not a copy of the licensed source assets in Git.
6. Do not enable samples for export until the character looks correct in Play. An unsuccessful temporary mapping is not an instruction to change the source rig.

## iPhone / Android test
Use the same mobile export and handoff procedure as 044 only after completing the baseline Play tests. New export path is Builds/Build045/iOS, and ZIP/checksum are Build045-iOS-Xcode.zip and Build045-iOS-Xcode.sha256. Create an unpublished draft with tag unity-build045-handoff and both files. Use the Build 045 native iOS test workflow on build-001/foundation; if needed re-run all jobs on its initial preflight run after upload. Download the unsigned IPA from the separate test draft and sign locally. Android export Builds/Build045/Build045.apk. Both have version 0.45.0, build 450 and unchanged app identity. Preserve 044 exports and do not publish the input draft.

Source/math checks are not engine compilation or actual rendering. Retargeting success, foot correction, graphical quality and performance must be verified locally. Do not force import new landmark geometry or enable a full weather/vehicle engine package during this update.
