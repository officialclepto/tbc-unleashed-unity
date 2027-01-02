# Build 033.1 — first iPhone test

We are freezing gameplay at Build 033. The hotfix restores green grass and hardens the native iOS path. The known Build 030 art ZIP stays installed; do not reinstall it just for this update. This guide is for the owner's Windows PC, Unity 6000.7.0f1, GitHub Desktop, and the iPhone 14 Pro Max. It is a staged test, not a promise that untested Unity, Xcode, or device signing will succeed.

## 1. Pull and verify the hotfix

1. Stop Play and save your work. In GitHub Desktop select `tbc-unleashed-unity` and branch `build-001/foundation`. Fetch origin, then Pull origin. Do not discard your imported local models or generated controllers. If GitHub Desktop reports conflicts, stop and send a screenshot before continuing.
2. Unity Hub > Installs > Unity 6.7 LTS (6000.7.0f1) > Add modules: make sure iOS Build Support is installed.
3. Open Unity, wait for compilation. Open **TBC Tools > Open Build 033 - Breakline**. Press Play. Confirm **033.1 BREAKLINE**. Check grass in dry daylight (cycle B/weather and L/time if needed; accumulated snow may take time to melt). Check that the asphalt and existing assets still look right. Check the Console for red errors. Stop Play.

## 2. Generate the fresh device export on Windows

1. Open `E:\UNITY GAMES\TBC-Unleashed-Unity\Builds\Build033` in File Explorer. If an `iOS` directory already exists, rename it to `iOS-old` (choose another unused backup name if needed). Do not delete it. This avoids accidentally reusing a stale export.
2. Unity: **File > Build Profiles > iOS > Switch Platform**. If necessary add an iOS build profile first. Let assets reimport. No Mac or Apple developer credentials are needed for this Windows export.
3. Choose **TBC Tools > Export iOS Xcode project**. The tool selects the 033 scene, bundle identifier, device SDK and version 0.33.1. Accept the model-slot dialog only if missing entries are expected; otherwise cancel and restore your local models. Wait until Unity reports the Xcode export completed. This does not generate an IPA.
4. Choose **TBC Tools > Mobile test > Package iOS handoff for GitHub Mac**. Confirm Package; confirm Replace only to replace the previous local ZIP and checksum with this fresh export. Wait for Handoff prepared. Do not manually compress the iOS directory.
5. Locate these exact files (enable File name extensions in Explorer):

   `E:\UNITY GAMES\TBC-Unleashed-Unity\Builds\Build033\Build033-iOS-Xcode.zip`

   `E:\UNITY GAMES\TBC-Unleashed-Unity\Builds\Build033\Build033-iOS-Xcode.sha256`

   The ZIP must be below 2 GiB and contain the newly generated `tbc-handoff.json` with revision 033.1. Keep all builds and exports out of Git commits.

## 3. Upload the two files to a NEW unpublished draft

1. While signed in to GitHub as the owner, go to https://github.com/officialclepto/tbc-unleashed-unity/releases/new
2. Choose a tag, type **unity-build0331-handoff**, and select Create new tag. Target **build-001/foundation** rather than main. Title: **Build 033.1 iOS handoff**.
3. Drag the two files from Step 2 into the release attachments area. Wait for both uploads to finish (large ZIPs can take time).
4. Click **Save draft**, not Publish release. Never publish the Xcode ZIP; it contains compiled local game assets and generated source. The repository is public, but the draft is intended to remain available only to authorized maintainers.

## 4. Run the Mac workflow

1. Go to https://github.com/officialclepto/tbc-unleashed-unity/actions/workflows/build033-ios.yml
2. Select the newest **Build 033.1 — native iOS test** run from the hotfix push, not an older 033 run. It initially fails at preflight while waiting for the new handoff; this is intentional and no Mac is started.
3. After Step 3, use **Re-run jobs > Re-run all jobs**. If a manual Run workflow option is visible, selecting branch build-001/foundation also works. Do not run on main. If the workflow is not shown in the sidebar, use the hotfix commit's checks or the direct run link.
4. Open the run. Preflight must pass, then the **package** job must start on macos-26. The job downloads and verifies the ZIP, restores lost Unix execute bits, compiles in Xcode without signing, verifies device arm64 and version 0.33.1, and creates a separate output draft. Compilation can take time; the job has a 95-minute timeout. Standard public-repo hosted runners do not require you to supply a Mac or Unity/Apple license credentials to GitHub.
5. Success means **both** preflight and package succeeded. Green preflight alone is not a compiled IPA. If the job fails, send the run URL and the failed step, not another export until we diagnose it.

## 5. Install on iPhone with Sideloadly

1. Open https://github.com/officialclepto/tbc-unleashed-unity/releases while signed in. Find the separate draft named **TBC Unleashed Build 033.1 — iOS test**, tagged unity-build0331-test-... . Download **Build033-iOS-unsigned.ipa**. Do not download the Xcode input ZIP as the app.
2. Plug the unlocked iPhone into Windows, accept Trust This Computer if prompted, and open Sideloadly from your existing installation. Select the phone and load the unsigned IPA. Sign in with your Apple ID within Sideloadly, not in GitHub or chat. Leave the normal Apple ID sideload signing settings unless Sideloadly identifies an actual problem. Press Start.
3. Follow the phone's prompts to trust the developer profile and enable Developer Mode if required, then launch the app. A personal/free Apple account may need periodic re-signing. A successful Xcode build is not proof that Sideloadly or the device will accept or launch it.
4. Start with Performance or Balanced quality. Record FPS, touch response, startup, textures, driving, camera and whether the app crashes. Do not purchase an Apple Developer membership just to attempt these steps.

## If anything stops

| Stage | What to send |
| --- | --- |
| Unity import or export | First red Console error, including filename, and whether iOS is active |
| Packaging | Full error and archive size |
| GitHub preflight | Run link and screenshot of the draft's tag/attachments (no credentials) |
| Mac compile | Run link and first Xcode error or failed step |
| Sideloadly | Exact error text, with Apple ID/credentials redacted |
| Installed app crashes | iPhone model, iOS version, and when it crashes |

We'll address the failing stage instead of repeatedly rebuilding the entire game. No new features until the first native IPA launches on the phone.
