# Crossfire · Build 030

## Get the update

1. Stop Play and save your scene. In GitHub Desktop choose **tbc-unleashed-unity** and check that the current branch is **build-001/foundation**. Click **Fetch origin**, then **Pull origin** if it appears. Keep your local models and controllers. If GitHub Desktop reports a conflict, save a copy of the affected work before resolving it.
2. Save the separate **TBC-030-Port-Huron-Art.zip** outside your repository, for example in Downloads. Leave it zipped. In your existing Unity 6000.7.0f1 project, wait for scripts to compile.
3. Choose **TBC Tools → Import Build 030 art pack**, select that ZIP and wait for **Crossfire installed**. This is a one-time local import. Existing local files stay in place. The menu validates the original archive and creates the meshes and packed maps under the ignored Crossfire030 resource folder.
4. Choose **TBC Tools → Open Build 030 - Crossfire**. Allow the first material bake and scan of your installed Clepto model to finish. Press **Play**. Look for **030 CROSSFIRE** and **ART 5 / 5** in the footer. That count represents the two ground materials and three weapon models.
5. Choose **Volt Range**, click inside the Game tab if needed, then press **4** and hold the right mouse button. Look through the scope and fire with the left button. Select **2** for the supplied handgun or **5** for the launcher. There is no purchase requirement in the range.

The project runs with fallback visuals if you skip step 3. If you see simple geometric props, stop Play, import the original ZIP and reopen the scene. Check the Console for errors. The art pack stays local, like the existing owner character models. Rebuild on the computer where you imported the art to include it on a phone.

## Playtest controls

| Action | Keyboard & mouse | Touch |
| --- | --- | --- |
| Move and look while armed | WASD and mouse | Left stick and right-side drag |
| Fire | Left mouse or F | FIRE, drag to track while held |
| Aim | Hold right mouse or toggle T | Tap AIM to toggle |
| Loadout | I or G to cycle | Tap the top-right weapon panel or use GEAR |
| Reload | X | LOAD |
| Change camera | V | VIEW |
| Release mouse for menus | Hold left Alt or press Esc to pause | PAUSE |
| Retry event | R | RETRY |

| Key | Equipment | Try this |
| --- | --- | --- |
| 1 | Fists | Free roam melee. At Pine Grove press Q just before contact, then F to counter. |
| 2 | Ember | Press once per shot. Watch the sight rise and recover. |
| 3 | Relay | Tap once for three shots. Switch mid-burst to cancel. |
| 4 | Breakwater | Hold to fire. Compare moving hip fire and the zoomed optic. |
| 5 | Atlas | Fire once and watch the projectile cross the room. Release and press again after reload. |

## Check the game

- **Range.** Check the loadout silhouettes, ejected cases and three reload cues. The first shot starts the 45-second round. Center hits earn double base points. After three hits, the target moves. Try a low shot into the solid barrier, pause during a reload, change weapons and retry. Check that the practice rounds never affect your city inventory.
- **City.** Travel to Volt Sporting Goods and use the counter to unlock both Breakwater and Atlas for $220 in game. Existing carbine unlocks include both. A supply refill is $30. Walk out to equip. Check that walls and parked vehicles block fire and that switching modes clears aim and buffered input.
- **Graphics.** Try Afterglow in rain for the new asphalt, then Pine Grove for the grass. In free roam use B for weather and L for time. Compare Balanced with Quality using P. Check surface detail at low camera angles, rain puddles, tire tracks, moving highlights, snow buildup and distant repetition. Quality can use local reflections on supported hardware.
- **Driving.** In Afterglow drive through all 13 gates. Use Space to brake and T to slide. Check the two-second impact penalty, restart and saved best. Also test exits, helicopter flight and Poplar garage.
- **Animation.** Check the first-person grip and reload, the hand attachment in third person, and the transition between the two views. Third-person animation depends on the local character rig and any matching clips. First-person gloves and weapon motion are procedural.

## Local mobile exports

Switch platform in **File → Build Profiles** first. For Android use **TBC Tools → Build Android test APK** and look in `Builds/Build030/Build030.apk`. For iOS choose **TBC Tools → Export iOS Xcode project**, then **TBC Tools → Mobile test → Package iOS handoff for GitHub Mac**. Review the export before sharing it. The protected handoff expects the ZIP and matching SHA256 in an unpublished draft tagged `unity-build030-handoff`. Rerun all jobs in the Build 030 iOS workflow after both files finish uploading. Keep the draft unpublished. The Mac job skips without the input pair. The output IPA still requires local signing.

## Verification and limits

Run `python Tools/validate_build030.py` from the project root. Append the full path to the art ZIP in quotes to verify the private pack too. The GitHub source job also exercises the C# weapon state machine and material bakes and parses C# syntax. These checks leave Unity compilation, shader support, rig alignment, native packaging and device frame times to a local playtest.

The mobile pack uses 1,024-square packed color and linear detail maps and 57,500 triangles across the three models. Height affects weather shading. It does not change road collision. Allow about 53 MiB for the ten uncompressed RGBA texture mip chains, plus CPU copies, meshes and the existing city assets. Start on Balanced and measure on the target device. Earlier survey scenes share the latest runtime.
