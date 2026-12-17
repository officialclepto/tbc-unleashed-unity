# Builds 022–024 — Mobile Horizon
One combined preview update. Build 024 is the scene to open; 022 and 023 are the feature batches that precede it.

## 022 — Control and feedback
- Quick-step while locked onto an opponent: press Space / Evade plus movement (backward by default); costs stamina, cooldown, no invulnerability.
- Collision-side health zones, visible front/rear/side scuffs, speed/power loss, road traction, impact shake and HUD warning.
- Gear has visual recoil and lowered reload pose; these are arcade procedural motions, not motion-captured animations.

## 023 — Street life
- Batches of road-clearance-checked benches and planters, taller mixed conifer and deciduous canopies, reduced mobile foliage shadow cost.
- Uses prior real GIS centerlines, South Park, downtown festoons, Poplar, bridge and weather/interiors. No new photos, building footprints, GLBs or PBR packs in this batch.

## 024 — Phone test
1. Stop Unity Play mode. In GitHub Desktop choose tbc-unleashed-unity, branch build-001/foundation, Fetch origin then Pull origin. Do not discard local imported model files.
2. Open **TBC Tools > Open Build 024 - Mobile Horizon**. Wait for compile. Console must have zero red errors.
3. Play in Editor, verify quick-step on lock, actual vehicle impact, rain/snow and wet handling, navigation, flight, safehouse. Start on Performance graphics then try Balanced.
4. Stop Play. File > Build Profiles > Android > Switch Platform (install Android Build Support, SDK/NDK and OpenJDK in Unity Hub if missing). Check Player Settings > Android > Other Settings: select ARM64 for modern Android; if your older tablet is 32-bit, check its supported CPU and enable ARMv7 if available with IL2CPP. Keep min API supported by your specific device. Build 024 uses your existing Android SDK, signing and architecture settings.
5. TBC Tools > Build Android test APK. Approve missing models only if intended. Output opens in Explorer: Builds/Build024/Build024.apk. Copy APK to Android, install using Files (allow trusted source installation when prompted). If prior app signing differs, Android may reject update; don't uninstall before backing up needed save data.
6. Rotate landscape; test GAS and REVERSE buttons while steering with the left stick (drag vertically to drive also works), BRAKE, simultaneous move + camera + action, lock-on EVADE / GUARD, and time/weather. Record device model, OS, FPS, loading time and the first red error or crash. Native build and device validation remain pending.

## iPhone (after Android baseline)
1. Stop Play, switch File > Build Profiles > iOS, select the installed iOS module. TBC Tools > Export iOS Xcode project. If existing Build024/iOS folder exists, move it aside instead of rewriting it.
2. TBC Tools > Mobile test > Package iOS handoff for GitHub Mac. It opens Explorer at the ZIP; keep both Build024-iOS-Xcode.zip and Build024-iOS-Xcode.sha256.
3. On GitHub, Releases > Draft a new release. Create tag **unity-build024-handoff** targeting build-001/foundation. Attach both files after checking permission to upload your game's assets. **Save draft, do not Publish.** Never upload credentials/signing files.
4. Actions > Build 024 — native iOS handoff. Open run from the Build 024 push. Initial red preflight is expected if the draft isn't ready; click Re-run all jobs once both uploads finish. This is intentionally a cheap Linux preflight before the Mac job. If workflow authorization is blocked, inspect Actions settings and the run logs rather than reusing Build008. The repository's Actions runner availability/quota and build success determine whether it runs.
5. When successful, download **Build024-iOS-unsigned.ipa** from the separate unpublished test draft linked in the Actions run summary. Select it in Sideloadly. The repository is public; never publish the draft or upload the game as a public Actions artifact. Locally sign/install with your own device/account. Do not distribute as a signed App Store build.

## Known limitations
Performance mode runs 30 FPS target and 70% URP rendering scale, Balanced aims for 60 FPS at 88%, Quality 100%; no actual FPS guarantee. Entire city generates at startup; tile culling is not asynchronous streaming. Actual device compilation, URP shader compilation, model orientation and load are not verified in this environment. Existing building and vegetation art is still procedural; exact supplied models and PBR arrive 025+.
