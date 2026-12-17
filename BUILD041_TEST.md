# Build 041 — Overdrive (mobile preview)

Start from the existing Build 040 `build-001/foundation` project (base commit 15e5c842d63c381932c3ad9f401cb3bf06ef4d98). Close Unity, back up or commit local source changes, then copy the source overlay files into the project root, preserving folders. Do not create a new project or delete previous local asset packs. Use the same Unity editor version as 040. If the source update is already present on the development branch, pull the branch instead of applying the ZIP overlay.

1. Open the project. Wait for script compilation and inspect Unity Console for red errors.
2. Download **TBC-041-Overdrive-Art.zip** from the owner handoff. In Unity choose **TBC Tools > Assets > Import Build 041 Overdrive pack** and select that ZIP (do not manually extract). Wait for the import. Review any humanoid avatar warnings.
3. Choose **TBC Tools > Open Build 041 - Overdrive**, then Play. Current shared runtime uses the existing city scene. The prior environment, cast and combat packs remain local; retain them.
4. The launch sequence should show the selected red/white studio signature, then the bridge menu. Confirm the mode cards and buttons are interactive; Story Mode is visibly in development.
5. Free Roam: start near Poplar, test steering, enter/exit prompt, phone, map, gear and settings. Check random weather, manual override and sprint lock; look at house windows in evening.
6. TBC Royal: drop early and late, test freefall, steer, deploy, loot. Bots start unarmed and must reach a shared cache. Test circle, replay and return to city.
7. DA GYM: select an installed fighter, test bag and sparring, guard, punch/kick, round transitions and retry. Inspect rigs for twisted limbs or feet sliding. Six fighters and 21 source motions are packaged, but imported avatar/clip validation can reject incompatible assets. Fallback animation remains.
8. BABY DRIVER: three AI rivals plus player, three laps, track boundaries, countdown, placing, reverse and restart.
9. DEADSHOT: verify target and hit feedback, then return to Free Roam and re-test older 040 systems.
10. On iPhone 14 Pro Max test safe area, simultaneous joystick/aim/fire touches, stability, texture memory and thermals. Start with Balanced quality; compare quality settings before deciding to raise fidelity.

Only after Unity playtest: use **TBC Tools > Export iOS Xcode project**, then **TBC Tools > Mobile test > Package iOS handoff for GitHub Mac**. Attach the new Xcode ZIP and SHA256 to draft tag `unity-build041-handoff`; manually dispatch the **Build 041 iOS** workflow. Do not reuse old Build 040 handoff. Android menu produces Build041.apk. The source checks alone do not build an IPA or certify device FPS.

Owner artwork and converted models are local-only; unused environment assets and additional animation files intentionally remain unimported. No HDRP migration; retain URP and existing 036 cloud/lighting systems. No guarantee of reference-render fidelity or device performance before actual screenshots and profiling.
