# Build 008 — First native phone test (Windows Unity + GitHub Mac)
**Do not publish either draft until the owner reviews all contents.** This plan keeps the original GLBs/prefabs on the Windows computer and uses that exact local asset set. It does not require a Mac, Unity credentials in GitHub, an Apple paid developer account for the intended Sideloadly development test, or publishing the generated Xcode source. Xcode compatibility and signing still need to be tested.

## A. Pull Build 008
1. Stop Play. In GitHub Desktop select TBC-Unleashed-Unity on build-001/foundation, Fetch origin, Pull origin. Keep every local imported GLB, calibrated prefab and controller.
2. Return to Unity. Let it compile. TBC Tools > Open Build 008 - Downtown & Waterfront, Play, then Stop. Verify the game and helicopter preview still show your original models.
3. The Android and iOS menu preflight tells you which of 10 model slots are present. Missing slots use fallbacks. Do not discard any local changes or commit all imported models to the public repo blindly.

## B. First Android APK (optional if only an iPhone is available)
1. Unity Hub: confirm Android Build Support, Android SDK & NDK Tools and OpenJDK.
2. In Unity: File > Build Profiles > Android > Switch Platform (or activate profile).
3. Stop Play. TBC Tools > Build Android test APK. Wait until the Console reports Build succeeded.
4. Install the resulting APK on a compatible device:

   E:\UNITY GAMES\TBC-Unleashed-Unity\Builds\Build008\Build008.apk

   There is no upload required. If the old tablet is incompatible, use a supported Android phone or prioritize the iPhone.

## C. First iOS IPA — free standard GitHub Mac runner
1. Unity Hub: verify iOS Build Support. In Unity: File > Build Profiles > iOS > Switch Platform/activate. Stop Play. TBC Tools > Export iOS Xcode project. Unity exports the active local project including imported models and writes the build identity manifest to the export. If an older Build 008 export exists, move that folder aside instead of deleting it.
2. After the successful export, select TBC Tools > Mobile test > Package iOS handoff for GitHub Mac. Confirm the package and review reuse rights. It opens the folder:

   E:\UNITY GAMES\TBC-Unleashed-Unity\Builds\Build008

   It contains:
   - Build008-iOS-Xcode.zip
   - Build008-iOS-Xcode.sha256
   - iOS/ (local Xcode source, do not commit)

   Do not upload if the export includes any asset you cannot share with the build service. Do not include credentials or signing files. Each ZIP must be below GitHub's 2 GiB per-release-asset limit.

3. In the **officialclepto/tbc-unleashed-unity** GitHub repository, open Releases > Draft a new release. Choose/create a tag named exactly `unity-build008-handoff`, target `build-001/foundation`. Release title can be "Build 008 Xcode handoff — DO NOT PUBLISH". Attach ONLY the two files above. Click **Save draft**, not Publish. Draft input is visible to repository maintainers rather than public readers. Do not upload the entire Unity project.
4. On GitHub Actions, open "Build 008 — native iOS handoff". The first preview-branch push starts a job; it intentionally reports a waiting-for-handoff error until the two files are saved. Use **Re-run failed jobs** after uploading them. If the first run was never triggered, commit a small change to the workflow from the preview branch, which triggers the push event. The Run workflow button may not be available because the main branch is intentionally untouched.
5. The standard GitHub macOS runner downloads the draft files using its repository token, checks SHA256, validates paths and export identity, builds a real unsigned device app with Xcode, checks the arm64 executable and UnityFramework and packages it. It creates a **separate draft test release** with `Build008-iOS-unsigned.ipa` and its checksum. It never publishes the ZIP or the IPA. If permissions or SDK/toolchain fail, report the error; do not add Apple or Unity passwords.
6. On GitHub > Releases, open the new **TBC Unleashed Unity Build 008 — iOS test** draft. Download the IPA. In Sideloadly on Windows select this IPA, connected iPhone 14 Pro Max and your existing local signing method. No Apple ID password is required by GitHub or by ChatGPT. Sideloadly signs locally; you may need iOS Developer Mode and to trust the developer profile. The unsigned IPA is not installable until signed.
7. If it works, remove the draft handoff after confirming the result, or keep it unpublished for troubleshooting. Only publish a reviewed output release when you intentionally want other people to download it; NEVER publish handoff source. APK can be attached to the reviewed output draft later.

## Device test and feedback
- Run Performance first (fresh mobile default, 30 FPS target); after 5-10 minutes try Balanced then Quality (60 FPS targets).
- Record launch success, FPS, graphics artifacts, heat, crashes, controls with two fingers, safe-area HUD, camera, car direction and brake, NPC walking, F-equivalent STRIKE and both maps.
- Record the device type and OS version; test 15 minutes of continuous driving and walking. Actual measured performance may differ from the targets.
- Report a screenshot/video and any red Unity Console/Android logcat/Xcode error lines.
- Verify the local assets appear, including parked helicopter. Neither helicopter flight nor visible vehicle damage nor new pedestrian vehicle collisions is promised by this pipeline.
- If the full cloud Unity build path is desired later, first review the Unity license activation approach, exact editor availability, importer package manifest, and approved model/LFS access. Do not paste secrets into chat or Git.

## Next gameplay work
009–010: helicopter enter/exit, flight controls, landing and collision; proper pedestrian vehicle contacts; hit reactions, better fighting animation assets, visible vehicle damage and accurate safehouse using owner references; prioritize based on device test.
011–013: QGIS georeferenced road/elevation/building/shoreline data and streaming, bridge/landmark integration, expanded neighborhoods and optimized props.
Further: enterable structures, missions, vehicle systems, UI/audio, asset polish, repeatable native CI. Build numbers depend on results and assets.
