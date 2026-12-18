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
| Mixamo animations (15 clips, on X Bot) | Adobe Mixamo | downloaded 2026-12-13 by the owner | n/a (mixamo.com, free Adobe account) | `Assets/ThirdParty/Animations/Mixamo/` (sources in `Tools/Mixamo/Animations/`, also ignored) | Humanoid combat and story clips (attacks, block, dodge, hit, death, kneel, pray, injured idle), set up by `Code/Editor/MixamoAnimationImporter.cs`. List and notes: `Tools/Mixamo/README.md`. Used by Rook's controller (`Art/Generated/Characters/matthias-rook/`, docs/art/meshy-pipeline.md). |

Version numbers and IDs come from the packages' own Asset Store metadata.

## Rules for using pack content
- Never edit files inside a pack folder. Re-importing or updating a pack would overwrite the edits, and the files aren't in git anyway.
- Built-in-pipeline materials: `CRPG/Art/Build Art Look Test Scene` copies them to `Art/ThirdParty/<Pack>/` and converts the copies with URP's material upgrader. Scene instances point at the copies.
- Polytope's characters use a built-in-pipeline shader with color masks. `Crpg/Art/MaskTint` (`Art/Shaders/CrpgMaskTint.shader`) is our own URP version: it reads the same mask textures and color properties.
- Add a row here when a new pack goes into the project.

## Sound sources (BB-3): CC0, kept outside the repository
All of these are **CC0 1.0** (public domain dedication): no credit is required, but the Credits screen names them anyway. The licence was checked on each pack's page on 2026-12-14 (and in the pack's own licence file where it has one).

**The original files are not in the repository.** `Assets/ThirdParty/` is git-ignored, and the long originals would not fit the Git LFS budget anyway, so only our **processed copies** are committed (`Assets/_Project/Audio/Processed/`, 7.7 MB, cut, layered and levelled by `Tools/Audio/process_audio.py`). The originals stay on the owner's laptop in the two folders below, each pack with a `SOURCE.txt`; `Tools/Audio/manifest.json` names the exact file behind every processed clip.

