# Build 046 — Character Performance (play test)

Source candidate on **build-046/performance**, cut from the verified 045.1 checkpoint `959cb02536bb09dde3b18c07f35248447fa09c78`. Unity 6000.7.0f1. Nothing here changes imported models, clips, the Clepto prefab or controller, scenes, packages, project settings, input bindings, combat hit timing or the mobile version (still 0.45.1 / 451). Everything new is opt-in. With the 046 layers off, or with no 046 settings asset, Clepto moves exactly like 045.1.

## What 046 adds
1. **Smooth transitions.** When Clepto switches motion system (walking/running, jump, crouch, landing, a strike, parachute air and landing, armed combat), 046 freezes the last pose and fades out of it over 0.16 s instead of snapping. Strikes use 0.05 s so punches still snap out on time. After a jump, crouch or strike, the 044 gait resumes at the blend that matches his speed instead of flashing the idle pose while running.
2. **Weight and lean.** He banks into turns based on how fast he is moving and turning (max 6°), pitches forward when bursting off the line, carries a slight forward lean at running pace, and rocks back then settles when stopping hard. Only the whole-body root tilts; arms, hips and spine stay native, and the protected 045 leg layer and foot contact run unchanged.
3. **Motion recorder and A/B.** In the editor, F6 flips live between 046 and 045.1 motion. F7 records 60 seconds of movement metrics and saves a report (also copied to the clipboard).

## Install (keep your local art safe)
1. Close Unity. In Command Prompt, in `E:\UNITY GAMES\TBC-Unleashed-Unity`, run:
   `git fetch origin && git switch build-046/performance`
   If Git says local files would be overwritten, stop and send the file names. Do not discard changes, reset, clean or pop the stash.
2. Reopen Unity, wait for import, and confirm zero red Console errors.
3. **TBC Tools > Open Build 046 - Character Performance.** This opens the usual Port Huron scene plus the 046 Performance window.

## Play test (about 10 minutes)
1. **Baseline first.** In the 046 window click **Create 046 settings with layers OFF**. Press Play. Press **F7**, then run this route for 60 seconds: stand still 3 s, walk forward, sprint, hard stop, sprint into a 90° turn, a full U-turn, jump while running, crouch and stand, two punches, then run again. The report saves when it ends. Stop Play.
2. **046 on.** Tick **046 layers enabled**. Press Play, press F7 and repeat the same route. Stop Play.
3. Press Play once more and walk/run around while pressing **F6** to flip between 046 and 045.1. Look for:
   - Turns: a lean into the turn that looks natural, not tipsy. If too much, lower **Max turn lean**.
   - Starts and stops: a small forward burst and a settle on stopping. If it bobs, lower **Stop settle bounce**.
   - Jump, landing, crouch, punches and parachute landing: no pose pops. Punches must still land on time.
4. Check that nothing regressed with 046 on: idle, arms normal (never crossed), car and helicopter enter/exit, parachute, Da Gym round, one Royal match start and drop, Deadshot. Then return to free roam.
5. Click **Copy last motion report** (or **Open reports folder**) and send both reports and a short screen recording. Compare: **Pops** should drop, **Support-foot slip** should be no worse than the baseline.

**Pass:** zero red Console errors; no crossed arms, twisting, floating, T-pose, invisible model or lost input; pops fewer than baseline; foot slip no worse than baseline; all modes still enter and exit.

## If anything looks wrong
Stop Play and click **Turn 046 off (back to exact 045.1 motion)**, or untick the two layer boxes separately to find which one causes it. To go fully back to the 045.1 code, close Unity and run `git switch build-001/foundation`. The 044 Locomotion Lab and 045 Motion Studio settings are untouched.

## Mobile
No 046 iPhone or Android export yet. After your Windows play test approves 046, it is merged into build-001/foundation, then a separate 046 export path, version and workflow are added. The 045.1 handoff and IPA stay as they are.

Source and math checks are not engine compilation, rendering or device validation.
