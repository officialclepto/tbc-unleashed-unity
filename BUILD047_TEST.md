# Build 047 — City Look (play test)

Source candidate on **build-047/city-look**, cut from **build-046/performance** (which sits on the verified 045.1 checkpoint `959cb02536bb09dde3b18c07f35248447fa09c78`). Unity 6000.7.0f1. Nothing here changes scenes, imported models, materials, URP assets or renderers, packages, project settings, input bindings or the mobile version (still 0.45.1 / 451). Everything new is opt-in. With the 047 look off, or with no 047 settings asset, the city renders exactly like 045.1. 046 stays off unless you also turn it on.

## What 047 adds
1. **Lamps at dusk.** In 045.1 the sun sets at 18:00 on the game clock, but street, shop and overhead lights only switched on at 19:00, so Port Huron sat dark with every lamp off for that hour, and the dusk time preset (17:48) showed no lamps at all. With 047, lamps fade on from 17:21 to 18:21 and fade off from 05:36 to 06:30. The Huron Avenue festoon bulbs follow the same fade.
2. **No popping light pools.** The city lights the nearest lamps with a small pool of real lights. In 045.1 they jumped from lamp to lamp as you moved. With 047 each pool fades out, moves and fades in (0.45 s), and a lamp that is still close keeps its light. On **Quality** you get 8 street pools and 4 shop/porch pools instead of 4 and 3. **Balanced** keeps 4 and 3. **Performance** keeps none, as before. All pools stay shadowless for phones.
3. **Time-of-day colour.** Cool blue shadows at night, warm highlights at golden hour, a darker night (exposure 0.30 instead of 0.55, so night no longer looks milky grey), slightly lower brightness at noon in fresh snow, and less colour under heavy cloud.
4. **Matched before/after shots.** One button in Play takes noon, dusk and night, each with 047 off and on, from your current camera framing, and saves 6 PNGs plus a report with frame time.

## Install (keep your local art safe)
1. Close Unity. In Command Prompt, in `E:\UNITY GAMES\TBC-Unleashed-Unity`, run:
   `git fetch origin && git switch build-047/city-look`
   If Git says local files would be overwritten, stop and send the file names. Do not discard changes, reset, clean or pop the stash.
2. Reopen Unity, wait for import, and confirm zero red Console errors.
3. **TBC Tools > Open Build 047 - City Look.** This opens the usual Port Huron scene plus the 047 City Look and 046 Performance windows.

## Play test (about 15 minutes)
1. **Settings.** In the 047 window click **Create 047 settings with the look OFF (for before shots)**.
2. **Before/after shots at 4 spots.** Press Play. Close any menu so the game clock runs. For each spot (Poplar safehouse, Huron Ave by Sperry's, Edison plaza on the waterfront, Blue Water Bridge walk): quick-travel there on foot, frame a wide street view with the camera, pick the spot in the **Spot** list and press **Capture this spot (6 shots)**. Keep the mouse still for about 15 seconds. The report is copied to your clipboard. Use the same graphics setting (P cycles it) for all four spots, ideally **Quality**, then repeat one spot on **Balanced**.
3. **Live look.** Tick **047 city look ON**. In the menu, step the time to the dusk preset and watch the lamps fade on. Walk and drive down Huron Ave at night: light pools should glide from lamp to lamp without popping. Press **F8** to flip between 047 and 045.1 lighting.
4. **Tuning if needed.** Too dark at night: raise **Night brightness**. Colour too strong: lower **Grade strength**. Lamps too early or late: move the four hour sliders. Changes apply while playing.
5. **Regression check with 047 on:** day looks the same as before apart from colour, grass stays green, pavement is not a white sheet in snow, rain and snow still work, car headlights and the garage and Poplar house lights still work, interiors (Da Gym, Volt Range, home) still look right (the colour grade applies there too, so check night exposure indoors), and the frame time in the report is no more than about 1 ms worse on Quality and unchanged on Performance.
6. Click **Open shots folder** and send the 24 PNGs (4 spots × 6) and the four reports.

**Pass:** zero red Console errors; lamps on at the dusk preset; no light popping while moving; night darker but readable; no change on Performance besides colour; frame time on Quality within about 1 ms of 047 off; nothing else in the city changed.

## If anything looks wrong
Click **Turn 047 off (back to the exact 045.1 look)**, or untick the three parts one at a time (dusk lamps, light pools, colour grade) to find which one causes it. To go fully back, close Unity and run `git switch build-046/performance` (046 only) or `git switch build-001/foundation` (045.1).

## Mobile
No 047 iPhone or Android export yet. The game starts on Balanced, where 047 keeps the same 4 street and 3 shop pools but lights them for the extra dusk hour and adds the colour grade. iPhone frame time and heat still need a real device test after you approve the Windows look. 047 is merged only after 046, in order, once you say yes.

Source and math checks are not engine compilation, rendering or device validation.
