## 048 · Bridge & Waterfront Polish (source candidate)
- Added validated owner-local bridge install/audit/disable with two independent spans, PBR textures, near/far LODs and no visual mesh colliders. Keep the original deck, ramp, railing, road paint and return plaza.
- Correct legacy blind replacement that could suppress road markings and batch imported geometry. Fall back per span without overwriting owner models.
- Reset 047 static look/bypass state on each Play session, reuse light assignment buffers, and retain existing 046 locomotion.
- Private model pack tested offline; original model retained. No Unity compile, gameplay, phone or export verification yet.

## 047 · City Look (source candidate, branch build-047/city-look, cut from build-046/performance)
- Opt-in 047 City Look window (TBC Tools > Assets > 047 City Look, or TBC Tools > Open Build 047 - City Look) with one local settings slot. No slot, look off, or F8 bypass = exact 045.1/046 lighting. No scene, URP asset, renderer, material, model, package, input binding or mobile identity change (F8 is an editor and development-build QA key only).
- Dusk lamps: street, shop/porch and Huron Avenue overhead lights fade on from 17:21 to 18:21 on the game clock and off from 05:36 to 06:30. In 045.1 they snapped on at 19:00, so the streets were dark with every lamp off for the hour after the 18:00 sunset, and the 17:48 dusk preset showed no lamps at all. The overhead festoon bulb glow follows the same ramp; window glow already followed the sky.
- Light pools: pooled lights fade (0.45 s) and keep their slot while the lamp stays among the nearest, so pools no longer pop as Clepto moves. Quality shows 8 street and 4 shop pools (045.1: 4 and 3); Balanced keeps 4 and 3; Performance keeps none. All pooled lights stay shadowless.
- Time-of-day grade (survey city only): white balance and split tone that is cool at night and warm at golden hour, night exposure 0.30 instead of 0.55 (no milky night), lower noon exposure under fresh snow, overcast desaturation. Runs after the 045.1 overrides, so turning 047 off restores them on the next refresh.
- Matched before/after capture: in Play, one button takes noon, dusk and night with 047 off and on at the current camera framing, records frame time and lamp/pool state, and saves PNGs plus a report.
- New engine-independent look math with C# checks (Tools/Checks) and Tools/validate_build047.py fixtures. Static/math checks only; Unity compile, Play, screenshots and iPhone profiling pending. No 047 mobile export yet; 0.45.1 / 451 unchanged.

## 046 · Character Performance (source candidate, branch build-046/performance)
- Opt-in 046 Performance Director (TBC Tools > Assets > 046 Performance Director) with one local settings slot. No slot or layers off = exact 045.1 motion. No clip, rig, controller, prefab, scene, package, input binding or mobile identity change (F6/F7 are editor and development-build QA keys only).
- Smooth transitions: the last rendered pose is frozen and crossfaded out (0.16 s default) whenever Clepto changes motion system: native gait, jump/crouch/landing, strikes (0.05 s so punches keep their snap), parachute air and landing, armed combat. Teleports, pauses and vehicle exits never blend from a stale pose. The 044 gait now resumes at the speed-matched blend instead of ramping up from idle after an interruption (046 only).
- Body lean: bank into turns from real turn rate and speed (35% of physical lean, 6 deg max), forward pitch on acceleration, slight forward posture at running pace, and a damped spring settle on hard stops. Applied to the visual root after the protected 045 leg layer; arms, hips and spine stay native.
- Motion recorder and live A/B for desktop QA: F6 toggles 046 vs 045.1, F7 records 60 s of metrics (turn rate, lean, motion-source switches, pops, support-foot slip per meter) to a report file and the clipboard.
- New engine-independent motion math with C# checks (Tools/Checks) and Tools/validate_build046.py fixtures. Static/math checks only; Unity compile, Play and device QA pending. No 046 mobile export yet; 0.45.1 / 451 unchanged.

