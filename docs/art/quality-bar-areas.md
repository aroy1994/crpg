# Quality bar: the other story areas (QB-13)

Scoring sheet for QB-13's spread pass: every story area outside the slice, scored with the same rubric as the slice (`quality-bar.md`: 1–5 per category, 4 = Owlcat level; an AI tell caps its category at 2). The spots are in `Assets/_Project/Data/Dev/camera-spots-areas.json`; their ids are permanent.

**Shoot them:** close the editor, then run Unity in batch mode with `-executeMethod Crpg.Editor.QualityBar.CaptureFromCommandLine -qbTask 13 -qbPhase after -qbSet areas` (or the menu *CRPG > Quality Bar > Capture the other story areas*). PNGs go to `C:\Users\antho\CRPG-shots\qb\qb-13-area-<area>-<place>-<noon|dusk>-after.png`; the contact sheets to `docs/screenshots/qb/qb-13-areas-<noon|dusk>-after-sheet.jpg` and `...-sheet-2.jpg` (two pages of about 26). Without `-qbSet` the capture shoots the slice's 24 as before. In play, F7 / Shift+F7 steps through these spots too (developer switch only).

**How to fill it in:** score each spot from the full-size noon and dusk shots (one score covering both unless a note says otherwise), the same way as `quality-bar-results.md`. Columns: **G** ground and terrain, **C** composition and focal point, **P** props and wear, **L** lighting, **A** atmosphere, **W** water, **Ch** characters and animation; put "–" where a category doesn't apply (no water, nobody in view). UI and sound are scored on the run. An area passes like the slice: an average of 4 with no 2s.

## The Dellwood (Silverdell)

| # | Spot | Focus, zoom | What it should show | G | C | P | L | A | W | Ch | Worst thing |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | area.dellwood.holloway | (-95, -0.5), 18 | Leaving town over the Dell footbridge: the sunken lane between banks under the first oaks and beeches, the wood closing in, the party on the path. |  |  |  |  |  |  |  |  |
| 2 | area.dellwood.hoar-stone | (-100.5, 19.5), 12 | The old leaning standing stone in its clearing, the apples, candle dish and bowl left at its foot, the side path up from the holloway. |  |  |  |  |  |  |  |  |
| 3 | area.dellwood.clearspring | (-97, 35), 16 | The little clean brook out of the wood: stepping stones and the washing stone, mint on the bank, the water running clear into the Silverrun (against the grey below the mine). |  |  |  |  |  |  |  |  |
| 4 | area.dellwood.charcoal-hearth | (-96, -30), 15 | The burnt clearing in the wood: the turf-covered stack, cut wood and split logs, the felling axe, the cut stumps and the hollow under the fallen beech nearby. |  |  |  |  |  |  |  |  |
| 5 | area.dellwood.holloway-south | (-99, -50), 20 | The long walk to Reed's Hollow: the sunken path under old oak, beech and holly, the sandy bank and the old elder, the woodland floor of ferns, logs and leaf litter. |  |  |  |  |  |  |  |  |

## Reed's Hollow (Silverdell)

| # | Spot | Focus, zoom | What it should show | G | C | P | L | A | W | Ch | Worst thing |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 6 | area.reeds-hollow.approach | (-100.5, -71), 20 | Arriving at the south-western edge of the wood: the holloway's end, the dark holly screen round the hollow and its one gap, the hut's roof showing over it. |  |  |  |  |  |  |  |  |
| 7 | area.reeds-hollow.hut | (-103, -83), 13 | The hedge-witch's hiding place: the lean-to hut, the stone basin of the spring, the herb sacks, Elsa Reed, the holly ring all round. |  |  |  |  |  |  |  |  |

## The rest of the Dell valley (Silverdell)

