# Львівські таємниці / Lviv Mysteries

Lviv Mysteries is an offline Android adventure in Ukrainian. Explore an isometric Lviv, follow clues through its streets and interiors, and restore the Book of Lost Legends. The Unity project includes 27 production scenes, 25 Chapter Two cases, and the four-floor Chocolate Workshop.

![Gameplay in Rynok Square showing the Diana fountain and the Ukrainian interface](Store/graphics/phone/01-rynok-square.png)

## Open the project

1. Install **Unity 6000.6.7f1** with Android Build Support, the Android SDK and NDK tools, and OpenJDK. The Android build targets API 36.
2. Add this checkout to Unity Hub and open it with that editor version. Unity resolves the dependencies from `Packages/`.
3. Open [OldTown.unity](Assets/_LvivMysteries/Scenes/OldTown.unity) and enter Play Mode. The project includes the prepared Old Town environment and navigation data.

## Build and verify Android

Run from the repository root on macOS with Bash and Python 3 available.

```bash
bash Tools/build_play_store.sh --candidate
```

The script validates the production scene catalog, quests, navigation, and environment. It builds a non-development ARM64 review bundle and runs the bundle verifier. The unsigned AAB and verification reports are written to `Builds/PlayStore/` locally. For a nonstandard Unity installation, set `LVIV_UNITY_EDITOR` to the editor executable and `LVIV_ANDROID_PLAYER` to its Android playback engine directory.

See the [Google Play build and signing guide](Docs/PlayStore/README.md) for release instructions.

## Rights and credits

Andrii Khrupalyk reserves all rights in the original game code, story, and artwork. Map data, fonts, and Unity components are available under their respective terms. See [rights and license notices](LICENSE.md) and [data and art attribution](ATTRIBUTION.md).