## 045.1 · Protected gait hotfix
- Device-owner Play test exposed crossed arms in 045 full-body retargeted idle. Old full-body banks are blocked until explicit leg-only re-approval. Native 044 animation evaluates first; no candidate idle, hip, spine, shoulder, arm or hand rotation is applied. The moving layer blends only six verified leg joints and rejects large mismatches; native 044 remains if no compatible layer. Generic action samples are blocked pending rig-specific calibration.
- Mobile version 0.45.1 / 451; same 045 output folder/tag; stale 045.0 exports rejected. Existing source models, local animation banks and 045 graphics retained.

## 045 · Motion & Detail
- Reversible temporary humanoid mapping and sampling of compatible local gait/action clips into exact-rig quaternion bank; 044 remains the fallback.
- Smooth casual movement and gait weights, bounded generic foot-contact correction, crouch/landing overlays and optional locally baked action poses. No change to the combat hit windows.
- Irregular near/distance foliage meshes, varied grass and distance-faded ground detail, modest exposure tuning. Existing landmark and gameplay placements retained.
- Separate 0.45.0 / 450 native mobile export and 045 handoff validation. Static source and math checks only; local engine compilation and visual/device checks pending.

## 044 · Downtown Renaissance follow-up
- Larger road-clear McMorran footprint and entrance marker, with safe fallback and world reservations. No change to the installed asset or map graph.
- Rig-specific native locomotion discovery, exact skinned-bone rotation-only copies, explicit enable/disable and copyable diagnostic report. Humanoid suggestions exclude preview clips. Actual retargeting and Play QA remain pending.

## Build 043 recovery
- Restored the 042 world visuals, old bridge, original landmark sites and motion playback after failed landmark visual QA; suspend automatic landmark generation. Preserve new branding, services, source art and local packages.

## 043 · Harborline (source candidate)

- Owner local FBX landmark and PBR importer; 7 mobile-budget landmarks with original local fallbacks. Compressed road anchors checked with QGIS; boardwalk, beach and night festoons.
- New title menu and separate iOS / Android application icons, including adaptive Android foreground/background.
- Contextual enter and service prompts, porch entry, optional living room prefab, saved cash safe and timed police hide; animated garage door, repair, staged paid refuel and session-local tow/impound.
- Optional imported humanoid idle/walk/run retargeting with loop crossfade, candidate discovery; existing air and combat fallbacks preserved.
- Isolated 043 iOS/APK export and workflow; static validation only, actual compile/Play/device pending.

## 040 · River City (036–040 consolidated source preview)

- Added joint-overlay collapse, flinch, kick, restraint and escape game state; fictional police return fire; existing hospital/jail flow preserved.
- Soft aim assist adjusted; high-damage headshots, separate glass hit volumes, fragment particles and traffic occupant proxies; player car fuel/refill.
- Three independent source-water/road bascule spans, gated cycles and ambient passing boats; Sperry's, McMorran clock/plaza, fictional River National Bank facade, Delhut townhouse variants and three fuel sites.
- Poplar interior checkpoint, McMorran timed hockey shootout, optional cast importer and three friendly delivery contacts. Existing baseball, sparring, weather and Last Signal kept.
- Uses shared 033 scene and 036 engine/art foundation; isolated Build040 output and manual native workflow. Full engine compile, authored animation QA, collision and iPhone FPS still pending.

## 036 · Riverlight (source preview)

- Custom URP volumetric cloud approximation with 3D texture sampling and 10/18-step raymarch presets, sky-photo blend, fallback on lower quality.
- Owner local CC0 environment pack: converted real tree, two LODs (4,522 / 1,365 triangles), leaf cutout, bark material, wind, near shadows, trunk collision and leaf litter; clear/overcast HDRI import.
- Warmer emissive windows and three neighboring actual building fixture lights, deeper facade trim, porch and corner details, world-space weathering.
- Six uploaded gun meshes calibrated from individually measured silhouette; no automatic usage of uncorrected old prefabs. Better mount, ADS, lowered crouch cover origin, experimental full-body clips off by default.
- Dedicated desktop QA, isolated 036 mobile paths and manual-only native workflow. No IPA requested/generated. Actual Unity compile and Play remain pending.

