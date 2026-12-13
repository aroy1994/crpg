# Third-party assets

Packs from the Unity Asset Store. All are under the **Standard Unity Asset Store EULA**: we may use them in the game we ship, but we may not redistribute the pack files themselves.

**The pack folders are not in git.** The GitHub repo is public, and committing the files would redistribute them, so `.gitignore` lists each pack folder. On a new machine, sign in to the Asset Store with the owner's account and import each pack from **Window > Package Manager > My Assets** (or from the cache in `%AppData%/Unity/Asset Store-5.x`). Import them at the default location, so the folders below come back with the same GUIDs and the committed scene and materials find them again.

What we *do* commit is our own work built on top of the packs: URP copies of their materials, animator controllers and the look-test scene, all under `Assets/_Project/Art/`. These files only reference pack files; they don't contain the packs' textures, meshes or clips.

| Pack | Publisher | Version (downloaded 2026-12-06) | Asset Store ID | Folder (git-ignored) | Where we use it |
|---|---|---|---|---|---|
| Low Poly Modular Armors - Free (Lowpoly Medieval Fantasy Series) | Polytope Studio | 1.3.0 | 199890 | `Assets/Polytope Studio/` | A-1 look test: the four party characters. Our shader `Crpg/Art/MaskTint` and materials are in `Art/Shaders/` and `Art/ThirdParty/Polytope/`. |
| Human Basic Motions FREE | Kevin Iglesias | 2.4.2 | 154271 | `Assets/Kevin Iglesias/` | A-1: idle, walk and talk clips, in our controllers `Art/ThirdParty/KevinIglesias/LookTest_*.controller`. |
| Magic Effects FREE | Hovl Studio | 1.6 | 247933 | `Assets/Hovl Studio/` | A-1: the magic circle, sparks and hit for the test spell. URP materials are in `Art/ThirdParty/HovlStudio/`. |
| Stylized Hand Painted Dungeon (Free) | L2S ARTS | 1.0 | 173934 | `Assets/StylizedHandPaintedDungeon(Free)/` | A-1: the mine corner (floor, walls, pillars, door, wall lamps). URP materials are in `Art/ThirdParty/L2SDungeon/`. |
| Fantasy Tavern Music Pack | Chris Gruchacz | (see My Assets) | (see My Assets) | `Assets/Fantasy Tavern Music Pack/` | U-6 music: town by day (The Journey Home, Traveler's Tale), town at dusk and the chapel (Hymn of the Old War), the Lucky Strike (Reveler's Dance), the title menu (Song of Heroes). Wired through `Data/Audio/audio.music.*.json`. |
| FREE Adventure Music Pack | (see My Assets) | (see My Assets) | (see My Assets) | `Assets/FREE Adventure Music Pack/` | U-6 music: the mine (dungeon forest unsettling loop), combat (heroic fight theme), a severe fight (dramatic fight situation), victory (heroic build up), the Lucky Strike (tavern loop). |

Version numbers and IDs come from the packages' own Asset Store metadata.

## Rules for using pack content
- Never edit files inside a pack folder. Re-importing or updating a pack would overwrite the edits, and the files aren't in git anyway.
- Built-in-pipeline materials: `CRPG/Art/Build Art Look Test Scene` copies them to `Art/ThirdParty/<Pack>/` and converts the copies with URP's material upgrader. Scene instances point at the copies.
- Polytope's characters use a built-in-pipeline shader with color masks. `Crpg/Art/MaskTint` (`Art/Shaders/CrpgMaskTint.shader`) is our own URP version: it reads the same mask textures and color properties.
- Add a row here when a new pack goes into the project.
