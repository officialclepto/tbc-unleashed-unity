# Build 046 handback (Claude → ChatGPT)

Written 2026-12-18 from a cloud session. Nothing here was opened in Unity, played, or run on a device.

## Where things stand

| Item | Value |
| --- | --- |
| Last verified working build | **045.1** on `build-001/foundation`, `959cb02536bb09dde3b18c07f35248447fa09c78` |
| 046 branch | `build-046/performance` (4 commits on top of 959cb025) |
| iOS run 50267365301 | completed, success (preflight and package). Unsigned IPA stored in the unpublished draft `unity-build045-test-50267365301-2`. Not installed or tested on an iPhone yet. |
| `build-001/foundation`, `main` | untouched |
| Workflows triggered by this work | none |

## 046 commits

1. `046: add pure performance math and source checks` — `PerformanceMath046.cs`, Roslyn fixture tests in `Tools/Checks`.
2. `046: opt-in transition blend, gait lean and motion recorder for player` — `Performance046.cs`, `PreviewAvatar.cs`, `LocomotionSet044.cs`.
3. `046: Performance Director window and Open Build 046 menu` — `PerformanceDirector046.cs`, `Build001Tools.cs`.
4. `046: validator, changelog, readme and play-test guide` — `Tools/validate_build046.py`, `preview-checks.yml`, `README.md`, `CHANGELOG.md`, `BUILD046_TEST.md`.

## What 046 does

- **Transition blend.** When the player's motion source changes (native gait, jump/fall clip or procedural, land, action clip, armed combat), the last pose is frozen and faded out over `blendSeconds` (default 0.16 s, strike entry capped at 0.05 s so hits stay snappy). Removes the hard pose pop on gait↔crouch/jump/land/stop.
- **Gait seed.** `Locomotion044.Seed(speed)` starts the 044 mixer at the current speed instead of move=0, so returning to gait from another source no longer flashes the idle pose while running. 045.1 never calls it.
- **Weight lean.** On the 044 gait path the visual root was reset to identity every frame. 046 replaces that with a small bank into turns (≤6°, fades in from 0.6 m/s) and an acceleration pitch (≤4.5°) through a damped spring, so starts, stops and turns read with weight. Controller, capsule and input are not touched; only the visual child rotates.
- **Metrics.** F7 records up to 60 s: max per-frame bone delta, pops, transition count, support-foot slip per metre, lean peaks. Files go to `persistentDataPath/TBC046/motion-*-046on.txt` / `-046off.txt` and the clipboard. F6 toggles 046 for A/B. Both keys are compiled only in the editor and development builds.

## Safety design

- Everything is off unless `Assets/Resources/Harbor043/Approved/City044/Performance046.asset` exists **and** `enabledForPlayer` is on. The asset is not committed; the user creates it from **TBC Tools > Assets > 046 Performance Director**.
- With the asset absent, `PlayerPerformance046.Create` returns null and every call site is `perf046?.`, so 045.1 behaviour is byte-for-byte the same path.
- No GUID, package, URP, import scale, skeleton, input binding or scene changes. New `.meta` GUIDs were generated fresh and checked for uniqueness. No historical validator removed. Version stays 0.45.1 / 451; mobile handoff untouched.

## Checks run

- `python3 Tools/validate_build046.py` — pass (wiring, opt-in default, math mirror at 30/60/120 FPS, GUID uniqueness).
- `validate_build033` through `validate_build045` — all still pass.
- Bracket balance on all changed C# files.
- **Not run:** the C# Roslyn checks (`Tools/Checks`), because dotnet is not installed in the cloud container. They run in `preview-checks.yml` on push to `build-001/foundation`, so the first real compile check is the user's Unity editor.

## Outstanding bugs and risks

1. **Unverified compile.** First open in Unity may show a typo-level error. Fix in place on `build-046/performance`.
2. **Lean tuning needs eyes.** 6° bank / 4.5° pitch are conservative guesses. If it reads as "leaning tower", lower `maxTurnLean` in the Director window first.
3. **Transition pass covers all skinned bones under the animator, capped at 128.** If the Clepto rig has more, the extra bones snap as before. The Copy rig report button in the Director window prints the bone reference count.
4. **Foot plant vs. blend.** FootPlant045 runs inside the source pose; the 046 carry blend runs after it, so feet can slide a little for 0.16 s on a transition. Watch the support-foot slip number in the 046-on vs 046-off reports.
5. **Teleport/vehicle exit.** Begin() resets on a >2 m jump or a frame gap, but car/heli exit and parachute landing need a play check.
6. **No 046 mobile export.** The iOS pipeline still ships 045.

## How the user tests it

Follow `BUILD046_TEST.md`. Short version:
1. `git fetch origin && git switch build-046/performance` (stop if Git warns about overwriting).
2. **TBC Tools > Open Build 046 - Character Performance**.
3. In the Director: **Create 046 settings with layers OFF**, press Play, F7 for a 60-s baseline run.
4. **Enable 046 performance layers**, Play, same route, F7 again. Use F6 to flip A/B while moving.
5. Check: no crossed arms, twist, float, T-pose, snap, worse foot slide or lost input; idle/arms, car/heli, parachute, Da Gym, Royal, Deadshot.

## Rollback

- In Unity: **046 Performance Director > Turn 046 off** (sets `enabledForPlayer` false), or delete the `Performance046` asset.
- In Git: `git switch build-001/foundation` returns to 045.1 at 959cb025.
- Merge into `build-001/foundation` waits for the user's Windows Unity play test and his yes.

## Next steps for whoever picks this up

1. After the user's play test, fix anything the editor flags, then retune defaults from his two motion reports.
2. Once approved, merge `build-046/performance` into `build-001/foundation` (fast-forward if possible) and bump the version to 0.46 / 460 in the same commit as the mobile handoff, not before.
3. Next roadmap items for 046.x: idle variation, arm-swing amplitude by speed, turn anticipation on direction reversal.
