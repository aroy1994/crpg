# Examine lines (DD-6)

Short examine lines for key objects in the seven story scenes. Right-clicking an object shows its line in the hint box.
The data is in `Assets/_Project/Data/Examines/examines.<scene>.json`; each line has a permanent `examine.*` ID so the
world-building chat can review them one by one. These are **drafts** written from `docs/world/` and
`docs/story/quest-outline.md`. "Object" is the scene object the line is bound to (by exact name, from the scene dumps in
`Logs/anchors-<Scene>.txt`).

Writing rules kept: one to three sentences, present tense, Teen; the Prisoner is never named; in the mine and the Breach,
only what an ordinary person would see and say (no "Vigil", "ward stone" or "Unwritten King" in player text; the Breach
uses "ring-stone").

## Deepdelve mine (the opening) (`Opening_Deepdelve`, 7 lines)

| ID | Object (target) | Text |
|---|---|---|
| `examine.opening-headframe` | The Headframe (`Headframe`) | A tall timber headframe over the old shaft, its wheel creaking as buckets come up out of the dark. The wood is still pale; none of this is more than three years old. |
| `examine.opening-mine-mouth` | The Mine Mouth (`Mine Mouth`) | The Deepdelve opens into the hillside, propped with fresh timber and breathing out cold air that smells of wet rock and lamp oil. |
| `examine.opening-powder` | Compact Powder (`Powder`) | Blasting powder in squat kegs, each stamped with the Compact's crossed picks. Kept well back from the fire, the way the rules say. |
| `examine.opening-tool-rack` | The Tool Rack (`Tool Rack`) | Picks, shovels and sledges hang in a row, worn bright where hands hold them. Every gap in the rack is a miner below. |
| `examine.opening-mine-gate` | The Mine Gate (`Mine Kit: Mine Gate`) | A heavy timber frame across the way in, hung with a lantern. Every miner touches the post on the way down, for luck. |
| `examine.opening-carvings` | The Carvings (`Carvings`) | The wall at the end of the gallery isn't rock. It is black and smooth as a church window, cut with rings no pick could make, and the lamps burn low beside it. |
| `examine.opening-gate-collapse` | The Fall in the Adit (`Adit Collapse`; PT-2 moved the fall inside, the ID stays) | Rock and broken props fill the way you came in. Whatever brought it down was no gas pocket. |

## Silverdell (`Silverdell`, 22 lines)

