# Sound gaps (QB-9, 2026-12-19)

What the game's sound still lacks, what was found for it, and which staged file is meant for which cue. Written for Batch 16's QB-9 sound pass; the wiring (cue data, scenes) is that task's work.

**Wired (QB-9, 2026-12-19).** 115 of the 250 staged clips are now in the game, copied to `Assets/_Project/Audio/Processed/cc0/` (plain Git, owner approved) with their manifest entries and measurements moved to `manifest.json` and `last-run.json`. `docs/third-party-assets.md` ("Sound sources wired in QB-9") lists each cue and its sources. Wired: footsteps (grass, gravel, leaves, water, more stone, wood and mud; the boot, cloth, leather and armour layers), foley (cloth, leather and armour on the move, sitting down, doors closing, the stone door, the creaking door, more door, chest, lock, coin and paper clips, picking up a gem, drawing and sheathing a weapon), place layers (birds by day, crickets and frogs by night, the stream, wind gusts, creaking trees, crows, picks at the mine face, second crowd, forge, river, wind and dog clips) and the Deep Works' own bed, and music (tension, the combat and tension stingers). **Still staged** and left for later tasks: creatures and animals, spells and casting, combat hits, misses, parries and shield blocks, the blast and rockfall, rain and thunder, interface sounds, potion, bow and arrow, the horse, the tavern crowd, the war-drum loop, the transition and whoosh stings, the woods' second bed, and the tailings ponds' bubbles (left out on purpose: the ponds are kept silent). The sections below still describe every staged clip.

