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