| # | Spot | Focus, zoom | What it should show | G | C | P | L | A | W | Ch | Worst thing |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 8 | area.dell.graveyard | (-20.5, 43.5), 16 | Behind the chapel: the dry-stone walls, the old leaning stones and the yew, the new row of six fresh mounds with painted markers, Brannoc Stone's cairn in the corner. |  |  |  |  |  |  |  |  |
| 9 | area.dell.lychgate | (-13.5, 39.5), 10 | The way in from the chapel path: the lychgate in the east wall, St. Corvin's niche and its lamp (the focal light at dusk), the path worn through the gate. |  |  |  |  |  |  |  |  |
| 10 | area.dell.manor | (-46, 17), 20 | The lady's house at Old Dell's north-west: the manor front, its yard walls, the guards' whetstone, dice and lantern in the yard where the night before happens. |  |  |  |  |  |  |  |  |
| 11 | area.dell.counting-house | (6, 21), 15 | The money-changer's: the counting-house front up its path, Master Penn at his door, the strongbox and the house rules, the back room's window. |  |  |  |  |  |  |  |  |
| 12 | area.dell.strips | (-44, -50), 26 | The open fields south-west of town: strips of stubble and fresh ploughing with grass baulks, the haystacks along the headland, the tagged stake at the field edge, the wood beyond. |  |  |  |  |  |  |  |  |
| 13 | area.dell.orchard | (-52, -74), 20 | Old apple and pear trees on the slope, windfalls in the grass, the cider press under its lean-to with tub and basket, the hay barn at the edge. |  |  |  |  |  |  |  |  |
| 14 | area.dell.farms | (-27, -76), 22 | Old Dell's farms: the Thatchers' longhouse, Faith Thatcher at work, the fenced pound for strayed beasts, the farm track and hedges. |  |  |  |  |  |  |  |  |
| 15 | area.dell.road-south | (5, -58), 24 | The road out of the valley: hawthorn hedges, the milestone with its hacked-off stag, the overturned cart, St. Gerard's wayside shrine, Brindle's farmstead off to the east. |  |  |  |  |  |  |  |  |
| 16 | area.dell.lamp-room | (54, 33), 13 | The small stone lamp room above the gate where the lamps of the dead still hang: a quiet memorial; the miners' path steps past it. |  |  |  |  |  |  |  |  |
| 17 | area.dell.mine-hill | (80, 22), 28 | The scarred hill north-east of town: long grey spoil ridges with waste rock spilling off them, thin turf over rock, the boarded and fallen-in adits of the old lead workings. |  |  |  |  |  |  |  |  |

## The Grey Company camp (Silverdell)

| # | Spot | Focus, zoom | What it should show | G | C | P | L | A | W | Ch | Worst thing |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 18 | area.camp.fire | (28, -30), 13 | The camp's heart and its rest point: the fire ring with flames and smoke, the pot on its tripod, bedrolls and packs, the four tents round it, the party come to rest. |  |  |  |  |  |  |  |  |
| 19 | area.camp.captain | (30, -23), 15 | The company's business end: Captain Hale by the banner, the company wagon, the pay chest and supply crate, the company's articles, Sergeant Gorse nearby. |  |  |  |  |  |  |  |  |
| 20 | area.camp.wide | (29, -29), 28 | The whole camp as the player first sees it from the road: tents round the fire on trodden ground, the wagon and lean-to, the outskirts' trees and the town's back fences. |  |  |  |  |  |  |  |  |

## Interiors (Silverdell, the rooms east of the town)

