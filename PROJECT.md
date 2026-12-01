# Relic Repair

Relic Repair is a Unity museum restoration game with 12 artifacts across three collections: City Archive, Craft Gallery, and Treasury. Restore each artifact to unlock the next.

## Requirements and setup

1. Install Unity **6000.4.4f1** through Unity Hub. The project uses the Built-in Render Pipeline.
2. Open the project folder in Unity Hub and let Unity resolve the dependencies in `Packages/manifest.json`.
3. In the Project window, open `Assets/RelicRepair/Scenes/Workshop.unity` and press **Play**.

The Workshop scene uses a built-in texture mask and does not require Paint in 3D. The Kenney UI graphics used by the game are included in the project.

## How to play

- Select an available artifact in the gallery. Drag with the left mouse button in the Editor or with one finger on a touchscreen to remove dirt.
- Reach **95% unique surface coverage** to restore the artifact and unlock the next one. The remaining dirt disappears on completion. The result still shows the percentage actually cleaned.
- Use **Restart** or **Retry** to reset the current artifact. Select **Gallery** to revisit unlocked artifacts or **Next** to advance.
- Campaign unlocks are saved locally between sessions. In-progress cleaning is reset when you re-enter a level.

## Project structure

| Path under `Assets/RelicRepair` | Purpose |
| --- | --- |
| `Scenes/Workshop.unity` | Entry scene for the gallery and restoration workshop. |
| `Scripts/ArtifactCatalog.cs` | Artifact names, collections, silhouettes, colors, brush sizes, and the shared completion threshold. |
| `Scripts/RelicCleaning.cs` | Input, texture painting, coverage, screen transitions, and local progression. |
| `Scripts/MuseumHud.cs` | Gallery cards, progress display, and workshop controls. |
| `Resources/KenneyUI` | Button and checkmark artwork, with source and license details in `NOTICE.txt`. |

## Editing levels

Edit `ArtifactCatalog.Levels` to change artifact names, colors, shapes, or brush sizes. The gallery currently expects three groups of four. If you change the level count or collection order, update the gallery layout and collection labels in `MuseumHud.cs` as well. Progress is stored as a count of consecutive completed levels in `PlayerPrefs` using `RelicRepair.Completed.v1`. Reordering levels changes which artifacts that saved count unlocks.

## Android builds

Install Android Build Support, the Android SDK and NDK, and OpenJDK through Unity Hub. Open **File > Build Profiles**, switch to Android, and confirm that Workshop is in the scene list. Use **Build And Run** with a connected device to check touch controls and screen layout. Android device testing is pending.

## Asset credits

Button and checkmark artwork from [Kenney UI Pack](https://kenney.nl/assets/ui-pack), licensed under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).

## Pass 4 - Brush choices and detail deposits

- Added a workshop toolbar with Detail, Standard and Wide brushes. A gold button shows the active tool. Wide clears large patches quickly, Standard uses the artifact's original brush radius, and Detail uses a smaller radius.
- The first two artifacts teach free cleaning. Starting with Mosaic Tile, blue deposits respond only to Detail. The completion threshold remains 95%. Retry starts with a fresh surface and Standard selected.
- Canvas scaling and input now share the same work area bounds. Changing brush ends the previous stroke. This prevents the tool change from connecting two unrelated drag points.
- Unity 6000.4.4f1 compiled this in the workspace copy. Brush balance, on-device touch, and the new HUD still need hands-on validation.

### What to learn and defend

Think of each pixel as having three questions: is it on the artifact, is it already clear, and does it require the Detail brush? Only pixels that pass all three checks change state and count toward progress. This is the same score as before with one extra rule. The brush radius also controls how far apart intermediate stamps are placed, so a fast drag with the small tool still produces a continuous mark.

Try Mosaic Tile. Select Wide and swipe through normal dirt and the blue strip in one motion. Confirm that the normal dirt clears and the blue remains. Switch to Detail and clear the same strip. Then retry and confirm the surface resets. In an interview, explain how the tools give the player a reason to switch and how the shared screen bounds keep a tap on the toolbar from painting behind it.

### Next presentation pass

- Teach the brush swap with one short objective on Mosaic Tile and verify that the deposits are legible without relying solely on color.
- Give the gallery recognizable artifact thumbnails and improve the restoration feedback with brush audio and a reveal animation.
- Test brush choices, HUD readability, restart and unlock persistence on Android. Record the build only after the interaction feels responsive on the phone.

## Pass 5 - Gallery previews and brush guidance

- Each gallery card shows the artifact silhouette. Restored cards show the finished colors and design.
- The gallery and cleaning surface use the same outline and finish rules. Square thumbnails are generated once at startup, cached and released when the Workshop closes.
- Precision deposits use contrasting stripes as well as color. The hint changes when you select Detail, and hitting a striped deposit with the wrong brush briefly shows a blocked-tool message.
- Unity 6000.4.4f1 compiled the updated workspace copy. The new gallery, teaching flow, and phone layout still need an interactive pass.

### What to learn and defend

The gallery is a preview of the same artifact data that drives gameplay. If you change the outline of the vase, its gallery icon and cleanable shape change together. We generate the thumbnail once instead of rebuilding it whenever Unity redraws the menu.

The striped pattern says which dirt is special and the hint says what to do about it. The warning is shown only when a brush stamp actually reaches an uncleared patch that requires Detail. Compare a swipe that misses the deposit with one that hits it.

### First Android build checklist

1. In Unity, open Assets/RelicRepair/Scenes/Workshop.unity and press Play. Reach Mosaic Tile, or use its card if already unlocked.
2. Try Wide across the striped dirt. Check that the warning appears and the stripes remain. Switch to Detail, pass 95%, then check the finished thumbnail in the gallery.
3. Once that Editor check passes, select Android under File > Build Profiles, include Workshop and use Build And Run for an APK on a connected test phone. Use a Development Build for profiling.
4. On the phone, check gallery text, tap targets and spacing, fast and slow swipes, the Detail swap, the 95% reveal, retry, and saved unlocks after killing and reopening the app. Fix blockers before recording the showcase.
