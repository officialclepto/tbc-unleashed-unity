# Build 009 — North Shore & Skyline
## Start
Stop Play. Preserve local imported GLBs, prefabs, generated animation controllers, and their .meta files. Fetch/pull branch build-001/foundation (do not switch to main or discard local files). Open TBC Tools > Open Build 009 - North Shore & Skyline. Wait for compilation and press Play. Verify the Console has no red errors and HUD says BUILD 009. Working scene file remains Build001.unity.

## Acceptance checklist
- [ ] Clepto model and walking/running; W/S/A/D, jump, camera V, old coupe driving and NPC animated walking, traffic facing.
- [ ] On foot, CITY / JOBS or Tab > Helipad. Approach actual helicopter cabin and E. Climb with Shift, steer A/D, fly W/S, descend Space. Check that E rejects midair exit. Land in open space and exit. Check rotor orientations, body and camera; report clipping. Helicopter stays where parked. Reset restores origin.
- [ ] Five cyan air-tour gates; stop and land at the northern landing field. Confirm one completion reward and no reward from skipped gates. Check multiple landings/enter and exit on foot.
- [ ] Drive at moderate speed into a solid building/parked car. HUD condition decreases and speed degrades. At low health check stylized engine smoke/scuffs. Use Q stopped at the existing blue repair marker; confirm 100% and overlays clear. Normal road driving should not drain health.
- [ ] Test forward/reverse vehicle collisions with fictional NPCs. They should react and recover. Check delayed existing officer report, no rapid new police spawning. Try F four timed strikes, alternating jab/cross/hook/uppercut and finisher at a nearby resident or practice bag. Confirm no damage with out-of-range strike.
- [ ] Drive north from Huron or Military; explore park, lights, lighthouse and twin concept bridge skyline. Check all connectors and bounds, stop on land, return to downtown. Bridges aren't drivable in this build. Test separate Edison scene.
- [ ] B clear/rain/snow, L day/night and P graphics. Balanced/Quality should have higher draw distance and shading; Performance should limit drops and lights. Check device FPS/thermals. K shows desktop touch controls.
- [ ] CITY/JOBS on foot. Dead air, then missing verse, then Own the night; confirm required interactions with Q and sequential unlocks. Two independent side jobs are immediately selectable. Jobs do not need combat. Orange marker appears; quick travel cancels active jobs. Check a relaunch preserves chapter progress/cash.
- [ ] On phone: landscape safe area, touch UP/DOWN for helicopter, simultaneous move/look; avoid overlap with menu and HUD. Return from app suspension.
- [ ] Optional Android: switch Build Profiles to Android and use TBC Tools > Build Android test APK. Builds/Build009/Build009.apk. iOS: separate Build009 local Xcode export; do not upload into the existing Build008 handoff draft. Existing Build008 workflow stays frozen.

## Remaining legacy parity
| Feature | Build009 | Next |
|---|---|---|
| GIS/world | Edison route and enlarged fictional downtown/north-shore | import original road/river survey in tiled local metric coordinates; terrain & real landmark replacements |
| Vehicles | one drivable coupe + traffic + flyable heli | selectable garage fleet, suspension tune, aircraft visuals/landing, parachute |
| Missions | harbor delivery, route, 5 adapted story jobs, air tour | actual full storyline with signal locks, UI, timed jobs, more districts |
| Combat | four procedural strikes, NPC knockdown/recovery | rigged animation set, defense, opponent behavior, health and more gear |
| Police | existing delayed patrol response; expanded static grid | vehicle chase, escalation and arrest/recovery loop |
| Art | procedural textured facades, original already activated models, weather/bridge proxies | owner models of safehouse and landmarks, PBR material art, LOD, lighting bake, reflection probes |
| UI | context touch, graphics/weather and city menu | final original illustrated main menu, phone, inventory, full map with waypoint & HUD art |
| Mobile | isolated local export outputs | profile first mobile build and produce independent Build009 signed test package |

Static checks cover code delimiters, references, route bounds and unchanged legacy validators. Unity compile/runtime and native packaging of Build009 cannot be verified here.