| # | Spot | Focus, zoom | What it should show | G | C | P | L | A | W | Ch | Worst thing |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 21 | area.interior.smithy | (202, 14), 9 | Brick and stone round the forge's orange light: anvil on its stump, quench trough, bellows, grindstone, the vise bench, bar stock, coal heap and tool rack. |  |  |  |  |  |  |  |  |
| 22 | area.interior.hesketh | (202, 30), 9 | A general shop: shelves of goods, the counter table with scales and coin box, rope, packs and lantern for sale, a brazier's warmth. |  |  |  |  |  |  |  |  |
| 23 | area.interior.pratt | (218, 14), 9 | A wattle store room on an earth floor: crates, a sledge, picks and shovels, spikes and rope, the blasting powder jar, the coin box, a brazier. |  |  |  |  |  |  |  |  |
| 24 | area.interior.pike | (218, 30), 9 | The herbalist's workroom: drying rack and hanging herbs, mortar and pestle, jars, roots on a cloth, the small cauldron by the brazier. |  |  |  |  |  |  |  |  |
| 25 | area.interior.assay | (234, 14), 9 | The assayer's office: writing desk, scales and crucible tongs, the alembic, ingots and the iron strongbox, books and a slate, stone walls. |  |  |  |  |  |  |  |  |
| 26 | area.interior.bakery | (234, 30), 9 | The bake hearth's glow on stone: loaves on the table, flour sacks, firewood, pans and bowls, a working kitchen. |  |  |  |  |  |  |  |  |
| 27 | area.interior.compact-hall | (250, 14), 9 | The miners' guildhall: the trestle table and benches, the master's chair, the banner, tankards, slate and books, the brick hearth. |  |  |  |  |  |  |  |  |
| 28 | area.interior.guardhouse | (250, 30), 9 | The watch's room: table and stools, tankards, bedrolls by the hearth, chains and the padlock, the notice sheet, the tool rack. |  |  |  |  |  |  |  |  |
| 29 | area.interior.vestry | (170, 46), 9 | Father Tobin's vestry, lit by candles only: the writing desk and clasped book, candle stand and candelabrum, the scroll case and chest. |  |  |  |  |  |  |  |  |
| 30 | area.interior.chapel-stores | (186, 46), 9 | The chapel's store room for the town's needy: shelves, crate, sacks and barrel, lamp and candle dish, a bedroll for whoever sleeps here. |  |  |  |  |  |  |  |  |
| 31 | area.interior.manor-hall | (202, 46), 9 | The lady's hall: the long table and bench, two banners, the iron candelabrum, the hearth, the Thorne seal on a letter. |  |  |  |  |  |  |  |  |
| 32 | area.interior.manor-study | (218, 46), 9 | Lady Thorne's study: the writing desk with ink and seal, books and the scroll case, the shelf, a brass candlestick by the hearth. |  |  |  |  |  |  |  |  |
| 33 | area.interior.manor-kitchen | (234, 46), 9 | The manor's kitchen: the pot on its tripod at the hearth, the copper kettle, bread, cabbage, carrots and sausages, bucket and shelf. |  |  |  |  |  |  |  |  |
| 34 | area.interior.lucky-upstairs | (250, 46), 9 | The tavern's rooms to rent: three bedrolls on the boards, a chest, the washing basin and jug, someone's pack and satchel, a candle and a brazier. |  |  |  |  |  |  |  |  |
| 35 | area.interior.larch-home | (266, 14), 9 | A poor washerwoman's home of wattle on an earth floor: the laundry line, basket and bucket, two bedrolls by the hearth, a jug and bowl. |  |  |  |  |  |  |  |  |
| 36 | area.interior.thatcher-home | (266, 30), 9 | A farming family's room: table and bench, three bedrolls, the hoe and pitchfork, a cheese wheel, the seed sack, the hearth. |  |  |  |  |  |  |  |  |
| 37 | area.interior.coombs-home | (170, 30), 9 | A miner's family home: three beds, the table laid with bread and bowl, his pick and lamp by the door, the family cupboard, Pip's copybook and cup, the hearth's warm light. |  |  |  |  |  |  |  |  |
| 38 | area.interior.gerta-stone-home | (186, 30), 9 | A widow's house kept neat: one bed, a candle by his letters, herbs drying, the prayer book, the keepsake box and the mourning candle. |  |  |  |  |  |  |  |  |
| 39 | area.interior.diggings-shack | (170, 14), 9 | A boomtown shack: two men sleeping on sacks, a crate for a table, pick, shovel and bucket, the hidden strongbox, a brazier's light on wattle. |  |  |  |  |  |  |  |  |
| 40 | area.interior.old-hamm-cottage | (186, 14), 9 | Old Hamm's cottage: his stool by the fire, books and tankard on the table, the firewood, a bed in the corner, the mine's lamp roll. |  |  |  |  |  |  |  |  |

## The Burnt Mill (Road_BurntMill)

| # | Spot | Focus, zoom | What it should show | G | C | P | L | A | W | Ch | Worst thing |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 41 | area.burnt-mill.road | (0, -7), 22 | The road south as the party arrives: wheel ruts in the dirt, the milestone and the broken fence, the taken cart, the black shell of the mill ahead. |  |  |  |  |  |  |  |  |
| 42 | area.burnt-mill.camp | (4, -1), 13 | The deserters' camp: the fire and its light, the tent, bedrolls and the pot, the toll crate and travel chest, Sergeant Bea Holloway by the fire. |  |  |  |  |  |  |  |  |
| 43 | area.burnt-mill.mill | (9, 5), 15 | The focal ruin: the stone footing and charred wall stumps open to the sky, the fallen beam and rubble, the wheel, embers still glowing, soot on the ground. |  |  |  |  |  |  |  |  |

## The Deep Works (Mine_DeepWorks)

