*Repo copy of the project doc "Lore - The Dell Valley", approved by the owner on 2026-12-17 (decisions 1–14 below, with "Lore - Found in the World" F1–F10), including sections 9–10. Synced by the PM. **Read `docs/world/dell-valley-numbers.md` with it:** it holds every price, DC and effect, and small corrections that override this copy, the numbers for sections 9–10, and the flag for every condition tag.*

# Lore - The Dell Valley

**Status: draft by the world-building chat, 2026-12-17, for Batch 13 ("A world worth living in", FF-0 to FF-10). Approved by the owner 2026-12-17.** It is the canon Claude Code builds Silverdell's valley, its people and their talk from. It keeps every approved fact in "World - Starting Town and First Dungeon", "Lore - Silverdell Life", "Lore - The Thornvale", "Lore - Readables", "Lore - Lore Books" and "Lore - Rumours and False Trails", and adds to them.

**How to read it**
- Every entry has a **stable ID** (`place.*`, `person.*`, `topic.*`, `favour.*`, `found.*`, `bark.*`, `talk.*`, `notice.*`, `examine.*`, `song.*`, `job.*`, `food.*`, `herb.*`, `fish.*`, `game.*`, `blessing.*`). IDs never change once built.
- **Story stages** used in conditions (the PM maps them to flags):
  - **[A] Aftermath:** from the player's waking in the chapel until Rook arrives.
  - **[B] The Ashen in town:** Rook is here (`flag` for his arrival) through M3.
  - **[C] The digging-out:** M4–M6 (Vance in town; the mine levels open; the Breach).
  - **[D] The Night Before:** the night before the council, and the council itself (M7).
  - **[E] After:** after M7, by who got the proof: **[E-thorne] [E-church] [E-bank] [E-blackwood]**.
- **Other conditions:** [rep+] the party is Friendly or better with the Free Lords or the town; [rep-] Wary or worse; [blackwood] the proof went to Blackwood; [mark] the player's mark is Spreading or worse and visible; [gloves] the mark is hidden by gloves; [thief] the party was seen stealing; [saved] the player saved miners in M1 (Dace Hollin or the trapped four); [rain] [night] [Hildesday] [Wendelsday] [Corvins-Night].
- **Season:** Leaffall 812 AC. The harvest is in; stubble in the strips; leaves turning gold and rust; cold, misty mornings; dark by the evening bell. **Corvin's Night (1 Frostfall)** can fall in play: lamps in every window for the year's dead.
- **The week in Silverdell (from "Lore - Calendar, Coin and Customs"):** **Hildesday** is the day of rest and church; **Wendelsday** is market day, and in Silverdell also **the miners' day off** (St. Wendel's custom in the Compact); **Corvinsday** the graves are tended; **Marasday** healers keep open doors; **Isoldesday** Lady Thorne hears complaints at the manor (her small court).
- **The mine is shut** after the blast until the story reopens it. Miners are idle, short of coin, and angry. Schedules below are for **[A]–[D]**; [E] changes are noted where they matter.
- **Rules kept:** Teen (death and grief told and implied, never shown); no romance or courtship of any kind; the Prisoner's name never appears; townsfolk say "ring-people", "old watchers" and "ring-stones", never "Vigil" or "ward stone"; only scholars and clergy say "the Unwritten King"; no deliberate mystery is answered; names have no accents; no Paizo setting content.
- **Already drafted elsewhere (not repeated here):** ten Silverdell texts in "Lore - Found in the World" F1–F10 (the Lucky Strike's house rules and beam, the assayer's board, a Fennimore loan, "The Bridge at Dawn", the chapel yard's three old stones, the pedlar's almanac, the shift tally, the Kingsbridge broadsheet, Lords and Ladders by the well). This doc places them and builds around them. *(PM: those ten texts are not yet copied into the repo; ask the owner to paste them, or draft from the summaries here and list them for review.)*

---

## 1. The valley (gazetteer)

The valley is the head of the Silverrun's little dale, where it comes down from the Ironbacks to meet the vale floor. **North and east:** the mine hill and the Ironbacks behind it. **West:** the Dellwood, the Wealdheart's arm, curling round to the south-west. **South:** the Ravensmoor road running down to the Grey Company camp. Old Dell sits on the flat by the stream; the Diggings climbs the hill behind the chapel toward the mine gate.

### Old Dell
- **Old Dell green and well** — `place.dell-green`. A sloping green with a stone well, a dressed-stone trough, geese, and the Lords and Ladders board scratched in the dirt (F10). *Leaffall:* wet grass, goose-mess, woodsmoke, the creak of the well rope; children's voices; leaves blowing in from the orchard. A **small shrine of St. Mara** is set in the well-head.
- **Thorne Manor** — `place.thorne-manor`. Lady Thorne's modest fortified house: grey stone, a walled yard, a gate with **three thorns** carved over it, a kitchen garden gone to seed, two old dogs. *Leaffall:* apples drying on racks in the yard, the smell of beeswax and damp stone, a single lamp burning late in the study.
- **The Chapel of St. Wendel** — `place.chapel`. Squat, old, whitewashed inside, a bell in a wooden cote; since the blast, the infirmary (pallets along the nave). The list of the dead (R2) is nailed to the door. *Leaffall:* candle smoke, vinegar and herbs from the sickroom, the bell at dawn and dusk, coughing.
- **The Dell graveyard** — `place.dell-graveyard`. Behind the chapel, inside a dry-stone wall with a **lychgate**: old leaning stones (F6), a yew, and **six fresh mounds** of the blast's dead along the new row, with wooden markers until the stones are cut. **Brannoc Stone lies in the Compact's corner**, under a cairn of mine rock, as dwarves bury. A **St. Corvin niche** in the lychgate holds a lamp. *Leaffall:* wet earth, the yew's dark smell, crows on the wall, silence (music stops here).
- **Pike's Remedies** — `place.pike-remedies`. Goodwife Pike's low cottage at the Old Dell end of the lane, herbs hanging in bunches under the eaves; a Greenwarden knotted twig (ends loose) over the inner door, "there when she came". *Leaffall:* drying feverfew, rosemary and wet wool; a cat on the step.
- **The tithe barn and the mill** — `place.tithe-barn`, `place.dell-mill`. Below the green where the Silverrun's millrace turns off: the great stone **tithe barn** (the Church's by the disputed grant of 604, side quest S6) and the **Dell mill**, a stone mill with an undershot wheel. *Leaffall:* flour dust, wet oak, the wheel's slow knock. Since the rush the race runs grey, and the miller has to clean the grit from his stones every week.
- **Old Dell's fields** — `place.dell-strips`. Open strips south and west of the green, ploughed or in stubble, divided by baulks of grass; **haystacks** and a hay barn; a pound for strayed beasts. *Leaffall:* rooks and crows on the stubble, smoke from a burning of weeds, mud.
- **The orchard** — `place.dell-orchard`. Old apple and pear trees on the slope behind the Hayward and Thatcher farms; windfalls in the grass, wasps, a cider press under a lean-to. *Leaffall:* sweet rot of windfalls, the thump of a falling apple, the press creaking on a fine day.
- **The farms of Old Dell:** **Thatcher's farm** (`place.thatcher-farm`, a long stone house and byre by the strips); **Hayward's** (`place.hayward-farm`, a halfling farmhouse dug into the orchard bank, round door painted green); **Old Hamm's cottage** (`place.hamm-cottage`, one room by the chapel wall); **the Ashworth cottage** (`place.ashworth-cottage`, now too quiet).

### The Diggings
- **Gate Street** — `place.gate-street`. The muddy main street climbing from the chapel to the mine gate: plank walks, timber fronts still sticky with sap, **Wendel's Day bunting** (from 20 Reaping) still hanging in tatters. *Leaffall:* mud, sawdust, horse dung, frying fat; carts, hammering, a dog barking at everything.
- **The Market Rows** — `place.market-rows`. Two facing rows of stalls with a lane between (D21): Sybil Yeadon's vegetables and pies, Fennick's alchemy stall, a cloth stall (Dorcas Heron), a tinker, Fenwick Tully's charms. Busiest on **Wendelsday**.
- **The Lucky Strike** — `place.lucky-strike`. The tavern: a long timber room, a hearth with the initialled beam (F2), the house-rules board (F1), stairs to rented beds; the sign is **a pick striking a star**. *Leaffall:* ale, wet coats, mutton stew, pipe smoke, a fiddle.
- **The Compact guildhall** — `place.compact-hall`. Squat stone, the only stone building in the Diggings, with the **tag board** inside (every miner's brass tag on a peg; the dead men's pegs empty) and the **job board** outside. *Leaffall:* lamp oil, iron, wet stone.
- **The Assay House** (`place.assay-house`), **the counting-house** (`place.counting-house`, House Fennimore's, the only glazed windows in the Diggings), **Pratt's Supply** (`place.pratt-supply`, a powder store behind an earth bank, **no lamps allowed**), **Tarrow's** (`place.tarrow-pawn`, a pawnshop with a barred window), **Hesketh's Wares** (`place.hesketh-wares`), **the Ironvein smithy** (`place.ironvein-smithy`), **the stables** at the Diggings gate (`place.stables`).
- **Shack Lane** — `place.shack-lane`. The back lane of miners' shacks and lodging-houses behind Gate Street, with **Hettie Larch's washing lines** strung between them. Unsafe at night.
- **The Tent Field** — `place.tent-field`. Newcomers' tents and lean-tos on the slope below the spoil heaps; cooking fires, a shared latrine trench, children. *Leaffall:* smoke, damp canvas, someone always coughing.
- **The foreman's house** — `place.coombs-house`. A two-room timber house on Gate Street, better than most, where Hester and Pip Coombs live.

### The Silverrun
- **The Silverrun** — `place.silverrun`. The stream from the Ironbacks: clear and fast **above the mine**, grey with tailings **below** it, running past the Diggings and Old Dell to the fields. *Leaffall:* rushing water, a grey film on the stones below the mine, a heron on the clean stretch.
- **The Dell footbridge** — `place.dell-footbridge`. Old timber footbridge between Old Dell and the Diggings path, worn smooth, with initials cut in the rail.
- **The washing place** — `place.washing-place`. Flat stones where **the Clearspring**, a little spring-fed brook out of the Dellwood, meets the Silverrun above the grey: the only clean washing water in town, and **a quarrel waiting to happen** (Hettie Larch and Jennet Carrow). *Leaffall:* lye soap, cold hands, women talking, beaten linen.
- **The tailings ponds** — `place.tailings-ponds`. Settling ponds below the mine where the crushed rock is washed: flat grey water, grey mud, dead reeds, no birds. A board says **KEEP OUT. SOFT GROUND.** *Leaffall:* a metallic smell, utter stillness.

### The mine hill
- **The pithead and gate** — `place.mine-gate`. The Deepdelve's gate and stockade, winding gear, the ore sheds, now **shut and guarded** (two Compact dwarves and one of Ada Moss's guards by day). Idle miners crowd it at dawn.
- **The lamp room** — `place.lamp-room`. A stone hut by the gate where every lamp was checked out and back, and every man's tag hung beside his lamp. Old Hamm kept it until the blast; **the lamps of the dead still hang on their hooks** and no one will take them down.
- **The spoil heaps** — `place.spoil-heaps`. Grey waste rock in long ridges; children slide down them and are shouted at.
- **The old lead workings** — `place.old-workings`. Three small, old adits higher on the hill, **from the lead diggings that worked here two generations before the silver** and were abandoned about 772 when the lead ran thin (Old Hamm lost his hand there). Two are boarded; one has fallen in (found story `found.gully-adit`). **Nothing Elder: plain old tunnels.**
- **The miners' path** — `place.miners-path`. A steep path cut in steps from Shack Lane up round the spoil heaps to the gate: the short way, slippery in rain.

### The Dellwood and Reed's Hollow
- **The Dellwood** — `place.dellwood`. Old oak, beech and holly: the Wealdheart's arm on the western side of town, curling round to the south-west; old holloways, charcoal hearths, **the Hoar Stone** (below). *Leaffall:* gold and rust leaves, beech-mast underfoot, mushrooms, a woodpecker, the smell of leaf mould.
- **The Hoar Stone** — `place.hoar-stone`. A single grey standing stone in a clearing, waist-high to a tall man, leaning: **Unrecorded Age, human-made, old faith; nothing Elder.** Offerings at its foot (found story `found.hoar-stone`).
- **Reed's Hollow** — `place.reeds-hollow`. A hidden glade at the wood's south-western edge with a hedge-witch's hut, a spring, and a holly screen. Elsa Reed hides here (S5).
- **The charcoal hearth** — `place.charcoal-hearth`. A burnt clearing with a stack of cut wood and a turf-covered stack smouldering; Maddock's work when he passes this way.

### The road south
- **The Ravensmoor road** — `place.dell-road-south`. Rutted, hedged with hawthorn (red haws), running south past farmsteads to the Grey Company camp (a mile, scaled down for play).
- **Brindle's farmstead** and **the Yeadons' rented croft** — `place.brindle-farm`, `place.yeadon-croft`. Two small holdings by the road.
- **The milestone** — `place.dell-milestone`. An imperial milestone with the worn crowned stag; below it, the hacked-off remains of Ashcombe's painted red stag's head (as `book.milestone-stag`): **SILVERDELL I · MERROW XXV**.
- **St. Gerard's wayside shrine** — `place.gerard-shrine`. A little roofed post with a carved staff and purse, a ledge for pennies and a cup; travellers leave a coin for the next poor traveller and may take one if they need it.
- **The Grey Company camp** — `place.grey-camp`. As built: tents, a palisade, a drill ground, the **spears racked by the gate**, Hale's tent, the drillmaster's post (the respec trainer), a rest spot.
- **The watch-house** — `place.watch-house`. A stone lock-up and guardroom at the foot of Gate Street by the footbridge: Ada Moss's desk, two cells, a loft where young guards sleep.

---

## 2. The people
**63 entries** (about 60 townsfolk plus a few regular visitors). Existing people keep every approved fact; **new people are marked (new)**. "Model" names the Batch 9 Meshy model for new people where one fits. Story scenes always override a schedule.

**Key:** *Who* · *Home / household* · *Ties* (two or three) · *Traits* · *Days* (morning, midday, evening, night; then Hildesday, Wendelsday and other changes) · *The blast* · *Wants* · *Secret or worry*.

### Thorne Manor and the watch

**P01 Lady Elinor Thorne** — `person.elinor-thorne`
- *Who:* human, about 60; Lady of Silverdell, a Free Lord. *Home:* Thorne Manor, with Prudence Eastley, a kitchen girl and two old dogs. Her ward Cecily is away with her mother's family this autumn.
- *Ties:* trusts Ada Moss with her life; old friend of Father Tobin; respects Brunna Ironvein; owes House Fennimore 1,840 crowns through Osric Penn.
- *Traits:* blunt, dry, proud, grieving and hiding it.
- *Days:* morning letters in the study; midday to the chapel infirmary and the mine gate; evening the manor hall; night a lamp in the study until late. **Isoldesday:** hears complaints in the manor hall. **Hildesday:** front pew at chapel.
- *The blast:* her mine shut, nine of her people dead, her debt now unpayable. *Wants:* to keep her lands and people out of Blackwood's hands. *Secret:* she is quietly selling her late husband's silver plate in Merrow, through Felix Brindle, to pay the guards.

**P02 Prudence Eastley** (new) — `person.prudence-eastley`
- *Who:* human, 55; housekeeper of Thorne Manor for thirty years. *Home:* a room off the manor kitchen; unmarried; her nephew Jago Brightwell eats in her kitchen.
- *Ties:* aunt of Jago Brightwell; buys cloth from Dorcas Heron; disapproves of Barnaby Crook and his tavern on principle.
- *Traits:* sharp, loyal, counts the spoons.
- *Days:* morning kitchen and stores; midday the manor; evening chapel bell, then home; night locks the gate. **Wendelsday:** the market with a basket. **Hildesday:** chapel, two pews behind the Lady.
- *The blast:* the Lady stopped eating; Prudence carries trays up and back. *Wants:* the Lady to rest. *Worry:* the manor's silver plate is going missing and she suspects a thief in the house. (It is the Lady herself: see P01.)

**P03 Sergeant Ada Moss** — `person.ada-moss`
- *Who:* human, about 35; captain of Lady Thorne's guard: four guards for a whole boomtown. *Home:* the watch-house; lives alone; her mother keeps a shop in Merrow.
- *Ties:* commands Jago, Ursel, Col and Wilber; trusts Ursel most; distrusts Sir Garrick Vane and his captain.
- *Traits:* honest, overworked, dry humour.
- *Days:* dawn muster at the watch-house; morning the mine gate; midday the Market Rows; evening the Lucky Strike door; night Gate Street, then bed in the small hours. **Wendelsday:** all day in the Market Rows (pickpockets).
- *The blast:* carried bodies up from the gate. Hasn't slept a whole night since. *Wants:* ten more guards and the pay for them. *Worry:* her guards' pay is two weeks late, and she has paid one week of it herself.

**P04 Jago Brightwell** (new) — `person.jago-brightwell` · Model: town-guard
- *Who:* human, 28; guard, born in Old Dell. *Home:* the watch-house loft; eats in his aunt Prudence's kitchen.
- *Ties:* nephew of Prudence Eastley; grew up with Will Thatcher; suspects Col Beckett of being a Raven spy (unfairly).
- *Traits:* proud of Old Dell, quick temper, good with a spear.
- *Days:* morning and midday on the mine gate; evening supper at the manor kitchen; night asleep. **Hildesday:** chapel, then the green.
- *The blast:* he was on the gate. *Wants:* to be a sergeant one day. *Secret:* when the dust came out of the mine he ran the wrong way, out, not in. Nobody saw. He thinks about it every night.

**P05 Ursel Gill** (new) — `person.ursel-gill` · Model: town-guard (tinted)
- *Who:* half-orc, 34; guard, once of the Grey Company; left Hale's camp for Lady Thorne's steady pay. *Home:* a rented room above Hesketh's Wares.
- *Ties:* Ada Moss's closest friend; old comrade of Captain Hale and Sergeant Wilmot Gorse; arm-wrestling champion of the Lucky Strike.
- *Traits:* calm, kind, very large, slow to anger.
- *Days:* morning the stables and the Diggings gate; midday the Market Rows; evening a meal at the Lucky Strike; night alternate weeks on Shack Lane. **Wendelsday:** market duty with Ada.
- *The blast:* dug at the rubble with her hands. *Wants:* a house of her own. *Worry:* half her pay goes to a sister in the Eastmarch, in the Mattock Company's village, and this month there wasn't any.

**P06 Col Beckett** (new) — `person.col-beckett` · Model: town-guard
- *Who:* human, 19; the youngest guard, born at Scarsby in Ravensmoor; his family moved into the vale for work in 805. *Home:* the watch-house loft.
- *Ties:* friendly with the Yeadons (moor folk, like him); Jago Brightwell needles him; looks up to Ada Moss.
- *Traits:* eager, homesick, polite to a fault.
- *Days:* night watch on Gate Street; sleeps mornings; afternoons runs the watch's errands. **Hildesday:** sleeps through chapel and gets told off for it.
- *The blast:* on watch that night; saw the dogs go mad. *Wants:* to be trusted in a town that hears his accent. *Worry:* his older brother is a soldier in the Duke's Own at Ravenhold. He has told no one.

**P07 Wilber Tumblebank** (new) — `person.wilber-tumblebank`
- *Who:* halfling, 40; guard, night warden of the Diggings gate. *Home:* a halfling cottage by the stables, with his wife **Nettle** and their two small children.
- *Ties:* friend of Wat Cobb; plays dice with Barnaby Crook; second cousin of Quince Hayward.
- *Traits:* cheerful, lazy, never misses a meal.
- *Days:* sleeps till noon; afternoon at home; evening dice at the Lucky Strike; night the Diggings gate. **Wendelsday:** takes the children to the market.
- *The blast:* slept through it, on duty. *Wants:* the day shift. *Worry:* Nettle wants to go back to Brackenridge, and the grey water's there too.