## 035 · Cinematic (source preview)

- Native URP quality changes: shadow cascades and reach, HDR/post processing, surface microdetail and real bounded moving grass geometry. No claim of finished photorealism.
- Seven configurable fictional gun slots plus fists; data-driven range/damage/cadence, recoil/ADS, stance & movement spread, optional assist and fire modes, hit feedback. Revised shop and battle-royale loot.
- Owner-local weapon/animation importer, Humanoid motion layer with fallback for incomplete/invalid clips; no binary packs redistributed.
- Separate Build035 iOS and Android paths; test instructions in BUILD035_TEST.md. Unity/device validation pending.

## 034 · Riverfront Reborn (source preview)

- Photo-inspired original procedural architecture, longer waterfront promenade, ballfield and ten-pitch batting activity, hotel restaurant, bronze-style Edison fallback, richer brick façade ornament, glass-tower medical and civic booking exterior. Source street graph unchanged.
- Aircraft deployment and staggered parachute entrances for 16 offline entrants. Collectible weapon kits, armor and open loot shelters. First-person and shoulder recoil/reload presentation, HUD armor and numeric health.
- Fictional retail storefronts, mission-safe purchase/store incident, road-graph patrol pursuit, arrest at booking and medical respawn near Pine Grove. Arena sparring remains available.
- Per-fragment fog repair for the city-sized ground, grass palette, richer sky clouds, longer Balanced/Quality visibility, weather shader retained. Source checks only.
- New isolated Build034 iOS/APK paths, new 0.34.0 handoff workflow using known runner label, never overwrites Build033 input/output. See BUILD034_TEST.md.

## 033.1 · First iPhone test hotfix

- Restore green grass tint over the original packed dry-grass photograph; retain its roughness, normal and relief detail. Reduce unwanted gray wet-grass highlights. Asphalt and other art are unchanged.
- Native iOS export is a device, non-development build, version 0.33.1. Preserve the Build033 output directory, require a fresh 033.1 handoff revision and use a new draft tag. Restore only native executable/script permissions lost in Windows ZIP extraction. Preflight explicitly fails until the new handoff exists, before reserving a Mac.
- No gameplay expansion, model reimport or new asset pack. Source checks only; local Unity and the actual iPhone still need verification.

## 033 · Breakline (031–033)

- Preserve the original survey network. Add 715 nodes and 795 connected edges in a separate reproducible fictional expansion. Add GPS street search, turns and map zoom.
- Collidable Blue Water crossing with both historic span silhouettes, approach ramps, return plaza, guardrails and bridge lighting. New water mesh/current/shoreline shader and noise-driven foliage with weather response.
- Last Signal offline 12-entrant mode, shrinking safe zone, bot-vs-bot combat, elimination rewards, placement and separate event inventory.
- Delayed police response and continuous arrest meter, police station release and hospital recovery. Defeated nearby NPCs remain down.
- Build 033 scene and independent native export/handoff paths. Expand source and geometry checks. Unity compilation and device testing still pending.

## 030 · Crossfire (028–030)

- Local art import validates the original owner's archive. Packed ground color, roughness, normals and relief feed a weather shader with lane wear, wet highlights and grass variation. Existing fallback art remains available.
- First-person and shoulder views share aim, recoil, sprint recovery, weapon movement and cover checks. New scoped Breakwater and single-shot Atlas with a moving projectile, travel effects, detonation and visibility-aware game damage. Imported equipment uses packed normal, metallic and smoothness details.
- Five loadout cards, separate practice inventory, mouse capture, touch fire drag and direct selection. A persisted carbine purchase also unlocks Atlas. Added checks for the launcher, zoom tuning, touch layout, art pack and versioned export paths.
- Two-handed weapon posing on compatible rigs, reload cues, pooled casing effects and loadout icons from the local mesh geometry. Cadence checks compare 30, 60, 90 and 120 FPS. The menu reports how many of the five art sets are active.
- Source preview for Unity. See [the setup and test guide](BUILD030_TEST.md) for remaining editor and device checks.