| ID | Object (target) | Text |
|---|---|---|
| `examine.silverdell-well` | The Town Well (`Well`) | The Dell's old well, its stones worn smooth by a hundred years of buckets. The water still runs clear here, even if the Silverrun doesn't. |
| `examine.silverdell-green-banner` | The Lady's Banner (`Green Banner`) | Thorne green, flying over the village green. It has faded in the sun and been mended more than once, like the house it stands for. |
| `examine.silverdell-thorne-manor` | Thorne Manor (`Thorne Manor`) | A modest stone house with a wall around it, more farm than fortress. Three white thorns, points up, are carved over the gate: the Thornes' sign, and their whole motto in one word, Rooted. |
| `examine.silverdell-chapel` | The Chapel of St. Wendel (`Chapel of St. Wendel`) | The miners' chapel, older than the town around it. Over the door a big carving of St. Wendel's pick crossed with a stalk of wheat has gone green with moss. |
| `examine.silverdell-chapel-candles` | Candles for the Dead (`Chapel Candles`) | Stubs of candle crowd the chapel step, some burned down to puddles of wax. People light them for the men still under the hill. |
| `examine.silverdell-list-of-the-dead` | The List of the Dead (`Readable List of the Dead`) | A sheet nailed to the chapel door, the ink run a little in the damp. People stop in front of it, read it again, and walk on without speaking. |
| `examine.silverdell-mill-wheel` | The Mill Wheel (`Mill Wheel`) | The old mill wheel turns slow and patient in its race. The water that drives it runs grey with mine silt these days. |
| `examine.silverdell-lucky-strike` | The Lucky Strike (`Lucky Strike`) | The Diggings' tavern, built in a hurry and patched ever since. Its sign shows a pick striking a star, and its door is never shut for long. |
| `examine.silverdell-assay-house` | The Assay House (`Assay House`) | Where the month's silver is weighed and split. The shutters are barred; with the mine shut there is nothing to weigh but worry. |
| `examine.silverdell-counting-house` | The Fennimore Counting-House (`Fennimore Counting-House`) | The only building in the Diggings with glass in every window. Gold scales on purple hang over the door, and under them the words every debtor knows: all debts come due. |
| `examine.silverdell-guildhall` | The Compact Guildhall (`Compact Guildhall`) | The Deepdelve Compact's hall, its door marked with two crossed picks under a mountain. Black cloth hangs from the shutters for the dead. |
| `examine.silverdell-ashen-proclamation` | The Ashen Proclamation (`Readable Ashen Proclamation`) | A red-bordered notice under the flaming-sword seal, nailed up where the whole market must pass it. Someone has tried to tear a corner off and thought better of it. |
| `examine.silverdell-mine-mouth` | The Mine Gate (`Mine Mouth`) | The Deepdelve's mouth, dark under its timber frame. Since the blast nobody goes in without the guild's word, and some won't walk past it after dusk. |
| `examine.silverdell-headframe` | The Headframe (`Headframe`) | The pit-head wheel stands still. Rope hangs slack from it, and no buckets have come up since the morning of the blast. |
| `examine.silverdell-powder-kegs` | Powder by the Gate (`Powder Kegs`) | Compact powder, every keg stamped with the crossed picks and counted twice a day now. Nobody lingers near them. |
| `examine.silverdell-mine-gate-board` | The Compact's Board (`Mine Gate Board`) | The guild's board by the gate, its notices torn down in the angry first days. A few nails still hold scraps of paper too wet to read. |
| `examine.silverdell-burned-cart` | A Burned Cart (`Broken Cart`) | A carter's wagon pushed off the road, one wheel smashed and the bed scorched black. Whoever stopped it took everything worth carrying. |
| `examine.silverdell-company-banner` | The Grey Company's Flag (`Company Banner`) | A plain grey flag with a single white stripe. The colours of whatever army it once served have been cut away. |
| `examine.silverdell-company-spears` | Stacked Spears (`Company Tent 1`) | Spears stand stacked by the tent door, heads together, the way old soldiers do it without thinking. Every one of them is clean and sharp. |
| `examine.silverdell-pawnshop` | Tarrow's Pawnshop (`Pawnshop`) | A lean-to full of other people's things: pots, boots, a fiddle with no strings, a miner's lamp. Jem Tarrow buys almost anything and asks fewer questions than he should. |
| `examine.silverdell-tithe-barn` | The Tithe Barn (`Tithe Barn`) | A long old barn of stone and thatch, older than the mine and older than the Thornes' charter. The farmers of Old Dell say it is theirs. So does the Church. |
| `examine.silverdell-elsas-hut` | A Hut at the Woods' Edge (`Elsa's Hut`) | A low lean-to of branches and turf, half hidden under the trees. A twig knotted into a loop hangs by the door. |

## Chapel of St. Wendel (`Chapel_StWendel`, 8 lines)

| ID | Object (target) | Text |
|---|---|---|
| `examine.chapel-altar` | The Chapel Altar (`chapel_altar`) | A plain stone altar under a white cloth, the Sevenfold Ray worked in gold thread along its edge. Candle wax has spilled down its front and nobody has had time to scrape it off. |
| `examine.chapel-wendels-pick` | St. Wendel's Pick (`St. Wendel's Pick`) | An old miner's pick hung on the wall, its handle black with age. The miners say it went down with the saint and came back up with him. |
| `examine.chapel-sun-emblem` | The Sevenfold Ray (`sun_emblem (north wall)`) | A gold ring with seven short rays, set high on the wall where the morning light finds it first. |
| `examine.chapel-font` | The Font (`chapel_font`) | A stone basin of holy water by the door. Most of the babies of Old Dell were named over it, and most of its dead were blessed beside it. |
| `examine.chapel-offering-table` | The Offering Table (`chapel_offering_table`) | A table for gifts to the chapel. Today it holds bread, a few coins, and a child's wooden pick carved for a father who did not come home. |
| `examine.chapel-sickbed` | A Sickbed (`bedroll (west 1)`) | A straw pallet with a folded blanket, still warm. The chapel has more wounded than beds since the blast. |
| `examine.chapel-tobins-desk` | Father Tobin's Desk (`writing_desk (Father Tobin's (book rest))`) | A small desk crowded with letters, a burned-down candle and a list of names with some of them crossed through. The ink is still wet on the last line. |
| `examine.chapel-tobins-chest` | Father Tobin's Chest (`chest_wood (Father Tobin's)`) | A plain wooden chest with a good lock. Bandages and clean linen are folded on its lid, ready to hand. |

## The Burnt Mill (Ravensmoor road) (`Road_BurntMill`, 6 lines)

| ID | Object (target) | Text |
|---|---|---|
| `examine.burnt-mill-mill-shell` | The Burnt Mill (`BM Burnt Mill Shell`) | Once Dannet's Mill, burned in the war and never rebuilt. The walls still stand; the roof is a memory of black beams against the sky. |
| `examine.burnt-mill-mill-wheel` | The Burnt Wheel (`Burnt Mill Wheel`) | The mill wheel hangs crooked over the Millbeck, its paddles charred to stubs. The stream runs under it as if it never noticed. |
| `examine.burnt-mill-taken-cart` | A Taken Cart (`Taken Cart`) | A carter's cart, unhitched and emptied, its owner's mark scraped off the side. The road's toll, paid in full. |
| `examine.burnt-mill-bandit-tent` | The Banners' Tent (`Bandit Tent`) | A patched army tent, pitched the regulation way by people who no longer follow regulations. Its flap is tied back with a strip of old war banner, the middle cut clean out. |
| `examine.burnt-mill-milestone` | The Milestone (`road-milestone`) | An old road marker carved with the imperial stag, worn nearly smooth. Someone has chipped the crown off its head. |
| `examine.burnt-mill-wayside-shrine` | A Wayside Shrine (`BM sun_shrine_small`) | A little roadside shrine to the Most High, the gilt long gone from its ray. Someone still leaves a candle in it now and then, bandits or not. |

## The Upper Workings (`Mine_UpperWorkings`, 7 lines)

| ID | Object (target) | Text |
|---|---|---|
| `examine.mine-upper-rockfall` | The Rockfall (`Rockfall`) | Half the roof has come down here, timber and stone together. Somewhere under it a prop is still groaning. |
| `examine.mine-upper-collapse-west` | The Fallen Tunnel (`Collapse West`) | The tunnel ends in a wall of broken rock where there was a way through yesterday. Dust still hangs in the lamplight. |
| `examine.mine-upper-tool-rack` | The Miners' Tools (`Tool Rack`) | Picks and shovels still hang where the shift left them. Nobody came back for them. |
| `examine.mine-upper-shaft-winch` | The Shaft Winch (`Mine Kit: Shaft Winch`) | A hand winch over the old shaft, its rope frayed and its handle worn by a thousand turns. It still works, mostly. |
| `examine.mine-upper-wrecked-cart` | A Wrecked Ore Cart (`Mine Kit: Wrecked Cart`) | An ore cart thrown off its rails and folded against the wall like paper. The blast came down this tunnel hard. |
| `examine.mine-upper-powder-kegs` | Unmarked Powder (`Powder Kegs`) | Powder kegs with no Compact stamp on them, bound with army hoops. This is soldiers' powder, not miners'. |
| `examine.mine-upper-fuse` | Fresh Fuse Cord (`Fuse`) | A coil of new fuse cord, clean and dry, nothing like the tarred stuff the Compact uses. Somebody meant to bring down more of this mine. |

## The Deep Works (`Mine_DeepWorks`, 7 lines)

| ID | Object (target) | Text |
|---|---|---|
| `examine.mine-deep-crack-rubble` | The Crack in the Floor (`Crack Rubble`) | Rubble spills down into a crack in the gallery floor. Cold air breathes up out of it, steady as something asleep. |
| `examine.mine-deep-hideout-crates` | The Banners' Crates (`Hideout Crates`) | Crates dragged together into a wall. Over them hangs an old war banner with its middle cut clean out, the Hollow Banners' only colours. |
| `examine.mine-deep-stores` | Dwindling Stores (`Stores`) | A few sacks of meal and a cask nearly dry. Whoever lives down here has been counting every mouthful. |
| `examine.mine-deep-hideout-bedroll` | A Soldier's Bedroll (`Hideout Bedroll 1`) | Rolled tight and square, the way the army teaches. Its owner kept that habit, even here. |
| `examine.mine-deep-evidence-table` | The Sergeant's Table (`Evidence Table`) | A plank table set with care: papers weighted with a stone, a candle burned low. Whoever kept these meant to keep them. |
| `examine.mine-deep-silver-chest` | The Silver Chest (`Silver Chest`) | A small iron-bound chest of new-struck coin, a raven on every piece. More silver than a crew of turned-off soldiers ever earned honestly. |
| `examine.mine-deep-wrecked-cart` | A Wrecked Ore Cart (`Mine Kit: Wrecked Cart`) | An ore cart on its side in the silt, half full of good silver ore that no one will ever haul up now. |

## The Breach (`Mine_Breach`, 8 lines)

| ID | Object (target) | Text |
|---|---|---|
| `examine.mine-breach-breach-edge` | The Breach (`Breach Edge North`) | The rough mine rock simply stops here, broken off against stone as black and smooth as a church window. There is not a tool mark on it anywhere. |
| `examine.mine-breach-blast-rubble` | Blast Rubble (`Blast Rubble`) | Mine rock and splintered props, blown in through the wall. Fresh rubble on a floor that looks as if no one has walked it in an age. |
| `examine.mine-breach-ring-arch` | A Ring Arch (`Ring Arch West`) | A doorway made of one great ring of stone, too tall and too narrow for anyone to pass through easily. Cold, pale light runs in a groove around it. |
| `examine.mine-breach-fallen-pillar` | A Fallen Pillar (`Fallen Pillar`) | A round pillar lies broken across the floor. A thin groove winds up its length like a vine, and the light that ran in it has gone out. |
| `examine.mine-breach-dark-well` | The Dark Well (`Dark Well`) | A round shaft of black water, perfectly still. Your torch shows in it small and far away, as if the water were very deep, or not water at all. |
| `examine.mine-breach-broken-ring-stone` | The Broken Ring-Stone (`Broken Ward Stone`) | A great egg of stone, carved with rings and split down the middle. Violet frost creeps out of the crack, and the cold around it bites to the bone. |
| `examine.mine-breach-mended-ring-stone` | The Mended Ring-Stone (`Mended Ward Stone`) | The split stone holds together again, and light moves inside it, slow and steady. The frost has gone, and its hum is low and even. |
| `examine.mine-breach-opened-door` | The Opened Door (`The Opened Door`) | A round door of the same black stone, standing open a hand's width. The frost on its threshold is violet, and it all points outward. |

Total: 65 lines.

## Missing objects

Spec examples with no object of their own in the scenes, and where the line went instead:

- **Thorne's three thorns over the manor gate:** there is no gate object; the line is on `Thorne Manor`, and the
  village-green `Green Banner` gets the Thorne green. The banner art (`banner_pole`) is plain green cloth with no thorns.
- **The Grey Company's stacked spears:** no spear prop exists. The line is on `Company Tent 1` and describes spears
  stacked by its door. A spear-stack prop by the tent would make it true on screen.
- **A Hollow Banner cut-out banner:** no banner prop with its middle cut out exists. Described on the Deep Works
  `Hideout Crates` (a banner hung over them) and the Burnt Mill `Bandit Tent` (a strip of one tying back the flap).
  Worth a prop (Heraldry checklist item 9) for both places.
- **The Grey Company flag:** `Company Banner` uses the same green `banner_pole` cloth as the others, but the line (and
  the Heraldry doc) say plain grey with one white stripe.
- **The burned cart on the road:** placed on Silverdell's `Broken Cart` on the Ravensmoor road. The model is an ordinary
  cart, not visibly scorched.
- **The mine's ward-marks:** placed on the opening's `Carvings` (the deep-gallery wall) in townsfolk words, and in the
  Breach on the ring arch, ring-stones and the opened door. The repeated Breach pieces (`Scraped Cartouche`,
  `Script Band`, `Warden Alcove`, `Cracked Ward Stone`) were skipped because their names repeat; the scraped panels,
  warden's mask and ring-stone rings already have readables.
- **The chapel's list of the dead:** it hangs on the chapel's outside door, so it is in Silverdell
  (`Readable List of the Dead`), not in the chapel interior.

## Questions for the world-building chat

1. Thorne Manor: is the three-thorn carving over the gate right, alongside a banner? (Heraldry lists a thorns banner on the
   manor gate.) Should the green banner on the village green be the Thorne banner?
2. St. Wendel's Pick: is a relic story ("went down with the saint") welcome, or should the pick be just a miner's gift?
3. The Burnt Mill milestone with its crown chipped off: fine as a small sign of the Banners' feelings about the Crown, or too
   pointed?
4. The Breach uses "ring-stone" for ward stones, since the spec asks for townsfolk words. Once Tobin or Vance has named
   them, should the examine lines switch to "ward stone"?
5. Should the Lucky Strike, assay house and counting-house get a second line for after the story ends (M7 outcome)?
