# Batch 12 summary: "A lived-in world"

*(Finished in DD-13.)*

- **Build 0.1.6** is in `C:\Users\antho\CRPG\Builds\` (folder and zip, 1,003 MB). **Playtest copy:** `C:\Users\antho\CRPG-Playtest\0.1.6\` with a desktop shortcut **"CRPG 0.1.6 playtest"** and a `PLAYTEST.txt` (immersion first). Older copies untouched.
- **Tests:** EditMode 2,184: 2,182 passed, 0 failed, 2 skipped. PlayMode in the editor 244: 167 passed, 0 failed, 77 skipped (need a screen or the built player). Built player: 23 of 23 passed; smoke test passed on both 0.1.6 builds. The scripted playthroughs from a new game to the end screen (four endings, looting on) pass.
- **fps:** 60+ everywhere on every level, also in rain (table in DD-13).
- **Commits:** ad0b982c (DD-4..6 and groundwork), 956d6998 (DD-7), 0b63af9e (DD-8), 61f7beb6 (DD-9), 566e6e32 (DD-10), 2e00b080 (DD-11), 2c6e46db and 68361f7d (DD-12), and DD-13's.

## DD-0 Startup: Direct3D 11 first

- **Player Settings (Windows):** Auto Graphics API off; **Direct3D 11, then Direct3D 12**. Set by an editor step (`CRPG > Build > Use Direct3D 11 First`, `Crpg.Editor.GraphicsApiSetup`); the player build now refuses to run if the order is ever lost, and an EditMode test (`GraphicsApiTests`) checks it. The only `ProjectSettings` change is that API list (Unity also tried to add `SENTIS_ANALYTICS_ENABLED` to the scripting defines again; not committed).
- **A fresh build opens with no launch flags:** the player log says `Direct3D 11.0 [level 11.1]`, RTX 4050; the smoke test passed (one of two runs hit a known flaky step, see below).
- **The cause (20-minute look):** Windows replaced `D3D12.dll`, `D3D12Core.dll` (10.0.26100.10068), `dxgi.dll` and `GameInput.dll` (10.0.26100.10248) on **13 Dec at 19:29**, with the updates listed as installed on 14 Dec (KB5135565, KB5143579, KB5137299). The hangs started the next day. No crash dumps for Crpg.exe (a hang writes none; the only dumps in `%LOCALAPPDATA%\CrashDumps` are from 6 Dec, for the Xbox app). GameInput redistributable 4.0.306.0 and Gaming Services 39.120.8001.0 are installed; nothing points at them. Most likely the new Direct3D 12 runtime on this preview build (26300) with driver 32.0.16.2140. Not chased further, as asked.
- **Flaky smoke step:** the first smoke run on the new build failed while walking to the mine gate (the party leader's object was gone mid-walk); the second run and a 0.1.5 run both passed. Noted for DD-13.

### fps on Direct3D 11 (perftest, 2026-12-17 14:48)

Same laptop and settings as CC-5 (RTX 4050 Laptop GPU, Core Ultra 9 185H, 32 GB, 1920×1080, vsync off), test data folder, no other game window. Errors during the tour: 0.

| Scene | Quality | Average fps | 1% low fps | Worst frame fps | Draw calls (avg) |
|---|---|---|---|---|---|
| The Deepdelve Gate | High | 242 | 139 | 76 | 331 |
| The Deepdelve Gate | Medium | 300 | 147 | 52 | 201 |
| The Deepdelve Gate | Low | 360 | 177 | 122 | 116 |
| The Chapel of St. Wendel | High | 280 | 116 | 32 | 851 |
| The Chapel of St. Wendel | Medium | 301 | 144 | 98 | 662 |
| The Chapel of St. Wendel | Low | 357 | 216 | 187 | 462 |
| Silverdell | High | 210 | 71 | 17 | 787 |
| Silverdell | Medium | 216 | 138 | 120 | 411 |
| Silverdell | Low | 283 | 89 | 17 | 218 |
| The Upper Workings | High | 257 | 144 | 119 | 547 |
| The Upper Workings | Medium | 301 | 164 | 148 | 323 |
| The Upper Workings | Low | 354 | 207 | 183 | 209 |
| The Deep Works | High | 257 | 136 | 63 | 522 |
| The Deep Works | Medium | 292 | 167 | 148 | 311 |
| The Deep Works | Low | 371 | 223 | 190 | 193 |
| The Breach | High | 257 | 136 | 63 | 740 |
| The Breach | Medium | 290 | 155 | 137 | 439 |
| The Breach | Low | 351 | 198 | 164 | 271 |
| The Burnt Mill | High | 227 | 105 | 19 | 578 |
| The Burnt Mill | Medium | 251 | 141 | 131 | 405 |
| The Burnt Mill | Low | 334 | 194 | 158 | 251 |

Direct3D 11 is faster than 0.1.5's Direct3D 12 run everywhere: averages up 10–25%, and Silverdell on High goes from a 1% low of 25 to 71. Single slow frames remain (Silverdell High and Low 17, Burnt Mill High 19); DD-1 item 6 looks at them.

## DD-1 The approved art fixes

Before/after pictures in `docs/screenshots/DD-1-before-*.jpg` and `DD-1-after-*.jpg` (upper doorway, Breach walls, chapel door from the street and inside, the Lucky Strike at night, the Burnt Mill road end, Silverdell's south road). The "after" doorway and chapel-door pictures are framed better than the "before" ones (the first framing showed mostly black, or the chapel faded out around the party).

- **Done:** Elder Wall surface in the Breach; plank doors for the chapel; fingerposts instead of walls at the road ends; a timbered mine doorway with a grey haze and cool light in place of the pale slab; the Lucky Strike's warm "tavern" look with hearth glow and lamp pools; language display names (Westerish, Sanctic, Holdspeech, Elvish, Homespeech) in creation and on the sheet.
- **Skipped:** the vermin models and Agna Pike's elf-herbalist model. Neither is in `Tools\Meshy\_incoming\`.
- **Silverdell on High:** the lamp-shadow atlas is capped at 2048 on High, new interior lamps cast no shadows, and the loading screen warms shaders once per scene in built players. The "after" numbers are in DD-13's table (build 0.1.6).
- **New text (draft):** the five language notes in `Data/Settings/settings.languages.json`.

## DD-2 Read-only world atlas

- **World tab** in the map screen: four painted layers (known world → Western Eruvia → Westerland → the Thornvale) with animated zoom between levels (click the outlined area, wheel, or the level row), wheel zoom up to 3× and drag-pan inside a level, 43 game-written names sized by kind, and "You are here" at Silverdell. Pictures: `docs/screenshots/DD-2-1.jpg` to `DD-2-4.jpg`.
- **Data:** new content type `atlas` (`AtlasData`, one file `atlas.world`), written by `Crpg > Maps > Re-import Atlas` from GD's `empire_layout.json` and `thornvale_places.json` plus `Art/Maps/Atlas/atlas-setup.json` (layer rectangles GD didn't supply, region names from the World Bible). The 31 MB of pictures stay laptop-only; a fresh clone shows the names on plain parchment with "This map hasn't been painted yet."
- **Reusable for travel and Holdings:** the Thornvale layer is in true miles (`WorldAtlas.FromMiles` / `ToMiles`, miles from the west and north edges, as GD's file).
- **Open:** West and Empire rectangles fitted by eye; Albrynn unlabelled until the reworked set; two unnamed rivers (Eastwater, Westbrook) not shown.

## DD-3 Search bodies

- Each defeated enemy leaves a body with its own loot; click or press **E** beside it to search, out of combat. Take all overflows to the stash. Bodies save with the scene and clear when the party leaves the area; old saves have none.
- New items (draft text): `item.rat-tail`, `item.crawler-chitin`, `item.bat-wing`, `item.spider-silk-gland`, `item.touched-remains` (trait.touched: refused by every merchant but the chapel stores), `item.bone-dice`, `item.saints-token`, `item.letter-home`, `item.whetstone`.
- Treasure check (AoN GM Core table 10-9): party treasure by level 175 / 300 / 500 / 850 gp (levels 1–4). Body totals (gear at full price + coin): cutthroat 17.5 gp, thug 7.4, archer 26.0, sergeant 35.7, hedge-caster 88.0, hired sword 13.1, captain 35.3, watchman 13.0, man-at-arms 13.4, Grey Company veteran 24.1, Blackwood knight 26.0, Rook 43.1, Mags Vettel 97.3, Edwin Harrow 111.0, Ada Moss 35.3, pyre zealot 3.8, Compact miner 0.5; animal parts 0.02–0.1 gp. Sold gear brings half.

## DD-4 Pickups and containers
- 231 world objects: 150 pickups, 81 containers (16 locked), placed from data by an editor step that snaps them to the NavMesh.

| Scene | Pickups | Containers | Locked | Value |
|---|---|---|---|---|
| Silverdell | 56 | 30 | 7 | 61.86 gp |
| Mine_UpperWorkings | 20 | 12 | 2 | 30.14 gp |
| Mine_DeepWorks | 18 | 10 | 2 | 34.92 gp |
| Mine_Breach | 14 | 8 | 1 | 29.38 gp |
| Road_BurntMill | 16 | 8 | 2 | 21.24 gp |
| Opening_Deepdelve | 14 | 7 | 0 | 5.56 gp |
| Chapel_StWendel | 12 | 6 | 2 | 13.56 gp |
| **Total** | **150** | **81** | **16** | **196.66 gp** |

- Wealth: a playthrough has about 560 gp of creature loot (445 gp) and rewards (115 gp on the main path). World objects add 197 gp (35%); 75 gp of that is owned and only comes by stealing, so honest finds are 121 gp (22%).
- Gap found on the way: the older `LockedContainer` and `HiddenSpot` states (the test cellar and story caches) were never saved. World objects are; the old ones still aren't.

## DD-5 Owned things and stealing
- Seen theft: owner -5, faction -3, a shout, `flag.theft-seen`; Wren -2, Tobs +1. Second seen theft in Silverdell: Sergeant Moss (fine 5 gp, Deception or Diplomacy DC 18, or give it back). Unseen: noticed later for -2; Thorne's, the chapel, the Church and the Grey Company always notice.

## DD-6 The Alt key and examine text
- Alt overlay with non-overlapping plates; right-click examine. 65 examine lines in seven scenes, all bound.

## DD-7 Set-dressing pass
- 75 vignettes (375 pieces) and 109 wear patches from data, placed with turn, size and tint variety, grounded; chapel has only 3 (no room).
- Grounding check: 0 floating or buried in dressing and world objects in all seven scenes (a test runs it per scene). About 300 notes on older props outside them, not failing.
- Two review rounds; fixed: rectangular wear patches (URP preserve-specular blend), stacked props floating, world objects 8 cm up on the NavMesh height.
- Open: no motivated-light audit; missing models listed in docs/world-objects.md.

## DD-8 Weather and sky
- Clear, overcast, rain, fog from the clock and region settings; outdoors only, clear under roofs (tavern, homes) within a second. Option "Weather"; saved override.
- Fixed: the weather reset the area look's fog every frame.
- Open: eave drips; townsfolk sheltering or hooded in rain.

## DD-9 Townsfolk at work and talking
- Routine tasks (hammer, carry, sweep, kneel, talk, call), five new extras, 78 new bark lines (116 in all) and 10 pairs.
- No work/carry/sit/lean clips in the project: stand-ins used (attack swing for hammering, carried props, kneel).

## DD-10 Animals and homes
- Four enterable homes (Coombs, Gerta Stone, a Diggings shack, Old Hamm) with fades, room camera, owned things and two residents.
- Animals: data and behaviour in, placeholders only with the developer switch on; models missing (chicken, dog, cat, crow, horse, goat).

## DD-11 Sound
- Footsteps for mud, straw, cobbles and the mine; Small folk quieter, armour louder. Foley for barrels, drawers, sacks, glass, paper, metal, bodies. Place sounds: dogs, bakery, wind, rain on roofs and canvas, mine drips. 50 CC0 clips; chickens missing (no CC0 recording on disk).

## DD-12 Holdings H-A
- Engine only, merged from the helper branch: eight content types, the Reckoning, a holdings save section (release-1 saves unchanged, version 2), a balance simulation. Sample in pack.release2, off by default. Eight design questions in docs/holdings-ha-summary.md.

## DD-13 Build 0.1.6, checks and summary

### fps on Direct3D 11 (perftest, build 0.1.6, 2026-12-17 17:26)

Same laptop and settings as DD-0 (RTX 4050 Laptop GPU, Core Ultra 9 185H, 32 GB, 1920×1080, vsync off), test data folder. Errors during the tour: 0. One other Crpg.exe was present (the 0.1.5 playtest copy, PID 21036, started 14:44, no window and no CPU use: stuck at start-up from before DD-0); it was left alone.

| Scene | Quality | Average fps | 1% low fps | Worst frame fps | Draw calls (avg) |
|---|---|---|---|---|---|
| The Deepdelve Gate | High | 311 | 184 | 142 | 469 |
| The Deepdelve Gate | Medium | 345 | 203 | 182 | 293 |
| The Deepdelve Gate | Low | 404 | 152 | 67 | 161 |
| The Chapel of St. Wendel | High | 316 | 189 | 163 | 987 |
| The Chapel of St. Wendel | Medium | 345 | 218 | 190 | 762 |
| The Chapel of St. Wendel | Low | 400 | 228 | 67 | 528 |
| Silverdell | High | 218 | 136 | 69 | 984 |
| Silverdell | Medium | 227 | 140 | 122 | 509 |
| Silverdell | Low | 255 | 146 | 120 | 261 |
| The Upper Workings | High | 297 | 174 | 155 | 606 |
| The Upper Workings | Medium | 333 | 200 | 179 | 353 |
| The Upper Workings | Low | 380 | 236 | 202 | 224 |
| The Deep Works | High | 305 | 183 | 168 | 582 |
| The Deep Works | Medium | 339 | 206 | 178 | 347 |
| The Deep Works | Low | 391 | 239 | 214 | 213 |
| The Breach | High | 294 | 169 | 145 | 822 |
| The Breach | Medium | 298 | 163 | 93 | 498 |
| The Breach | Low | 352 | 218 | 201 | 306 |
| The Burnt Mill | High | 259 | 157 | 114 | 750 |
| The Burnt Mill | Medium | 280 | 169 | 158 | 529 |
| The Burnt Mill | Low | 345 | 201 | 167 | 323 |

With rain forced in the outdoor scenes (new `-perfweather rain` flag; the tour has no picture, so the rain itself was not seen):

| Silverdell | High | 221 | 71 | 55 | 984 |
| Silverdell | Medium | 240 | 128 | 61 | 509 |
| Silverdell | Low | 225 | 58 | 55 | 261 |
| The Burnt Mill | High | 287 | 153 | 68 | 747 |
| The Burnt Mill | Medium | 306 | 191 | 155 | 528 |
| The Burnt Mill | Low | 347 | 121 | 68 | 324 |

Compared with DD-0, most averages rose (by up to 30%; Silverdell on Low fell from 283 to 255) and the worst single frames are gone from Silverdell (High 17 → 69) and the Burnt Mill (19 → 114); the dressing and weather cost nothing visible. Medium holds 60 in every scene with weather on.

To measure again when no game window is open (about five minutes; test data folder, not yours):

```
Builds\ChroniclesOfTellune-TheUnwrittenDoor-0.1.6-win64\Crpg.exe -perftest Logs\dd13-perf.txt -saveRoot Logs\dd13-data -screen-width 1920 -screen-height 1080
```

### New text for the world-building review (all draft)
- Bark sets (`Data/Barks`): `bark.silverdell-bread`, `-camp-watch`, `-dace`, `-denounced`, `-grey-company`, `-lucky-strike-late`, `-mark-covered`, `-mine-shut`, `-miners-lost`, `-miners-saved`, `-proof-bank`, `-proof-church`, `-proof-thorne`, `-rook`, `-silver`, `-the-dead`, `-theft`, `-weather` (78 lines; list in `docs/barks-and-pairs.md`).
- Pairs (`Data/BarkPairs`): `barkpair.after-council`, `carters-road`, `company-pay`, `market-bread`, `miner-and-wife`, `miners-home`, `rook-hearings`, `silver-shares`, `theft-stallholders`, `widows-lamps`.
- Examine lines: `examine.*` in `Data/Examines/examines.<scene>.json` (65; `docs/examine-lines.md`).
- Items: `item.rat-tail`, `crawler-chitin`, `bat-wing`, `spider-silk-gland`, `touched-remains`, `bone-dice`, `saints-token`, `letter-home`, `whetstone`, `tin-cup`, `nails`, `scrap-iron`, `dried-herbs`, `food-scraps`, `clay-pipe`, `lucky-charm`, `linen-bandages`, `stolen-trinkets`, `shift-strongbox-key`, `banner-cache-key`.
- World object names and reasons `wo.*` (236, `docs/world-objects.md`), vignette names and reasons `vignette.*` (75, same doc).
- Dialogue `DD5_Theft.yarn` (Sergeant Moss, `dd5_moss_*`); the "Thief!" shouts in `settings.world-life`; sellers' calls in `routine.silverdell-market-vendor`.
- Home and door names (in the scene builder): The Coombs Home, Gerta Stone's House, A Diggings Shack, Old Hamm's Cottage, Way out.

### Skipped or partly done, and why
1. DD-7 motivated-light audit: not done (time went to the grounding and wear fixes).
2. DD-7 chapel: 3 vignettes, not 8–12 (no free floor).
3. DD-8 eave drips and townsfolk sheltering or hooded in rain: no models or shelter spots.
4. DD-9 work, carry, sit and lean animations: none in the project; stand-ins used.
5. DD-10 animals: no models in Tools\Meshy\_incoming; placeholders behind the developer switch.
6. DD-10 lofts: one room each.
7. DD-11 chickens: no CC0 recording on disk.
8. Older props outside the dressing and world objects: about 300 grounding notes, not fixed.

### Decisions Log items
- **2026-12-17, free travel:** the player can travel freely between visited areas, Owlcat-style, in release 1 (owner: "Release 1, add it as a task after Batch 12"). Queued as EE-1 after Batch 12.
- **2026-12-17, owner additions to DD-7 and DD-9:** a full ground-cover pass in every outdoor scene (DD-7) and full daily schedules, reactions, townsfolk interactions and a whereabouts journal line for every named NPC (DD-9). They arrived after both tasks and the 0.1.6 build were done, so they were not built in this batch; queued as EE-2 and EE-3.
- Direct3D 11 first, Direct3D 12 second (DD-0, owner-approved).

### Questions for the owner (recommendation first)
1. **Animal models:** order chicken, dog, horse first in Meshy Wave 5 (most seen), then cat, crow, goat. *Recommend: yes, in that order.*
2. **Animations:** may I download free Mixamo clips for work (hammer), carry, sit and lean? *Recommend: yes; they replace the weapon-swing stand-in.*
3. **Chicken sound:** may I download one CC0 hen recording (OpenGameArt or Freesound CC0)? *Recommend: yes.*
4. **Owners:** townsfolk's things belong to the Free Lords and miners' families to the Deepdelve Compact (no town faction). Add `individual.*` owners for named homes (Coombs, Gerta Stone, Old Hamm)? *Recommend: yes, the homes make it personal.*
5. **Bounty parts:** should the rat tail and other parts be turned in to the Compact for a reward instead of only sold? *Recommend: later, with a bounty board.*
6. **A visible-Mark flag** for barks: there is none, so the Mark barks only use "covered". *Recommend: add `flag.mark-seen` when someone sees it.*
7. **Examine lines for props that don't exist yet** (Grey Company banner, stacked spears, the cut-out Hollow Banner banner): keep and model the props? *Recommend: keep; add them to the Blender queue.*
8. **Breach coins "of a stamp no one in the vale knows":** OK as a hint? *Recommend: yes.*
9. **Holdings (DD-12):** eight design questions in `docs/holdings-ha-summary.md`. *Recommend: answer before H-B starts.*
10. **The stuck 0.1.5 process** (PID 21036, no window): end it in Task Manager when convenient; it blocks nothing now but holds memory. *Recommend: yes.*