| # | Spot | Focus, zoom | What it should show | G | C | P | L | A | W | Ch | Worst thing |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 44 | area.deep-works.landing | (6, 0), 14 | Coming down the shaft from the Upper Workings: the ladder in the shaft's timbers, the pump crew's toolbox, the pump man's lantern pool, the landing crate. |  |  |  |  |  |  |  |  |
| 45 | area.deep-works.flooded-gallery | (40, 0), 20 | Knee-deep water through the middle of the level: the sump and its grey slime, the silt banks, the dropped gear, the dark beyond the lamps. |  |  |  |  |  |  |  |  |
| 46 | area.deep-works.hideout | (73, 0), 16 | The Hollow Banner's den: bedrolls and kit bags, the food stores, the broken tablet, the sergeant's strongbox, candle stubs and lamp oil (Vettel's crew while the parley waits). |  |  |  |  |  |  |  |  |
| 47 | area.deep-works.evidence-room | (75, 15), 12 | What the party came for: the evidence table and the strongbox, the paymaster's coin box, ink and paper, the candle stub's light. |  |  |  |  |  |  |  |  |

## The Breach (Mine_Breach)

| # | Spot | Focus, zoom | What it should show | G | C | P | L | A | W | Ch | Worst thing |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 48 | area.breach.edge | (9, 0), 14 | The crack in from the Deep Works: rough mine rock meeting the smooth green-black Elder stone, the cold ward-light beyond, the blast-thrown crate and the miner's lamp. |  |  |  |  |  |  |  |  |
| 49 | area.breach.halls | (26, 0), 22 | The Elder halls: smooth pillars with spiral ward channels, the floor ring, the cracked ward stone where Vance waits, frost-rimed cups, alcoves and script bands. |  |  |  |  |  |  |  |  |
| 50 | area.breach.ward-passage | (48, 0), 16 | The narrow way between ring arches: cracked ward stones, the Vigil's wardens waiting, the ward-light at its coldest. |  |  |  |  |  |  |  |  |
| 51 | area.breach.final-chamber | (68, 0), 22 | The end of the first release: the broken ward stone on its dais, the horror feeding, the round door cracked open where the Prisoner went out, violet where it passed. |  |  |  |  |  |  |  |  |

## The end screen

Not shot by the capture. The end screen ("The story continues…", `EndPanel` raised by `StoryEnding.Show` from Yarn's `end_screen`) is a UI Toolkit overlay: it is never in the game camera's picture, which is all the capture renders (UI hidden by design). Score it from a play-mode screenshot instead: in the editor with the developer switch on, finish the Breach (or call `StoryEnding.Show(GameSession.Party)` from a debug hook), let the panel open at 1920×1080 and save the Game view (Shift+F12 in the Game view, or `ScreenCapture.CaptureScreenshot`), once with each ending card. Score **UI** (and composition) only.

| Shot | C | UI | Worst thing |
|---|---|---|---|
| end screen (summary list) |  |  |  |
| end screen (last card) |  |  |  |

## Summary

| Area | Spots | Average | 2s or lower | Passes? |
|---|---|---|---|---|
| The Dellwood | 5 | 3.2 | 0 | No (needs 4) |
| Reed's Hollow | 2 | 2.8 | 0 | No |
| The rest of the Dell valley | 10 | 2.8 | 2 (strips, mine hill) | No |
| The Grey Company camp | 3 | 3.3 | 0 | No |
| Interiors | 20 | 2.2 | 16 | No |
| The Burnt Mill | 3 | 2.5 | 1 (the mill) | No |
| The Deep Works | 4 | 2.5 | 1 (flooded gallery) | No |
| The Breach | 4 | 3.0 | 0 | No |

First pass, 20 Dec (QB-13, batch session, from the noon and dusk sheets `docs/screenshots/qb/qb-13-areas-*-after-sheet*.jpg`; whole-area impressions, not yet per spot). None of the other areas reaches the slice's bar yet. Worst first:

1. **Interiors (2.2):** all 20 rooms are the same box: one wall kit, one window, one bench and table set, bare floors and a lot of empty space. They read as one room copied. Needs per-room dressing (the trade's tools, beds, shelves, clutter, rugs), varied wall and floor materials, and each room's own light. Biggest job left; Batch 17.
2. **The Burnt Mill (2.5):** the mill stands on a flat, pale, untextured slab with straight edges; the camp and the road are fine. Needs the ruin's floor painted as burnt boards and ash, with rubble breaking the slab's edge.
3. **The Deep Works (2.5):** the flooded gallery is almost black: the water and the walls disappear. Needs lamps or a cold glow off the water. The landing, hideout and evidence room are moody and readable (3).
4. **The rest of the Dell (2.8):** the field strips and the mine hill's spoil heaps are flat colour with no detail (2); the lamp room is clipped by the hill's rock; the graveyard, manor, counting house, orchard and road south read well (3).
5. **Reed's Hollow (2.8), the Breach (3.0), the Dellwood (3.2), the camp (3.3):** close to the slice's look; they need the slice's detail pass (wear, decals, small props) to reach 4.

Not done in Batch 16 (reason: QB-13 was time-boxed to one combined run before the 0.1.11 build): bringing these areas to 4. Listed for Batch 17 in this order. The end screen still needs a hand capture (see above).

**Three cheap fixes in the last run (20 Dec):**
- **The Burnt Mill:** the pale slab was the mill's own footing in flat greybox grey; it is now sooty stone and ash, the two rubble scatters that were buried inside it sit on top, and rubble breaks the edges the camera sees. Reads well now (about 3).
- **The Dell lamp room:** a hill boulder stood inside the building; it now sits on flat ground to the west and the camera spot is centred on the house. Left: two buckets rest on the lamp room's roof (something grounds them on the roof); not traced in time.
- **The Deep Works flooded gallery:** four mine lanterns and a reflection probe are in, but the shot is still almost black. The flood water is a large, flat, dark plane over the whole gallery floor and swallows the lamp light; it needs a real water surface (the QB-2 river material or a shallow, lit one) rather than more lamps. Not done: Batch 17.