## 027 · Afterglow (025–027)
- Seven locally baked surface sets, normal-aware wet/snow shading, emissive glazing and quality-tier reflection captures.
- Owner-rig motion sampling, guard counters, trigger modes, animated aim, cover checks and pooled effects. New safe-area HUD and launch screen.
- Afterglow timed driving event, Pine Grove sparring and Volt Range training, with separate practice ammo. APK and iOS export paths use Build027. See BUILD027_TEST.md.
- Source preview. Unity import, device performance and signing still need verification.

# Build 021 — City Alive (019–021)
- 019: original branding import, app icons, start/pause/settings, new HUD controls and scrollable maps.
- 020: south-end road-linked concept sites, shops, hospital/booking interiors, Huron festoon lights, branching trees, new local delivery jobs.
- 021: persistent ground snow and wet puddle shader, rain loop, fictional gear, shop loop, medical and detention recovery. No external PBR textures or real building interiors claimed.
- Preserved existing assets and scenes; new default scene and isolated mobile paths. Static verification only.

# Changes
## Build 018 — Riverlight & Poplar (combined 016 / 017 / 018, Unity QA pending)
- Poplar block source intersection placement, orient property footprint; reference-based two-story house, porch, dormer, hedge and detached garage.
- Reworked twin scenic bridge structure, animated physical-direction river shader on both rivers, optional owner PBR material slots.
- Running clock and sun arc, moving procedural cloud layers, smooth sunny/cloudy/rain/snow presets, wet road and snow tint, night illumination and adjustable weather automation.
- Isolated Build018 scene and native output, static graph/lot/road regressions; no actual Unity compile, shader GPU validation or device test yet.
## Build 015 — Waterfront & Street Life (combined 013 / 014 / 015, Unity QA pending)
- Street-facing varied sloped-roof residential and commercial facades, smaller texture scale, window/door trim, trees, road markings, signs and curb detail.
- Recreate owner-game hotel/depot/coach designs and adjacent distinct truss/tied-arch bridge scenic silhouettes; add illustrative water/boardwalk, three destinations and riverfront delivery.
- Lock-on target selection/strafe/camera/health, first-hit retaliation, guarded counters, buffered attacks, NPC upper-body posing, park sparring with reward, denser local moving and safely parked traffic.
- Improve placeholder safehouse while retaining separate functional garage and local model slot; exact owner house still requires reference. New default scene and isolated Build015 native export paths; Build012 saved scene remains, using shared runtime.
- All graph/data and static regression tests pass; Unity compilation, Play mode, performance and device build remain unverified.
## Build 012 — Port Huron Rebuilt (combined 010 / 011 / 012, Unity QA pending)
- Convert 405 pinned TIGER/Line named reference road lines and Black River outline into 2,137 roadway graph edges; routeable largest component, native mesh chunks, clearance-aware lamp bases, source-based map, nine verified concept lots.
- New PhysX WheelCollider four-vehicle system, graph traffic, safehouse/garage and repair, native flight across city, parachute, NPC reactions and timed police response.
- New map/job menu and HUD, street names, weather presets, trees and facade meshes, five adapted jobs with local chapters; optional local landmark slots.
- Original Build009 and Edison scenes preserved; old road obstruction removal; default APK/Xcode now isolated Build012. Old draft Mac workflow unchanged. Static source/data checks only.
## Build 009 — North Shore & Skyline (Unity editor QA pending)
- Add flyable helicopter, rotor audio/visuals, swept cabin, ascent/descent, landing-only exit and five-gate air tour. Preserve the local original model.
- Add north road grid, lighthouse, park, concept twin bridges, health/rest marker, northern landing field and expanded police navigation.
- Bumper sweep damage, visual scuffs/smoke, resident recovery knockdowns and differentiated four-hit combo poses.
- Rain/snow mesh, wet asphalt and overcast lighting; six quick travel choices and five adapted story/side missions, local chapter unlocks.
- Version local APK/iOS paths separately, keep Build008 Mac workflow and existing draft safe. No Unity compiler or actual phone test in this workspace.
## Build 008 — First native mobile test pipeline (device builds pending)
- Local Android APK build path and iOS Xcode export; preflight local model slot coverage and add export identity/checksum ZIP handoff.
- Xcode-only GitHub Mac workflow: trusted preview branch, draft input ZIP, integrity/path checks, unsigned arm64 IPA in separate draft release for local Sideloadly signing. No Unity or Apple passwords in CI.
- Start fresh mobile devices in Performance preset and log platform/resolution/API/RAM for QA. Keep existing gameplay unchanged.
- Owner feedback queued: actual helicopter collision/enter/flight, more expressive strikes, vehicle-NPC contact and visible condition/damage.
## Build 007 — Poplar Preview / Mobile Polish (awaiting local test)
- Fix imported traffic visual facing independently from the known working route and player drivetrain; roll assembled traffic wheels.
- Buffered strike input, procedural alternating strikes on compatible player arm chains, immediate status and synthesized impact/swing feedback. Preserve existing locomotion.
- Safe-area circular touch layout, context-dependent controls and compact status panel. Higher-resolution surface albedo/normal maps; optional URP grading, FXAA, vignette and Quality bloom.
- Extend provisional city west to a residential block, concept safehouse/garage and helipad. Optional local original helicopter preview activation; no flight yet. Expand map and police navigation bounds.
- Update Android APK and iOS export paths, first-device-test instructions. Static validation only. No changes to main, user model files or web source.
## Build 006 — Coupe alignment & NPC locomotion (awaiting local test)
- Flip original coupe body to match forward driving direction; preserve front axle, drivetrain, collider, camera and lights. N provides a session-only facing correction for imported visuals.
- Original officer has an idle clip only. Add speed-driven procedural bone walking for compatible imported NPCs with missing locomotion, applied in LateUpdate. Preserve Clepto and working NPC clips.
- Select NPC walk/run blend using actual travel speed; stop on route arrival. No new packages or changes to user models, scenes or legacy repo. Static checks only; local playtest pending.
## Build 005 — Original Wheels & City Lights (awaiting local test)
- Reconstruct the original sliced coupe/pickup/sedan model parts in the running scene rather than fitting the exploded import. Add coupe steering/rolling axles; retain calibrated whole models and fallback. No user asset overwrites.
- Use alternate vehicle slots for parked cars, add brake lamps and night beams.
- Runtime sky, day/night ambient and directional lighting, three graphics presets, speed-dependent FOV, clearer HUD and mobile touch labels; K toggles PC touch overlay.
- Preserve the owner-confirmed walk/run clips and Build 004 gameplay. Static tests pass; actual Unity compilation, vehicle alignment and mobile test pending.
## Build 004 — First Shift (owner reported imported-model Play success after hotfix)
- Connect fictional waterfront district to old downtown roads; add riverwalk, park, open garage and lightship-inspired scenery. Edison geographic source remains untouched.
- Add three-stage harbor delivery quest, persistent local credits/jobs, training bag, stamina, vehicle condition and repair.
- Add resident recoil and patrol/report/dispatch/respond/search/warning states using a static grid route; no instant spawning.
- Add procedural preview sound effects and scaled HUD.
- Add batch activation of nine existing model slots, alternate traffic model support and legacy Animation fallback; no original binaries committed.
- Static checks of source delimiters, geometry, source CSV and metadata passed; Unity compile, gameplay and APK/iOS tests still required.
## Build 003 — Downtown Comes Alive / Edison Survey Drive (both maps confirmed working by owner)
- Preserve confirmed Build 002 driving controller; add yielding downtown traffic, eight residents with variable pace, more storefronts, side walls, intersection/curb detail and day/night fog.
- Add session route credits, timer and best times; revise placeholder gait with elbow and knee joints and per-frame animator parameter caching.
- Add separate playable 1.276 km Edison Parkway centerline using the existing 47 metric source points and eight checkpoints; terrain and road widths remain illustrative. Add build-scene selection and include both scenes in local APK/Xcode exports.
- Add optional legacy model calibration wizard and exact-rig Animator Controller setup. Source models are staged by the owner and require review; not bundled into this commit.
- Static checks validate CSV identity, endpoint offsets, route length, checkpoint count, traffic corridor geometry and C# delimiters. Unity compilation, editor runtime and native builds remain pending.
## Build 002 — River Lights & Drive (editor driving confirmed by owner)
- Fix Unity linear fog property names (Build 001 compile success reported).
- Replace force-only drivetrain with explicit planar velocity response and friction-free collision contact; add W/S and arrow inputs, throttle/steer readout, wheel rotation and driving camera refinements.
- Detailed proxy landmark exteriors, procedural pavement/masonry, streetscape details, parking cars, warm landmark lights and textured storefronts.
- Four-checkpoint driving loop and minimap; optional pinned source-model downloader/staging/import tools and GLB LFS rules.
- No Unity compile or native builds performed for this update. Original main branch and legacy repositories are unchanged.
## Build 001 — foundation (unverified preview)
- Added isolated play scene, native C# gameplay/preview stage, multi-touch HUD and editor build tools.
- Added source GLB staging/extraction utility and project-specific setup instructions.
- Original saved scenes, legacy game repositories and release tags preserved.
- Pending Unity compile, Play, Android APK, native iOS and actual hardware validation.