### The chapel

**P08 Father Tobin** — `person.father-tobin`
- *Who:* human, about 60; priest of the Chapel of St. Wendel. *Home:* the priest's house by the chapel, with Brother Kell lodging.
- *Ties:* old friend of Lady Thorne; worries about Kell's Ashen leanings; looks in on Old Hamm daily.
- *Traits:* kind, tired, stubborn in faith.
- *Days:* dawn bell and prayers; morning and midday the infirmary; evening rites and the graves; night sits with the sleepers (S3). **Hildesday:** sermon. **Corvinsday:** the graveyard all afternoon. **Marasday:** teaches letters to the town's children for an hour.
- *The blast:* buried seven in four days. *Wants:* no more funerals. *Worry:* he has been rereading St. Corvin's rites of the dead and doesn't like how well they seem to fit what the miners describe.

**P09 Brother Kell** — `person.brother-kell`
- *Who:* human, about 19; Father Tobin's assistant (and a companion in release 2). *Home:* the priest's house.
- *Ties:* Tobin's assistant; admires Inquisitor Rook from [B]; teased by Lark.
- *Traits:* earnest, frightened, eager to be brave.
- *Days:* infirmary; errands for Tobin; rings the bell at dawn and dusk. **Hildesday:** serves at the altar.
- *The blast:* nursed his first dying man. *Wants:* to be useful. *Secret:* he has written to the Ash House asking to be a novice and hasn't told Tobin.

**P10 The lay sister** — `person.lay-sister`
- *Who:* human, about 45; keeps the chapel stores (undyed white, no ray-stole: not clergy). *Home:* a room off the chapel.
- *Ties:* Father Tobin's right hand; buys herbs from Goodwife Pike without asking where they come from; sits with Jennet Carrow at her son's bed.
- *Traits:* quiet, practical, answers to "Sister".
- *Days:* stores and infirmary all day; night the stores ledger. **Hildesday:** at the back of the chapel.
- *The blast:* hasn't stopped working since. *Wants:* bandages, and more of them. *Worry:* the stores are running out and the Church hasn't sent more. *(She stays unnamed: decision 2.)*

