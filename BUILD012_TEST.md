# Build 012 — Port Huron Rebuilt / combined 010–012
**Unity 6000.7.0f1, URP. Static QA only, first live Play test required.**

## Start
1. Stop Play and leave existing scene.
2. GitHub Desktop select tbc-unleashed-unity, current branch build-001/foundation. Fetch/pull. Preserve existing local model imports, their .meta files, controllers and preferences. Do not discard pending changes. If a merge conflict appears, stop and report the filenames.
3. Return to Unity; let imports/compilation finish. TBC Tools > Open Build 012 - Port Huron Rebuilt. Press Play. Runtime city generation may take several seconds. Confirm HUD 012, no Console red errors, Clepto and coupe visible.
4. Previous Build009 and Build003Edison are still available by their own TBC Tools menu entries. New scene also starts a native APK/mobile build.

## First 10-minute test
- [ ] See curved real-source street layout and road name on HUD. Open TAB / MAP JOBS; zoom-free full geographical overview, choose Poplar waypoint and drive using cyan route. Check actual street turns and Black River. Tap a custom road to route; GO quick-travels on foot. No road lamp poles in your lane; test around intersections. Landmark positions/widths and terrain are still proxies.
- [ ] Enter coupe with E. W/S/A/D, Space brake, V camera. Observe actual WheelCollider steering/rolling, suspension and acceleration. Report if W moves backward, car has no drive, chassis floats/rolls or visual wheels detach. Try reverse, turns, crash and wet road. Check braking and car condition. R returns car and player to start if stuck.
- [ ] On foot quick travel Poplar, approach cyan safehouse marker, Q opens garage selector. Choose SUV, pickup and sedan; inspect model alignment and driving. Cars have different native masses/torque. Walk into concept garage and inspect rest furniture, exit safely, repair by parking near marker and Q. Existing local GLBs/prefabs should be reused without re-import.
- [ ] TAB > North airfield GO. Enter heli, Shift climb, W/S fly, A/D turn, Space descend. Explore overhead network and land on clear land. Above 12m press E twice to bail; steer parachute, land on dry ground. Note helicopter resets to airfield on bailout. Test collision, height, and rotor axis. Air Mail mission requires an actual flight leg over Edison.
- [ ] Tap F at close range, alternate strikes; hold Q for guard, inspect NPC attack/reaction and health. Moderate car/NPC contact should knock NPC down and later recover, not create repeated damage. Watch seven-second incident delay and officer response/expiry. R if stuck. West District medical marker restores health.
- [ ] TAB jobs Dead Air → Missing Verse → Own the Night; Harbor Courier/Air Mail available. Follow marker, park and Q on foot at each stop. Verify cash and unlocked chapters persist on relaunch. Quick travel cancels current job; original Build009 delivery/challenges available separately.
- [ ] B cycles rain/snow, L day/night. P graphics Performance/Balanced/Quality. K shows touch overlay on PC; inspect horizon, facade detail, tree shading, water, road markings, night lights and UI. Report FPS by preset, any pink materials and long startup.
- [ ] iPhone: test actual device 15 minutes, landscape safe areas, simultaneous input and stable thermals. Build012 local Android APK / iOS export use new output paths; don't send files to old 008/009 draft. Mac packaging is a separate follow-up.

## Data & engineering facts
- Source roads: 405, reference Black River bank 137 vertices, sourced from original TIGER/Line 2024 data pinned in owner's Three.js repo. Reproducible generator produced 1,587 nodes, 2,137 unduplicated segments. 1,478 nodes in largest component, all 9 concept stops on it. Terrain approx 1.5 x 3.0 km at .4 scale.
- This is playable survey-source geometry, not a GIS survey-ready navigational map: proper elevations, lane widths, direction, bridges, full shoreline, detailed real building footprint shapes, and exact landmarks/safehouse not provided by these source lines. For next real GIS pass, provide actual QGIS layer GeoPackage (EPSG:32617 or other documented projected CRS) with building polygons, curbs, paths, shorelines, bridge profiles/heights, DEM and road attributes. Preserve permissions. Never use actual QGIS project alone if it only references missing layers.
- All new code and retained predecessor static tests pass; no native Unity compiler/phone profile available in this workspace. Build012 is source ready for owner testing, not proven playable or App Store ready. 