## Builds 022–024 — Mobile Horizon
- 022: stamina-limited lock-on quick-step, directional collision wear and feedback, wet tire traction, animated prototype equipped gear.
- 023: clearance-checked street furniture, varied batched conifers/deciduous trees and mobile foliage shadow optimization.
- 024: new preview scene, dedicated mobile gas/reverse and contextual evade/guard labels, URP resolution tiers, Build024 APK export and new checksum-verified two-stage iOS workflow; separate private draft delivery (the repository is public). See BUILD024_TEST.md. Static QA only until the owner tests Unity and devices.

## 0.41.0 — Overdrive
- Owner-art HUD and menu, contextual controls, phone, studio intro, randomized weather.
- Royal shared loot and freefall, expanded starting zone; standalone DA GYM and BABY DRIVER.
- Optional owner-supplied art/model/motion pack and Poplar lighting pass.
- Mobile handoff bumped to 041; Unity and device validation pending.

## 0.41.1 — Mobile control and camera polish
- Explicit mobile hotbar touch routing and highlighted contextual vehicle entry.
- High Chase, Close Chase and Hood driving cameras; defaults to High Chase for free roam and BABY DRIVER.
- Royal freefall and canopy poses for player/rivals, optional existing landing clip, and fallback rig overlays.
- Correct iOS version gate and reject stale 041 handoffs. Still requires actual Unity and iPhone tests.

## 042 · Airbridge
- Hide only the verified static Icosphere helper from the six imported gym fighters, both on existing runtime instances and future importer output.
- One original lightweight ram-air canopy mesh per airborne actor, inflation, suspension lines, flare and terrain-relative altitude; wider air camera, landing cushion, rival descent/grace timing.
- Explicit local humanoid clip binding and resource audit; use optional Freefall/Glide clips or retained fallback. Cache optional clip lookups per actor.
- Export guard for missing core geometry; isolated 042.0 handoff, version 0.42.0/build 420. No changes to package manifests, scene assets, prior export paths or original model files.
- Source checks and FBX inspection only; Unity and device QA pending.

## Build 044 — Downtown Renaissance
- Optional separately validated owner facades for Sperry, McMorran and bank, with distance meshes and local disable controls.
- Opt-in speed-based humanoid idle/walk/run blending for Clepto, with original locomotion fallback.
- Night-controlled downtown festoon emission and one bounded shadowless lamp.
- Native iOS and APK handoff 0.44.0 / 440; see BUILD044_TEST.md.