| Pack | Author | Page | Original files at | Used for |
|---|---|---|---|---|
| RPG Audio | Kenney | https://kenney.nl/assets/rpg-audio | `C:\Users\antho\CRPG-audio-incoming\kenney-rpg-audio\` | Books and pages, cloth, coins, doors, latches, creaks, chops: loot, Library, chest, lock, panels, market, mine timbers; DD-11: barrel and drawer creaks, sacks, paper, small metal, searching a body (cloth, belts, buckles), the cobble scuff. |
| Impact Sounds | Kenney | https://kenney.nl/assets/impact-sounds | `C:\Users\antho\CRPG-audio-extra\kenney-impact-sounds\` | Footsteps (stone, wood, dirt; DD-11: mud, straw, cobbles, mine gravel), weapon and shield impacts, the forge hammer, glass for frost and chimes, the interface click, picking up glass, the drawer's stop, patter for rain on canvas. |
| Interface Sounds | Kenney | https://kenney.nl/assets/interface-sounds | `C:\Users\antho\CRPG-audio-extra\kenney-interface-sounds\` | Hover tick, error buzz, the bow-shot stand-in. |
| RPG Sound Pack | artisticdude | https://opengameart.org/content/rpg-sound-pack | `C:\Users\antho\CRPG-audio-incoming\artisticdude-rpg-sound-pack\` | Sword swings, spells, coins, the scene-change door, slime, beetle bites; DD-11: sacks, a bottle, small metal items, cloth and chainmail for searching a body. |
| 100 CC0 SFX | rubberduck | https://opengameart.org/content/100-cc0-sfx | `C:\Users\antho\CRPG-audio-extra\rubberduck-100-sfx\` | Bells and chimes (heal, quest, level up, hero point), dishes, drips, metal; DD-11: barrel lids, drawers, glass, paper, the squelch in mud steps, bakery pans, eaves and mine drips. |
| 80 CC0 creature SFX | rubberduck | https://opengameart.org/content/80-cc0-creature-sfx | `C:\Users\antho\CRPG-audio-extra\rubberduck-creature-sfx\` | Grunts when a person is hit, breaths (ghosts, the Mark's whisper), an insect chirp; DD-11: distant dogs barking (place sound). |
| Dark Cavern Ambient | Paul Wortmann | https://opengameart.org/content/dark-cavern-ambient | `C:\Users\antho\CRPG-audio-incoming\paul-wortmann-dark-cavern-ambient\` | The Breach's music (both tracks, with the tomb ambience under them). |
| Forgoten tomb ambience (the page's spelling) | kindland | https://opengameart.org/node/22230 | `C:\Users\antho\CRPG-audio-incoming\kindland-forgotten-tomb-ambience\` | The Breach's music; the dream music (slowed, filtered, with reverb). |
| Dungeon Ambience | yd | https://opengameart.org/content/dungeon-ambience | `C:\Users\antho\CRPG-audio-incoming\yd-dungeon-ambience\` | Mine and chapel ambience; DD-11: the low room tone under the mine drips. |
| Forest Ambience | TinyWorlds | https://opengameart.org/content/forest-ambience | `C:\Users\antho\CRPG-audio-extra\tinyworlds-forest-ambience\` | Birds in the town and road ambience; the morning sound. |
| River | pro-sensory | https://opengameart.org/content/river | `C:\Users\antho\CRPG-audio-extra\pro-sensory-river\` | Running water (place sound), the stream in the road ambience. |
| Fireplace Sound loop | PagDev | https://opengameart.org/content/fireplace-sound-loop | `C:\Users\antho\CRPG-audio-extra\pagdev-fireplace\` | Fires, torches, the forge hearth, the tavern; DD-11: the bakery oven. |
| Ghost breath | qubodup | https://opengameart.org/content/ghost-breath | `C:\Users\antho\CRPG-audio-extra\qubodup-ghost-breath\` | Ghosts and ward-wraiths; the Mark's whisper (reversed, low-passed, long reverb). |
| 30 CC0 SFX loops | rubberduck | https://opengameart.org/content/30-cc0-sfx-loops | `C:\Users\antho\CRPG-audio-extra\rubberduck-sfx-loops\` | DD-11: rain on roofs and on canvas (`rain.ogg`, tiled and filtered), the low body of the fells wind (`noise_01.ogg`, band-passed). |

Wind (including most of the DD-11 fells wind), the Breach's hum and the ward stones' tone are made by the script itself (filtered noise and sine tones), so they have no source.

Looked at and **rejected because they are not CC0** (OpenGameArt): "Bow & Arrow Shot" (CC-BY-SA 3.0), "Fire Loop" (CC-BY 3.0), "Wind Loop" (CC-BY 3.0), and three spell packs whose pages list other licences ("3 Heal Spells", "Magic SFX Sample", "Spell Sounds Starter Pack").

**Missing (DD-11):** no CC0 hen or chicken recording is on disk, so `audio.place.chickens` has no clip yet and is listed in `Assets/_Project/Audio/silent-cues.json`.

**Voice test:** five lines spoken by **Kokoro-82M** (hexgrad, Apache License 2.0, https://github.com/hexgrad/kokoro). The model and its Python environment live at `C:\Users\antho\CRPG-audio-incoming\kokoro\`, outside the repository; only the five levelled recordings are committed (`Audio/Processed/voice/`). See `Tools/Voice/README.md`.

**Still wanted from the Asset Store (the owner must import them; the EULA rules above apply):** "FREE Fantasy Medieval Combat" and "Medieval Archery Combat", for weapon, shield and bow sounds.

## Fonts (V-3)
Unlike the packs, these **are** committed: the SIL Open Font License 1.1 lets us ship and redistribute them, as long as the licence text travels with them (it does: `OFL-*.txt` next to each font) and we don't sell the fonts on their own. All three come from the Google Fonts collection; the Alegreya and Cinzel files are Fontsource's Latin subsets.

| Font | Designer | Licence | Files (in `Assets/_Project/UI/Fonts/`) | Where we use it |
|---|---|---|---|---|
| Alegreya (Regular, Bold, Italic) | Juan Pablo del Peral, Huerta Tipográfica | SIL OFL 1.1 (`OFL-Alegreya.txt`) | `Alegreya-*.ttf`, font assets `Alegreya*SDF.asset` | All body text (`.crpg-root` in `crpg.uss`). |
| Cinzel (SemiBold, Bold) | Natanael Gama | SIL OFL 1.1 (`OFL-Cinzel.txt`) | `Cinzel-*.ttf`, `Cinzel*SDF.asset` | Titles, speaker names and main-menu buttons. |
| Noto Sans Math | The Noto Project Authors | SIL OFL 1.1 (`OFL-NotoSansMath.txt`) | `NotoSansMath-Regular.ttf`, `Noto Sans Math SDF.asset` | Fallback for symbols the other two lack (→ ◆ ▸ ✓ ≤). |

The font assets and the UI skin textures (`UI/Skin/`) are made by `CRPG/Art/Build UI Skin` (`Code/Editor/UiSkinBuilder.cs`).

## UMA (HH-8)
**UMA 3.1.7** (Unity Multipurpose Avatar), by the UMA Steering Group, MIT licence (code) with its `CONTENT_LICENSE.md` for the bundled UMA3 content; from the official GitHub release https://github.com/umasteeringgroup/UMA/releases/tag/v3.1.7, file `UMA31_f7_NoPackages.unitypackage` (SHA-256 `11b5f5c8…352d8e8b`). Approved by the owner 2026-12-17; kept in the project but **not in git** (owner, 2026-12-18): it lives in `Assets/UMA/` (git-ignored) and `Tools/Setup/install-uma.ps1` downloads and imports the same file on a fresh checkout. It needs Unity's Timeline package (`com.unity.timeline`, added with the owner's OK 2026-12-18). MIT asks that the copyright notice travel with the code: the release build's `Licenses` folder carries UMA's `LICENSE.md`.
