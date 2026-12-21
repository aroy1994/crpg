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

## Sound sources (QB-9 candidates, 2026-12-19): CC0, kept outside the repository
Found for Batch 16's sound pass. All are used under **CC0 1.0**. For the sets in the first table, CC0 was the **only** licence listed on the page on 2026-12-19, the day they were downloaded; the five dual-licensed sets have their own table below. "Submitter" is the OpenGameArt account that posted the set, which is not always the person who recorded it (the page and the `SOURCE.txt` say more). The originals are in `C:\Users\antho\CRPG-audio-extra\<folder>\`, each with a `SOURCE.txt`; the zips are in `C:\Users\antho\CRPG-audio-extra\_zips\`.

Our processed copies are **staged, not in the game yet, and laptop-only**: `C:\Users\antho\CRPG-audio-staged\` (250 Ogg Vorbis files, 8.8 MB), rebuilt at any time from `Tools/Audio/manifest-staged.json` (see `Tools/Audio/README.md`, "Staged sounds"). `docs/audio/sound-gaps.md` says which cue each one is for.

| Set | Submitter | Page | Folder | Used for (staged clip families) |
|---|---|---|---|---|
| Bird,cricket,frog and mosquito sounds | Aj_ | https://opengameart.org/content/birdcricketfrog-and-mosquito-sounds | `oga-aj-birdcricketfrog-and-mosquito-sounds\` | night-insects |
| Bat Screeches | AntumDeluge | https://opengameart.org/content/bat-screeches | `oga-antumdeluge-bat-screeches\` | animal-bat |
| Bear Growls | AntumDeluge | https://opengameart.org/content/bear-growls | `oga-antumdeluge-bear-growls\` | creature-bear |
| Fire Crackling | AntumDeluge | https://opengameart.org/content/fire-crackling | `oga-antumdeluge-fire-crackling\` | creature-wisp (QB-13) |
| Kitten Mew | AntumDeluge | https://opengameart.org/content/kitten-mew | `oga-antumdeluge-kitten-mew\` | animal-cat |
| Sheep Baa | AntumDeluge | https://opengameart.org/content/sheep-baa | `oga-antumdeluge-sheep-baa\` | animal-sheep |
| Tree Creaking | AntumDeluge | https://opengameart.org/content/tree-creaking | `oga-antumdeluge-tree-creaking\` | tree-creak |
| Freeze Spell | artisticdude | https://opengameart.org/content/freeze-spell-0 | `oga-artisticdude-freeze-spell-0\` | spell-cold |
| Swishes Sound Pack | artisticdude | https://opengameart.org/content/swishes-sound-pack | `oga-artisticdude-swishes-sound-pack\` | weapon-miss |
| 68 Workshop Sounds | bart | https://opengameart.org/content/68-workshop-sounds | `oga-bart-68-workshop-sounds\` | forge |
| Heartbeat sounds | bart | https://opengameart.org/content/heartbeat-sounds | `oga-bart-heartbeat-sounds\` | sting-tension |
| Ice spells | bart | https://opengameart.org/content/ice-spells | `oga-bart-ice-spells\` | spell-cold |
| Dog Growl | bonebrah | https://opengameart.org/content/dog-growl | `oga-bonebrah-dog-growl\` | animal-dog-growl |
| Stone Door | bonebrah | https://opengameart.org/content/stone-door | `oga-bonebrah-stone-door\` | door-stone |
| Wolf Monster Sound | CaveboyTup | https://opengameart.org/content/wolf-monster-sound | `oga-caveboytup-wolf-monster-sound\` | creature-wolf |
| rumble fx | cinameng | https://opengameart.org/content/rumble-fx | `oga-cinameng-rumble-fx\` | blast, rumble |
| Frog Croaks | EZduzziteh | https://opengameart.org/content/frog-croaks | `oga-ezduzziteh-frog-croaks\` | animal-frog, night-insects |
| Horse Trotting | EZduzziteh | https://opengameart.org/content/horse-trotting | `oga-ezduzziteh-horse-trotting\` | horse-trot |
| Electricity Game Sound Pack | faxcorp | https://opengameart.org/content/electricity-game-sound-pack | `oga-faxcorp-electricity-game-sound-pack\` | spell-electricity |
| Boar | fvcalderan | https://opengameart.org/content/boar-0 | `oga-fvcalderan-boar-0\` | animal-boar |
| Crow | fvcalderan | https://opengameart.org/content/crow | `oga-fvcalderan-crow\` | animal-crow |
| Insect Sounds | fvcalderan | https://opengameart.org/content/insect-sounds | `oga-fvcalderan-insect-sounds\` | creature-crawler |
| Crows singing | IgnasD | https://opengameart.org/content/crows-singing | `oga-ignasd-crows-singing\` | crows |
| Ice breaking/shattering | IgnasD | https://opengameart.org/content/ice-breakingshattering | `oga-ignasd-ice-breakingshattering\` | mark-swell |
| Meow | IgnasD | https://opengameart.org/content/meow | `oga-ignasd-meow\` | animal-cat |
| Wind | IgnasD | https://opengameart.org/content/wind | `oga-ignasd-wind\` | cast-primal, wind-gust |
| Ambient Bird Sounds | isaiah658 | https://opengameart.org/content/ambient-bird-sounds | `oga-isaiah658-ambient-bird-sounds\` | birds-day |
| Loopable Dungeon Ambience | JaggedStone | https://opengameart.org/content/loopable-dungeon-ambience | `oga-jaggedstone-loopable-dungeon-ambience\` | mine-deep |
| Magic Spell SFX | JaggedStone | https://opengameart.org/content/magic-spell-sfx | `oga-jaggedstone-magic-spell-sfx\` | cast-arcane, spell-force, spell-mental |
| Mining sample | jordan4ibanez | https://opengameart.org/content/mining-sample | `oga-jordan4ibanez-mining-sample\` | mine-work |
| 7 Assorted Sound Effects (Menu, Level Up) | Joth | https://opengameart.org/content/7-assorted-sound-effects-menu-level-up | `oga-joth-7-assorted-sound-effects-menu-level-up\` | sting-transition |
| Chunky Explosion | Joth | https://opengameart.org/content/chunky-explosion | `oga-joth-chunky-explosion\` | blast |
| Accept/ Decline UI Menu | KarateStudios | https://opengameart.org/content/accept-decline-ui-menu | `oga-karatestudios-accept-decline-ui-menu\` | ui-cancel, ui-confirm |
| Cat Purr & Meow | Kerzoven | https://opengameart.org/content/cat-purr-meow | `oga-kerzoven-cat-purr-meow\` | animal-cat, cat-purr |
| Swamp Environment Audio | LokiF | https://opengameart.org/content/swamp-environment-audio | `oga-lokif-swamp-environment-audio\` | night-insects, pond-bubbles |
| wind1 | Luke.RUSTLTD | https://opengameart.org/content/wind1 | `oga-luke-rustltd-wind1\` | wind-hill |
| Earthquake and Open sesame | mieki256 | https://opengameart.org/content/earthquake-and-open-sesame | `oga-mieki256-earthquake-and-open-sesame\` | blast |
| Muffled Distant Explosion | NenadSimic | https://opengameart.org/content/muffled-distant-explosion | `oga-nenadsimic-muffled-distant-explosion\` | blast |
| Dark Ambiences | Ogrebane | https://opengameart.org/content/dark-ambiences | `oga-ogrebane-dark-ambiences\` | sting-tension |
| Rain in the Gutter Loop | Ogrebane | https://opengameart.org/content/rain-gutter-loop | `oga-ogrebane-rain-gutter-loop\` | rain-gutter |
| Teleport Spell | Ogrebane | https://opengameart.org/content/teleport-spell | `oga-ogrebane-teleport-spell\` | cast-arcane |
| open chest SFX | Oiboo | https://opengameart.org/content/open-chest-sfx | `oga-oiboo-open-chest-sfx\` | chest |
| Animal or beast sounds | pauliuw | https://opengameart.org/content/animal-or-beast-sounds | `oga-pauliuw-animal-or-beast-sounds\` | creature-bear, creature-wolf |
| Dog sounds | pauliuw | https://opengameart.org/content/dog-sounds | `oga-pauliuw-dog-sounds\` | animal-dog-bark, animal-dog-whine |
| Explosion somewhere far | pauliuw | https://opengameart.org/content/explosion-somewhere-far | `oga-pauliuw-explosion-somewhere-far\` | blast-distant |
| Forest bird sounds | pauliuw | https://opengameart.org/content/forest-bird-sounds | `oga-pauliuw-forest-bird-sounds\` | woods |
| Air whoosh | pyranostudios | https://opengameart.org/content/air-whoosh | `oga-pyranostudios-air-whoosh\` | sting-whoosh |
| 20 Rustles of dry leaves | qubodup | https://opengameart.org/content/20-rustles-dry-leaves | `oga-qubodup-20-rustles-dry-leaves\` | cast-primal |
| 3 dark magic spells | qubodup | https://opengameart.org/content/3-dark-magic-spells | `oga-qubodup-3-dark-magic-spells\` | cast-occult |
| 37 hits/punches | qubodup | https://opengameart.org/content/37-hitspunches | `oga-qubodup-37-hitspunches\` | unarmed-hit, weapon-critical, weapon-hit |
| 4 Atmospheric ghostly loops | qubodup | https://opengameart.org/content/4-atmospheric-ghostly-loops | `oga-qubodup-4-atmospheric-ghostly-loops\` | mark-swell |
| 42 Snow and Gravel Footsteps | qubodup | https://opengameart.org/content/42-snow-and-gravel-footsteps | `oga-qubodup-42-snow-and-gravel-footsteps\` | footstep-gravel |
| 6 Short water splashes | qubodup | https://opengameart.org/content/6-short-water-splashes | `oga-qubodup-6-short-water-splashes\` | footstep-water |
| Dog Snarl Grunt Grumble | qubodup | https://opengameart.org/content/dog-snarl-grunt-grumble | `oga-qubodup-dog-snarl-grunt-grumble\` | animal-dog-growl, creature-wolf |
| Door Open, Door Close Set | qubodup | https://opengameart.org/content/door-open-door-close-set | `oga-qubodup-door-open-door-close-set\` | door-close, door-open |
| Dripping water loop | qubodup | https://opengameart.org/content/dripping-water-loop | `oga-qubodup-dripping-water-loop\` | mine-deep |
| Earth Element Magic Spell | qubodup | https://opengameart.org/content/earth-element-magic-spell | `oga-qubodup-earth-element-magic-spell\` | cast-primal |
| Energy Drain | qubodup | https://opengameart.org/content/energy-drain | `oga-qubodup-energy-drain\` | spell-void |
| Fantozzi's Footsteps (Grass/Sand & Stone) | qubodup | https://opengameart.org/content/fantozzis-footsteps-grasssand-stone | `oga-qubodup-fantozzis-footsteps-grasssand-stone\` | footstep-grass, footstep-stone |
| Liquid Bottle Drink Set | qubodup | https://opengameart.org/content/liquid-bottle-drink-set | `oga-qubodup-liquid-bottle-drink-set\` | potion |
| Squeaky Rat | qubodup | https://opengameart.org/content/squeaky-rat | `oga-qubodup-squeaky-rat\` | creature-rat |
| Mystery Sting | railkill | https://opengameart.org/content/mystery-sting | `oga-railkill-mystery-sting\` | sting-tension |
| Sea and river wave sounds | RandomMind | https://opengameart.org/content/sea-and-river-wave-sounds | `oga-randommind-sea-and-river-wave-sounds\` | river |
| UI Sound Effects (Button Clicks, User Feedback, Notifications) | Robin Lamb | https://opengameart.org/content/ui-sound-effects-button-clicks-user-feedback-notifications | `oga-robin-lamb-ui-sound-effects-button-clicks-user-feedback-notifications\` | ui-click, ui-confirm, ui-tab |
| 100 CC0 metal and wood SFX | rubberduck | https://opengameart.org/content/100-cc0-metal-and-wood-sfx | `oga-rubberduck-100-cc0-metal-and-wood-sfx\` | lock, sit |
| 100 CC0 SFX #2 | rubberduck | https://opengameart.org/content/100-cc0-sfx-2 | `oga-rubberduck-100-cc0-sfx-2\` | footstep-water, footstep-wood, stream-shallows, thunder |
| 40 CC0 water / splash / slime SFX | rubberduck | https://opengameart.org/content/40-cc0-water-splash-slime-sfx | `oga-rubberduck-40-cc0-water-splash-slime-sfx\` | footstep-water |
| 75 CC0 breaking / falling / hit sfx | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | `oga-rubberduck-75-cc0-breaking-falling-hit-sfx\` | blast, rock-break, rockfall |
| 80 CC0 RPG SFX | rubberduck | https://opengameart.org/content/80-cc0-rpg-sfx | `oga-rubberduck-80-cc0-rpg-sfx\` | coins, foley-armour, pickup-gem, spell-fire |
| Cure Magic | Someoneman | https://opengameart.org/content/cure-magic | `oga-someoneman-cure-magic\` | cast-divine, spell-vitality |
| 10 Book Page Flips | StarNinjas | https://opengameart.org/content/10-book-page-flips | `oga-starninjas-10-book-page-flips\` | pickup-paper, ui-page |
| 10 Impact/Shield Blocks | StarNinjas | https://opengameart.org/content/10-impactshield-blocks | `oga-starninjas-10-impactshield-blocks\` | shield-block |
| 20 Sword Sound Effects (Attacks and Clashes) | StarNinjas | https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes | `oga-starninjas-20-sword-sound-effects-attacks-and-clashes\` | weapon-critical, weapon-parry |
| 4 Door Closes | StarNinjas | https://opengameart.org/content/4-door-closes | `oga-starninjas-4-door-closes\` | door-close |
| Cave In | StarNinjas | https://opengameart.org/content/cave-in | `oga-starninjas-cave-in\` | blast, rockfall |
| Crowd Shouting/Speaking Ambience | StarNinjas | https://opengameart.org/content/crowd-shoutingspeaking-ambience | `oga-starninjas-crowd-shoutingspeaking-ambience\` | crowd, crowd-tavern |
| Their Coming (generic horn sound) | StumpyStrust | https://opengameart.org/content/their-coming-generic-horn-sound | `oga-stumpystrust-their-coming-generic-horn-sound\` | sting-combat |
| Ambient horror | techiew | https://opengameart.org/content/ambient-horror | `oga-techiew-ambient-horror\` | tension |
| Breaking Rock | themightyglider | https://opengameart.org/content/breaking-rock | `oga-themightyglider-breaking-rock\` | rock-break |
| Catching fire | themightyglider | https://opengameart.org/content/catching-fire | `oga-themightyglider-catching-fire\` | creature-wisp (QB-13) |
| Hammer on Anvil | themightyglider | https://opengameart.org/content/hammer-on-anvil | `oga-themightyglider-hammer-on-anvil\` | forge |
| Moving Boulder | themightyglider | https://opengameart.org/content/moving-boulder | `oga-themightyglider-moving-boulder\` | rockfall |
| Different steps on wood, stone, leaves, gravel and mud | TinyWorlds | https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud | `oga-tinyworlds-different-steps-on-wood-stone-leaves-gravel-and-mud\` | footstep-gravel, footstep-leaves, footstep-mud, footstep-stone, footstep-wood |
| Depth of Despair | Tsorthan Grove | https://opengameart.org/content/depth-of-despair | `oga-tsorthan-grove-depth-of-despair\` | tension |
| Fantasy Weapons and Apparel SFX Library | Vehicle | https://opengameart.org/content/fantasy-weapons-and-apparel-sfx-library | `oga-vehicle-fantasy-weapons-and-apparel-sfx-library\` | arrow-nock, foley-armour, foley-leather, footstep-boot, sit, weapon-draw, weapon-parry, weapon-sheathe |
| Blacksmith's Hammer | VishwaJai | https://opengameart.org/content/blacksmiths-hammer | `oga-vishwajai-blacksmiths-hammer\` | forge |
| Creaky Door Hinge Spooky | w.forster.1 | https://opengameart.org/content/creaky-door-hinge-spooky | `oga-w-forster-1-creaky-door-hinge-spooky\` | door-creak |
| Horde War Drums loop | William Hector | https://opengameart.org/content/horde-war-drums-loop | `oga-william-hector-horde-war-drums-loop\` | combat-drums, sting-combat |
| Crickets Ambient Noise - loopable | Wolfgang_ | https://opengameart.org/content/crickets-ambient-noise-loopable | `oga-wolfgang-crickets-ambient-noise-loopable\` | night-insects |
| Rain (loopable) | Ylmir | https://opengameart.org/content/rain-loopable | `oga-ylmir-rain-loopable\` | rain |
| Crow caw | zeroisnotnull | https://opengameart.org/content/crow-caw | `oga-zeroisnotnull-crow-caw\` | animal-crow |

The staged clips also reuse four packs already listed above: Kenney's RPG Audio (cloth), rubberduck's 80 CC0 creature SFX (a howl), PagDev's fireplace and qubodup's ghost breath.

**Downloaded but not used yet** (CC0, same folder, each with a `SOURCE.txt`): 85 short music jingles (Kenney), 80 CC0 creature SFX #2 (rubberduck), 35 wooden cracks (qubodup), Swamp Environment Audio's other loops (LokiF), Metal interactions (qubodup), Equipment clicks II (LFA), UI sounds (StumpyStrust), 3 melee sounds (remaxim), Fantasy magic spell (Almitory), Wind whoosh loop (SketchMan3), Reversing time (isaiah658), Water splash and sand footsteps (Peludo), Stone, rock or wood moved (pauliuw), Who killed one of our own (Nocturnal_Vanguard; not checked for speech), Rain and long thunder (WuxiaScrub).

**Used under CC0 (dual-licensed).** These five OpenGameArt pages list other licences beside CC0. We use each set under its CC0 option (the owner's "go with recommendations" rule, relayed by the coordinator on 2026-12-19); each `SOURCE.txt` says the same.

| Set | Submitter | Page | Folder | Licences on the page | Used for (staged clip families) |
|---|---|---|---|---|---|
| Footsteps Leather, Cloth, Armor | HaelDB | https://opengameart.org/content/footsteps-leather-cloth-armor | `oga-haeldb-footsteps-leather-cloth-armor\` | OGA-BY 3.0, CC0. **Used under CC0 (dual-licensed).** | footstep-armour, footstep-cloth, footstep-leather |
| Dog barking mono | HaelDB | https://opengameart.org/content/dog-barking-mono | `oga-haeldb-dog-barking-mono\` | OGA-BY 3.0, CC0. **Used under CC0 (dual-licensed).** | animal-dog-bark, dogs |
| Spell Sounds | HaelDB | https://opengameart.org/content/spell-sounds | `oga-haeldb-spell-sounds\` | OGA-BY 3.0, CC0. **Used under CC0 (dual-licensed).** | cast-arcane, cast-divine, spell-electricity |
| Rain on window loop | alxl | https://opengameart.org/content/rain-on-window-loop | `oga-alxl-rain-on-window-loop\` | CC-BY 4.0, CC-BY 3.0, OGA-BY 3.0, CC0. **Used under CC0 (dual-licensed).** | rain-window |
| Battle Sound Effects | Ogrebane | https://opengameart.org/content/battle-sound-effects | `oga-ogrebane-battle-sound-effects\` | CC-BY 3.0, CC-BY-SA 3.0, GPL 3.0, GPL 2.0, CC0. **Used under CC0 (dual-licensed).** | bow-shot, weapon-miss |

**Not CC0, so not taken:** the Sonniss GDC bundles (their own royalty-free licence, not a public-domain dedication). **Needs an account, so left for the owner:** Freesound (its CC0 filter has hens, horses, owls, pigs, goats and tavern crowds, but downloads need a sign-in). Wikimedia Commons refused unidentified scripted searches.

## Sound sources wired in QB-9 (2026-12-19): CC0, in the repository

QB-9 copied **115** of the staged clips above into the game, at `Assets/_Project/Audio/Processed/cc0/<sfx|place|ambience|music>/` (plain Git, not LFS: the owner's rule of 2026-12-19, see `docs/storage.md`). Every one is CC0 1.0: the sets are listed in the tables above (the five dual-licensed sets are used under their CC0 option), and Kenney's RPG Audio (`in:`) and PagDev's fireplace loop are in the BB-3 table. Each clip's recipe (source file, trims, layers, measured loudness) is its entry in `Tools/Audio/manifest.json` whose `out` starts with `cc0/`; the rest stay staged and are listed in `docs/audio/sound-gaps.md`.

| Cue | Clip family | Clips | Source sets (folder under `CRPG-audio-extra\`, or `in:` for a pack in `CRPG-audio-incoming\`) |
|---|---|---|---|
| `audio.ambience.mine-deep` | ambience/mine-deep | 1 | `oga-jaggedstone-loopable-dungeon-ambience`, `oga-qubodup-dripping-water-loop` |
| `audio.music.sting-combat` | music/sting-combat | 2 | `oga-william-hector-horde-war-drums-loop`, `oga-stumpystrust-their-coming-generic-horn-sound` |
| `audio.music.sting-tension` | music/sting-tension | 2 | `oga-railkill-mystery-sting`, `oga-bart-heartbeat-sounds`, `oga-ogrebane-dark-ambiences` |
| `audio.music.tension` | music/tension | 2 | `oga-techiew-ambient-horror`, `oga-tsorthan-grove-depth-of-despair` |
| `audio.place.birds` | ambience/birds-day | 1 | `oga-isaiah658-ambient-bird-sounds` |
| `audio.place.crowd` | place/crowd | 1 | `oga-starninjas-crowd-shoutingspeaking-ambience` |
| `audio.place.crows` | place/crows | 1 | `oga-ignasd-crows-singing` |
| `audio.place.dogs` | place/dogs | 1 | `oga-haeldb-dog-barking-mono` |
| `audio.place.forge` | place/forge | 1 | `pagdev-fireplace`, `oga-themightyglider-hammer-on-anvil`, `oga-vishwajai-blacksmiths-hammer`, `oga-bart-68-workshop-sounds` |
| `audio.place.mine-work` | place/mine-work | 1 | `oga-jordan4ibanez-mining-sample` |
| `audio.place.night-insects` | ambience/night-insects | 1 | `oga-wolfgang-crickets-ambient-noise-loopable`, `oga-lokif-swamp-environment-audio`, `oga-ezduzziteh-frog-croaks`, `oga-aj-birdcricketfrog-and-mosquito-sounds` |
| `audio.place.river` | place/river | 1 | `oga-randommind-sea-and-river-wave-sounds` |
| `audio.place.stream` | place/stream-shallows | 1 | `oga-rubberduck-100-cc0-sfx-2` |
| `audio.place.tree-creak` | place/tree-creak | 1 | `oga-antumdeluge-tree-creaking` |
| `audio.place.wind-fells` | place/wind-hill | 2 | `oga-luke-rustltd-wind1` |
| `audio.place.wind-gust` | place/wind-gust | 2 | `oga-ignasd-wind` |
| `audio.sfx.chest` | sfx/chest | 1 | `oga-oiboo-open-chest-sfx` |
| `audio.sfx.coins` | sfx/coins | 2 | `oga-rubberduck-80-cc0-rpg-sfx` |
| `audio.sfx.door-close` | sfx/door-close | 4 | `oga-qubodup-door-open-door-close-set`, `oga-starninjas-4-door-closes` |
| `audio.sfx.door-creak` | sfx/door-creak | 1 | `oga-w-forster-1-creaky-door-hinge-spooky` |
| `audio.sfx.door-open` | sfx/door-open | 3 | `oga-qubodup-door-open-door-close-set` |
| `audio.sfx.door-stone` | sfx/door-stone | 1 | `oga-bonebrah-stone-door` |
| `audio.sfx.foley-armour` | sfx/foley-armour | 5 | `oga-rubberduck-80-cc0-rpg-sfx`, `oga-vehicle-fantasy-weapons-and-apparel-sfx-library` |
| `audio.sfx.foley-cloth` | sfx/foley-cloth | 4 | `in:kenney-rpg-audio` |
| `audio.sfx.foley-leather` | sfx/foley-leather | 6 | `oga-vehicle-fantasy-weapons-and-apparel-sfx-library` |
| `audio.sfx.footstep-armour` | sfx/footstep-armour | 4 | `oga-haeldb-footsteps-leather-cloth-armor` |
| `audio.sfx.footstep-boot` | sfx/footstep-boot | 4 | `oga-vehicle-fantasy-weapons-and-apparel-sfx-library` |
| `audio.sfx.footstep-cloth` | sfx/footstep-cloth | 4 | `oga-haeldb-footsteps-leather-cloth-armor` |
| `audio.sfx.footstep-grass` | sfx/footstep-grass | 6 | `oga-qubodup-fantozzis-footsteps-grasssand-stone` |
| `audio.sfx.footstep-gravel` | sfx/footstep-gravel | 6 | `oga-tinyworlds-different-steps-on-wood-stone-leaves-gravel-and-mud`, `oga-qubodup-42-snow-and-gravel-footsteps` |
| `audio.sfx.footstep-leather` | sfx/footstep-leather | 4 | `oga-haeldb-footsteps-leather-cloth-armor` |
| `audio.sfx.footstep-leaves` | sfx/footstep-leaves | 4 | `oga-tinyworlds-different-steps-on-wood-stone-leaves-gravel-and-mud` |
| `audio.sfx.footstep-mud` | sfx/footstep-mud | 2 | `oga-tinyworlds-different-steps-on-wood-stone-leaves-gravel-and-mud` |
| `audio.sfx.footstep-stone` | sfx/footstep-stone | 5 | `oga-qubodup-fantozzis-footsteps-grasssand-stone`, `oga-tinyworlds-different-steps-on-wood-stone-leaves-gravel-and-mud` |
| `audio.sfx.footstep-water` | sfx/footstep-water | 6 | `oga-rubberduck-100-cc0-sfx-2`, `oga-qubodup-6-short-water-splashes`, `oga-rubberduck-40-cc0-water-splash-slime-sfx` |
| `audio.sfx.footstep-wood` | sfx/footstep-wood | 5 | `oga-rubberduck-100-cc0-sfx-2`, `oga-tinyworlds-different-steps-on-wood-stone-leaves-gravel-and-mud` |
| `audio.sfx.lock` | sfx/lock | 2 | `oga-rubberduck-100-cc0-metal-and-wood-sfx` |
| `audio.sfx.pickup-gem` | sfx/pickup-gem | 3 | `oga-rubberduck-80-cc0-rpg-sfx` |
| `audio.sfx.pickup-paper` | sfx/pickup-paper | 2 | `oga-starninjas-10-book-page-flips` |
| `audio.sfx.sit` | sfx/sit | 3 | `in:kenney-rpg-audio`, `oga-rubberduck-100-cc0-metal-and-wood-sfx`, `oga-vehicle-fantasy-weapons-and-apparel-sfx-library` |
| `audio.sfx.weapon-draw` | sfx/weapon-draw | 3 | `oga-vehicle-fantasy-weapons-and-apparel-sfx-library` |
| `audio.sfx.weapon-sheathe` | sfx/weapon-sheathe | 4 | `oga-vehicle-fantasy-weapons-and-apparel-sfx-library` |
| `audio.sfx.creature-construct` | sfx/creature-construct | 3 | `kenney-impact-sounds`, `oga-rubberduck-75-cc0-breaking-falling-hit-sfx`, `oga-rubberduck-100-cc0-metal-and-wood-sfx` |
| `audio.sfx.creature-stone` | sfx/creature-stone | 3 | `oga-themightyglider-moving-boulder`, `oga-themightyglider-breaking-rock`, `kenney-impact-sounds` |
| `audio.sfx.creature-bones` | sfx/creature-bones | 3 | `oga-rubberduck-100-cc0-metal-and-wood-sfx` |
| `audio.sfx.creature-wisp` | sfx/creature-wisp | 3 | `oga-themightyglider-catching-fire`, `oga-antumdeluge-fire-crackling` |
| `audio.sfx.creature-plant` | sfx/creature-plant | 3 | `oga-qubodup-20-rustles-dry-leaves`, `oga-rubberduck-100-cc0-metal-and-wood-sfx` |
| `audio.sfx.creature-wood` | sfx/creature-wood | 3 | `oga-rubberduck-100-cc0-metal-and-wood-sfx`, `oga-artisticdude-swishes-sound-pack` |
| `audio.sfx.story-bell` | sfx/story-bell | 1 | `kenney-impact-sounds` |
| `audio.sfx.story-crows` | sfx/story-crows | 1 | `oga-zeroisnotnull-crow-caw` |
| `audio.sfx.story-riders` | sfx/story-riders | 1 | `oga-ezduzziteh-horse-trotting` |
| `audio.sfx.story-rumble` | sfx/story-rumble | 1 | `oga-cinameng-rumble-fx` |
| `audio.sfx.story-swell` | sfx/story-swell | 2 | `oga-qubodup-4-atmospheric-ghostly-loops` |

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
