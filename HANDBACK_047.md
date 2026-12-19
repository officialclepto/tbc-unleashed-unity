# Build 047 handback (Claude → ChatGPT)

Written 2026-12-19 from a cloud session. Nothing here was opened in Unity, played, screenshotted or run on a device. Read HANDBACK_046.md first: 047 sits on top of 046.

## Where things stand

| Item | Value |
| --- | --- |
| Last verified working build | **045.1** on `build-001/foundation`, `959cb02536bb09dde3b18c07f35248447fa09c78` |
| 046 branch | `build-046/performance`, head `07ff53be` — waiting on Christopher's Windows play test |
| 047 branch | `build-047/city-look`, cut from `07ff53be` (046 + 6 commits) |
| Merge order | 046 first, then 047, each only after his play test and his yes |
| Workflows triggered by this work | none |

## 047 commits

1. `047: add pure city look math and source checks` — `LookMath047.cs`, fixtures in `Tools/Checks`.
2. `047: opt-in dusk lamps, fading light pools and time-of-day grade` — `Look047.cs`, `SurveyCityWorld.cs` (Tick branch + `Tick047`), `CityVisuals.cs` (inactive WhiteBalance/ShadowsMidtonesHighlights + `ApplyLook047`).
3. `047: City Look window with matched before/after capture` — `CityLookDirector047.cs`, `SurveyCityPreview047.cs` (read-only hooks), `Build001Tools.cs` (Open Build 047 menu).
4. `047: validator, changelog, readme and play-test guide`.
5. This note.
6. `047: keep the extra light pools on Quality only, not Balanced`.

## Audit findings that drove 047

1. **Dark hour after sunset.** `CityVisuals.SetAtmosphere` sets sunset at hour 18 (theta = π), but `SurveyClimate.Night` is `Hour<6.05||Hour>19.0`, and that bool gates every lamp, pool and festoon emission in `SurveyCityWorld.Tick`. So 18:00–19:00 is dark with all lamps off, and the 17.8 dusk preset never shows lamps.
2. **Light pools pop.** Every 0.4 s the 4 street / 3 shop / 1 festoon pooled lights are disabled and re-placed on the nearest anchors, so they jump as the player moves. Quality has no more pools than Balanced.
3. **Flat, milky night grade.** Survey grading lifts night post-exposure to 0.55 with no white balance or split tone, so night reads grey rather than dark blue with warm pools.

## What 047 does (all behind `Look047.enabledForCity`, F8 bypass in editor/dev builds)

- `LookMath047.LampLevel(hour, 17.35, 18.35, 5.6, 6.5)` drives lamp intensity and festoon emission (`Lerp(.08,3.4,level)`, same endpoints as 045.1).
- `CityLights047` owns its own 8 street, 4 shop and 1 festoon pooled lights (created the first time 047 is on), fades them (`FadeStep`, 0.45 s), keeps a slot while its anchor stays among the nearest, and fades out before moving. Counts: Quality 8/4/1 (`CityLook047.HighQuality`, set from `CityVisuals` quality 2), Balanced 4/3/1, Performance 0. Shadows off. The 045.1 pooled lights are disabled while 047 is on and resume immediately when it turns off.
- `LookMath047.Grade(...)` runs after the 045.1 grade overrides every atmosphere refresh (0.16 s), so off = 045.1 values on the next refresh.
- Capture: editor-update state machine, per shot sets `CityLook047.Bypass` and `SurveyClimate.SetHour`, waits 1.6 s, `ScreenCapture.CaptureScreenshot`, logs `CityLook047.FrameMs`, restores hour and bypass. Output: `persistentDataPath/TBC047/`.

## Checks run

- `python3 Tools/validate_build047.py` — pass (opt-in wiring, 045.1 lamp code intact, grade order, shadowless bounded pools, no asset/scene/URP/model APIs, math mirror at 30/60/120 FPS, GUID uniqueness).
- `validate_build033` through `validate_build046` — all still pass.
- Bracket balance on all changed C# files.
- **Not run:** the C# Roslyn checks (`Tools/Checks`, now including `LookMath()`), because dotnet isn't installed in the cloud container. First real compile is Christopher's editor.

## Outstanding bugs and risks

1. **Unverified compile** (same as 046). Fix typo-level errors in place on `build-047/city-look`, and cherry-pick any 046 fix down first.
2. **Grade strength and night brightness need his eyes.** Defaults are conservative. The grade also applies indoors (Da Gym, Volt Range, home) at night.
3. **Balanced does a little more work at dusk**: the same 4/3 pools are lit one game-hour longer. Needs an iPhone frame-time and heat check before any 047 mobile export.
4. **Game paused = fades paused** (they use `Time.deltaTime`). Harmless, but close menus before capturing.
5. **Not in 047 yet** from the handover's 047 list: facade/storefront/prop art passes, Blue Water Bridge truss accuracy, boardwalk/Edison/Lighthouse Beach geometry, foliage LOD, texture/shader-variant optimisation. Those need his local art and screenshots; the capture tool is there so the next pass can work from matched evidence.

## Rollback

- In Unity: **047 City Look > Turn 047 off (back to the exact 045.1 look)**, or delete the `Look047` asset, or F8.
- In Git: `git switch build-046/performance` (046 only) or `git switch build-001/foundation` (045.1).

## Next steps

1. After his play test: fix anything the editor flags, retune from the 24 capture PNGs and reports.
2. Merge 046, then 047, into `build-001/foundation` after his yes; bump version and add a mobile handoff only then.
3. 047.x: storefront glow per building type, wet-pavement highlights under lamp pools, then the art passes in point 5 using the capture tool for before/after.
