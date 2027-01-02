# Breakline — Build 033 (031–033)

## Install

1. Stop Play mode and save your current Unity work.
2. In GitHub Desktop choose **tbc-unleashed-unity**, branch **build-001/foundation**, then **Fetch origin** and **Pull origin**. Preserve your local imported models and controllers if prompted about local changes.
3. Return to Unity 6000.7.0f1. Let asset import and script compilation complete. The original Crossfire art pack, branding, character and vehicle slots remain compatible. If you haven't installed the Build 030 ZIP yet, use **TBC Tools → Import Build 030 art pack** once.
4. Select **TBC Tools → Open Build 033 - Breakline**, press Play, and look for **033.1 BREAKLINE** in the menu.
5. Begin on Balanced quality. On a slower phone use Performance. Monitor startup time, FPS, temperature and memory across the larger city.

## 031 — Expanded city and GPS

- The original 405 survey lines, 1,587 nodes and 2,137 road edges are preserved. The new fictional outskirts add 715 nodes and 795 edges and connect through the north, west and south boundaries. Combined road length is 152.47 km in game scale, including 54.51 km from the expansion. The world bounds cover about 17.27 square kilometres including the river. The core uses the existing source street geometry, with compressed scale and invented extensions.
- **MAP / M / Tab** opens the map. Cycle the zoom at the top to view the city, district or nearby street. Use **FIND STREET** and type a name (try Poplar, Electric, Frontier or Northlight). Tap a result to set GPS. The map draws clipped route lines, street labels, distance and upcoming turns. Some disconnected original street stubs remain visible without a route.
- Try the new Northlight camp, Frontier service yard and South Basin terminal. These are invented districts and buildings with vegetation and low-density frontage. Driving and walking should carry across the old map boundary. The GO shortcut is restricted while wanted.

## 032 — The Blue Water crossing and waterfront

Choose **Blue Water Run** in Quick Start. Drive the eastbound tied arch up from 10th Avenue, around the elevated fictional return plaza and back across the old cantilever span. Test low-speed transitions, steering, rails, stopping, exiting and re-entering the car. The two spans follow the real bridge's distinct silhouettes and directions. Their ramp, length, proportions and turnaround are gameplay approximations. The bridge is indicated in gold on the map. GPS for ordinary streets remains a surface-road route. Use the crossing entrance waypoint and follow the bridge return signs.

Check the moving St Clair current, lighter water near shore, waves, sun highlights and local reflections. FastNoise Lite generates shoreline and leaf detail procedurally. The foliage uses tapered trunks, branching crossed foliage cards, wind movement, lighting and weather tinting. Custom tree models and higher-fidelity water reflections can be integrated later. Weather retains ground wetness and snow. Test B to cycle weather, L to change time, and P for quality.

## 033 — Last Signal and city consequences

Choose **Last Signal** in Quick Start. Start on a road in the downtown arena with a rifle and 11 offline opponents. Aim with the right mouse or touch AIM, fire with the left mouse or FIRE, reload with X / LOAD, and use I / the weapon panel for the other event weapons. Use WASD or the left stick to move. V switches views.

The safe zone has an opening grace period, successive shrinking intervals and a final collapse. The radar shows the current and next rings. Stay inside the blue boundary, eliminate opponents, and keep track of the surviving entrants. Bots search for visible targets, move toward the safe area and fight each other. Eliminations grant some health and ammunition. The event has a separate loadout and ends with a placement or survivor result. Choose Play Again or Downtown. It is offline, with no networked matchmaking in this build.

In ordinary free roam, test fighting and an encounter with fictional police NPCs. Incidents that are reported lead to a delayed response. If an officer maintains close contact, the arrest meter fills until the recovery moves you to the police station. Break contact to cancel the attempt. Use Q / USE to leave the station. If your health reaches zero, medical recovery places you at River Medical Center. Defeated civilians no longer revive on a timer. Their bodies remain down while nearby. Distant pooled slots may later represent new pedestrians. Sparring is a separate, nonlethal practice activity.

## Mobile test

The versioned project and export paths are 0.33.1 and Builds/Build033/.
- Android: File → Build Profiles → Android, switch platform. TBC Tools → Build Android test APK. Install Builds/Build033/Build033.apk on your test device.
- iOS: switch platform and choose TBC Tools → Export iOS Xcode project. Then TBC Tools → Mobile test → Package iOS handoff for GitHub Mac. Review the files and keep the input archive unpublished. Upload the ZIP and SHA256 to the draft tagged unity-build0331-handoff, then re-run the Build 033 iOS workflow from this branch. An output unsigned device IPA requires local signing. Follow [the exact step-by-step iPhone test instructions](BUILD033_IOS_TEST.md).

## Engineering verification and credits

Run python Tools/validate_build033.py from the project root. The data checks verify new-road generation, connectivity, intersection geometry, coastline clearance, bridge approaches, spawn spacing and versioned native handoff fixtures. GitHub's source checks also parse C#, test the actual route implementation in a console geometry adapter, exercise Last Signal's match scoring and weapon state, and perform the existing texture checks. Unity compilation and device benchmarks require a local playtest.

FastNoise Lite 1.1.1 (MIT) from https://github.com/Auburn/FastNoiseLite at commit 785f37a9ad76e283586a379675085f2063ae03f7 is included with its original license header. Design references: [MDOT bridge history](https://www.michigan.gov/mdot/programs/bridges-and-structures/blue-water-bridge/history), [PUBG's shrinking-circle overview](https://support.pubg.com/hc/en-us/articles/115004168813-What-is-the-blue-circle), and [Warzone gameplay overview](https://www.callofduty.com/guides/warzone/how-to-play). The mechanics, level interpretation, UI and art are original to Unleashed. Existing owner-provided art remains local.