**Read this first**
- **Nobody has listened to any of these.** Clips were chosen from file names, lengths and measured levels, then cut, layered and levelled by script. Every row below wants an ear in the game before it stays.
- **The staged files are laptop-only**, in `C:\Users\antho\CRPG-audio-staged\` (250 Ogg Vorbis files, 8.8 MB). They are not in the repository. `Tools/Audio/manifest-staged.json` rebuilds them with one command (`Tools/Audio/README.md`, "Staged sounds"); `Tools/Audio/last-run-staged.json` has each file's measured length and loudness.
- **Every source is used under CC0.** For all but five sets, CC0 was the only licence on the page on 2026-12-19. Five sets are dual-licensed and are used under their CC0 option (the owner's "go with recommendations" rule, relayed by the coordinator the same day). `docs/third-party-assets.md` lists each one.
- **Teen rating:** hits are thuds, steel and wood. Nothing wet was used.

## Why the files are not in `Audio/Processed` or in Git
1. `SoundTests.EveryProcessedClip_IsUsedByACue` fails on any `.ogg` under `Assets/_Project/Audio/Processed/` that no cue plays, so unwired files there would break the tests for everyone in the checkout.
2. `.gitattributes` sends every `.ogg` to Git LFS, and the owner's rule is no more LFS. A one-line rule to keep these in plain Git was blocked by this session's permission mode, so nothing was changed.

**Decision needed when wiring (recommendation first):**
- **Recommended:** add one line to `.gitattributes` so new processed sounds stay in plain Git, for example `Assets/_Project/Audio/Processed/**/*.ogg -filter -diff -merge -text`. The 198 files already in LFS would then show as changed and move to plain Git on their next commit (11 MB); LFS keeps its old copies. 8.8 MB more in plain Git is small.
- Or keep new sounds laptop-only and have the build machine rebuild them from the manifests. This breaks `SoundTests` on a fresh checkout once cues name the files.

## How to wire a staged file
Move its entry from `manifest-staged.json` to `manifest.json`, copy the `.ogg` into `Assets/_Project/Audio/Processed/<kind>/`, add it to the cue's `clips` (or make the new cue), let Unity import it, and run **CRPG > Audio > Build Audio Library**.

File names below are relative to `C:\Users\antho\CRPG-audio-staged\`. "01-06" means `_01.ogg` to `_06.ogg`. LUFS is the measured range.

## 1. Footsteps

**Today:** seven surface cues (cobble, dirt, mine, mud, stone, straw, wood), five clips each, almost all cut from Kenney's impact sounds. No grass, gravel, leaves or water. No difference by body size or by what the walker wears.

| Staged file | For | Notes |
|---|---|---|
| `sfx/footstep-grass` 01-06 (-22) | **new** `audio.sfx.footstep-grass` | Left and right steps on grass or sand. The green, the fields, the road verges. |
| `sfx/footstep-gravel` 01-06 (-23 to -22) | **new** `audio.sfx.footstep-gravel` | One gravel step plus five crunches recorded on snow-covered gravel; they may sound too snowy. The Diggings path, the spoil heaps. |
| `sfx/footstep-leaves` 01-04 (-22) | **new** `audio.sfx.footstep-leaves` | Two recordings, each also at a second speed. The woods. |
| `sfx/footstep-water` 01-06 (-24 to -22) | **new** `audio.sfx.footstep-water` | Wet steps and small splashes. The Silverrun's shallows, stepping stones, flooded mine floor. |
| `sfx/footstep-stone` 06-10 (-26 to -22) | add to `audio.sfx.footstep-stone` | Real recorded steps, to mix with the impact-sound ones. |
| `sfx/footstep-wood` 06-10 (-22) | add to `audio.sfx.footstep-wood` | Same. |
| `sfx/footstep-mud` 06-07 (-22) | add to `audio.sfx.footstep-mud` | One recording at two speeds. |
| `sfx/footstep-boot` 01-04 (-22) | **new** `audio.sfx.footstep-boot` | Leather boot steps: a layer under any surface for booted or armoured walkers. |
| `sfx/footstep-cloth` 01-04, `sfx/footstep-leather` 01-04, `sfx/footstep-armour` 01-04 (-23 to -22) | **new** `audio.sfx.footstep-cloth`, `-leather`, `-armour` | A step layer by what the walker wears (robes and soft shoes, leather, metal), played with the surface step. The sources are very quiet recordings turned up a long way, so listen for hiss. Dual-licensed set, used under CC0. |

**By size (halfling to dwarf):** no separate recordings were found, and none are needed. Recommendation: one number per ancestry in the footstep player, applied to the surface cue as pitch and volume: halfling about +12 % pitch and -3 dB, elf +4 %, human 0, dwarf -8 % and +2 dB with the boot layer always on. That is code and data for QB-9, not new files.

**Still missing:** deep-water wading, snow, wooden stairs, a cart's wheels.

## 2. Foley

**Today:** doors (two cues), chest, lock, loot, coins, containers (barrel, drawer, sack), three pickups, searching a body. Nothing for clothes or armour on the move, sitting, or weapons leaving the sheath.

| Staged file | For | Notes |
|---|---|---|
| `sfx/foley-cloth` 01-04 (-24) | **new** `audio.sfx.foley-cloth` | Cloth rustle on movement: robes, townsfolk. Play every few steps, quietly. |
| `sfx/foley-leather` 01-06 (-25 to -24) | **new** `audio.sfx.foley-leather` | Leather creak: leather and studded armour. |
| `sfx/foley-armour` 01-05 (-24) | **new** `audio.sfx.foley-armour` | Chain and buckles: mail and plate. |
| `sfx/sit` 01-03 (-22) | **new** `audio.sfx.sit` | Cloth, a wooden creak and a soft thud, layered. Benches and stools at use spots. |
| `sfx/door-open` 04-06 (-22 to -17) | add to `audio.sfx.door-open` | Recorded wooden doors. |
| `sfx/door-close` 01-05 (-24 to -16) | **new** `audio.sfx.door-close` | There is no close sound today. |
| `sfx/door-stone` 01 (-16) | **new** `audio.sfx.door-stone` | Elder Age stone doors in the Deep Works and the Breach. |
| `sfx/door-creak` 01 (-20) | **new** `audio.sfx.door-creak` | A long hinge creak: the chapel door, gates, the Burnt Mill. |
| `sfx/chest` 03 (-16) | add to `audio.sfx.chest` | |
| `sfx/lock` 04-05 (-19 to -16) | add to `audio.sfx.lock` | Keys. |
| `sfx/weapon-draw` 01-04 (-25 to -18) | **new** `audio.sfx.weapon-draw` | When a fight starts. |
| `sfx/weapon-sheathe` 01-04 (-25 to -22) | **new** `audio.sfx.weapon-sheathe` | When it ends. |
| `sfx/arrow-nock` 01-03 (-22 to -20) | **new** `audio.sfx.arrow-nock` | An arrow leaving the quiver, before `bow-shot`. |
| `sfx/potion` 01-02 (-23 to -20) | **new** `audio.sfx.potion` | Cork and swallow. |
| `sfx/pickup-gem` 01-03 (-22 to -19) | **new** `audio.sfx.pickup-gem` | Gems and silver ore. |
| `sfx/coins` 05-06, `sfx/pickup-paper` 05-06 | add to `audio.sfx.coins`, `audio.sfx.pickup-paper` | |

**Still missing:** eating, a mug set down, a rope or ladder, climbing.

## 3. Ambience zones

**Today:** eleven area beds and fifteen place loops. Thin spots: no voices worth the name, one river loop for every stretch of water, no night insects, no day birds apart from the beds, one rain loop, one wind loop.

| Staged file | For | Notes |
|---|---|---|
| `ambience/birds-day_01` (-24, 26 s) | **the green**: a day-only layer; a second clip for `audio.ambience.town` or **new** `audio.place.birds` | Songbirds. Fade out at dusk. |
| `ambience/night-insects_01` (-24, 32 s) | **new** `audio.ambience.night` layer for the green, fields, road and riverside after dark; or a second clip for `audio.ambience.town-night` | Crickets, a few frogs, a night bird with reverb. **This is the only owl-like sound found; it is not an owl.** |
| `place/crowd_02` (-24, 22 s) | **the market**: add to `audio.place.crowd` | A real crowd talking. The source is called "shouting/speaking", so it may be too rowdy. |
| `place/crowd-tavern_01` (-24, 22 s) | **the tavern crowd**: **new** `audio.place.crowd-tavern`, or a layer in `audio.ambience.tavern` | The same crowd, slower, muffled, in a small room. |
| `place/forge_02` (-24, 22 s) | **the forge**: add to `audio.place.forge` | Hearth, anvil blows in two weights, a clatter of tools. |
| `place/river_02` (-24, 36 s) | **the river**: add to `audio.place.river` | A broad river's lapping; for the slow stretch below the mill. |
| `place/stream-shallows_01` (-24, 24 s) | **the Silverrun's riffles**: **new** `audio.place.stream` | Faster, lighter water for stones and shallows. Made from two short loops, so listen for the seam. |
| `place/pond-bubbles_01` (-24, 11 s) | **the tailings ponds**: **new** `audio.place.tailings` | Slow bubbling under a low drone; no birds, as the Dell Valley doc asks. |
| `ambience/mine-deep_01` (-24, 38 s) | **the mine, deeper down**: second clip for `audio.ambience.mine`, or the Deep Works' own bed | Dungeon room tone with drips. |
| `place/mine-work_01` (-24, 17 s) | **the mine at work**: **new** `audio.place.mine-work` | Picks on rock with a little echo. Only before the blast (the opening). |
| `place/wind-hill_01`, `_02` (-24, 34 s) | **wind on the hill**: add to `audio.place.wind-fells`, or the mine-hill bed | Recorded wind, to replace or join the script-made one. |
| `place/wind-gust_01`, `_02` (-24, 6.6 s) | **new** `audio.place.wind-gust` | One-shot gusts to play now and then on the hill and the road. |
| `place/tree-creak_01` (-24.5, 6.6 s) | **new** `audio.place.tree-creak` | The woods, in wind. |
| `ambience/woods_02` (**-31**, 34 s) | add to `audio.ambience.woods` | Forest birds and a breeze. Seven LU under target: the birdsong is too peaky for the limiter. Raise the cue's `volume` or leave it as a quiet bed. |
| `place/rain_02` (-24, 34 s) | **rain on roofs**: add to `audio.place.rain` | |
| `place/rain-gutter_01` (-24, 26 s) | **new** `audio.place.rain-gutter` | Water running off eaves. |
| `place/rain-window_01` (-24, 9 s) | **new** `audio.place.rain-window` | Rain on glass, for indoors while it rains (the tavern, the chapel). A short loop. Dual-licensed set, used under CC0. |
| `place/dogs_02` (-24, 9.7 s) | add to `audio.place.dogs` | A run of barks, muffled and with reverb to sit far off. Dual-licensed set, used under CC0. |
| `sfx/thunder_01` (-18), `_02` (-22, far off) | **new** `audio.sfx.thunder` | For the weather system. |
| `place/crows_01` (-24, 9 s) | **new** `audio.place.crows` | Several crows; the fields, the Burnt Mill. One-shot, not a loop. |
| `place/horse-trot_01` (-24, 10 s) | **new** `audio.place.horse-trot` | Hooves on a road, looped; for a rider or cart passing. |
| `place/cat-purr_01` (-24, 4.6 s) | **new** `audio.place.cat-purr` | Close to a sleeping cat. |

**Crossfading by position and time of day** is code for QB-9. The beds above are levelled to the same -24 LUFS so they can sit under each other.

**Still missing:** an owl; hens (`audio.place.chickens` is still on the silent list); a quiet murmuring tavern (the one crowd found is lively); a water wheel and millrace; a bell for the chapel; cart wheels; distant mine machinery; a real waterfall.

## 4. Music stingers and transitions

**Today:** nine music cues that crossfade by place and by fight. No stingers and no tension state.

| Staged file | For | Notes |
|---|---|---|
| `music/sting-combat_01` (-18, 5.2 s) | **new** `audio.music.sting-combat` | War drums under a horn call: explore to combat. |
| `music/sting-combat_02` (-18, 5.5 s) | same cue | Drums only. |
| `music/combat-drums_01` (-18, 14.8 s) | a drum layer under `audio.music.combat`, or a low-threat fight | The source is a loop; this cut has short fades at both ends, so check the seam. |
| `music/sting-tension_01` (-18, 5.7 s) | **new** `audio.music.sting-tension` | A "mystery sting": something noticed, a trap, the Mark stirring. |
| `music/sting-tension_02` (-18, 5.4 s) | same cue | Three slow heartbeats under a dark swell. |
| `music/tension_01` (-18, 18 s loop) | **new** `audio.music.tension` | The bed between explore and combat: enemies near but not yet fighting. |
| `music/tension_02` (-18, 38 s loop) | same cue, or a third Breach track | From a long dark-ambient piece. |
| `music/sting-transition_01` (-22, 6.6 s) | **new** `audio.music.sting-transition` | From a set of menu sounds, so it may be too game-like for area changes. Listen first. |
| `music/sting-whoosh_01` (-22, 5.3 s) | same cue | A long air whoosh for a scene change or the dream fade. |

**Still missing, and the weakest area:** real orchestral stingers (a combat-won flourish, a quest sting, a death sting), a calm night version of the town music, and an exploration-to-tension transition in the same key as the Asset Store tracks. CC0 music in this style is scarce. Kenney's 85 jingles were downloaded and left unused: they are short synthesised jingles and probably too bright. Recommendation: the owner listens to `jingles_HIT` and `jingles_PIZZA` in `CRPG-audio-extra\oga-kenney-85-short-music-jingles\`; if none fit, this needs a paid or CC-BY source, which is the owner's decision.

## 5. New things from the last two batches

| Staged file | For | Notes |
|---|---|---|
| `sfx/blast_01` (-14, 12.8 s, stereo) | **the opening blast**: **new** `audio.sfx.blast` | Explosion, a muffled low boom, 10 s of rumble, a shake, a cave-in at 1.4 s and seventeen falling rocks to 9.5 s, in a stone-room reverb. Louder than other effects on purpose. |
| `sfx/blast-distant_01` (-20) | **new** `audio.sfx.blast-distant` | The same event heard from the valley, or an aftershock. |
| `place/rumble_01` (-24, 12 s loop) | **new** `audio.place.rumble` | Ground rumble under the escape. |
| `sfx/rockfall` 01-03 (-20 to -16) | **new** `audio.sfx.rockfall` | Smaller falls during the escape and in the Upper Workings. |
| `sfx/rock-break` 01-04 (-24 to -17) | **new** `audio.sfx.rock-break` | A pick or a boulder breaking; rubble cleared. |
| `sfx/mark-swell` 01-02 (-20, 12.9 s, stereo) | **the Mark's cold whisper swell**: add to `audio.sfx.mark-whisper`, or **new** `audio.sfx.mark-swell` for the big moments | An eerie pad rising over 3 s, two reversed and slowed breaths, a slowed ice crack, a low hum. No words. |
| `sfx/animal-dog-bark` 01-05, `-growl` 01-04, `-whine` 01 (-20) | **new** `audio.sfx.animal-dog` (bark), `-dog-growl`, `-dog-whine` | Close-up dog, for the town dog. `audio.place.dogs` stays the far-off one. `bark_05` is a two-second run of barks from a dual-licensed set, used under CC0. |
| `sfx/animal-cat` 01-04 (-20) | **new** `audio.sfx.animal-cat` | Three mews and a kitten. |
| `sfx/animal-crow` 01-03 (-20) | **new** `audio.sfx.animal-crow` | Single caws. |
| `sfx/animal-sheep` 01-02, `-boar` 01-02, `-bat` 01-03, `-frog` 01-03 (-20) | **new** `audio.sfx.animal-sheep`, `-boar`, `-bat`, `-frog` | One recording each for sheep and boar, at two speeds. |
| `sfx/creature-wolf` 01-04 (-18) | **new** `audio.sfx.creature-wolf` | A snarl, a growl, a howl, a dog's snarl. The first is named "wolf monster", so it may be too monstrous. |
| `sfx/creature-bear` 01-03 (-18) | **new** `audio.sfx.creature-bear` | Two growls and a slowed beast growl. |
| `sfx/creature-rat` 04-06 (-16) | add to `audio.sfx.creature-rat` | Real squeaks (attack, pain, death). These can replace the BB-3 stand-ins. |
| `sfx/creature-crawler` 04-06 (-16) | add to `audio.sfx.creature-crawler` | Insect chitters. |
| `sfx/ui-click` 04-05, `sfx/ui-tab` 01-02 | add to `audio.sfx.ui-click`; **new** `audio.sfx.ui-tab` | |
| `sfx/ui-confirm` 01-02, `sfx/ui-cancel` 01 (-20) | **new** `audio.sfx.ui-confirm`, `audio.sfx.ui-cancel` | `ui-confirm_01` and `ui-cancel_01` are 2.3 s long: fine for "start game" and "quit", too long for ordinary buttons. |
| `sfx/ui-page` 01-03 (-20) | **new** `audio.sfx.ui-page` | Page turns for the Journal's tabs and the Library. |

**Still missing:** hens and a rooster, a horse's whinny and snort, pigs, goats, cows, an owl, a hawk, deer. **UMA character barks:** none were sourced. Spoken barks would have to match the Kokoro voice test, which is its own decision; non-verbal ones (effort grunts, a laugh, a cough) exist unused in rubberduck's two creature sets (`grunt`, `human`, `cough` files) and need an ear to sort the usable from the comic.

## 6. Spells by tradition

**Today:** one cast sound (`audio.sfx.spell-cast`) and eleven by damage type, two clips each. Nothing tells an arcane cast from a divine one.

| Staged file | For | Notes |
|---|---|---|
| `sfx/cast-arcane` 01-05 (-16) | **new** `audio.sfx.cast-arcane` | Bright magic shimmers and teleports. `_04` and `_05` are from a dual-licensed set, used under CC0. |
| `sfx/cast-divine` 01-05 (-16) | **new** `audio.sfx.cast-divine` | Soft healing chimes. `_04` and `_05` are from a dual-licensed set, used under CC0. |
| `sfx/cast-occult` 01-03 (-16) | **new** `audio.sfx.cast-occult` | Dark, breathy. |
| `sfx/cast-primal` 01-03 (-16) | **new** `audio.sfx.cast-primal` | Earth, and wind through leaves. |
| `sfx/spell-cold` 03-05 | add to `audio.sfx.spell-cold` | `_04` measures **-30**, far under target (a sharp crack with little body); raise it or drop it. |
| `sfx/spell-fire` 03-05, `sfx/spell-electricity` 03-06, `sfx/spell-vitality` 03-04, `sfx/spell-void` 03, `sfx/spell-force` 03, `sfx/spell-mental` 03 | add to the cue of the same name | |

The cast cue would be picked from the spell's tradition in its data, with `audio.sfx.spell-cast` as the fallback. **Still missing:** more for acid, poison and sonic; a counterspell fizzle; a sustained-spell loop.

## 7. Combat hits (Teen)

| Staged file | For | Notes |
|---|---|---|
| `sfx/weapon-hit` 05-07 (-16) | add to `audio.sfx.weapon-hit` | Blunt body thuds. |
| `sfx/weapon-parry` 01-04 (-19 to -17) | **new** `audio.sfx.weapon-parry` | Steel on steel, for a miss against an armed defender. |
| `sfx/weapon-miss` 04-09 (-20 to -16) | add to `audio.sfx.weapon-miss` | Short swishes. `_07` to `_09` are from a dual-licensed set, used under CC0. |
| `sfx/bow-shot_04` (-18, 0.33 s) | add to `audio.sfx.bow-shot` | **A real bow release.** It can replace the three BB-3 stand-ins if it sounds right. Dual-licensed set, used under CC0. |
| `sfx/weapon-critical` 04-05 (-16) | add to `audio.sfx.weapon-critical` | A heavy thud with a clash on top. |
| `sfx/shield-block` 04-06 (**-26 to -21**) | add to `audio.sfx.shield-block` | Short of target; raise the cue's volume if kept. |
| `sfx/unarmed-hit` 01-03 (-16) | **new** `audio.sfx.unarmed-hit` | Fists and kicks. |

**Still missing:** hits by weapon type (blunt, blade, arrow into wood or shield), armour taking a blow, more than one bow release. The two Asset Store packs in `docs/third-party-assets.md` are still the best free fix and need the owner's sign-in.

## Clips that missed their loudness target
The processor leaves a clip quiet when reaching the target would mean squashing its peaks. Besides those flagged above, these are 3 LU or more under: several door, sheath, gem and rock-break clicks (`door-open_04`, `_06`, `door-close_01`, `_02`, `_04`, `_05`, `weapon-draw_01`, `weapon-sheathe_01`-`_04`, `potion_01`, `pickup-gem_01`-`_03`, `coins_05`, `rock-break_02`-`_04`), `footstep-stone_10`, `rockfall_02`, `_03` and `spell-electricity_03`. Balance each with its cue's `volume`.

## Not taken, and why
- **Too large for a first pass** (CC0, OpenGameArt): MedicineStorm's "Medieval Sound Effects" weapon impacts and textures (332 MB in four archives; the best free answer to hits by weapon type), "Park Ambiences" (260 MB), "Droning sound effects" (318 MB), "Creepy incoherent chanting" (72 MB; would suit the Mark, but may have recognisable words).
- **Sonniss GDC bundles:** their licence is a royalty-free game-audio licence, not CC0. Not taken.
- **Freesound:** downloading needs an account, so it stays with the owner (next section).
- **Wikimedia Commons:** refused scripted searches without contact details. The owner can browse it by hand; check each file's licence.

## Owner: Freesound
Freesound (freesound.org) needs a sign-in to download, so these are for the owner. Search with the licence filter set to "Creative Commons 0", put each download in its own folder `C:\Users\antho\CRPG-audio-extra\freesound-<name>\` with a `SOURCE.txt` (title, author, page, licence, date), and tell Claude; the processing and staging are the same as above.

| Wanted | For |
|---|---|
| Hens clucking (a few birds, close) | `audio.place.chickens`, which is still on the silent list |
| A rooster crowing | the morning sound, the farms |
| A horse's whinny and a snort | horses in town and on the road |
| Pigs grunting | the farms, the market |
| Goats bleating | the farms |
| Cows lowing | the fields |
| An owl (a tawny owl's hoot is the classic one) | the night layer; `ambience/night-insects_01` has no real owl |
| A quiet tavern murmur (a dozen people, no music, no shouting) | `audio.ambience.tavern`; the staged crowd is lively |
| Bow releases (three or four, with the string's snap) | `audio.sfx.bow-shot`; one real release is staged, a set would be better |