**P11 Old Hamm** — `person.old-hamm`
- *Who:* human, about 70; retired one-handed miner who kept the lamp room until the blast. *Home:* Old Hamm's cottage by the chapel wall; alone since his nephew **Hobb Merriweather**, who lodged with him, died in the blast.
- *Ties:* uncle of Hobb Merriweather; old friend of Bodvar Flintwell from the lead workings; Father Tobin looks in on him.
- *Traits:* stubborn, pipe-smoking, tells stories to anyone who'll sit.
- *Days:* morning the chapel steps; midday outside the lamp room (he isn't allowed in now); evening one ale in the Lucky Strike's corner; night home. **Hildesday:** chapel, back row, asleep by the sermon.
- *The blast:* lost his nephew and his lamp room. Says "the deep gallery was singing" the week before. *Wants:* the lamps of the dead left on their hooks until every man is found. *Secret:* he lost his hand in 772 pulling Bodvar out of a fall in the old lead workings, the day **Simkin Copley** died there. He has never let Bodvar thank him.

### The Compact and the mine

**P12 Brunna Ironvein** — `person.brunna-ironvein`
- *Who:* dwarf, about 140; Master of the Deepdelve Compact in Silverdell. *Home:* the guildhall's back rooms; her daughter Grimma is away carrying word to Anvilcrag this autumn.
- *Ties:* cousin of Durgan; Bodvar Flintwell is her shift-captain; distrusts Osric Penn; respects Lady Thorne.
- *Traits:* hard, fair, grieving like a hammer.
- *Days:* morning the guildhall; midday the mine gate; evening the guildhall reckoning. **Wendelsday:** no work; she reads the roll of the dead aloud at noon.
- *The blast:* "Powder, and nine dead." *Wants:* justice for her miners. *Worry:* whether the charter will soon belong to Blackwood, and whether to reopen at all.

**P13 Durgan Ironvein** — `person.durgan-ironvein`
- *Who:* dwarf, about 110; smith. *Home:* the loft over the Ironvein smithy; no household.
- *Ties:* Brunna's cousin; argues with J. Pratt about storing powder near a forge; drinks with Barnaby Crook.
- *Traits:* gruff, proud of his work, secretly soft with children.
- *Days:* forge from dawn; midday eats at the anvil; evening two ales, early bed. **Wendelsday:** forge cold; walks the hill alone.
- *The blast:* he forged the iron lamp-hooks for the new graves. *Wants:* an apprentice. *Worry:* no human boy will apprentice to a dwarf in this town.

**P14 Gerta Stone** — `person.gerta-stone`
- *Who:* dwarf, about 120; widow of **Brannoc Stone**, killed in the blast. *Home:* a timber shack on Shack Lane ("next year we'll build in stone", he always said); alone.
- *Ties:* friend of Edda Orefast; avoids Hester Coombs (too alike in grief); blames the humans, the bankers and the Duke, in that order.
- *Traits:* proud, bitter, tender only at the cairn.
- *Days:* every morning at Brannoc's cairn in the graveyard; midday the guildhall; evening home. **Corvinsday:** all day at the cairn.
- *Wants:* to go home to the hold. *Worry:* she can't pay for the road to Anvilcrag and won't ask the Compact.

**P15 Bodvar Flintwell** (new) — `person.bodvar-flintwell` · Model: dwarf-miner
- *Who:* dwarf, about 160; shift-captain of the Compact. *Home:* the Compact bunkhouse behind the guildhall.
- *Ties:* Brunna's right hand; owes Old Hamm his life (772); mentor to Dace Hollin.
- *Traits:* slow, careful, superstitious about deep stone.
- *Days:* dawn inspects the shut gate; day at the guildhall; evening the Lucky Strike, silent, one cup. **Wendelsday:** whittles on the green.
- *The blast:* lost his shift. *Wants:* the mine reopened, and safe. *Secret:* he refused the deep gallery shift that day because "the stone was cold", and let Jory Coombs take the men down.

**P16 Edda Orefast** (new) — `person.edda-orefast`
- *Who:* dwarf, about 90; the Compact's tag-keeper and clerk. *Home:* the guildhall loft.
- *Ties:* friend of Gerta Stone; checks Ludo Brack's weights every week; fond of Pip Coombs (gave him a blank brass tag).
- *Traits:* exact, quick, unexpectedly funny.
- *Days:* the guildhall all day; evening supper with Gerta. **Wendelsday:** the market for paper and ink.
- *The blast:* she took nine tags off the board. *Wants:* every tag back on its peg. *Secret:* she left two tags on their pegs: the men "still beneath the hill".

**P17 Dace Hollin** — `person.dace-hollin` *(only if saved in M1)*
- *Who:* human, 19; young miner. *Home:* the chapel infirmary [A–B], then a bed in a Shack Lane lodging-house.
- *Ties:* owes the player his life; Bodvar's apprentice on the shift; friend of young Carrow.
- *Traits:* shaken, grateful, jumpy in the dark.
- *Days:* [A–B] in bed; [C] on: the mine gate in the morning, the Lucky Strike in the evening, never out after dark. **Hildesday:** chapel, at the front.
- *The blast:* he was in it. *Wants:* never to go down again, and to be a miner anyway. *Worry:* he dreams of the cold.
- *If not saved:* he is one of the two "still beneath the hill"; his peg keeps its tag (P16).

**P18 Rafe Cotterill** (new) — `person.rafe-cotterill` · Model: town-miner
- *Who:* human, 30; miner. *Home:* a tent in the Tent Field; sends money to his mother in Merrow when he has any.
- *Ties:* owes House Fennimore (`book.fennimore-note`); drinks with Rab Grieve; quarrels with Tibby Yeadon ("moor folk taking carting work").
- *Traits:* hot-headed, generous when flush.
- *Days:* dawn at the shut gate; morning idle; from noon the Lucky Strike. **Wendelsday:** dice.
- *The blast:* off shift that day; lost friends and his pay. *Wants:* work, any work. *Worry:* his loan falls due this Leaffall.

**P19 Marrow and Pell** — `person.marrow`, `person.pell`
- *Who:* humans, about 45 and 50; partners on one pick for six years (named in the built story; Pell is no kin of the Pells of Pellbrook). *Home:* a shared room in a Shack Lane lodging-house.
- *Ties:* each other; Bodvar's shift; Old Hamm's audience.
- *Traits:* Marrow talks, Pell nods.
- *Days:* dawn the gate; midday the green or the Lucky Strike; evening home. **Wendelsday:** fishing the clean Silverrun.
- *The blast:* they were on the upper shift and walked out. *Wants:* the mine open. *Worry:* Pell has a cough that won't go.

### The sleepers and their kin

**P20 Bell, Carrow and Ossie** — `person.bell`, `person.carrow`, `person.ossie`
- *Who:* human miners: Bell (about 40), young Carrow (17), Ossie (about 30); the three in the Quiet Sleep (S3). Tobs knows them.
- *Home:* the chapel infirmary while they sleep; after the cure, back to Shack Lane (Bell and Ossie) and his mother's shack (Carrow).
- *Days:* asleep until cured. After: weak, at the chapel steps in the sun, then back to the gate. Carrow asks for his mother when he wakes.
- *Wants (after):* to thank whoever brought the cure. *Worry (after):* none of them remembers the sleep, and all three are cold at night.

**P21 Jennet Carrow** (new) — `person.jennet-carrow` · Model: laborer
- *Who:* human, 45; washerwoman, young Carrow's mother. *Home:* a shack on Shack Lane.
- *Ties:* rival of Hettie Larch for the washing place; the lay sister sits with her; owes Nell Hesketh for soap.
- *Traits:* fierce, loud, devoted.
- *Days:* morning the washing place; midday and evening by her son's bed in the chapel; night on the chapel floor. After the cure: washing again, singing.
- *Wants:* her son awake. *Worry:* she is three weeks behind on the rent.

### The bereaved

**P22 Hester Coombs** — `person.hester-coombs`
- *Who:* human, about 35; widow of Foreman Jory Coombs. *Home:* the foreman's house on Gate Street, with her son Pip.
- *Ties:* sits with Lettice Ashworth; Tobs's quest (C2) leads to her door; Brunna pays her from the Compact widows' fund.
- *Traits:* steady, polite, very angry underneath.
- *Days:* morning the house; midday the graveyard; evening home with Pip; night a lamp in the window. **Corvinsday:** the graveyard all afternoon.
- *Wants:* to know who did it (C2). *Worry:* the foreman's house belongs to the Compact, and the next foreman will need it.

**P23 Pip Coombs** — `person.pip-coombs`
- *Who:* human, about 8; Hester's son. *Home:* the foreman's house.
- *Ties:* friends with Lark and Poppy Hayward; carries the brass tag-blank Edda gave him.
- *Traits:* quiet, watchful, a collector of stones.
- *Days:* morning chores; midday playing on the green or the footbridge; evening home. **Marasday:** letters with Father Tobin.
- *Wants:* to be a miner like his da. *Worry:* he lost his father's lucky stone the week before the blast and thinks that's why it happened. (Favour `favour.lucky-stone`.)

**P24 Lettice Ashworth** (new) — `person.lettice-ashworth`
- *Who:* human, 55; mother of **Will and Tam Ashworth**, both killed in the blast; widowed years ago. *Home:* the Ashworth cottage in Old Dell, now hers alone.
- *Ties:* Old Dell born; friend of Faith Thatcher; sits with Hester Coombs; sent Osric Penn's man away from her door.
- *Traits:* quiet, devout, unbending.
- *Days:* morning chapel; midday the boys' graves; afternoon spinning at her door; evening home. **Hildesday:** chapel all morning.
- *Wants:* the boys' names cut in stone, not painted on wood. *Secret:* their last wages are sewn into a pillow on their bed. She can't bear to spend them.

**P25 Rab Grieve** (new) — `person.rab-grieve` · Model: carter
- *Who:* human, 40; ore carter, husband of **Sela Grieve**, killed in the blast. *Home:* a shack on Shack Lane; their daughter **Nan**, 10, has gone to Sela's sister in Merrow.
- *Ties:* drinks with Rafe Cotterill; owes Barnaby Crook a long tab; Humphrey Raine cheats him at cards.
- *Traits:* gentle sober, maudlin drunk.
- *Days:* morning asleep; midday his idle cart; afternoon and evening the Lucky Strike; night stumbling home (the watch walks him). **Corvinsday:** sober, at Sela's grave.
- *Wants:* to bring Nan home. *Worry:* he can't feed her, and he knows it.

### The Diggings: trade and tavern

**P26 Barnaby Crook** — `person.barnaby-crook`
- *Who:* halfling, about 45; keeper of the Lucky Strike. *Home:* rooms behind the bar; his cousin Dewberry Goodbody cooks; lodgers upstairs.
- *Ties:* old friend of Nell Hesketh; carries Rab Grieve's tab; knows Humphrey Raine cheats and keeps him for the music.
- *Traits:* big laugh, bigger tab book, sharper than he looks.
- *Days:* the inn from mid-morning until the last drunk leaves. **Hildesday:** shut until noon. **Wendelsday:** his busiest day.
- *The blast:* poured the first cup free for the dead every night since. *Wants:* the mine open and the tabs paid. *Secret:* he is carrying half the Diggings on credit and can't pay his own brewer in Merrow.

**P27 Dewberry Goodbody** (new) — `person.dewberry-goodbody` · Model: halfling-cook
- *Who:* halfling, 38; cook at the Lucky Strike. *Home:* a room off the inn's kitchen.
- *Ties:* Barnaby's cousin; buys from Sybil Yeadon every morning; feeds Lark scraps.
- *Traits:* loud, generous, ferocious about her stew.
- *Days:* dawn the Market Rows; all day the kitchen; night asleep by the oven. **Wendelsday:** buys for the week.
- *Wants:* a proper bread oven. *Secret:* the scraps she says are "for the cat" go to Lark.

**P28 Humphrey Raine** (new) — `person.humphrey-raine`
- *Who:* human, 50; the Lucky Strike's fiddler. *Home:* a rented bed upstairs at the Lucky Strike.
- *Ties:* cheats Rab Grieve and anyone else at cards; Barnaby keeps him for the music; avoids the Grey Company camp, where Sergeant Gorse "thinks he's seen that face".
- *Traits:* charming, sly, plays beautifully.
- *Days:* asleep till noon; afternoon a walk by the stream; evening and night the fiddle. **Hildesday:** never in chapel.
- *Wants:* a warm bed through winter. *Secret:* he was a drummer in Blackwood's Second Foot, turned off unpaid in 792, and never says where he's from. (He was never at Lowmere.)

**P29 Nell Hesketh** — `person.nell-hesketh`
- *Who:* human, about 50; widow; keeps Hesketh's Wares. *Home:* rooms over the shop (Ursel Gill rents the back one).
- *Ties:* old friend of Barnaby Crook; owes Osric Penn for stock; Jennet Carrow owes her for soap.
- *Traits:* brisk, honest, has a price for everything and a kindness for most.
- *Days:* the shop from dawn to dusk; evening a cup with Barnaby. **Hildesday:** shut.
- *Wants:* to be paid. *Secret:* her husband is buried at Merrow, and she means to go back there when the debts clear.

**P30 Master Ludo Brack** — `person.ludo-brack`
- *Who:* human, about 50; the assayer. *Home:* rooms at the Assay House; alone.
- *Ties:* frightened of Osric Penn; Edda Orefast checks his weights; keeps a little St. Isolde niche by his scales.
- *Traits:* nervous, talks himself into trouble.
- *Days:* the Assay House all day (nothing to weigh now; he weighs things anyway); evening home, a book.
- *Wants:* to keep his head down and his licence. *Worry:* he told Penn how rich the vein is, and now he knows why Penn asked.

**P31 Fennick** — `person.fennick`
- *Who:* human, about 30; alchemist with a stall in the Market Rows. *Home:* a rented shed behind the Rows.
- *Ties:* complains about Pratt and the Compact; mistaken daily for Fenwick Tully, and furious about it; Goodwife Pike thinks his remedies are "loud".
- *Traits:* fast-talking, clever, smells of sulphur.
- *Days:* the stall all day; evening the shed, brewing. **Wendelsday:** the stall till dark.
- *Wants:* a shop with a roof. *Worry:* there's an Ashen inquisitor in town and he sells things called "bombs".

**P32 J. Pratt** — `person.j-pratt`
- *Who:* human, about 55; licensed Compact powder seller. *Home:* the rooms behind Pratt's Supply.
- *Ties:* sold four kegs off the books to Jem Tarrow (S1); feuds with Durgan about the forge; Gerta Stone doesn't know yet.
- *Traits:* cagey, sweating, drinks alone.
- *Days:* the shop, jumping at every footstep; evening at home with a bottle. **Wendelsday:** shut ("stocktaking").
- *Wants:* for nobody to ask. *Secret:* S1.

**P33 Jem Tarrow** — `person.jem-tarrow`
- *Who:* human, about 40; pawnbroker and fence. *Home:* rooms over Tarrow's.
- *Ties:* bought Pratt's kegs for Captain Harrow (S1); Lark runs messages for him; buys anything Hettie Larch hears.
- *Traits:* smooth, careful, never in a hurry.
- *Days:* the shop from late morning; evening the Lucky Strike's back table; night lamp in the window.
- *Wants:* to be somewhere else soon. *Secret:* S1.

**P34 Master Osric Penn** — `person.osric-penn`
- *Who:* human, mid-40s; House Fennimore's agent. *Home:* the counting-house's upper floor; his clerk Caelith lodges in the garret.
- *Ties:* selling Lady Thorne's debts to Blackwood through Sir Garrick Vane; frightens Ludo Brack; holds paper on Nell, Rafe and Wat.
- *Traits:* polite, cold, tidy.
- *Days:* the counting-house all day; evening dines at the manor when asked (less now); night accounts.
- *Secret:* S2 (R12).

**P35 Caelith** (new) — `person.caelith` · Model: elf-scribe
- *Who:* elf, about 140 (young for an elf); clerk at the counting-house, from Avonmere. *Home:* the counting-house garret.
- *Ties:* Osric Penn's clerk; Goodwife Pike calls him "city leaf" and gives him tea; teaching Lark her letters in secret.
- *Traits:* precise, bored, kinder than he lets on.
- *Days:* the counting-house all day; evening the footbridge with a book; night writing.
- *Wants:* to go back to Avonmere one day. *Secret:* he is writing a history of the silver rush in the evenings, and Penn doesn't come out of it well.

**P36 Wat Cobb** — `person.wat-cobb`
- *Who:* human, about 25; stable boy turned owner of the stables at the Diggings gate. *Home:* the stable house, with his stable hand Orrin Shaw in the hayloft.
- *Ties:* friend of Wilber Tumblebank; hires carts to Rab Grieve and Tibby Yeadon; owes Osric Penn for the stables.
- *Traits:* observant, cheerful, never forgets a horse.
- *Days:* the stables dawn to dark; evening the Lucky Strike. **Hildesday:** chapel, then the horses.
- *Wants:* to own the stables outright. *Worry:* Penn's loan has a clause about "the security of the yard", and Wat can't read it.

**P37 Orrin Shaw** (new) — `person.orrin-shaw` · Model: stable-hand
- *Who:* human, 16; stable hand. *Home:* the stables' hayloft.
- *Ties:* works for Wat Cobb; races Lark for message pennies; idolises Ursel Gill.
- *Traits:* shy, strong, quick with horses.
- *Days:* the stables all day; evening the Grey Company camp to watch the drill. **Wendelsday:** holds horses at the market.
- *Wants:* to join the Grey Company. *Worry:* Wat needs him, and Hale says he's too young.

**P38 Hettie Larch** — `person.hettie-larch`
- *Who:* human, about 40; laundress. *Home:* a shack on Shack Lane with washing lines strung across the lane.
- *Ties:* rival of Jennet Carrow for the washing place; washes Sir Garrick Vane's linen; sells gossip to anyone, Jem Tarrow included.
- *Traits:* sharp-eyed, sharp-tongued, funny.
- *Days:* morning the washing place; midday her lines; afternoon delivering; evening the Lucky Strike's doorstep, listening.
- *Wants:* a mangle and a proper wash-house. *Worry:* the Clearspring ran low this autumn, and there isn't room for two washerwomen.

**P39 Fenwick Tully** — `person.fenwick-tully`
- *Who:* human, about 45; peddler of "lucky silver charms" (worthless). *Home:* his cart in the Tent Field.
- *Ties:* mistaken for Fennick, and delighted by it; the Hobb twins call him a cheat; Lark steals from him and he pretends not to notice.
- *Traits:* shameless, cheerful, oddly honest about being dishonest.
- *Days:* the Market Rows by day; evening the Lucky Strike. **After M6 only:** sells fake "ring-people relics".
- *Wants:* one good season. *Worry:* that the Ashen will decide a charm is a charm.

**P40 Sybil Yeadon** (new) — `person.sybil-yeadon` · Model: market-trader
- *Who:* human, 38; stallholder (roots, apples, pies), from Ravensmoor's high moor; came to the vale in 810. *Home:* the Yeadons' rented croft on the road south, with her brother Tibby.
- *Ties:* Dewberry Goodbody buys from her daily; friendly with Col Beckett (moor folk); Jago Brightwell watches her.
- *Traits:* hard-working, proud, plain-spoken.
- *Days:* dawn walks in with her barrow; day the Market Rows; evening home. **Wendelsday:** the market till dusk. **Hildesday:** chapel, at the back.
- *Wants:* to be left alone to sell turnips. *Worry:* since the blast people won't buy from moor folk.

**P41 Tibby Yeadon** (new) — `person.tibby-yeadon` · Model: carter
- *Who:* human, 34; carter. *Home:* the Yeadons' croft.
- *Ties:* Sybil's brother; Rafe Cotterill picks fights with him; competes with Rab Grieve for carting.
- *Traits:* slow-spoken, stubborn, good with oxen.
- *Days:* the road with his cart; evening home. **Wendelsday:** the market.
- *Wants:* steady work. *Secret:* he has carted honest loads for Sir Garrick Vane, and is terrified someone will call him a Raven man for it.

**P42 Dorcas Heron** (new) — `person.dorcas-heron` · Model: weaver
- *Who:* human, 50; weaver. *Home:* a cottage with a loom at the Old Dell end of Gate Street; alone.
- *Ties:* sells cloth to Prudence Eastley; next stall to Sybil Yeadon on market day; teaching Poppy Hayward to spin.
- *Traits:* calm, unhurried, keeps her own counsel.
- *Days:* the loom morning and afternoon; evening at her door. **Wendelsday:** the cloth stall.
- *Secret:* she wove every black armband in the town after the blast, and won't take a penny for them.

**P43 Felix Brindle** (new) — `person.felix-brindle` · Model: courier
- *Who:* human, 22; letter-runner and courier to Merrow and Saint's Ford. *Home:* his parents' farmstead on the road south (Brindle's).
- *Ties:* carries letters for Lady Thorne and Osric Penn alike; Prudence Eastley gives him cake; races Lark and Orrin for the short errands.
- *Traits:* fast, discreet, hungry.
- *Days:* gone most days on the road; evening the Lucky Strike or home. **Gerardsday:** always on the road (travellers' day).
- *Secret:* he knows Lady Thorne's letters go to a silversmith in Merrow.

**P44 Lark** — `person.lark`
- *Who:* human, about 11; street child who runs messages for a penny. *Home:* the hay at the stables, or under the Lucky Strike's back stair. (Teen rule: never in harm's way on screen.)
- *Ties:* fed by Dewberry; learning letters from Caelith; leads Pip and Poppy into trouble.
- *Traits:* quick, proud, a liar for fun, never for harm.
- *Days:* everywhere: the Market Rows, the gate, the footbridge; evening the Lucky Strike's back door; night her den.
- *Wants:* a coat. *Secret:* a den in the Dellwood (`found.lark-den`).

### Old Dell

**P45 Goodwife Agna Pike** — `person.agna-pike`
- *Who:* elf, about 230 (looks middle-aged); herbalist and midwife. *Home:* Pike's Remedies; a cat.
- *Ties:* delivered Faith Thatcher's children; gives Caelith tea; quietly friendly with the Greenwardens (the Ashen watch her).
- *Traits:* patient, dry, unhurried by anything.
- *Days:* morning gathering in the Dellwood; midday the shop; evening visits the sick. **Marasday:** door open to anyone all day.
- *Secret:* she knows where Elsa Reed is hiding (S5).

**P46 Will Thatcher** — `person.will-thatcher`
- *Who:* human, 42; farmer; spokesman for the Old Dell farmers in the tithe-barn dispute (S6). *Home:* Thatcher's farm, with his wife Faith and their children **Ned** (7) and **Bess** (5).
- *Ties:* grew up with Jago Brightwell; Nicolas Coldwell's ally against the Bishop's claim; neighbour of Quince Hayward.
- *Traits:* stubborn, fair, slow to speak.
- *Days:* the strips and byre; midday the green; evening home. **Isoldesday:** at the manor with complaints. **Hildesday:** chapel.
- *Wants:* the tithe barn and mill back for the village. *Worry:* the Bishop's man (Brother Osgood) has started counting his sheaves.

**P47 Faith Thatcher** (new) — `person.faith-thatcher`
- *Who:* human, 40; farmer, Will's wife. *Home:* Thatcher's farm.
- *Ties:* friend of Lettice Ashworth; makes cider with Quince Hayward; Goodwife Pike delivered both her children.
- *Traits:* warm, practical, the better arguer of the two.
- *Days:* morning the byre and dairy; midday the orchard; evening home. **Wendelsday:** butter and eggs at the market.
- *Wants:* the grey water out of the lower field. *Worry:* Lettice isn't eating.

**P48 Nicolas Coldwell** (new) — `person.nicolas-coldwell` · Model: elder
- *Who:* human, 65; the Dell miller, a widower. *Home:* the mill house.
- *Ties:* Will Thatcher's ally in the tithe dispute; pays mill-toll to the Church's steward and resents it; curses the grey race water to anyone.
- *Traits:* grumbling, careful with money.
- *Days:* the mill from dawn; midday cleaning grit from the stones; evening home. **Wendelsday:** milling for the market.
- *Secret:* he has taken a handful off every Church sack for years, "for the grit".

**P49 Quince Hayward** (new) — `person.quince-hayward`
- *Who:* halfling, 60; orchard farmer. *Home:* Hayward's, with his granddaughter Poppy (her parents work in Merrow).
- *Ties:* cousin of the Hobb twins; cider partner of Faith Thatcher; second cousin of Wilber Tumblebank.
- *Traits:* cheerful, nosy, generous with apples.
- *Days:* the orchard; midday the press; evening his round door, pipe. **Wendelsday:** apples at the market.
- *Worry:* the lowest row of his orchard stands in grey water every wet week.

**P50 Poppy Hayward** (new) — `person.poppy-hayward`
- *Who:* halfling, 9. *Home:* Hayward's.
- *Ties:* best friends with Pip Coombs; follows Lark everywhere; learning to spin with Dorcas Heron.
- *Traits:* bold, noisy, fond of geese.
- *Days:* chores, then the green and the footbridge. **Marasday:** letters with Father Tobin.
- *Wants:* to see the mine. *Worry:* Pip doesn't laugh any more.

### Regular visitors and strangers

**P51 Sir Garrick Vane** — `person.garrick-vane`
- *Who:* human, about 45; Blackwood's envoy. *Home:* the rented surveyor's house on Gate Street, with Edwin Harrow and two men.
- *Ties:* Harrow is his captain; deals with Osric Penn; Hettie Larch washes his shirts.
- *Days:* morning letters; midday calls (the counting-house, the manor when let in); evening dines in; some nights the Lucky Strike's best table. "Terrible business at the mine. Terrible. Do excuse me." *(Story overrides.)*

**P52 Edwin Harrow** — `person.edwin-harrow`
- *Who:* human, about 55; captain of Vane's guard. *Home:* the surveyor's house.
- *Ties:* Vane; Jem Tarrow; keeps clear of the Grey Company camp.
- *Days:* morning drills Vane's two men in the yard; afternoon rides out "to look at horses"; evening the house. *(Story overrides; C1.)*

**P53 Nab Fletch** — `person.nab-fletch`
- *Who:* human, Hollow Banner; lit the fuse from the gate end and ran out the front; free in Silverdell (C2).
- *Days:* keeps to the Tent Field and the back of Tarrow's by day, and is never in the same place two nights running. *(C2 places him; this schedule only keeps him out of sight until then.)*

**P54 Master Quill** — `person.master-quill`
- *Who:* half-elf, about 30; travelling Collegium clerk who checks magic licences (2 crowns a year). *Home:* the Lucky Strike when in town.
- *Days:* **Wendelsday** the Market Rows with a ledger; other days on the road.

**P55 Inquisitor Matthias Rook** — `person.matthias-rook` *[B] onward*
- *Who:* human, about 50; Ashen inquisitor. *Home:* the chapel's guest room (Father Tobin's discomfort).
- *Days:* morning questions in the chapel; afternoon walks the town and looks at hands; evening writes. **Hildesday:** the Ashen sermon (`book.ashen-sermon`). *(Story overrides.)*

**P56 The Hobb twins** — `person.hobb-twins`
- *Who:* halflings, about 30; carters from Brackenridge, furious about the grey water. *Home:* lodge with their cousin Quince Hayward when in town.
- *Days:* **Wendelsday** the market; other days on the road.

**P57 Brother Osgood** — `person.brother-osgood`
- *Who:* human; Bishop Anselm's steward (S6). *Home:* the room over the tithe barn when in Silverdell.
- *Days:* **Isoldesday and Gerardsday** at the tithe barn and the mill, counting; other days at Saint's Ford.

**P58 Captain Hale** — `person.captain-hale`
- *Who:* human, about 50; leader of the Grey Company camp. *Home:* his tent at the camp.
- *Days:* morning drill; midday the camp's accounts; evening the fire. *(Story as built.)*

**P59 Sergeant Wilmot Gorse** (new) — `person.wilmot-gorse`
- *Who:* human, 55; the camp's drillmaster (the respec trainer). *Home:* the camp.
- *Ties:* trained Ursel Gill; Hale's oldest sergeant; "thinks he's seen that fiddler's face before".
- *Traits:* loud, exact, secretly sentimental.
- *Days:* drill morning and afternoon; evening the fire; night the gate.
- *Wants:* one more good recruit before he's too old to shout. *Worry:* Hale's camp is owed a month by the town.

**P60 Elsa Reed** — `person.elsa-reed`
- *Who:* human, about 70; Greenwarden, hiding at Reed's Hollow (S5). *Days:* hidden; gathers at dawn; never comes into town while the Ashen are here.

**P61 Nettle Tumblebank** (new) — `person.nettle-tumblebank`
- *Who:* halfling, 36; Wilber's wife; keeps hens and two small children at the cottage by the stables. *Ties:* Wilber; Quince Hayward; Dewberry buys her eggs. *Days:* home, the hens, the market on Wendelsday. *Wants:* to go back to Brackenridge.

**P62 Ned and Bess Thatcher** (new) — `person.ned-thatcher`, `person.bess-thatcher`
- *Who:* human children, 7 and 5. *Days:* the farm and the green; they play Lords and Ladders by the well; **Marasday** letters.

**P63 Nan Grieve** (new, absent) — `person.nan-grieve`
- *Who:* human, 10; Rab and Sela Grieve's daughter, now with her aunt in Merrow. Not in the valley unless the favour `favour.rab-letter` brings her home in [E].

---
## 3. Ask about
**30 people, 4–7 topics each.** IDs are `topic.<person>.<subject>`. Topics with no tag are open from the first meeting. **Unlock tags:** [after-rook] Rook has arrived · [after-debts] the player has heard that Lady Thorne's debts are being sold · [after-powder] the player has followed the powder trail (S1) · [after-m6] the player has been to the Breach · [after-vance] Vance is in town · [friendly] this person is Friendly or better with the player · [saved] the player saved miners in M1.
**Rules kept:** rumours come from "Lore - Rumours and False Trails" and stay rumours; nobody answers a mystery; townsfolk words only.

### Lady Elinor Thorne (`topic.thorne.*`)
- **the blast:** "I sent you down with an order to stop the digging. A day late. I'll carry that; you needn't."
- **the dead:** "Nine. I knew seven of them by name and two by their mothers. That's how small this place was, three years ago."
- **the silver:** "It was supposed to pay for everything. It's going to cost me everything instead, unless someone is very clever or very lucky."
- **the debts** [after-debts]: "Yes, I owe the bank. Yes, someone is buying the paper. No, I am not selling Silverdell to a raven. Is that all?"
- **Blackwood:** "He'll be charming about it. That's the worst of him. He'll mean every kind word."
- **Rook** [after-rook]: "The Ashen are the Archbishop of Stonehaven's dogs, and he is Blackwood's friend. Draw your own line between them; I have."
- **Rowan** [friendly]: "My son. The Ravensmoor campaign. Eighteen." *(She doesn't say more, and the topic closes.)*

### Prudence Eastley (`topic.prudence.*`)
- **the Lady:** "She eats when I stand over her. So I stand over her."
- **the silver plate** [friendly]: "Three pieces gone from the dresser. Nobody comes into this house but family, the dogs and the girl, and the girl's honest." *(Leads to `favour.missing-plate`.)*
- **Jago:** "My sister's boy. Quick hands, quick temper. He'll be a sergeant if he learns to count to ten first."
- **the Diggings:** "Three years ago that hill had sheep on it. Now it has a tavern. I know which I'd rather."

### Sergeant Ada Moss (`topic.ada.*`)
- **the blast:** "I carried four of them up myself. Don't ask me which four."
- **the watch:** "Four guards. Gate, market, lane, night. Pick any two and I'll tell you which two we leave empty."
- **Vane and his captain:** "They're polite, they pay for their drinks, and I'd like them both a long way from here. None of that's a crime."
- **Rook** [after-rook]: "He has the right to question and hold. He doesn't have the right to try anyone here. I've read the law twice this week to make sure."
- **the Grey Company:** "Hale's people keep the road. I'd hire the lot of them if the Lady had the coin. She doesn't."
- **pay** [friendly]: "The Lady's two weeks behind. I paid my lot one week from my own purse. Don't tell her, she'd be ashamed, and she's carrying enough."

### Jago Brightwell (`topic.jago.*`)
- **the blast:** "I was on the gate. The ground jumped. Then the dust." *(He looks away.)*
- **Old Dell:** "Born here. My gran was born here. The Diggings came in three summers and thinks it's the town."
- **Col Beckett:** "Moor accent. Moor friends. I'm just saying someone ought to be watching."
- **the dust** [friendly, after the player has saved miners or spoken for Dace]: "When it came out of the mouth I ran. Away. Two steps, then I turned. Two steps. You're the only one I've told." *(Memory flag; Jago's opinion of the player rises.)*

### Ursel Gill (`topic.ursel.*`)
- **the Grey Company:** "Twelve years with Hale. Left for a roof and steady pay. Got the roof."
- **arm-wrestling:** "Lucky Strike, any evening. I'll go easy. I won't win easy."
- **being a half-orc here:** "People step aside. Then they see the armband and they step back. I'll take it."
- **the Eastmarch** [friendly]: "My sister lives in the Mattock village, on the frontier. Old soldiers' families. I send what I can. This month I couldn't."

### Col Beckett (`topic.col.*`)
- **Ravensmoor:** "Scarsby. Grey stone, wind, sheep. People here say 'moor' like it's a word for 'thief'."
- **the night of the blast:** "Every dog in the town howled at once. Then they all stopped at once. That's the part I can't forget."
- **the Yeadons:** "Sybil makes the best pies on the Rows and nobody buys them because of how she talks. That's the whole story."
- **his brother** [friendly]: "He's in the Duke's Own. He's a soldier, that's all. I haven't written to him since the blast. I don't know what I'd say."

### Father Tobin (`topic.tobin.*`)
- **the blast:** "I buried seven in four days. I've done it before, for other reasons. It doesn't get lighter; you get stronger, or you don't."
- **the sleepers:** "Cold to the touch, breathing slow, not waking. I've tried everything a priest is allowed to try."
- **St. Wendel:** "He went into the earth and came up again. Miners pray to him for the second part."
- **Rook** [after-rook]: "He's honest. That's what frightens me about him."
- **St. Corvin's rites** [after-m6]: "The old rites of the dead talk about doors kept and watches kept. I always read them as poetry. I'm reading them again."
- **the unwritten king** [after-m6, friendly]: "A scholar's phrase. A name struck so hard nobody remembers it. The rhyme the children sing is all most folk have. I'd rather they kept it that way."

### Brother Kell (`topic.kell.*`)
- **the infirmary:** "I hold the bowl and Father holds the hand. I'm learning the bowl."
- **Rook** [after-rook]: "He knows what he believes. Do you know what that's like? I'd like to."
- **Father Tobin:** "He's the kindest man I know. He'd hate that I said so."
- **the Ashen** [after-rook, friendly]: "I've written to them. Don't tell Father. I want to be the kind of person who goes towards the dark, not away."

### Old Hamm (`topic.hamm.*`)
- **the blast:** "The deep gallery was singing the week before. Nobody listens to a one-handed man."
- **Hobb:** "My sister's boy. First silver of the rush was his; his initials are on the beam at the Strike. Now they're on the chapel door too."
- **the lamp room:** "Every lamp out, every lamp back. That was the rule. Nine didn't come back. Their lamps stay on the hooks till their men do."
- **his hand:** "Old lead workings up the hill, before the silver. Roof came down in seventy-two. I got a friend out. I didn't get the other one." *(Unlocks `found.gully-adit` on the map.)*
- **the ring-people** [after-m6]: "My granddad said they put lamps under the hills to keep the dark from walking. He said a lot of things." *(Rumour: never confirmed.)*

### Brunna Ironvein (`topic.brunna.*`)
- **the blast:** "Powder, and nine dead. It was not gas. A Compact mine doesn't have gas."
- **the Compact:** "We dig, we keep the tunnels, we keep our own law under the hill. Above it, we pay the Lady and the Crown and we keep our tempers. Mostly."
- **reopening:** "When I know who did this. When I know nothing else is down there. Not before."
- **Penn** [after-debts]: "The bank's man counts things that aren't his. I've told the Lady so. I'll tell him so, soon."
- **the deep gallery** [after-m6]: "I have dug in stone for a hundred years and I never saw stone like it. I don't want to see it again."
- **Gerta** [friendly]: "She blames me a little. She's right a little. I gave the order to dig that seam."

### Durgan Ironvein (`topic.durgan.*`)
- **the forge:** "Steel for anyone with coin. Better steel for anyone the Compact likes."
- **the graves:** "I made the iron lamp-hooks for the new row. Seven. I'd rather have made seven ploughshares."
- **Pratt** [after-powder]: "I told him a hundred times: no powder within a stone's throw of my fire. Turns out his powder had worse places to go."
- **an apprentice:** "Know any boy who wants to learn real smithing from a dwarf? No? That's the trouble."

### Gerta Stone (`topic.gerta.*`)
- **Brannoc:** "Sixty years we were married. He said, 'Next year we build in stone.' Every year."
- **who's to blame:** "The humans who brought the powder. The bankers who wanted the Lady's paper. The Duke who wanted the bankers. In that order, and all of them."
- **going home:** "Anvilcrag. My sister's there. It costs what I haven't got." *(Leads to `favour.road-home`.)*
- **the cairn:** "Dwarves aren't buried in wood boxes. Stone over stone, and his tag on top. Don't touch it."

### Bodvar Flintwell (`topic.bodvar.*`)
- **the shut mine:** "We check the gate every dawn. The stone's quiet. Too quiet, some say. I say it's stone."
- **Old Hamm:** "That old fool saved my life in seventy-two and won't let me thank him. So I buy his ale and say nothing."
- **Dace** [saved]: "You brought the boy up. The Compact owes you a drink. I owe you more than that."
- **the cold** [friendly, after-m6]: "That morning I put my hand on the gallery wall and it was cold. Cold like winter iron. I sent Coombs down instead of me. Saints keep him." *(Memory flag; the player now knows his secret.)*

### Dace Hollin (`topic.dace.*`, only if saved)
- **the blast:** "I don't remember the noise. I remember the dark after, and your hand."
- **the cold:** "It went past me. Like a door opening in winter. I haven't been warm since."
- **going back down:** "Bodvar says I'll be ready when I'm ready. I don't think he believes it either."
- **thanks:** "If you ever need a pick-man, or a man to stand somewhere and not run, ask me."

### Rafe Cotterill (`topic.rafe.*`)
- **the shut mine:** "No digging, no pay. The bank still wants its money at Leaffall. Explain that one."
- **the Yeadons:** "Moor folk taking our carting. Just saying."
- **the loan:** "Two crowns for boots and tools. Two and four back. The four's a 'gift'. Some gift."
- **the Lucky Strike:** "Barnaby's ale is bad and his tab is good. That's all a man needs this month."

### Jennet Carrow (`topic.jennet.*`)
- **her son:** "Seventeen. Asleep and cold, and nobody can wake him. You say you can help? Then help." *(S3 lead.)*
- **Hettie Larch:** "There's room for one at that washing stone, and I was there first."
- **the chapel:** "The lay sister sits with me. She doesn't talk. That's a kindness, and she knows it."
- **after the cure:** "He woke up and asked for me. For me. Anything you need washed, ever, it's free."

### Hester Coombs (`topic.hester.*`)
- **Jory:** "He was the foreman. He'd have gone down first and come up last. He did go down first."
- **who did it:** "Someone lit something. Someone paid for it. I want both names. I'll be civil till I have them." *(C2 context.)*
- **Pip:** "He doesn't laugh. He collects stones. Every stone on the hill, I think."
- **the house:** "It's the Compact's house. Brunna says stay as long as I like. The next foreman won't like it as long as that."

### Lettice Ashworth (`topic.lettice.*`)
- **Will and Tam:** "Will was the careful one. Tam made him laugh in church. They went down together; that's something."
- **the stones:** "Wood rots. I want their names in stone, where Old Dell can read them in a hundred years." *(Leads to the memorial.)*
- **Penn's man** [after-debts]: "He came to ask if the cottage was pledged. I told him it was pledged to God and closed the door."
- **Faith Thatcher:** "She brings bread. I don't eat it. She brings more."

### Rab Grieve (`topic.rab.*`)
- **Sela:** "Best hewer on the shift. Better than me at everything but driving a cart."
- **Nan:** "My girl's with her aunt in Merrow. She writes. I can't read it. Felix reads it to me." *(Leads to `favour.rab-letter`.)*
- **cards:** "Humphrey plays fair till you're winning. Then he plays the fiddle."
- **drink:** "I'm not drunk. I'm grieving at speed."

### Barnaby Crook (`topic.barnaby.*`)
- **the Strike:** "Stew, beds, ale and fiddle. Rules on the board. Rule four's the one that matters."
- **the town:** "Ask me anything. Everything said in this town gets said in my house by midnight."
- **tabs:** "I've got half the Diggings in my book. When the mine opens, I'm rich. If it doesn't, I'm a very well-liked man."
- **the raven men:** "Sir Garrick tips well and talks less. His captain doesn't tip at all. Make of it what you like."
- **rumours:** draws one at random from "Lore - Silverdell Life" (rumours 1–7, 10–12; 8–9 only [after-m6]).

### Humphrey Raine (`topic.humphrey.*`)
- **music:** "Requests are a penny. Silence is two."
- **cards:** "I never cheat. I just remember better than other people."
- **where he's from:** "Here and there. Mostly there." *(He changes the subject.)*
- **the Second Foot** [friendly, or if Vettel's crew has been dealt with]: "Drummer. Turned off with three quarters owed, like the rest. I play for my supper now. Sounds nicer."

### Nell Hesketh (`topic.nell.*`)
- **the shop:** "Rope, lamps, gloves, everything you need and two things you don't."
- **prices:** "Bread's gone from one penny to two since the mine shut. Flour comes up from Merrow and the carters want paying."
- **Barnaby:** "Thirty years of friendship, and he still owes me for candles."
- **Penn** [after-debts]: "I owe the bank for my stock. So does everyone. That's how banks make towns."

### Master Ludo Brack (`topic.brack.*`)
- **the silver:** "It's a good vein. A very good vein. I shouldn't say how good."
- **the scales:** "St. Isolde watches my scales. And Edda Orefast, every Wendelsday."
- **Penn** [after-debts]: "Somebody's buying up her debts. Cheap. I shouldn't have told you that."
- **the shares:** "One for the Crown, four for the Compact, five for the Lady. The Church says one for them. The Lady says 'on grain'. I just weigh."

### Fennick (`topic.fennick.*`)
- **alchemy:** "Elixirs, bombs, mutagens, honest prices, no refunds."
- **Fenwick Tully:** "Fen-NICK. Alchemist. Not a charm-seller. People confuse us twice a day. I've started charging for it."
- **Pratt** [after-powder]: "Pratt sells powder by licence. Mostly."
- **the Ashen** [after-rook]: "He asked what a bomb was for. I said 'rats'. He wrote it down."

### Hettie Larch (`topic.hettie.*`)
- **gossip:** "A penny a story. Two for a true one."
- **Sir Garrick:** "Clean linen, lace on the cuffs. Washes the cuffs twice. A man who washes his cuffs twice has been somewhere."
- **Jennet Carrow:** "She can have the washing stone when she can lift a sheet that wet."
- **the town:** "Everything that happens here comes through my tubs in the end. Mud, wine, ink, blood. I don't ask."

### Sybil Yeadon (`topic.sybil.*`)
- **the market:** "Turnips, leeks, apples, mutton pies. The pies are the best on the Rows and nobody buys them because I'm from the moor."
- **Ravensmoor:** "Wethercote. Sheep, rain, the chapel of St. Gerard. We came for work. We're still waiting for the work."
- **the blast:** "Folk look at me now like I lit it. I sell pies."
- **Col Beckett:** "A good lad. He eats our pies and pays for them. That makes him a hero in this town."

### Lark (`topic.lark.*`)
- **errands:** "A penny a message. Two if it's up the hill. Three if it's to the camp and it's raining."
- **the town:** "I know every back way in the Diggings. Every one. Want to know how many? A penny."
- **the night of the blast:** "All the dogs. Then something cold went down the lane, and it wasn't anyone."
- **her den** [friendly]: "I've got a place. In the wood. Nobody knows. You can see it if you swear on the Shield." *(Unlocks `found.lark-den`.)*

### Goodwife Agna Pike (`topic.pike.*`)
- **remedies:** "Willow for pain, feverfew for the head, honey for most things. Bring me what grows and I'll tell you what it's for."
- **the sleepers:** "The old folk of the woods know a cold sleep when they see one. That's all I'll say inside these walls."
- **the Ashen** [after-rook]: "The inquisitor has been to look at my herbs. He found herbs."
- **Elsa Reed** [after S5 begins]: "If I knew where a frightened old woman was, would I tell a stranger?" *(Never gives her away; S5 handles it.)*
- **elves:** "I came out of the deep woods a long time ago. The woods haven't forgiven me and the town hasn't noticed."

### Will Thatcher (`topic.will.*`)
- **the tithe barn:** "Our grandfathers built it. The Bishop says a paper from 604 makes it his. I say paper burns."
- **the grey water:** "The bottom field floods grey every wet week. The barley comes up tasting of tin."
- **the Diggings:** "They pay well for butter. They pay well for everything. Then they leave."
- **Brother Osgood:** "Counts my sheaves like they're his. Smiles while he does it."

### Nicolas Coldwell (`topic.nicolas.*`)
- **the mill:** "Grit in the race, grit in the stones, grit in the flour. Silver's made everyone rich but the miller."
- **the tithe:** "The Church takes a toll off every sack. I pay it. I don't have to like it."
- **the old days:** "Sixty geese on that green, and a fiddler on Mara's Wells. Now there's three fiddlers and no geese."
- **the price of bread:** "I mill what I'm brought. If the carts don't come up from Merrow, nobody eats. That's the whole of economics."

---
## 4. Favours (errands)
**20 small personal requests**, a few minutes each, no combat unless noted. Each sets a memory flag on the giver (`mem.<person>.<favour>-kind` or `-selfish`). Checks and rewards: `docs/world/dell-valley-numbers.md`.

1. **The lucky stone** — `favour.lucky-stone`. *Giver:* Pip Coombs. *Ask:* find his father's lucky stone, a grey pebble with a white band, lost on the miners' path the week before the blast. *Leads:* the miners' path and spoil heaps (Perception); Fenwick Tully has picked up a banded pebble and is selling it as "a ring-people charm". *Kind:* buy or talk it back and give it to Pip; he tells his mother, and Hester thanks the player at her door. *Selfish:* sell it to Tully yourself, or keep it. *Reward:* a few pennies from Hester (she insists); Hester and Pip's memory; Pip laughs once on the green.
2. **The missing plate** — `favour.missing-plate`. *Giver:* Prudence Eastley [friendly]. *Ask:* find out who is taking silver from the manor dresser. *Leads:* the kitchen girl (innocent), then Felix Brindle, who admits he carries "the Lady's parcels" to a Merrow silversmith. *Kind:* tell Prudence it's accounted for and say no more; or tell the Lady privately that Prudence is worried (she sits down with Prudence that evening). *Selfish:* tell Prudence the truth loudly in the kitchen, or let the town know the Lady is selling her husband's plate. *Reward:* Prudence's trust (a meal at the manor kitchen any time); Lady Thorne's memory.
3. **The road home** — `favour.road-home`. *Giver:* Gerta Stone. *Ask:* she won't ask the Compact for her fare to Anvilcrag; she asks the player to find out "if a carter goes that way". *Leads:* Edda Orefast (a Compact ore wagon goes to Anvilcrag when the mine reopens); Brunna (the widows' fund could pay, if someone asks without shaming Gerta). *Kind:* ask Brunna quietly and arrange it as "the Compact's custom"; Gerta leaves in [E] with a nod to the player. *Selfish:* take the fare from Brunna and keep it. *Reward:* Compact standing; Gerta's memory; she leaves Brannoc's small pick for the player.
4. **A letter from Merrow** — `favour.rab-letter`. *Giver:* Rab Grieve. *Ask:* read him his daughter Nan's letter (Felix is away), and write his reply. *Leads:* the letter (`examine.nan-letter`: "Aunt says I may come home when you are well. Are you well? I have learned to make butter"). *Kind:* read it as written; write what he says, and that he is well, and help him stop drinking for a week (the Lucky Strike sees him sober). *Selfish:* charge him a shilling, or write it carelessly. *Reward:* Rab's memory; in [E] **Nan comes home** if the player was kind and Rab stayed sober (`flag.nan-home`).
5. **Stone, not wood** — `favour.lettice-stones`. *Giver:* Lettice Ashworth. *Ask:* carry her sons' last wages (sewn in a pillow) to Durgan, who knows a mason in Merrow, so the boys' names can be cut in stone. *Kind:* deliver every coin; the names appear on the memorial at its next stage. *Selfish:* keep some of it (Durgan counts it, and the town hears). *Reward:* the boys' names on the memorial; Lettice eats bread at Faith Thatcher's table for the first time since the blast.
6. **One stone, two washerwomen** — `favour.washing-stone`. *Givers:* Hettie Larch and Jennet Carrow (whoever the player meets first asks). *Ask:* settle who gets the clean washing stone at the Clearspring. *Leads:* the washing place; a second flat stone upstream half-buried in silt. *Kind:* clear the second stone (Athletics) or agree mornings and afternoons (Diplomacy); both wash, both grumble. *Selfish:* take a penny from one to rule for her. *Reward:* free washing (a "clean clothes" look, no rules effect); both women's memory.
7. **A letter to Ravenhold** — `favour.col-letter`. *Giver:* Col Beckett [friendly]. *Ask:* put his letter to his brother in the Duke's Own into Felix Brindle's bag without anyone seeing; "Jago would read it on the street." *Kind:* deliver it. *Selfish:* show it to Jago Brightwell (it says only "Are you safe? Ma is well. I'm sorry about the war"). *Reward:* Col's trust; if exposed, Jago is ashamed and apologises to Col in [E].
8. **The pawned spear** — `favour.ursel-spear`. *Giver:* Ursel Gill. *Ask:* none; the player learns at Tarrow's that she pawned her old Grey Company spear to send money to her sister. *Kind:* redeem it (Tarrow's price) and give it back; she hangs it in the watch-house. *Selfish:* buy it and keep or resell it. *Reward:* Ursel's memory; Grey Company standing (Gorse hears).
9. **An apprentice for the forge** — `favour.durgan-apprentice`. *Giver:* Durgan Ironvein. *Ask:* find a likely apprentice. *Leads:* Orrin Shaw (wants the Grey Company, not the forge); Pip (too young); **Lark** (says no, then asks how much he pays). *Kind:* bring Lark and speak for her (Diplomacy with Durgan); in [E] Lark sleeps in the smithy loft and has a coat. *Selfish:* tell Durgan no human will work for a dwarf. *Reward:* Durgan's discount; Lark's memory.
10. **Trout for the pot** — `favour.dewberry-trout`. *Giver:* Dewberry Goodbody. *Ask:* three trout from the clean Silverrun above the mine. *Kind:* bring clean fish; trout appears on the Lucky Strike's board. *Selfish:* bring fish from below the mine (the grey stretch); Barnaby's customers are sick for a day, and Dewberry never trusts the player again. *Reward:* free meals for a week ("well fed").
11. **Grey water in the orchard** — `favour.quince-ditch`. *Giver:* Quince Hayward. *Ask:* dig a short ditch to take the grey flood off his lowest row (Athletics, or Crafting to set the stakes). *Kind:* do it for nothing or for cider. *Selfish:* charge him by the yard. *Reward:* a jug of cider (a meal item); the Haywards' memory; the Hobb twins speak better of the player.
12. **Who opens the sluice?** — `favour.mill-sluice`. *Giver:* Nicolas Coldwell. *Ask:* someone opens his race sluice at night and the wheel runs dry by morning. *Leads:* a night watch at the mill: Pip, Poppy and Lark, floating bark boats down the empty race. *Kind:* send them home with a warning and tell the miller "a fox". *Selfish:* march them to Ada Moss (they're put to chores; their families remember). *Reward:* a sack of flour or a few pennies; the children's memory.
13. **Lamps for the dead** — `favour.hamm-lamps`. *Giver:* Old Hamm. *Ask:* on **Corvin's Night** (or any night if it doesn't fall in play), take the lamp-room key from Bodvar, clean the nine lamps of the dead and light them on their hooks. *Kind:* do it; the town sees nine lamps burning by the gate (a town-wide bark set). *Selfish:* take a lamp and sell it to Jem Tarrow (the town finds out; Hamm doesn't speak to the player again). *Reward:* Compact standing; Old Hamm gives the player his old lamp-room tally (`item.curio-lamp-tally`).
14. **The weights** — `favour.brack-weights`. *Giver:* Ludo Brack. *Ask:* carry his brass weights to Edda Orefast for her weekly check; he daren't leave the Assay House "while certain people are counting things". *Kind:* deliver them honestly. *Selfish:* "lose" one, or let Penn's clerk see them. *Reward:* a few pennies; Brack's memory (he tells the player one more thing than he should).
15. **Moor pies** — `favour.sybil-pies`. *Giver:* Sybil Yeadon. *Ask:* nobody buys her pies since the blast. *Leads:* get someone respected to be seen eating one (Barnaby, Ada Moss, Lady Thorne, or the player's own party in the Market Rows). *Kind:* do it; her stall is busy by Wendelsday. *Selfish:* say loudly that you've heard the pies make people sick. *Reward:* pies at half price; the Yeadons' memory; Col Beckett's.
16. **Four shillings** — `favour.rafe-loan`. *Giver:* Rafe Cotterill. *Ask:* speak to Osric Penn for a month's delay on his loan. *Leads:* Penn (Diplomacy; easier [after-debts] if the player has leverage). *Kind:* win the delay or pay the four shillings yourself. *Selfish:* tell Penn where Rafe keeps his savings (in his boot). *Reward:* Rafe's memory; miners' standing.
17. **The clause** — `favour.wat-clause`. *Giver:* Wat Cobb. *Ask:* read the loan clause he can't ("the security of the yard"). *Leads:* the paper (Society): if he misses one payment, the bank may take the stables. *Kind:* tell him plainly and how to keep it (pay a little early; ask Nell, who managed the same). *Selfish:* tell him it's nothing. *Reward:* free stabling and cart hire; Wat's memory.
18. **A coat for Lark** — `favour.lark-coat`. *Giver:* Lark (she won't ask; Dewberry mentions it). *Ask:* Lark needs a coat before Frostfall. *Kind:* buy one at Hesketh's or ask Dorcas Heron to cut one down (she does it for the cloth). *Selfish:* promise and don't. *Reward:* Lark runs messages free for the player; Lark's memory; she shows the player her den.
19. **Kell's letter** — `favour.kell-letter`. *Giver:* Brother Kell [after-rook, friendly]. *Ask:* put his letter to the Ash House into Felix's bag without Father Tobin knowing. *Kind (to Kell):* post it. *Kind (to Tobin):* tell Tobin, who talks to Kell gently that night. *Selfish:* read it and laugh at it. *Reward:* Kell's or Tobin's memory; the release-2 flags in the numbers doc.
20. **Where have I seen that face?** — `favour.gorse-face`. *Giver:* Sergeant Wilmot Gorse. *Ask:* find out why the Lucky Strike's fiddler looks familiar. *Leads:* Humphrey Raine (his Second Foot secret, [friendly]); Barnaby ("he plays well and he's paid for"). *Kind:* bring the two old soldiers together at the camp fire; they drink to "the ones under the grass" and Humphrey plays for the camp on Hildesday. *Selfish:* tell the camp he was a Raven drummer; he's turned out of the Strike and leaves the valley. *Reward:* Grey Company standing; Humphrey's song `song.long-winter` unlocks at the camp.

---

## 5. Found stories
**10 stories, no quest marker, found by looking.** Each lists what is placed, the text, and what it ties to. IDs `found.*`; readable texts `book.*` (Library rules).

1. **The overturned cart** — `found.overturned-cart`, on the road south below the milestone. *Placed:* a flour cart in the ditch, a broken axle, split sacks, a spilled crate of salt; hoofprints leading away; a letter under the seat (`book.merrow-miller-letter`):
   > Nicolas, here are your eight sacks and the salt you asked for. Price is up a penny a sack: the carters want paying for the Gorge road, and they want paying more since Banners were seen at the Burnt Mill. Tell your Lady the vale's bread is going to cost what silver does, if her mine stays shut.
   > Your cousin at the Merrow mill
   *Ties:* bread prices (`topic.nell.prices`); the Burnt Mill (S4). Bringing the salt to Nicolas Coldwell pays a few pennies and his memory.
2. **The snare line** — `found.snare-line`, in the Dellwood. *Placed:* a line of rabbit snares on a holloway leading to a hidden lean-to with a cold fire, rabbit skins pegged out, and a miner's brass tag on a nail: **R. COTTERILL**. *Ties:* idle miners poaching the Lady's rabbits to eat. *Choice:* report it to Ada Moss (poaching on the Lady's land: a fine he can't pay) or leave it; or tell Rafe the watch walks that way on Corvinsday. Memory flag on Rafe.
3. **Lark's den** — `found.lark-den`, under a fallen beech at the wood's edge (open only after `topic.lark.her-den` or `favour.lark-coat`). *Placed:* a hollow lined with sacking; a cracked mirror, a "lucky silver charm" (Fenwick Tully's), three hoarded apples, a candle stub, and a page of letters (`book.lark-letters`):
   > A B C D E F G H I K L M N O P
   > LARK. LARK. LARK.
   > THINGS I KNOW: the back way to the Strike, the hole in the stable wall, where Pratt hides his key, that Hamm cries on Corvinsday, that the elf clerk is nice
   *Ties:* Caelith teaching her letters; `where Pratt hides his key` makes S1's back-door entry easier (numbers doc). Taking anything from the den sets `mem.lark.den-robbed`, and she never trusts the player again.
4. **The Hoar Stone** — `found.hoar-stone`, in its Dellwood clearing. *Placed:* the leaning grey stone, worn smooth on one side by hands; at its foot apples, a crust, a knotted twig with its ends loose, a strip of black armband cloth, and a ribbon stitched with words (`examine.hoar-ribbon`: **for the men under the hill**). *Ties:* the old faith in a Church town; "Lore - Rumours and False Trails" no. 12 (people say the stones are Elder: they aren't; it's human-made and old). Leaving an offering gives a small Greenwarden standing; Brother Kell [after-rook] disapproves if he hears.
5. **The gully adit** — `found.gully-adit`, the fallen-in old lead working on the mine hill. *Placed:* the boarded mouth, one board long gone; a short crawl to a wall of fallen rock; a slate tucked in a crack in the props, scratched with a nail (`book.copley-slate`):
   > Roof down. Hamm got Bodvar out. Hamm's hurt. My leg is under it.
   > Lamp's low. They'll be digging. I'll wait.
   > Tell Ma I wasn't afraid. Bit afraid.
   > S. Copley. Leaffall 772.
   *Ties:* Old Hamm's hand; Bodvar's debt; "years before the blast", plain lead workings, nothing Elder. Bringing the slate to Old Hamm: he reads it twice and asks the player to give it to Father Tobin for the chapel. Teen: the death is implied by the date and the stone, never shown.
6. **The Banner lookout** — `found.banner-lookout`, a hide on the hill above the road south, among gorse. *Placed:* a flattened hollow, a cold fire, a strip of cut banner as a groundsheet, and a tally chalked on a slate (`book.lookout-tally`):
   > WATCH THE ROAD. COUNT CARTS. Lady's cart ‖ · dwarf ore wagon ‖‖ · powder cart Wendelsday NO GUARD · Grey Coy patrol dawn & dusk · nothing at night
   *Ties:* Vettel's crew watched the valley before the blast (not proof of who paid them; no proof strength). Tobs, if present: "We sat up here a week. Nobody looked up once."
7. **First shift** — `found.first-shift-beech`, a big beech by the miners' path. *Placed:* old carved letters in the bark, grown wide with the years: **J.C. · B.F. · SHIFT ONE · SUMMER 809** and a carved pick. *Ties:* Jory Coombs and Bodvar Flintwell, friends since the first shift of the rush. Showing it to Bodvar (after `topic.bodvar.the-cold`) gives one quiet line: "He cut it. I held the lamp." To Hester: she asks the player to show Pip.
8. **The lost dog** — `found.lost-dog`. *Placed:* Old Hamm by the Silverrun at dusk, calling "Tinker!"; Hobb Merriweather's brown terrier, missing since the blast, is found lying by the shut mine gate, where she has waited every night. *Choice:* bring her back to Hamm (she won't leave the gate until Hamm comes; walking him up there is the favour) or leave her. *Ties:* the FF-6 stray dog: after this, Tinker follows the player for a day, then settles on Hamm's step.
9. **The fox's earth** — `found.fox-earth`, a sandy bank in the Dellwood. *Placed:* a fox earth with goose feathers and a white wing at its mouth. *Ties:* Old Dell's missing geese (barks blame Lark and the Diggings children); telling Quince Hayward or Nicolas Coldwell clears the children (`mem.dell.geese-cleared`).
10. **The surveyor's stakes** — `found.survey-stakes`, in Old Dell's strips and the orchard. *Placed:* new stakes with paper tags tied on, each marked in neat ink (`examine.survey-tag`): **LOT 14 · THORNE · ORCHARD & STRIPS · FOR VALUATION · O.P.** *Ties:* Osric Penn (or his clerk) has been valuing the Lady's pledged lands (S2; [after-debts] the player recognises the initials). Showing a tag to Will Thatcher brings a crowd of Old Dell farmers to the counting-house door (a short scene); showing it to Lady Thorne: "So he's measuring for the coffin. Good. Now I know." The stakes vanish in [E-thorne] and stay in [E-blackwood].

---
## 6. Barks and talk

### 6a. Ambient lines (80)
IDs `bark.dell.001`–`080`. Each is heard once per day at most; conditions in brackets. They add to the approved street chatter in "Lore - Silverdell Life".

**Anywhere, any stage**
1. "Mind the plank walk. Wet leaves, slick as soap."
2. "Bread's two pennies now. Two!"
3. "Wendel's Day bunting's still up. Nobody's had the heart to take it down."
4. "Geese gone again. Fox, or one of those Diggings brats."
5. "Haws thick on the hedges. Hard winter, my mother would say."
6. "If the mine stays shut till Frostfall, half the Tent Field walks to Merrow."
7. "The Lady walked up to the gate again. Same hour every day."
8. "Smoke from the charcoal hearths. Dry week coming."
9. "Somebody's been at the orchard windfalls. Somebody small."
10. "The fiddler's playing the slow one again. Somebody must have tipped him to."
11. "Saints keep the two still under the hill."
12. "I counted forty carts last month. This month, eleven."

**Old Dell**
13. "Three years ago you could hear the mill from the green. Now you hear the Diggings."
14. "Grey in the race again. Coldwell's cursing his stones."
15. "Thatcher's at the manor again about the tithe barn. Isoldesday, so it must be."
16. "The Bishop's man was counting sheaves. Counting them, like they're his."
17. "Pike's door is open. Must be Marasday."
18. "Mind the geese. They've opinions."

**The Diggings**
19. "Plank walk's sinking on the left. Walk on the right."
20. "Tarrow's got a new barred window. What's he keeping in, I wonder."
21. "Penn's lamp burns all night. Counting what isn't his."
22. "Raven men at the Strike again. Polite as priests."
23. "Two strangers in the Tent Field last night. Gone by morning."
24. "Fennick blew his own eyebrows off again. Smelled it from the Rows."
25. "The pie woman's from the moor. Just saying." (Sybil's stall nearby; after `favour.sybil-pies` kind: "Moor pie, aye. Best on the Rows, I'll give her that.")

**The mine gate and lamp room**
26. "No digging till the guild says. Not one pick."
27. "Nine lamps on the hooks. Nobody'll touch them."
28. "Stone's quiet this morning. Too quiet, Bodvar says."
29. "I put my hand on the gate yesterday. Cold, it was. Cold as a well."
30. "When it opens I'm first down. Somebody has to be."

**The chapel and the graveyard**
31. "Another bad night in the infirmary. You could hear it from the green."
32. "Lettice was at the boys' graves before the bell. Before it!"
33. "Gerta built the cairn higher. One stone every morning."
34. "Six markers of wood. The Compact says stone by Darkening."
35. (graveyard, softly) "Saints keep you." *(only from mourners; music is silent here)*

**The washing place and the Silverrun**
36. "Clearspring's low. Too many hands in one little brook."
37. "Don't wash below the bridge. You'll come out greyer than you went in."
38. "Heron's back on the clean stretch. Means the trout are."

**The road south and the fields**
39. "Grey Company patrol came by at dawn. Regular as a bell."
40. "That milestone's older than the Empire, my gran said. Older than the hacking too."
41. "Leave a penny at Gerard's post. Take one if you need it. That's the rule."
42. "Crows on the stubble. Get away with you!"

**By stage**
43. [A] "They say the survivor's been asleep three days in the chapel. Three days!"
44. [A] "Black armbands, all of us. Dorcas wouldn't take a penny for them."
45. [A] "Who'd put powder down a Compact mine? Who'd dare?"
46. [B] "The Ashen are in town. Keep your herbs out of sight."
47. [B] "He looked at my hands. Just looked. Then he wrote something."
48. [B] "Grey coat with a red border. I'd know it in the dark."
49. [B] "Pike's taken her herbs in off the eaves. First time in my life."
50. [C] "A Collegium magister, up at the gate. Asking about the stone, not the men."
51. [C] "They're going down. Into the mine. Saints keep them."
52. [C] "Somebody came up out of the hill with proof. Proof of what, nobody's saying."
53. [D] "The Grey Company's in the square. Haven't seen that since the war."
54. [D] "The Bishop's here, and a bank man from Avonmere. It's tonight, or tomorrow."
55. [D] "Bar your door. There'll be men about tonight who aren't ours."
56. [E-thorne] "The Lady's still the Lady. Drink to that."
57. [E-church] "Church paper on the Lady's land now. Better than ravens, I suppose."
58. [E-bank] "The bank holds it all now. Nothing changes but the name on the door."
59. [E-blackwood] "Raven silver in every purse and nobody looking anyone in the eye."
60. [E-blackwood] "Sir Garrick's men walk the street like they own it. They do, now."

**Weather, time and days**
61. [rain] "Rain again. The Diggings'll be a river by noon."
62. [rain] "Shut that shutter, it's coming in sideways."
63. [night] "Lamp's out on the lane. Somebody light it, saints' sake."
64. [night] "Go home. Nothing good walks Shack Lane after the bell."
65. [Hildesday] "Chapel first, then the Strike. That's the proper order."
66. [Wendelsday] "Market day and no wages. Looking's free."
67. [Wendelsday] "Miners' day off, and no work to be off from."
68. [Corvins-Night] "A lamp in every window tonight. Every one."
69. [Corvins-Night] "Nine lamps lit up at the gate. Nine." *(only if `favour.hamm-lamps` was done kindly)*

**Reactions to the party**
70. [rep+] "There's the one who brought the men up. Morning to you."
71. [rep+] "Lady's lucky to have you. We all are."
72. [rep-] "Keep walking."
73. [rep-] "Hand on your purse when that lot passes."
74. [blackwood] *(spits at the player's feet)* "Raven's coin. Hope it keeps you warm."
75. [mark] *(crosses themself and steps aside)* "Saints keep me."
76. [mark] "Did you see the hand? Don't look. Don't look."
77. [gloves] "Gloves indoors again. Who wears gloves indoors?"
78. [thief] "That's the one. Watch your stall."
79. [saved] "My cousin came up because of you. I don't forget."
80. [saved, Dace alive] "Dace Hollin's walking about. Walking! Because of you."

### 6b. Two-person exchanges (11)
IDs `talk.*`. Played when both people are near each other and the party is close enough to overhear. Each runs once.

1. **At the washing stone** — `talk.hettie-jennet`
   - **Hettie:** "That's my stone, Jennet Carrow."
   - **Jennet:** "It's St. Mara's stone and I was here at dawn."
   - **Hettie:** "Dawn! I was here before the bell."
   - **Jennet:** "Then you were here before your own good sense."
   - **Hettie:** *(beat)* "...How's your boy?"
   - **Jennet:** "Asleep. Still." *(They wash side by side in silence.)*
2. **The tab** — `talk.rab-barnaby`
   - **Rab:** "Put it on the slate, Barnaby."
   - **Barnaby:** "The slate's full, Rab. I've started a second slate."
   - **Rab:** "Then put it on the second one."
   - **Barnaby:** "...Rule four. First cup's for the ones under the grass." *(He pours it.)* "Drink it slow. It's Sela's."
3. **On the gate** — `talk.jago-col`
   - **Jago:** "Your moor friends sold a lot of pies to the raven men this week."
   - **Col:** "They sold pies to you, too. I watched you eat two."
   - **Jago:** "That's different."
   - **Col:** "How?"
   - **Jago:** "...I paid."
4. **Counting sheaves** — `talk.will-osgood` (Isoldesday or Gerardsday)
   - **Osgood:** "Thirty-one sheaves on the north strip, Master Thatcher. The tithe is three."
   - **Will:** "Thirty. One's for the gleaners. It always has been."
   - **Osgood:** "The grant of 604 doesn't mention gleaners."
   - **Will:** "Then the grant of 604 never went hungry." *(Osgood smiles and writes it down.)*
5. **Thanks refused** — `talk.hamm-bodvar` (the Lucky Strike, evening)
   - **Bodvar:** *(sets down an ale)* "For you."
   - **Hamm:** "Don't."
   - **Bodvar:** "It's an ale, Hamm."
   - **Hamm:** "It's forty years of ale. Sit down and drink your own."
   - *(They sit. Neither speaks. Both drink.)*
6. **Playing miners** — `talk.pip-poppy` (the green)
   - **Poppy:** "You be the foreman. I'll be the dwarf."
   - **Pip:** "I don't want to be the foreman."
   - **Poppy:** "Then I'll be the foreman and you be the lamp."
   - **Pip:** "...All right. I'll be the lamp. Lamps come back up."
7. **What's in a name** — `talk.fennick-tully` (the Market Rows)
   - **Tully:** "Lucky charms! Silver for luck! Ask for Fennick!"
   - **Fennick:** "You are not Fennick."
   - **Tully:** "They don't know that."
   - **Fennick:** "I am going to make a bomb that only goes off near you."
   - **Tully:** "Lucky charm for the gentleman? Protects against bombs."
8. **Cake and parcels** — `talk.prudence-felix` (the manor gate)
   - **Prudence:** "Cake. And this for Merrow. Don't drop it, don't open it, don't tell me what's in it."
   - **Felix:** "I never do."
   - **Prudence:** "I know. That's why you get the cake." *(She watches him go, frowning at the parcel.)*
9. **The pegs** — `talk.gerta-edda` (the guildhall)
   - **Gerta:** "You left two tags on the board."
   - **Edda:** "Two men are still on shift."
   - **Gerta:** "They're dead, Edda."
   - **Edda:** "Then they can come and take their own tags down."
   - **Gerta:** *(after a while)* "...Leave Brannoc's hook empty. He'd hate the fuss."
10. **Moor pies** — `talk.sybil-dewberry` (the Market Rows, dawn)
    - **Dewberry:** "Six of the mutton and the leeks. Same as yesterday."
    - **Sybil:** "You're the only one buying, you know that?"
    - **Dewberry:** "Then I'm the only one with any sense. And put a turnip in for the cat."
    - **Sybil:** "You haven't got a cat."
    - **Dewberry:** "Put it in anyway."
11. **Pay day** — `talk.ada-ursel` (the watch-house, evening)
    - **Ursel:** "There's an extra week in my purse, Sergeant."
    - **Ada:** "Miscounted, I expect."
    - **Ursel:** "You can't count that badly."
    - **Ada:** "Then I can't count at all. Go and eat."

### 6c. Companion lines (40)
IDs `bark.wren.*`, `bark.tobs.*`, `bark.vance.*`. Spoken when the companion first comes near the place or joins the activity; each once.

**Wren Ashby (14)**
1. *(the graveyard, the fresh row)* "Wood markers. They'll be stone by spring if the Lady has her way. Ours never were."
2. *(the graveyard, by the lychgate)* "I carry a rubbing of a stone like this. Forty-one names. I read it when I can't sleep."
3. *(the list of the dead)* "Will and Tam. Brothers. Somebody's whole house on one line."
4. *(the dice table)* "Dice. No. I'll hold the coats."
5. *(the dice table, if the player wins big)* "Now buy everyone a drink, before someone decides you cheated."
6. *(the Grey Company camp)* "Home, for a while. Gorse still shouts the same three words."
7. *(the spears by the camp gate)* "Every spear in that rack has a name scratched on the shaft. Mine's the fourth from the left. Was."
8. *(St. Aldric's niche or any oath shrine)* "By the Shield. You don't say it unless you mean to die keeping it."
9. *(the milestone)* "They hacked the stag's head off the stones on the road past Lowmere too. Same summer."
10. *(the Tent Field)* "Children in tents, Leaffall coming. Somebody should be ashamed. I'll settle for somebody being useful."
11. *(the surveyor's house, Vane's)* "Raven's nest. Walk past it slowly. Let them watch."
12. *(the washing place)* "My mother washed at a stream like this. I don't remember her face. I remember her hands."
13. *(the Banner lookout)* "They sat up here and counted carts while people slept. Soldiers' work, gone sour."
14. *(the Hoar Stone)* "Old stone. Older than the saints, my grandmother said. She left it apples too."

**Tobs Underhill (14)**
1. *(the Diggings)* "Back way's behind the Strike's woodpile. Not that I'd know."
2. *(the dice table)* "Dice! Finally, a church I understand."
3. *(the dice table, if the player cheats and is caught)* "Rule one of cheating: be shorter than everyone. You've failed rule one."
4. *(Tarrow's pawnshop)* "Jem buys anything. Jem sells anything. Jem asks nothing. That's three good reasons to keep your purse shut."
5. *(the Tent Field)* "I slept here my first week. Third tent from the latrine. Don't ask how I chose."
6. *(the Banner lookout)* "We sat up here a week. Nobody looked up once." *(Quietly.)* "Nobody ever does."
7. *(the list of the dead)* *(he touches the brass tag in his pocket and says nothing)*
8. *(Old Hamm's cottage)* "Hamm's nephew was Hobb. Good miner. Bad singer. I'm going to keep walking now."
9. *(the lamp room)* "Nine lamps. Don't count them out loud. Please."
10. *(the Lucky Strike, the beam)* "First silver buys the round. Hobb's round. I drank it."
11. *(the Hoar Stone)* "Halflings leave bread at stones like this. Just in case. Just in case of what, nobody says."
12. *(the shrine of St. Gerard)* "Leave a penny, take a penny. I've only ever done one of those. Today I'll do the other."
13. *(Shack Lane, night)* "Don't walk the middle of the lane. Walk the edge, where the shadows are on your side."
14. *(the counting-house)* "Glass windows. In the Diggings. That's not a bank, that's a boast."

**Magister Aurelian Vance (12)**
1. *(the mine hill)* "The gate's shut on the most interesting hole in the Empire. A tragedy of priorities."
2. *(the old lead workings)* "Ordinary tunnels, ordinary rot. How restful."
3. *(the tailings ponds)* "Crushed rock and water. No birds. The Collegium would call it 'instructive'."
4. *(the Hoar Stone)* "Human work. Crude, old, sincere. Nothing of the other kind of stone about it, if that's what you were wondering."
5. *(the chapel)* "Father Tobin keeps the old rites well. Better than he knows, perhaps."
6. *(the list of the dead)* "Nine. I'll remember the number. I'm sorry; I'm not good at names."
7. *(the Assay House)* "Brack weighs silver beautifully and secrets terribly."
8. *(Pike's Remedies)* "An elf herbalist in a boom town. There's a paper in that, and she'd never let me write it."
9. *(the dice table)* "Probability is a cruel saint. I'll watch."
10. *(the shrine of St. Isolde at the Assay House)* "The patron of scholars and judges. I find her very reasonable."
11. *(the lamp room)* "They keep the lamps of the dead burning, or at least hanging. A watch kept. Interesting instinct."
12. *(the Lucky Strike, if Master Quill is there)* "Quill. Checking licences, I suppose. Mine's paid, Quill. Mine is always paid."

---
## 7. The town's paper and stone

### 7a. The notice board (outside the Compact guildhall)
IDs `notice.dell.*`. Two to five notices show at a time; newer ones go on top; old ones stay, curling, until the stage after next. Approved texts already in the game (R3, `book.collegium-licence`, `book.wendel-day-notice`) keep their own stages.

**[A] Aftermath**
- `notice.dell.mine-closed` — "THE DEEPDELVE IS CLOSED by order of the Master of the Compact. No person to pass the gate. Wages for the days worked will be paid when the Lady's share is paid. — B. Ironvein"
- `notice.dell.funeral` — "The Lady of Silverdell asks every household to the burying of the men taken by the deep, at the chapel, at the noon bell on Marasday. Come as you are. Black cloth from Dorcas Heron, for nothing."
- `notice.dell.lady-reward` — "TEN CROWNS from the Lady of Silverdell for true word of who brought powder into the Deepdelve. Speak to Sergeant Moss. Lies will be paid in other coin."
- `notice.dell.lost-dog` — "LOST: brown terrier bitch, answers to Tinker. Old Hamm by the chapel. She was Hobb's." *(Taken down after `found.lost-dog`.)*
- `notice.dell.strike-fiddle` — "Fiddle at the Lucky Strike every night but Hildesday. Rule 4 still stands. — B.C."

**[B] The Ashen in town**
- *(R3, the Ashen proclamation, goes up beside the board, not on it: Ada Moss won't allow it on the town's board.)*
- `notice.dell.lady-law` — "By the Lady of Silverdell: no person of this town will be held except by the Lady's watch, nor tried except before a lawful court. Anyone who is held, or fears it, may send for Sergeant Moss at any hour. — E. Thorne"
- `notice.dell.tithe-meeting` — "Old Dell: a meeting at the green on Isoldesday after the bell, about the barn and the mill and the sheaves. — W. Thatcher"
- `notice.dell.herbs` — "Goodwife Pike buys clean herbs and mushrooms from the Dellwood, honest weight. No pale caps. She will know."

**[C] The digging-out**
- *(`book.collegium-licence` goes up when Vance arrives.)*
- `notice.dell.diggers-wanted` — "Diggers, timbermen and lamp-keepers will be wanted when the mine reopens. Put your mark with Edda Orefast at the guildhall. Compact rates. Brave men first."
- `notice.dell.valuation` *[after-debts]* — "House Fennimore will value certain lands of this parish for the security of its loans. Tenants will kindly not interfere with the stakes. — O. Penn, for the House" *(The bottom half has been torn off. Someone has written FOR SHAME in charcoal.)*
- `notice.dell.grey-hands` — "THE GREY COMPANY: able hands wanted at the camp on the Ravensmoor road. Board, coin, and no claimant's crown. — Capt. Hale"

**[D] The Night Before**
- `notice.dell.curfew` — "By order of the Lady: every door barred at the evening bell tonight. The watch and the Grey Company will be in the street. Stay inside. — A. Moss, Sergeant"
- `notice.dell.council` — "The Lady of Silverdell holds council at the manor tomorrow. Those with business before it may wait at the gate."

**[E] After the council**
- `notice.dell.e-thorne` — "THE DEEPDELVE REOPENS on Wendelsday next, under the Lady's charter, as before. The dead first: the roll will be read at the gate. — B. Ironvein, E. Thorne"
- `notice.dell.e-church` — "By the authority of His Lordship Bishop Anselm of Saint's Ford, the Church holds the paper of the Lady's lands in trust. The tithe on silver will be reckoned at the Assay House. Saints keep this parish. — Br. Osgood, Steward"
- `notice.dell.e-bank` — "NOTICE. House Fennimore holds the pledges of the lands of Silverdell. The mine reopens under the Compact's charter. Payments to the counting-house as before. — L. Teague, Factor"
- `notice.dell.e-blackwood` — "To the good people of Silverdell, greeting. Your troubles are over. His Grace the Duke of Ravensmoor holds the Lady's paper, honours the Compact, and will see your mine opened, your wages paid and your roads kept. He asks nothing of you but your peace. — For His Grace, G. Vane" *(Someone has scratched a raven's beak onto the seal.)*

**By the party's deeds**
- `notice.dell.thanks` *[saved]* — "The families of the Deepdelve thank the one who came back for the men. A cup is paid for at the Strike, every night until Darkening. — Hester Coombs, for the families"
- `notice.dell.dace` *[saved, Dace alive]* — "Dace Hollin is alive and will stand any one of you a drink who asks, once, and then you'll leave him alone. — D.H. (Edda wrote it)"
- `notice.dell.thief` *[thief]* — "WATCH YOUR PURSES. A thief walks the Diggings: a newcomer, quick-handed, seen at the Rows. Report to the watch. — A. Moss" *(Fades after seven days without another theft.)*
- `notice.dell.kind-errands` *(after 5 kind favours)* — "Somebody's been doing good turns about the town and won't be thanked. Consider yourself thanked. — Old Dell"

### 7b. Examine lines (60)
IDs `examine.*`. One or two lines in the narrator's voice (townsfolk words where townsfolk would name a thing).

**Old Dell and the chapel**
1. `examine.thorne-gate` — Three thorns carved over the manor gate, the stone darker where hands have touched it for luck.
2. `examine.manor-apples` — Apples drying on racks in the manor yard. Someone has turned every one.
3. `examine.study-lamp` — A lamp in the manor's study window. It is always lit.
4. `examine.dell-well` — A stone well with a dipping trough. A little niche of St. Mara holds a jar of late marigolds.
5. `examine.lords-ladders` — See `book.lords-and-ladders` (F10).
6. `examine.chapel-altar` — A plain stone altar with St. Wendel's pick and lamp carved on its front, worn by kneeling. Miners' brass tags hang on a nail at its side, left in thanks or in hope.
7. `examine.chapel-door` — The list of the dead (R2). Wax from many candles has run down the door below it.
8. `examine.infirmary` — Pallets along the nave, a basin, a smell of vinegar and feverfew. Someone has put flowers by the cold sleepers' beds.
9. `examine.chapel-bell` — A bell rope worn shiny. Pulling it outside the hours brings Father Tobin, or Brother Kell, running.
10. `examine.wendel-statue` — A painted wooden St. Wendel, a pick in one hand and a lamp in the other. His lamp has been relit every day since the blast.
11. `examine.lychgate-lamp` — A lamp in St. Corvin's niche at the lychgate, so the dead can find the gate. It has not gone out.
12. `examine.yew` — A great old yew, older than the chapel. Nobody plants yews any more; nobody cuts them down either.
13. `examine.fresh-graves` — Six mounds of new earth with wooden markers, names painted in a careful hand. Dorcas's black ribbons on each, and a small iron lamp-hook at each head.
14. `examine.brannoc-cairn` — Grey mine stones piled high, a brass tag on top: **B. STONE**. A new stone is added every morning.
15. `examine.old-stones` — See `book.chapel-yard` (F6).
16. `examine.pike-twig` — A twig knotted in a loop with its ends left loose, hanging inside Goodwife Pike's door. "It was there when I came," she says.
17. `examine.pike-shelves` — Jars and bunches, every one labelled in a small, old-fashioned hand.
18. `examine.tithe-barn` — A great stone barn. Over the doors, carved and nearly worn away: a sheaf and a Sevenfold Ray. Below it, newer, in chalk: OURS.
19. `examine.mill-wheel` — The mill wheel turns slowly in grey water. The race is lined with a grey crust where it used to be green with weed.
20. `examine.cider-press` — A wooden screw press under a lean-to, sticky, buzzing with late wasps.
21. `examine.haystack` — A haystack, thatched against the rain. A child's hat is stuck on top. Nobody knows how.
22. `examine.pound` — A stone pound for strays. Empty, except for one indignant goose.

**The Diggings**
23. `examine.bunting` — Wendel's Day bunting, red and yellow, sodden and torn, still strung across Gate Street.
24. `examine.strike-sign` — The Lucky Strike's sign: a pick striking a star.
25. `examine.strike-beam` — See `book.strike-beam` (F2).
26. `examine.strike-rules` — See `book.lucky-strike-rules` (F1).
27. `examine.strike-hearth` — A big hearth with a black pot. A cup stands on the mantel, full, untouched: the first cup for the ones under the grass.
28. `examine.dice-table` — A scarred table with a ring of coin marks, where the dice are thrown. The fiddler's chair is pulled up close.
29. `examine.rented-bed` — A narrow bed, a clean blanket, a nail for your coat and a note: NO BOOTS ON THE BLANKET. — D.G.
30. `examine.tag-board` — Rows of pegs, each with a miner's brass tag. Nine pegs are bare. Two still hold tags, though their men are on the list of the dead.
31. `examine.job-board` — A board of paid jobs, in Edda Orefast's square hand.
32. `examine.notice-board` — Notices nailed over notices, the old ones curling at the edges.
33. `examine.counting-house-windows` — Real glass, the only glass in the Diggings. Somebody has thrown mud at it, and somebody has cleaned it off.
34. `examine.tarrow-window` — A barred window full of other people's things: a fiddle, a pair of boots, a Grey Company spear.
35. `examine.pratt-bank` — An earth bank round a low shed. A board: NO LAMPS. NO PIPES. NO FOOLS.
36. `examine.fennick-stall` — Bottles, jars and a smell like a struck match. A sign: BOMBS (FOR RATS).
37. `examine.hesketh-shelves` — Rope, lamps, gloves, nails, needles, salt. Everything a town needs, at a price a town resents.
38. `examine.anvil` — Durgan's anvil, with a dwarf-rune stamped in its side. The floor around it is swept spotless.
39. `examine.washing-lines` — Linen snapping on lines between the shacks. A lace cuff, much too fine for Shack Lane, among the shirts.
40. `examine.tent-field-fire` — A cooking fire with a pot of something that is mostly water. A child is watching it boil.
41. `examine.chalked-lamp` *[after-m6]* — A little lamp chalked over a door. Folk say it tells the old watchers this house is keeping the watch. *(A folk custom; nothing more.)*
42. `examine.surveyor-house` — Shutters closed by day. Two horses in the yard, well fed. Someone inside is always awake.

**The mine hill**
43. `examine.mine-gate` — A heavy timber gate barred with iron, a Compact dwarf beside it, and fresh scratches where men have pushed against it.
44. `examine.lamp-hooks` — A row of hooks in the lamp room, a lamp on each. Nine lamps have not been taken down. Their glass is dusty; nobody will clean it but Hamm.
45. `examine.winding-gear` — The winding wheel over the shaft, still. A crow sits on it.
46. `examine.spoil-heaps` — Long grey ridges of waste rock. Small boot-prints run up and down them.
47. `examine.old-adit` — A boarded mouth in the hill, the boards grey with age: the old lead workings, older than the silver.
48. `examine.tailings-sign` — KEEP OUT. SOFT GROUND. Under it, in a child's chalk: GREY MONSTER.
49. `examine.tailings-pond` — Flat grey water, perfectly still. Nothing grows at its edge.

**The Silverrun, the Dellwood and the road**
50. `examine.bridge-rail` — Initials and dates cut in the footbridge rail, the oldest worn almost smooth.
51. `examine.washing-stone` — A broad flat stone at the Clearspring, worn into a shallow dip by years of beating linen.
52. `examine.grey-line` — Where the Clearspring meets the Silverrun, clear water and grey run side by side for a few yards before the grey wins.
53. `examine.hoar-stone` — A leaning grey stone, worn smooth on one side by many hands. Old faith; older than the chapel; nothing stranger.
54. `examine.charcoal-hearth` — A turf-covered stack, smoking gently. The air tastes of it.
55. `examine.reeds-hollow-holly` — A screen of holly too thick to be wild. Someone planted it to keep something hidden.
56. `examine.milestone` — An imperial milestone with a worn crowned stag, and below it the hacked-off remains of a painted red stag's head. Carved: **SILVERDELL I · MERROW XXV**.
57. `examine.gerard-shrine` — A carved staff and purse on a little roofed post. A ledge with pennies on it, and a cup. Nobody steals from it. Almost nobody.
58. `examine.grey-spears` — Spears racked by the camp gate, each with a name scratched in the shaft. Some names have been scratched out carefully and a small cross cut beside them.
59. `examine.drill-ground` — Trampled ground, straw targets, a sergeant's stool. Gorse's voice carries from here to the road.
60. `examine.empty-cot` — An empty cot made up neatly in the camp, a cup turned upside down on the folded blanket. *(The camp's way of keeping a place for the ones under the grass.)*

### 7c. The memorial
`place.blast-memorial`, on the green below the miners' path, where Old Dell meets the Diggings. It grows through the story (FF-4 contributions and story stages).
- **Stage 0 [A]:** `examine.memorial-0` — A heap of grey mine stones, begun by the Compact on the day of the burying. Every miner who passes adds one.
- **Stage 1 [B–C]:** `examine.memorial-1` — The cairn has a wooden board pegged to it, the names painted in white:
  > THE DEEPDELVE · 3 LEAFFALL 812
  > Jory Coombs · Aldo Fenn · Brannoc Stone · Will Ashworth · Tam Ashworth · Hobb Merriweather · Sela Grieve
  > and two still beneath the hill
- **Stage 2 [D] or 10 contributions:** `examine.memorial-2` — A cut stone set in the cairn, the names carved and painted (Will and Tam's first, if `favour.lettice-stones` was done), and a lamp-niche.
  > TAKEN BY THE DEEP · 3 LEAFFALL 812 · SAINTS KEEP THEM
  > *(the nine names, or seven and "two still beneath the hill")*
  > THEY WENT DOWN WITH THEIR LAMPS
- **Stage 3 [E]:** `examine.memorial-3` — The same stone, with a line added below by the town's choice of ending:
  - [E-thorne, E-church, E-bank] **AND THE VALLEY KEPT ITS OWN.**
  - [E-blackwood] *(nothing added; someone has chalked a raven and someone else has scrubbed it off.)*
  - [saved] in every ending, a smaller line at the foot: **SOME CAME UP.**

### 7d. Songs and verses (ours)
IDs `song.*`. Short, original; the fiddler plays them at night (FF-4).

**"The Lamp Goes Down"** — `song.lamp-goes-down` (a miners' song, slow)
> The lamp goes down at the break of day,
> the lamp comes up when the light's away;
> and the hill keeps count of the ones below,
> so sing them up, boys, sing them slow.
>
> *Sing them up, sing them up,*
> *pass the lamp and pass the cup;*
> *one for the gallery, one for the gate,*
> *one for the ones who are working late.*

**"Sixty Geese"** — `song.sixty-geese` (Old Dell, comic, to a stamping tune)
> Sixty geese on the Dell green, sixty geese and a gander,
> along came the silver men and asked them to meander;
> now there's forty on the green and twenty in the Diggings,
> paying rent at the Lucky Strike and stealing all the figgings.

**"The Long Winter"** — `song.long-winter` (old soldiers', the Grey Company's fire; unlocks fully after `favour.gorse-face`)
> We marched in the spring and we marched in the snow,
> we marched where the stag and the raven said go;
> they paid us in promises, paid us in rain,
> and the long winter's over, but we're marching again.
>
> *So fill up the first cup and set it down there,*
> *for the ones under grass and the ones who aren't here.*

**"Grey Water"** — already approved in "Lore - Daily Life in the Empire" (the Hobb twins sing it on market day). *(PM: not in the repo yet; ask the owner to paste it, or leave it out until the release-2 sync.)*

**A skipping rhyme** — `song.skipping-rhyme` (children on the green)
> Lamp, pick, rope and bell,
> who went down the silver well?
> One came up and one came round,
> one is sleeping underground. *(skip out)*

### 7e. The job board
IDs `job.*`. Two or three show at a time and refresh every three days. Pay and DCs: numbers doc. None pays better than the story.
1. `job.strike-cellar` — "Rats in the Lucky Strike's cellar. Bring a light and a stick. — B.C." *(A small fight: tunnel rats.)*
2. `job.cart-guard` — "Guard a flour cart from the Grey Meeting road to the camp. Half-day. — N. Coldwell" *(Perception; usually nothing happens.)*
3. `job.ore-samples` — "Carry six sacks of spoil-heap rock to the Assay House for testing. Strong backs. — L. Brack" *(Athletics.)*
4. `job.pound-fence` — "Mend the Old Dell pound wall before the geese get ideas. — W. Thatcher" *(Crafting.)*
5. `job.millrace` — "Shovel the grit out of the mill race. Wet work. — N. Coldwell" *(Athletics.)*
6. `job.strayed-ox` — "Ox strayed toward the Dellwood. Bring him home. — the Brindles" *(Survival.)*
7. `job.copy-roll` — "Fair hand wanted to copy the roll of the dead for the Compact's book at Anvilcrag. — E. Orefast" *(Society; reading the roll sets `mem.compact.roll-copied`.)*
8. `job.pike-escort` — "Company wanted while I gather in the Dellwood. Quiet company. — A. Pike" *[after-rook]* *(If Rook's suspicion is high, he notices.)*
9. `job.lamp-room` — "Lamp room wants sweeping. Don't touch the hooks. — B. Flintwell" *(Unlocks `examine.lamp-hooks` up close; Old Hamm thanks the player.)*

---

## 8. Daily life in Leaffall
*Every price, DC and effect is set in `docs/world/dell-valley-numbers.md`.*

### 8a. Food and drink
**The Lucky Strike's board** (`food.strike-*`): mutton and barley stew with bread (Dewberry's; "well fed"); bread and dripping (was 1 penny before the mine shut); a wedge of Dell cheese and an apple; trout fried in butter (only if someone brought trout); rabbit pie ("don't ask whose rabbit"); ale (Merrow ale; the first cup of the night is poured for the dead); small beer (what the children drink); Old Dell cider (Faith Thatcher and Quince Hayward's); hot spiced cider ([night] or [rain]); a bed for the night ("well rested").

**The Market Rows on Wendelsday** (`food.market-*`)
- Sybil Yeadon: turnips, leeks, onions, apples; mutton pies.
- Faith Thatcher: butter, eggs, Dell cheese.
- Quince Hayward: apples, pears, a jug of cider.
- Nettle Tumblebank: eggs, a boiling hen.
- Nicolas Coldwell: flour by the measure (the price chalked and rubbed out and chalked higher).
- Dorcas Heron: wool cloth, black armbands (free), a cloak.
- A Merrow tinker: pans, needles, knife-grinding.
- The Hobb twins: honey from Brackenridge, and complaints, free.

### 8b. Shrine blessings
IDs `blessing.*`. The flavour line shown on praying; the effect is in the numbers doc.
| Saint | Shrine | Flavour line |
|---|---|---|
| St. Wendel the Delver | the chapel altar | "Go down with your lamp; come up with your lamp." |
| St. Mara of the Wells | the well niche on the green | "Cool water on a hot brow. Mara mend it." |
| St. Corvin the Gatekeeper | the lychgate lamp | "The gate is kept. Rest easy, and walk on." |
| St. Gerard the Pilgrim | the wayside shrine on the road | "A penny on the ledge, and the road is kinder." |
| St. Aldric the Shield | the spear rack at the Grey Company camp | "By the Shield: stand where you said you'd stand." |
| St. Isolde the Lantern | the niche by Ludo Brack's scales | "A lantern held steady. Things look like what they are." |
| St. Hilde the Burning | a side altar in the chapel (Rook prays here from [B]) | "Ash is honest. Let what is false burn away." |
*(St. Morwen has no shrine in Silverdell.)*

### 8c. Herbs and mushrooms (Goodwife Pike's uses)
IDs `herb.*`. Found in the Dellwood, the hedges and the field edges. Pike buys them and says what they're for.
- **Feverfew** (field edges) — "For the head. Chew a leaf, don't eat the bush."
- **Willow bark** (the Silverrun's clean banks) — "For pain. Steep it. Bitter as a bishop."
- **Yarrow** (the road verge) — "For cuts. Soldiers' wound-wort."
- **Knitbone** (damp ditches) — "For sprains and bruises, on the skin, never in the mouth."
- **Rosehips** (the hedges) — "For winter coughs. The children pick them for a penny a basket."
- **Elderberries** (the wood's edge) — "For fevers, cooked. Raw, they'll turn you inside out."
- **Wood mint** (by the Clearspring) — "For the belly. And the breath; some of you need it."
- **Penny buns** (under the beeches) — "Good eating. Fry them in butter."
- **Jelly ears** (on old elder) — "Soup. They look worse than they taste."
- **Honey fungus** (on stumps) — "Cook it well or regret it."
- **The pale cap** (under the oaks) — "Never. Not a nibble. Bring me one and I'll know you can tell it from the others; eat one and you'll know nothing at all." *(No reward for selling it; Pike buys one to keep it out of the stew pot.)*
- **Wakeroot** — Pike won't say where it grows. It belongs to side quest S3 and the old folk of the woods, and is never a gatherable herb in release 1.

### 8d. Fish
IDs `fish.*`.
- **The Silverrun above the mine** (the Deep Pool and the riffles): **brown trout** (common), **grayling** (uncommon, "the lady of the stream"), **stone loach** (bait). The rare catch: **"Old Bishop"**, a huge brown trout everyone has hooked and nobody has landed (`fish.old-bishop`; Barnaby pays well and hangs it over the hearth).
- **The Silverrun below the mine:** nothing. A grey stone and a grey line. *(Fishing there catches a boot.)*
- **The Clearspring:** minnows and sticklebacks (children's catches; bait).
- **The Avel** (reached at the Grey Meeting, on the travel map, not in the valley): **chub**, **perch**, **roach**, **eels** (the reedfolk's), and **the jack**, a long toothy river fish the vale calls a jack (never "pike" in Silverdell: "we've one Pike already and she bites harder").

### 8e. Small game of the woods
IDs `game.*`. The Dellwood is the Lady's; townsfolk snare in it at their peril (`found.snare-line`); the party has her leave from [A].
- **Rabbit** (field edges and the wood's margin) — pies, stew; skins for the tinker.
- **Brown hare** (the stubble) — "too fast to catch and too clever to snare."
- **Wood pigeon** (the beeches, the stubble) — pigeon pie.
- **Grey partridge** (the strips) — a lord's dish; the Lucky Strike buys them quietly.
- **Red squirrel** (the oaks) — not worth the arrow; Lark keeps one tame.
- **Roe deer** (the wood's edge at dawn) — the Lady's beasts; **not** hunted in release 1; they flee the party (FF-1).

---

## 9. Who you are
*(Added by world-building 2026-12-17; reviewed by the PM. Every number, and the flag for each tag, is in `dell-valley-numbers.md` sections 11–13.)*

IDs `who.<tag>.<n>`. Each option shows only when the player character matches, with a small tag before the line (**[Dwarf]**, **[Miner]**, **[Cleric of St. Wendel]**). It sits beside the normal options and never replaces them, so nobody is locked out of the story. **Where:** **M** = main quest step, **T** = a townsfolk topic (section 3), **F** = a favour (section 4). Where a line names a topic that section 3 doesn't have, add it as an extra option on that person's talk node (the PM's topic map is in the numbers doc, section 13).

### 9a. Ancestry
**Dwarf**
1. `who.dwarf.1` — **M2, Brunna Ironvein** (the powder lead). *Player:* "That's no gas smell on your crews' clothes. That's powder. Any dwarf would know it." *Reply:* "Any dwarf would. No human magistrate will hear it from me, though. They'll hear it from you." *Effect:* the powder lead without a check; Compact standing up a little.
2. `who.dwarf.2` — **T, Gerta Stone** (`topic.gerta.brannoc`). *Player:* "I'll set a stone on his cairn, if you'll let me. The old way." *Reply:* *(she hands you a grey stone from her apron)* "Left hand. Facing the hill." *Effect:* unique scene; Gerta's memory; counts as a memorial contribution.
3. `who.dwarf.3` — **F, Durgan** (`favour.durgan-apprentice`). *Player:* "A forge needs two pairs of hands. I'll swing the hammer until you find your apprentice." *Reply:* "You'll swing it wrong. I'll show you right. Come back Isoldesday." *Effect:* Durgan's discount opens early; one free weapon repair.
4. `who.dwarf.4` — **M3, the Upper Workings**. *Player:* "Those props are sound but that cap-stone isn't. We go round." *Reply (Brunna if present, else Wren):* "Round, then." *Effect:* bypass one collapse trap with no check.

**Elf**
1. `who.elf.1` — **T, Goodwife Pike** (`topic.pike.elves`). *Player:* "How many years have you kept this shop? Before the silver, I'd wager." *Reply:* "Long enough to be 'Goodwife' to three generations of the same family. Don't tell them how long. They like to think I'm one of them." *Effect:* Pike's trust; she sells one rare herb from under the counter.
2. `who.elf.2` — **T, Caelith**. *Player:* "You're writing the town down before it's gone." *Reply:* "Somebody should. Humans write what happened. I'd like to write who was there." *Effect:* Caelith lends his history (`book.caelith-history`, see decision 12); its lore-book bonus once.
3. `who.elf.3` — **M2, Rook** (the hand check). *Player:* "Elves don't scar like humans. It's a mark from the woods; it'll fade." *Reply:* "Then I'll come back when it has." *Effect:* an extra lie option with a small bonus; on a failure suspicion rises more than usual.
4. `who.elf.4` — **F, Quince Hayward** (`favour.quince-ditch`). *Player:* "The ditch goes there, where the alder grows. Water already knows the way." *Reply:* "My grandfather said the same, and I never listened." *Effect:* the Athletics check is easier; cider doubled.

**Halfling**
1. `who.halfling.1` — **Dewberry Goodbody** (a talk option at the Lucky Strike kitchen). *Player:* "Is that a Brackenridge mint sauce? My aunt made it just so." *Reply:* "Your aunt has taste. Sit down. Second bowl's free, and don't tell Barnaby." *Effect:* a free meal ("well fed") once a day for three days.
2. `who.halfling.2` — **M2, Lady Thorne** (hiring help). *Player:* "Folk talk over a halfling's head, my lady. I'll hear things your sergeant won't." *Reply:* "Then listen, and tell me first." *Effect:* one free rumour from the Lucky Strike each night until M4.
3. `who.halfling.3` — **T, the Hobb twins**. *Player:* "Grey water in Brackenridge too? Who's speaking for you?" *Reply:* "Nobody. Want to?" *Effect:* honey and their grievance (a release-2 seed); Brackenridge's memory.
4. `who.halfling.4` — **F, Lark** (`favour.lark-coat`). *Player:* "When I was your size I slept in a hay loft. Coat first. Questions later." *Reply:* "...It had better have pockets." *Effect:* Lark's den opens without the topic step.

**Human**
1. `who.human.1` — **F, Durgan** (`favour.durgan-apprentice`). *Player:* "Some humans will work for a dwarf. I'll prove it to the girl." *Reply:* "Prove it to me first." *Effect:* the Diplomacy check for Lark is easier.
2. `who.human.2` — **T, Goodwife Pike** (`topic.pike.elves`). *Player:* "You think we hurry too much." *Reply:* "I think you have to. I'm not cross with you for it." *Effect:* a unique line; Pike's memory.
3. `who.human.3` — **T, Captain Hale**. *Player:* "Every lord in the vale wants your spears. Whose side are you on?" *Reply:* "The side that pays, until it's the side that's right. I've been lucky; it's usually been the same side." *Effect:* the Grey Company's M7 price is stated plainly.

**Heritages**
- `who.half-orc.1` — **T, Ursel Gill** (`topic.ursel.the-eastmarch`). *Player:* "Your sister's in the Mattock village? Mine went to the mines too." *Reply:* "Then you know. Tusks or no tusks, it's the same dust." *Effect:* Ursel's trust; she says where the watch is thin at night (S1 back way).
- `who.half-elf.1` — **T, Caelith**. *Player:* "Half of me's in your history and half isn't." *Reply:* "Then you'll be in both. I'll write you down twice." *Effect:* a unique line; Caelith's memory.

### 9b. Background
**Miner**
1. `who.miner.1` — **M1/M2, Hester Coombs** (`topic.hester.jory`). *Player:* "Jory checked the props himself every morning. Foremen like that don't make mistakes. Somebody made it for him." *Reply:* "That's what I said. Nobody listened." *Effect:* Hester gives Jory's last tally slate (a powder-lead clue); her trust.
2. `who.miner.2` — **M3, a trapped miner**. *Player:* "Tap twice if you can hear me. Three if you can't move." *Reply:* *(three taps)* *Effect:* found without a Perception check; the rescue takes less time.
3. `who.miner.3` — **T, Bodvar** (`topic.bodvar.the-cold`). *Player:* "Cold stone in a warm seam. I'd have refused the shift too." *Reply:* "You'd be the first to say so to my face." *Effect:* Bodvar's deep-gallery line (M6 foreshadowing); Compact standing.
4. `who.miner.4` — **`job.ore-samples`**. *Player:* "I know a spoil-heap from a seam. Give me the good sacks." *Reply (Brack):* "...Those are the good sacks." *Effect:* no check; pay doubled.

**Succession War veteran**
1. `who.veteran.1` — **M2, Captain Hale** (the road lead). *Player:* "I marched that road in the war. Riders at night with a cart, no lamps: that's a supply run, not travellers." *Reply:* "Then you know what my scouts saw. Kegs." *Effect:* the Hale lead without a check. *(PM: the draft's "in '89" was cut until the war's years are checked against "Lore - History of Westerland".)*
2. `who.veteran.2` — **T, Humphrey Raine**. *Player:* *(hums the drum call for 'stand fast')* *Reply:* *(he stops, then picks it up on the fiddle)* "...Not here. Not in this town." *Effect:* opens `favour.gorse-face`'s secret without [friendly]; Humphrey's trust.
3. `who.veteran.3` — **T, Sergeant Gorse**. *Player:* "You've a pikeman's voice, Sergeant. Which company?" *Reply:* "Pikes, through the whole long winter. And you're no recruit." *Effect:* Grey Company standing; respec costs less.
4. `who.veteran.4` — **M5, Mags Vettel**. *Player:* "Turned off unpaid, after all those years. So was I." *Reply:* "Then you know what it's worth, a lord's word." *Effect:* the surrender option is easier.

**Acolyte**
1. `who.acolyte.1` — **T, Father Tobin** (`topic.tobin.the-sleepers`). *Player:* "I can sit with the sleepers tonight. I know the night office." *Reply:* "Then I'll sleep for the first time in a week. Saints keep you." *Effect:* S3 moves on a step (you notice the sleepers' frost-marks); Church standing.
2. `who.acolyte.2` — **T, Brother Kell** (`topic.kell.rook`). *Player:* "I was nineteen once in a chapel like this, and certain about everything." *Reply:* "...Were you right?" *Effect:* a unique talk; counts toward Kell's Tobin path.
3. `who.acolyte.3` — **M7, Bishop Anselm**. *Player:* "Your Grace, the parish needs a priest more than the Church needs this paper." *Reply:* "A novice's argument. Not a bad one." *Effect:* one extra persuasion option; Church standing.

**Farmhand**
1. `who.farmhand.1` — **T, Will Thatcher** (`topic.will.the-tithe-barn`). *Player:* "Thirty sheaves and one for the gleaners. My father's field did the same." *Reply:* "Then you'll stand with us Isoldesday?" *Effect:* S6 opens with Old Dell's trust; the mediation check is easier.
2. `who.farmhand.2` — **F, Quince** (`favour.quince-ditch`). *Player:* "Lend me a spade and a morning. I've dug worse ditches for less cider." *Reply:* "That's the first honest offer I've had since Reaping." *Effect:* no check.
3. `who.farmhand.3` — **T, Nicolas Coldwell** (`topic.nicolas.the-price-of-bread`). *Player:* "Flour's dear because your stones grind slow in grey water. Clean the race and the price drops." *Reply:* "You've been in a mill before." *Effect:* flour cheaper for the party; leads to `job.millrace`.

**Guard**
1. `who.guard.1` — **T, Ada Moss** (`topic.ada.the-watch`). *Player:* "Four guards for a town this size? I'd take a night shift for you." *Reply:* "I'll hold you to that." *Effect:* Ada's trust; a night patrol gives a rumour and a watch-house key. *(PM: "six" in the draft corrected to four, as in P03.)*
2. `who.guard.2` — **T, Jago Brightwell** (after `topic.jago.the-dust`). *Player:* "Ran from the dust on the day. Happens to everyone once. Don't let it happen twice." *Reply:* "...Nobody's said it to my face." *Effect:* Jago stops reporting the party's comings and goings (eases S1).
3. `who.guard.3` — **M7, the Night Before**. *Player:* "Doors barred at the bell, two men to a lane. I'll take the Diggings." *Reply (Ada):* "Take it." *Effect:* if Vane and Harrow are to be arrested, the "flee if warned" branch is closed.

**Scholar**
1. `who.scholar.1` — **T, Ludo Brack** (`topic.brack.penn`). *Player:* "Your columns don't balance, Master Brack. Someone has been buying paper, not silver." *Reply:* "Lower your voice. Please." *Effect:* S2 opens at once.
2. `who.scholar.2` — **M4, Vance**. *Player:* "Collegium papers under the Chair of Old Works. Magister Lockwood sent you herself?" *Reply:* "She did. You've done your reading. I like you already." *Effect:* Vance's approval starts higher; a Collegium lore line.
3. `who.scholar.3` — **`examine.milestone`**. *Choice in the examine panel:* "Read the older lettering under the hacked stag." *Effect:* one-time Recall Knowledge bonus (History of Westerland), as lore books give.

**Street urchin**
1. `who.urchin.1` — **T, Lark** (`topic.lark.her-den`). *Player:* "Fallen tree, lined with sacking, mirror for watching the path. Good place." *Reply:* "...How'd you know?" — "Mine was a bridge." *Effect:* the den opens; she tells you where Pratt hides his key (S1).
2. `who.urchin.2` — **T, Jem Tarrow**. *Player:* "Don't give me the stranger's price, Jem. I grew up on lanes like yours." *Reply:* "Then you'll know I don't do favours. ...Ten off." *Effect:* better prices at Tarrow's.
3. `who.urchin.3` — **F, Nicolas Coldwell** (`favour.mill-sluice`). *Player (to the children):* "Boats float better on the river, and nobody hangs you for it." *Reply (Pip):* "...Hangs?" *(they scatter)* *Effect:* the kind ending without a check; the children's memory.

**Merchant**
1. `who.merchant.1` — **T, Nell Hesketh** (`topic.nell.prices`). *Player:* "Rope's three times the Merrow price. Haulage, or fear?" *Reply:* "Fear. Haulage is only double." *Effect:* Hesketh's prices drop for the party.
2. `who.merchant.2` — **M2, Hettie Larch or Ludo Brack** (the debts lead). *Player:* "Debts change hands for less than they're worth when the buyer wants the land, not the money." *Reply:* "...You know someone's buying, then." *Effect:* the debts lead without a check.
3. `who.merchant.3` — **F, Wat Cobb** (`favour.wat-clause`). *Player:* "That clause is a noose. Pay a tenth early each month and they can never pull it." *Reply:* "Write that down for me." *Effect:* the kind ending without a check.

**Minor noble**
1. `who.noble.1` — **M2, Lady Thorne**. *Player:* "My family owed yours a kindness once, my lady. Let me repay it." *Reply:* "Then the Thornes owe you nothing. How refreshing." *Effect:* Free Lords standing up a little; she speaks more openly about her debts.
2. `who.noble.2` — **M4, Sir Garrick Vane**. *Player:* "Keep your coin, Sir Garrick. Some of us were raised to know what it buys." *Reply:* "How rare. I'll remember your house." *Effect:* refusing gives Free Lords standing; Vane's grudge noted for M7.
3. `who.noble.3` — **T, Prudence Eastley** (`topic.prudence.the-silver-plate`). *Player:* "A widow selling heirlooms to keep her guard paid. My mother did the same. It's no shame." *Reply:* "...Don't tell her I told you." *Effect:* `favour.missing-plate` goes straight to its kindest ending.

**Hunter**
1. `who.hunter.1` — **`found.snare-line`**. *Choice:* "Follow the snares backwards." *Effect:* finds Rafe's camp without a Survival check.
2. `who.hunter.2` — **Rafe Cotterill** (a talk option after `found.snare-line`). *Player:* "Your snares are well laid. The Lady's keeper isn't that good. I'll say nothing." *Reply:* "Then I'll say nothing about you either. Have a rabbit." *Effect:* Rafe's trust; a free meal item.
3. `who.hunter.3` — **M2, Hale's lead**. *Player:* "Cart ruts that deep and fresh mean kegs, not grain. They went north at the fork." *Reply (Hale):* "My scouts missed that." *Effect:* an extra clue to the Burnt Mill.

### 9c. Class
**Fighter**
1. `who.fighter.1` — **T, Durgan**. *Player:* "This edge is ground at the wrong angle." *Reply:* "It's ground for a miner, not a killer. Give it here." *Effect:* one weapon sharpened for the next fight.
2. `who.fighter.2` — **arm-wrestling at the Lucky Strike** (vs. Bodvar). *Player:* "Best of three, and the loser buys the dead their cup." *Reply:* "Done." *Effect:* the Strike cheers either way; Compact standing.
3. `who.fighter.3` — **M5, Vettel**. *Player:* "Your people are tired and you're the only one still standing. Put it down, Sergeant." *Reply:* "...You'd have made a good sergeant." *Effect:* the surrender option is easier.

**Rogue**
1. `who.rogue.1` — **T, Jem Tarrow**. *Player:* "That lock on your back room is a three-pin Merrow job. I'd change it." *Reply:* "...Who sent you?" *Effect:* S1's confession check is easier.
2. `who.rogue.2` — **M5, Tobs's secret**. *Player:* "I knew. The way you knew the tunnels. Nobody learns that as a mucker in two weeks." *Reply (Tobs):* "...You said nothing." *Effect:* Tobs's approval up whatever you choose next.
3. `who.rogue.3` — **T, Lark**. Two choices. *Teach:* "Here: you hold the purse while I bump him." *(Lark, delighted.)* *Effect:* `flag.lark-pickpocket`: in [E] Lark picks pockets in the Market Rows (off screen; never caught or punished on screen); Wren disapproves. *Warn:* "No. Here's how to spot someone doing it to you." *Effect:* Lark's memory, kind.

**Cleric**
1. `who.cleric.1` — **M1/M2, the burying**. *Player:* "Let me say the words for one of them." *Reply (Tobin):* "Brannoc's. Gerta asked for a dwarf, but she'll take a priest who means it." *Effect:* Compact and Church standing; Gerta's memory.
2. `who.cleric.2` — **T, Rook**. *Player:* "Inquisitor, I serve the same God you do." *Reply:* "Then you'll understand why I'm watching you closest of all." *Effect:* suspicion unchanged; his questions name your saint (9d).
3. `who.cleric.3` — **S3, the sleepers**. *Player:* "Let me pray over them each morning." *Reply (Tobin):* "It can't hurt them, and it won't hurt you to try." *Effect:* Rook's "lock them away" outcome is harder for him to press.

**Sorcerer**
1. `who.sorcerer.1` — **M4, Vance**. *Player:* "I was born with it. I have no licence." *Reply:* "Then I'll write you one, for silence and the breach. You'll owe the Collegium its fee one day." *Effect:* the licence offer comes first, before the mark; Collegium standing.
2. `who.sorcerer.2` — **M2, Rook** (the hand check). *Player:* "My blood is my own. I've never practised it on anyone." *Reply:* "Arcane, then? Show me your licence." *Effect:* with Vance's licence suspicion drops; without it, it rises. An occult bloodline raises it more.
3. `who.sorcerer.3` — **T, Goodwife Pike**. *Player:* "You hide your craft too." *Reply:* "I don't hide it. I just don't call it anything." *Effect:* Pike's trust; the `herb.*` list unlocks early.

**Wizard** *(decision 11)*
1. `who.wizard.1` — **M4, Vance**. *Player:* "Which Chair do you sit under, Magister?" *Reply:* "Old Works. I only ever wanted to know things. You?" *Effect:* Vance's approval starts higher.
2. `who.wizard.2` — **T, Master Quill**. *Player:* "My licence is in order. Check it twice; I enjoy it." *Reply:* "You're the first who's ever said so." *Effect:* Quill stops checking you.
3. `who.wizard.3` — **M6, the wardens' ghosts**. *Player:* "Let me read the ward-script aloud. Perhaps they'll hear their own words." *Reply:* *(the cold light stills)* *Effect:* counts as a way of being understood (beside Tobin's rite, the closed-ring sign and Vance's reading).

### 9d. Clerics, by saint (`who.saint.<name>`)
- **St. Wendel** — the graveyard. *Player:* "Let me bless the new graves in the Delver's name." *Reply (Gerta, Lettice or Hester):* "...Thank you." *Effect:* the graves flowered next day; Compact standing; a memorial contribution. *Second,* M3, a trapped miner: "St. Wendel says no one is left behind. We wait." *Effect:* the slower rescue costs no approval with Tobs.
- **St. Mara** — the infirmary. *Player:* "I'll take the night with the burned and broken." *Reply (the lay sister):* "Sister, then. Or Brother. You'll be one by morning." *Effect:* Church standing; a sleeper's family thanks you in the street.
- **St. Corvin** — the lychgate. *Player:* "The two beneath the hill have no graves. Let me say the gate rite at the mine gate." *Reply (Tobin):* "Yes. I hadn't dared." *Effect:* Hamm's memory; the lamp-room scene changes. M6: Tobin's guidance to Corvin's clerics about the wardens is said here too.
- **St. Aldric** — the Grey Company camp. *Player:* "Swear the vale's watch with me, Captain, on the Shield." *Reply (Hale):* "Mercenaries don't swear. ...Ask me after the council." *Effect:* Grey Company standing; in M7 Hale keeps one promise he'd otherwise bargain over.
- **St. Isolde** — the Assay House. *Player:* "Master Brack, in the Lantern's name: the truth, and I'll keep you safe." *Reply:* "...All right. All of it." *Effect:* S2 opens with all of Brack's figures.
- **St. Gerard** — the wayside shrine. *Player:* "Leave a penny, take a penny. I'll leave a shilling for the Tent Field." *Effect:* found stories easier to notice for a day; Tent Field memory.
- **St. Hilde** — Rook. *Player:* "I pray at the Burning's altar too, Inquisitor." *Reply:* "Then the Burning will not mind my looking closely." *Effect:* suspicion grows more slowly while the mark is hidden; he expects your help in S5.
- **St. Morwen** *(hidden)* — Brother Osgood. *Player:* *(the turned-down palm over the heart)* *Reply:* *(he looks at your hand a long moment, then goes back to counting sheaves)* *Effect:* sets `flag.circle-seen` for release 2; nothing else in release 1. If anyone else sees, Rook's suspicion rises.

---

## 10. Camp conversations
IDs `camp.*`. Short Yarn scenes at the fire (or the Lucky Strike's hearth when resting there). One plays per rest, from those unlocked, newest story first; each plays once. Approval marks **+ ++ − −−** and every unlock are set in the numbers doc. Never romance: friends, rivals and soldiers.

### Wren alone (M2 onward)
1. **The first night** — `camp.first-night` · first rest after Wren joins.
   - **Wren:** "Nine dead and a town that hasn't cried yet. It will, tonight or tomorrow. Best not to be in the street when it does."
   - **Wren:** "You were there when it went. Down the hill, or on it?"
   - "On it. I heard it before I felt it." → **Wren:** "Then you'll hear it again, in your sleep. It fades. Not quickly." *(+)*
   - "I'd rather not talk about it." → **Wren:** "Fair. Sleep, then. I'll take first watch." *(—)*
   - "Nine strangers. It's sad, but it's not my grief." → **Wren:** "Strangers are only people you've not been introduced to." *(−)*
2. **The rubbing** — `camp.wren-rubbing` · Wren Friendly or better, before M5.
   - *(Wren unfolds a sheet of paper, charcoal-grey, and reads it by the fire.)* **Wren:** "A marker stone, from home. Forty-one names. I took the rubbing the year after."
   - "Will you read me one?" → **Wren:** "...Not tonight. One day." *(+; sets `flag.wren-asked-rubbing` for C1)*
   - Say nothing; sit with her. → *(She folds it away after a while.)* **Wren:** "Thank you." *(+)*
   - "Who burned it?" → **Wren:** "Men in black with a silver bird on their chests. Names come later." *(—; seeds C1)*
   - *(Decision 13: she never reads a name aloud in release 1.)*
3. **Old soldiers** — `camp.wren-gorse` · resting at the Grey Company camp.
   - *(Gorse is shouting on the drill ground. Wren smiles.)* **Wren:** "Twelve years he's said the same three words. 'Again. Higher. Again.' I'd follow him into a fire."
   - "Why did you leave the Company?" → **Wren:** "I didn't. I'm on loan to you. Hale charges by the week." *(—)*
   - "Would you go back to soldiering?" → **Wren:** "I never stopped. I just pick my wars now." *(+)*
   - [**Veteran**] "Higher, again!" *(in Gorse's voice)* → *(Wren laughs out loud for the first time.)* *(++)*

### Tobs alone (M3 onward)
4. **The guide** — `camp.tobs-first` · first rest after Tobs joins.
   - **Tobs:** "Right. Rules. I eat first, I sleep nearest the fire, and nobody asks me how I knew the mine so well."
   - "Agreed. Except the third rule." → **Tobs:** "Mucker. Two weeks' work. Quick learner. ...Next question." *(—)*
   - "Agreed to all three." → **Tobs:** "I like you. I'm going to regret liking you." *(+)*
   - "You eat last, like the rest of us." → **Tobs:** "Tyranny. Fine." *(—)*
5. **The brass tag** — `camp.tobs-tag` · after M3, before M5.
   - *(Tobs turns a small brass tag over in his fingers. When he sees you watching, it vanishes.)*
   - "What was that?" → **Tobs:** "Lucky charm. Fennick sells them." *(—; a Perception check to see through it sets `flag.tobs-tag-seen`, which softens his M5 reveal)*
   - Let it go. → **Tobs:** *(after a long while)* "...Thank you for not asking." *(+)*
6. **Dice** — `camp.tobs-dice` · after one game of dice at the Strike.
   - **Tobs:** "You throw like a bishop. Hold them loose. Let them think they're free."
   - "Teach me to cheat." → **Tobs:** "Cheating's easy. Not getting caught is the art." *(+; unlocks a loaded-dice option at the Strike; Wren disapproves if she sees it)*
   - "I'll lose honestly." → **Tobs:** "Nobody loses honestly. They just lose." *(—)*
   - [**Rogue**] *(palm one of his dice)* → **Tobs:** "...Give that back. Give it back! Oh, I like you." *(++)*
7. **What we buried** — `camp.tobs-tags-after` · after M5 if Tobs was forgiven or kept as a witness.
   - *(He lays the brass tags in a row by the fire. COOMBS. FENN. MERRIWEATHER. The rest.)* **Tobs:** "I took them off the dead before the roof came down on me. I don't know why. I thought somebody ought to."
   - "Then give them back. Door by door. I'll come with you." → **Tobs:** "...Hester first. She'll hit me. She'd be right." *(++; starts C2)*
   - "Keep them. They're your burden, not mine." → **Tobs:** "Right. Yes. Of course." *(−; C2 still starts, slower)*
   - "Sell them to Tarrow and be done with it." → *(He looks at you a long time.)* **Tobs:** "No." *(−−)*

### Vance alone (M4 onward)
8. **Show me** — `camp.vance-hand` · first rest after Vance joins.
   - **Vance:** "May I see your hand? Purely scholarly. I'll keep my distance and my opinions."
   - Show it. → **Vance:** "Frost that doesn't melt, and a pattern that isn't quite writing. Does it hurt?" "No." "Does it talk?" *(+; sets `flag.vance-saw-mark`)*
   - "Not tonight." → **Vance:** "Of course. Patience is a Collegium virtue. Mostly." *(—)*
   - "Look, but if you tell Rook, I'll tell him about you." → **Vance:** "A threat! How refreshing. We'll get along." *(+)*
9. **The first dream** — `camp.vance-dream` · the rest after the first dream.
   - **Vance:** "You were talking in your sleep. Not in Common."
   - Tell him about the dream. → **Vance:** "He bargains. Of course he bargains: he's been in a cell longer than the Church has had saints. What did you say?" *(++; the player's answer to the bargain is quoted)*
   - "Bad dreams. Everyone has them after the mine." → **Vance:** "Everyone does. Not everyone conjugates in a dead tongue." *(—)*
   - **[The Mark]** *(a whisper: "Tell him nothing. He wants what you have.")* Obey: "Leave it, Vance." → **Vance:** "...As you like." *(−; Mark: obeyed whisper)*
10. **The licence** — `camp.vance-licence` · a sorcerer or wizard player, after M4.
    - **Vance:** "Your licence is drafted. Signed, sealed, backdated three months. The Collegium is a great believer in paperwork after the fact."
    - "Thank you." → **Vance:** "Don't. I'll want something. We both know it." *(+)*
    - "I don't want to owe the Collegium." → **Vance:** "You already do. You were born owing it. This is just the receipt." *(—; the licence holds)*
    - "Burn it. I'll take my chances with Rook." → **Vance:** "Brave and stupid. It's a good combination at a fire." *(−; Rook's suspicion is harder to lower)*
11. **What's in a name** — `camp.vance-name` · after M6.
    - **Vance:** "The wardens struck his name from everything. Every wall, every list. Do you know how hard that is? Erasing a word is harder than writing it."
    - "Leave it struck." → **Vance:** "Spoken like a priest." *(−)*
    - "Do you know it?" → **Vance:** "Fragments. Not enough. Not yet." *(+; C3 seed; the name is never shown)*
    - **[The Mark]** *(the frost on your hand tightens; a word sits on the edge of your tongue)* Refuse: say nothing, and hold it back. → *(The fire gutters. Vance watches your hand.)* **Vance:** "...Interesting." *(—; Mark: refused whisper)*
12. **The fragment** — `camp.vance-fragment` · `flag.ward-fragment-taken`.
    - *(Vance has the ward fragment on his knee. It is cold enough that the fire leans away from it.)* **Vance:** "Thank you. I mean it. Nobody has held one of these for a thousand years."
    - "Be careful with it." → **Vance:** "I'm always careful. That's the trouble with me." *(+)*
    - "I want it back when you're done." → **Vance:** "...Of course." *(—; sets `flag.fragment-promised`)*
    - [**Cleric of St. Corvin**] "That should be buried, not studied." → **Vance:** "You'd bury the only book in a library because the library's on fire." *(−)*

### Together
13. **Where were you?** (Wren and Tobs) — `camp.wren-tobs-1` · both in the party, before M5.
    - **Wren:** "Hollow Banner. Which crew?" **Tobs:** "The one with the worst food." **Wren:** "That narrows it down to all of them." **Tobs:** "Then I'm safe."
    - "Leave it, Wren. He'll tell us when he's ready." → **Wren:** "That's what worries me." *(Wren −, Tobs +)*
    - "Answer her, Tobs." → **Tobs:** "...Vettel's. Sergeant Vettel's. Happy?" **Wren:** *(nothing)* *(Wren +, Tobs −; sets `flag.tobs-named-vettel`, which softens M5)*
    - "You two should take the watch together." → **Wren:** "Fine." **Tobs:** "Wonderful." *(—; `camp.wren-tobs-2` plays next rest)*
14. **The watch** (Wren and Tobs) — `camp.wren-tobs-2` · after that third choice, or any rest before M7.
    - *(Overheard from your bedroll.)* **Tobs:** "You snore." **Wren:** "Soldiers snore. It scares the wolves." **Tobs:** "There aren't any wolves." **Wren:** "You see?" **Tobs:** *(a long silence)* "...Do you ever wish you'd done something different? In the war?" **Wren:** "Every day. Then I get up and do the next thing right."
    - Sit up: "Good advice." → *(Wren +, Tobs +)* · Pretend to sleep → *(—; sets `flag.overheard-watch`)*
15. **Books and spears** (Wren and Vance) — `camp.wren-vance` · both, after M4.
    - **Vance:** "Grey Company. Paid by the week. Do you ever ask what you're fighting for?" **Wren:** "Every week. Do you ever ask what you're reading for?" **Vance:** "Never. That's the joy of it."
    - "Knowing what it's for matters." → *(Wren +, Vance −)*
    - "Some things are worth knowing for their own sake." → *(Vance +, Wren −)*
    - "You're both paid by Lady Thorne this week." → **Wren:** "True." **Vance:** "Vulgar, but true." *(—)*
16. **The purse** (Tobs and Vance) — `camp.tobs-vance` · both in the party.
    - **Vance:** "Underhill, where is my purse?" **Tobs:** "On your belt." **Vance:** "It isn't." **Tobs:** "...It is now." *(it is)* **Vance:** "Remarkable. Do that again, slowly. I'd like to take notes."
    - Laugh. → *(Tobs +, Vance +)*
    - "Tobs, not in camp." → **Tobs:** "Spoilsport." *(Tobs −, Wren + if present)*
17. **What did you tell him?** (all) — `camp.rook-answer` · after Rook's hand check, first rest with two or more companions.
    - **Wren:** "Rook looked at your hand. What did you tell him?"
    - *(told the truth)* "The truth." → **Wren:** "Good." **Tobs:** "Brave. Mad, but brave." **Vance:** "Unwise." *(Wren +, Vance −)*
    - *(lied)* "A lie. A good one." → **Tobs:** "How good?" **Wren:** "Lying to the Church will catch up with you." **Vance:** "Not if it's good enough." *(Tobs +, Vance +, Wren −)*
    - *(evaded)* "Nothing. He didn't see enough." → **Wren:** "He will. Men like that always come back." *(—)*
18. **The coin** — `camp.vane-coin` · after M4's Vane visit.
    - *(took the coin)* **Wren:** "Blackwood silver in your purse. Tell me you'll give it back." "I'll give it to the widows." → **Wren:** "...That's a start." *(Wren −; then + if `flag.vane-coin-widows` is kept within three days)* · "I earned it." → *(Wren −−; Tobs: "Did you, though?"; Vance +)* · "I took it to fool him." → **Wren:** "Then fool him soon." *(—; M7's double-cross branch)*
    - *(refused)* **Tobs:** "You could have taken it and kept digging. Rich and righteous." **Wren:** "Some of us like to sleep." "Wren's right." → *(Wren +, Tobs −)* · "Next time I'll think about it." → *(Tobs +, Wren −)*
19. **After the Deep Works** — `camp.after-m5` · first rest after M5; three versions.
    - *(forgave Tobs)* **Tobs:** "Why?" "Because you went back for the tags." → **Tobs:** "...I'll make it worth it. I don't know how yet." *(Tobs ++)* · "Because I need you." → **Tobs:** "That's honest. I'll take honest." *(Tobs +)* — **Wren** (if present): "I'll be watching him." *(Wren − unless Loyal)*
    - *(turned him in)* **Wren:** "It was right. It doesn't feel right." **Vance:** "Justice rarely does. That's how you know it's justice." "I'd do it again." → *(Wren +)* · "I'm not sure it was right." → **Wren:** "Then you'll go and see him. That's the next right thing." *(Wren +; unlocks the cell visit, decision 12)*
    - *(used him: witness or leverage)* **Tobs:** "So I'm a piece of evidence now." "You're a witness. A brave one." → *(Tobs + if he was asked, − if forced)* · "You're whatever I need you to be." → *(Tobs −−; Vance +)*
20. **Vettel** — `camp.vettel` · after M5 if Vettel lives; Wren in the party.
    - **Wren:** "Second Foot. I've seen what Second Foot sergeants did in the war." **Tobs** (if present): "She paid us out of her own pocket when the Duke didn't. That's the other thing she did."
    - "Both can be true." → **Wren:** "...Yes. That's the worst of it." *(Wren +, Tobs +)*
    - "She'll hang for this, and she should." → *(Wren +, Tobs −)*
    - "She's worth more alive, as a witness." → **Vance:** "At last, someone counting properly." *(Vance +, Wren −)*
21. **After the Breach** — `camp.after-m6` · first rest after M6; two versions.
    - *(mended)* **Wren:** "The cold went out of the air. Did you feel it?" **Vance:** "I felt a door close that I'd have liked to look through." "Some doors should stay shut." → *(Wren +, Vance −)* · "We'll find another door, Vance." → *(Vance +, Wren −)*
    - *(broke it)* **Vance:** "Do you feel it? Stronger?" **Wren:** "Look at your hand." *(the frost has climbed to the wrist)* "It was worth it." → *(Vance ++, Wren −−)* · "I'm not sure it was." → **Wren:** "Then don't take the next thing he offers." *(Wren +)* · "Gloves. I'll need better gloves." → **Tobs:** "I know a man." *(Tobs +)*
22. **The mark grows** — `camp.mark-marked` · Mark stage reaches Marked; any two companions.
    - **Vance:** "It's past the wrist now. May I measure it?" **Wren:** "No, you may not." **Tobs:** "Can I measure it? I won't write anything down."
    - Let Vance measure it. → **Vance:** "Hold still. This is exact." *(Vance ++, Wren −)*
    - "Nobody measures anything." → **Wren:** "Thank you." *(Wren +, Vance −)*
    - "It doesn't hurt. That's what frightens me." → *(silence; Wren moves to sit between you and the dark)* *(Wren +, Tobs +)*
23. **The Night Before** — `camp.night-before` · the rest before the council; always plays.
    - **Wren:** "Tomorrow they'll all want it: the Lady, the Bishop, the bank, Blackwood's man. You hold it tonight." **Tobs:** "If anyone's asking my opinion: whoever lets me leave the valley alive." **Vance:** "Whoever lets me keep studying. I'm told that's a selfish answer."
    - *(The player says what they lean toward; it decides nothing.)* "Lady Thorne." → **Wren:** "Good." *(Wren +)* · "The Bishop." → **Tobs:** "Then I'll leave early." *(Tobs −)* · "The bank." → **Vance:** "Dull, and safe." *(—)* · "Blackwood." → **Wren:** *(she stands)* "Then I'll say it once: if you do it, I won't be here after." *(Wren −−; her M7 breaking-point scene can follow)* · "I don't know yet." → **Wren:** "That's the honest answer. Sleep on it." *(—)*
24. **After** — `camp.after-council` · first rest after M7 (if anyone stayed).
    - **Tobs:** "Well. We're alive." **Wren** (if present): "Most of us." **Vance:** "And the mine reopens, and the Ashen are still here, and he's still out there. Nothing is finished."
    - "Nothing ever is. Thank you, all of you." → *(everyone present +)*
    - "Next time, we do it my way from the start." → **Tobs:** "This was your way." *(—)*
    - "Where will you go now?" → **Wren** (Loyal): "Where you go, for a while." **Tobs** (C2 finished): "Home. If I have one." **Vance:** "The Collegium will want a report. I'll write you a kind one." *(—; sets the epilogue lines)*

*(— means no change.)*

---

## Decisions (approved by the owner, 2026-12-17, 17:26; 11–14 added 17:32)
1. **Church day:** Hildesday is the day of rest and church; Wendelsday is market day and the miners' day off.
2. **The lay sister stays unnamed** ("Sister").
3. **The old lead workings** on the mine hill, abandoned about 772; Old Hamm lost his hand there saving Bodvar Flintwell; Simkin Copley died there. Plain tunnels, nothing Elder.
4. **The chalked lamp** over doors after M6 (a lamp, never a ring).
5. **Away this autumn:** Cecily Fairbourne and Grimma Ironvein.
6. **The new secrets:** Lady Thorne's plate, Bodvar's cold stone, Humphrey the drummer, Col's brother, Kell's letter.
7. **The new names**, places, Tinker the dog and Old Bishop the trout.
8. **Story hooks kept:** Lark's key, Kell's letter, Nan home (wiring in the numbers doc).
9. **"Lore - Found in the World" F1–F10 approved** with this doc.
10. **Prices** set by the PM against the rules (numbers doc).
11. **Wizard lines** kept (three, section 9c).
12. **New hooks kept:** `book.caelith-history` (PM writes it in Batch 13's lore pass, or it's cut if the batch runs long); the cell visit to Tobs; Lark learning to pick pockets; `flag.circle-seen` for release 2.
13. **Wren's family stays untold:** she never reads a name from the rubbing aloud in release 1.
14. **Mark whispers at camp:** obeying raises the Mark, refusing lowers it (steps in the numbers doc).
